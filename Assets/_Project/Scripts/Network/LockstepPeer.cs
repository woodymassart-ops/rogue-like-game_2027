using System;
using System.Collections.Generic;
using System.Globalization;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.Network
{
    /// <summary>Un canal de messages texte, fiable et ordonné (Relay en jeu, mémoire en test).</summary>
    public interface IMessageLink
    {
        bool IsOpen { get; }
        void Send(string message);
        bool TryReceive(out string message);
        /// <summary>Fait avancer le transport (une fois par image en jeu).</summary>
        void Tick();
        void Close();
    }

    /// <summary>Paire de liens en mémoire pour les tests : ce que l'un envoie, l'autre le reçoit.</summary>
    public sealed class MemoryLink : IMessageLink
    {
        private readonly Queue<string> _inbox = new Queue<string>();
        private MemoryLink _other;
        private bool _open = true;

        public static (MemoryLink a, MemoryLink b) Pair()
        {
            var a = new MemoryLink();
            var b = new MemoryLink();
            a._other = b;
            b._other = a;
            return (a, b);
        }

        public bool IsOpen => _open && _other._open;
        public void Send(string message) { if (IsOpen) _other._inbox.Enqueue(message); }
        public bool TryReceive(out string message)
        {
            if (_inbox.Count > 0) { message = _inbox.Dequeue(); return true; }
            message = null;
            return false;
        }
        public void Tick() { }
        public void Close() => _open = false;
        /// <summary>Test : injecte un message brut, par exemple un doublon ou un message hors d'ordre.</summary>
        public void Inject(string message) => _inbox.Enqueue(message);
    }

    /// <summary>
    /// Coop en ligne en lockstep (#106, docs/tech/coop-en-ligne.md). L'hôte numérote toutes les commandes, les siennes
    /// et celles de l'allié, puis les diffuse : les deux machines appliquent exactement la même suite au même moteur
    /// déterministe. Rien de l'état n'est envoyé, seulement les commandes, une poignée de main et des sommes de contrôle.
    /// </summary>
    public sealed class LockstepPeer
    {
        public const int Protocol = 10; // Courbe, Aurun niveau 5 et revente des communes (#163).

        // Lecture uniquement. Le journal est figé pendant le combat et sa longueur
        // distingue aussi deux essais du même round. Seul l'hôte valide les clics.
        private readonly int[] _speeds = { 1, 1 };
        private int _skipMask;
        public int MySpeed => _speeds[Seat];
        public int AllySpeed => _speeds[1 - Seat];
        public int PlaybackSpeed => Math.Min(MySpeed, AllySpeed);
        public bool WantsSkip => (_skipMask & (1 << Seat)) != 0;
        public bool AllyWantsSkip => (_skipMask & (1 << (1 - Seat))) != 0;
        public bool SkipAgreed => _skipMask == 3;
        public event Action PlaybackChanged;

        public void ChooseSpeed(int speed)
        {
            if (!ValidSpeed(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
            RequestPlayback(speed);
        }

        public void ToggleSkip() => RequestPlayback(0);

        private static bool ValidSpeed(int speed) => speed == 1 || speed == 2 || speed == 4;

        private void RequestPlayback(int value)
        {
            if (!Partner) return;
            if (IsHost) ChangePlayback(0, value);
            else _link.Send(FormattableString.Invariant($"PLAY|{_log.Count}|{value}"));
        }

        private void ChangePlayback(int seat, int value)
        {
            if (SkipAgreed) return;
            if (value == 0) _skipMask ^= 1 << seat;
            else if (ValidSpeed(value)) _speeds[seat] = value;
            else return;
            SendPlayback();
            PlaybackChanged?.Invoke();
        }

        private void SendPlayback() => _link.Send(FormattableString.Invariant(
            $"PLAYBACK|{_log.Count}|{_speeds[0]}|{_speeds[1]}|{_skipMask}"));
        public int StarsVariant { get; private set; }
        public int RetryVariant { get; private set; }
        public int Threat { get; private set; }
        public HeroTree HostTree { get; private set; }
        public HeroTree GuestTree { get; private set; }
        private bool _initialized;
        public event Action<HeroTree> GuestPrepared;

        private readonly IMessageLink _link;
        private readonly Func<Command, CommandResult> _apply;
        private readonly Func<bool> _canApply;
        private readonly Func<string> _checksum;
        private readonly List<Command> _log = new List<Command>();
        private readonly SortedDictionary<int, Command> _ahead = new SortedDictionary<int, Command>();
        private readonly Queue<Command> _requests = new Queue<Command>();
        private readonly Dictionary<int, string> _mine = new Dictionary<int, string>();
        private readonly Dictionary<int, string> _theirs = new Dictionary<int, string>();
        private bool _wasOpen;

        public bool IsHost { get; }
        public int Seat => IsHost ? 0 : 1;
        public string Version { get; }
        public string Catalog { get; }
        public ulong Seed { get; private set; }
        public bool Joined { get; private set; }
        public bool Partner { get; private set; }
        public string Refusal { get; private set; }
        public IReadOnlyList<Command> Log => _log;

        /// <summary>Une commande ordonnée a été appliquée sans passer par <see cref="Submit"/> sur cette machine.</summary>
        public event Action<Command, CommandResult> Applied;
        /// <summary>L'invité a reçu la graine et le journal : créer la partie, la rejouer, puis appeler <see cref="Resume"/>.</summary>
        public event Action<ulong, IReadOnlyList<Command>> Welcomed;
        public event Action<string> Desynced;
        public event Action Disconnected;
        public event Action PartnerJoined;

        public LockstepPeer(bool host, IMessageLink link, string version, string catalog, ulong seed,
            Func<Command, CommandResult> apply, Func<bool> canApply = null, Func<string> checksum = null,
            HeroTree? tree = null, int threat = 0, int starsVariant = 0, int retryVariant = 0)
        {
            var selection = tree ?? new HeroTree { Hero = host ? 0 : 1 };
            if ((uint)starsVariant > 3 || (uint)retryVariant > 3 || !selection.Valid || (uint)threat > 5) throw new ArgumentException("Préparation invalide.");
            if (host) { StarsVariant = starsVariant; RetryVariant = retryVariant; Threat = threat; HostTree = selection; }
            IsHost = host;
            _link = link ?? throw new ArgumentNullException(nameof(link));
            Version = version ?? "";
            Catalog = catalog ?? "";
            Seed = seed;
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _canApply = canApply ?? (() => true);
            _checksum = checksum;
            Joined = host;
            if (!host) _link.Send(Join("HELLO", Protocol.ToString(CultureInfo.InvariantCulture), Version, Catalog, JsonUtility.ToJson(selection)));
        }

        /// <summary>Une commande du joueur local. L'hôte l'applique tout de suite ; l'invité attend l'écho.</summary>
        public CommandResult Submit(Command command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            command.PlayerId = Seat;
            if (!IsHost)
            {
                _link.Send(Join("REQ", ToJson(command)));
                return CommandResult.Pending();
            }
            return Order(command);
        }

        /// <summary>Hôte seul : joue une commande à la place d'un siège (allié parti).</summary>
        public CommandResult SubmitFor(int seat, Command command)
        {
            if (!IsHost || Partner) return CommandResult.Pending();
            command.PlayerId = seat;
            return Order(command);
        }

        /// <summary>À appeler une fois par image : lit le lien, applique ce qui peut l'être, détecte la déconnexion.</summary>
        public void Pump()
        {
            _link.Tick();
            if (_link.IsOpen) _wasOpen = true;
            while (_link.IsOpen && Refusal == null && _link.TryReceive(out string message)) Handle(message);
            if (_link.IsOpen) Flush();
            if (_wasOpen && !_link.IsOpen)
            {
                _requests.Clear();
                _ahead.Clear();
                _mine.Clear();
                _theirs.Clear();
                _wasOpen = false;
                Partner = false;
                _skipMask = 0;
                _speeds[1 - Seat] = 1;
                Disconnected?.Invoke();
            }
        }

        /// <summary>Invité : le journal reçu a été rejoué jusqu'à <paramref name="applied"/> commandes.</summary>
        public void Resume(int applied)
        {
            Joined = true;
            Flush();
        }

        private CommandResult Order(Command command)
        {
            var result = _apply(command);
            if (!result.Success) return result;
            int seq = _log.Count;
            _log.Add(command);
            _link.Send(Join("CMD", seq.ToString(CultureInfo.InvariantCulture), ToJson(command)));
            AfterApply(seq, command);
            return result;
        }

        private void Flush()
        {
            if (!_canApply()) return;
            if (IsHost)
            {
                while (_requests.Count > 0 && _canApply())
                {
                    var command = _requests.Dequeue();
                    var result = Order(command);
                    if (result.Success) Applied?.Invoke(command, result);
                    else _link.Send(Join("NACK", ((int)result.Code).ToString(CultureInfo.InvariantCulture), result.Error ?? ""));
                }
                return;
            }
            if (!Joined) return;
            while (_ahead.Count > 0 && _canApply())
            {
                int next = _log.Count;
                if (!_ahead.TryGetValue(next, out var command)) break;
                _ahead.Remove(next);
                var result = _apply(command);
                if (!result.Success)
                {
                    Joined = false;
                    Desynced?.Invoke($"Commande {next} refusée chez l'invité : {result.Error}");
                    return;
                }
                _log.Add(command);
                AfterApply(next, command);
                Applied?.Invoke(command, result);
            }
        }

        private void AfterApply(int seq, Command command)
        {
            _skipMask = 0;
            if (_checksum == null) return;
            string sum = _checksum();
            _mine[seq] = sum;
            _link.Send(Join("SUM", seq.ToString(CultureInfo.InvariantCulture), sum));
            Compare(seq);
        }

        private void Compare(int seq)
        {
            if (_mine.TryGetValue(seq, out var a) && _theirs.TryGetValue(seq, out var b) && a != b)
                Desynced?.Invoke($"Sommes de contrôle différentes après la commande {seq}.");
        }

        private void Handle(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            string[] part = message.Split('|');
            switch (part[0])
            {
                case "HELLO" when IsHost:
                    if (part.Length < 5 || part[1] != Protocol.ToString(CultureInfo.InvariantCulture) || part[2] != Version)
                        _link.Send(Join("REFUSE", "Version différente : mets les deux jeux à jour."));
                    else if (part[3] != Catalog)
                        _link.Send(Join("REFUSE", "Catalogue de recrues différent."));
                    else
                    {
                        if (!_initialized)
                        {
                            HeroTree tree;
                            if (!ObjectJson(part[4])) { _link.Send(Join("REFUSE", "Arbre illisible.")); return; }
                            try { tree = JsonUtility.FromJson<HeroTree>(part[4]); }
                            catch (ArgumentException) { _link.Send(Join("REFUSE", "Arbre illisible.")); return; }
                            if (!tree.Valid) { _link.Send(Join("REFUSE", "Arbre invalide.")); return; }
                            if (tree.Hero == HostTree.Hero)
                            {
                                _link.Send(Join("REFUSE", Heroes.Name(tree.Hero) + " est déjà choisi. Sélectionne un autre héros."));
                                return;
                            }
                            GuestTree = tree;
                            _initialized = true;
                            GuestPrepared?.Invoke(tree);
                        }
                        var log = new CommandLog { Commands = _log.ToArray(), StarsVariant = StarsVariant, RetryVariant = RetryVariant, Threat = Threat,
                            HostTree = HostTree, GuestTree = GuestTree };
                        _link.Send(Join("WELCOME", Seed.ToString(CultureInfo.InvariantCulture), JsonUtility.ToJson(log)));
                        Partner = true;
                        SendPlayback();
                        PartnerJoined?.Invoke();
                    }
                    break;
                case "WELCOME" when !IsHost && !Partner:
                    if (part.Length < 3) { Refusal = "Accueil incomplet."; return; }
                    if (!ulong.TryParse(part[1], NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
                    { Refusal = "Graine invalide."; return; }
                    string json = Rest(part, 2);
                    if (!ObjectJson(json)) { Refusal = "Préparation illisible."; return; }
                    CommandLog snapshot;
                    try { snapshot = JsonUtility.FromJson<CommandLog>(json); }
                    catch (ArgumentException) { Refusal = "Préparation illisible."; return; }
                    if (snapshot?.Commands == null || Array.Exists(snapshot.Commands, c => !ValidCommand(c)) ||
                        (uint)snapshot.StarsVariant > 3 || (uint)snapshot.RetryVariant > 3 || !snapshot.HostTree.Valid || !snapshot.GuestTree.Valid ||
                        snapshot.HostTree.Hero == snapshot.GuestTree.Hero ||
                        (uint)snapshot.Threat > 5) { Refusal = "Préparation invalide."; return; }
                    Seed = seed;
                    StarsVariant = snapshot.StarsVariant;
                    RetryVariant = snapshot.RetryVariant;
                    Threat = snapshot.Threat;
                    HostTree = snapshot.HostTree;
                    GuestTree = snapshot.GuestTree;
                    _log.Clear();
                    _log.AddRange(snapshot.Commands);
                    Partner = true;
                    Welcomed?.Invoke(Seed, _log);
                    break;
                case "REFUSE" when !IsHost:
                    Refusal = part.Length > 1 ? Rest(part, 1) : "Refusé.";
                    _link.Close();
                    break;
                case "PLAY" when IsHost && Partner && part.Length == 3:
                    if (part[1] == _log.Count.ToString(CultureInfo.InvariantCulture) &&
                        int.TryParse(part[2], NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                        ChangePlayback(1, value);
                    break;
                case "PLAYBACK" when !IsHost && Partner && part.Length == 5:
                    // Le CMD du second Prêt peut précéder ce message dans le même lot.
                    Flush();
                    if (part[1] != _log.Count.ToString(CultureInfo.InvariantCulture) ||
                        !Number(part[2], out int hostSpeed) || !ValidSpeed(hostSpeed) ||
                        !Number(part[3], out int guestSpeed) || !ValidSpeed(guestSpeed) ||
                        !Number(part[4], out int mask) || (uint)mask > 3) break;
                    _speeds[0] = hostSpeed;
                    _speeds[1] = guestSpeed;
                    _skipMask = mask;
                    PlaybackChanged?.Invoke();
                    break;
                case "REQ" when IsHost && Partner && part.Length >= 2:
                    var request = FromJson(Rest(part, 1));
                    if (request == null) break;
                    request.PlayerId = 1; // l'invité ne joue que pour son siège
                    _requests.Enqueue(request);
                    break;
                case "CMD" when !IsHost && part.Length >= 3:
                    if (!Partner || !Number(part[1], out int seq) || seq < _log.Count || _ahead.ContainsKey(seq)) break;
                    var command = FromJson(Rest(part, 2));
                    if (command != null) _ahead[seq] = command;
                    break;
                case "SUM" when part.Length >= 3:
                    if (!Partner || !Number(part[1], out int at) || part.Length != 3 || part[2].Length == 0) break;
                    _theirs[at] = part[2];
                    Compare(at);
                    break;
                case "NACK" when !IsHost:
                    Applied?.Invoke(null, default);
                    break;
            }
        }

        [Serializable]
        private sealed class CommandLog
        {
            public int Threat, StarsVariant, RetryVariant;
            public HeroTree HostTree, GuestTree;
            public Command[] Commands;
        }

        private static bool Number(string value, out int number) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);

        private static bool ObjectJson(string value) => value.Length >= 2 && value[0] == '{' && value[value.Length - 1] == '}';

        private static bool ValidCommand(Command command) => command != null && command.Round > 0 &&
            (uint)command.PlayerId < 2 && command.Kind != CommandKind.None && Enum.IsDefined(typeof(CommandKind), command.Kind);

        private static string ToJson(Command command) => JsonUtility.ToJson(command);
        private static Command FromJson(string json)
        {
            if (!ObjectJson(json)) return null;
            try
            {
                var command = JsonUtility.FromJson<Command>(json);
                return ValidCommand(command) ? command : null;
            }
            catch (ArgumentException) { return null; }
        }

        // Le JSON ne contient pas de « | » hors chaînes de texte : on recolle tout de même la fin par sécurité.
        private static string Rest(string[] part, int from) => string.Join("|", part, from, part.Length - from);
        private static string Join(params string[] fields) => string.Join("|", fields);

        /// <summary>Somme de contrôle d'un état de partie : SHA-256 de sa forme JSON, en hexadécimal court.</summary>
        public static string Checksum(RunState state)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            byte[] hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(state)));
            return BitConverter.ToString(hash, 0, 12).Replace("-", "");
        }
    }
}
