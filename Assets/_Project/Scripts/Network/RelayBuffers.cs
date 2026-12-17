using System;
using System.Collections.Generic;
using System.Text;

namespace RogueLikeGame.Network
{
    /// <summary>Fragments UTF-8 d'une seule connexion, y compris le HELLO en attente de connexion.</summary>
    public sealed class RelayBuffers
    {
        private const int Chunk = 1000;
        private readonly Queue<byte[]> _outbox = new Queue<byte[]>();
        private readonly Queue<string> _inbox = new Queue<string>();
        private readonly List<byte> _partial = new List<byte>();

        public void Send(string message)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(message);
            for (int at = 0; at < bytes.Length || at == 0; at += Chunk)
            {
                int size = Math.Min(Chunk, bytes.Length - at);
                var packet = new byte[size + 1];
                packet[0] = (byte)(at + size >= bytes.Length ? 1 : 0);
                Array.Copy(bytes, at, packet, 1, size);
                _outbox.Enqueue(packet);
            }
        }

        public byte[] Next => _outbox.Count == 0 ? null : _outbox.Peek();
        public void Sent() => _outbox.Dequeue();

        public void Receive(byte[] packet)
        {
            if (packet.Length == 0 || packet[0] > 1) { _partial.Clear(); return; }
            for (int i = 1; i < packet.Length; i++) _partial.Add(packet[i]);
            if (packet[0] == 0) return;
            _inbox.Enqueue(Encoding.UTF8.GetString(_partial.ToArray()));
            _partial.Clear();
        }

        public bool TryReceive(out string message)
        {
            message = _inbox.Count == 0 ? null : _inbox.Dequeue();
            return message != null;
        }

        public void Clear()
        {
            _outbox.Clear();
            _inbox.Clear();
            _partial.Clear();
        }
    }
}
