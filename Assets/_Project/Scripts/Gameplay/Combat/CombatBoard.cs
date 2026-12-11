namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Occupation des cases : 2 camps × 2 rangs × N colonnes. Seules les unités vivantes occupent une case.
    /// Interne au moteur (la validation du placement initial est faite par CombatSetup).
    /// </summary>
    internal sealed class CombatBoard
    {
        private readonly CombatUnit[,,] _cells;

        public CombatBoard(int columns)
        {
            Columns = columns;
            _cells = new CombatUnit[2, 2, columns];
        }

        public int Columns { get; }

        public CombatUnit Get(CombatSide side, BoardRow row, int column)
        {
            return _cells[(int)side, (int)row, column];
        }

        public void Place(CombatUnit unit, BoardRow row, int column)
        {
            unit.Row = row;
            unit.Column = column;
            _cells[(int)unit.Side, (int)row, column] = unit;
        }

        public void Remove(CombatUnit unit)
        {
            if (_cells[(int)unit.Side, (int)unit.Row, unit.Column] == unit)
                _cells[(int)unit.Side, (int)unit.Row, unit.Column] = null;
        }

        /// <summary>
        /// Case libre la plus proche de la colonne donnée : d'abord dans le rang préféré, puis dans l'autre ;
        /// à écart égal, la colonne la plus à gauche. Renvoie false si le camp est plein.
        /// </summary>
        public bool TryFindFreeCell(CombatSide side, BoardRow preferredRow, int nearColumn, out BoardRow row, out int column)
        {
            BoardRow[] rows = { preferredRow, preferredRow == BoardRow.Front ? BoardRow.Back : BoardRow.Front };
            foreach (BoardRow candidateRow in rows)
            {
                for (int distance = 0; distance < Columns; distance++)
                {
                    int left = nearColumn - distance;
                    if (left >= 0 && Get(side, candidateRow, left) == null)
                    {
                        row = candidateRow;
                        column = left;
                        return true;
                    }

                    int right = nearColumn + distance;
                    if (distance > 0 && right < Columns && Get(side, candidateRow, right) == null)
                    {
                        row = candidateRow;
                        column = right;
                        return true;
                    }
                }
            }

            row = BoardRow.Front;
            column = -1;
            return false;
        }
    }
}
