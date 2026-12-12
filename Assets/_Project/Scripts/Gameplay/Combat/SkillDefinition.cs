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
            int manaCost = 0, int thresholdNumerator = 0, int thresholdDenominator = 0,
            int actionInterval = 0, string targetUnitId = null, int extraTargets = 0, int charges = 1)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("A skill needs a name.", nameof(name));
            if (effects == null)
                throw new ArgumentNullException(nameof(effects));
            if (manaCost < 0)
                throw new ArgumentOutOfRangeException(nameof(manaCost), "The mana cost cannot be negative.");

            bool usesThreshold = trigger == SkillTrigger.SelfHealthAtOrBelow || trigger == SkillTrigger.AllyHealthAtOrBelow
                || trigger == SkillTrigger.AdjacentAllyHealthAtOrBelow;
            if (usesThreshold && (thresholdNumerator <= 0 || thresholdDenominator <= 0 || thresholdNumerator > thresholdDenominator))
                throw new ArgumentOutOfRangeException(nameof(thresholdNumerator),
                    "A health threshold is a fraction numerator / denominator in (0, 1].");
            if (!usesThreshold && (thresholdNumerator != 0 || thresholdDenominator != 0))
                throw new ArgumentOutOfRangeException(nameof(thresholdNumerator), "Only health triggers use a threshold.");
            if (trigger == SkillTrigger.EveryNthAction ? actionInterval <= 0 : actionInterval != 0)
                throw new ArgumentOutOfRangeException(nameof(actionInterval),
                    "Only the EveryNthAction trigger uses an action interval, which must be positive.");
            if (targeting == TargetRule.AllyWithUnitId && string.IsNullOrEmpty(targetUnitId))
                throw new ArgumentException("The AllyWithUnitId targeting needs a target unit id.", nameof(targetUnitId));

            if (extraTargets < 0)
                throw new ArgumentOutOfRangeException(nameof(extraTargets), "Extra targets cannot be negative.");
            if (charges < 1 || (charges > 1 && !IsReactionTrigger(trigger)))
                throw new ArgumentOutOfRangeException(nameof(charges), "Only a defensive skill can fire more than once.");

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
            ThresholdNumerator = thresholdNumerator;
            ThresholdDenominator = thresholdDenominator;
            ActionInterval = actionInterval;
            TargetUnitId = targetUnitId;
            ExtraTargets = extraTargets;
            Charges = charges;
        }

        public string Name { get; }
        public SkillTrigger Trigger { get; }
        public TargetRule Targeting { get; }
        public IReadOnlyList<SkillEffect> Effects { get; }

        /// <summary>Coût en mana du Défensif (l'Ultime consomme toujours toute la jauge, l'Offensif est gratuit).</summary>
        public int ManaCost { get; }

        /// <summary>Seuil inclusif des déclencheurs de PV : PV × ThresholdDenominator ≤ PVmax × ThresholdNumerator.</summary>
        public int ThresholdNumerator { get; }
        public int ThresholdDenominator { get; }

        /// <summary>EveryNthAction : N (l'action part aux actions N, 2N, 3N… de l'unité). 0 pour les autres déclencheurs.</summary>
        public int ActionInterval { get; }

        /// <summary>Ciblage AllyWithUnitId : identifiant (UnitDefinition.Id) de l'allié visé ; null sinon.</summary>
        public string TargetUnitId { get; }

        /// <summary>Vrai pour les déclencheurs de Défensif (réactions après l'action, ou immédiats pendant un coup / une Ultime).</summary>
        public bool IsReaction => IsReactionTrigger(Trigger);

        /// <summary>
        /// Voisines orthogonales de la première cible ajoutées après le ciblage (même camp qu'elle, vivantes, non
        /// charmées) : même rang d'abord, colonne la plus à gauche, puis l'autre rang (Éveil « rebond »).
        /// </summary>
        public int ExtraTargets { get; }

        /// <summary>
        /// Défensif : nombre de déclenchements par combat (1 par défaut). Après un déclenchement, la charge suivante
        /// ne s'arme qu'au prochain coup d'unité effectivement reçu (Éveil « deuxième déclenchement »).
        /// </summary>
        public int Charges { get; }

        internal static bool IsReactionTrigger(SkillTrigger trigger)
        {
            return trigger == SkillTrigger.SelfHealthAtOrBelow || trigger == SkillTrigger.FirstDamageTaken
                || trigger == SkillTrigger.AllyHealthAtOrBelow || trigger == SkillTrigger.AdjacentAllyHealthAtOrBelow
                || trigger == SkillTrigger.LethalHit || trigger == SkillTrigger.FirstHitReceived
                || trigger == SkillTrigger.FirstEnemyUltimate;
        }

        /// <summary>Copie avec d'autres ciblage, effets ou compléments (Éveils, modificateurs de départ).</summary>
        internal SkillDefinition With(TargetRule? targeting = null, IEnumerable<SkillEffect> effects = null,
            int? extraTargets = null, int? charges = null)
        {
            return new SkillDefinition(Name, Trigger, targeting ?? Targeting, effects ?? Effects, ManaCost,
                ThresholdNumerator, ThresholdDenominator, ActionInterval, TargetUnitId,
                extraTargets ?? ExtraTargets, charges ?? Charges);
        }

        /// <summary>Offensif standard : 100 % de l'Attaque sur la cible donnée par le ciblage.</summary>
        public static SkillDefinition BasicAttack(TargetRule targeting)
        {
            return new SkillDefinition("Basic attack", SkillTrigger.EveryTurn, targeting, new[] { SkillEffect.Damage(100) });
        }
    }
}
