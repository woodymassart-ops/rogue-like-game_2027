using System;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

namespace RogueLikeGame.Network
{
    /// <summary>
    /// Lien de coop en ligne par Unity Relay (#106) : l'hôte réserve une place et obtient un code à 6 caractères,
    /// l'invité rejoint avec ce code. Authentification anonyme, aucune clé dans le jeu. Messages texte découpés en
    /// paquets de 1 000 octets sur un canal fiable et ordonné.
    /// </summary>
    public sealed class RelayLink : IMessageLink
    {
        private readonly RelayBuffers _buffers = new RelayBuffers();
        private NetworkDriver _driver;
        private NetworkPipeline _pipe;
        private NetworkConnection _connection;
        private readonly bool _host;
        private bool _closed;

        public string JoinCode { get; private set; }
        public bool Failed => _closed || _driver.IsCreated &&
            _driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid;
        public bool IsOpen => !_closed && _driver.IsCreated && _connection.IsCreated &&
            _driver.GetConnectionState(_connection) == NetworkConnection.State.Connected;

        private RelayLink(bool host) => _host = host;

        private static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // Un profil par lancement : deux instances sur le même PC restent deux joueurs distincts.
                var options = new InitializationOptions().SetProfile("p" + Guid.NewGuid().ToString("N").Substring(0, 12));
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>Hôte : réserve une place pour un allié et renvoie le lien avec son code.</summary>
        public static async Task<RelayLink> Host()
        {
            await SignIn();
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(1);
            var link = new RelayLink(true);
            link.JoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            link.Start(allocation.ToRelayServerData("dtls"));
            if (link._driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || link._driver.Listen() != 0)
                throw new InvalidOperationException("Impossible d’ouvrir la partie sur Relay.");
            return link;
        }

        /// <summary>Invité : rejoint la partie de l'hôte avec son code.</summary>
        public static async Task<RelayLink> Join(string code)
        {
            await SignIn();
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code.Trim().ToUpperInvariant());
            var link = new RelayLink(false) { JoinCode = code.Trim().ToUpperInvariant() };
            var data = allocation.ToRelayServerData("dtls");
            link.Start(data);
            if (link._driver.Bind(NetworkEndpoint.AnyIpv4) != 0)
                throw new InvalidOperationException("Impossible de se connecter à Relay.");
            link._connection = link._driver.Connect(data.Endpoint);
            return link;
        }

        private void Start(RelayServerData data)
        {
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref data);
            _driver = NetworkDriver.Create(settings);
            _pipe = _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
        }

        public void Send(string message)
        {
            if (!_closed && _connection.IsCreated) _buffers.Send(message);
        }

        public bool TryReceive(out string message) => _buffers.TryReceive(out message);

        public void Tick()
        {
            if (_closed || !_driver.IsCreated) return;
            _driver.ScheduleUpdate().Complete();
            if (_host && !_connection.IsCreated)
            {
                var incoming = _driver.Accept();
                if (incoming.IsCreated) _connection = incoming;
            }
            if (!_connection.IsCreated) return;

            NetworkEvent.Type type;
            while ((type = _driver.PopEventForConnection(_connection, out DataStreamReader reader)) != NetworkEvent.Type.Empty)
            {
                if (type == NetworkEvent.Type.Data)
                {
                    var packet = new byte[reader.Length];
                    for (int i = 0; i < packet.Length; i++) packet[i] = reader.ReadByte();
                    _buffers.Receive(packet);
                }
                else if (type == NetworkEvent.Type.Disconnect)
                {
                    _buffers.Clear();
                    _connection = default;
                    if (!_host) Close(); // l'hôte garde sa place ouverte pour une reconnexion
                    return;
                }
            }

            while (_buffers.Next != null && IsOpen)
            {
                if (_driver.BeginSend(_pipe, _connection, out DataStreamWriter writer) != 0) break; // file pleine : on réessaiera
                byte[] packet = _buffers.Next;
                foreach (byte b in packet) writer.WriteByte(b);
                if (_driver.EndSend(writer) < 0) break;
                _buffers.Sent();
            }
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            _buffers.Clear();
            if (_driver.IsCreated)
            {
                if (_connection.IsCreated) _driver.Disconnect(_connection);
                _driver.ScheduleUpdate().Complete();
                _driver.Dispose();
            }
        }
    }
}
