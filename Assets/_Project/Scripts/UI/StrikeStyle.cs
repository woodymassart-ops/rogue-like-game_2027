using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.UI
{
    /// <summary>Forme visible d'une action : ruée de mêlée, projectile (lance, flèche, bombe, sort) ou soutien.</summary>
    public enum StrikeKind { Melee, Spear, Arrow, Bomb, Spell, Support }

    /// <summary>
    /// Choix purement visuel de la forme d'une attaque, d'après la règle de ciblage de la compétence et la place
    /// conseillée de l'unité. N'influence jamais le combat.
    /// </summary>
    public static class StrikeStyle
    {
        // Armes lancées connues ; les autres unités de l'arrière lancent un sort.
        private static readonly Dictionary<string, StrikeKind> Thrown = new Dictionary<string, StrikeKind>
        {
            { "auron", StrikeKind.Spear }, { "thierry", StrikeKind.Spear }, { "archer", StrikeKind.Arrow },
            { "crocs", StrikeKind.Bomb }, { "alchimiste", StrikeKind.Bomb }, { "brikk", StrikeKind.Bomb },
        };

        public static SkillDefinition Skill(UnitDefinition unit, SkillSlot slot) => slot switch
        {
            SkillSlot.Ultimate => unit.Ultimate,
            SkillSlot.Defensive => unit.Defensive,
            SkillSlot.Periodic => unit.Periodic,
            SkillSlot.OnDeath => unit.OnDeath,
            _ => unit.Offensive
        };

        public static bool Friendly(TargetRule rule)
        {
            string name = rule.ToString();
            return name.StartsWith("Ally") || name.StartsWith("Self");
        }

        public static bool IsMeleeFighter(UnitDefinition unit) =>
            unit != null && unit.PreferredRow != BoardRow.Back &&
            (unit.PreferredRow == BoardRow.Front || unit.Id == "orsolf-ombre" ||
                unit.Offensive?.Targeting is TargetRule.EnemyMelee or TargetRule.EnemyFrontRow);

        public static StrikeKind Of(UnitDefinition unit, SkillSlot slot, bool animatedThrow = false)
        {
            var rule = Skill(unit, slot)?.Targeting ?? TargetRule.EnemyMelee;
            if (Friendly(rule)) return StrikeKind.Support;
            bool front = IsMeleeFighter(unit);
            if (slot == SkillSlot.Offensive && front) return StrikeKind.Melee;
            if (animatedThrow && Thrown.TryGetValue(unit.Id.Replace("-elite", ""), out var projectile)) return projectile;
            if (front && (rule == TargetRule.EnemyMelee || rule == TargetRule.EnemyFrontRow)) return StrikeKind.Melee;
            if (Thrown.TryGetValue(unit.Id.Replace("-elite", ""), out var kind)) return kind;
            return front ? StrikeKind.Melee : StrikeKind.Spell;
        }
    }
}
