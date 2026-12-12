using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Éveil d'une unité fusionnée (★★, au choix parmi deux) ou Ultime transcendée (★★★). Immuable et entièrement
    /// paramétrique : il modifie une seule compétence de l'unité (Offensif, Défensif ou Ultime) avec des leviers
    /// réutilisables, sans code propre à une unité. Les leviers non renseignés sont neutres et se cumulent :
    /// - Targeting : nouvelle cible prioritaire ;
    /// - ExtraTargets : voisines supplémentaires de la première cible (rebond) ;
    /// - ExtraCharges : déclenchements supplémentaires du Défensif ;
    /// - DurationBonus : tics ajoutés à chaque effet à durée de la compétence ;
    /// - ExtraEffects : effets ajoutés à la fin (EffectScope.AdjacentAllies pour un bonus aux voisins) ;
    /// - StartingMana : mana au début du combat (plafonné à la jauge) ;
    /// - GrantedSkill : compétence complète posée si l'emplacement est vide (compétence encore descriptive).
    /// </summary>
    public sealed class AwakeningDefinition
    {
        public AwakeningDefinition(string id, string name, string description, SkillSlot slot,
            TargetRule? targeting = null, int extraTargets = 0, int extraCharges = 0, int durationBonus = 0,
            IEnumerable<SkillEffect> extraEffects = null, int startingMana = 0, SkillDefinition grantedSkill = null)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("An awakening needs an id.", nameof(id));
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("An awakening needs a name.", nameof(name));
            if (slot != SkillSlot.Offensive && slot != SkillSlot.Defensive && slot != SkillSlot.Ultimate)
                throw new ArgumentOutOfRangeException(nameof(slot), "An awakening changes the offensive, defensive or ultimate.");
            if (extraTargets < 0 || extraCharges < 0 || durationBonus < 0 || startingMana < 0)
                throw new ArgumentOutOfRangeException(nameof(extraTargets), "Awakening amounts cannot be negative.");
            if (extraCharges > 0 && slot != SkillSlot.Defensive)
                throw new ArgumentOutOfRangeException(nameof(extraCharges), "Only a defensive awakening adds charges.");
            if (grantedSkill != null && !Fits(grantedSkill, slot))
                throw new ArgumentException("The granted skill does not fit the awakening slot.", nameof(grantedSkill));

            var effects = new List<SkillEffect>(extraEffects ?? Array.Empty<SkillEffect>());
            if (effects.Contains(null))
                throw new ArgumentException("An awakening cannot contain a null effect.", nameof(extraEffects));

            Id = id;
            Name = name;
            Description = description ?? "";
            Slot = slot;
            Targeting = targeting;
            ExtraTargets = extraTargets;
            ExtraCharges = extraCharges;
            DurationBonus = durationBonus;
            ExtraEffects = new ReadOnlyCollection<SkillEffect>(effects);
            StartingMana = startingMana;
            GrantedSkill = grantedSkill;
        }

        /// <summary>Identifiant stable (par exemple « brok.1 »), pour l'interface et les icônes.</summary>
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public SkillSlot Slot { get; }
        public TargetRule? Targeting { get; }
        public int ExtraTargets { get; }
        public int ExtraCharges { get; }
        public int DurationBonus { get; }
        public IReadOnlyList<SkillEffect> ExtraEffects { get; }
        public int StartingMana { get; }
        public SkillDefinition GrantedSkill { get; }

        private static bool Fits(SkillDefinition skill, SkillSlot slot)
        {
            switch (slot)
            {
                case SkillSlot.Offensive: return skill.Trigger == SkillTrigger.EveryTurn;
                case SkillSlot.Ultimate: return skill.Trigger == SkillTrigger.ManaFull;
                default: return skill.IsReaction;
            }
        }

        /// <summary>La compétence modifiée ; null si l'emplacement est vide et que l'Éveil n'en pose aucune.</summary>
        public SkillDefinition Apply(SkillDefinition skill)
        {
            skill = skill ?? GrantedSkill;
            if (skill == null)
                return null;

            var effects = new List<SkillEffect>(skill.Effects.Count + ExtraEffects.Count);
            foreach (SkillEffect effect in skill.Effects)
                effects.Add(effect.WithLongerDuration(DurationBonus));
            foreach (SkillEffect effect in ExtraEffects)
                effects.Add(effect.WithLongerDuration(DurationBonus));
            return skill.With(Targeting, effects, skill.ExtraTargets + ExtraTargets, skill.Charges + ExtraCharges);
        }

        /// <summary>
        /// L'unité avec cet Éveil appliqué à sa compétence. Le mana de départ est plafonné à la jauge ; une Ultime
        /// posée sans jauge est ignorée, et un Défensif plus cher que la jauge aussi (contrat de UnitDefinition).
        /// </summary>
        public UnitDefinition ApplyTo(UnitDefinition unit)
        {
            if (unit == null)
                throw new ArgumentNullException(nameof(unit));

            SkillDefinition offensive = unit.Offensive, defensive = unit.Defensive, ultimate = unit.Ultimate;
            switch (Slot)
            {
                case SkillSlot.Offensive:
                    offensive = Apply(offensive);
                    break;
                case SkillSlot.Defensive:
                    var changed = Apply(defensive);
                    if (changed == null || changed.ManaCost <= unit.MaxMana)
                        defensive = changed;
                    break;
                default:
                    if (unit.MaxMana > 0)
                        ultimate = Apply(ultimate);
                    break;
            }

            long mana = Math.Min((long)unit.MaxMana, (long)unit.StartingMana + StartingMana);
            return unit.With(offensive, defensive, ultimate, (int)mana);
        }
    }
}
