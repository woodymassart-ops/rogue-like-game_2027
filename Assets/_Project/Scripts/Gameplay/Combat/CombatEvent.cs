namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Types d'événements du journal. Valeurs figées (elles entrent dans l'empreinte).
    /// Pour chaque type : signification de Actor, Target, Value, Value2, Value3 (-1 = aucune unité).
    /// </summary>
    public enum CombatEventType
    {
        /// <summary>Value = colonnes par rang, Value2 = nombre d'unités au départ.</summary>
        CombatStarted = 0,

        /// <summary>Actor = unité, Value = camp, Value2 = rang, Value3 = colonne.</summary>
        UnitPlaced = 1,

        /// <summary>Actor = unité qui agit. Time = instant de la frise.</summary>
        TurnStarted = 2,

        /// <summary>Actor = unité étourdie qui passe son tour, Value = tours d'étourdissement restants.</summary>
        TurnSkipped = 3,

        /// <summary>Actor = lanceur, Target = première cible (ou -1), Value = SkillSlot, Value2 = nombre de cibles.</summary>
        SkillUsed = 4,

        /// <summary>
        /// Actor = source (-1 pour le Silence), Target = victime, Value = PV perdus, Value2 = absorbé par le bouclier,
        /// Value3 = PV restants, Flags = CombatEventFlags.
        /// </summary>
        Damage = 5,

        /// <summary>Actor = soigneur, Target = soigné, Value = PV rendus (après plafond), Value3 = PV après soin.</summary>
        Heal = 6,

        /// <summary>Actor = source, Target = bénéficiaire, Value = bouclier gagné, Value2 = bouclier total.</summary>
        ShieldGained = 7,

        /// <summary>Actor = source, Target = unité, Value = variation (signée), Value2 = mana après.</summary>
        ManaChanged = 8,

        /// <summary>Actor = source, Target = unité étourdie, Value = tours d'étourdissement après l'effet.</summary>
        Stunned = 9,

        /// <summary>Actor = source (-1 si aucune), Target = unité déplacée, Value = nouveau rang, Value2 = nouvelle colonne.</summary>
        PositionChanged = 10,

        /// <summary>Actor = invocateur, Target = nouvelle unité, Value = camp, Value2 = rang, Value3 = colonne.</summary>
        Summoned = 11,

        /// <summary>Actor = auteur du coup fatal (-1 pour le Silence), Target = unité hors de combat.</summary>
        UnitDied = 12,

        /// <summary>Le Silence frappe tous les combattants : Value = dégâts par unité, Value2 = numéro du coup du Silence.</summary>
        SilenceTick = 13,

        /// <summary>Value = CombatOutcome, Value2 = CombatEndReason.</summary>
        CombatEnded = 14
    }

    /// <summary>Indicateurs binaires des événements Damage.</summary>
    public static class CombatEventFlags
    {
        public const int None = 0;
        public const int Critical = 1;
        public const int Silence = 2;
    }

    /// <summary>
    /// Un événement du journal, en entiers uniquement. L'UI rejoue le combat à partir de la suite des
    /// événements ; les identifiants d'unités sont ceux de CombatResult.Units.
    /// </summary>
    public readonly struct CombatEvent
    {
        public CombatEvent(CombatEventType type, int actionIndex, long time, int actor, int target,
            int value, int value2, int value3, int flags)
        {
            Type = type;
            ActionIndex = actionIndex;
            Time = time;
            Actor = actor;
            Target = target;
            Value = value;
            Value2 = value2;
            Value3 = value3;
            Flags = flags;
        }

        public CombatEventType Type { get; }

        /// <summary>Numéro de l'action en cours (1 pour la première, 0 avant le premier tour).</summary>
        public int ActionIndex { get; }

        /// <summary>Instant sur la frise d'initiative.</summary>
        public long Time { get; }

        public int Actor { get; }
        public int Target { get; }
        public int Value { get; }
        public int Value2 { get; }
        public int Value3 { get; }
        public int Flags { get; }

        public override string ToString()
        {
            return $"#{ActionIndex} t={Time} {Type} actor={Actor} target={Target} v={Value},{Value2},{Value3} f={Flags}";
        }
    }
}
