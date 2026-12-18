using System;
using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Choix des cibles selon les règles fixes du GDD §4.2. Aucun hasard : tous les départages sont explicites
    /// (écart de colonne avec le lanceur, puis colonne la plus à gauche, puis rang avant, puis identifiant).
    /// Statuts (BALANCE §2.2 et §6.3) :
    /// - une unité charmée n'est ciblable par personne (zones comprises) et, quand elle lance, ses camps sont inversés ;
    /// - les règles ennemies à cible unique visent d'abord un ennemi qui provoque (le plus proche s'il y en a plusieurs) ;
    /// - sinon elles ignorent les ennemis cachés, sauf s'il n'existe aucune autre cible ; les zones touchent les cachés.
    /// </summary>
    public static class Targeting
    {
        /// <summary>
        /// Première cible de l'Offensif de source face à wave, au début du combat (sans statut ni modificateur de départ).
        /// Pour la ligne de mire de l'interface ; null si aucune cible adverse.
        /// </summary>
        public static UnitPlacement FirstTarget(UnitPlacement source, IEnumerable<UnitPlacement> wave)
        {
            CombatUnit Spawn(UnitPlacement p, int id) =>
                new CombatUnit(id, p.Definition, p.Side, p.Row, p.Column, false, -1);
            var cells = new List<UnitPlacement>(wave);
            var units = new List<CombatUnit>();
            foreach (var cell in cells) units.Add(Spawn(cell, units.Count));
            var caster = Spawn(source, units.Count);
            units.Add(caster);
            var targets = new List<CombatUnit>();
            Select(caster.Offensive, caster, units, targets, 0);
            return targets.Count == 0 || targets[0] == caster ? null : cells[targets[0].Id];
        }

        internal static void Select(SkillDefinition skill, CombatUnit caster, List<CombatUnit> units, List<CombatUnit> result,
            long now)
        {
            TargetRule rule = skill.Targeting;
            CombatSide ally = caster.Side;
            CombatSide enemy = ally == CombatSide.Player ? CombatSide.Enemy : CombatSide.Player;
            if (caster.IsCharmed(now))
            {
                // Charme : ciblage inversé, appliqué à son propre camp.
                CombatSide swap = ally;
                ally = enemy;
                enemy = swap;
            }

            var allies = new Filter(ally, now, true);
            var foes = new Filter(enemy, now, true);
            CombatUnit primary;

            switch (rule)
            {
                case TargetRule.Self:
                    result.Add(caster);
                    break;

                case TargetRule.EnemyMelee:
                case TargetRule.EnemyRanged:
                case TargetRule.EnemyBackRowFirst:
                case TargetRule.EnemyLowestHealth:
                case TargetRule.EnemyHighestMana:
                case TargetRule.EnemyIsolated:
                case TargetRule.EnemyHighestAttack:
                case TargetRule.EnemyBackRowLowestHealth:
                    AddIfFound(result, SingleFoe(rule, caster, units, enemy, now));
                    break;

                case TargetRule.EnemyFrontOnly:
                case TargetRule.EnemyFrontRow:
                    AddRow(units, foes, BoardRow.Front, result);
                    if (result.Count == 0 && rule == TargetRule.EnemyFrontRow)
                        AddRow(units, foes, BoardRow.Back, result);
                    break;

                case TargetRule.EnemyTwoColumns:
                case TargetRule.EnemyColumn:
                case TargetRule.EnemyRangedColumn:
                    primary = rule == TargetRule.EnemyRangedColumn
                        ? SingleFoe(TargetRule.EnemyRanged, caster, units, enemy, now)
                        : NearestAnyRow(units, caster, foes);
                    if (primary != null)
                    {
                        int secondColumn = -1;
                        if (rule == TargetRule.EnemyTwoColumns)
                            foreach (var other in units)
                                if (foes.Accepts(other) && other.Column != primary.Column &&
                                    (secondColumn < 0 || Math.Abs(other.Column - primary.Column) < Math.Abs(secondColumn - primary.Column) ||
                                     (Math.Abs(other.Column - primary.Column) == Math.Abs(secondColumn - primary.Column) && other.Column < secondColumn)))
                                    secondColumn = other.Column;
                        foreach (CombatUnit unit in units)
                        {
                            if (foes.Accepts(unit) && (unit.Column == primary.Column ||
                                (rule == TargetRule.EnemyTwoColumns && unit.Column == secondColumn)))
                                result.Add(unit);
                        }

                        SortByPosition(result, 0);
                    }
                    break;

                case TargetRule.EnemySplash:
                    primary = NearestAnyRow(units, caster, foes);
                    if (primary != null)
                    {
                        result.Add(primary);
                        foreach (CombatUnit unit in units)
                        {
                            if (unit != primary && foes.Accepts(unit) && AreOrthogonalNeighbours(unit, primary))
                                result.Add(unit);
                        }

                        SortByPosition(result, 1);
                    }
                    break;

                case TargetRule.EnemyBehindShieldedFront:
                    // Photographier les colonnes avant le don de bouclier de Dalleva.
                    foreach (var guard in units)
                    {
                        if (!allies.Accepts(guard) || guard.Row != BoardRow.Front || guard.Shield <= 0) continue;
                        CombatUnit first = null;
                        foreach (var foe in units)
                            if (foes.Accepts(foe) && foe.Column == guard.Column &&
                                (first == null || foe.Row == BoardRow.Front)) first = foe;
                        AddIfFound(result, first);
                    }
                    SortByPosition(result, 0);
                    break;

                case TargetRule.EnemyAll:
                    AddSide(units, foes, result);
                    break;

                case TargetRule.AllyMostWounded:
                    AddIfFound(result, MostWounded(units, caster, allies));
                    break;

                case TargetRule.AllyAll:
                    AddSide(units, allies, result);
                    break;

                case TargetRule.AllyFrontRow:
                    AddRow(units, allies, BoardRow.Front, result);
                    break;

                case TargetRule.SelfAndAdjacentAllies:
                    result.Add(caster);
                    foreach (CombatUnit unit in units)
                    {
                        if (unit != caster && allies.Accepts(unit) && unit.Row == caster.Row
                            && Math.Abs(unit.Column - caster.Column) == 1)
                            result.Add(unit);
                    }

                    SortByPosition(result, 1);
                    break;

                case TargetRule.AllyMostHealthLost:
                    AddIfFound(result, MostHealthLost(units, caster, allies));
                    break;

                case TargetRule.AdjacentAllyMostHealthLost:
                    AddIfFound(result, MostWoundedNeighbour(units, caster, allies));
                    break;

                case TargetRule.AllyWithUnitId:
                {
                    CombatUnit best = null;
                    foreach (CombatUnit unit in units)
                    {
                        if (unit != caster && allies.Accepts(unit) && unit.Definition.Id == skill.TargetUnitId
                            && (best == null || IsCloser(unit, best, caster)))
                            best = unit;
                    }

                    AddIfFound(result, best);
                    break;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown target rule.");
            }

            if (skill.ExtraTargets > 0 && result.Count > 0)
                AddNeighbours(result, units, skill.ExtraTargets, now);
        }

        /// <summary>Ajoute jusqu'à count voisines orthogonales de la première cible : même rang d'abord, puis gauche.</summary>
        private static void AddNeighbours(List<CombatUnit> result, List<CombatUnit> units, int count, long now)
        {
            CombatUnit primary = result[0];
            var side = new Filter(primary.Side, now, true);
            var extra = new List<CombatUnit>();
            foreach (CombatUnit unit in units)
            {
                if (side.Accepts(unit) && AreOrthogonalNeighbours(unit, primary) && !result.Contains(unit))
                    extra.Add(unit);
            }

            extra.Sort((a, b) => a.Row != b.Row ? (a.Row == primary.Row ? -1 : 1) : a.Column.CompareTo(b.Column));
            for (int i = 0; i < extra.Count && i < count; i++)
                result.Add(extra[i]);
        }

        /// <summary>Unité vivante d'un camp, non charmée, et non cachée sauf si AllowHidden.</summary>
        private readonly struct Filter
        {
            public Filter(CombatSide side, long now, bool allowHidden)
            {
                Side = side;
                Now = now;
                AllowHidden = allowHidden;
            }

            public CombatSide Side { get; }
            public long Now { get; }
            public bool AllowHidden { get; }

            public bool Accepts(CombatUnit unit)
            {
                return unit.IsAlive && unit.Side == Side && !unit.IsCharmed(Now) && (AllowHidden || !unit.IsHidden(Now));
            }
        }

        /// <summary>Provocation d'abord ; sinon la règle sans les cachés, puis avec eux s'il n'y avait aucune cible.</summary>
        private static CombatUnit SingleFoe(TargetRule rule, CombatUnit caster, List<CombatUnit> units, CombatSide enemy, long now)
        {
            var any = new Filter(enemy, now, true);
            CombatUnit taunter = null;
            foreach (CombatUnit unit in units)
            {
                if (any.Accepts(unit) && unit.IsTaunting(now) && (taunter == null || IsCloser(unit, taunter, caster)))
                    taunter = unit;
            }

            if (taunter != null)
                return taunter;

            return SingleFoeRule(rule, caster, units, new Filter(enemy, now, false))
                ?? SingleFoeRule(rule, caster, units, any);
        }

        private static CombatUnit SingleFoeRule(TargetRule rule, CombatUnit caster, List<CombatUnit> units, Filter foes)
        {
            switch (rule)
            {
                case TargetRule.EnemyMelee:
                    return NearestInRow(units, caster, foes, BoardRow.Front) ?? NearestInRow(units, caster, foes, BoardRow.Back);

                case TargetRule.EnemyRanged:
                    return NearestAnyRow(units, caster, foes);

                case TargetRule.EnemyBackRowFirst:
                    return NearestInRow(units, caster, foes, BoardRow.Back) ?? NearestInRow(units, caster, foes, BoardRow.Front);

                case TargetRule.EnemyLowestHealth:
                    return LowestHealth(units, foes, null, false);

                case TargetRule.EnemyBackRowLowestHealth:
                    return LowestHealth(units, foes, BoardRow.Back, false) ?? LowestHealth(units, foes, null, false);

                case TargetRule.EnemyIsolated:
                    return LowestHealth(units, foes, null, true) ?? LowestHealth(units, foes, null, false);

                case TargetRule.EnemyHighestMana:
                {
                    CombatUnit best = null;
                    foreach (CombatUnit unit in units)
                    {
                        if (foes.Accepts(unit) && (best == null || unit.Mana > best.Mana
                            || (unit.Mana == best.Mana && IsLeftThenFront(unit, best))))
                            best = unit;
                    }

                    // BALANCE §2.2 (Voile noir) : si personne n'a de mana, la cible en face.
                    return best != null && best.Mana > 0 ? best : NearestAnyRow(units, caster, foes);
                }

                case TargetRule.EnemyHighestAttack:
                {
                    CombatUnit best = null;
                    int bestAttack = 0;
                    foreach (CombatUnit unit in units)
                    {
                        if (!foes.Accepts(unit))
                            continue;
                        int attack = unit.GetAttack(foes.Now, 0);
                        if (best == null || attack > bestAttack || (attack == bestAttack && IsLeftThenFront(unit, best)))
                        {
                            best = unit;
                            bestAttack = attack;
                        }
                    }

                    return best;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, "Not a single enemy target rule.");
            }
        }

        private static void AddIfFound(List<CombatUnit> result, CombatUnit unit)
        {
            if (unit != null)
                result.Add(unit);
        }

        /// <summary>Gauche, droite (même rang) ou autre rang de la même colonne.</summary>
        internal static bool AreOrthogonalNeighbours(CombatUnit a, CombatUnit b)
        {
            return a.Row == b.Row ? Math.Abs(a.Column - b.Column) == 1 : a.Column == b.Column;
        }

        /// <summary>Aucun allié vivant et non charmé de son camp sur une case orthogonalement voisine.</summary>
        private static bool IsIsolated(CombatUnit unit, List<CombatUnit> units, long now)
        {
            foreach (CombatUnit other in units)
            {
                if (other != unit && other.IsAlive && other.Side == unit.Side && !other.IsCharmed(now)
                    && AreOrthogonalNeighbours(other, unit))
                    return false;
            }

            return true;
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

        private static CombatUnit NearestInRow(List<CombatUnit> units, CombatUnit caster, Filter filter, BoardRow row)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (filter.Accepts(unit) && unit.Row == row && (best == null || IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        private static CombatUnit NearestAnyRow(List<CombatUnit> units, CombatUnit caster, Filter filter)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (filter.Accepts(unit) && (best == null || IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        /// <summary>Moins de PV actuels, éventuellement limité à un rang ou aux unités isolées.</summary>
        private static CombatUnit LowestHealth(List<CombatUnit> units, Filter filter, BoardRow? row, bool isolatedOnly)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (!filter.Accepts(unit) || (row.HasValue && unit.Row != row.Value)
                    || (isolatedOnly && !IsIsolated(unit, units, filter.Now)))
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
        private static CombatUnit MostWounded(List<CombatUnit> units, CombatUnit caster, Filter filter)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (!filter.Accepts(unit))
                    continue;
                if (best == null)
                {
                    best = unit;
                    continue;
                }

                long left = (long)unit.Health * best.MaxHealth;
                long right = (long)best.Health * unit.MaxHealth;
                if (left < right || (left == right && IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        /// <summary>Plus de PV perdus (PVmax − PV), départage : le plus proche du lanceur.</summary>
        private static CombatUnit MostHealthLost(List<CombatUnit> units, CombatUnit caster, Filter filter)
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in units)
            {
                if (!filter.Accepts(unit))
                    continue;
                int lost = unit.MaxHealth - unit.Health;
                int bestLost = best == null ? 0 : best.MaxHealth - best.Health;
                if (best == null || lost > bestLost || (lost == bestLost && IsCloser(unit, best, caster)))
                    best = unit;
            }

            return best;
        }

        /// <summary>Voisin de rang (±1 colonne) qui a perdu le plus de PV (égalité : à gauche) ; à défaut, l'allié de l'autre rang.</summary>
        private static CombatUnit MostWoundedNeighbour(List<CombatUnit> units, CombatUnit caster, Filter filter)
        {
            CombatUnit best = null;
            CombatUnit otherRow = null;
            foreach (CombatUnit unit in units)
            {
                if (unit == caster || !filter.Accepts(unit))
                    continue;
                if (unit.Row != caster.Row)
                {
                    if (unit.Column == caster.Column)
                        otherRow = unit;
                    continue;
                }

                if (Math.Abs(unit.Column - caster.Column) != 1)
                    continue;
                int lost = unit.MaxHealth - unit.Health;
                int bestLost = best == null ? 0 : best.MaxHealth - best.Health;
                if (best == null || lost > bestLost || (lost == bestLost && unit.Column < best.Column))
                    best = unit;
            }

            return best ?? otherRow;
        }

        private static void AddRow(List<CombatUnit> units, Filter filter, BoardRow row, List<CombatUnit> result)
        {
            int start = result.Count;
            foreach (CombatUnit unit in units)
            {
                if (filter.Accepts(unit) && unit.Row == row)
                    result.Add(unit);
            }

            SortByPosition(result, start);
        }

        private static void AddSide(List<CombatUnit> units, Filter filter, List<CombatUnit> result)
        {
            int start = result.Count;
            foreach (CombatUnit unit in units)
            {
                if (filter.Accepts(unit))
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
