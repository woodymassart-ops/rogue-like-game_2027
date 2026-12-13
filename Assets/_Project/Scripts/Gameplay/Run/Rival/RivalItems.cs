using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;
using static RogueLikeGame.Gameplay.Run.RivalTables;

namespace RogueLikeGame.Gameplay.Run
{
    internal static class RivalItems
    {
        internal static int Affinity(string item, string id, BoardRow row, bool stun, int dpt)
        {
            bool front = row == BoardRow.Front;
            return item switch
            {
                "cotte" => Tank(id) ? 100 : Support(id) ? 10 : front ? 40 : 0,
                "mantille" => !stun ? 20 : Tank(id) ? 70 : front && !Support(id) ? 30 : 0,
                "cadran" => id == "grimoire" ? 100 : id == "spectre" ? 80 : id == "alchimiste" ? 60 : 10,
                "lame" => id == "grimoire" ? 90 : id is "archer" or "fou" ? 70 : Tank(id) ? 10 : 0,
                "eperon" => dpt,
                "encensoir" => id == "alchimiste" ? 100 : id == "grimoire" ? 90 : id == "spectre" ? 80 : Tank(id) ? 20 : 0,
                "sablier" => id == "veilleur" ? 100 : id == "tour" ? 90 : id == "fou" ? 80 : 20,
                _ => 0
            };
        }

        public static void Equip(PlayerState army, List<RunUnit> team, RoundPlan line, RivalSettings settings,
            ScoutReport scout, Pcg32 items, Pcg32 choice, bool mistake)
        {
            bool random = settings.Policy == RivalPolicy.Random;
            foreach (var u in army.Units)
            {
                army.Chest.AddRange(u.Items);
                u.Items.Clear();
            }
            var ordered = team.OrderBy(u => u.Row).ThenBy(u => Array.IndexOf(Columns,u.Column)).ToList();
            int Damage(RunUnit u)
            {
                var d = settings.Lookup(u.Id);
                return d.Attack * d.Speed * (1 << (u.Stars - 1));
            }
            int max = Math.Max(1, ordered.Count == 0 ? 0 : ordered.Max(Damage));
            RunUnit Bearer(ItemDefinition item, bool shuffle, out int best)
            {
                best = -1;
                RunUnit winner = null;
                foreach (var u in ordered)
                {
                    if (u.Equipped(item.Slot) != null) continue;
                    int score = shuffle ? choice.NextInt(100000) :
                        Affinity(item.Id, u.Id, u.Row, scout.Stuns, 100 * Damage(u) / max);
                    if (score <= best) continue;
                    winner = u;
                    best = score;
                }
                return winner;
            }

            void Distribute()
            {
                foreach (var instance in army.Chest.OrderBy(i => i.InstanceId).ToArray())
                {
                    var unit = Bearer(instance.Definition, random, out _);
                    if (unit == null) continue;
                    unit.Items.Add(instance);
                    army.Chest.Remove(instance);
                }
            }
            Distribute();
            if (!line.RivalItem) return;
            var options = ManorItems.All.Where(i => i.Rarity == ItemRarity.Common).ToList();
            var draw = new ItemDefinition[3];
            for (int i = 0; i < draw.Length; i++)
            {
                int index = items.NextInt(options.Count);
                draw[i] = options[index];
                options.RemoveAt(index);
            }
            int pick = random ? choice.NextInt(3) : 0;
            if (!random && !mistake)
            {
                int best = -2;
                for (int i = 0; i < draw.Length; i++)
                {
                    Bearer(draw[i], false, out int score);
                    if (score <= best) continue;
                    best = score;
                    pick = i;
                }
            }
            army.Chest.Add(new ItemInstance { Id = draw[pick].Id, InstanceId = line.Round });
            Distribute();
        }
    }
}
