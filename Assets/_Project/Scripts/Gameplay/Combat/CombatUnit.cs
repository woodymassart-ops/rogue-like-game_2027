namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>État mutable d'une unité pendant une simulation. Interne au moteur.</summary>
    internal sealed class CombatUnit
    {
        public CombatUnit(int id, UnitDefinition definition, CombatSide side, BoardRow row, int column,
            bool isSummon, int summonerId)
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
            Health = definition.MaxHealth;
            Mana = definition.StartingMana;
        }

        public int Id { get; }
        public UnitDefinition Definition { get; }
        public CombatSide Side { get; }
        public BoardRow StartRow { get; }
        public int StartColumn { get; }
        public bool IsSummon { get; }
        public int SummonerId { get; }

        public BoardRow Row { get; set; }
        public int Column { get; set; }
        public int Health { get; set; }
        public int Shield { get; set; }
        public int Mana { get; set; }

        /// <summary>Instant de sa prochaine action sur la frise.</summary>
        public long NextActionTime { get; set; }

        /// <summary>Le Défensif n'est testé qu'une fois par combat (déclenché ou raté).</summary>
        public bool DefensiveUsed { get; set; }

        /// <summary>A reçu au moins un coup d'une unité (le Silence ne compte pas).</summary>
        public bool HasBeenHit { get; set; }

        public bool IsAlive { get { return Health > 0; } }
    }
}
