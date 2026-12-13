using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        private static CommandResult Move(PlayerState player, RunUnit unit, Command c)
        {
            if (unit == null) return new CommandResult(CommandError.Unit, "Unité inconnue.");
            var other = player.Units.Find(x => x.OnBench == c.ToBench && x.Column == c.Column &&
                (c.ToBench || x.Row == c.Row));
            if (c.ToBench)
            {
                if (unit.Hero || c.Column < 0 || c.Column >= BenchSize) return new CommandResult(CommandError.Bench, "Place de banc invalide.");
            }
            else
            {
                int first = c.PlayerId * ColumnsPerPlayer;
                int width = ColumnsPerPlayer;
                if (c.Column < first || c.Column >= first + width ||
                    (c.Row != BoardRow.Front && c.Row != BoardRow.Back)) return new CommandResult(CommandError.Board, "Case hors plateau.");
                if (unit.OnBench && other?.Hero == true) return new CommandResult(CommandError.Bench, "Le héros reste sur le plateau.");
                if (unit.OnBench && other == null && player.Units.Count(x => !x.OnBench && !x.Hero) >= player.Rank + 1)
                    return new CommandResult(CommandError.Capacity, "Limite du plateau atteinte.");
            }
            if (other != null)
            {
                other.OnBench = unit.OnBench;
                other.Row = unit.Row;
                other.Column = unit.Column;
            }
            unit.OnBench = c.ToBench;
            unit.Row = c.ToBench ? BoardRow.Front : c.Row;
            unit.Column = c.Column;
            return Success();
        }

        // L'arrivant peut fusionner même sans place libre. À chaque palier, priorité
        // au plateau, puis avant/arrière, colonne croissante, enfin au banc.
        internal static bool FitsFusion(PlayerState player, RunUnit incoming)
        {
            var pair = Partners(player, incoming);
            if (pair.Count < 2) return true;
            var merged = pair.Append(incoming);
            var upgraded = new RunUnit { Id = incoming.Id, Stars = incoming.Stars + 1 };
            var next = Partners(player, upgraded);
            if (next.Count == 2) merged = merged.Concat(next);
            var items = merged.SelectMany(u => u.Items).ToList();
            return player.Chest.Count + items.Count - items.Select(x => x.Definition.Slot).Distinct().Count() <= ChestSize;
        }

        private static void MergeItems(PlayerState player, RunUnit survivor, params RunUnit[] others)
        {
            foreach (var item in others.Where(u => u != survivor).SelectMany(u => u.Items)
                .OrderBy(x => x.Definition.Slot).ThenBy(x => x.InstanceId))
            {
                if (survivor.Equipped(item.Definition.Slot) == null) survivor.Items.Add(item);
                else player.Chest.Add(item);
            }
        }

        private bool Receive(PlayerState player, RunUnit incoming, List<Fusion> fusions) =>
            Receive(player, incoming, fusions, Awaken, BenchSize);

        internal static bool Receive(PlayerState player, RunUnit incoming, List<Fusion> fusions,
            System.Action<RunUnit> awaken, int capacity)
        {
            var pair = Partners(player, incoming);
            if (pair.Count < 2)
            {
                int slot = 0;
                while (slot < capacity && player.Units.Any(x => x.OnBench && x.Column == slot)) slot++;
                if (slot == capacity) return false;
                incoming.OnBench = true;
                incoming.Column = slot;
                incoming.Row = BoardRow.Front;
                player.Units.Add(incoming);
                return true;
            }

            var survivor = pair[0];
            player.Units.Remove(pair[1]);
            MergeItems(player, survivor, pair[1], incoming);
            survivor.Stars++;
            awaken?.Invoke(survivor);
            fusions?.Add(new Fusion(survivor));
            pair = Partners(player, survivor);
            if (pair.Count == 2)
            {
                var best = Ordered(pair.Append(survivor)).First();
                player.Units.RemoveAll(x => x != best && (x == survivor || pair.Contains(x)));
                MergeItems(player, best, survivor, pair[0], pair[1]);
                best.Stars++;
                awaken?.Invoke(best);
                fusions?.Add(new Fusion(best));
            }
            return true;
        }

        // Chaque palier efface l'Éveil : le joueur le (re)choisit, y compris à ★★★.
        private void Awaken(RunUnit unit)
        {
            unit.Awakening = 0;
            unit.PendingAwakening = AwakeningOptions(unit.Id).Count > 0;
        }

        private static List<RunUnit> Partners(PlayerState player, RunUnit unit) =>
            Ordered(player.Units.Where(x => x != unit && !x.Hero && unit.Stars < 3 &&
                x.Id == unit.Id && x.Stars == unit.Stars)).Take(2).ToList();

        private static IOrderedEnumerable<RunUnit> Ordered(IEnumerable<RunUnit> units) =>
            units.OrderBy(x => x.OnBench).ThenBy(x => x.Row).ThenBy(x => x.Column)
                .ThenBy(x => x.InstanceId);
    }
}
