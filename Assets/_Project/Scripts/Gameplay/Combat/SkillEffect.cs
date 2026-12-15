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
            : this(kind, scope, percent, flat, summonUnit, 0, false, 1, SummonPlacement.NearCaster, false)
        {
        }

        private SkillEffect(EffectKind kind, EffectScope scope, int percent, int flat, UnitDefinition summonUnit,
            int statAmount, bool strongestOnly, int count, SummonPlacement placement, bool countsForVictory)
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
            StatAmount = statAmount;
            StrongestOnly = strongestOnly;
            Count = count;
            Placement = placement;
            CountsForVictory = countsForVictory;
        }

        public EffectKind Kind { get; }
        public EffectScope Scope { get; }

        /// <summary>Pourcentage entier de l'Attaque du lanceur (100 = une fois l'Attaque).</summary>
        public int Percent { get; }

        /// <summary>
        /// Montant fixe ajouté (ou tics pour Stun, points de mana pour ManaGain/ManaDrain/ManaSteal ; durée en tics pour
        /// AttackBuff/ArmorBuff/Taunt/Stealth/Charm ; nombre de coups pour NegateNextHit).
        /// </summary>
        public int Flat { get; }

        /// <summary>Unité invoquée (Summon uniquement).</summary>
        public UnitDefinition SummonUnit { get; }

        /// <summary>AttackBuff, ArmorBuff : variation signée de la caractéristique (Flat = durée en tics, 0 = permanent).</summary>
        public int StatAmount { get; }

        /// <summary>AttackBuff, ArmorBuff : non cumulable, seul le plus fort bonus et le plus fort malus comptent.</summary>
        public bool StrongestOnly { get; }

        /// <summary>Nombre d’invocations ou durée d’un effet en actions.</summary>
        public int Count { get; }

        /// <summary>Summon : choix de la case.</summary>
        public SummonPlacement Placement { get; }

        /// <summary>Summon : l'invocation compte pour la victoire (petits slimes) ; sinon, comme toute invocation, non.</summary>
        public bool CountsForVictory { get; }

        public static SkillEffect Damage(int attackPercent, int flat = 0, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.Damage, scope, attackPercent, flat, null);
        }

        /// <summary>Flat = doses, points par action ou pourcentage de vitesse. Count = actions (attaques pour Saignement).</summary>
        public static SkillEffect Lasting(EffectKind kind, int amount, int actions, EffectScope scope = EffectScope.Targets)
        {
            if (kind < EffectKind.Poison || kind > EffectKind.Freeze)
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (actions <= 0) throw new ArgumentOutOfRangeException(nameof(actions));
            return new SkillEffect(kind, scope, 0, amount, null, 0, false, actions, SummonPlacement.NearCaster, false);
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

        /// <summary>Invoque count unités, une par case libre trouvée (les suivantes échouent si le camp est plein).</summary>
        public static SkillEffect Summon(UnitDefinition unit, int count, SummonPlacement placement = SummonPlacement.NearCaster,
            bool countsForVictory = false)
        {
            if (unit == null)
                throw new ArgumentNullException(nameof(unit));
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count), "Summon at least one unit.");
            if (placement != SummonPlacement.NearCaster && placement != SummonPlacement.LeftmostFrontRow)
                throw new ArgumentOutOfRangeException(nameof(placement));
            return new SkillEffect(EffectKind.Summon, EffectScope.Self, 0, 0, unit, 0, false, count, placement, countsForVictory);
        }

        /// <summary>Attaque + amount (signé) pendant durationTicks tics, ou jusqu'à la fin du combat si 0.</summary>
        public static SkillEffect AttackBuff(int amount, int durationTicks = 0, EffectScope scope = EffectScope.Targets,
            bool strongestOnly = false)
        {
            return StatBuff(EffectKind.AttackBuff, amount, durationTicks, scope, strongestOnly);
        }

        /// <summary>Armure + amount (signé) pendant durationTicks tics, ou jusqu'à la fin du combat si 0.</summary>
        public static SkillEffect ArmorBuff(int amount, int durationTicks = 0, EffectScope scope = EffectScope.Targets,
            bool strongestOnly = false)
        {
            return StatBuff(EffectKind.ArmorBuff, amount, durationTicks, scope, strongestOnly);
        }

        /// <summary>Provocation pendant ticks tics.</summary>
        public static SkillEffect Taunt(int ticks, EffectScope scope = EffectScope.Targets)
        {
            if (ticks <= 0)
                throw new ArgumentOutOfRangeException(nameof(ticks), "A taunt lasts at least one tick.");
            return new SkillEffect(EffectKind.Taunt, scope, 0, ticks, null);
        }

        /// <summary>Cache pendant ticks tics, ou jusqu'à la prochaine action de l'unité si ticks = 0.</summary>
        public static SkillEffect Stealth(int ticks = 0, EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.Stealth, scope, 0, ticks, null);
        }

        /// <summary>Charme pendant ticks tics (voir EffectKind.Charm).</summary>
        public static SkillEffect Charm(int ticks, EffectScope scope = EffectScope.Targets)
        {
            if (ticks <= 0)
                throw new ArgumentOutOfRangeException(nameof(ticks), "A charm lasts at least one tick.");
            return new SkillEffect(EffectKind.Charm, scope, 0, ticks, null);
        }

        /// <summary>Annule les count prochains coups d'unités reçus.</summary>
        public static SkillEffect NegateNextHit(int count = 1, EffectScope scope = EffectScope.Targets)
        {
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count), "Negate at least one hit.");
            return new SkillEffect(EffectKind.NegateNextHit, scope, 0, count, null);
        }

        /// <summary>Annule les effets de la prochaine Ultime adverse qui cible l'unité.</summary>
        public static SkillEffect NegateNextUltimate(EffectScope scope = EffectScope.Targets)
        {
            return new SkillEffect(EffectKind.NegateNextUltimate, scope, 0, 1, null);
        }

        /// <summary>Le lanceur échange sa case avec la première cible vivante de son camp.</summary>
        public static SkillEffect SwapWithCaster()
        {
            return new SkillEffect(EffectKind.SwapWithCaster, EffectScope.Targets, 0, 0, null);
        }

        private static SkillEffect StatBuff(EffectKind kind, int amount, int durationTicks, EffectScope scope, bool strongestOnly)
        {
            if (amount == 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "A stat modifier cannot be zero.");
            if (durationTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(durationTicks), "The duration cannot be negative (0 = permanent).");
            return new SkillEffect(kind, scope, 0, durationTicks, null, amount, strongestOnly, 1, SummonPlacement.NearCaster, false);
        }

        /// <summary>Vrai si Flat est une durée en tics non nulle (étourdissement, statuts, modificateurs temporaires).</summary>
        public bool HasDuration =>
            Flat > 0 && (Kind == EffectKind.Stun || Kind == EffectKind.Taunt || Kind == EffectKind.Stealth
                || Kind == EffectKind.Charm || Kind == EffectKind.AttackBuff || Kind == EffectKind.ArmorBuff);

        /// <summary>Copie dont la durée est allongée de ticks (inchangée si l'effet n'a pas de durée ; plafond int).</summary>
        internal SkillEffect WithLongerDuration(int ticks)
        {
            if (!HasDuration || ticks <= 0)
                return this;
            long flat = (long)Flat + ticks;
            return new SkillEffect(Kind, Scope, Percent, flat > int.MaxValue ? int.MaxValue : (int)flat, SummonUnit,
                StatAmount, StrongestOnly, Count, Placement, CountsForVictory);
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
