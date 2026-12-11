using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Compétence immuable pilotée par les données : un déclencheur, un ciblage et une liste ordonnée d'effets.
    /// Les cibles sont choisies une seule fois au lancement ; les effets s'appliquent ensuite dans l'ordre,
    /// en sautant les cibles mortes entre-temps.
    /// </summary>
    public sealed class SkillDefinition
    {
        /// <summary>Attaque de base au corps à corps (100 % de l'Attaque), utilisée quand une unité n'a pas d'Offensif.</summary>
        public static readonly SkillDefinition BasicMeleeAttack = BasicAttack(TargetRule.EnemyMelee);

        public SkillDefinition(string name, SkillTrigger trigger, TargetRule targeting, IEnumerable<SkillEffect> effects,
            int manaCost = 0, int thresholdPercent = 0)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("A skill needs a name.", nameof(name));
            if (effects == null)
                throw new ArgumentNullException(nameof(effects));
            if (manaCost < 0)
                throw new ArgumentOutOfRangeException(nameof(manaCost), "The mana cost cannot be negative.");

            bool usesThreshold = trigger == SkillTrigger.SelfHealthBelowPercent || trigger == SkillTrigger.AllyHealthBelowPercent;
            if (usesThreshold && (thresholdPercent <= 0 || thresholdPercent > 100))
                throw new ArgumentOutOfRangeException(nameof(thresholdPercent), "A health threshold must be in [1, 100].");
            if (!usesThreshold && thresholdPercent != 0)
                throw new ArgumentOutOfRangeException(nameof(thresholdPercent), "Only health triggers use a threshold.");

            var copy = new List<SkillEffect>(effects);
            if (copy.Count == 0)
                throw new ArgumentException("A skill needs at least one effect.", nameof(effects));
            foreach (SkillEffect effect in copy)
            {
                if (effect == null)
                    throw new ArgumentException("A skill cannot contain a null effect.", nameof(effects));
            }

            Name = name;
            Trigger = trigger;
            Targeting = targeting;
            Effects = new ReadOnlyCollection<SkillEffect>(copy);
            ManaCost = manaCost;
            ThresholdPercent = thresholdPercent;
        }

        public string Name { get; }
        public SkillTrigger Trigger { get; }
        public TargetRule Targeting { get; }
        public IReadOnlyList<SkillEffect> Effects { get; }

        /// <summary>Coût en mana du Défensif (l'Ultime consomme toujours toute la jauge, l'Offensif est gratuit).</summary>
        public int ManaCost { get; }

        /// <summary>Seuil en pourcentage entier des PV max, pour les déclencheurs « sous X % ».</summary>
        public int ThresholdPercent { get; }

        public bool IsReaction
        {
            get
            {
                return Trigger == SkillTrigger.SelfHealthBelowPercent || Trigger == SkillTrigger.FirstDamageTaken
                    || Trigger == SkillTrigger.AllyHealthBelowPercent;
            }
        }

        /// <summary>Offensif standard : 100 % de l'Attaque sur la cible donnée par le ciblage.</summary>
        public static SkillDefinition BasicAttack(TargetRule targeting)
        {
            return new SkillDefinition("Basic attack", SkillTrigger.EveryTurn, targeting, new[] { SkillEffect.Damage(100) });
        }
    }
}
