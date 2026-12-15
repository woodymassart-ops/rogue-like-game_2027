using System;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    // Ordre de déblocage, également sérialisé.
    public enum ExpeditionRelic { SootFuse, MadPendulum, CollectorPurse, CrackedVial, GromvirWhistle, SplitMirror }

    public sealed partial class RunEngine
    {
        public static int Interest(int savings, bool purse) =>
            purse ? Math.Min(8, savings / 8) : Math.Min(RunPlan.InterestCap, savings / 10);

        private void BeginExpedition(RunState state, int pool)
        {
            if (state.Discovery || pool == 0 || state.Round != 1 || state.RelicPool != 0) return;
            if (pool < 3 || pool > 6) throw new ArgumentOutOfRangeException(nameof(pool));
            // Prêt coopératif pour cette partie uniquement, sans modifier les Archives.
            state.RelicPool = state.Players.Length == 2 ? 6 : pool;
            OfferRelics(state);
        }

        private void OfferRelics(RunState state)
        {
            if (state.RelicPool == 0) return;
            var available = Enumerable.Range(0, state.RelicPool).Select(i => (ExpeditionRelic)i)
                .Except(state.Players.SelectMany(p => p.ExpeditionRelics)).ToList();
            var rotation = ShopPool(state).Select(id => _catalog[id].Definition).ToArray();
            bool Compatible(ExpeditionRelic relic) => relic switch
            {
                ExpeditionRelic.SootFuse => rotation.Count(u => u.Element == Element.Flame) >= 2,
                ExpeditionRelic.CrackedVial => rotation.Count(u => u.Element == Element.Poison) >= 2,
                ExpeditionRelic.SplitMirror => rotation.Count(u => CombatFamilies.Has(CombatFamilies.Reflets, u)) >= 3,
                ExpeditionRelic.GromvirWhistle => rotation.Count(Goblin) >= 2,
                _ => true
            };
            // Même nombre de cartes par siège. Repli si la rotation ne permet pas trois axes.
            int count = Math.Min(3, available.Count / state.Players.Length);
            for (int seat = 0; seat < state.Players.Length; seat++)
            {
                var rng = Stream(state, FormattableString.Invariant($"starter-relic/p{seat}"));
                var cards = new ExpeditionRelic[count];
                for (int i = 0; i < count; i++)
                {
                    var choices = available.OrderBy(_ => rng.NextInt(1000000)).ToList();
                    cards[i] = choices.OrderByDescending(Compatible)
                        .ThenByDescending(r => !cards.Take(i).Any(c => Axis(c) == Axis(r))).First();
                    available.Remove(cards[i]);
                }
                state.Players[seat].RelicChoices = cards;
            }
        }

        private static int Axis(ExpeditionRelic r) => r switch
        {
            ExpeditionRelic.SootFuse or ExpeditionRelic.CrackedVial => 0,
            ExpeditionRelic.MadPendulum or ExpeditionRelic.SplitMirror => 1,
            _ => 2
        };

        private static bool ValidRelics(RunState state)
        {
            if (state.RelicPool is not (0 or >= 3 and <= 6) ||
                state.RelicPool != 0 && (state.Discovery || state.Players.Length == 2 && state.RelicPool != 6))
                return false;
            int earned = 1 + (state.Round >= 8 ? 1 : 0) + (state.Round >= 15 ? 1 : 0);
            int used = 0;
            foreach (var p in state.Players)
            {
                if (p?.ExpeditionRelics == null || p.RelicChoices == null || p.ExpeditionRelics.Count + (p.RelicChoices.Length > 0 ? 1 : 0) > earned ||
                    p.RelicChoices.Length > 3 || p.RelicChoices.Length > 0 &&
                    (p.Ready || state.Round is not (1 or 8 or 15) || state.Phase != RunPhase.Preparation)) return false;
                foreach (var r in p.ExpeditionRelics.Concat(p.RelicChoices))
                {
                    if ((uint)r >= state.RelicPool || (used & (1 << (int)r)) != 0) return false;
                    used |= 1 << (int)r;
                }
            }
            return true;
        }
    }
}
