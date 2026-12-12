using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        private static string Move(PlayerState player, RunUnit unit, Command c, int playerCount)
        {
            if (unit == null) return "Unité inconnue.";
            if (c.ToBench)
            {
                if (unit.Hero || c.Column < 0 || c.Column >= BenchSize) return "Place de banc invalide.";
            }
            else
            {
                int first = c.PlayerId * 3;
                int width = playerCount == 1 ? 4 : 3;
                if (c.Column < first || c.Column >= first + width ||
                    (c.Row != BoardRow.Front && c.Row != BoardRow.Back)) return "Case hors plateau.";
                if (unit.OnBench && player.Units.Count(x => !x.OnBench && !x.Hero) >= player.Rank + 1)
                    return "Limite du plateau atteinte.";
            }
            if (player.Units.Any(x => x.OnBench == c.ToBench && x.Column == c.Column &&
                (c.ToBench || x.Row == c.Row))) return "Case occupée.";
            unit.OnBench = c.ToBench;
            unit.Row = c.ToBench ? BoardRow.Front : c.Row;
            unit.Column = c.Column;
            return null;
        }

        // L'arrivant peut fusionner même sans place libre. À chaque palier, priorité
        // au plateau, puis avant/arrière, colonne croissante, enfin au banc.
        private static bool Receive(PlayerState player, RunUnit incoming)
        {
            var pair = Partners(player, incoming);
            if (pair.Count < 2)
            {
                int slot = 0;
                while (slot < BenchSize && player.Units.Any(x => x.OnBench && x.Column == slot)) slot++;
                if (slot == BenchSize) return false;
                incoming.OnBench = true;
                incoming.Column = slot;
                incoming.Row = BoardRow.Front;
                player.Units.Add(incoming);
                return true;
            }

            var survivor = pair[0];
            player.Units.Remove(pair[1]);
            survivor.Stars++;
            pair = Partners(player, survivor);
            if (pair.Count == 2)
            {
                var best = Ordered(pair.Append(survivor)).First();
                player.Units.RemoveAll(x => x != best && (x == survivor || pair.Contains(x)));
                best.Stars++;
            }
            return true;
        }

        private static List<RunUnit> Partners(PlayerState player, RunUnit unit) =>
            Ordered(player.Units.Where(x => x != unit && !x.Hero && unit.Stars < 3 &&
                x.Id == unit.Id && x.Stars == unit.Stars)).Take(2).ToList();

        private static IOrderedEnumerable<RunUnit> Ordered(IEnumerable<RunUnit> units) =>
            units.OrderBy(x => x.OnBench).ThenBy(x => x.Row).ThenBy(x => x.Column)
                .ThenBy(x => x.InstanceId);
    }
}
