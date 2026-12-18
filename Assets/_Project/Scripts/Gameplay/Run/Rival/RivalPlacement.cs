using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;
using static RogueLikeGame.Gameplay.Run.RivalTables;

namespace RogueLikeGame.Gameplay.Run
{
    public static class RivalPlacement
    {
        private static int Order(string id) => Tank(id) ? 0 : id switch
        {
            "guerrier" or "spectre" => 1, "alchimiste" => 2, "fou" => 4, _ => 3
        };

        public static void Place(List<RunUnit> team, RoundPlan line, ScoutReport scout, Pcg32 choice,
            int mistakes = 0, System.Func<string, UnitDefinition> lookup = null)
        {
            var free = new List<(BoardRow row,int column)>();
            foreach (var row in new[] { BoardRow.Front, BoardRow.Back })
            foreach (int col in Columns)
                if (line.Hand || row != line.Chief.row || col != line.Chief.column) free.Add((row,col));

            int tankColumn = -1;
            foreach (var u in team.OrderBy(x => Order(x.Id)))
            {
                int group = Order(u.Id);
                bool close = lookup == null ? group < 2 : lookup(u.Id).Range <= 2;
                var row = close ? BoardRow.Front : BoardRow.Back;
                int index = -1;
                if (mistakes > 0)
                {
                    mistakes--;
                    index = choice.NextInt(free.Count);
                }
                else if (group == 0) index = free.IndexOf((row, scout.TopAttackFront));
                else if (group == 2) index = free.IndexOf((row, tankColumn));
                else if (group == 1 || group == 4)
                {
                    foreach (int col in group == 1 ? scout.FragileFront : scout.FragileBack)
                    {
                        index = free.IndexOf((row,col));
                        if (index >= 0) break;
                    }
                }
                if (index < 0 && close && scout.RangedThreat >= 0)
                    index = free.IndexOf((row, scout.RangedThreat));
                if (index < 0) index = free.FindIndex(c => c.row == row);
                if (index < 0) index = 0;
                (u.Row,u.Column) = free[index];
                free.RemoveAt(index);
                if (group == 0 && (tankColumn < 0 || u.Column == 2)) tankColumn = u.Column;
            }
        }
    }
}
