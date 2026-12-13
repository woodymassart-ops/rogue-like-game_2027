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
            public int Round, Act, Attempt, Loss, Income, Spent, Rank, Two, Three;
            public bool Death;
            public long Time;
            public CombatOutcome Outcome;
        }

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
            const int seeds = 200;
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rates = new Dictionary<Bot, double>();
            foreach (Bot bot in Enum.GetValues(typeof(Bot)))
            {
                _samples.Clear();
                int wins = 0;
                long ticks = 0;
                for (ulong seed = 1; seed <= seeds; seed++)
                {
                    int start = _samples.Count;
                    if (Play(db, seed, bot).Phase != RunPhase.Won) continue;
                    if (wins == 0) Console.WriteLine($"Première victoire : {seed}");
                    wins++;
                    ticks += _samples.Skip(start).Sum(x => x.Time);
                }
                rates.Add(bot, wins / (double)seeds);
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
            }
            Assert.That(rates[Bot.Raisonnable], Is.InRange(.4, .7));
            Assert.AreEqual(0, rates[Bot.Idiot]);
        }

        public RunState Play(GameDatabase db, ulong seed, Bot bot, List<ulong> hashes = null, bool reload = false)
        {
            var engine = PrototypeManor.CreateEngine(db, 22);
            var state = engine.Create(seed);
            int income = state.Players[0].Lueurs;
            while (state.Phase == RunPhase.Preparation)
            {
                int r = state.Round;
                if (reload && r == 15)
                {
                    state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                    engine = PrototypeManor.CreateEngine(db, 22);
                    Assert.IsTrue(engine.ValidateLoad(state).Success);
                }
                var p = state.Players[0];
                int before = p.Lueurs, veil = state.Veil;
                Prepare(db, engine, state, bot);
                var sample = new Sample
                {
                    Round = r, Act = engine.Plan[r].Act, Attempt = state.Attempt, Income = income,
                    Spent = before - p.Lueurs, Rank = p.Rank,
                    Two = p.Units.Count(x => !x.OnBench && x.Stars == 2),
                    Three = p.Units.Count(x => !x.OnBench && x.Stars == 3)
                };
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, PrototypeManor.Enemies(db, r)));
                hashes?.Add(result.Fingerprint);
                before = p.Lueurs;
                var applied = engine.ApplyCombatResult(state, result);
                if (!applied.Success) throw new InvalidOperationException(applied.Error);
                income = p.Lueurs - before;
                sample.Time = result.EndTime;
                sample.Outcome = result.Outcome;
                sample.Death = state.Phase == RunPhase.Lost;
                sample.Loss = Math.Max(0, veil - state.Veil);
                _samples.Add(sample);
            }
            return state;
        }

        private static void Prepare(GameDatabase db, RunEngine engine, RunState state, Bot bot)
        {
            int r = state.Round;
            var p = state.Players[0];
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
                    Send(Command.DiscardItem(0, r, p.Chest.First(x => x.Definition.Rarity == ItemRarity.Common).InstanceId));
                var choice = smart ? Priority.FirstOrDefault(p.Loot.Contains) : null;
                Send(Command.ChooseLoot(0, r, Math.Max(0, p.Loot.IndexOf(choice))));
            }
            int target = r >= 12 ? 6 : Math.Min(5, 1 + r / 2);
            while (smart && p.Rank < target && p.Lueurs >= p.UpgradeCost)
                Send(Command.LevelUpOutpost(0, r));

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
                if (slots.Any(i => engine.Apply(state, Command.Buy(0, r, i, p.Offers[i])).Success))
                {
                    foreach (var u in RunEngine.PendingAwakenings(p))
                        Send(Command.ChooseAwakening(0, r, u.InstanceId, 0));
                    Deploy();
                }
                else if (smart && budget > 1) Send(Command.Reroll(0, r));
                else break;
            }
            Deploy();
            if (smart)
            {
                foreach (var item in p.Chest.ToArray())
                {
                    var slot = item.Definition.Slot;
                    var bearer = p.Units.Where(u => !u.OnBench && u.Equipped(slot) == null)
                        .OrderByDescending(u => slot == ItemSlot.Weapon ? engine.DefinitionOf(u, 0).Attack :
                            u.Row == BoardRow.Front ? engine.DefinitionOf(u, 0).MaxHealth : 0).FirstOrDefault();
                    if (bearer != null) Send(Command.MoveItem(0, r, item.InstanceId, bearer.InstanceId));
                }
            }
            Send(Command.Ready(0, r));

            void Deploy()
            {
                foreach (var u in p.Units.Where(x => x.OnBench).OrderByDescending(x => x.Stars).ToArray())
                {
                    var board = p.Units.Where(x => !x.OnBench && !x.Hero).ToArray();
                    if (board.Length >= p.Rank + 1)
                    {
                        var weak = board.OrderBy(x => x.Stars).ThenBy(x => Data(x.Id).Cost).First();
                        if (weak.Stars < u.Stars) Send(Command.Move(0, r, u.InstanceId, weak.Column, weak.Row));
                        continue;
                    }
                    var row = Data(u.Id).RecommendedRow;
                    var cell = (from side in new[] { row, row == BoardRow.Front ? BoardRow.Back : BoardRow.Front }
                                from col in Enumerable.Range(0, 5)
                                where !p.Units.Any(x => !x.OnBench && x.Row == side && x.Column == col)
                                select (side, col)).First();
                    Send(Command.Move(0, r, u.InstanceId, cell.col, cell.side));
                }
            }
        }
    }
}
