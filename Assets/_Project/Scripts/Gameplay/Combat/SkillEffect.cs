using System;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Un effet élémentaire et immuable d'une compétence. Toutes les compétences sont des listes de ces
    /// effets : aucun code n'est propre à une unité. Créer les effets avec les fabriques statiques.
    /// </summary>
    public sealed class SkillEffect
    {
        private SkillEffect(EffectKind kind, EffectScope scope, int percent, int flat, UnitDefinition summonUnit)
        {
            if (percent < 0)
                throw new ArgumentOutOfRangeException(nameof(percent), "The attack percentage cannot be negative.");
            if (flat < 0)
                throw new ArgumentOutOfRangeException(nameof(flat), "The flat amount cannot be negative.");

            Kind = kind;
            Scope = scope;
            Percent = percent;
            Flat = flat;
            SummonUnit = summonUnit;
        }

        public EffectKind Kind { get; }
        public EffectScope Scope { get; }

        /// <summary>Pourcentage entier de l'Attaque du lanceur (100 = une fois l'Attaque).</summary>
        public int Percent { get; }

        /// <summary>Montant fixe ajouté (ou tics pour Stun, points de mana pour ManaGain/ManaDrain/ManaSteal).</summary>
        public int Flat { get; }

        /// <summary>Unité invoquée (Summon uniquement).</summary>
        public UnitDefinition SummonUnit { get; }

        public static SkillEffect Damage(int attackPercent, int flat = 0, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.Damage, scope, attackPercent, flat, null);
        }

        public static SkillEffect Heal(int attackPercent, int flat = 0, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.Heal, scope, attackPercent, flat, null);
        }

        public static SkillEffect Shield(int attackPercent, int flat = 0, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.Shield, scope, attackPercent, flat, null);
        }

        /// <summary>Retarde la prochaine action de la cible de ticks tics (cumulable).</summary>
        public static SkillEffect Stun(int ticks, EffectScope scope = EffectScope.Targets)
        {
            if (ticks <= 0)
                throw new ArgumentOutOfRangeException(nameof(ticks), "A stun lasts at least one tick.");
            return new SkillEffect(EffectKind.Stun, scope, 0, ticks, null);
        }

        public static SkillEffect ManaGain(int amount, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.ManaGain, scope, 0, amount, null);
        }

        public static SkillEffect ManaDrain(int amount, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.ManaDrain, scope, 0, amount, null);
        }

        /// <summary>Vole jusqu'à amount points de mana à la cible au profit du lanceur.</summary>
        public static SkillEffect ManaSteal(int amount)
        {
            return new SkillEffect(EffectKind.ManaSteal, EffectScope.Targets, 0, amount, null);
        }

        public static SkillEffect SwapRows(EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.SwapRows, scope, 0, 0, null);
        }

        /// <summary>Invoque une unité dans le camp du lanceur (ignore le ciblage).</summary>
        public static SkillEffect Summon(UnitDefinition unit)
        {
            if (unit == null)
                throw new ArgumentNullException(nameof(unit));
            return new SkillEffect(EffectKind.Summon, EffectScope.Self, 0, 0, unit);
        }

        /// <summary>
        /// Montant de Damage, Heal ou Shield : attack × Percent / 100 + Flat. Division entière
        /// (arrondi vers le bas, toutes les valeurs étant positives), calcul en 64 bits puis plafonné à int.MaxValue.
        /// </summary>
        internal int ComputeAmount(int attack)
        {
            long amount = (long)attack * Percent / 100 + Flat;
            return amount > int.MaxValue ? int.MaxValue : (int)amount;
        }
    }
}
