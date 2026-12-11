using System;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Une unité posée sur une case du plateau au début du combat.</summary>
    public sealed class UnitPlacement
    {
        public UnitPlacement(UnitDefinition definition, CombatSide side, BoardRow row, int column)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            if (side != CombatSide.Player && side != CombatSide.Enemy)
                throw new ArgumentOutOfRangeException(nameof(side));
            if (row != BoardRow.Front && row != BoardRow.Back)
                throw new ArgumentOutOfRangeException(nameof(row));

            Definition = definition;
            Side = side;
            Row = row;
            Column = column;
        }

        public UnitDefinition Definition { get; }
        public CombatSide Side { get; }
        public BoardRow Row { get; }

        /// <summary>Colonne de 0 (gauche) à Columns - 1 ; la colonne c fait face à la colonne c adverse.</summary>
        public int Column { get; }
    }
}
