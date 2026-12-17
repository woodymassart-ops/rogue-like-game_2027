using System;
using RogueLikeGame.Gameplay.Random;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    // Ordre de déblocage, également sérialisé. Ne pas réordonner les 6 premières entrées (#135).
    public enum ExpeditionRelic
    {
        SootFuse = 0,
        MadPendulum = 1,
        CollectorPurse = 2,
        CrackedVial = 3,
        GromvirWhistle = 4,
        SplitMirror = 5,
        CoffinNail = 6,
        SurveyorCompass = 7,
        ClockworkFrost = 8,
        RevenantBell = 9,
        DawnBanner = 10,
        NightBanner = 11
    }

    public sealed partial class RunEngine
    {
        // Les bannières sont hors du tirage du Seuil et des haltes.
        public static bool Banner(ExpeditionRelic relic) => relic is ExpeditionRelic.DawnBanner or ExpeditionRelic.NightBanner;
        private static bool Eligible(RunState state, ExpeditionRelic relic) =>
            (uint)relic < state.RelicPool || state.RelicPool > 0 && Banner(relic);

        private static ExpeditionRelic? BannerOffer(RunState state, int act, Pcg32 rng)
        {
            if (state.RelicPool == 0 || state.Players.Any(p => p.BoardRelicAct == act) || rng.NextInt(5) != 0) return null;
            var available = new[] { ExpeditionRelic.DawnBanner, ExpeditionRelic.NightBanner }
                .Where(b => !state.Players.Any(p => p.ExpeditionRelics.Contains(b) ||
                    p.Loot.Contains(RelicOfferId(b)) || p.MerchantOffers.Contains(RelicOfferId(b)))).ToArray();
            return available.Length == 0 ? null : available[rng.NextInt(available.Length)];
        }

        public const int TotalRelics = 10;
        public const int TotalEngineItems = 10;
        public const string RelicOfferPrefix = "relic:";
        public const int MerchantCommonEnginePrice = 4;
        public const int MerchantRareEnginePrice = 7;
        public const int MerchantRelicPrice = 12;

        public static string RelicOfferId(ExpeditionRelic relic) => RelicOfferPrefix + relic;

        public static bool TryParseRelicOffer(string id, out ExpeditionRelic relic)
        {
            relic = default;
            if (string.IsNullOrEmpty(id) || !id.StartsWith(RelicOfferPrefix, StringComparison.Ordinal))
                return false;
            return Enum.TryParse(id.Substring(RelicOfferPrefix.Length), false, out relic) &&
                Enum.IsDefined(typeof(ExpeditionRelic), relic);
        }

        public static int DefaultEnginePool(int relicPool) => relicPool switch
        {
            <= 0 => 0,
            <= 3 => 2,
            4 => 4,
            5 => 6,
            6 or 7 => 8,
            8 => 9,
            _ => TotalEngineItems
        };

        public static int Interest(int savings, bool purse) =>
            purse ? Math.Min(8, savings / 8) : Math.Min(RunPlan.InterestCap, savings / 10);

        private void BeginExpedition(RunState state, int pool, int engineItemPool = -1)
        {
            if (state.Discovery || pool == 0 || state.Round != 1 || state.RelicPool != 0) return;
            if (pool < 3 || pool > TotalRelics) throw new ArgumentOutOfRangeException(nameof(pool));
            int engines = engineItemPool < 0 ? DefaultEnginePool(pool) : engineItemPool;
            if (engines < 0 || engines > TotalEngineItems) throw new ArgumentOutOfRangeException(nameof(engineItemPool));
            // Prêt coopératif pour cette partie uniquement, sans modifier les Archives.
            if (state.Players.Length == 2)
            {
                state.RelicPool = TotalRelics;
                state.EngineItemPool = TotalEngineItems;
            }
            else
            {
                state.RelicPool = pool;
                state.EngineItemPool = engines;
            }
            OfferRelics(state);
        }

        private List<ExpeditionRelic> AvailableRelics(RunState state) =>
            Enumerable.Range(0, state.RelicPool).Select(i => (ExpeditionRelic)i)
                .Except(state.Players.SelectMany(p => p.ExpeditionRelics)).ToList();

        private void OfferRelics(RunState state)
        {
            if (state.RelicPool == 0) return;
            var available = AvailableRelics(state);
            var rotation = ShopPool(state).Select(id => _catalog[id].Definition).ToArray();
            bool Compatible(ExpeditionRelic relic) => relic switch
            {
                ExpeditionRelic.SootFuse => rotation.Count(u => u.Element == Element.Flame) >= 2,
                ExpeditionRelic.CrackedVial => rotation.Count(u => u.Element == Element.Poison) >= 2,
                ExpeditionRelic.SplitMirror => rotation.Count(u => CombatFamilies.Has(CombatFamilies.Reflets, u)) >= 3,
                ExpeditionRelic.GromvirWhistle => rotation.Count(Goblin) >= 2,
                ExpeditionRelic.CoffinNail => rotation.Count(u => u.Element is Element.Earth or Element.Celestial) >= 2,
                ExpeditionRelic.ClockworkFrost => rotation.Count(u => u.Element is Element.Crystallization or Element.Gravity or Element.Earth) >= 2,
                _ => true
            };
            // Même nombre de cartes par siège. Repli si la rotation ne permet pas trois axes.
            int count = Math.Min(3, available.Count / state.Players.Length);
            for (int seat = 0; seat < state.Players.Length; seat++)
            {
                var rng = Stream(state, FormattableString.Invariant($"starter-relic/p{seat}"));
                var cards = new ExpeditionRelic[count];
                // Un seul axe favorisé au Seuil, sans tirage supplémentaire ni prêt en solo.
                ExpeditionRelic? affinity = state.Round != 1 ? null : state.Players[seat].Tree.Hero switch
                {
                    1 => ExpeditionRelic.MadPendulum,
                    2 => ExpeditionRelic.SurveyorCompass,
                    3 => ExpeditionRelic.ClockworkFrost,
                    4 => ExpeditionRelic.CoffinNail,
                    5 => ExpeditionRelic.RevenantBell,
                    6 => ExpeditionRelic.GromvirWhistle,
                    _ => null
                };
                for (int i = 0; i < count; i++)
                {
                    var choices = available.OrderBy(_ => rng.NextInt(1000000)).ToList();
                    cards[i] = choices.OrderByDescending(r => i == 0 && r == affinity)
                        .ThenByDescending(Compatible)
                        .ThenByDescending(r => !cards.Take(i).Any(c => Axis(c) == Axis(r))).First();
                    available.Remove(cards[i]);
                }
                state.Players[seat].RelicChoices = cards;
            }
        }

        private static int Axis(ExpeditionRelic r) => r switch
        {
            ExpeditionRelic.SootFuse or ExpeditionRelic.CrackedVial or ExpeditionRelic.CoffinNail => 0,
            ExpeditionRelic.MadPendulum or ExpeditionRelic.SurveyorCompass or ExpeditionRelic.ClockworkFrost => 1,
            _ => 2
        };

        private static bool ValidRelics(RunState state)
        {
            if (state.RelicPool is not (0 or >= 3 and <= TotalRelics) ||
                state.EngineItemPool < 0 || state.EngineItemPool > TotalEngineItems ||
                state.RelicPool == 0 && state.EngineItemPool != 0 ||
                state.RelicPool != 0 && (state.Discovery || state.Players.Length == 2 &&
                    (state.RelicPool != TotalRelics || state.EngineItemPool != TotalEngineItems)))
                return false;
            int owned = 0;
            int offered = 0;
            foreach (var p in state.Players)
            {
                if (p?.ExpeditionRelics == null || p.RelicChoices == null ||
                    p.MerchantOffers == null || p.MerchantPrices == null ||
                    p.MerchantOffers.Length != p.MerchantPrices.Length ||
                    p.MerchantOffers.Length is not (0 or 3) ||
                    p.MerchantPrices.Any(price => price < 0) ||
                    p.BoardRelicAct is < 0 or > 3 || p.MerchantRelicAct is < 0 or > 3 ||
                    p.QueuedLoot == null || p.QueuedLoot.Count is not (0 or 3) ||
                    p.BonusFreeRolls < 0 || p.BonusFreeRolls > (state.Compensation ? 2 : 1) || p.BellRolls is < 0 or > 1 ||
                    p.BellSales is < 0 or > 3 || p.BellAttack is < 0 or > 6 || p.BellHealth is < 0 or > 24 ||
                    p.RelicChoices.Length > 3 || p.RelicChoices.Length > 0 &&
                    (p.Ready || state.Round is not (1 or 8 or 15) || state.Phase != RunPhase.Preparation)) return false;
                foreach (var r in p.ExpeditionRelics)
                {
                    if (!Eligible(state, r) || (owned & (1 << (int)r)) != 0) return false;
                    owned |= 1 << (int)r;
                }
                foreach (var r in p.RelicChoices)
                {
                    if ((uint)r >= state.RelicPool || (offered & (1 << (int)r)) != 0) return false;
                    offered |= 1 << (int)r;
                }
                foreach (string entry in p.MerchantOffers)
                {
                    if (string.IsNullOrEmpty(entry)) continue;
                    if (TryParseRelicOffer(entry, out var mr))
                    {
                        if (!Eligible(state, mr) || (owned & (1 << (int)mr)) != 0) return false;
                    }
                    else if (ManorItems.Find(entry) == null) return false;
                }
            }
            if ((owned & offered) != 0) return false;
            return true;
        }
    }
}
