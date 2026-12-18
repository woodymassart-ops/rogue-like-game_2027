using System;
using RogueLikeGame.Gameplay.Run;
using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>État mutable d'une unité pendant une simulation. Interne au moteur.</summary>
    internal sealed class CombatUnit
    {
        internal int HoldFrom;
        internal bool ResurrectionUsed;
        public bool InPhaseTwo { get; set; }

        private readonly List<StatModifier> _modifiers = new List<StatModifier>();
        private readonly List<SkillDefinition> _deathSkills = new List<SkillDefinition>();

        public CombatUnit(int id, UnitDefinition definition, CombatSide side, BoardRow row, int column,
            bool isSummon, int summonerId, bool countsForVictory = false)
        {
            Id = id;
            Definition = definition;
            Side = side;
            Row = row;
            Column = column;
            StartRow = row;
            StartColumn = column;
            IsSummon = isSummon;
            SummonerId = summonerId;
            CountsForVictory = countsForVictory;
            MaxHealth = definition.MaxHealth;
            Health = definition.MaxHealth;
            Mana = definition.StartingMana;
            Offensive = definition.Offensive;
            if (definition.OnDeath != null)
                _deathSkills.Add(definition.OnDeath);
        }

        public int Id { get; }
        public HexCoord Hex { get; set; }
        public HexCoord? PreviousStep;
        public int Reversals;
        public BoardRow Rank;
        public int MistCharges;
        public int Line => Hex.R;
        public UnitDefinition Definition { get; }
        public CombatSide Side { get; }
        public TerrainKind Terrain;
        public BoardRow StartRow { get; }
        internal int PendulumAttack, LastEnemyTurn = -1;
        internal int RulesMask, ReboundTriggers, AegisOverheal, CastlingTriggers;
        internal Element BonusElement;
        internal bool HasRule(ItemRule rule) => rule != ItemRule.None && (RulesMask & (1 << (int)rule)) != 0;
        internal CombatUnit Killer;
        internal LastingEffect DyingBurn, DyingPoison;
        public int StartColumn { get; }
        public bool IsSummon { get; }
        public int SummonerId { get; }

        /// <summary>Invocation qui compte quand même pour la victoire (petits slimes).</summary>
        public bool CountsForVictory { get; }

        public BoardRow Row { get; set; }
        public int Column { get; set; }

        /// <summary>PV max du combat (définition + bonus de départ).</summary>
        public int MaxHealth { get; set; }
        public int Health { get; set; }
        public int Shield { get; set; }
        public List<LastingEffect> Effects { get; } = new List<LastingEffect>();
        public long SpeedRemainder { get; set; }
        public long StunnedUntil { get; set; }
        public int Mana { get; set; }

        /// <summary>Offensif du combat (celui de la définition, éventuellement modifié au départ).</summary>
        public SkillDefinition Offensive { get; set; }

        /// <summary>Compétences à la mort (définition puis modificateurs de départ).</summary>
        public List<SkillDefinition> DeathSkills { get { return _deathSkills; } }

        /// <summary>Instant de sa prochaine action sur la frise.</summary>
        public bool Passage, NoDefense;
        public int Recovery, OffensiveMana, LowHealthMana;
        public bool NormalUltimate, HalfStun;
        public TiePriority Priority;

        public long NextActionTime { get; set; }

        /// <summary>
        /// Le Défensif n’est pas disponible : charges épuisées, raté faute de mana (fin pour le combat), ou charge
        /// suivante pas encore réarmée par un nouveau coup reçu (SkillDefinition.Charges).
        /// </summary>
        public bool DefensiveUsed
        {
            get
            {
                int charges = Definition.Defensive?.Charges ?? 1;
                return NoDefense || _defensiveUses >= charges || (_defensiveUses > 0 && !_defensiveRearmed);
            }
        }

        private int _defensiveUses;
        private bool _defensiveRearmed;

        /// <summary>Consomme une charge du Défensif ; un échec faute de mana épuise toutes les charges.</summary>
        public void ConsumeDefensive(bool failed)
        {
            _defensiveUses = failed ? int.MaxValue : _defensiveUses + 1;
            _defensiveRearmed = false;
        }

        /// <summary>Un coup d'unité reçu réarme la charge suivante du Défensif.</summary>
        public void RearmDefensive()
        {
            _defensiveRearmed = true;
        }

        /// <summary>A reçu au moins un coup d'une unité (le Silence ne compte pas).</summary>
        public bool HasBeenHit { get; set; }

        /// <summary>Actions jouées (Ultimes comprises), pour l'action périodique.</summary>
        internal int AwakeningAction = -1;
        public int ActionCount { get; set; }

        /// <summary>Tournée déjà offerte pendant ce combat.</summary>
        public bool TourneeServed { get; set; }

        /// <summary>L'action périodique est due et attend un tour sans Ultime.</summary>
        public bool PeriodicPending { get; set; }

        public long TauntUntil { get; set; }
        public long HiddenUntil { get; set; }
        public bool HiddenUntilNextAction { get; set; }
        public long CharmedUntil { get; set; }
        public int HitNegations { get; set; }
        public int UltimateWards { get; set; }

        public bool IsAlive { get { return Health > 0; } }

        public bool IsTaunting(long now) { return now < TauntUntil; }
        public bool IsHidden(long now) { return HiddenUntilNextAction || now < HiddenUntil; }
        public bool IsCharmed(long now) { return now < CharmedUntil; }

        public void AddModifier(UnitStat stat, int amount, long expiresAt, bool strongestOnly)
        {
            _modifiers.Add(new StatModifier(stat, amount, expiresAt, strongestOnly));
        }

        /// <summary>
        /// Somme des modificateurs actifs (instant &lt; fin) : les cumulables s'additionnent ; parmi les « plus fort
        /// seulement », seuls le plus grand bonus et le plus grand malus comptent.
        /// </summary>
        public long StatDelta(UnitStat stat, long now)
        {
            long sum = 0;
            int bestBonus = 0;
            int worstMalus = 0;
            foreach (StatModifier modifier in _modifiers)
            {
                if (modifier.Stat != stat || now >= modifier.ExpiresAt)
                    continue;
                if (!modifier.StrongestOnly)
                    sum += modifier.Amount;
                else if (modifier.Amount > bestBonus)
                    bestBonus = modifier.Amount;
                else if (modifier.Amount < worstMalus)
                    worstMalus = modifier.Amount;
            }

            return sum + bestBonus + worstMalus;
        }

        /// <summary>
        /// Attaque actuelle : base + modificateurs + extraDelta (malus hors rang). Sous un malus total, minimum 1
        /// (ou la base si elle vaut 0) ; sans modificateur, exactement l'attaque de la définition.
        /// </summary>
        public int GetAttack(long now, int extraDelta)
        {
            int baseAttack = Definition.Attack;
            long delta = StatDelta(UnitStat.Attack, now) + extraDelta + PendulumAttack;
            if (delta == 0)
                return baseAttack;

            long value = baseAttack + delta;
            if (delta < 0)
                value = Math.Max(Math.Min(baseAttack, 1), value);
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }

        /// <summary>Armure actuelle : base + modificateurs, minimum 0.</summary>
        public int GetArmor(long now)
        {
            long value = Definition.Armor + StatDelta(UnitStat.Armor, now);
            return value < 0 ? 0 : value > int.MaxValue ? int.MaxValue : (int)value;
        }

        private readonly struct StatModifier
        {
            public StatModifier(UnitStat stat, int amount, long expiresAt, bool strongestOnly)
            {
                Stat = stat;
                Amount = amount;
                ExpiresAt = expiresAt;
                StrongestOnly = strongestOnly;
            }

            public UnitStat Stat { get; }
            public int Amount { get; }
            public long ExpiresAt { get; }
            public bool StrongestOnly { get; }
        }
    }
}
