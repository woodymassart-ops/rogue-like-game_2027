using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>
    /// Outils partagés des tests des règles ajoutées par #035. Frise de BALANCE : V3 → 40 tics, V4 → 30, V5 → 24,
    /// V6 → 20 ; Ultime = 180 / V. Une unité d'attaque 0 sans Offensif est un mannequin qui ne frappe pas.
    /// </summary>
    internal static class CombatTestKit
    {
        public const ulong Seed = 1234;

        private static readonly SkillDefinition Idle = new SkillDefinition("Idle", SkillTrigger.EveryTurn,
            TargetRule.EnemyMelee, new[] { SkillEffect.Damage(0) });

        /// <summary>Réglages BALANCE par défaut, Silence et limite repoussés sauf demande.</summary>
        public static CombatSettings Rules(int timeLimit = 100000)
        {
            return new CombatSettings(silenceStartTime: 100000, timeLimit: timeLimit);
        }

        public static UnitDefinition Unit(string id, int health, int attack, int speed = 5, int armor = 0,
            int maxMana = 0, int startingMana = 0, SkillDefinition offensive = null, SkillDefinition defensive = null,
            SkillDefinition ultimate = null, BoardRow? preferredRow = null, SkillDefinition periodic = null,
            SkillDefinition onDeath = null, Race race = Race.Human)
        {
            if (offensive == null && attack == 0)
                offensive = Idle;
            return new UnitDefinition(id, id, race, Element.Earth, health, attack, speed, armor, maxMana, startingMana, 0,
                offensive, defensive, ultimate, preferredRow: preferredRow, periodic: periodic, onDeath: onDeath, range: 12); // Isoler les règles de tour sans trajet préalable.
        }

        /// <summary>Mannequin : PV donnés, attaque 0, vitesse 3 (agit aux tics 40, 80…).</summary>
        public static UnitDefinition Dummy(string id, int health = 100, int maxMana = 0, int startingMana = 0)
        {
            return Unit(id, health, 0, speed: 3, maxMana: maxMana, startingMana: startingMana);
        }

        public static SkillDefinition Skill(SkillTrigger trigger, TargetRule rule, params SkillEffect[] effects)
        {
            return new SkillDefinition(trigger.ToString(), trigger, rule, effects);
        }

        /// <summary>Défensif sans coût (sauf précisé) ; seuil « moitié » pour les déclencheurs de PV.</summary>
        public static SkillDefinition Defensive(SkillTrigger trigger, TargetRule rule, int cost, params SkillEffect[] effects)
        {
            bool threshold = trigger == SkillTrigger.SelfHealthAtOrBelow || trigger == SkillTrigger.AllyHealthAtOrBelow
                || trigger == SkillTrigger.AdjacentAllyHealthAtOrBelow;
            return new SkillDefinition(trigger.ToString(), trigger, rule, effects, manaCost: cost,
                thresholdNumerator: threshold ? 1 : 0, thresholdDenominator: threshold ? 2 : 0);
        }

        public static UnitPlacement Place(UnitDefinition unit, CombatSide side, BoardRow row, int column)
        {
            return new UnitPlacement(unit, side, row, column);
        }

        public static CombatResult Run(CombatSettings settings, params UnitPlacement[] placements)
        {
            return CombatSimulator.Run(new CombatSetup(placements, Seed, settings));
        }

        public static CombatResult Run(CombatSettings settings, IEnumerable<CombatStartModifier> modifiers,
            params UnitPlacement[] placements)
        {
            return CombatSimulator.Run(new CombatSetup(placements, Seed, settings, modifiers));
        }

        public static int IdOf(CombatResult result, string definitionId)
        {
            foreach (CombatUnitInfo unit in result.Units)
            {
                if (unit.Definition.Id == definitionId)
                    return unit.Id;
            }

            throw new ArgumentException($"No unit {definitionId} in the result.");
        }

        public static List<CombatEvent> OfType(CombatResult result, CombatEventType type)
        {
            var list = new List<CombatEvent>();
            foreach (CombatEvent e in result.Events)
            {
                if (e.Type == type)
                    list.Add(e);
            }

            return list;
        }

        /// <summary>Coups (Damage) portés par une unité.</summary>
        public static List<CombatEvent> HitsBy(CombatResult result, int actor)
        {
            return OfType(result, CombatEventType.Damage).FindAll(e => e.Actor == actor);
        }

        public static List<CombatEvent> SkillsOf(CombatResult result, int actor)
        {
            return OfType(result, CombatEventType.SkillUsed).FindAll(e => e.Actor == actor);
        }

        public static int[] Amounts(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Amount).ToArray();
        }

        public static int[] Targets(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Target).ToArray();
        }

        public static long[] Times(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Time).ToArray();
        }
    }
}
