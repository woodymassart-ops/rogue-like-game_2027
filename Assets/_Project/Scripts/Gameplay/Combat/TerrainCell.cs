using System;
using RogueLikeGame.Gameplay.Random;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Gameplay.Combat
{
    public enum TerrainKind { None, Altar, Thorns, Mist, Spring, Frost, Embers, Rune }

    public readonly struct TerrainCell
    {
        public readonly CombatSide Side;
        public readonly BoardRow Row;
        public readonly int Column;
        public readonly TerrainKind Kind;
        public readonly HexCoord? Hex;

        public TerrainCell(CombatSide side, BoardRow row, int column, TerrainKind kind, HexCoord? hex = null)
        {
            Hex = hex;
            Side = side;
            Row = row;
            Column = column;
            Kind = kind;
        }

        public bool Matches(UnitPlacement unit) =>
            Side == unit.Side && Row == unit.Row && Column == unit.Column;

        public static TerrainKind Convert(Counter counter) => counter switch
        {
            Counter.Break or Counter.Reap or Counter.Tide => TerrainKind.Thorns,
            Counter.Drain or Counter.Assassin or Counter.Toll or Counter.Pillory or Counter.Hook => TerrainKind.Frost,
            Counter.Devour => TerrainKind.Spring,
            Counter.Guard => TerrainKind.Mist,
            Counter.Earth or Counter.Void or Counter.Column => TerrainKind.Embers,
            _ => throw new ArgumentOutOfRangeException(nameof(counter))
        };

        /// <summary>Deux terrains lisibles retenus en Acte 1 du mode Découverte (#125).</summary>
        public static readonly TerrainKind[] DiscoveryTerrains = { TerrainKind.Altar, TerrainKind.Spring };

        public static TerrainCell[] Draw(ulong seed, int round, int door, RoomKind room, int columns, Counter[] counters, bool discovery = false)
        {
            if (columns < 2) throw new ArgumentOutOfRangeException(nameof(columns));
            if (counters.Length > 3) throw new ArgumentOutOfRangeException(nameof(counters));
            var rng = new Pcg32(seed, 0).Fork(FormattableString.Invariant($"terrain/{round}/{door}/{(int)room}"));
            var cells = new TerrainCell[counters.Length == 3 || rng.NextBool() ? 3 : 2];
            TerrainKind Theme()
            {
                if (discovery) return room is RoomKind.Mystery or RoomKind.Rest ? TerrainKind.Spring : TerrainKind.Altar;
                return room switch
                {
                    RoomKind.FinalBoss or RoomKind.Elite => TerrainKind.Altar,
                    RoomKind.Mystery or RoomKind.Rest => TerrainKind.Spring,
                    RoomKind.MiniBoss => round == 7 ? TerrainKind.Embers : TerrainKind.Mist,
                    _ => round >= 15 ? (rng.NextBool() ? TerrainKind.Frost : TerrainKind.Thorns)
                        : round >= 8 ? TerrainKind.Mist : TerrainKind.Altar
                };
            }

            for (int i = 0; i < cells.Length; i++)
            {
                bool named = !discovery && i < counters.Length;
                Counter counter = named ? counters[i] : default;
                bool enemy = named ? counter is Counter.Guard or Counter.Devour : rng.NextBool();
                // Le dernier emplacement garantit la présence des deux camps.
                if (i == cells.Length - 1 && cells[0].Side == cells[i - 1].Side)
                    enemy = cells[0].Side == CombatSide.Player;
                var side = enemy ? CombatSide.Enemy : CombatSide.Player;
                var kind = named ? Convert(counter)
                    : discovery ? (rng.NextBool() ? Theme() : DiscoveryTerrains[rng.NextInt(DiscoveryTerrains.Length)])
                    : rng.NextBool() ? Theme() : (TerrainKind)(1 + rng.NextInt(7));
                var row = named && counter is Counter.Guard or Counter.Reap or Counter.Hook ? BoardRow.Back :
                    named && counter is Counter.Break or Counter.Tide ? BoardRow.Front :
                    rng.NextBool() ? BoardRow.Front : BoardRow.Back;
                int col = rng.NextInt(columns);
                while (Array.Exists(cells, x => x.Kind != TerrainKind.None && x.Side == side && x.Row == row && x.Column == col))
                    col = (col + 1) % columns;
                cells[i] = new TerrainCell(side, row, col, kind);
            }
            // Tenaille relie deux marques face à face, même dans un lot de trois.
            int index = discovery ? -1 : Array.IndexOf(counters, Counter.Column);
            if (index >= 0)
            {
                var cell = cells[index];
                int column = Array.Find(cells, other => other.Side != cell.Side).Column;
                var row = cell.Row;
                if (cells[index].Column != column && Array.Exists(cells,
                    other => other.Side == cell.Side && other.Column == column && other.Row == row))
                    row = row == BoardRow.Front ? BoardRow.Back : BoardRow.Front;
                cells[index] = new TerrainCell(cell.Side, row, column, cell.Kind);
            }
            return cells;
        }
    }
}
