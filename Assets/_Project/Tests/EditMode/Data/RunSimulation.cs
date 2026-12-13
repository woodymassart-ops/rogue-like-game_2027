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
            Assert.That(smart, Is.InRange(.55, .65));
            Assert.Greater(naive, smart);
            Assert.Greater(smart, master);
            Assert.AreEqual(0, idiot);
        }

        [Test, Explicit("Duo avec réserve partagée")]
        public void SimulateDuo()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            Assert.That(Measure(db, Bot.Raisonnable, 1, 2), Is.InRange(.4, .7));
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
            Assert.That(solo.Wins * 100, Is.InRange(55 * count, 65 * count));
            Assert.That(duo.Wins * 100, Is.InRange(50 * count, 62 * count));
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
                    Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(1-i, state.Round, u.InstanceId, 0)).Success);
            }
        }

        private Command Encounter(RunEngine engine, RunState state)
        {
            int n = state.Events.Pending;
            int choice = n switch { 25 => 3, 27 => 2, 2 or 3 or 4 or 9 or 10 or 17 or 18 or 26 => 1, _ => 0 };
            int players = state.Players.Length;
            if (choice != 0 && Enumerable.Range(0, players).Any(i =>
                !string.IsNullOrEmpty(engine.Blocked(state, i, choice)))) choice = 0;
            _audit.Events++;
            if (choice != 0)
            {
                _audit.Played++;
                if (n >= 25) _audit.Duo[n-25]++;
            }
            return Command.Mystery(state.Round, choice, players == 2 ? choice : 0);
        }

        public RunState Play(GameDatabase db, ulong seed, Bot bot, List<ulong> hashes = null, bool reload = false,
            RivalSettings rival = null, int players = 1, bool coordinate = false,
            Action<CombatSetup> observeFinal = null)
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
                int fusions = 0;
                if (_audit != null)
                {
                    for (int i = 0; i < players; i++)
                        foreach (var u in RunEngine.PendingAwakenings(state.Players[i]))
                            Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(i, r, u.InstanceId, 0)).Success);
                    if (_audit.EnableRelay && players == 2) Relay(engine, state, ref fusions);
                }
                for (int j = 0; j < players; j++) fusions += Prepare(db, engine, state, bot, j, coordinate);
                var sample = new Sample
                {
                    Round = r, Act = engine.Plan[r].Act, Attempt = state.Attempt, Income = income, Fusions = fusions,
                    Spent = before - Gold(), Rank = state.Players.Average(p => p.Rank),
                    Two = state.Players.Sum(p => p.Units.Count(x => !x.OnBench && x.Stars == 2)),
                    Three = state.Players.Sum(p => p.Units.Count(x => !x.OnBench && x.Stars == 3))
                };
                var setup = state.Rival != null ? engine.BuildCombatSetup(state) :
                    engine.BuildCombatSetup(state, PrototypeManor.Enemies(db, r, players));
                if (r == 22 && state.Attempt == 0) observeFinal?.Invoke(setup);
                var result = CombatSimulator.Run(setup);
                hashes?.Add(result.Fingerprint);
                before = Gold();
                var applied = engine.ApplyCombatResult(state, result);
                if (!applied.Success) throw new InvalidOperationException(applied.Error);
                if (state.Events.Pending != 0 && !engine.Apply(state, _audit == null ? Command.Mystery(state.Round) : Encounter(engine, state)).Success)
                    throw new InvalidOperationException("Impossible de quitter la rencontre");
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

        private int Prepare(GameDatabase db, RunEngine engine, RunState state, Bot bot, int player, bool coordinate)
        {
            int fusions = 0;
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
                    .Where(i => !coordinate || player == 0 || !state.Players[0].Units.Any(u => u.Id == p.Offers[i]))
                    .Where(i => fill || p.Units.Any(u => u.Id == p.Offers[i] && u.Stars < 3))
                    .OrderByDescending(i => smart ? RunEngine.FusionStarsOnBuy(p, p.Offers[i]) : 0)
                    .ThenByDescending(i => engine.GetCost(p.Offers[i]) * (smart ? 1 : -1))
                    .ThenByDescending(i => Data(p.Offers[i]).Element is Element.Void or Element.Earth);
                int count = p.Units.Count;
                if (slots.Any(i => engine.Apply(state, Command.Buy(player, r, i, p.Offers[i])).Success))
                {
                    // Chaque fusion remplace trois unités par une, y compris en cascade.
                    fusions += (count + 1 - p.Units.Count) / 2;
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
                int door = right <= left ? 1 : 0;
                bool veto = false;
                if (_audit != null)
                {
                    _audit.Votes++;
                    var doors = engine.Map(state)[r + 1].Doors;
                    int mystery = doors.ToList().IndexOf(RoomKind.Mystery);
                    if (player == 1 && mystery >= 0 && mystery != door)
                    {
                        door = mystery;
                        veto = state.Rival.CanVeto(player);
                        if (veto) _audit.Vetoes++;
                    }
                }
                Send(Command.ChooseDoor(player, r, door, veto));
            }
            Send(Command.Ready(player, r));
            return fusions;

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
