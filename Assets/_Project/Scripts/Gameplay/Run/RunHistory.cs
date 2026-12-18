using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    // Sérialisé avec RunState, dans l'ordre des événements du simulateur.
    [Serializable]
    public sealed class RunHistory
    {
        [Serializable]
        public sealed class RoundEntry
        {
            public int Round, Attempt, Veil, Loss, Fallen, Actions;
            public RoomKind Room;
            public bool Fight;
        }

        [Serializable]
        public sealed class Contribution
        {
            public int Instance, Seat, Damage;
            public string Name;
        }

        [Serializable]
        public sealed class Combination
        {
            public UltimateCombo Kind;
            public int Uses, Wins;
        }

        public List<RoundEntry> Rounds = new();
        public List<Contribution> Units = new();
        public List<Combination> Combos = new();
        public int Held, ReversalRound, Allies, Enemies;

        public IEnumerable<RoundEntry> Hardest => Rounds.Where(r => r.Fight)
            .OrderByDescending(r => r.Loss).ThenByDescending(r => r.Fallen)
            .ThenByDescending(r => r.Actions).Take(3);
        public Contribution Mvp => Units.OrderByDescending(u => u.Damage).FirstOrDefault();
        public Combination Best => Combos.OrderByDescending(c => c.Wins).ThenByDescending(c => c.Uses).FirstOrDefault();

        internal bool Valid(int round, int limit)
        {
            // Les anciens checkpoints ne contiennent pas le bilan.
            Rounds ??= new();
            Units ??= new();
            Combos ??= new();
            return Held >= 0 && ReversalRound >= 0 && ReversalRound <= round &&
                Rounds.All(r => r != null && r.Round >= 1 && r.Round <= round && (uint)r.Veil <= limit &&
                    r.Attempt >= 0 && r.Loss >= 0 && r.Fallen >= 0 && r.Actions >= 0) &&
                Units.All(u => u != null && u.Damage > 0 && !string.IsNullOrEmpty(u.Name)) &&
                Combos.All(c => c != null && c.Kind != UltimateCombo.None && Enum.IsDefined(typeof(UltimateCombo), c.Kind)
                    && c.Uses > 0 && (uint)c.Wins <= c.Uses);
        }

        internal void Visit(RunState state) =>
            Rounds.Add(new RoundEntry { Round = state.Round, Veil = state.Veil });

        internal void Record(RunState state, CombatResult result, RoomKind room, int before)
        {
            var entry = new RoundEntry { Round = state.Round, Attempt = state.Attempt, Room = room,
                Fight = true, Veil = state.Veil, Loss = Math.Max(0, before - state.Veil), Actions = result.ActionCount };
            Rounds.Add(entry);
            bool won = result.Outcome == CombatOutcome.Victory;
            int allies = result.Units.Count(u => !u.IsSummon && u.Side == CombatSide.Player);
            int enemies = result.Units.Count(u => !u.IsSummon && u.Side == CombatSide.Enemy);
            var damage = new int[result.Units.Count];
            int action = -1;
            foreach (var e in result.Events)
            {
                // Comparer les effectifs entre deux actions, jamais au milieu d'une zone.
                if (action != e.ActionIndex && won && allies > 0 && enemies - allies > Enemies - Allies)
                {
                    ReversalRound = state.Round;
                    Allies = allies;
                    Enemies = enemies;
                }
                action = e.ActionIndex;
                if (e.Type == CombatEventType.UnitDied && !result.Units[e.Target].IsSummon)
                {
                    if (result.Units[e.Target].Side == CombatSide.Player) { allies--; entry.Fallen++; }
                    else enemies--;
                }
                if ((uint)e.Actor >= result.Units.Count || result.Units[e.Actor].Side != CombatSide.Player) continue;
                if (e.Type == CombatEventType.UltimateHeld) Held++;
                if (e.Type == CombatEventType.Combo)
                {
                    var kind = (UltimateCombo)e.Value;
                    var combo = Combos.Find(c => c.Kind == kind);
                    if (combo == null) Combos.Add(combo = new Combination { Kind = kind });
                    combo.Uses++;
                    if (won) combo.Wins++;
                }
                if (e.HealthChange < 0 && (uint)e.Target < result.Units.Count &&
                    result.Units[e.Target].Side == CombatSide.Enemy) damage[e.Actor] -= e.HealthChange;
            }
            foreach (var u in result.Units)
            {
                if (damage[u.Id] == 0 || u.IsSummon) continue;
                for (int seat = 0; seat < state.Players.Length; seat++)
                {
                    var unit = state.Players[seat].Units.Find(x => !x.OnBench && x.Row == u.StartRow && x.Column == u.StartColumn);
                    if (unit == null) continue;
                    var stats = Units.Find(x => x.Instance == unit.InstanceId);
                    if (stats == null) Units.Add(stats = new Contribution
                        { Instance = unit.InstanceId, Seat = seat, Name = u.Definition.Name });
                    stats.Damage += damage[u.Id];
                    break;
                }
            }
        }
    }
}
