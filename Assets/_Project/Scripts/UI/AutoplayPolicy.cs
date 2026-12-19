using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.UI
{
    // Flux indépendant des tirages de la boutique et du combat.
    public sealed class AutoplayPolicy
    {
        private readonly Pcg32 _random;
        private readonly int _budget, _affinity;

        public AutoplayPolicy(ulong seed)
        {
            _random = new Pcg32(seed, 212);
            _budget = Pick(4);
            _affinity = 1 + Pick(4);
        }

        public int Pick(int count) => _random.NextInt(count);

        public int Score(int copies, int allies, int cost, int tier) =>
            30 * copies + _affinity * allies + 3 * tier - _budget * cost + Pick(6);
    }
}
