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

        public IReadOnlyList<RunEnemy> PreviewRival(RunState state, int round, Func<string,UnitDefinition> lookup = null, int? door = null)
        {
            var wave = RawWave(state, round, lookup, door);
            if (round == state.Round) return PlaceEnemies(state, wave);
            if (state.Rival == null || round != state.Round + 1) return wave;
            int index = door ?? state.Rival.SelectedDoor;
            var counters = PreviewCounters(state, index);
            var terrain = TerrainCell.Draw(state.Seed, round, index, Map(state)[round].Doors[index],
                ColumnsPerPlayer * state.Players.Length, counters, state.Discovery && Plan[round].Act == 1);
            return PlaceWave(wave, terrain);
        }

        private RunEnemy[] RawWave(RunState state, int round, Func<string,UnitDefinition> lookup, int? door)
        {
            var resolve = state.Rival == null ? lookup ?? _rival?.Lookup : _rival?.Lookup;
            if (resolve == null) throw new InvalidOperationException("Catalogue ennemi requis.");
            if (state.Rival == null || Plan[round].Hand)
                return Plan.Enemies(resolve, round, state.Players.Length, state.RelicPool, state.Discovery).ToArray();
            var rival = state.Rival;
            int index = door ?? (round == state.Round + 1 ? rival.SelectedDoor : 0);
            var team = round == state.Round + 1 ? rival.Preview(round, index) : rival.Teams.Single(t => t.Round == round);
            return team.Cells.Select(c => new RunEnemy(new UnitPlacement(Plan[round].EnemyDefinition(resolve(c.Id),
                Math.Min(3, c.Stars + (round == state.Round && state.Events.EnemyStar[c.Column / ColumnsPerPlayer] &&
                    team.Cells.FirstOrDefault(x => x.Column / ColumnsPerPlayer == c.Column / ColumnsPerPlayer && x.Stars < 3) == c ? 1 : 0)), state.Players.Length, state.RelicPool, state.Discovery),
                CombatSide.Enemy, c.Row, c.Column), c.Id == "ysold" ? 2 * c.Stars + 1 : c.Stars,
                items: Array.AsReadOnly(c.Items), ghost: c.Ghost)).ToArray();
        }

        private void WriteRivalTables(BinaryWriter w)
        {
            var allSignals = new ScoutReport { Wall = 3, ManaReliant = 3, FragileBack = { 0,1 } };
            foreach (string id in Ids) w.Write(allSignals.Adapt(id).bonus);
            w.Write("map22/graph-v1");
            w.Write(AudacityReward);
            w.Write(RecruitmentBonus);
            w.Write(DuoUpkeep);
            w.Write(ProtectedIncome);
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
                w.Write(line.EnemyPercent);
                w.Write(line.PercentFor(2));
                w.Write(line.PercentFor(1, 0, true));
                for (int pool = 3; pool <= TotalRelics; pool++)
                {
                    w.Write(line.PercentFor(1, pool));
                    w.Write(line.PercentFor(2, pool));
                }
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
            w.Write(state.Route);
            w.Write(state.CatalogFingerprint);
            w.Write(r.Level);
            w.Write(r.Advanced);
            w.Write(r.Revenants.Count);
            foreach (var g in r.Revenants)
            {
                w.Write(g.Round); w.Write(g.Owner); w.Write(g.InstanceId);
                w.Write(g.Id); w.Write(g.Stars); w.Write(g.Price);
            }
            w.Write(r.Interest); w.Write(r.RaisedRound); w.Write(r.Causes ?? ""); w.Write(r.LastCombatCauses ?? "");
            w.Write(r.TiePlayer);
            foreach (bool spent in r.Spent) w.Write(spent);
            foreach (bool veto in r.Vetoes) w.Write(veto);
            foreach (int vote in r.Votes) w.Write(vote);
            foreach (var plan in r.ActPlan) w.Write(plan ?? "");
            w.Write(r.Sides.Length);
            foreach (var side in r.Sides.Concat(r.Alternative))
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
            foreach (var team in r.Teams.Concat(r.OtherTeams))
            {
                w.Write(team.Round); w.Write(team.Door); w.Write(team.Plan);
                foreach (var signal in team.Signals) w.Write((int)signal);
                w.Write(team.Cells.Count);
                foreach (var c in team.Cells)
                {
                    w.Write(c.Id); w.Write(c.Stars); w.Write((int)c.Row); w.Write(c.Column);
                    w.Write(c.Ghost);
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
            if (state.Round < 1 || state.Round > FinalRound || state.Route?.Length != state.Round ||
                state.Route[0] != '0' || r.Teams == null || r.Teams.Count == 0 || r.Teams[0]?.Door != state.CurrentRoom)
                return false;
            var map = Map(state.Seed);
            bool alternate = false;
            for (int round = 1; round < state.Round; round++)
            {
                var links = map[round].Exits(state.Route[round - 1] - '0');
                int room = state.Route[round] - '0';
                if (!links.Contains(room)) return false;
                alternate = room != links[0];
            }
            if (r.Advanced != (state.Events.Pending != 0 ? state.Round : Math.Min(state.Round + 1,FinalRound)) ||
                r.Sides?.Length != state.Players.Length || r.ActPlan?.Length != 3 ||
                r.Teams?.Count != r.Advanced - state.Round + 1) return false;
            var exits = r.Advanced > state.Round ? map[state.Round].Exits(state.CurrentRoom) : new[] { 0 };
            bool fork = exits.Count > 1;
            if (r.OtherTeams?.Length != exits.Count - 1 || r.Alternative?.Length != (exits.Count - 1) * r.Sides.Length ||
                r.Votes?.Length != r.Sides.Length || r.Votes.Any(x => !exits.Contains(x))) return false;
            if (r.Spent?.Length != 2 || r.Vetoes?.Length != 2 || (uint)r.Interest > 5 ||
                (uint)r.RaisedRound > state.Round || r.Causes == null ||
                r.TiePlayer != (fork && r.Sides.Length == 2 ? RivalDirector.Tie(state.Seed, r.Advanced) : 0) ||
                r.Vetoes.Where((v,i) => v && (!fork || !r.CanVeto(i))).Any()) return false;
            var line = Plan[r.Advanced];
            for (int i = 0; i < line.Act; i++)
                if (r.ActPlan[i] != Plans[2*i].id && r.ActPlan[i] != Plans[2*i+1].id) return false;
            bool Common(string id) => id != null && _items.TryGetValue(id,out var item) && item.Rarity == ItemRarity.Common;
            bool ValidSlots(IEnumerable<string> ids) => ids.All(Common) &&
                ids.Select(id => _items[id].Slot).Distinct().Count() == ids.Count();
            foreach (var side in r.Sides.Concat(r.Alternative))
            {
                var a = side?.Army;
                if (a?.Units == null || a.Chest == null || side.Pool?.Length != Ids.Length ||
                    a.Lueurs < 0 || a.Lueurs > Savings || a.Rank != line.RivalRank || a.Offers?.Length != PlayerState.ShopSlots ||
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
            if (r.Revenants == null || r.Revenants.Any(g => g == null || g.Id == null ||
                !_catalog.ContainsKey(g.Id) || state.Roster?.Length > 0 && !state.Roster.Contains(g.Id) ||
                g.Round < state.Round || g.Round > FinalRound || Plan[g.Round].Hand || (uint)g.Owner >= r.Sides.Length ||
                g.InstanceId <= 0 || g.InstanceId >= state.NextUnitId ||
                state.Players.Any(p => p.Units.Any(u => u.InstanceId == g.InstanceId)) ||
                g.Stars < 1 || g.Stars > Plan[g.Round].RivalMaxStars ||
                g.Price != GetCost(g.Id) * Copies(g.Stars) ||
                g.Price > _rival.Income(Plan[g.Round], r.Sides.Length == 2)) ||
                r.Revenants.Select(g => g.Round).Distinct().Count() != r.Revenants.Count ||
                r.Revenants.Select(g => g.InstanceId).Distinct().Count() != r.Revenants.Count) return false;
            for (int i = 0; i < r.Teams.Count + r.OtherTeams.Length; i++)
            {
                var t = i >= r.Teams.Count ? r.OtherTeams[i - r.Teams.Count] : r.Teams[i];
                if (t?.Round != state.Round+Math.Min(i,1) || t.Cells == null || t.Signals?.Length != r.Sides.Length) return false;
                var l = Plan[t.Round];
                if (i > 0 && t.Door != exits[i - 1]) return false;
                int plan = Array.FindIndex(Plans, p => p.id == r.ActPlan[l.Act-1]);
                bool other = i == 0 ? alternate : i > 1;
                if (t.Plan != Plans[plan ^ (other ? 1 : 0)].id) return false;
                if (l.Hand && t.Cells.Count != 0) return false;
                var ghost = r.Revenants.Find(g => g.Round == t.Round);
                if (t.Cells.Count(c => c?.Ghost == true) != (ghost == null ? 0 : 1)) return false;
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
                    else if (c.Ghost)
                    {
                        if (c.Id != ghost.Id || c.Stars != ghost.Stars || c.Items.Length != 0 ||
                            c.Column / ColumnsPerPlayer != ghost.Owner) return false;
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
