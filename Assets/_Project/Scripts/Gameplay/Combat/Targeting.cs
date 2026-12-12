using System;
using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Choix des cibles selon les règles fixes du GDD §4.2. Aucun hasard : tous les départages sont explicites
    /// (écart de colonne avec le lanceur, puis colonne la plus à gauche, puis rang avant, puis identifiant).
    /// </summary>
    internal static class Targeting
    {
        public static void Select(TargetRule rule, CombatUnit caster, List<CombatUnit> units, List<CombatUnit> result)
        {
            CombatSide ally = caster.Side;
            CombatSide enemy = ally == CombatSide.Player ? CombatSide.Enemy : CombatSide.Player;
            CombatUnit primary;

            switch (rule)
            {
                case TargetRule.Self:
                    result.Add(caster);
                    break;

                case TargetRule.EnemyMelee:
                    AddIfFound(result, NearestInRow(units, caster, enemy, BoardRow.Front)
                        ?? NearestInRow(units, caster, enemy, BoardRow.Back));
                    break;

                case TargetRule.EnemyRanged:
                    AddIfFound(result, NearestAnyRow(units, caster, enemy));
                    break;

                case TargetRule.EnemyBackRowFirst:
                    AddIfFound(result, NearestInRow(units, caster, enemy, BoardRow.Back)
                        ?? NearestInRow(units, caster, enemy, BoardRow.Front));
                    break;

                case TargetRule.EnemyLowestHealth:
                    AddIfFound(result, LowestHealth(units, caster, enemy));
                    break;

                case TargetRule.EnemyFrontRow:
                    AddRow(units, enemy, BoardRow.Front, result);
                    if (result.Count == 0)
                        AddRow(units, enemy, BoardRow.Back, result);
                    break;

                case TargetRule.EnemyColumn:
                    primary = NearestAnyRow(units, caster, enemy);
                    if (primary != null)
                    {
                        foreach (CombatUnit unit in units)
                        {
                            if (IsLiving(unit, enemy) && unit.Column == primary.Column)
                                result.Add(unit);
                        }

                        SortByPosition(result, 0);
                    }
                    break;

                case TargetRule.EnemySplash:
                    primary = NearestAnyRow(units, caster, enemy);
                    if (primary != null)
                    {
                        result.Add(primary);
                        foreach (CombatUnit unit in units)
                        {
                            if (unit == primary || !IsLiving(unit, enemy))
                                continue;
                            bool sameRowNeighbour = unit.Row == primary.Row && Math.Abs(unit.Column - primary.Column) == 1;
                            bool sameColumnOtherRow = unit.Row != primary.Row && unit.Column == primary.Column;
                            if (sameRowNeighbour || sameColumnOtherRow)
                                result.Add(unit);
                        }

                        SortByPosition(result, 1);
                    }
                    break;

                case TargetRule.EnemyAll:
                    AddSide(units, enemy, result);
                    break;

                case TargetRule.AllyMostWounded:
                    AddIfFound(result, MostWounded(units, caster));
                    break;

                case TargetRule.AllyAll:
                    AddSide(units, ally, result);
                    break;

                case TargetRule.AllyFrontRow:
                    AddRow(units, ally, BoardRow.Front, result);
                    break;

                case TargetRule.SelfAndAdjacentAllies:
                    result.Add(caster);
                    foreach (CombatUnit unit in units)
                    {
                        if (unit != caster && IsLiving(unit, ally) && unit.Row == caster.Row
                            && Math.Abs(unit.Column - caster.Column) == 1)
                            result.Add(unit);
                    }

                    SortByPosition(result, 1);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown target rule.");
            }
        }

        private static bool IsLiving(CombatUnit unit, CombatSide side)
        {
            return unit.IsAlive && unit.Side == side;
        }

        private static void AddIfFound(List<CombatUnit> result, CombatUnit unit)
        {
            if (unit != null)
                result.Add(unit);
        }

        /// <summary>Vrai si a est « plus proche » que b du lanceur : écart de colonne, colonne, rang, identifiant.</summary>
        private static bool IsCloser(CombatUnit a, CombatUnit b, CombatUnit caster)
        {
            int distanceA = Math.Abs(a.Column - caster.Column);
            int distanceB = Math.Abs(b.Column - caster.Column);
            if (distanceA != distanceB)
                return distanceA < distanceB;
            if (a.Column != b.Column)
                return a.Column < b.Column;
            if (a.Row != b.Row)
                return a.Row < b.Row;
            return a.Id < b.Id;
        }

        private static CombatUnit NearestInRow(List<CombatUnit> units, CombatUnit caster, CombatSide side, BoardRow row)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (IsLiving(unit, side) && unit.Row == row && (best == null || IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        private static CombatUnit NearestAnyRow(List<CombatUnit> units, CombatUnit caster, CombatSide side)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (IsLiving(unit, side) && (best == null || IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        private static CombatUnit LowestHealth(List<CombatUnit> units, CombatUnit caster, CombatSide side)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (!IsLiving(unit, side))
                    continue;
                // Égalité (BALANCE §2.2, Nox) : colonne la plus à gauche, puis rang avant, puis identifiant.
                if (best == null || unit.Health < best.Health
                    || (unit.Health == best.Health && IsLeftThenFront(unit, best)))
                    best = unit;
            }

            return best;
        }

        private static bool IsLeftThenFront(CombatUnit a, CombatUnit b)
        {
            if (a.Column != b.Column)
                return a.Column < b.Column;
            if (a.Row != b.Row)
                return a.Row < b.Row;
            return a.Id < b.Id;
        }

        /// <summary>Plus faible PV/PVmax, comparé par produit en croix sur 64 bits (pas de division, pas de flottant).</summary>
        private static CombatUnit MostWounded(List<CombatUnit> units, CombatUnit caster)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (!IsLiving(unit, caster.Side))
                    continue;
                if (best == null)
                {
                    best = unit;
                    continue;
                }

                long left = (long)unit.Health * best.Definition.MaxHealth;
                long right = (long)best.Health * unit.Definition.MaxHealth;
                if (left < right || (left == right && IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        private static void AddRow(List<CombatUnit> units, CombatSide side, BoardRow row, List<CombatUnit> result)
        {
            int start = result.Count;
            foreach (CombatUnit unit in units)
            {
                if (IsLiving(unit, side) && unit.Row == row)
                    result.Add(unit);
            }

            SortByPosition(result, start);
        }

        private static void AddSide(List<CombatUnit> units, CombatSide side, List<CombatUnit> result)
        {
            int start = result.Count;
            foreach (CombatUnit unit in units)
            {
                if (IsLiving(unit, side))
                    result.Add(unit);
            }

            SortByPosition(result, start);
        }

        /// <summary>
        /// Tri par insertion (stable) de result[start..] dans l'ordre d'affichage : rang avant d'abord, puis colonne
        /// croissante, puis identifiant. Les positions vivantes étant uniques, l'ordre est total.
        /// </summary>
        private static void SortByPosition(List<CombatUnit> result, int start)
        {
            for (int i = start + 1; i < result.Count; i++)
            {
                CombatUnit current = result[i];
                int j = i - 1;
                while (j >= start && ComparePosition(result[j], current) > 0)
                {
                    result[j + 1] = result[j];
                    j--;
                }

                result[j + 1] = current;
            }
        }

        private static int ComparePosition(CombatUnit a, CombatUnit b)
        {
            if (a.Row != b.Row)
                return a.Row < b.Row ? -1 : 1;
            if (a.Column != b.Column)
                return a.Column < b.Column ? -1 : 1;
            return a.Id.CompareTo(b.Id);
        }
    }
}
