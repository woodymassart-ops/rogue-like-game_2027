using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Gameplay.Run.RivalTables;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        public IReadOnlyList<RunEnemy> EnemiesOf(RunState state, Func<string,UnitDefinition> lookup = null)
            => PreviewRival(state, state.Round, lookup);

        public IReadOnlyList<RunEnemy> PreviewRival(RunState state, int round, Func<string,UnitDefinition> lookup = null)
        {
            var resolve = state.Rival == null ? lookup ?? _rival?.Lookup : _rival?.Lookup;
            if (resolve == null) throw new InvalidOperationException("Catalogue ennemi requis.");
            if (state.Rival == null || Plan[round].Hand)
                return Plan.Enemies(resolve, round, state.Players.Length).ToArray();
            var team = state.Rival.Teams.Single(t => t.Round == round);
            return team.Cells.Select(c => new RunEnemy(new UnitPlacement(AtStars(resolve(c.Id), c.Stars),
                CombatSide.Enemy, c.Row, c.Column), c.Id == "ysold" ? 2 * c.Stars + 1 : c.Stars,
                items: Array.AsReadOnly(c.Items))).ToArray();
        }

        private void WriteRivalTables(BinaryWriter w)
        {
            var allSignals = new ScoutReport { Wall = 3, ManaReliant = 3, FragileBack = { 0,1 } };
            foreach (string id in Ids) w.Write(allSignals.Adapt(id).bonus);
            w.Write(_rival.Level);
            w.Write(_rival.DuoBudgetPercent);
            w.Write((int)_rival.Policy);
            w.Write(_rival.Error);
            w.Write(_rival.Depth);
            w.Write(_rival.Scout);
            w.Write(Savings);
            w.Write(Rerolls);
            w.Write(Threshold);
            w.Write(MaxErrors);
            foreach (int c in Columns) w.Write(c);
            foreach (var rank in RunPlan.Ranks) { w.Write(rank.common); w.Write(rank.uncommon); }
            foreach (var line in Plan.Rounds)
            {
                w.Write(line.Chief.id ?? "");
                w.Write(line.Chief.stars);
                w.Write(line.Chief.column);
                w.Write((int)line.Chief.row);
                w.Write(line.RivalIncome);
                w.Write(_rival.Income(line,false));
                w.Write(line.RivalRank);
                w.Write(line.RivalSlots);
                w.Write(line.RivalMaxStars);
                w.Write(line.RivalItem);
                w.Write(Target[line.Round-1]);
                if (line.Hand)
                    foreach (var cell in line.Wave)
                    {
                        w.Write(cell.id); w.Write(cell.stars); w.Write((int)cell.row); w.Write(cell.column);
                    }
            }
            foreach (var p in Plans)
            {
                w.Write(p.id); w.Write(p.tank); w.Write(p.damage); w.Write(p.support);
                foreach (string id in p.favorites) w.Write(id);
            }
            foreach (var x in Weights)
            {
                w.Write(x.plan); w.Write(x.roles); w.Write(x.power); w.Write(x.fusion); w.Write(x.adapt);
            }
            foreach (var id in Ids)
            {
                w.Write(id); w.Write(Cost(id)); w.Write(StockSize(id)); w.Write(Tank(id)); w.Write(Support(id));
                for (int act = 1; act <= 3; act++) w.Write(Allowed(act,id));
                foreach (var item in ManorItems.All.Where(i => i.Rarity == ItemRarity.Common))
                foreach (var row in new[] { BoardRow.Front, BoardRow.Back })
                {
                    w.Write(RivalItems.Affinity(item.Id,id,row,true,100));
                    w.Write(RivalItems.Affinity(item.Id,id,row,false,100));
                }
            }
        }

        public static string RivalFingerprint(RunState state)
        {
            var r = state.Rival;
            if (r == null) return "";
            using var bytes = new MemoryStream();
            using var w = new BinaryWriter(bytes);
            void WriteItems(List<ItemInstance> items)
            {
                w.Write(items.Count);
                foreach (var item in items) { w.Write(item.InstanceId); w.Write(item.Id); }
            }
            w.Write(state.Seed);
            w.Write(state.CatalogFingerprint);
            w.Write(r.Level);
            w.Write(r.Advanced);
            foreach (var plan in r.ActPlan) w.Write(plan ?? "");
            w.Write(r.Sides.Length);
            foreach (var side in r.Sides)
            {
                var a = side.Army;
                w.Write(side.NextUnitId); w.Write(a.Lueurs); w.Write(a.Rank);
                foreach (var s in side.Pool) { w.Write(s.Id); w.Write(s.Remaining); }
                foreach (string offer in a.Offers) w.Write(offer ?? "");
                WriteItems(a.Chest);
                w.Write(a.Units.Count);
                foreach (var u in a.Units)
                {
                    w.Write(u.Id); w.Write(u.InstanceId); w.Write(u.Stars);
                    w.Write(u.OnBench); w.Write((int)u.Row); w.Write(u.Column);
                    WriteItems(u.Items);
                }
            }
            foreach (var team in r.Teams)
            {
                w.Write(team.Round); w.Write(team.Plan);
                foreach (var signal in team.Signals) w.Write((int)signal);
                w.Write(team.Cells.Count);
                foreach (var c in team.Cells)
                {
                    w.Write(c.Id); w.Write(c.Stars); w.Write((int)c.Row); w.Write(c.Column);
                    w.Write(c.Items.Length);
                    foreach (string item in c.Items) w.Write(item);
                }
            }
            w.Flush();
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(bytes.ToArray()));
        }

        private bool ValidRival(RunState state)
        {
            var r = state.Rival;
            if (r == null) return true;
            if (state.Round > FinalRound || r.Advanced != Math.Min(state.Round + 1,FinalRound) ||
                r.Sides?.Length != state.Players.Length || r.ActPlan?.Length != 3 ||
                r.Teams?.Count != r.Advanced - state.Round + 1) return false;
            var line = Plan[r.Advanced];
            for (int i = 0; i < line.Act; i++)
                if (r.ActPlan[i] != Plans[2*i].id && r.ActPlan[i] != Plans[2*i+1].id) return false;
            bool Common(string id) => id != null && _items.TryGetValue(id,out var item) && item.Rarity == ItemRarity.Common;
            bool ValidSlots(IEnumerable<string> ids) => ids.All(Common) &&
                ids.Select(id => _items[id].Slot).Distinct().Count() == ids.Count();
            foreach (var side in r.Sides)
            {
                var a = side?.Army;
                if (a?.Units == null || a.Chest == null || side.Pool?.Length != Ids.Length ||
                    a.Lueurs < 0 || a.Lueurs > Savings || a.Rank != line.RivalRank || a.Offers?.Length != 5 ||
                    a.Offers.Any(id => !string.IsNullOrEmpty(id)) ||
                    a.Units.Count > line.RivalSlots + BenchSize ||
                    side.NextUnitId < 1 || side.NextUnitId > 1000 ||
                    a.Units.Any(u => u == null || u.InstanceId < 1 || u.InstanceId >= side.NextUnitId) ||
                    a.Units.Select(u => u.InstanceId).Distinct().Count() != a.Units.Count ||
                    a.Units.Count(u => u.OnBench) > BenchSize ||
                    a.Units.Count(u => !u.OnBench) > line.RivalSlots ||
                    a.Units.Any(u => u == null || !Allowed(line.Act,u.Id) || u.Stars < 1 ||
                        u.Stars > line.RivalMaxStars || u.Hero || u.PendingAwakening || u.Awakening != 0 ||
                        u.Items == null || !ValidSlots(u.Items.Select(item => item?.Id))) ||
                    a.Inventory.Any(i => !Common(i?.Id)) ||
                    !a.Inventory.Select(i => i.InstanceId).OrderBy(n => n).SequenceEqual(Gifts.Where(n => n <= r.Advanced)))
                    return false;
                for (int i = 0; i < Ids.Length; i++)
                {
                    var s = side.Pool[i];
                    if (s?.Id != Ids[i] || s.Remaining < 0 || s.Remaining != StockSize(s.Id) -
                        a.Units.Where(u => u.Id == s.Id).Sum(u => Copies(u.Stars))) return false;
                }
            }
            for (int i = 0; i < r.Teams.Count; i++)
            {
                var t = r.Teams[i];
                if (t?.Round != state.Round+i || t.Cells == null || t.Signals?.Length != r.Sides.Length) return false;
                var l = Plan[t.Round];
                if (t.Plan != r.ActPlan[l.Act-1]) return false;
                if (l.Hand && t.Cells.Count != 0) return false;
                var occupied = new HashSet<(BoardRow,int)>();
                foreach (var c in t.Cells)
                {
                    if (c == null || (uint)c.Column >= r.Sides.Length * ColumnsPerPlayer ||
                        (c.Row != BoardRow.Front && c.Row != BoardRow.Back) || !occupied.Add((c.Row,c.Column)) ||
                        c.Items == null || !ValidSlots(c.Items)) return false;
                    if (c.Row == l.Chief.row && c.Column % ColumnsPerPlayer == l.Chief.column)
                    {
                        if (c.Id != l.Chief.id || c.Stars != l.Chief.stars || c.Items.Length > 0) return false;
                    }
                    else if (!Allowed(l.Act,c.Id) || c.Stars < 1 || c.Stars > l.RivalMaxStars) return false;
                }
                for (int j = 0; !l.Hand && j < r.Sides.Length; j++)
                    if (!occupied.Contains((l.Chief.row, j * ColumnsPerPlayer + l.Chief.column)) ||
                        t.Cells.Count(c => c.Column / ColumnsPerPlayer == j) > l.RivalSlots + 1) return false;
            }
            return true;
        }
    }
}
