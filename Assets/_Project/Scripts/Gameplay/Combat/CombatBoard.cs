namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Coordonnées axiales, rectangle décalé à droite sur les lignes impaires.</summary>
    public readonly struct HexCoord
    {
        public readonly int Q, R;
        public HexCoord(int q, int r) { Q = q; R = r; }
        public int X => Q + R / 2;
        public static HexCoord At(int x, int line) => new HexCoord(x - line / 2, line);
        public int Distance(HexCoord b)
        {
            int q = Q - b.Q, r = R - b.R;
            return (System.Math.Abs(q) + System.Math.Abs(r) + System.Math.Abs(q + r)) / 2;
        }

        public bool InRing(HexCoord other, int radius = 1) => Distance(other) == radius;
        public bool SameLine(HexCoord other) => R == other.R;

        // Cône de 120° orienté vers le camp opposé, bords inclus.
        public bool InArc(HexCoord other, CombatSide side)
        {
            int advance = 2 * (other.Q - Q) + other.R - R;
            if (side == CombatSide.Enemy) advance = -advance;
            return advance > 0 && advance >= System.Math.Abs(other.R - R);
        }

        public HexCoord PushPull(CombatSide side, bool pull) =>
            new HexCoord(Q + ((side == CombatSide.Player) == pull ? 1 : -1), R);

        internal int Packed => (Q << 16) | R;
    }

    /// <summary>Les adresses de préparation restent disponibles pour les objets, invocations et échanges.
    /// Seul le tableau physique partagé par les deux camps décide de la circulation.</summary>
    internal sealed class CombatBoard
    {
        private readonly CombatUnit[,] _arena;
        private readonly HexCoord[] _queue;
        private readonly HexCoord[,] _first;
        private readonly bool[,] _seen;
        private static readonly HexCoord[] Directions = {
            new HexCoord(1, 0), new HexCoord(-1, 0), new HexCoord(1, -1),
            new HexCoord(-1, 1), new HexCoord(0, -1), new HexCoord(0, 1)
        };

        private int Width => _arena.GetLength(0);
        private int Height => _arena.GetLength(1);

        private bool Free(HexCoord h) => Contains(h) && At(h) == null;

        public bool Contains(HexCoord h) => h.R >= 0 && h.R < Height && h.X >= 0 && h.X < Width;
        public CombatUnit At(HexCoord h) => _arena[h.X, h.R];

        // Distance d'abord, puis arc demandé. Départage stable par x et ligne.
        public HexCoord NearestFree(HexCoord origin, CombatSide side, bool forward,
            System.Collections.Generic.List<TerrainCell> reserved = null)
        {
            int best = int.MaxValue;
            HexCoord choice = default;
            for (int x = 0; x < Width; x++)
                for (int r = 0; r < Height; r++)
                {
                    var h = HexCoord.At(x, r);
                    if (!Free(h) || (reserved != null && reserved.Exists(t => t.Hex.Value.Distance(h) == 0))) continue;
                    int score = 2 * origin.Distance(h) + (origin.InArc(h, side) == forward ? 0 : 1);
                    if (score < best) { choice = h; best = score; }
                }
            if (best == int.MaxValue) throw new System.InvalidOperationException("Arena full");
            return choice;
        }

        public HexCoord FirstFreeFront(CombatSide side, HexCoord fallback)
        {
            for (int line = 0; line < Height; line++)
            {
                var cell = HexCoord.At(side == CombatSide.Player ? 1 : Width - 2, line);
                if (Free(cell)) return cell;
            }
            return NearestFree(fallback, side, true);
        }

        public HexCoord Home(CombatSide side, BoardRow row, int column) => Home(side, row, column, Columns);

        internal static HexCoord Home(CombatSide side, BoardRow row, int column, int columns)
        {
            int x = row == BoardRow.Front ? 1 : 0;
            if (side == CombatSide.Enemy) x = (columns == 10 ? 7 : 5) - x;
            return HexCoord.At(x, columns == 10 ? column / 5 * 3 + column % 5 / 2 : column);
        }

        private HexCoord Deployment(CombatUnit unit)
        {
            var preferred = Home(unit.Side, unit.Row, unit.Column);
            int x = preferred.X, start = preferred.R;
            if (Free(preferred)) return preferred;

            // Conserver le siège puis le rang. Les renforts débordent au plus près si le camp est plein.
            int best = int.MaxValue;
            HexCoord choice = default;
            for (int i = 0; i < Width; i++)
                for (int j = 0; j < Height; j++)
                {
                    var h = HexCoord.At(i, j);
                    if (!Free(h)) continue;
                    bool home = unit.Side == CombatSide.Player ? i < 2 : i >= Width - 2;
                    int score = h.Distance(preferred) + (home ? 0 : 100)
                        + (Columns == 10 && j / 3 != start / 3 ? 40 : 0) + (i == x ? 0 : 10);
                    if (score < best) { choice = h; best = score; }
                }
            if (best == int.MaxValue) throw new System.InvalidOperationException("Arena full");
            return choice;
        }

        // BFS en ordre fixe. Le premier pas est réservé immédiatement, même à tic égal.
        public bool Step(CombatUnit actor, CombatUnit target, bool breakPursuit)
        {
            System.Array.Clear(_seen, 0, _seen.Length);
            var origin = actor.Hex;
            _queue[0] = origin;
            _seen[origin.X, origin.R] = true;
            int tail = 1;
            for (int head = 0; head < tail; head++)
            {
                var cell = _queue[head];
                foreach (var dir in Directions)
                {
                    var next = new HexCoord(cell.Q + dir.Q, cell.R + dir.R);
                    if (!Free(next) || _seen[next.X, next.R]) continue;
                    // Après un aller-retour répété, chercher une autre sortie. Autoriser le retour
                    // si ce pas suffit à attaquer ou si le combat entier manque de contact.
                    if (!breakPursuit && head == 0 && actor.Reversals >= 2 && actor.PreviousStep?.Distance(next) == 0 &&
                        next.Distance(target.Hex) > actor.Definition.Range) continue;
                    var first = head == 0 ? next : _first[cell.X, cell.R];
                    if (next.Distance(target.Hex) <= actor.Definition.Range)
                    {
                        _arena[origin.X, origin.R] = null;
                        actor.Reversals = actor.PreviousStep?.Distance(first) == 0 ? actor.Reversals + 1 : 0;
                        actor.PreviousStep = origin;
                        Occupy(actor, first);
                        return true;
                    }
                    _seen[next.X, next.R] = true;
                    _first[next.X, next.R] = first;
                    _queue[tail++] = next;
                }
            }
            return false;
        }

        private void Occupy(CombatUnit unit, HexCoord h)
        {
            unit.Hex = h;
            unit.Rank = h.X == (unit.Side == CombatSide.Player ? 0 : Width - 1) ? BoardRow.Back : BoardRow.Front;
            _arena[h.X, h.R] = unit;
        }

        private readonly CombatUnit[,,] _cells;

        public CombatBoard(int columns)
        {
            Columns = columns;
            int w = columns == 10 ? 8 : 6, h = columns == 10 ? 6 : System.Math.Max(5, columns);
            _arena = new CombatUnit[w, h];
            _first = new HexCoord[w, h];
            _queue = new HexCoord[w * h];
            _seen = new bool[w, h];
            _cells = new CombatUnit[2, 2, columns];
        }

        public int Columns { get; }

        public CombatUnit Get(CombatSide side, BoardRow row, int column)
        {
            return _cells[(int)side, (int)row, column];
        }

        public void Place(CombatUnit unit, BoardRow row, int column, HexCoord? position = null)
        {
            unit.Row = row;
            unit.Column = column;
            Occupy(unit, position ?? Deployment(unit));
            _cells[(int)unit.Side, (int)row, column] = unit;
        }

        public void Remove(CombatUnit unit)
        {
            if (_arena[unit.Hex.X, unit.Hex.R] == unit) _arena[unit.Hex.X, unit.Hex.R] = null;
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
