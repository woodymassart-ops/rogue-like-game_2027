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
    public sealed partial class RunSimulation
    {
        public enum Bot { Raisonnable, Paresseux, Idiot, Frozen, Adaptive, Archetype }

        private GameDatabase LoadManor()
        {
            var database = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/Prototype/GameDatabase.asset");
            Assert.That(database, Is.Not.Null);
            Assert.That(database.Validate(), Is.Empty);
            return PrototypeManor.WithLongEntries(database, _assets);
        }

        [Test]
        public void HexCampaignsKeepFighting()
        {
            var db = LoadManor();
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            for (ulong seed = 1; seed <= 512; seed++)
            {
                int players = 1 + (int)(seed % 2);
                new RunSimulation().Play(db, seed, Bot.Raisonnable, rival: rival, players: players, threat: (int)(seed / 2 % 6),
                    retryVariant: 3, relicPool: players == 1 ? 3 : 10, observeCombat: result =>
                    {
                        // Une limite en tics est normale en cas de duel serré. Le plafond en actions est un garde-fou.
                        if (result.ActionCount >= CombatSettings.Default.MaxActions)
                            Assert.Fail($"Graine {seed}, {players} J, plafond d’actions atteint");
                        int lastHit = 0;
                        var moves = new (HexCoord? last, HexCoord? previous, int repeats)[result.Units.Count];
                        foreach (var e in result.Events)
                        {
                            if (e.Type == CombatEventType.Damage && e.Actor >= 0) lastHit = e.ActionIndex;
                            if (e.Type == CombatEventType.UnitMoved)
                            {
                                var move = moves[e.Actor];
                                int repeats = move.previous?.Distance(e.Hex) == 0 ? move.repeats + 1 : 0;
                                if (repeats >= 4) Assert.Fail($"Graine {seed}, acteur {e.Actor} en boucle au tic {e.Time}");
                                moves[e.Actor] = (e.Hex, move.last, repeats);
                            }
                            else if (e.Type == CombatEventType.SkillUsed) moves[e.Actor] = default;
                            if (e.ActionIndex - lastHit > 60)
                                Assert.Fail($"Graine {seed}, {players} J, action {e.ActionIndex}, dernier coup {lastHit}, fin {result.EndReason}");
                        }
                    });
            }
        }

        [Test, Explicit("Contrôle #199 · 12 000 parties sur la même série de graines")]
        public void HexArenaWinRates()
        {
            var db = LoadManor();
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var tree = HeroTree.WithChoices(4, 1, 1, 1, 1);
            tree.DomainLevel = CampProfile.DomainMax;
            for (int threat = 0; threat <= 5; threat++)
            for (int players = 1; players <= 2; players++)
            {
                int wins = 0, fights = 0, timedOut = 0;
                long ticks = 0;
                for (ulong seed = 10001; seed <= 11000; seed++)
                {
                    var state = new RunSimulation().Play(db, seed, Bot.Raisonnable, rival: rival,
                        players: players, threat: threat, tree: tree, retryVariant: 3, relicPool: players == 1 ? 3 : 10,
                        observeCombat: result =>
                        {
                            fights++;
                            ticks += result.EndTime;
                            if (result.EndReason == CombatEndReason.TimeLimit) timedOut++;
                        });
                    if (state.Phase == RunPhase.Won) wins++;
                }
                Console.WriteLine($"M{threat} · {players} J · {wins}/1000 · {fights} combats · {ticks / (double)fights:F1} tics · {timedOut} limites");
                if (threat == 0) Assert.That(wins, Is.InRange(500, 580));
                if (players == 1 && threat == 4) Assert.That(wins, Is.InRange(180, 300));
                if (players == 1 && threat == 5) Assert.That(wins, Is.InRange(120, 220));
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void DemoStopsAfterSecondGuardianAndPaysOnce(int players)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var run = Play(db, 2002, Bot.Raisonnable, reload: true, rival: rival, players: players,
                retryVariant: 3, relicPool: players == 1 ? 3 : 10, finalRound: 14);
            Assert.NotNull(run.Rival);
            Assert.AreEqual(14, run.Round);
            Assert.AreEqual(2, run.MiniBossWins);
            Assert.AreEqual(RunPhase.Won, run.Phase);
            var profile = CampProfile.New();
            Assert.IsTrue(profile.Settle("demo", run));
            Assert.IsFalse(profile.Settle("demo", run));
            Assert.AreEqual(6, profile.Archives);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BranchingCampaignReachesDuke(int players)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            int disagreements = 0;
            // #133 : le profil neuf gagne environ une partie sur dix : on prend la première graine qui atteint le duc.
            RunState run = null;
            for (ulong seed = 1203; seed < 1303 && (run == null || run.Round < 22); seed++)
                run = Play(db, seed, Bot.Raisonnable, reload: true, rival: rival, players: players,
                    disagree: () => disagreements++);
            if (players == 2) Assert.Greater(disagreements, 0);
            Assert.AreEqual(22, run.Round);
            Assert.AreEqual(22, run.Route.Length);
        }

        [Test]
        public void AdaptiveCampaignReplaysAfterReload()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var first = new List<ulong>();
            var replay = new List<ulong>();
            _audit = new Audit();
            try
            {
                // #187 · Cette rotation atteint le rechargement de R15.
                var run = Play(db, 1211, Bot.Adaptive, first, rival: rival, challengeMode: 2);
                Assert.GreaterOrEqual(run.Round, 15);
                Play(db, 1211, Bot.Adaptive, replay, true, rival, challengeMode: 2);
                CollectionAssert.AreEqual(first, replay);
            }
            finally
            {
                _audit = null;
            }
        }
        [Test]
        public void ForecastIsRepeatableAndLeavesPreparationIntact()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var engine = PrototypeManor.CreateEngine(db, 22, rival);
            var state = engine.Create(1201, 1, 1);
            Assert.IsNull(engine.ForecastEncounter(state, 0));
            state.Counters = new[] { Counter.Reap };
            var hero = state.Players[0].Units.Single(u => u.Hero);
            var move = Command.Move(0, state.Round, hero.InstanceId, 0, BoardRow.Back);
            var before = JsonUtility.ToJson(state);
            Assert.IsNull(engine.ForecastEncounter(state, 0, Command.Ready(0, state.Round)));
            var first = engine.ForecastEncounter(state, 0, move);
            Assert.IsFalse(first.Events.Any(e => e.Time == 0 && e.Type == CombatEventType.Damage));
            Assert.AreEqual(first.Fingerprint, engine.ForecastEncounter(state, 0, move).Fingerprint);
            Assert.AreEqual(before, JsonUtility.ToJson(state));
        }
        [Test]
        public void CounterScheduleAndExclusions()
        {
            for (ulong seed = 1; seed <= 100; seed++)
            for (int round = 1; round <= 22; round++)
            {
                var counters = ManorRules.Draw(seed, round, 1);
                int n = round switch { 6 or 7 => 1, 13 or 14 or 20 => 2, 22 => 3, _ => 0 };
                Assert.AreEqual(n, counters.Distinct().Count());
                CollectionAssert.AreEqual(counters, ManorRules.Draw(seed, round, 1));
                Assert.LessOrEqual(counters.Count(c => c is Counter.Assassin or Counter.Pillory or Counter.Hook), 1);
                Assert.LessOrEqual(counters.Count(c => c is Counter.Tide or Counter.Reap or Counter.Column), 1);
                Assert.LessOrEqual(counters.Count(c => c is Counter.Drain or Counter.Toll), 1);
                if (round == 22) CollectionAssert.DoesNotContain(counters, Counter.Drain);
                if (round < 8) Assert.IsFalse(counters.Any(c => c is Counter.Devour or Counter.Assassin));
            }
        }

        [Test]
        public void PactGateAndCheckpoint()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var engine = PrototypeManor.CreateEngine(db, 22, new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1));
            var state = engine.Create(1201, 1, 2);
            var p = state.Players[0];
            Assert.AreEqual(3, p.Choices.Distinct().Count());
            Assert.IsFalse(engine.Apply(state, Command.Ready(0, 1)).Success);
            Assert.IsTrue(p.Offers.All(string.IsNullOrEmpty));
            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(copy).Success);
            var choose = new Command { Kind = CommandKind.ChoosePact, Round = 1, Slot = 1 };
            Assert.IsTrue(engine.Apply(state, choose).Success);
            Assert.IsTrue(engine.Apply(copy, choose).Success);
            Assert.IsFalse(engine.Apply(copy, choose).Success);
            CollectionAssert.AreEqual(p.Offers, copy.Players[0].Offers);
            CollectionAssert.AreEqual(p.Pacts, copy.Players[0].Pacts);
            Assert.IsTrue(engine.ValidateLoad(copy).Success);
            copy.Players[0].Debt = -1;
            Assert.IsFalse(engine.ValidateLoad(copy).Success);
            var old = engine.Create(17);
            old.Version = 9;
            old.Players[0].Pacts = null;
            Assert.IsTrue(engine.ValidateLoad(old).Success);
            Assert.AreEqual(RunEngine.CurrentVersion, old.Version);
            Assert.IsEmpty(old.Players[0].Pacts);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void CenterDrawIsIndependentOfRetryAndDoesNotOverlapDeployment(int seats)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var engine = PrototypeManor.CreateEngine(db, 22, null);
            var seen = new HashSet<(int, int)>();
            for (ulong seed = 1; seed <= 32; seed++)
            {
                var state = engine.Create(seed, seats);
                var wave = PrototypeManor.Enemies(db, 1, seats).ToArray();
                var first = engine.BuildCombatSetup(state, wave);
                var center = first.Center.Value;
                var h = center.Hex.Value;
                Assert.That(h.X, Is.InRange(seats + 1, seats + 2));
                seen.Add((h.X, h.R));
                state.Attempt++;
                Assert.AreEqual(center, engine.BuildCombatSetup(state, wave).Center.Value);
                var tiles = CombatSimulator.Run(first).Terrain;
                Assert.AreEqual(first.Terrain.Count + 1, tiles.Count);
                Assert.AreEqual(tiles.Count, tiles.Select(t => (t.Hex.Value.X, t.Hex.Value.R)).Distinct().Count());
            }
            Assert.Greater(seen.Count, 1);
        }

        [Test]
        public void AllCountersProduceOnlyTheVisibleTerrain()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var engine = PrototypeManor.CreateEngine(db, 22, null);
            var state = engine.Create(7, 1, 1);
            foreach (Counter counter in Enum.GetValues(typeof(Counter)))
            {
                state.Counters = new[] { counter };
                var setup = engine.BuildCombatSetup(state, PrototypeManor.Enemies(db, 1, 1));
                CollectionAssert.AreEqual(engine.TerrainFor(state), setup.Terrain);
                Assert.AreEqual(TerrainCell.Convert(counter), setup.Terrain[0].Kind);
                var visible = new CombatSetup(setup.Placements, new RogueLikeGame.Gameplay.Random.Pcg32(setup.RandomState),
                    setup.Settings, setup.StartModifiers, setup.Terrain, setup.Center);
                CollectionAssert.AreEqual(CombatSimulator.Run(visible).Events, CombatSimulator.Run(setup).Events, counter.ToString());
            }
        }

        [Test]
        public void ReaperOnlyMarksAStartingCell()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var engine = PrototypeManor.CreateEngine(db, 22, null);
            var state = engine.Create(7, 1, 1);
            state.Counters = new[] { Counter.Reap };
            var hero = state.Players[0].Units.Single(u => u.Hero);
            int Hits()
            {
                var enemies = PrototypeManor.Enemies(db, 1, 1);
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, enemies));
                return result.Events.Count(e => e.Time == 0 && e.Type == CombatEventType.Damage);
            }
            Assert.AreEqual(0, Hits());
            hero.Row = BoardRow.Back;
            Assert.AreEqual(0, Hits());
            var thorns = engine.TerrainFor(state)[0];
            Assert.AreEqual(TerrainKind.Thorns, thorns.Kind);
            Assert.AreEqual(BoardRow.Back, thorns.Row);
            hero.Column = thorns.Column;
            Assert.AreEqual(0, Hits());
        }

        [Test]
        public void CreditAndDepositKeepStockAndShopStream()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var engine = PrototypeManor.CreateEngine(db, 22, null);
            foreach (var pact in new[] { Pact.Deposit, Pact.Credit })
            {
                ulong seed = 1;
                while (!ManorRules.Offer(seed, 1, 0, Array.Empty<Pact>()).Contains(pact)) seed++;
                var s = engine.Create(seed, 1, 2);
                var p = s.Players[0];
                var before = engine.Create(seed);
                Assert.IsTrue(engine.Apply(s, new Command { Kind = CommandKind.ChoosePact, Round = 1,
                    Slot = Array.IndexOf(p.Choices, pact) }).Success);
                CollectionAssert.AreEqual(before.Players[0].Offers, p.Offers);
                var id = p.Offers[0];
                int gold = p.Lueurs;
                if (pact == Pact.Deposit) Assert.IsFalse(engine.Apply(s, Command.ToggleLock(0, 1, 0)).Success);
                Assert.IsTrue(engine.Apply(s, Command.Buy(0, 1, 0, id)).Success);
                Assert.AreEqual(pact == Pact.Credit ? engine.GetCost(id) : 0, p.Debt);
                Assert.AreEqual(gold - engine.GetCost(id) + p.Debt, p.Lueurs);
                Assert.AreEqual(id, p.FirstPurchase);
                Assert.IsTrue(engine.Apply(s, Command.Ready(0, 1)).Success);
                Assert.IsTrue(engine.ApplyCombatResult(s, CombatSimulator.Run(engine.BuildCombatSetup(s,
                    PrototypeManor.Enemies(db, 1, 1)))).Success);
                Assert.AreEqual(0, p.Debt);
                if (pact == Pact.Deposit) Assert.AreEqual(id, p.Offers[0]);
                foreach (var stock in s.Reserve)
                {
                    int Total(RunState run) => run.Reserve.Single(x => x.Id == stock.Id).Remaining +
                        run.Players[0].Offers.Count(x => x == stock.Id) + run.Players[0].Units.Count(x => x.Id == stock.Id);
                    Assert.AreEqual(Total(before), Total(s));
                }
            }
        }

        [Test]
        public void PactCampaignReplay()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            foreach (var players in new[] { 1, 2 })
            {
                var first = new List<ulong>();
                var second = new List<ulong>();
                var run = Play(db, 1201, Bot.Raisonnable, first, rival: rival, players: players, challengeMode: 2);
                Play(db, 1201, Bot.Raisonnable, second, true, rival, players, challengeMode: 2);
                CollectionAssert.AreEqual(first, second);
                foreach (var p in run.Players)
                    Assert.AreEqual(run.Round >= 15 ? 3 : run.Round >= 8 ? 2 : 1, p.Pacts.Distinct().Count());
                if (players == 2 && run.Round >= 8)
                    Assert.AreEqual(run.Players[0].Pacts[1], run.Players[1].Pacts[1]);
            }
        }

        [Test, Explicit("Six campagnes appariées, graines 1201 à 2200")]
        public void CounterCampaign()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            for (int mode = 0; mode <= 2; mode++)
            foreach (var bot in new[] { Bot.Frozen, Bot.Adaptive })
            for (ulong seed = 1201; seed <= 2200; seed++)
            {
                _audit = new Audit();
                _samples.Clear();
                var s = Play(db, seed, bot, rival: rival, challengeMode: mode);
                string team = string.Join("+", s.Players[0].Units.Where(u => !u.Hero && !u.OnBench)
                    .Select(u => u.Id).Distinct().OrderBy(id => id, StringComparer.Ordinal));
                Console.WriteLine($"{mode},{bot},{seed},{s.Phase},{_samples.Last().Interest},{team},{string.Join("+", _samples.Select(x => x.Interest.ToString() + (x.Outcome == CombatOutcome.Victory ? "V" : "D")))}");
            }
            _audit = null;
        }
        private static readonly string[] Priority = { "orbe", "plume", "linceul", "razolnilas", "sceau" };

        private sealed class Sample
        {
            public int Interest;
            public int Before, After, Damage, Fallen, Actions, Ultimates, Gold;
            public double Power, EnemyPower;
            public int Round, Act, Attempt, Loss, Income, Spent, Two, Three;
            public double Rank;
            public bool Death, Timeout;
            public int Fusions;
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
            Assert.That(smart, Is.InRange(.05, .16));
            Assert.Greater(naive, smart);
            Assert.Greater(smart, master);
            Assert.AreEqual(0, idiot);
        }

        [Test, Explicit("Duo avec réserve partagée")]
        public void SimulateDuo()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            Assert.That(Measure(db, Bot.Raisonnable, 1, 2), Is.InRange(.04, .18));
            Measure(db, Bot.Paresseux, 1, 2);
            Assert.AreEqual(0, Measure(db, Bot.Idiot, 1, 2));
        }

        [Test, Explicit("Comparatif Rusé et validation sur 1 000 autres graines")]
        public void ValidateDuo()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            ValidateProfiles(db, 1, 200);
            ValidateProfiles(db, 201, 1000);
        }

        [Test, Explicit("R22 isolé sur 200 plateaux solo, copiés avec leurs bonus")]
        public void ReplayFrozenBoards()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var boards = new List<(ulong seed, CombatSetup setup)>();
            for (ulong seed = 1; boards.Count < 200 && seed <= 1000; seed++)
                Play(db, seed, Bot.Raisonnable, rival: rival, observeFinal: setup => boards.Add((seed, setup)));
            Assert.AreEqual(200, boards.Count);
            long Median(List<long> values) => values.Count == 0 ? -1 : values.OrderBy(x => x).ElementAt(values.Count / 2);
            for (int players = 1; players <= 2; players++)
            {
                var durations = new List<long>();
                var gisant = new List<long>();
                var shadow = new List<long>();
                int wins = 0, draws = 0, limits = 0;
                foreach (var (seed, setup) in boards)
                {
                    var cells = setup.Placements.Where(x => x.Side == CombatSide.Player);
                    var mods = setup.StartModifiers.Where(x => x.Side == CombatSide.Player);
                    if (players == 2)
                    {
                        const int offset = RunEngine.ColumnsPerPlayer;
                        cells = cells.Concat(cells.Select(x => new UnitPlacement(x.Definition, x.Side, x.Row, x.Column + offset)));
                        mods = mods.Concat(mods.Select(x => new CombatStartModifier(x.Side, x.Row, x.Column + offset,
                            x.Shield, x.Mana, x.Attack, x.Armor, x.MaxHealth, x.OnDeath, x.OffensiveTargeting,
                            x.OffensiveExtraEffects, x.Sources, x.CapStartingMana)));
                    }
                    var enemies = PrototypeManor.Enemies(db, 22, players).Select(e => e.Placement);
                    var result = CombatSimulator.Run(new CombatSetup(cells.Concat(enemies), seed,
                        RunPlan.Long22[22].SettingsFor(players), mods));
                    durations.Add(result.EndTime);
                    if (result.Outcome == CombatOutcome.Victory) wins++;
                    if (result.Outcome == CombatOutcome.Draw) draws++;
                    if (result.EndReason == CombatEndReason.TimeLimit) limits++;
                    foreach (var e in result.Events.Where(x => x.Type == CombatEventType.UnitDied))
                    {
                        string id = result.Units.Single(u => u.Id == e.Target).Definition.Id;
                        if (id == "orsolf") gisant.Add(e.Time);
                        if (id == "orsolf-ombre") shadow.Add(e.Time);
                    }
                }
                Console.WriteLine($"{players}J : {wins} victoires, {draws} nuls dont {limits} limites, " +
                    $"médianes fin {Median(durations)}, Gisant {Median(gisant)} ({gisant.Count}), Ombre {Median(shadow)} ({shadow.Count})");
            }
        }

        private double Measure(GameDatabase db, Bot bot, int level, int players = 1,
            ulong firstSeed = 1, int seeds = 200, bool coordinate = false)
        {
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), level);
            _samples.Clear();
            _ratios.Clear();
            int wins = 0;
            long ticks = 0;
            for (ulong seed = firstSeed; seed < firstSeed + (ulong)seeds; seed++)
            {
                int start = _samples.Count;
                if (Play(db, seed, bot, rival: rival, players: players, coordinate: coordinate).Phase != RunPhase.Won) continue;
                if (wins == 0) Console.WriteLine($"Première victoire : {seed}");
                wins++;
                ticks += _samples.Skip(start).Sum(x => x.Time);
            }
            Console.WriteLine($"{players}J cran {level}, coordination {coordinate}, départ {firstSeed}");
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
                    $"Voile perdu {g.Sum(x => x.Loss)}, fusions {g.Sum(x => x.Fusions)}, limites {g.Count(x => x.Timeout)}/{t.Length}, " +
                    $"tics {t[0]}/{t[t.Length / 2]}/{t.Last()}, atténuées {draw:F1} %, " +
                    $"essais {t.Length / (double)first.Length:F2}, rang {first.Average(x => x.Rank):F1}, " +
                    $"★★ {first.Average(x => x.Two):F1}, ★★★ {first.Average(x => x.Three):F1}" + (alert ? " !" : ""));
            }
            CheckDoors();
            return wins / (double)seeds;
        }

        private void CheckDoors()
        {
            if (_ratios.Count > 0)
            {
                Console.WriteLine($"Force min/max : moyenne {_ratios.Average():P2}, minimum {_ratios.Min():P2}");
                Assert.GreaterOrEqual(_ratios.Average(), .95);
                Assert.GreaterOrEqual(_ratios.Count(x => x >= .9), .95 * _ratios.Count);
            }
        }

        private sealed class Audit
        {
            public bool EnableRelay;
            public int Wins, Final, Gifts, Votes, Vetoes, Events, Played, Peak, Fusions;
            public readonly int[] Duo = new int[3];
            public override string ToString() =>
                $"wins={Wins} final={Final} gifts={Gifts} votes={Votes} vetoes={Vetoes} events={Events} played={Played} duo={string.Join(",", Duo)} peak={Peak} fusions={Fusions}";
        }

        private Audit _audit;

        private Audit Campaign(GameDatabase db, int players, ulong first, int count, bool relay = true, bool coordinate = false)
        {
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var a = _audit = new Audit { EnableRelay = relay };
            _ratios.Clear();
            var merges = new int[3];
            var attempts = new int[3];
            try
            {
                for (ulong seed = first; seed < first + (ulong)count; seed++)
                {
                    _samples.Clear();
                    var state = Play(db, seed, Bot.Raisonnable, rival: rival, players: players, coordinate: coordinate);
                    Assert.IsTrue(state.Phase == RunPhase.Won || state.Phase == RunPhase.Lost);
                    if (state.Phase == RunPhase.Won) a.Wins++;
                    if (_samples.Any(x => x.Round == 22)) a.Final++;
                    foreach (var sample in _samples)
                    {
                        merges[sample.Act - 1] += sample.Fusions;
                        attempts[sample.Act - 1]++;
                        a.Fusions += sample.Fusions;
                    }
                }
                Console.WriteLine($"{first} J{players} relay={relay} coordinate={coordinate} {a}");
                Console.WriteLine($"Fusions par acte {string.Join("/", merges)}, combats {string.Join("/", attempts)}");
                if (count >= 200) CheckDoors();
                return a;
            }
            finally { _audit = null; }
        }

        [Test, Explicit("Manoir complet, 1 000 graines appariées")]
        public void ValidateManor()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            ValidateProfiles(db, 1201, 1000);
            Campaign(db, 2, 1201, 1000, relay: false);
        }

        private void ValidateProfiles(GameDatabase db, ulong first, int count)
        {
            var solo = Campaign(db, 1, first, count);
            var duo = Campaign(db, 2, first, count);
            var coordinated = Campaign(db, 2, first, count, coordinate: true);
            Assert.IsTrue(duo.Duo.All(n => n > 0) && duo.Gifts > 0 && duo.Vetoes > 0);
            Assert.That(solo.Wins * 100, Is.InRange(4 * count, 18 * count));
            Assert.That(duo.Wins * 100, Is.InRange(4 * count, 20 * count));
            Assert.LessOrEqual(coordinated.Wins * 100, 78 * count);
            Assert.LessOrEqual(Math.Abs(duo.Wins - solo.Wins) * 100, 10 * count);
        }

        [Test]
        public void ReplayManorWithGiftsAndVotes()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var first = Campaign(db, 2, 1201, 5);
            Assert.IsTrue(first.Gifts > 0 && first.Vetoes > 0 && first.Played > 0);
            Assert.AreEqual(first.ToString(), Campaign(db, 2, 1201, 5).ToString());
        }

        private void Relay(RunEngine engine, RunState state, ref int fusions)
        {
            for (int i = 0; i < 2; i++)
            {
                var ally = state.Players[1-i];
                var gift = RunEngine.BenchGifts(state.Players[i]).FirstOrDefault(u =>
                    u.Stars == 1 && RunEngine.FusionStarsOnBuy(ally, u.Id) > 1);
                if (gift == null) continue;
                Assert.IsTrue(engine.Apply(state, Command.GiveUnit(i, state.Round, gift.InstanceId)).Success);
                int before = ally.Units.Count;
                Assert.IsTrue(engine.Apply(state, Command.ReplyRelay(1-i, state.Round, gift.InstanceId, true)).Success);
                Assert.Less(ally.Units.Count, before);
                _audit.Gifts++;
                fusions += (before + 1 - ally.Units.Count) / 2;
                foreach (var u in RunEngine.PendingAwakenings(ally))
                    Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(1-i, state.Round, u.InstanceId, NextAwakening())).Success);
            }
        }

        private int _nextAwakening, _nextMystery;
        private int NextAwakening() => _nextAwakening++ & 1;

        private void ResolveEncounter(RunEngine engine, RunState state)
        {
            int n = state.Events.Pending;
            if (n == 0) return;
            int first = 1 + (_nextMystery++ & 1);
            foreach (int choice in new[] { first, 3 - first, 0 })
            {
                var cmd = Command.Mystery(state.Round, choice, state.Players.Length == 2 ? choice : 0);
                if (!engine.Apply(state, cmd).Success) continue;
                if (_audit != null)
                {
                    _audit.Events++;
                    if (choice != 0)
                    {
                        _audit.Played++;
                        if (n is >= 25 and <= 27) _audit.Duo[n-25]++;
                    }
                }
                return;
            }
            throw new InvalidOperationException("Impossible de quitter la rencontre " + n);
        }

        [Test, Explicit("24 préparations × 1 000 graines appariées, Pactes et PNJ")]
        public void CampPowerCeiling()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            int baseline = 0;
            try
            {
                foreach (CampChoice talent in Enum.GetValues(typeof(CampChoice)))
                foreach (CampChoice ultimate in Enum.GetValues(typeof(CampChoice)))
                foreach (CampChoice tool in Enum.GetValues(typeof(CampChoice)))
                {
                    var kit = new CampKit { Talent = talent, Ultimate = ultimate, Tool = tool };
                    if (!kit.Valid) continue;
                    int wins = 0;
                    for (ulong seed = 1201; seed <= 2200; seed++)
                    {
                        _audit = new Audit();
                        _samples.Clear();
                        if (Play(db, seed, Bot.Adaptive, rival: rival, challengeMode: 2, camp: kit).Phase == RunPhase.Won)
                            wins++;
                    }
                    if (kit.Cost == 0) baseline = wins;
                    string label = $"{talent}/{ultimate}/{tool}";
                    Console.WriteLine($"{label} {wins}/1000");
                    Assert.That(wins, Is.InRange(Math.Max(0, baseline - 50), baseline + 50), label);
                }
            }
            finally { _audit = null; }
        }

        [Test]
        public void PrincipalUnlocksAndLegacyChoicesSurviveSwitches()
        {
            var p = CampProfile.New();
            var values = new List<string>();
            for (int runs = 0; runs <= 6; runs++)
            {
                values.Add(string.Concat(Enumerable.Range(0, 4).Select(i => p.Available(i) ? "1" : "0")));
                p.Paid.Add("partie-" + runs);
            }
            p = CampProfile.New();
            p.Version = 6;
            p.Builds = null;
            p.Archives = 12;
            p.Tree = HeroTree.WithChoices(2, 1, 2);
            values.Add($"{p.Migrate()}/{p.Tree.Hero}/{p.Archives}/{p.Available(3)}");
            p.SelectHero(2);
            p.SelectOption(1, 2);
            p = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(p));
            values.Add($"{p.Migrate()}/{p.Tree.Hero}/{p.Tree.Choice1}/{p.Tree.Choice2}");
            p.SelectHero(0);
            values.Add($"{p.Tree.Choice1}/{p.Tree.Choice2}/{p.ForHero(2).Choice1}");
            p.ResetTree();
            values.Add($"{p.Archives}/{p.ForHero(2).ActiveCount}/{p.Validate()}");
            Assert.AreEqual("1000 1000 1100 1100 1110 1110 1111 True/0/12/True True/2/2/0 1/2/2 24/0/True",
                string.Join(" ", values), string.Join(" ", values));
        }

        [Test]
        public void NewPrincipalsUnlockByEitherRouteAndPreserveFourBuilds()
        {
            var profile = CampProfile.New();
            profile.Archives = 48;
            profile.Builds = new HeroTree[4];
            profile.Tree = HeroTree.WithChoices(2, 1, 2);
            profile.SelectHero(3);
            profile.SelectOption(1, 2);
            var results = new List<string>();
            bool ok = profile.Migrate() && profile.Builds.Length == 7;
            results.Add($"Migration {ok} · {profile.Builds.Length} arbres");
            ok &= CampProfile.New().SelectHero(4) && profile.SelectHero(4);
            for (int i = 5; i <= 6; i++)
            {
                var runs = CampProfile.New();
                for (int n = 1; n < Heroes.Runs(i); n++) runs.Paid.Add(n.ToString());
                var archives = CampProfile.New();
                archives.Archives = Heroes.Archives(i) - 1;
                bool early = runs.SelectHero(i) | archives.SelectHero(i);
                runs.Paid.Add("fin");
                archives.Archives++;
                bool played = runs.SelectHero(i), earned = archives.SelectHero(i);
                results.Add($"{i} · anticipé {early}, {runs.Paid.Count} parties {played}, {archives.Archives} Archives {earned}");
                ok &= !early && played && earned && profile.SelectHero(i);
            }
            results.Add($"Choix Auron {profile.ForHero(0).Choice2}, Dorchadas {profile.ForHero(3).Choice1}");
            Assert.IsTrue(ok && profile.ForHero(0).Choice2 == 2 && profile.ForHero(3).Choice1 == 2,
                string.Join("\n", results));
        }

        [Test]
        public void PrincipalCheckpointRestoresBothSeatsAfterProfileChange()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            RunEngine Engine(int first, int? second) => PrototypeManor.CreateEngine(db, 22, hero: first, partner: second);
            var results = new List<string>();
            foreach (int? partner in new int?[] { null, 3 })
            {
                var old = new UI.SoloRun(Engine(2, partner), 17, null, partner.HasValue ? 2 : 1)
                    { Seat = partner.HasValue ? 1 : 0 };
                var current = new UI.SoloRun(Engine(0, null), 31, null);
                bool restored = current.TryLoad(old.Save(), out _, Engine);
                results.Add($"{restored}/{current.Seat}/" + string.Join("+", current.State.Players.Select(p => p.Units.Single(u => u.Hero).Id)));
            }
            Assert.AreEqual("True/0/peikko True/1/peikko+dorchadas", string.Join(" ", results), string.Join(" ", results));
        }

        [Test]
        public void PrincipalShopTreesAndDuo()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var results = new List<string>();
            bool ok = true;
            for (int index = 0; index < Heroes.Count; index++)
            {
                string id = Heroes.Id(index);
                var engine = PrototypeManor.CreateEngine(db, 22, hero: index);
                var pool = new HashSet<string>();
                for (ulong seed = 1; seed <= 32; seed++)
                    pool.UnionWith(engine.ShopPool(engine.Create(seed)));
                string roster = string.Join(",", Enumerable.Range(0, Heroes.Count).Select(Heroes.Id).Where(pool.Contains));
                ok &= !pool.Contains(id) && roster.Split(',').Length == Heroes.Count - 1;
                results.Add($"{id} · boutique {roster}");
                foreach (string recruit in Enumerable.Range(0, Heroes.Count).Select(Heroes.Id).Where(pool.Contains))
                {
                    var unit = engine.DefinitionOf(new RunUnit { Id = recruit, Stars = 1 }, 0);
                    var original = ((UnitData)db.FindById(recruit)).ToDefinition();
                    ok &= !unit.Principal && unit.Ultimate.Name == original.Ultimate.Name && engine.GetCost(recruit) == (recruit == "fab" ? 3 : 2);
                    results.Add($"{recruit} · {unit.Ultimate.Name} · {engine.GetCost(recruit)}");
                }
                var names = new HashSet<string>();
                var affinity = new[] { ExpeditionRelic.SootFuse, ExpeditionRelic.MadPendulum,
                    ExpeditionRelic.SurveyorCompass, ExpeditionRelic.ClockworkFrost,
                    ExpeditionRelic.CoffinNail, ExpeditionRelic.RevenantBell, ExpeditionRelic.GromvirWhistle };
                for (int option = 1; option <= 2; option++)
                {
                    var state = engine.Create(7, relicPool: 10);
                    var tree = HeroTree.WithChoices(4, option, option, option, option);
                    tree.Hero = index;
                    RunEngine.ApplyTree(state, 0, tree);
                    var player = state.Players[0];
                    var hero = player.Units.Single(u => u.Hero);
                    var def = engine.PreparedDefinition(state, hero, 0);
                    names.Add(def.Ultimate.Name);
                    var load = engine.ValidateLoad(state);
                    results.Add($"Offrande {player.RelicChoices[0]} · reprise {load.Code} · titulaire {def.Principal} · {tree.ActiveCount} choix");
                    ok &= index == 0 || player.RelicChoices[0] == affinity[index];
                    results.Add($"{id} · {option} · {hero.Id}/{hero.Row} · {def.Ultimate.Name} · {HeroTreeCatalog.Summary(tree)}");
                    ok &= hero.Id == id && !hero.OnBench && def.Principal &&
                        HeroTreeCatalog.For(index).Length == 4 && tree.ActiveCount == 4 && load.Success;
                    bool Has(EffectKind kind, EffectScope scope = EffectScope.Targets) =>
                        def.Offensive.Effects.Any(e => e.Kind == kind && e.Scope == scope);
                    if (index == 1) ok &= option == 1 ? Has(EffectKind.ManaDrain) && Has(EffectKind.Heal, EffectScope.AdjacentAllies)
                        : Has(EffectKind.ManaGain, EffectScope.Self);
                    if (index == 2)
                    {
                        var turret = def.Offensive.Effects.Single(e => e.Kind == EffectKind.Summon).SummonUnit;
                        ok &= CombatFamilies.Has(CombatFamilies.Chope, def) &&
                            turret.Offensive.Effects.Any(e => e.Kind == (option == 1 ? EffectKind.Poison : EffectKind.Burn));
                        ok &= option == 1
                            ? turret.Armor == 1 && turret.Offensive.Targeting == TargetRule.EnemyBackRowLowestHealth &&
                              def.TalentFamily == "atelier" && def.Ultimate.Effects.Any(e => e.SummonUnit == turret && e.Count == 2)
                            : turret.Attack == 4 && turret.Speed == 6 && def.TalentFamily == "prismatiques" &&
                              def.Ultimate.Targeting == TargetRule.EnemySplash && def.Ultimate.Effects.Any(e => e.Kind == EffectKind.Burn);
                    }
                    if (index == 3) ok &= option == 1 ? Has(EffectKind.Mark) && Has(EffectKind.ManaSteal) &&
                        Has(EffectKind.Shield, EffectScope.Self) : Has(EffectKind.Shield, EffectScope.AdjacentAllies) && Has(EffectKind.ManaDrain);
                    if (index == 4) ok &= option == 1 ? Has(EffectKind.Heal, EffectScope.Self) &&
                        def.Defensive.Effects.Any(e => e.Scope == EffectScope.AdjacentAllies) : Has(EffectKind.Shield, EffectScope.AdjacentAllies);
                    if (index == 5) ok &= option == 1 ? Has(EffectKind.ManaDrain) && Has(EffectKind.Heal, EffectScope.Self)
                        : Has(EffectKind.Heal, EffectScope.AdjacentAllies) && Has(EffectKind.ManaGain, EffectScope.AdjacentAllies);
                    if (index == 6) ok &= option == 1 ? Has(EffectKind.ManaSteal) &&
                        def.Defensive.Effects.Any(e => e.Kind == EffectKind.Heal) : Has(EffectKind.Shield, EffectScope.AdjacentAllies);
                    if (index == 1) ok &= def.Offensive.Effects.Any(e => e.Kind == EffectKind.Mark);
                    if (index == 3) ok &= def.Defensive.Effects.Any(e => e.Kind == EffectKind.NegateNextUltimate);
                    if (index >= 4) ok &= hero.Row == (index == 4 ? BoardRow.Front : BoardRow.Back);
                    if (index == 6) ok &= def.Ultimate.Effects.Any(e => e.Kind == EffectKind.SwapRows) &&
                        def.Ultimate.Effects.Any(e => e.SummonUnit?.Id == "maree" && e.Count == option);
                }
                ok &= names.Count == 2;
                for (int other = 0; other < Heroes.Count; other++)
                {
                    if (index == other)
                    {
                        bool refused = false;
                        try { PrototypeManor.CreateEngine(db, hero: index, partner: other); }
                        catch (ArgumentException) { refused = true; }
                        ok &= refused;
                        results.Add($"{id} doublon refusé {refused}");
                        continue;
                    }
                    var duo = PrototypeManor.CreateEngine(db, 22, hero: index, partner: other);
                    var run = duo.Create(7, 2);
                    var ids = run.Players.Select(p => p.Units.Single(u => u.Hero).Id).ToArray();
                    ok &= ids[0] == id && ids[1] == Heroes.Id(other) && !duo.ShopPool(run).Intersect(ids).Any();
                    results.Add(string.Join(" + ", ids));
                }
            }
            Assert.IsTrue(ok, string.Join("\n", results));
        }

        [Test, Explicit("Choix du héros · 16 profils sur 1 000 graines chacun")]
        public void PrincipalWinRates() => CheckPrincipalRates(false);

        [Test, Explicit("Contrôle #137 · 10 profils sans les trois nouvelles recrues")]
        public void LegacyPrincipalWinRates() => CheckPrincipalRates(true);

        private void CheckPrincipalRates(bool legacy)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            int count = legacy ? 4 : Heroes.Count;
            if (legacy)
            {
                // Isoler les kits de héros de l’effet des nouvelles rotations de boutique.
                var added = new HashSet<string> { "fab", "lysanne", "yunnah", "maree" };
                db.Configure(db.Settings, db.Entries.Where(e => !added.Contains(e.Id.Split('-')[0])).ToArray());
            }
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var families = db.Entries.OfType<SynergyData>().OrderBy(f => f.Id, StringComparer.Ordinal).ToArray();
            var totals = new SortedDictionary<string, (int wins, int games)>(StringComparer.Ordinal);
            int Wins(int hero, int steps, int pool = 0)
            {
                var p = CampProfile.New();
                p.Archives = 82;
                p.SelectHero(hero);
                for (int i = 0; i < steps; i++) Buy(p, i);
                int wins = 0;
                for (ulong seed = 1; seed <= 1000; seed++)
                {
                    _samples.Clear();
                    _ratios.Clear();
                    CombatResult last = null;
                    bool won = Play(db, seed, Bot.Raisonnable, rival: rival, tree: p.RunTree,
                        relicPool: pool, observeCombat: result => last = result).Phase == RunPhase.Won;
                    if (won) wins++;
                    if (legacy || steps != 11) continue;
                    var units = last.Units.Where(u => u.Side == CombatSide.Player && !u.IsSummon).ToArray();
                    var stones = units.Where(u => last.Terrain.Any(t => t.Kind == TerrainKind.Rune &&
                        t.Side == u.Side && t.Row == u.StartRow && t.Column == u.StartColumn));
                    string family = UI.SynergyView.Lines(families, units.Select(u => u.Definition),
                        stones.Select(u => u.Definition)).FirstOrDefault(l => l.Active)?.Data.Id ?? "aucune";
                    totals.TryGetValue(family, out var tally);
                    totals[family] = (tally.wins + (won ? 1 : 0), tally.games + 1);
                }
                return wins;
            }
            int fresh = Wins(0, 0), mid = Wins(0, 6);
            var full = Enumerable.Range(0, count).Select(i => Wins(i, 11)).ToArray();
            var expedition = Enumerable.Range(0, count).Select(i => Wins(i, 11, RunEngine.TotalRelics)).ToArray();
            string report = $"Neuf {fresh}, mi-parcours {mid}, complets (témoin / expédition) " +
                string.Join(", ", full.Select((n, i) => $"{Heroes.Name(i)} {n}/{expedition[i]}"));
            Console.WriteLine(report);
            if (legacy)
            {
                // Catalogue réduit de #137, après le réglage gobelin de #154.
                Assert.AreEqual(63, fresh, report);
                Assert.AreEqual(255, mid, report);
                CollectionAssert.AreEqual(new[] { 445, 458, 453, 477 }, full, report);
                CollectionAssert.AreEqual(new[] { 535, 524, 621, 538 }, expedition, report);
                return;
            }
            foreach (var entry in totals)
                Console.WriteLine($"{entry.Key} {entry.Value.wins}/{entry.Value.games}");
            var goblins = totals["gobelins"];
            double mean = (double)totals.Values.Sum(t => t.wins) / totals.Values.Sum(t => t.games);
            Assert.LessOrEqual(Math.Abs((double)goblins.wins / goblins.games - mean), 0.05,
                $"Gobelins dominants {goblins.wins}/{goblins.games}, moyenne {mean:P2}");
            // Référence #148, avant les nouveaux paliers et éveils.
            int[] control = { 463, 450, 432, 469, 432, 476, 439 };
            int[] withRelics = { 558, 505, 576, 538, 549, 525, 555 };
            for (int i = 0; i < Heroes.Count; i++)
            {
                Assert.LessOrEqual(Math.Abs(full[i] - control[i]), 50, report);
                Assert.LessOrEqual(Math.Abs(expedition[i] - withRelics[i]), 50, report);
            }
            Assert.GreaterOrEqual(fresh, 250, report);
            Assert.GreaterOrEqual(mid, 320, report);
        }

        [Test, Explicit("Arbre d’Auron · 25 configurations sur les graines 1 à 1 000, solo Menace 0")]
        public void AuronTreePowerBounds()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            int Wins(HeroTree tree)
            {
                // #133 : comparer les options avec le Domaine complet.
                if (tree.Unlocked == 4) tree.DomainLevel = CampProfile.DomainMax;
                int wins = 0;
                for (ulong seed = 1; seed <= 1000; seed++)
                {
                    _samples.Clear();
                    _ratios.Clear();
                    if (Play(db, seed, Bot.Raisonnable, rival: rival, tree: tree).Phase == RunPhase.Won)
                        wins++;
                }
                Console.WriteLine($"{tree.Choice1}/{tree.Choice2}/{tree.Choice3}/{tree.Choice4} · {wins}/1000");
                return wins;
            }

            Assert.GreaterOrEqual(Wins(default), 250, "Sans arbre");
            for (int tier = 1; tier <= 4; tier++)
            {
                int Isolated(int choice) => Wins(HeroTree.WithChoices(4,
                    tier == 1 ? choice : 0, tier == 2 ? choice : 0,
                    tier == 3 ? choice : 0, tier == 4 ? choice : 0));
                Assert.LessOrEqual(Math.Abs(Isolated(1) - Isolated(2)), 30, $"Palier {tier}");
            }

            for (int a = 1; a <= 2; a++)
            for (int b = 1; b <= 2; b++)
            for (int c = 1; c <= 2; c++)
            for (int d = 1; d <= 2; d++)
                Assert.That(Wins(HeroTree.WithChoices(4, a, b, c, d)),
                    Is.InRange(420, 480), $"{a}/{b}/{c}/{d}");
        }

        // #133 : T = palier (option 1), D = prochain achat du Domaine.
        private const string Purchases = "TDDTDDTDDTD";

        private static bool Buy(CampProfile profile, int step) =>
            Purchases[step] == 'T' ? profile.UnlockNextTier() : profile.Unlock(profile.NextUpgrade);

        [Test, Explicit("Courbe #133 · profils fixes et progression avec Découverte")]
        public void RogueliteCurve()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            RunState Simulate(ulong seed, CampProfile profile, int players, int threat, bool discovery)
            {
                _samples.Clear();
                _ratios.Clear();
                return Play(db, seed, Bot.Raisonnable, rival: rival, players: players,
                    threat: threat, tree: profile.RunTree, discovery: discovery);
            }

            foreach (int players in new[] { 1, 2 })
            {
                int previous = 0;
                foreach (var (name, steps, min, max) in new[]
                    { ("Neuf", 0, 250, 380), ("Mi-parcours", 6, 300, 460), ("Complet", 11, 380, 480) })
                {
                    var profile = CampProfile.New();
                    profile.Archives = 82;
                    for (int i = 0; i < steps; i++) Assert.IsTrue(Buy(profile, i));
                    for (int threat = 0; threat <= (steps == 11 && players == 1 ? 5 : 0); threat++)
                    {
                        int wins = 0, rounds = 0;
                        for (ulong seed = 1; seed <= 1000; seed++)
                        {
                            var run = Simulate(seed, profile, players, threat, false);
                            rounds += run.Round;
                            if (run.Phase == RunPhase.Won) wins++;
                        }
                        Console.WriteLine($"{name} · J{players} M{threat} · {wins}/1000 · R{rounds / 1000.0:F3}");
                        if (threat > 0) Assert.Less(wins, previous);
                        else
                        {
                            Assert.Greater(wins, previous);
                            if (players == 1) Assert.That(wins, Is.InRange(min, max));
                            if (players == 1 && steps == 0) Assert.That(rounds, Is.InRange(15000, 19000));
                        }
                        previous = wins;
                    }
                }
            }

            var lengths = new List<int>();
            for (int series = 0; series < 100; series++)
            {
                var profile = CampProfile.New();
                int step = 0;
                while (step < Purchases.Length)
                {
                    Assert.Less(profile.Paid.Count, 82);
                    ulong seed = (ulong)(1 + series * 100 + profile.Paid.Count);
                    var run = Simulate(seed, profile, 1, 0, profile.UseDiscovery());
                    Assert.IsTrue(profile.Settle(seed.ToString(), run));
                    while (step < Purchases.Length && Buy(profile, step)) step++;
                }
                Assert.AreEqual(41, profile.RunTree.HealthBonus);
                lengths.Add(profile.Paid.Count);
            }
            Console.WriteLine($"100 parcours · {lengths.Average():F2} parties · {lengths.Min()} à {lengths.Max()}");
            Assert.That(lengths.Average(), Is.InRange(12.0, 18.0));
        }

        private List<Sample> _difficulty;

        private void ObserveDifficulty(Sample sample, RunState state, CombatResult result, int gold)
        {
            if (_difficulty == null) return;
            sample.Before = state.Veil;
            if (result.Outcome != CombatOutcome.Victory)
            {
                int weight = result.Units.Where(u => u.Side == CombatSide.Enemy && !u.IsSummon && u.IsAlive)
                    .Sum(u => state.EnemyWeights.Single(w => w.Column == u.StartColumn && w.Row == u.StartRow).Weight);
                sample.Damage = Math.Min(state.Veil, RunEngine.VeilLoss(state.Round, Math.Min(10, weight), result.Outcome == CombatOutcome.Draw));
            }
            sample.Gold = gold;
            sample.Actions = result.ActionCount;
            sample.Fallen = result.Units.Count(u => u.Side == CombatSide.Player && !u.IsSummon && !u.IsAlive);
            sample.Ultimates = result.Events.Count(e => e.Type == CombatEventType.SkillUsed &&
                e.Slot == SkillSlot.Ultimate && result.Units[e.Actor].Side == CombatSide.Enemy);
            double Power(CombatSide side)
            {
                var team = result.Units.Where(u => u.Side == side && !u.IsSummon).Select(u => u.Definition);
                return Math.Sqrt(team.Sum(d => d.MaxHealth * (1 + .12 * d.Armor)) *
                    team.Sum(d => (double)d.Attack * d.Speed));
            }
            sample.Power = Power(CombatSide.Player);
            sample.EnemyPower = Power(CombatSide.Enemy);
            _difficulty.Add(sample);
        }


        [Test, Explicit("#176 · difficulté par round, graines 2001 à 4000")]
        public void RoundDifficulty()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            foreach (var bot in new[] { Bot.Raisonnable, Bot.Archetype })
            foreach (int threat in new[] { 0, 3 })
            foreach (int players in new[] { 1, 2 })
            {
                var runs = Enumerable.Range(2001, 2000).Select(seed =>
                {
                    var sim = new RunSimulation { _difficulty = new List<Sample>() };
                    var run = sim.Play(db, (ulong)seed, bot, rival: rival, players: players, threat: threat,
                        retryVariant: 3, relicPool: players == 1 ? 3 : 10, progress: new Progress());
                    return (won: run.Phase == RunPhase.Won, run.Veil, rounds: sim._difficulty);
                }).ToArray();
                var winners = runs.Where(x => x.won).ToArray();
                double veil = winners.Select(x => x.Veil).DefaultIfEmpty().Average();
                Console.WriteLine(FormattableString.Invariant(
                    $"### {bot} · M{threat} · {players}J · {winners.Length}/2000 · Voile {veil:F2} · ≥27 {winners.Count(x => x.Veil >= 27)}"));
                foreach (var group in runs.SelectMany(x => x.rounds).GroupBy(x => x.Round).OrderBy(g => g.Key))
                {
                    var first = group.Where(x => x.Attempt == 0).ToArray();
                    var wins = group.Where(x => x.Outcome == CombatOutcome.Victory).ToArray();
                    double loss = group.Sum(x => x.Damage) / (double)first.Length;
                    double heal = group.Sum(x => x.After + x.Damage - x.Before) / (double)first.Length;
                    double after = group.Where(x => x.Outcome == CombatOutcome.Victory || x.Death ||
                        !RunPlan.Long22[x.Round].Retry).Average(x => x.After);
                    if (group.Key == 21)
                    {
                        Console.WriteLine(FormattableString.Invariant(
                            $"|21|{first.Length}|0|—|{first.Average(x => x.Before):F2}|{after:F2}|{loss:F2}|{heal:F2}|—|—|—|{first.Average(x => x.Gold):F1}|—|—|—|"));
                        continue;
                    }
                    double fail = 100.0 * first.Count(x => x.Outcome != CombatOutcome.Victory) / first.Length;
                    string actions = wins.Length == 0 ? "—" : wins.Average(x => x.Actions).ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
                    Console.WriteLine(FormattableString.Invariant(
                        $"|{group.Key}|{first.Length}|{group.Count()}|{fail:F1}|{first.Average(x => x.Before):F2}|{after:F2}|{loss:F2}|{heal:F2}|{group.Average(x => x.Fallen):F2}|{actions}|{group.Average(x => x.Ultimates):F2}|{first.Average(x => x.Gold):F1}|{first.Average(x => x.Power):F0}|{first.Average(x => x.EnemyPower):F0}|{first.Average(x => x.Three):F2}|"));
                }
            }
        }

        [Test, Explicit("M0 · retenue systématique de la première Ultime, graines 2001 à 4000")]
        public void HeroHoldBalance()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            foreach (int players in new[] { 1, 2 })
            {
                int Wins(bool hold) => Enumerable.Range(2001, 2000).Count(seed =>
                    new RunSimulation().Play(db, (ulong)seed, Bot.Raisonnable, rival: rival, players: players,
                        retryVariant: 3, relicPool: players == 1 ? 3 : 10, progress: new Progress(),
                        holdFirst: hold).Phase == RunPhase.Won);
                int automatic = Wins(false), reserved = Wins(true);
                Console.WriteLine($"M0 J{players} · {automatic} → {reserved}/2000 · {(reserved - automatic) / 20.0:F2} points");
            }
        }

        public RunState Play(GameDatabase db, ulong seed, Bot bot, List<ulong> hashes = null, bool reload = false,
            RivalSettings rival = null, int players = 1, bool coordinate = false,
            Action<CombatSetup> observeFinal = null, int challengeMode = 0, CampKit camp = default,
            Action<CombatResult> observeCombat = null, Action disagree = null, int threat = 0,
            HeroTree tree = default, bool discovery = false, ExpeditionRelic? starter = null,
            int relicPool = -1, int engineItemPool = -1, string starterItem = null, int starsVariant = 0, int retryVariant = 0,
            Action<RunState, CombatResult, bool> track = null, Progress progress = null, int finalRound = 22, bool freshDemo = false, bool holdFirst = false)
        {
            _nextAwakening = _nextMystery = (int)(seed & 1);
            int? partner = players == 2 ? (freshDemo ? 4 : tree.Hero == 0 ? 1 : 0) : (int?)null;
            if (freshDemo) discovery = CampProfile.New().UseDiscovery(players);
            RunEngine Engine() => PrototypeManor.CreateEngine(db, finalRound, rival, tree.Hero, partner);
            var engine = Engine();
            int pool = relicPool >= 0 ? relicPool : (starter.HasValue || bot == Bot.Archetype ? RunEngine.TotalRelics : 0);
            var state = engine.Create(seed, players, challengeMode, threat, discovery, pool, engineItemPool, starsVariant, retryVariant);
            // Mesure conditionnelle sur les mêmes graines, même si la carte ne serait pas sortie.
            if (starter.HasValue && players == 1 && !state.Discovery && state.Players[0].RelicChoices.Length > 0)
            {
                var cards = state.Players[0].RelicChoices;
                int index = Math.Max(0, Array.IndexOf(cards, starter.Value));
                cards[index] = cards[0];
                cards[0] = starter.Value;
            }
            if (!string.IsNullOrEmpty(starterItem))
                state.Players[0].Chest.Add(new ItemInstance { InstanceId = state.NextItemId++, Id = starterItem });
            if (tree.HealthBonus > 0)
                for (int i = 0; i < players; i++)
                {
                    var build = tree;
                    build.Hero = state.Players[i].Tree.Hero;
                    RunEngine.ApplyTree(state, i, build);
                }
            if (camp.Cost != 0) Assert.IsTrue(engine.PrepareCamp(state, camp));
            int Gold() => state.Players.Sum(p => p.Lueurs);
            int income = Gold();
            while (state.Phase == RunPhase.Preparation)
            {
                int r = state.Round;
                for (int i = 0; i < players; i++)
                    if (state.Players[i].RelicChoices.Length > 0)
                        Assert.IsTrue(engine.Apply(state, new Command
                            {
                                Kind = CommandKind.ChooseExpeditionRelic, PlayerId = i, Round = r,
                                Slot = r > 1 && threat >= 4 ? Math.Max(0, Array.IndexOf(state.Players[i].RelicChoices,
                                    ExpeditionRelic.GromvirWhistle)) : 0
                            }).Success);
                if (reload && r == Math.Min(finalRound, 15))
                {
                    state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                    engine = Engine();
                    Assert.IsTrue(engine.ValidateLoad(state).Success);
                }
                for (int i = 0; i < players; i++)
                    if (state.Players[i].Choices.Length > 0)
                        Assert.IsTrue(engine.Apply(state, new Command { Kind = CommandKind.ChoosePact, PlayerId = i, Round = r }).Success);
                int before = Gold(), veil = state.Veil;
                int fusions = 0;
                for (int i = 0; i < players; i++)
                    foreach (var u in RunEngine.PendingAwakenings(state.Players[i]))
                        Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(i, r, u.InstanceId, NextAwakening())).Success);
                if (_audit != null && _audit.EnableRelay && players == 2) Relay(engine, state, ref fusions);
                for (int j = 0; j < players; j++) fusions += Prepare(db, engine, state, bot, j, coordinate, disagree, progress);
                if (state.Round != r)
                {
                    if (r == 21) _difficulty?.Add(new Sample { Round = r, Before = veil, After = state.Veil, Gold = Gold() });
                    ResolveEncounter(engine, state);
                    continue;
                }
                var sample = new Sample
                {
                    Interest = state.Rival?.Interest ?? 0, Round = r, Act = engine.Plan[r].Act, Attempt = state.Attempt, Income = income, Fusions = fusions,
                    Spent = before - Gold(), Rank = state.Players.Average(p => p.Rank),
                    Two = state.Players.Sum(p => p.Units.Count(x => !x.OnBench && x.Stars == 2)),
                    Three = state.Players.Sum(p => p.Units.Count(x => !x.OnBench && x.Stars == 3))
                };
                var setup = state.Rival != null ? engine.BuildCombatSetup(state) :
                    engine.BuildCombatSetup(state, PrototypeManor.Enemies(db, r, players));
                if (r == 22 && state.Attempt == 0) observeFinal?.Invoke(setup);
                var result = CombatSimulator.Run(setup);
                if (holdFirst)
                    for (int seat = 0; seat < players; seat++)
                    {
                        var order = Command.Hold(seat, state, 1);
                        var hold = engine.ApplyHold(state, order, result, null, out result);
                        Assert.IsTrue(hold.Success, hold.Error);
                    }
                progress?.Observe(result, sample.Act);
                observeCombat?.Invoke(result);
                track?.Invoke(state, result, engine.Plan[r].Retry);
                hashes?.Add(result.Fingerprint);
                before = Gold();
                int beforeCombat = state.Veil;
                ObserveDifficulty(sample, state, result, before);
                var applied = engine.ApplyCombatResult(state, result);
                sample.After = state.Veil;
                if (progress != null) progress.VeilLost[sample.Act - 1] += Math.Max(0, beforeCombat - state.Veil);
                if (!applied.Success) throw new InvalidOperationException(applied.Error);
                ResolveEncounter(engine, state);
                if (_audit != null && state.Rival.Interest == 5) _audit.Peak++;
                income = Gold() - before;
                sample.Time = result.EndTime;
                sample.Timeout = result.EndReason == CombatEndReason.TimeLimit;
                sample.Outcome = result.Outcome;
                sample.Death = state.Phase == RunPhase.Lost;
                sample.Loss = Math.Max(0, veil - state.Veil);
                _samples.Add(sample);
            }
            return state;
        }

        private static bool CanReplace(Counter c, UnitDefinition sub, int items, UnitDefinition current, int equipped)
        {
            return c switch
            {
                Counter.Void => current.Element == Element.Void && sub.Element != Element.Void,
                Counter.Earth => current.Element == Element.Earth && sub.Element != Element.Earth,
                Counter.Guard => sub.Speed > current.Speed || sub.Offensive?.Targeting is
                    TargetRule.EnemyAll or TargetRule.EnemyTwoColumns or TargetRule.EnemyColumn or TargetRule.EnemySplash,
                Counter.Pillory => sub.Attack > current.Attack,
                Counter.Assassin => equipped >= 2 && items < 2,
                Counter.Drain => sub.StartingMana > current.StartingMana,
                Counter.Devour => equipped == 0 && items > 0 &&
                    current.Ultimate?.Effects.Any(e => e.Kind == EffectKind.Summon) == true,
                _ => false
            };
        }
        // Comparer les parades avec les vrais ciblages, y compris les interactions entre traits et Pactes.
        private static void Adapt(RunEngine engine, RunState state, int player)
        {
            var p = state.Players[player];
            int moves = 0;
            bool replaced = false;
            int Score(CombatResult result) => result.Outcome == CombatOutcome.Victory ? 0 :
                -1 - result.Units.Where(u => u.Side == CombatSide.Enemy && u.CountsForVictory).Sum(u => u.FinalHealth);
            var baseline = engine.ForecastEncounter(state, player);
            int best = Score(baseline);
            int hooked = baseline.Events.Where(e => e.Type == CombatEventType.PositionChanged &&
                e.Value == (int)CombatSide.Player && e.Value2 == (int)BoardRow.Front)
                .Select(e => e.Value3).DefaultIfEmpty(-1).First();
            while (!replaced || (best < 0 && moves < 2))
            {
                Command choice = null;
                bool fromBench = false;
                var board = p.Units.Where(u => !u.OnBench).ToArray();
                UnitDefinition Def(RunUnit u) => engine.DefinitionOf(u, player);
                bool Parade(RunUnit u, RunUnit other, BoardRow row, int col)
                {
                    bool back = row == BoardRow.Back;
                    foreach (var c in state.Counters)
                    {
                        if (u.OnBench)
                        {
                            if (CanReplace(c, Def(u), u.Items.Count, Def(other), other.Items.Count)) return true;
                        }
                        else if (c switch
                        {
                            Counter.Reap => !back && u.Row == BoardRow.Back &&
                                !board.Any(x => x.Row == BoardRow.Back && Def(x).MaxHealth < Def(u).MaxHealth),
                            Counter.Break => back && u.Row == BoardRow.Front && Def(u).Element == Element.Earth,
                            Counter.Tide => back && u.Row == BoardRow.Front && other == null &&
                                board.Count(x => x.Row == BoardRow.Front) > 2,
                            Counter.Hook => back && col == hooked && u.Row == BoardRow.Front && Def(u).Armor > 0,
                            Counter.Toll => back && u.Row == BoardRow.Front && u.Id == "brikk",
                            Counter.Column => back && u.Row == BoardRow.Back && col != u.Column &&
                                board.Any(x => x.Column == u.Column && x.Row == BoardRow.Front),
                            _ => false
                        }) return true;
                    }
                    return false;
                }
                foreach (var unit in p.Units.OrderByDescending(u => u.OnBench)
                    .ThenBy(u => u.OnBench && board.Any(x => x.Id == u.Id)))
                {
                    if (unit.OnBench ? replaced : moves == 2 || best == 0) continue;
                    if (best == 0 && board.Any(u => u.Id == unit.Id)) continue;
                    // Une destination par unité, en commençant par l'arrière gauche.
                    bool tried = false;
                    int first = player * RunEngine.ColumnsPerPlayer;
                    foreach (var row in new[] { BoardRow.Back, BoardRow.Front })
                    for (int col = first; !tried && col < first + RunEngine.ColumnsPerPlayer; col++)
                    {
                        var other = board.FirstOrDefault(u => u.Column == col && u.Row == row);
                        if (unit.OnBench ? other == null || other.Hero : other == unit)
                            continue;
                        if (!Parade(unit, other, row, col)) continue;
                        var move = Command.Move(player, state.Round, unit.InstanceId, col, row);
                        var forecast = engine.ForecastEncounter(state, player, move);
                        if (forecast == null) continue;
                        tried = true;
                        int score = Score(forecast);
                        if (score < best || score == best && best != 0) continue;
                        best = score;
                        choice = move;
                        fromBench = unit.OnBench;
                        if (best == 0) break;
                    }
                    if (choice != null && best == 0) break;
                }
                if (choice == null) break;
                Assert.IsTrue(engine.Apply(state, choice).Success);
                if (fromBench) replaced = true;
                else moves++;
            }
        }
        private int Prepare(GameDatabase db, RunEngine engine, RunState state, Bot bot, int player, bool coordinate, Action disagree, Progress progress)
        {
            int fusions = 0;
            int r = state.Round;
            var p = state.Players[player];
            bool smart = bot is Bot.Archetype or Bot.Raisonnable or Bot.Frozen or Bot.Adaptive;
            bool frozen = r > 5 && bot is Bot.Frozen or Bot.Adaptive;
            UnitData Data(string id) => (UnitData)db.FindById(id);
            void Send(Command c)
            {
                var response = engine.Apply(state, c);
                if (!response.Success) throw new InvalidOperationException($"{state.Seed} R{r} {c.Kind} {response.Error}");
            }
            int LootScore(string id)
            {
                if (string.IsNullOrEmpty(id)) return -100;
                if (RunEngine.TryParseRelicOffer(id, out _)) return 200;
                var def = ManorItems.Find(id);
                if (def == null) return -100;
                int prio = Array.IndexOf(Priority, id);
                if (def.Rarity == ItemRarity.Relic) return 150 - (prio >= 0 ? prio * 5 : 25);
                if (def.Rarity == ItemRarity.Common)
                    return id switch { "cotte" => 88, "lame" => 86, "sablier" => 80, "eperon" => 78, "encensoir" => 74, "mantille" => 70, _ => 62 };
                var team = p.Units.Where(u => !u.OnBench).Select(u => engine.DefinitionOf(u, player)).ToArray();
                bool hasBurn = team.Any(u => u.Element == Element.Flame) || p.ExpeditionRelics.Contains(ExpeditionRelic.SootFuse);
                bool hasShield = team.Any(u => u.Element is Element.Earth or Element.Celestial) || p.ExpeditionRelics.Contains(ExpeditionRelic.CoffinNail);
                bool hasDrain = team.Any(u => u.Element == Element.Void);
                bool hasCombo = team.Select(u => u.Element).Distinct().Count() >= 2;
                return def.Effects.Rule switch
                {
                    ItemRule.GoldenScale => 135,
                    ItemRule.AlambicDart => p.ExpeditionRelics.Contains(ExpeditionRelic.CrackedVial) ? 130 : 108,
                    ItemRule.ReboundBell => p.ExpeditionRelics.Contains(ExpeditionRelic.GromvirWhistle) ? 128 : 102,
                    ItemRule.ChameleonSeal => 104,
                    ItemRule.AegisHammer => hasShield ? 112 : 85,
                    ItemRule.OverdriveGear => p.ExpeditionRelics.Contains(ExpeditionRelic.MadPendulum) ? 115 : 92,
                    ItemRule.LiveEmber => hasBurn ? 118 : 55,
                    ItemRule.EchoPrism => hasCombo ? 96 : 60,
                    ItemRule.InkSiphon => hasDrain ? 105 : 50,
                    ItemRule.CastlingBoot => 84,
                    _ => 70
                };
            }
            while (p.Loot.Count > 0)
            {
                int relicSlot = bot == Bot.Archetype ? p.Loot.FindIndex(id => RunEngine.TryParseRelicOffer(id, out var relic) &&
                    (!RunEngine.Banner(relic) || !state.Players.Any(x => x.BoardRelicAct == engine.Plan[r].Act))) : -1;
                if (relicSlot >= 0)
                {
                    Send(Command.ChooseLoot(player, r, relicSlot));
                    continue;
                }
                if (p.Chest.Count == RunEngine.ChestSize)
                {
                    var drop = p.Chest.OrderBy(x => x.Definition.Rarity == ItemRarity.Starter ? 1000 : LootScore(x.Id)).FirstOrDefault();
                    if (drop == null || drop.Definition.Rarity == ItemRarity.Starter) break;
                    Send(Command.DiscardItem(player, r, drop.InstanceId));
                }
                int pick = 0;
                if (bot == Bot.Archetype)
                {
                    int bestScore = int.MinValue;
                    for (int i = 0; i < p.Loot.Count; i++)
                    {
                        if (RunEngine.TryParseRelicOffer(p.Loot[i], out _)) continue;
                        int sc = LootScore(p.Loot[i]);
                        if (sc > bestScore) { bestScore = sc; pick = i; }
                    }
                }
                else if (smart)
                {
                    var choice = Priority.FirstOrDefault(p.Loot.Contains);
                    pick = Math.Max(0, p.Loot.IndexOf(choice));
                }
                Send(Command.ChooseLoot(player, r, pick));
            }
            int target = r >= 12 ? 6 : Math.Min(5, 1 + r / 2);
            while (smart && p.Rank < target && p.Lueurs >= p.UpgradeCost)
                Send(Command.LevelUpOutpost(player, r));

            // Face à Orsolf, avant une relance, réserver au plus une recrue de parade, sans entamer l'épargne.
            bool recruited = false;
            bool Recruit(int budget)
            {
                if (r != 22 || recruited || bot != Bot.Adaptive || state.Counters.Length == 0) return false;
                var board = p.Units.Where(u => !u.OnBench && !u.Hero).ToArray();
                foreach (var i in Enumerable.Range(0, p.Offers.Length)
                    .Where(i => !string.IsNullOrEmpty(p.Offers[i]) && engine.GetCost(p.Offers[i]) <= budget)
                    .OrderBy(i => engine.GetCost(p.Offers[i])))
                {
                    var id = p.Offers[i];
                    if (p.Units.Any(u => u.Id == id)) continue;
                    var def = Data(id).ToDefinition();
                    if (!state.Counters.Any(c => board.Any(u =>
                        CanReplace(c, def, 0, engine.DefinitionOf(u, player), u.Items.Count)))) continue;
                    if (!engine.Apply(state, Command.Buy(player, r, i, id)).Success) continue;
                    recruited = true;
                    return true;
                }
                return false;
            }
            int savings = r < 8 ? 10 : r < 15 ? 20 : 0;
            if (bot == Bot.Archetype && p.ExpeditionRelics.Contains(ExpeditionRelic.CollectorPurse))
                savings = r >= 15 ? 0 : r < 8 || p.ExpeditionRelics[0] == ExpeditionRelic.CollectorPurse ? 8 : 16;
            if (bot == Bot.Archetype && state.Threat >= 4 && r < 15)
                savings = p.ExpeditionRelics.Contains(ExpeditionRelic.CollectorPurse) ? 8 : state.Threat == 5 ? 12 : 10;
            if (bot == Bot.Archetype && p.MerchantOffers != null && p.MerchantOffers.Length == 3 &&
                p.Units.Count(u => !u.Hero) >= RunEngine.RecruitCapacity(state.Players.Length, p.Rank))
            {
                int bestSlot = -1, bestScore = 90;
                for (int slot = 0; slot < 3; slot++)
                {
                    string offer = p.MerchantOffers[slot];
                    if (string.IsNullOrEmpty(offer)) continue;
                    int price = p.MerchantPrices[slot];
                    bool isRelic = RunEngine.TryParseRelicOffer(offer, out _);
                    if (!isRelic && p.Chest.Count >= RunEngine.ChestSize) continue;
                    if (isRelic && r < 8) continue;
                    int reserve = r >= 15 ? 4 : savings;
                    if (p.Lueurs - price < reserve) continue;
                    int sc = LootScore(offer);
                    if (sc > bestScore) { bestScore = sc; bestSlot = slot; }
                }
                if (bestSlot >= 0) engine.Apply(state, Command.BuyMerchantSlot(player, r, bestSlot));
            }
            bool Affinity(string id) => bot == Bot.Archetype && p.ExpeditionRelics.Count > 0 && (p.ExpeditionRelics[0] switch
            {
                ExpeditionRelic.SootFuse => Data(id).Element is Element.Flame or Element.Abyssal,
                ExpeditionRelic.CrackedVial => Data(id).Element is Element.Poison or Element.Flame,
                ExpeditionRelic.GromvirWhistle => Data(id).Race is Race.Goblin or Race.Hobgoblin or Race.GoblinSpirit,
                ExpeditionRelic.SplitMirror => CombatFamilies.Reflets.Contains(id) ||
                    UltimateCombos.Pair(Element.Flame, Data(id).Element) != UltimateCombo.None,
                ExpeditionRelic.MadPendulum => Data(id).Speed >= 6,
                ExpeditionRelic.CoffinNail => Data(id).Element is Element.Earth or Element.Celestial || CombatFamilies.Ordre.Contains(id),
                ExpeditionRelic.ClockworkFrost => Data(id).Element is Element.Crystallization or Element.Gravity or Element.Earth,
                ExpeditionRelic.SurveyorCompass => CombatFamilies.Labyrinthe.Contains(id) || Data(id).Element is Element.Earth or Element.Celestial,
                ExpeditionRelic.RevenantBell => Data(id).Cost == 1,
                _ => false
            });
            // Avec Cloche des revenants, convertir 1 recrue coût 1 (coût net 0) en bonus gauche, ou vendre un excédent banc.
            if (bot == Bot.Archetype && p.ExpeditionRelics.Contains(ExpeditionRelic.RevenantBell) &&
                !p.Pacts.Contains(Pact.Deposit) && !p.Pacts.Contains(Pact.Credit))
            {
                if (p.BellSales < 1 && p.Lueurs >= 1 && p.Units.Count(u => u.OnBench) < RunEngine.BenchSize)
                {
                    int slot = Enumerable.Range(0, p.Offers.Length).FirstOrDefault(i =>
                        !string.IsNullOrEmpty(p.Offers[i]) && engine.GetCost(p.Offers[i]) == 1 &&
                        !p.Units.Any(u => u.Id == p.Offers[i]));
                    if (!string.IsNullOrEmpty(p.Offers[slot]) && engine.GetCost(p.Offers[slot]) == 1 && !p.Units.Any(u => u.Id == p.Offers[slot]))
                    {
                        var bought = engine.Apply(state, Command.Buy(player, r, slot, p.Offers[slot]));
                        if (bought.Success && bought.CreatedInstanceIds.Count > 0)
                            Send(Command.Sell(player, r, bought.CreatedInstanceIds[0]));
                    }
                }
                var fodder = p.Units.FirstOrDefault(u => u.OnBench && !u.Hero && u.Stars == 1 && u.Items.Count == 0 &&
                    p.Units.Count(x => x.Id == u.Id) == 1);
                if (fodder != null && p.Chest.Count + fodder.Items.Count <= RunEngine.ChestSize)
                    Send(Command.Sell(player, r, fodder.InstanceId));
            }
            if (progress?.TradeCommons == true && r >= 8) savings = 0;
            while (bot != Bot.Idiot && p.Lueurs > 0)
            {
                bool fill = p.Units.Count(u => !u.Hero) < RunEngine.RecruitCapacity(state.Players.Length, p.Rank);
                int budget = fill || !smart ? p.Lueurs : p.Lueurs - savings;
                if (budget <= 0) break;
                // #163 : priorité aux communes à plein tarif, sans relance supplémentaire.
                if (progress?.TradeCommons == true && r >= 8)
                {
                    bool bought = false;
                    foreach (int slot in Enumerable.Range(0, p.Offers.Length)
                        .Where(i => engine.PairFusion(state, p.Offers[i]))
                        .OrderByDescending(i => p.Units.Count(u => u.Id == p.Offers[i])))
                    {
                        string id = p.Offers[slot];
                        if (engine.UnitPrice(state, p, id) != 1) continue;
                        var key = (player, id);
                        if (!p.Units.Any(u => u.Id == id)) progress.Purchases[key] = 0;
                        if (!progress.Purchases.TryGetValue(key, out int paid)) continue;
                        if (!engine.Apply(state, Command.Buy(player, r, slot, id)).Success) continue;
                        bought = true;
                        progress.Purchases[key] = paid + 1;
                        var unit = p.Units.FirstOrDefault(u => u.Id == id && u.Stars == 3 && u.GrantedCopies == 5);
                        foreach (var pending in RunEngine.PendingAwakenings(p))
                            Send(Command.ChooseAwakening(player, r, pending.InstanceId, NextAwakening()));
                        if (unit != null && paid == 3)
                        {
                            int before = p.Lueurs;
                            if (engine.Apply(state, Command.Sell(player, r, unit.InstanceId)).Success)
                            {
                                progress.Sales++;
                                progress.Margin += p.Lueurs - before - 4;
                            }
                        }
                        break;
                    }
                    if (bought) continue;
                }
                var slots = Enumerable.Range(0, p.Offers.Length)
                    .Where(i => !string.IsNullOrEmpty(p.Offers[i]) && engine.UnitPrice(state, p, p.Offers[i]) <= budget)
                    .Where(i => !coordinate || player == 0 || !state.Players[0].Units.Any(u => u.Id == p.Offers[i]))
                    .Where(i => fill || p.Units.Any(u => u.Id == p.Offers[i] && u.Stars < 3))
                    .OrderByDescending(i => smart ? RunEngine.FusionStarsOnBuy(p, p.Offers[i]) : 0)
                    .ThenByDescending(i => engine.GetCost(p.Offers[i]) * (smart ? 1 : -1))
                    .ThenByDescending(i => Affinity(p.Offers[i]))
                    .ThenByDescending(i => Data(p.Offers[i]).Element is Element.Void or Element.Earth);
                int count = p.Units.Count;
                bool Purchase(int i)
                {
                    string id = p.Offers[i];
                    bool pursuing = progress != null && RunEngine.OwnedCopies(p, id, 2) > 0;
                    if (!engine.Apply(state, Command.Buy(player, r, i, id)).Success) return false;
                    if (pursuing) progress.Targeted = true;
                    return true;
                }
                if (slots.Any(Purchase))
                {
                    // Chaque fusion remplace trois unités par une, y compris en cascade.
                    fusions += (count + 1 - p.Units.Count) / 2;
                    foreach (var u in RunEngine.PendingAwakenings(p))
                        Send(Command.ChooseAwakening(player, r, u.InstanceId, NextAwakening()));
                    Deploy();
                }
                else if (!fill && Recruit(budget)) continue;
                else if (smart && (budget > 1 || p.RerollPrice == 0) && !p.Locked.All(x => x)) Send(Command.Reroll(player, r));
                else break;
            }
            Deploy();
            if (smart)
            {
                foreach (var item in p.Chest.ToArray())
                {
                    var slot = item.Definition.Slot;
                    var rule = item.Definition.Effects.Rule;
                    int SynergyScore(RunUnit u)
                    {
                        var def = engine.PreparedDefinition(state, u, player);
                        return rule switch
                        {
                            ItemRule.AlambicDart => def.Speed * 10 + (def.Element == Element.Poison ? 40 : 0),
                            ItemRule.ReboundBell => def.MaxMana > 0 ? 50 + def.Attack * 4 : def.Attack * 4,
                            ItemRule.AegisHammer => (def.Element is Element.Earth or Element.Celestial ? 50 : 0) + (u.Row == BoardRow.Front ? 20 : 0) + def.MaxHealth / 5,
                            ItemRule.CastlingBoot => def.Attack * 5 + (u.Hero ? 10 : 0),
                            ItemRule.LiveEmber => (def.Element == Element.Flame ? 100 : 0) + def.Attack * 4,
                            ItemRule.OverdriveGear => def.Speed * 10 + (def.Ultimate != null ? 30 : 0),
                            ItemRule.EchoPrism => (CombatFamilies.Has(CombatFamilies.Reflets, def) ? 60 : 0) + (def.Element != Element.None ? 20 : 0),
                            ItemRule.GoldenScale => def.Attack * 8 + def.Speed * 4,
                            ItemRule.InkSiphon => (def.Element is Element.Void or Element.Poison ? 80 : 0) + def.Attack * 4,
                            ItemRule.ChameleonSeal => (u.Hero ? -10 : 30) + def.Attack * 3,
                            _ => slot == ItemSlot.Weapon ? def.Attack : (u.Row == BoardRow.Front ? def.MaxHealth : 0)
                        };
                    }
                    var bearer = p.Units.Where(u => !u.OnBench && u.Equipped(slot) == null)
                        .OrderBy(u => bot == Bot.Adaptive && state.Counters.Contains(Counter.Assassin) ? u.Items.Count : 0)
                        .ThenByDescending(u => rule != ItemRule.None ? SynergyScore(u)
                            : (slot == ItemSlot.Weapon ? engine.DefinitionOf(u, player).Attack :
                                u.Row == BoardRow.Front ? engine.DefinitionOf(u, player).MaxHealth : 0)).FirstOrDefault();
                    if (bearer == null && item.Definition.Rarity == ItemRarity.Relic &&
                        (bot == Bot.Archetype || p.Inventory.Any(x => ManorItems.IsEngine(x.Definition.Rarity))))
                    {
                        int incomingScore = LootScore(item.Id);
                        bearer = p.Units.Where(u => !u.OnBench && u.Equipped(slot) is ItemInstance eq &&
                                eq.Definition.Rarity != ItemRarity.Starter && eq.Definition.Rarity != ItemRarity.Relic &&
                                LootScore(eq.Id) < incomingScore)
                            .OrderBy(u => LootScore(u.Equipped(slot).Id))
                            .ThenByDescending(u => slot == ItemSlot.Weapon ? engine.DefinitionOf(u, player).Attack : engine.DefinitionOf(u, player).MaxHealth)
                            .FirstOrDefault();
                    }
                    if (bearer != null) Send(Command.MoveItem(player, r, item.InstanceId, bearer.InstanceId));
                }
            }
            if (smart && state.Rival?.DoorCount > 1)
            {
                double Strength(int door)
                {
                    var units = engine.PreviewRival(state, r + 1, door: door).Select(e => e.Placement.Definition).ToArray();
                    return Math.Sqrt(units.Sum(d => d.MaxHealth * (1 + .12 * d.Armor)) *
                        units.Sum(d => (double)d.Attack * d.Speed));
                }
                var exits = engine.Map(state)[r].Exits(state.CurrentRoom);
                var options = exits.Select(i => (room: i, power: Strength(i))).OrderBy(x => x.power)
                    .ThenByDescending(x => x.room).ToArray();
                if (player == 0) _ratios.Add(options.First().power / options.Last().power);
                int door = options[0].room;
                if (player == 1 && disagree != null)
                {
                    door = exits.First(i => i != state.Rival.Votes[0]);
                    disagree();
                }
                bool veto = false;
                if (_audit != null)
                {
                    _audit.Votes++;
                    var doors = engine.Map(state)[r + 1].Doors;
                    int mystery = exits.Where(i => doors[i] == RoomKind.Mystery).DefaultIfEmpty(-1).First();
                    if (player == 1 && mystery >= 0 && mystery != door)
                    {
                        door = mystery;
                        veto = state.Rival.CanVeto(player);
                        if (veto) _audit.Vetoes++;
                    }
                }
                Send(Command.ChooseDoor(player, r, door, veto));
            }
            if (bot is Bot.Raisonnable or Bot.Archetype)
            {
                var units = p.Units.Where(x => !x.OnBench).OrderBy(x => x.InstanceId).ToArray();
                var targets = RunEngine.Arrange(units.Select(u => new UnitPlacement(
                    engine.PreparedDefinition(state, u, player), CombatSide.Player, u.Row, u.Column)).ToArray(),
                    engine.TerrainFor(state));
                for (int i = 0; i < units.Length; i++)
                    if (units[i].Column != targets[i].Column || units[i].Row != targets[i].Row)
                        Send(Command.Move(player, r, units[i].InstanceId, targets[i].Column, targets[i].Row));
            }
            if (engine.HasCombat(state) && bot == Bot.Adaptive && state.Counters.Length > 0 && state.Rival != null)
                Adapt(engine, state, player);
            Send(Command.Ready(player, r));
            return fusions;

            void Deploy()
            {
                foreach (var u in p.Units.Where(x => x.OnBench).OrderByDescending(x => x.Stars).ToArray())
                {
                    var board = p.Units.Where(x => !x.OnBench && !x.Hero).ToArray();
                    if (board.Length >= RunEngine.RecruitCapacity(state.Players.Length, p.Rank))
                    {
                        var weak = board.OrderBy(x => x.Stars).ThenBy(x => Data(x.Id).Cost).First();
                        if (!frozen && weak.Stars < u.Stars) Send(Command.Move(player, r, u.InstanceId, weak.Column, weak.Row));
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
