using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Résultat vu du camp des joueurs.</summary>
    public enum CombatOutcome
    {
        Victory = 0,
        Defeat = 1,

        /// <summary>Égalité (limite de durée ou élimination mutuelle) : « défaite atténuée » côté run (GDD §4.6).</summary>
        Draw = 2
    }

    public enum CombatEndReason
    {
        /// <summary>Un camp n'a plus aucune unité non invoquée debout.</summary>
        Elimination = 0,

        /// <summary>Les deux camps ont perdu leur dernière unité non invoquée pendant la même résolution.</summary>
        MutualElimination = 1,

        /// <summary>
        /// CombatSettings.TimeLimit atteint (ou, par garde-fou, MaxActions) avec des unités debout des deux côtés.
        /// </summary>
        TimeLimit = 2
    }

    /// <summary>Fiche d'une unité du combat : identité, position de départ et état final.</summary>
    public sealed class CombatUnitInfo
    {
        internal CombatUnitInfo(int id, UnitDefinition definition, CombatSide side, BoardRow startRow, int startColumn,
            bool isSummon, int summonerId, int finalHealth, bool countsForVictory = false, int awakeningAction = -1)
        {
            AwakeningAction = awakeningAction;
            CountsForVictory = countsForVictory;
            Id = id;
            Definition = definition;
            Side = side;
            StartRow = startRow;
            StartColumn = startColumn;
            IsSummon = isSummon;
            SummonerId = summonerId;
            FinalHealth = finalHealth;
        }

        /// <summary>Identifiant utilisé dans les événements : rang dans la liste CombatResult.Units.</summary>
        public int Id { get; }
        public UnitDefinition Definition { get; }
        public CombatSide Side { get; }
        public BoardRow StartRow { get; }
        public int StartColumn { get; }
        public int AwakeningAction { get; }
        public bool IsSummon { get; }

        /// <summary>Identifiant de l'invocateur, ou -1.</summary>
        public int SummonerId { get; }

        /// <summary>Invocation qui comptait pour la victoire (SkillEffect.Summon avec countsForVictory) ; false sinon.</summary>
        public bool CountsForVictory { get; }
        public int FinalHealth { get; }
        public bool IsAlive { get { return FinalHealth > 0; } }
    }

    public sealed class CombatResult
    {
        internal CombatResult(CombatOutcome outcome, CombatEndReason endReason, int actionCount, long endTime,
            IReadOnlyList<CombatEvent> events, IReadOnlyList<CombatUnitInfo> units,
            (bool Detour, bool Bis, bool Releve) playerTriggers, IReadOnlyList<TerrainCell> terrain)
        {
            Outcome = outcome;
            EndReason = endReason;
            ActionCount = actionCount;
            EndTime = endTime;
            Events = events;
            Units = units;
            PlayerTriggers = playerTriggers;
            Terrain = terrain;
            Fingerprint = CombatFingerprint.Compute(events);
        }

        public CombatOutcome Outcome { get; }
        public CombatEndReason EndReason { get; }

        /// <summary>Nombre d'actions d'unités jouées (les vagues du Silence ne comptent pas).</summary>
        public int ActionCount { get; }

        /// <summary>Instant (tics) de fin : dernière action ou vague, ou TimeLimit pour un nul à la limite.</summary>
        public long EndTime { get; }

        /// <summary>Charges de famille consommées côté joueur, même sans déplacement ou voisin.</summary>
        public (bool Detour, bool Bis, bool Releve) PlayerTriggers { get; }

        public IReadOnlyList<TerrainCell> Terrain { get; }
        public IReadOnlyList<CombatEvent> Events { get; }

        /// <summary>Unités du combat, invocations comprises, indexées par identifiant.</summary>
        public IReadOnlyList<CombatUnitInfo> Units { get; }

        /// <summary>Empreinte FNV-1a 64 du journal (voir CombatFingerprint).</summary>
        public ulong Fingerprint { get; }

        /// <summary>Part des PV perdus par les joueurs imputable au Silence, invocations comprises.</summary>
        public int SilencePercent()
        {
            long silence = 0, damage = 0;
            foreach (var e in Events)
            {
                if (e.HealthChange >= 0 || Units[e.Target].Side != CombatSide.Player) continue;
                damage -= e.HealthChange;
                if ((e.Flags & CombatEventFlags.Silence) != 0) silence -= e.HealthChange;
            }
            return damage == 0 ? 0 : (int)(100 * silence / damage);
        }

        /// <summary>Unités non invoquées encore debout dans un camp (pour la perte de Voile, GDD §4.7).</summary>
        public int CountSurvivors(CombatSide side)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                CombatUnitInfo unit = Units[i];
                if (unit.Side == side && !unit.IsSummon && unit.IsAlive)
                    count++;
            }

            return count;
        }
    }
}
