using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed class ScoutReport
    {
        public readonly List<int> FragileBack = new List<int>(), FragileFront = new List<int>();
        public int ManaReliant, Wall, TopAttackFront = -1;
        public bool Stuns;
        public int RangedThreat = -1;

        internal (int bonus, RivalSignal signal) Adapt(string id) => id switch
        {
            "fou" when FragileBack.Count >= 2 => (60, RivalSignal.Back),
            "spectre" or "grimoire" when ManaReliant >= 3 => (50, RivalSignal.Mana),
            "alchimiste" or "archer" when Wall >= 3 => (40, RivalSignal.Wall),
            _ => default
        };
    }

    public static class RivalScout
    {
        public static ScoutReport Read(RunEngine engine, RunState state, int player, int interest = 0)
        {
            var report = new ScoutReport();
            var visible = new List<(int hp, int col, BoardRow row)>();
            int best = -1, ranged = -1;
            foreach (var unit in state.Players[player].Units.Where(u => !u.OnBench).OrderBy(u => u.Column))
            {
                var d = engine.DefinitionOf(unit, player);
                var (attack, health, armor, _) = RunEngine.Equipment(unit.Id,
                    unit.Items.Select(i => (i.InstanceId, engine.ItemById(i.Id).Effects)));
                if (d.Ultimate != null && d.MaxMana >= 60) report.ManaReliant++;
                if (d.Ultimate?.Effects.Any(e => e.Kind == EffectKind.Stun) == true) report.Stuns = true;
                if (d.Armor + armor >= 2 || d.MaxHealth + health >= 60) report.Wall++;
                int col = unit.Column - player * RunEngine.ColumnsPerPlayer;
                if (d.Range >= 3 && (d.Attack + attack) * d.Speed > ranged)
                {
                    ranged = (d.Attack + attack) * d.Speed;
                    report.RangedThreat = col;
                }
                visible.Add((d.MaxHealth + health, col, unit.Row));
                if (unit.Row == BoardRow.Front && d.Attack + attack > best)
                {
                    report.TopAttackFront = col;
                    best = d.Attack + attack;
                }
            }
            foreach (var cell in visible.OrderBy(c => c.hp))
                if (cell.row == BoardRow.Front) report.FragileFront.Add(cell.col);
                else if (cell.hp <= 45) report.FragileBack.Add(cell.col);
            if (interest >= 3)
            {
                var deployed = state.Players[player].Units.Where(u => !u.OnBench).ToArray();
                var tiers = RunEngine.SynergyTiers(deployed.Select(u => engine.DefinitionOf(u, player)));
                if (tiers.earth > 0 && tiers.earth >= tiers.abyss && tiers.earth >= tiers.goblins)
                    report.Wall = System.Math.Max(3, report.Wall);
                else if (tiers.abyss > 0 && tiers.abyss >= tiers.goblins)
                    report.ManaReliant = System.Math.Max(3, report.ManaReliant);
                else if (tiers.goblins > 0)
                    report.Stuns = true;

                var carrier = deployed.OrderByDescending(u => u.Items.Count).ThenBy(u => u.Column).FirstOrDefault();
                if (interest >= 5 && carrier?.Items.Count > 0)
                {
                    int column = carrier.Column - player * RunEngine.ColumnsPerPlayer;
                    var targets = carrier.Row == BoardRow.Front ? report.FragileFront : report.FragileBack;
                    targets.Remove(column);
                    targets.Insert(0, column);
                    if (carrier.Row == BoardRow.Front) report.TopAttackFront = column;
                }
            }
            return report;
        }
    }
}
