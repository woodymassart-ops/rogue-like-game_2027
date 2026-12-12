using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Data
{
    public static class PrototypeManor
    {
        public static RunEngine CreateEngine(GameDatabase database)
        {
            // BALANCE §4. Réserve par coût de recrutement.
            int[] copies = { 0, 10, 8, 6 };
            var catalog = database.Entries.OfType<UnitData>().Where(u => u.Cost > 0)
                .Select(u => new CatalogUnit(u.ToDefinition(), u.Cost, copies[u.Cost]));
            return new RunEngine(catalog, ((UnitData)database.FindById("auron")).ToDefinition());
        }

        public static IEnumerable<(BoardRow row, int column, string id, int stars)> Wave(int round)
        {
            var cells = new List<(BoardRow, int, string, int)>();
            void Row(BoardRow row, params string[] ids)
            {
                for (int i = 0; i < ids.Length; i++)
                    if (ids[i] != null)
                        cells.Add((row, i, ids[i], 1));
            }

            const BoardRow front = BoardRow.Front, back = BoardRow.Back;
            switch (round)
            {
                case 1:
                case 2:
                    Row(front, "guerrier", "guerrier", "guerrier");
                    if (round == 2) Row(back, null, "archer", "archer");
                    break;
                case 3:
                    Row(front, "slime", "slime", "slime", "slime");
                    Row(back, null, "archer");
                    break;
                case 4:
                    Row(front, "spectre", "guerrier", "spectre", "guerrier");
                    Row(back, null, "archer", "archer");
                    break;
                case 5:
                case 6:
                    cells.Add((front, 0, "spectre", 1));
                    cells.Add((front, 1, "guerrier", 2));
                    cells.Add((front, 2, "guerrier", 2));
                    cells.Add((front, 3, round == 5 ? "slime" : "spectre", 1));
                    if (round == 5) Row(back, "archer", "alchimiste", null, "archer");
                    else Row(back, null, "ysold");
                    break;
                case >= 7: // Nouvelle tentative si le Voile tient.
                    Row(front, "pion", "tour", "pion", "pion");
                    Row(back, null, "varimas", "fou");
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(round));
            }
            return cells;
        }

        public static IEnumerable<RunEnemy> Enemies(GameDatabase database, int round)
        {
            foreach (var (row, column, id, stars) in Wave(round))
            {
                var definition = RunEngine.AtStars(((UnitData)database.FindById(id)).ToDefinition(), stars);
                // BALANCE §5. Le gardien est déjà compris dans la perte de base.
                int weight = id == "varimas" ? 0 : id == "ysold" ? 3 : stars;
                yield return new RunEnemy(new UnitPlacement(definition, CombatSide.Enemy, row, column), weight);
            }
        }
    }
}
