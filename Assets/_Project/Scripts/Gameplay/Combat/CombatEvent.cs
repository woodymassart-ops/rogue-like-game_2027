namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Types d'événements du journal. Valeurs figées (elles entrent dans l'empreinte).
    /// Pour chaque type : signification de Actor, Target et des champs nommés de CombatEvent
    /// (-1 = aucune unité). Les champs bruts Value/Value2/Value3 restent ceux hachés par l'empreinte.
    /// </summary>
    public enum CombatEventType
    {
        /// <summary>Amount = colonnes par rang, Value2 = nombre d'unités au départ.</summary>
        CombatStarted = 0,

        /// <summary>Actor = unité ; Side, Row, Column = case de départ.</summary>
        UnitPlaced = 1,

        /// <summary>Actor = unité qui agit. Time = instant de la frise.</summary>
        TurnStarted = 2,

        // 3 : réservé (ancien « tour passé », remplacé par l'étourdissement en tics).

        /// <summary>Actor = lanceur, Target = première cible (ou -1) ; Slot, TargetCount.</summary>
        SkillUsed = 4,

        /// <summary>
        /// Actor = source (-1 pour le Silence), Target = victime ; Amount = PV perdus, Absorbed = absorbé par le
        /// bouclier, After = PV restants ; Flags = CombatEventFlags.
        /// </summary>
        Damage = 5,

        /// <summary>Actor = soigneur, Target = soigné ; Amount = PV rendus (après plafond), After = PV après soin.</summary>
        Heal = 6,

        /// <summary>Actor = source, Target = bénéficiaire ; Amount = bouclier gagné, After = bouclier total.</summary>
        ShieldGained = 7,

        /// <summary>Actor = source, Target = unité ; Amount = variation signée, After = mana après.</summary>
        ManaChanged = 8,

        /// <summary>Actor = source, Target = unité étourdie ; Amount = tics ajoutés, After = nouvel instant de sa prochaine action.</summary>
        Stunned = 9,

        /// <summary>Actor = source, Target = unité déplacée ; Side, Row, Column = nouvelle case.</summary>
        PositionChanged = 10,

        /// <summary>Actor = invocateur, Target = nouvelle unité ; Side, Row, Column = sa case.</summary>
        Summoned = 11,

        /// <summary>Actor = auteur du coup fatal (-1 pour le Silence), Target = unité hors de combat.</summary>
        UnitDied = 12,

        /// <summary>Vague du Silence sur tous les combattants : Amount = dégâts par unité, WaveNumber = numéro de vague.</summary>
        SilenceTick = 13,

        /// <summary>Outcome, EndReason.</summary>
        CombatEnded = 14,

        /// <summary>
        /// Actor = unité dont le Défensif est raté faute de mana (une fois par combat) ;
        /// Amount = coût du Défensif, After = mana de l'unité à ce moment.
        /// </summary>
        DefensiveFailed = 15,

        /// <summary>
        /// Actor = source (-1 pour un bonus de départ), Target = unité ; Amount = variation signée, Stat = UnitStat (Value2),
        /// Value3 = durée en tics (0 = jusqu'à la fin du combat).
        /// </summary>
        StatChanged = 16,

        /// <summary>
        /// Actor = source, Target = unité ; Status = CombatStatus (Value), Value2 = durée en tics (Stealth : 0 = jusqu'à sa
        /// prochaine action ; HitNegation : coups ajoutés), Value3 = instant de fin (HitNegation, UltimateWard : charges totales).
        /// </summary>
        StatusApplied = 17,

        /// <summary>
        /// Actor = auteur du coup ou de l'Ultime, Target = unité protégée ; Status = charge consommée (HitNegation ou
        /// UltimateWard), Value3 = charges restantes. Le coup (ou les effets de l'Ultime sur la cible) n'a pas lieu.
        /// </summary>
        EffectNegated = 18,

        /// <summary>Actor lance l’Ultime, Target assiste, Value identifie la combinaison (UltimateCombo).</summary>
        Combo = 19,

        // Value = EffectKind. Application, changement de compteur et fin indiquent
        // en Value2 le compteur visible (maximum des durées pour les Corruptions).
        EffectApplied = 20,
        EffectUpdated = 21,
        // Value2 = variation signée de PV, Value3 = bouclier consommé.
        EffectTick = 22,
        EffectEnded = 23,
        PhaseChanged = 24,
        UltimateHeld = 25,

        /// <summary>Actor avance vers Target. Value et Value2 = q et r, Value3 = durée du pas.</summary>
        UnitMoved = 26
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
    /// Disposition fixe des champs : Value = montant / camp / emplacement, Value2 = absorbé / rang / nombre,
    /// Value3 = valeur « après » / colonne. Préférer les accesseurs nommés.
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

        /// <summary>Nombre d'actions commencées à ce moment (1 pendant la première, 0 avant).</summary>
        public int ActionIndex { get; }

        /// <summary>Instant sur la frise d'initiative, en tics.</summary>
        public long Time { get; }

        public int Actor { get; }
        public int Target { get; }
        public int Value { get; }
        public int Value2 { get; }
        public int Value3 { get; }
        public int Flags { get; }

        /// <summary>Destination de UnitMoved ou case physique de UnitPlaced, Summoned et PositionChanged.</summary>
        public HexCoord Hex => Type == CombatEventType.UnitMoved
            ? new HexCoord(Value, Value2) : new HexCoord(Flags >> 16, Flags & 65535);

        // --- Accesseurs nommés (voir CombatEventType pour les types concernés) ---

        /// <summary>Damage, Heal, ShieldGained, ManaChanged, Stunned, SilenceTick, DefensiveFailed, CombatStarted, StatChanged.</summary>
        public EffectKind Effect => (EffectKind)Value;

        // Variation effective, hors bouclier et soins excédentaires.
        public int HealthChange => Type switch
        {
            CombatEventType.Damage => -Amount,
            CombatEventType.Heal => Amount,
            CombatEventType.EffectTick => Value2,
            _ => 0
        };

        public int Amount { get { return Value; } }

        /// <summary>Damage : part absorbée par le bouclier.</summary>
        public int Absorbed { get { return Value2; } }

        /// <summary>Damage, Heal : PV après ; ShieldGained : bouclier total ; ManaChanged, DefensiveFailed : mana ; Stunned : instant.</summary>
        public int After { get { return Value3; } }

        /// <summary>SkillUsed.</summary>
        public SkillSlot Slot { get { return (SkillSlot)Value; } }

        /// <summary>SkillUsed.</summary>
        public int TargetCount { get { return Value2; } }

        /// <summary>SilenceTick.</summary>
        public int WaveNumber { get { return Value2; } }

        /// <summary>UnitPlaced, Summoned, PositionChanged.</summary>
        public CombatSide Side { get { return (CombatSide)Value; } }

        /// <summary>UnitPlaced, Summoned, PositionChanged.</summary>
        public BoardRow Row { get { return (BoardRow)Value2; } }

        /// <summary>UnitPlaced, Summoned, PositionChanged.</summary>
        public int Column { get { return Value3; } }

        /// <summary>CombatEnded.</summary>
        public CombatOutcome Outcome { get { return (CombatOutcome)Value; } }

        /// <summary>CombatEnded.</summary>
        public CombatEndReason EndReason { get { return (CombatEndReason)Value2; } }

        /// <summary>StatChanged.</summary>
        public UnitStat Stat { get { return (UnitStat)Value2; } }

        /// <summary>StatusApplied, EffectNegated.</summary>
        public CombatStatus Status { get { return (CombatStatus)Value; } }

        public override string ToString()
        {
            return $"#{ActionIndex} t={Time} {Type} actor={Actor} target={Target} v={Value},{Value2},{Value3} f={Flags}";
        }
    }
}
