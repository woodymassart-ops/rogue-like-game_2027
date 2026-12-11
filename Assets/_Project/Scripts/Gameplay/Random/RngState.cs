using System;

namespace RogueLikeGame.Gameplay.Random
{
    [Serializable]
    public struct RngState
    {
        public ulong State;
        public ulong Increment;

        // Retained so restored generators derive the same child streams.
        public ulong Seed;
    }
}
