using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode.Data
{
    public sealed class RunSimulation
    {
        public enum Bot { Raisonnable, Paresseux, Idiot }
        private static readonly string[] Priority = { "orbe", "plume", "linceul", "razolnilas", "sceau" };

        private sealed class Sample
        {
            public int Round, Act, Attempt, Loss, Income, Spent, Two, Three;
            public double Rank;
            public bool Death;
            public long Time;
            public CombatOutcome Outcome;
        }

        private readonly List<double> _ratios = new List<double>();
        private readonly List<Sample> _samples = new List<Sample>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        [TearDown]
        public void Clear()
        {
            foreach (var asset in _assets) UnityEngine.Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [Test, Explicit("Simulation de 200 graines par stratégie")]
        public void Simulate()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            double naive = Measure(db, Bot.Raisonnable, 0);
            double smart = Measure(db, Bot.Raisonnable, 1);
            double master = Measure(db, Bot.Raisonnable, 2);
            Measure(db, Bot.Paresseux, 1);
            double idiot = Measure(db, Bot.Idiot, 1);
            Assert.That(smart, Is.InRange(.4, .7));
            Assert.Greater(naive, smart);
            Assert.Greater(smart, master);
            Assert.AreEqual(0, idiot);
        }

        [Test, Explicit("Duo avec réserve partagée, seuil de victoire solo indicatif")]
        public void SimulateDuo()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            Measure(db, Bot.Raisonnable, 1, 2);
            Measure(db, Bot.Paresseux, 1, 2);
            Assert.AreEqual(0, Measure(db, Bot.Idiot, 1, 2));
        }

        private double Measure(GameDatabase db, Bot bot, int level, int players = 1)
        {
            const int seeds = 200;
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), level);
            _samples.Clear();
            _ratios.Clear();
            int wins = 0;
            long ticks = 0;
            for (ulong seed = 1; seed <= seeds; seed++)
            {
                int start = _samples.Count;
                if (Play(db, seed, bot, rival: rival, players: players).Phase != RunPhase.Won) continue;
                if (wins == 0) Console.WriteLine($"Première victoire : {seed}");
                wins++;
                ticks += _samples.Skip(start).Sum(x => x.Time);
            }
            Console.WriteLine($"{players}J cran {level}");
            Console.WriteLine($"{bot} : {wins}/{seeds} ({wins * 100.0 / seeds:F1} %), tics par victoire {ticks / Math.Max(1, wins)}");
            foreach (var act in _samples.GroupBy(x => x.Act))
            {
                int n = act.Count(x => x.Attempt == 0 && x.Round == act.First().Round);
                Console.WriteLine($"Acte {act.Key} : Voile perdu {act.Sum(x => x.Loss) / (double)n:F1}, " +
                    $"lueurs +{act.Sum(x => x.Income) / (double)n:F1} −{act.Sum(x => x.Spent) / (double)n:F1}");
            }
            foreach (var g in _samples.GroupBy(x => x.Round).OrderBy(g => g.Key))
            {
                var first = g.Where(x => x.Attempt == 0).ToArray();
                double rate = first.Count(x => x.Outcome == CombatOutcome.Victory) * 100.0 / first.Length;
                double draw = g.Count(x => x.Outcome == CombatOutcome.Draw) * 100.0 / g.Count();
                var t = g.Select(x => x.Time).OrderBy(x => x).ToArray();
                bool alert = (g.Key != 22 && rate < 50) || t.Last() > 450 || (g.Key == 22 && draw > 15);
                Console.WriteLine($"R{g.Key} : {rate:F1} %, morts {g.Count(x => x.Death)}, " +
                    $"tics {t[0]}/{t[t.Length / 2]}/{t.Last()}, atténuées {draw:F1} %, " +
                    $"essais {t.Length / (double)first.Length:F2}, rang {first.Average(x => x.Rank):F1}, " +
                    $"★★ {first.Average(x => x.Two):F1}, ★★★ {first.Average(x => x.Three):F1}" + (alert ? " !" : ""));
            }
            if (_ratios.Count > 0)
            {
                Console.WriteLine($"Force min/max : moyenne {_ratios.Average():P2}, minimum {_ratios.Min():P2}");
                Assert.GreaterOrEqual(_ratios.Average(), .95);
                Assert.GreaterOrEqual(_ratios.Count(x => x >= .9), .95 * _ratios.Count);
            }
            return wins / (double)seeds;
        }

        public RunState Play(GameDatabase db, ulong seed, Bot bot, List<ulong> hashes = null, bool reload = false,
            RivalSettings rival = null, int players = 1)
        {
            var engine = PrototypeManor.CreateEngine(db, 22, rival);
            var state = engine.Create(seed, players);
            int Gold() => state.Players.Sum(p => p.Lueurs);
            int income = Gold();
            while (state.Phase == RunPhase.Preparation)
            {
                int r = state.Round;
                if (reload && r == 15)
                {
                    state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                    engine = PrototypeManor.CreateEngine(db, 22, rival);
                    Assert.IsTrue(engine.ValidateLoad(state).Success);
                }
                int before = Gold(), veil = state.Veil;
                for (int j = 0; j < players; j++) Prepare(db, engine, state, bot, j);
                var sample = new Sample
                {
                    Round = r, Act = engine.Plan[r].Act, Attempt = state.Attempt, Income = income,
                    Spent = before - Gold(), Rank = state.Players.Average(p => p.Rank),
                    Two = state.Players.Sum(p => p.Units.Count(x => !x.OnBench && x.Stars == 2)),
                    Three = state.Players.Sum(p => p.Units.Count(x => !x.OnBench && x.Stars == 3))
                };
                var result = CombatSimulator.Run(state.Rival != null ? engine.BuildCombatSetup(state) :
                    engine.BuildCombatSetup(state, PrototypeManor.Enemies(db, r, players)));
                hashes?.Add(result.Fingerprint);
                before = Gold();
                var applied = engine.ApplyCombatResult(state, result);
                if (!applied.Success) throw new InvalidOperationException(applied.Error);
                income = Gold() - before;
                sample.Time = result.EndTime;
                sample.Outcome = result.Outcome;
                sample.Death = state.Phase == RunPhase.Lost;
                sample.Loss = Math.Max(0, veil - state.Veil);
                _samples.Add(sample);
            }
            return state;
        }

        private void Prepare(GameDatabase db, RunEngine engine, RunState state, Bot bot, int player)
        {
            int r = state.Round;
            var p = state.Players[player];
            bool smart = bot == Bot.Raisonnable;
            UnitData Data(string id) => (UnitData)db.FindById(id);
            void Send(Command c)
            {
                var response = engine.Apply(state, c);
                if (!response.Success) throw new InvalidOperationException($"{state.Seed} R{r} {c.Kind} {response.Error}");
            }
            if (p.Loot.Count > 0)
            {
                if (p.Chest.Count == RunEngine.ChestSize)
                    Send(Command.DiscardItem(player, r, p.Chest.First(x => x.Definition.Rarity == ItemRarity.Common).InstanceId));
                var choice = smart ? Priority.FirstOrDefault(p.Loot.Contains) : null;
                Send(Command.ChooseLoot(player, r, Math.Max(0, p.Loot.IndexOf(choice))));
            }
            int target = r >= 12 ? 6 : Math.Min(5, 1 + r / 2);
            while (smart && p.Rank < target && p.Lueurs >= p.UpgradeCost)
                Send(Command.LevelUpOutpost(player, r));

            int savings = r < 8 ? 10 : r < 15 ? 20 : 0;
            while (bot != Bot.Idiot && p.Lueurs > 0)
            {
                bool fill = p.Units.Count(u => !u.Hero) < p.Rank + 1;
                int budget = fill || !smart ? p.Lueurs : p.Lueurs - savings;
                if (budget <= 0) break;
                var slots = Enumerable.Range(0, p.Offers.Length)
                    .Where(i => !string.IsNullOrEmpty(p.Offers[i]) && engine.GetCost(p.Offers[i]) <= budget)
                    .Where(i => fill || p.Units.Any(u => u.Id == p.Offers[i] && u.Stars < 3))
                    .OrderByDescending(i => smart ? RunEngine.FusionStarsOnBuy(p, p.Offers[i]) : 0)
                    .ThenByDescending(i => engine.GetCost(p.Offers[i]) * (smart ? 1 : -1))
                    .ThenByDescending(i => Data(p.Offers[i]).Element is Element.Void or Element.Earth);
                if (slots.Any(i => engine.Apply(state, Command.Buy(player, r, i, p.Offers[i])).Success))
                {
                    foreach (var u in RunEngine.PendingAwakenings(p))
                        Send(Command.ChooseAwakening(player, r, u.InstanceId, 0));
                    Deploy();
                }
                else if (smart && budget > 1) Send(Command.Reroll(player, r));
                else break;
            }
            Deploy();
            if (smart)
            {
                foreach (var item in p.Chest.ToArray())
                {
                    var slot = item.Definition.Slot;
                    var bearer = p.Units.Where(u => !u.OnBench && u.Equipped(slot) == null)
                        .OrderByDescending(u => slot == ItemSlot.Weapon ? engine.DefinitionOf(u, player).Attack :
                            u.Row == BoardRow.Front ? engine.DefinitionOf(u, player).MaxHealth : 0).FirstOrDefault();
                    if (bearer != null) Send(Command.MoveItem(player, r, item.InstanceId, bearer.InstanceId));
                }
            }
            if (smart && state.Rival?.DoorCount == 2)
            {
                double Strength(int door)
                {
                    var units = engine.PreviewRival(state, r + 1, door: door).Select(e => e.Placement.Definition).ToArray();
                    return Math.Sqrt(units.Sum(d => d.MaxHealth * (1 + .12 * d.Armor)) *
                        units.Sum(d => (double)d.Attack * d.Speed));
                }
                double left = Strength(0), right = Strength(1);
                if (player == 0) _ratios.Add(Math.Min(left, right) / Math.Max(left, right));
                Send(Command.ChooseDoor(player, r, right <= left ? 1 : 0));
            }
            Send(Command.Ready(player, r));

            void Deploy()
            {
                foreach (var u in p.Units.Where(x => x.OnBench).OrderByDescending(x => x.Stars).ToArray())
                {
                    var board = p.Units.Where(x => !x.OnBench && !x.Hero).ToArray();
                    if (board.Length >= p.Rank + 1)
                    {
                        var weak = board.OrderBy(x => x.Stars).ThenBy(x => Data(x.Id).Cost).First();
                        if (weak.Stars < u.Stars) Send(Command.Move(player, r, u.InstanceId, weak.Column, weak.Row));
                        continue;
                    }
                    var row = Data(u.Id).RecommendedRow;
                    var cell = (from side in new[] { row, row == BoardRow.Front ? BoardRow.Back : BoardRow.Front }
                                from col in Enumerable.Range(player * RunEngine.ColumnsPerPlayer, RunEngine.ColumnsPerPlayer)
                                where !p.Units.Any(x => !x.OnBench && x.Row == side && x.Column == col)
                                select (side, col)).First();
                    Send(Command.Move(player, r, u.InstanceId, cell.col, cell.side));
                }
            }
        }
    }
}
