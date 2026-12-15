using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.EditorTools
{
    public sealed class BalanceTeam
    {
        public sealed class Cell
        {
            public string Id { get; set; }
            public int Stars { get; set; } = 1;
        }

        private readonly Dictionary<(CombatSide, BoardRow, int), Cell> _cells =
            new Dictionary<(CombatSide, BoardRow, int), Cell>();

        public Cell At(CombatSide side, BoardRow row, int column)
        {
            var key = (side, row, column);
            if (!_cells.TryGetValue(key, out var cell)) _cells[key] = cell = new Cell();
            return cell;
        }

        public static BalanceTeam Manor(int round)
        {
            var team = new BalanceTeam();
            void Row(CombatSide side, BoardRow row, params string[] ids)
            {
                for (int i = 0; i < ids.Length; i++)
                    team.At(side, row, i).Id = ids[i];
            }

            Row(CombatSide.Player, BoardRow.Front, "thierry", "auron", "haraald", "objet-anime");
            Row(CombatSide.Player, BoardRow.Back, null, "dorchadas", "crocs");
            foreach (var cell in PrototypeManor.Wave(round))
            {
                var target = team.At(CombatSide.Enemy, cell.row, cell.column);
                target.Id = cell.id;
                target.Stars = cell.stars;
            }
            return team;
        }

        public List<UnitPlacement> Build(GameDatabase database)
        {
            var errors = database.Validate();
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            var placements = new List<UnitPlacement>();
            foreach (var pair in _cells.OrderBy(x => x.Key))
            {
                var (side, row, column) = pair.Key;
                var cell = pair.Value;
                if (cell.Id == null) continue;
                if (column < 0 || column >= database.Settings.Columns)
                    throw new InvalidOperationException("Nombre de colonnes insuffisant pour cette composition.");
                if (!(database.FindById(cell.Id) is UnitData data))
                    throw new InvalidOperationException($"Unité absente de la base « {cell.Id} ».");
                placements.Add(new UnitPlacement(Gameplay.Run.RunEngine.AtStars(data.ToDefinition(principal: cell.Id == "auron"), cell.Stars), side, row, column));
            }
            if (placements.Select(p => p.Side).Distinct().Count() != 2)
                throw new InvalidOperationException("Choisissez au moins une unité par camp.");
            return placements;
        }

    }
}
