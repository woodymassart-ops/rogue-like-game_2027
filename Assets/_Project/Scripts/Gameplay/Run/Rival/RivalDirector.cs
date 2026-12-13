using System;
using System.Linq;
using RogueLikeGame.Gameplay.Random;
using static RogueLikeGame.Gameplay.Run.RivalTables;

namespace RogueLikeGame.Gameplay.Run
{
    internal static class RivalDirector
    {
        internal static RivalState Start(RivalSettings settings, int players) => new RivalState
        {
            Level = settings.Level,
            Sides = Enumerable.Range(0, players).Select(_ => new RivalSide
            {
                Pool = Ids.Select(id => new Stock { Id = id, Remaining = StockSize(id) }).ToArray()
            }).ToArray()
        };

        internal static void Advance(RunEngine engine, RivalSettings settings, RunState state, int through)
        {
            var rival = state.Rival;
            rival.Teams.RemoveAll(t => t.Round < state.Round);
            var root = new Pcg32(state.Seed, 0);
            while (rival.Advanced < through)
            {
                var line = engine.Plan[++rival.Advanced];
                int act = line.Act - 1;
                if (string.IsNullOrEmpty(rival.ActPlan[act]))
                {
                    var rng = root.Fork(FormattableString.Invariant($"rival/act-{line.Act}/plan"));
                    rival.ActPlan[act] = Plans[2 * act + (rng.NextInt(3) == 2 ? 1 : 0)].id;
                }
                var team = new RivalTeam { Round = line.Round, Plan = rival.ActPlan[act],
                    Signals = new RivalSignal[rival.Sides.Length] };
                rival.Teams.Add(team);
                int plan = Array.FindIndex(Plans, p => p.id == team.Plan);
                for (int j = 0; j < rival.Sides.Length; j++)
                {
                    var scout = line.Round <= 2 || settings.Scout == 0 ? new ScoutReport() : RivalScout.Read(engine,state,j);
                    string prefix = FormattableString.Invariant($"rival/s{j}/round-{line.Round}/");
                    Compose(rival.Sides[j], line, settings, team, j, plan, scout,
                        root.Fork(prefix+"shop"), root.Fork(prefix+"choice"), root.Fork(prefix+"items"));
                }
            }
        }

        private static void Compose(RivalSide side, RoundPlan line, RivalSettings settings, RivalTeam team,
            int j, int plan, ScoutReport scout, Pcg32 shop, Pcg32 choice, Pcg32 items)
        {
            var army = side.Army;
            foreach (var u in army.Units.Where(u => !Allowed(line.Act, u.Id)).ToArray())
            {
                army.Lueurs += RunEngine.SalePrice(u.Stars, Cost(u.Id));
                side.Pool.First(s => s.Id == u.Id).Remaining += Copies(u.Stars);
                army.Chest.AddRange(u.Items);
                army.Units.Remove(u);
            }
            army.Lueurs += settings.Income(line, team.Signals.Length == 2);
            army.Rank = line.RivalRank;
            var evaluator = new RivalEvaluator(line, settings, plan, scout);
            bool random = settings.Policy == RivalPolicy.Random;
            int mistakes = 0, misplaced = 0;
            bool Error() => !random && mistakes < MaxErrors && choice.NextInt(100) < settings.Error;
            var pool = side.Pool.Where(s => Allowed(line.Act,s.Id)).ToArray();
            for (int roll = 0; roll <= Rerolls && army.Lueurs > 0; roll++)
            {
                if (roll > 0)
                {
                    if (!pool.Any(s => s.Remaining > 0 && Cost(s.Id) < army.Lueurs)) break;
                    army.Lueurs--;
                }
                for (int i = 0; i < army.Offers.Length; i++)
                    army.Offers[i] = RunEngine.Draw(pool, army.Rank, shop, Cost);
                while (army.Lueurs > 0)
                {
                    bool arbitrary = random;
                    if (Error())
                    {
                        mistakes++;
                        int error = choice.NextInt(3);
                        if (error == 1) break;
                        if (error == 2) misplaced++;
                        else arbitrary = true;
                    }
                    if (random && choice.NextInt(army.Offers.Length + 1) == 0) break;
                    int slot = evaluator.Choose(army, arbitrary, choice);
                    if (slot < 0) break;
                    string id = army.Offers[slot];
                    var purchase = new RunUnit { Id = id, InstanceId = side.NextUnitId };
                    if (!RunEngine.FitsFusion(army, purchase) ||
                        !RunEngine.Receive(army, purchase, null, null, line.RivalSlots + RunEngine.BenchSize)) break;
                    side.NextUnitId++;
                    army.Lueurs -= Cost(id);
                    army.Offers[slot] = "";
                    if (!arbitrary) team.Signals[j] |= scout.Adapt(id).signal;
                }
                for (int i = 0; i < army.Offers.Length; i++)
                {
                    string id = army.Offers[i];
                    if (id == "") continue;
                    pool.First(s => s.Id == id).Remaining++;
                    army.Offers[i] = "";
                }
            }
            army.Lueurs = Math.Min(army.Lueurs, Savings);
            var aligned = evaluator.Align(army.Units, random ? choice : null);
            if (line.Hand) return;
            RivalPlacement.Place(aligned, line, scout, choice, random ? aligned.Count : misplaced);
            RivalItems.Equip(army, aligned, line, settings, scout, items, choice, line.RivalItem && Error());
            int offset = j * RunEngine.ColumnsPerPlayer;
            var chief = line.Chief;
            team.Cells.Add(new RivalCell { Id = chief.id, Row = chief.row, Column = offset + chief.column, Stars = chief.stars });
            foreach (var u in aligned)
                team.Cells.Add(new RivalCell { Id = u.Id, Row = u.Row, Column = offset + u.Column,
                    Stars = u.Stars, Items = u.Items.Select(i => i.Id).ToArray() });
        }
    }
}
