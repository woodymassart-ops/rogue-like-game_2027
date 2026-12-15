using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.EditorTools
{
    public sealed class BalanceStats
    {
        public sealed class Totals
        {
            public string Label { get; internal set; }
            public long Damage { get; internal set; }
            public long Healing { get; internal set; }
            public int Deaths { get; internal set; }
        }

        private readonly Dictionary<string, Totals> _units = new Dictionary<string, Totals>();
        private int _wins;
        private long _ticks;
        private long _players;
        private long _enemies;

        public IEnumerable<Totals> Units => _units.Values.OrderBy(x => x.Label, StringComparer.Ordinal);
        public int Count { get; private set; }
        public long MinTicks { get; private set; }
        public long MaxTicks { get; private set; }
        public double WinPercent => 100.0 * _wins / Count;
        public double MeanTicks => (double)_ticks / Count;
        public double MeanPlayers => (double)_players / Count;
        public double MeanEnemies => (double)_enemies / Count;

        private BalanceStats() { }

        public static BalanceStats Run(IReadOnlyList<UnitPlacement> placements, CombatSettings settings, int count,
            Action<int> beforeCombat = null)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            var stats = new BalanceStats();
            for (int i = 0; i < count; i++)
            {
                beforeCombat?.Invoke(i);
                stats.Add(CombatSimulator.Run(new CombatSetup(placements, (ulong)i + 1, settings)));
            }
            return stats;
        }

        private void Add(CombatResult result)
        {
            MinTicks = Count == 0 ? result.EndTime : Math.Min(MinTicks, result.EndTime);
            MaxTicks = Math.Max(MaxTicks, result.EndTime);
            Count++;
            if (result.Outcome == CombatOutcome.Victory) _wins++;
            _ticks += result.EndTime;
            _players += result.CountSurvivors(CombatSide.Player);
            _enemies += result.CountSurvivors(CombatSide.Enemy);

            // Les identifiants des invocations peuvent changer avec l'ordre des tours.
            var slots = new Totals[result.Units.Count];
            var summoned = new int[slots.Length];
            foreach (var u in result.Units)
            {
                string key = u.IsSummon
                    ? $"{slots[u.SummonerId].Label} → {u.Definition.Name} nº{++summoned[u.SummonerId]}"
                    : Label(u);
                if (!_units.TryGetValue(key, out var totals))
                    _units.Add(key, totals = new Totals { Label = key });
                slots[u.Id] = totals;
            }

            foreach (var e in result.Events)
            {
                if (e.Type == CombatEventType.UnitDied) slots[e.Target].Deaths++;
                if (e.Actor < 0) continue; // Le Silence n'inflige aucun dégât au crédit d'une unité.
                if (e.Type == CombatEventType.EffectTick)
                {
                    if (e.Value2 < 0) slots[e.Actor].Damage -= e.Value2;
                    else slots[e.Actor].Healing += e.Value2;
                }
                if (e.Type == CombatEventType.Damage) slots[e.Actor].Damage += e.Amount;
                if (e.Type == CombatEventType.Heal) slots[e.Actor].Healing += e.Amount;
            }
        }

        internal static string Label(CombatUnitInfo unit) =>
            $"{(unit.Side == CombatSide.Player ? "Joueur" : "Ennemi")} " +
            $"{(unit.StartRow == BoardRow.Front ? "A" : "R")}{unit.StartColumn + 1} · {unit.Definition.Name}";
    }
}
