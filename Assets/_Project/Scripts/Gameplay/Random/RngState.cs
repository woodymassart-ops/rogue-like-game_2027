using System;

namespace RogueLikeGame.Gameplay.Random
{
    [Serializable]
    public struct RngState
    {
        public ulong State { get; set; }
        public ulong Increment { get; set; }

        // Retained so restored generators derive the same child streams.
        public ulong Seed { get; set; }
    }
}
