using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using static RogueLikeGame.Gameplay.Run.RunEngine;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    public sealed class RivalTests
    {
        private static UnitDefinition Unit(string id) =>
            new UnitDefinition(id, id, Race.None, Element.None, 30, 5, 5);

        private static RunEngine Engine(int level = 1, int rounds = 22, bool enabled = true) =>
            new RunEngine(new[] { new CatalogUnit(Unit("human"), 1, 14) },
                new UnitDefinition("hero", "hero", Race.None, Element.None, 5000, 1000, 15),
                finalRound: rounds, rival: enabled ? new RivalSettings(Unit,level) : null);

        private static void Step(RunEngine engine, RunState state, bool leave = true)
        {
            for (int j = 0; j < state.Players.Length; j++)
            {
                var player = state.Players[j];
                if (player.Chest.Count >= ChestSize)
                    Assert.IsTrue(engine.Apply(state,Command.DiscardItem(j,state.Round,player.Chest[0].InstanceId)).Success);
                if (player.Loot.Count > 0) Assert.IsTrue(engine.Apply(state,Command.ChooseLoot(j,state.Round,0)).Success);
                Assert.IsTrue(engine.Apply(state,Command.Ready(j,state.Round)).Success);
            }
            if (state.Phase == RunPhase.Combat)
            {
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state));
                Assert.AreEqual(CombatOutcome.Victory,result.Outcome);
                Assert.IsTrue(engine.ApplyCombatResult(state,result).Success);
            }
            else Assert.AreEqual(RunPhase.Preparation, state.Phase);
            if (leave && state.Events.Pending != 0) Assert.IsTrue(engine.Apply(state,Command.Mystery(state.Round)).Success);
        }

        [Test]
        public void SavedEncounterNumbersKeepTheirRules()
        {
            // Une colonne par identifiant de sauvegarde, de 1 à 35 inclus.
            const string residents = "00100000020000001230000000012341234";
            Assert.IsFalse(Shared(0));
            Assert.AreEqual(2, ChoiceCount(0));
            Assert.IsTrue(Shared(int.MaxValue));
            Assert.AreEqual(3, ChoiceCount(int.MaxValue));
            const string shared = "00110100101001001010010010011111111";
            const string choices = "22222222232322322232522334333333333";
            for (int i = 0; i < residents.Length; i++)
            {
                int id = i + 1;
                Assert.AreEqual(residents[i] - '0', Resident(id), $"Resident {id}");
                Assert.AreEqual(shared[i] == '1', Shared(id), $"Shared {id}");
                Assert.AreEqual(choices[i] - '0', ChoiceCount(id), $"Choices {id}");
            }
        }

        [Test]
        public void TavernOccursOnMapAndSurvivesReload()
        {
            var engine = Engine();
            for (ulong seed = 1; seed <= 120; seed++)
            {
                var state = engine.Create(seed);
                NextMystery(engine, state);
                if (state.Events.Pending != Tavern) continue;
                var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(engine.ValidateLoad(copy).Success);
                Assert.AreEqual(engine.TavernOffer(state, 0), engine.TavernOffer(copy, 0));
                Assert.IsTrue(engine.Apply(copy, Command.Mystery(copy.Round)).Success);
                Assert.AreEqual(0, copy.Events.Pending);
                return;
            }
            Assert.Fail("Taverne absente des premières rencontres.");
        }

        [TestCase(17, 1, 3053834657u)]
        [TestCase(42, 1, 41430222u)]
        [TestCase(17, 2, 3835196354u)]
        [TestCase(42, 2, 4006534182u)]
        public void StableManorRun(int seed, int players, uint expected)
        {
            var engine = Engine();
            var state = engine.Create((ulong)seed, players);
            uint hash = 2166136261;
            void Mix(int value) => hash = unchecked((hash ^ (uint)value) * 16777619);
            for (int round = 1; round <= engine.FinalRound; round++)
            {
                Assert.AreEqual(round, state.Round);
                if (round < engine.FinalRound)
                {
                    int door = engine.Map(state)[round + 1].Doors.ToList().IndexOf(RoomKind.Mystery);
                    if (door >= 0)
                        for (int i = 0; i < players; i++)
                            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(i, round, door)).Success);
                }
                Step(engine, state, false);
                Mix(state.Events.Pending);
                if (state.Events.Pending != 0)
                    Assert.IsTrue(engine.Apply(state, Command.Mystery(state.Round)).Success);
                Mix(state.Veil);
                Mix((int)state.Phase);
                foreach (var player in state.Players) Mix(player.Lueurs);
            }
            Assert.AreEqual(RunPhase.Won, state.Phase);
            foreach (char door in state.Route) Mix(door);
            Assert.AreEqual(expected, hash);
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        [TestCase(11)]
        public void LoadInitialSnapshot(int version)
        {
            var engine = Engine(enabled: false);
            var state = engine.Create(42, 2);
            state.Version = version;
            if (version < 10)
            {
                state.Counters = null;
                foreach (var player in state.Players) player.Pacts = null;
            }
            Assert.IsTrue(engine.ValidateLoad(state).Success);
            Assert.AreEqual(CurrentVersion, state.Version);
            Assert.AreEqual(42UL, state.Seed);
            Assert.IsTrue(engine.ValidateLoad(state).Success);
        }

        [TestCase(true, 30)]
        [TestCase(false, 30)]
        [TestCase(false, 0)]
        public void DuoUpkeepProtectsIncomeAndOnlyChargesDeployedOwner(bool bench, int savings)
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            var owner = state.Players[0];
            Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, "human")).Success);
            var unit = owner.Units.Single(u => !u.Hero);
            unit.Stars = 3;
            unit.GrantedCopies = 8;
            unit.OnBench = bench;
            unit.Row = BoardRow.Front;
            unit.Column = 1;
            foreach (var player in state.Players) player.Lueurs = savings;
            Step(engine, state);
            int gross = state.Players[1].Lueurs - savings;
            Assert.Greater(gross, 4);
            Assert.AreEqual(bench ? gross : Math.Max(4, gross - 3), owner.Lueurs - savings);
        }

        [Test]
        public void UpkeepPreviewMatchesTheRuleAndIgnoresSolo()
        {
            var engine = Engine();
            var duo = engine.Create(42, 2);
            var owner = duo.Players[0];
            Assert.IsTrue(engine.Apply(duo, Command.Buy(0, 1, 0, "human")).Success);
            var unit = owner.Units.Single(u => !u.Hero);
            unit.Stars = 3;
            unit.OnBench = false;
            Assert.AreEqual(1, RunEngine.UpkeepUnits(duo, owner));
            Assert.AreEqual(RivalTables.DuoUpkeep, RunEngine.UpkeepCost(duo, owner));
            Assert.AreEqual(0, RunEngine.UpkeepCost(duo, duo.Players[1]));
            unit.OnBench = true;
            Assert.AreEqual(0, RunEngine.UpkeepCost(duo, owner));

            var solo = engine.Create(42, 1);
            Assert.IsTrue(engine.Apply(solo, Command.Buy(0, 1, 0, "human")).Success);
            var lone = solo.Players[0].Units.Single(u => !u.Hero);
            lone.Stars = 3;
            lone.OnBench = false;
            Assert.AreEqual(0, RunEngine.UpkeepCost(solo, solo.Players[0]));
        }

        private static void NextMystery(RunEngine engine, RunState state)
        {
            while (state.Round < 19)
            {
                var column = engine.Map(state)[state.Round + 1];
                int door = column.Doors.ToList().IndexOf(RoomKind.Mystery);
                for (int i = 0; i < state.Players.Length; i++)
                {
                    if (door >= 0)
                        Assert.IsTrue(engine.Apply(state,Command.ChooseDoor(i,state.Round,door)).Success);
                    // Privilégier les communs pour laisser des reliques uniques à l’urne.
                    int common = state.Players[i].Loot.FindIndex(id => ManorItems.Find(id).Rarity == ItemRarity.Common);
                    if (common >= 0 && state.Players[i].Chest.Count < ChestSize)
                        Assert.IsTrue(engine.Apply(state,Command.ChooseLoot(i,state.Round,common)).Success);
                    foreach (var item in state.Players[i].Chest.ToArray())
                        Assert.IsTrue(engine.Apply(state,Command.DiscardItem(i,state.Round,item.InstanceId)).Success);
                }
                Step(engine,state,false);
                if (state.Events.Pending == 0) continue;
                Assert.IsTrue(engine.ValidateLoad(state).Success,"entrée " + state.Round);
                return;
            }
            Assert.Fail("Mystère absent");
        }

        private static void ResolveOnce(RunEngine engine, RunState state, int first = 0, int second = 0, int mask = 0)
        {
            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(copy).Success);
            var cmd = Command.Mystery(state.Round,first,second,mask);
            var result = engine.Apply(state,cmd);
            Assert.IsTrue(result.Success,result.Error);
            Assert.IsTrue(engine.Apply(copy,cmd).Success);
            Assert.IsTrue(engine.ValidateLoad(state).Success,"sortie " + state.Round);
            string expected = JsonUtility.ToJson(state);
            Assert.AreEqual(expected,JsonUtility.ToJson(copy));
            Assert.IsFalse(engine.Apply(state,cmd).Success);
            Assert.AreEqual(expected,JsonUtility.ToJson(state));
        }

        [Test]
        public void SecretIsBoundedAndObservationSurvivesReload()
        {
            var engine = Engine();
            bool gain = false, loss = false;
            for (ulong seed = 0; seed < 100; seed++)
            {
                var s = engine.Create(seed,2);
                NextMystery(engine,s);
                if (!IsVisit(s.Events.Pending)) continue;
                var observer = Command.Observe(1,s.Round);
                s.Players[1].Lueurs = 0;
                Assert.IsFalse(engine.Apply(s,observer).Success);
                s.Players[1].Lueurs = 2;
                s.Players[0].Lueurs = 3;
                int veil = s.Veil;
                int expected = RunEngine.ResidentGold(s,0,3);
                Assert.IsTrue(engine.Apply(s,observer).Success);
                Assert.AreEqual(1,s.Players[1].Lueurs);
                Assert.IsFalse(engine.Apply(s,Command.Observe(0,s.Round)).Success);
                ResolveOnce(engine,s,3,3);
                var gold = s.Events.Choices.Last().Gold;
                Assert.AreEqual(expected,gold[0]);
                Assert.GreaterOrEqual(gold[0],-2);
                Assert.GreaterOrEqual(gold[1],-1);
                Assert.AreEqual(veil,s.Veil);
                Assert.AreEqual(0,s.Events.Observer);
                gain |= expected > 0;
                loss |= expected == -2;
            }
            Assert.IsTrue(gain && loss);
        }

        [TestCase(1,1)]
        [TestCase(2,-1)]
        public void ReturnOfferRemembersVote(int choice,int standing)
        {
            var engine = Engine();
            for (ulong seed = 0; seed < 100; seed++)
            {
                var s = engine.Create(seed,1);
                NextMystery(engine,s);
                int n = s.Events.Pending;
                if (!IsVisit(n)) continue;
                Assert.IsFalse(engine.Apply(s,Command.Observe(0,s.Round)).Success);
                ResolveOnce(engine,s,choice);
                Assert.AreEqual(standing,RunEngine.Reputation(s.Events,RunEngine.Resident(n)));
                s.Events.Pending = n+4;
                Assert.AreEqual(2+standing,RunEngine.ResidentGold(s,0,1));
                return;
            }
            Assert.Fail("Rencontre absente");
        }

        [Test]
        public void DisclosureFollowsEachChoice()
        {
            for (int n = 28; n <= 35; n++)
            {
                Assert.AreEqual(Disclosure.Visible,RunEngine.Information(n,1));
                Assert.AreEqual(Disclosure.Vague,RunEngine.Information(n,2));
                Assert.AreEqual(Disclosure.Hidden,RunEngine.Information(n,3));
            }
            Assert.AreEqual(Disclosure.Visible,RunEngine.Information(19,3));
        }

        [Test]
        public void VersionTenPreservesOpenRoom()
        {
            var engine = Engine();
            var s = engine.Create(42,2);
            NextMystery(engine,s);
            int room = s.Events.Pending;
            Assert.Less(room,28);
            s.Version = 10;
            Assert.IsTrue(engine.ValidateLoad(s).Success);
            Assert.AreEqual(RunEngine.CurrentVersion, s.Version);
            Assert.AreEqual(room,s.Events.Pending);
            ResolveOnce(engine,s);
            Assert.IsFalse(s.Events.LegacyRoom);
        }

        [Test]
        public void TwoHundredPairedRoutesHaveUniqueEventsAndSharedDice()
        {
            var engine = Engine();
            int rooms = 0, rolls = 0;
            for (ulong seed = 0; seed < 200; seed++)
            {
                var s = engine.Create(seed,2);
                for (int j = 0; j < 6; j++)
                {
                    NextMystery(engine,s);
                    int n = s.Events.Pending;
                    Assert.IsFalse(s.Events.Seen.Contains(n));
                    if (j == 4 && !s.Events.Seen.Any(id => id is >= 25 and <= 27)) Assert.AreEqual(27,n);
                    foreach (var owner in s.Players) owner.Lueurs = 30;
                    int choice = n == 2 ? 2 : 0;
                    var cmd = Command.Mystery(s.Round,choice,choice);
                    var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(s));
                    Assert.IsTrue(engine.ValidateLoad(copy).Success);
                    Assert.IsTrue(engine.Apply(copy,cmd).Success);
                    Assert.IsTrue(engine.Apply(s,cmd).Success);
                    Assert.AreEqual(JsonUtility.ToJson(s),JsonUtility.ToJson(copy));
                    if (n == 2)
                    {
                        rolls++;
                        Assert.AreEqual(s.Players[0].Lueurs,s.Players[1].Lueurs);
                    }
                    rooms++;
                }
            }
            Console.WriteLine($"{rooms} salles, {rolls} paris communs");
            Assert.Greater(rolls,0);
        }

        [Test]
        public void DoubleFollowUpPreservesServicesAndSafeDoors()
        {
            var engine = Engine();
            var state = engine.Create(1,2);
            state.Events.Promise = state.Events.Loans = 1;
            for (ulong seed = 0; seed < 10000; seed++)
            {
                state.Seed = seed;
                var map = engine.Map(state);
                var forks = map.Act(2).Where(c => c.IsFork).ToArray();
                var doors = forks.SelectMany(c => c.Doors).ToArray();
                Assert.AreEqual(3,doors.Count(x => x == RoomKind.Mystery));
                Assert.IsNull(ManorMap.Validate(map));
                var services = forks.Where(c => c.Local < 6).SelectMany(c => c.Doors.Take(2));
                foreach (var kind in new[] { RoomKind.Rest, RoomKind.Merchant, RoomKind.Treasure })
                    Assert.AreEqual(1, services.Count(k => k == kind));
                Assert.IsTrue(forks.All(c => Enumerable.Range(0,c.Doors.Count).Any(i =>
                    c.Doors[i] != RoomKind.Mystery && !map.Audacious(c.Round,i,1))));
            }
        }

        [Test]
        public void DoubleSuiteAndReservedUrnSurviveReload()
        {
            var engine = Engine();
            var s = engine.Create(55,2);
            foreach (int n in new[] { 3,2,7,10,17,18,27 })
            {
                NextMystery(engine,s);
                Assert.AreEqual(n,s.Events.Pending);
                if (n == 3) ResolveOnce(engine,s,1,1);
                else if (n == 10)
                {
                    foreach (var p in s.Players) p.Lueurs = 15;
                    ResolveOnce(engine,s,2,0);
                    Assert.AreEqual(7,s.Players[1].Lueurs - s.Players[0].Lueurs);
                    var forks = engine.Map(s).Act(2).Where(c => c.Doors.Contains(RoomKind.Mystery)).ToArray();
                    Assert.AreEqual(3,forks.Length);
                    CollectionAssert.AreEquivalent(new[] { 17,18,0 },forks.Select(c => engine.FollowUp(s,c.Round)));
                }
                else if (n == 17)
                {
                    s.Veil = 20;
                    ResolveOnce(engine,s,1,1);
                    Assert.AreEqual(24,s.Veil);
                    CollectionAssert.AreEqual(new[] {15,15},s.Events.Mana);
                }
                else if (n == 18)
                {
                    bool paid = LoanPaid(s,0);
                    foreach (var p in s.Players) p.Lueurs = 30;
                    Assert.IsFalse(engine.Apply(s,Command.Mystery(s.Round,1,1)).Success);
                    ResolveOnce(engine,s,1);
                    Assert.AreEqual(paid ? 12 : 3,s.Players[0].Lueurs - s.Players[1].Lueurs);
                }
                else ResolveOnce(engine,s);
            }
            Assert.AreEqual(7,s.Events.Seen.Distinct().Count());
        }

        [Test]
        public void ChessNeedsConsentAndReservesOnlyFirstMystery()
        {
            var engine = Engine();
            var s = engine.Create(19,2);
            NextMystery(engine,s);
            Assert.AreEqual(4,s.Events.Pending);
            foreach (var p in s.Players) p.Lueurs = 10;
            string before = JsonUtility.ToJson(s);
            Assert.IsFalse(engine.Apply(s,Command.Mystery(s.Round,2,0,1)).Success);
            Assert.AreEqual(before,JsonUtility.ToJson(s));
            ResolveOnce(engine,s,2,2);
            NextMystery(engine,s);
            ResolveOnce(engine,s);
            NextMystery(engine,s);
            Assert.AreEqual(9,s.Events.Pending);
            ResolveOnce(engine,s,1,2,2);
            CollectionAssert.AreEqual(new[] { false,true },s.Rival.Spent);
        }

        [TestCase(1,1,6)]
        [TestCase(1,2,3)]
        [TestCase(2,1,0)]
        public void UniqueKeyHasOneOwnerOrTwoGifts(int left,int right,int difference)
        {
            var engine = Engine();
            var s = engine.Create(1,2);
            NextMystery(engine,s);
            Assert.AreEqual(25,s.Events.Pending);
            foreach (var p in s.Players) p.Lueurs = 30;
            ResolveOnce(engine,s,left,right);
            Assert.AreEqual(difference,Math.Abs(s.Players[1].Lueurs - s.Players[0].Lueurs));
            Assert.AreEqual(difference == 0 ? 0 : 1,s.Players.Sum(p => p.Chest.Count));
            Assert.AreEqual(difference == 3 ? 1 : 0,s.Rival.Spent.Count(x => x));
        }

        [Test]
        public void ForcedLockCannotKillAndOnlyChargesOnce()
        {
            var engine = Engine();
            int successes = 0, failures = 0;
            for (ulong seed = 0; seed < 100; seed++)
            {
                var s = engine.Create(seed,2);
                NextMystery(engine,s);
                if (s.Events.Pending != 25) continue;
                s.Veil = 2;
                Assert.IsFalse(engine.Apply(s,Command.Mystery(s.Round,3,3)).Success);
                s.Veil = 3;
                ResolveOnce(engine,s,3,3);
                if (s.Veil == 1) failures++;
                else { Assert.AreEqual(3,s.Veil); successes++; }
                Assert.IsTrue(s.Players.All(p => p.Chest.Count == (s.Veil == 1 ? 0 : 1)));
            }
            Assert.Greater(successes,0);
            Assert.Greater(failures,0);
        }

        [Test]
        public void BookChecksBothPursesBeforeGiving()
        {
            var engine = Engine();
            var s = engine.Create(1,2);
            do
            {
                NextMystery(engine,s);
                if (s.Events.Pending == 26) break;
                ResolveOnce(engine,s);
            } while (true);
            s.Players[0].Lueurs = 30;
            s.Players[1].Lueurs = 4;
            string before = JsonUtility.ToJson(s);
            Assert.IsFalse(engine.Apply(s,Command.Mystery(s.Round,1,1)).Success);
            Assert.AreEqual(before,JsonUtility.ToJson(s));
            s.Players[1].Lueurs = 30;
            var mutual = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(s));
            ResolveOnce(engine,mutual,1,1);
            CollectionAssert.AreEqual(new[] {5,5},mutual.Events.Choices.Last().Gold);
            ResolveOnce(engine,s,1,2);
            CollectionAssert.AreEqual(new[] {-2,7},s.Events.Choices.Last().Gold);
            // Le donneur passe sous 30 et perd aussi un point d’intérêt.
            Assert.AreEqual(10,s.Players[1].Lueurs-s.Players[0].Lueurs);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void UrnRequiresConsentOrTransfersOneRecruit(bool veil)
        {
            var engine = Engine();
            var s = engine.Create(3,2);
            s.Reserve[0].Remaining--;
            s.Players[0].Units.Add(new RunUnit { Id = "human", InstanceId = s.NextUnitId++, OnBench = !veil, Column = 1 });
            do
            {
                NextMystery(engine,s);
                if (s.Events.Pending == 27) break;
                ResolveOnce(engine,s);
            } while (true);
            string before = JsonUtility.ToJson(s);
            Assert.IsFalse(engine.Apply(s,Command.Mystery(s.Round,2,0)).Success);
            Assert.AreEqual(before,JsonUtility.ToJson(s));
            int initial = s.Veil;
            if (veil)
            {
                ResolveOnce(engine,s,2,2);
                Assert.AreEqual(initial-3,s.Veil);
                var promoted = s.Players[0].Units.Single(u => !u.Hero);
                Assert.AreEqual(2,promoted.Stars);
                Assert.AreEqual(2,promoted.GrantedCopies);
                int stock = s.Reserve[0].Remaining;
                Assert.IsTrue(engine.Apply(s,Command.Sell(0,s.Round,promoted.InstanceId)).Success);
                Assert.AreEqual(stock+1,s.Reserve[0].Remaining + s.Rival.Revenants.Sum(g => g.Stars));
                Assert.IsTrue(engine.ValidateLoad(s).Success);
            }
            else
            {
                ResolveOnce(engine,s,1,0);
                Assert.AreEqual(initial,s.Veil);
                Assert.AreEqual(1,s.Events.Relics);
                Assert.AreEqual(1,s.Players[1].Chest.Count);
                Assert.AreEqual(0,s.Rival.Revenants.Single().Owner);
                Step(engine,s);
                Assert.IsTrue(engine.EnemiesOf(s).Any(x => x.Ghost));
            }
        }

        private static IEnumerable<RunState> Rounds(RunEngine engine, int players = 1, ulong seed = 42)
        {
            var state = engine.Create(seed,players);
            for (int k = 1; k <= 22; k++)
            {
                Assert.AreEqual(k,state.Round);
                yield return state;
                if (k < 22) Step(engine,state);
            }
        }

        [Test]
        public void ViewingFloorDoesNotChangeSimulationFingerprints()
        {
            var engine = Engine();
            string Preview(RunState state)
            {
                var map = engine.Map(state);
                var exits = map[state.Round].Exits(state.CurrentRoom);
                foreach (var column in map.Act(map[System.Math.Min(22, state.Round + 1)].Act))
                for (int i = 0; i < column.Doors.Count; i++)
                {
                    if (column.Doors[i] == RoomKind.Mystery) engine.PreviewTavern(state, column);
                    if (column.Round == state.Round + 1 && exits.Contains(i))
                        Assert.That(engine.PreviewTerrain(state, i), Is.Not.Empty);
                    UI.ManorPlan.CenterPercent(map.Seed, column, i);
                    UI.ManorPlan.Revealed(column, i, state.Round, state.Route, exits);
                }
                return RivalFingerprint(state);
            }
            CollectionAssert.AreEqual(Rounds(Engine(), 2).Select(RivalFingerprint).ToArray(),
                Rounds(engine, 2).Select(Preview).ToArray());
        }

        private static string Wave(IEnumerable<RunEnemy> enemies) =>
            string.Join(";",enemies.Select(e => (e.Placement.Definition.Id,e.Placement.Definition.Stars,
                e.Placement.Row,e.Placement.Column,e.Placement.Definition.MaxHealth,e.Weight,string.Join(",",e.Items)).ToString()));

        [Test]
        public void DailyUsesUtcAndSharesAnIdenticalStartPerMode()
        {
            var date = new DateTimeOffset(2026, 12, 14, 0, 30, 0, TimeSpan.FromHours(1));
            var seed = RunTicket.DailySeed(date);
            Assert.AreEqual(seed, RunTicket.DailySeed(date.ToUniversalTime().AddHours(-22)));
            Assert.AreNotEqual(seed, RunTicket.DailySeed(date.AddMinutes(30)));
            Assert.AreNotEqual(seed, RunTicket.DailySeed(date, 2));
            var state = Engine().Create(seed);
            Assert.AreEqual(JsonUtility.ToJson(state), JsonUtility.ToJson(Engine().Create(seed)));
            Assert.AreNotEqual(state.Ticket.ToString(), Engine(2).Create(seed).Ticket.ToString());
            Assert.AreNotEqual(state.Ticket.ToString(), Engine().Create(seed, 2).Ticket.ToString());
        }

        [Test]
        public void TicketChecksCatalogModeAndRulesBeforeRestart()
        {
            var engine = Engine();
            var state = engine.Create(1);
            var ticket = engine.Create(ulong.MaxValue).Ticket.ToString();
            Assert.IsTrue(state.Ticket.TryReadSeed(ticket, out ulong seed));
            Assert.AreEqual(ulong.MaxValue, seed);
            Assert.IsFalse(state.Ticket.TryReadSeed(ticket + "x", out _));
            Assert.IsFalse(engine.Create(1, 2).Ticket.TryReadSeed(ticket, out _));
            state.Version = 8;
            Assert.AreEqual(CommandError.Version, engine.ValidateLoad(state).Code);
            state.Version = 7;
            Assert.AreEqual(CommandError.Version, engine.ValidateLoad(state).Code);
            state.Version = 6;
            Assert.IsFalse(state.Ticket.TryReadSeed(ticket, out _));
            Assert.AreEqual(CommandError.Version, engine.ValidateLoad(state).Code);
        }

        [TestCase(RoomKind.Rest, 26)]
        [TestCase(RoomKind.Rest, 29)]
        [TestCase(RoomKind.Rest, 30)]
        [TestCase(RoomKind.Combat, 26)]
        [TestCase(RoomKind.Treasure, 26)]
        [TestCase(RoomKind.Merchant, 26)]
        public void RoomResolvesOnceBeforeInterestAndSurvivesReload(RoomKind kind, int veil)
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            var col = engine.Map(42).Act(0).First(c => c.IsFork && c.Doors.Contains(kind));
            while (state.Round < col.Round - 1) Step(engine, state);
            int door = col.Doors.ToList().IndexOf(kind);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, state.Round, door)).Success);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(1, state.Round, door)).Success);
            if (kind == RoomKind.Merchant)
                Assert.IsTrue(engine.Apply(state, Command.ToggleMerchant(0, state.Round)).Success);
            state.Veil = veil;
            foreach (var p in state.Players) p.Lueurs = 10;
            var saved = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(saved).Success);
            Step(engine, state);
            Step(engine, saved);
            Assert.AreEqual(JsonUtility.ToJson(state), JsonUtility.ToJson(saved));
            Assert.AreEqual(door, state.Route.Last() - '0');
            Assert.AreEqual(kind == RoomKind.Rest ? Math.Min(30, veil + 2) : veil, state.Veil);
            var player = state.Players[0];
            Assert.AreEqual(kind == RoomKind.Merchant ? 3 : 0, state.Players[1].Lueurs - player.Lueurs);
            if (kind is RoomKind.Merchant or RoomKind.Treasure)
                Assert.AreEqual(engine.RoomItem(42, col.Round, door).Id, player.Chest.Last().Id);
            Assert.AreEqual(kind == RoomKind.Combat || kind == RoomKind.Rest && veil == 30, player.FreeRoll);
            Assert.IsTrue(engine.ValidateLoad(state).Success);
            if (player.FreeRoll)
            {
                int before = player.Lueurs;
                Assert.IsTrue(engine.Apply(state, Command.Reroll(0, state.Round)).Success);
                Assert.AreEqual(before, player.Lueurs);
                Assert.IsFalse(player.FreeRoll);
            }
            state.Route = "1" + state.Route.Substring(1);
            Assert.IsFalse(engine.ValidateLoad(state).Success);
        }

        [Test]
        public void FourthRoomKeepsItsPreviewCountersAndRouteAfterReload()
        {
            var engine = Engine();
            var state = engine.Create(3, 1, 1);
            foreach (int room in new[] { 1, 2, 3 })
            {
                int next = state.Round + 1;
                Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, state.Round, room)).Success);
                var counters = PreviewCounters(state, room);
                string expected = Wave(engine.PreviewRival(state, next));
                state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(engine.ValidateLoad(state).Success);
                Step(engine, state);
                Assert.AreEqual(room, state.CurrentRoom);
                Assert.AreEqual(expected, Wave(engine.EnemiesOf(state)));
                CollectionAssert.AreEqual(counters, state.Counters);
            }
            Assert.AreEqual("0123", state.Route);
            Assert.IsTrue(engine.ValidateLoad(state).Success);
            state.Route = "0023";
            Assert.IsFalse(engine.ValidateLoad(state).Success);
        }

        [Test]
        public void IndependentEnginesAgreeOnRoomsAndEdges()
        {
            var a = Engine();
            var b = Engine();
            for (ulong seed = 0; seed < 50; seed++)
            foreach (var column in a.Map(seed).Columns)
            {
                var other = b.Map(seed)[column.Round];
                CollectionAssert.AreEqual(column.Doors, other.Doors);
                for (int i = 0; i < column.Doors.Count; i++)
                    CollectionAssert.AreEqual(column.Exits(i), other.Exits(i));
            }
        }

        [Test]
        public void MissingEdgeRejectsVoteAndForgedSave()
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            Step(engine, state);
            var map = engine.Map(state);
            int blocked = Enumerable.Range(0, map[3].Doors.Count).Except(map[2].Exits(state.CurrentRoom)).First();
            Assert.IsFalse(engine.Apply(state, Command.ChooseDoor(0, 2, blocked)).Success);
            state.Rival.Votes[0] = blocked;
            Assert.IsFalse(engine.ValidateLoad(state).Success);
        }

        [Test]
        public void DoorsFollowScheduleAndDefaultToFirst()
        {
            var engine = Engine();
            string expected = null;
            foreach (var state in Rounds(engine))
            {
                if (expected != null) Assert.AreEqual(expected, Wave(engine.EnemiesOf(state)));
                int next = state.Round + 1;
                if (next > 22) break;
                var exits = engine.Map(state)[state.Round].Exits(state.CurrentRoom);
                Assert.AreEqual(exits.Count, state.Rival.DoorCount);
                Assert.AreEqual(exits[0], state.Rival.SelectedDoor);
                foreach (int room in Enumerable.Range(0, engine.Map(state)[next].Doors.Count).Except(exits))
                    Assert.IsFalse(engine.Apply(state, Command.ChooseDoor(0, state.Round, room)).Success);
                foreach (var team in state.Rival.OtherTeams)
                    Assert.AreNotEqual(state.Rival.Teams[1].Plan, team.Plan);
                expected = Wave(engine.PreviewRival(state, next));
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void DoorVoteSurvivesReloadAndCommitsPreview(int players)
        {
            var engine = Engine();
            var state = engine.Create(42, players);
            string expected = Wave(engine.PreviewRival(state, 2, door: 1));
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, 1, 1)).Success);
            if (players == 2) Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(1, 1, 0)).Success);
            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(copy).Success);
            Assert.AreEqual(1, copy.Rival.SelectedDoor);
            Assert.AreEqual(expected, Wave(engine.PreviewRival(copy, 2)));
            Step(engine, state);
            Step(engine, copy);
            Assert.AreEqual(expected, Wave(engine.EnemiesOf(copy)));
            Assert.AreEqual(RivalFingerprint(state), RivalFingerprint(copy));
            Assert.IsTrue(engine.ValidateLoad(copy).Success);
            Assert.AreEqual(engine.Map(copy)[2].Exits(copy.CurrentRoom)[0], copy.Rival.SelectedDoor);
            Assert.AreEqual(1, copy.Rival.Teams[0].Door);
        }

        [Test]
        public void DoorRewardIsPaidAfterTheAnnouncedFight()
        {
            var engine = Engine();
            int Gold(int door)
            {
                var state = engine.Create(42, 1);
                Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, 1, door)).Success);
                Step(engine, state);
                int before = state.Players[0].Lueurs;
                Step(engine, state);
                return state.Players[0].Lueurs - before;
            }
            // La porte 0 est une visite, la porte 1 ajoute le butin du combat et l’audace.
            Assert.AreEqual(3 + RivalTables.AudacityReward, Gold(1) - Gold(0));
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void VetoOnlyChargesWinnerAtEntry(bool left, bool right)
        {
            var engine = Engine();
            var winners = new HashSet<int>();
            for (ulong seed = 0; seed < 16; seed++)
            {
                var state = engine.Create(seed, 2);
                Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, 1, 0, left)).Success);
                Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(1, 1, 1, right)).Success);
                int winner = left == right ? state.Rival.TiePlayer : left ? 0 : 1;
                winners.Add(winner);
                Assert.AreEqual(winner, state.Rival.SelectedDoor);
                Assert.IsFalse(state.Rival.Spent.Any(v => v));
                var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(engine.ValidateLoad(copy).Success);
                Step(engine, copy);
                Assert.AreEqual(winner, copy.Rival.Teams[0].Door);
                Assert.AreEqual(left || right, copy.Rival.Spent[winner]);
                Assert.IsFalse(copy.Rival.Spent[1 - winner]);
                Assert.AreEqual(!(left || right), copy.Rival.CanVeto(winner));
                Assert.AreEqual(!(left || right) && copy.Rival.DoorCount > 1,
                    engine.Apply(copy, Command.ChooseDoor(winner, 2, copy.Rival.SelectedDoor, true)).Success);
            }
            Assert.AreEqual(left == right ? 2 : 1, winners.Count);
        }

        [Test]
        public void AgreementPreservesTokensAndActRestoresThem()
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            foreach (int i in new[] { 0, 1 })
                Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(i, 1, 1, true)).Success);
            Step(engine, state);
            Assert.IsFalse(state.Rival.Spent.Any(v => v));
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(1, 2, engine.Map(state)[2].Exits(state.CurrentRoom).Last(), true)).Success);
            while (state.Round < 7) Step(engine, state);
            Assert.IsTrue(state.Rival.Spent[1]);
            Step(engine, state);
            Assert.IsTrue(state.Rival.CanVeto(1));
        }

        [Test]
        public void AudacityDoesNotRaiseTwiceOrRewritePreview()
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            Assert.IsTrue(engine.Map(42).Audacious(2, 1, 1));
            string announced = Wave(engine.PreviewRival(state, 2, door: 1));
            foreach (int i in new[] { 0, 1 })
                Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(i, 1, 1)).Success);
            Step(engine, state);
            Assert.AreEqual(2, state.Rival.Interest);
            Assert.AreEqual(announced, Wave(engine.EnemiesOf(state)));
            state.Rival.AcceptMalus(2);
            Step(engine, state);
            Assert.AreEqual(2, state.Rival.Interest);
        }

        [Test]
        public void DukeCapsBudgetAndSuppressesAudacity()
        {
            var engine = Engine(3);
            var duke = new RivalSettings(Unit, 3);
            var state = engine.Create(42, 2);
            var map = engine.Map(42);
            for (int act = 0; act < 3; act++)
            {
                var bold = map.Act(act).Single(c => map.Audacious(c.Round, 1, 2));
                Assert.IsFalse(bold.Doors.Contains(RoomKind.Mystery));
                Assert.IsFalse(map.Act(act).Any(c => map.Audacious(c.Round, 1, 3)));
                var line = engine.Plan[bold.Round];
                if (act < 2) Assert.AreEqual(duke.Income(line, true), duke.Income(line, true, 5));
                else Assert.Greater(duke.Income(line, true, 5), duke.Income(line, true));
            }
            state.Rival.AcceptMalus(1);
            Step(engine, state);
            Assert.AreEqual(1, state.Rival.Interest);
            while (state.Round < 7) Step(engine, state);
            Assert.AreEqual(2, state.Rival.Interest, "Seuls deux combats ont augmenté l’intérêt.");
            while (state.Round < 20) Step(engine, state);
            Assert.AreEqual(5, state.Rival.Interest);
        }

        [Test]
        public void ReadyLocksOnlyThatPlayersVote()
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            Assert.IsFalse(engine.Apply(state, Command.ChooseDoor(0, 1, -1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            Assert.AreEqual(CommandError.AlreadyReady, engine.Apply(state, Command.ChooseDoor(0, 1, 1)).Code);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(1, 1, 1)).Success);
            Assert.AreEqual(1, state.Rival.Votes[1]);
            Assert.AreEqual(0, state.Rival.SelectedDoor);
        }

        [Test]
        public void GiftIsNotASale()
        {
            var engine = Engine();
            var state = engine.Create(42, 2);
            Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, "human")).Success);
            int id = state.Players[0].Units.Single(u => !u.Hero).InstanceId;
            Assert.IsTrue(engine.Apply(state, Command.GiveUnit(0, 1, id)).Success);
            Assert.IsTrue(engine.Apply(state, Command.ReplyRelay(1, 1, id, true)).Success);
            Assert.IsEmpty(state.Rival.Revenants);
        }

        [Test]
        public void TwoStarRevenantLeavesInterestAndRecruitmentBonuses()
        {
            var engine = Engine();
            var state = engine.Create(42);
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, i, "human")).Success);
            var sold = state.Players[0].Units.Single(u => !u.Hero);
            Assert.AreEqual(2, sold.Stars);
            Assert.IsTrue(engine.Apply(state, Command.Sell(0, 1, sold.InstanceId)).Success);
            Assert.AreEqual(engine.Plan[3].RivalIncome, state.Rival.Revenants.Single().Price);
            var side = state.Rival.Sides[0];
            side.Army.Lueurs = 0;
            int next = side.NextUnitId;
            Step(engine, state);
            Assert.AreEqual(1, state.Rival.Interest);
            foreach (var army in new[] { state.Rival.Sides[0], state.Rival.Alternative[0] })
                Assert.AreEqual(1 + RivalTables.RecruitmentBonus, army.NextUnitId - next + army.Army.Lueurs);
            Assert.AreEqual(2, engine.PreviewRival(state, 3).Single(e => e.Ghost).Placement.Definition.Stars);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RevenantSurvivesBothDoorsAndReturnsOnce(bool full)
        {
            var engine = Engine();
            // Choisir une graine dont la troisième colonne offre un vrai combat accessible.
            var seed = Enumerable.Range(1, 100).Select(n => (ulong)n).First(n =>
                engine.Map(n)[2].Exits(0).Any(i => engine.Map(n)[3].Doors[i] is RoomKind.Combat or RoomKind.Elite));
            var state = engine.Create(seed);
            Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, "human")).Success);
            int id = state.Players[0].Units.Single(u => !u.Hero).InstanceId;
            Assert.IsTrue(engine.Apply(state, Command.Sell(0, 1, id)).Success);
            RunState Reload()
            {
                var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(engine.ValidateLoad(copy).Success);
                Assert.AreEqual(RivalFingerprint(state), RivalFingerprint(copy));
                return copy;
            }
            state = Reload();
            var ticket = state.Rival.Revenants.Single();
            Assert.AreEqual(1, ticket.Price);
            Assert.AreEqual(3, ticket.Round);
            Step(engine, state);
            state = Reload();
            for (int door = 0; door < 2; door++)
            {
                var enemy = engine.PreviewRival(state, 3, door: door).Single(e => e.Ghost);
                Assert.AreEqual("human", enemy.Placement.Definition.Id);
                Assert.AreEqual(1, enemy.Placement.Definition.Stars);
                Assert.IsEmpty(enemy.Items);
            }
            var map = engine.Map(state);
            int fight = map[2].Exits(state.CurrentRoom).First(i => map[3].Doors[i] is RoomKind.Combat or RoomKind.Elite);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, 2, fight)).Success);
            Step(engine, state);
            state = Reload();
            Assert.IsTrue(engine.EnemiesOf(state).Any(e => e.Ghost));
            if (full)
                for (int i = 0; i < BenchSize; i++)
                    state.Players[0].Units.Add(new RunUnit { Id = "human", InstanceId = state.NextUnitId++,
                        Column = i, OnBench = true });
            Step(engine, state);
            Assert.AreEqual("human", state.Rival.ReturnId);
            Assert.AreEqual(full, state.Rival.BenchFull);
            var returned = state.Players[0].Units.SingleOrDefault(u => u.InstanceId == id);
            if (full) Assert.IsNull(returned);
            else
            {
                Assert.IsTrue(returned.OnBench && returned.Returned);
                state = Reload();
                Assert.IsTrue(engine.Apply(state, Command.Sell(0, 4, id)).Success);
            }
            Assert.IsEmpty(state.Rival.Revenants);
        }

        [Test]
        public void SameSeedSameRival()
        {
            string[] Play(ulong seed) => Rounds(Engine(),1,seed).Select(RivalFingerprint).ToArray();
            CollectionAssert.AreEqual(Play(1),Play(1));
            CollectionAssert.AreNotEqual(Play(1),Play(2));
            var e = Engine();
            string[] Waves(ulong seed) => Rounds(e,1,seed).Select(s => Wave(e.EnemiesOf(s))).ToArray();
            CollectionAssert.AreNotEqual(Waves(1),Waves(2));
        }

        [Test]
        public void RivalSurvivesSaveLoad()
        {
            var engine = Engine();
            var state = Rounds(engine).ElementAt(14);
            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(copy).Success);
            while (state.Round < 22)
            {
                Assert.AreEqual(RivalFingerprint(state),RivalFingerprint(copy));
                Step(engine,state);
                Step(engine,copy);
            }
            Assert.AreEqual(RivalFingerprint(state),RivalFingerprint(copy));
            copy.Rival.Sides[0].Pool[0].Remaining++;
            Assert.IsFalse(engine.ValidateLoad(copy).Success);
        }

        [Test]
        public void RivalNeverReadsHiddenState()
        {
            var e = Engine();
            var a = e.Create(33);
            var b = e.Create(33);
            var p = b.Players[0];
            p.Lueurs += 30;
            p.Locked[0] = true;
            p.Offers[1] = "";
            p.ShopRandom.State++;
            p.Chest.Add(new ItemInstance { Id = "cotte", InstanceId = 50 });
            p.Units.Add(new RunUnit { Id = "human", OnBench = true, Stars = 3 });
            Step(e,a);
            Step(e,b);
            Assert.AreEqual(RivalFingerprint(a),RivalFingerprint(b));
        }

        [Test]
        public void TeamIsFrozenDuringPreparation()
        {
            var e = Engine();
            var state = e.Create(1);
            var before = Wave(e.EnemiesOf(state));
            var move = Command.Move(0,1,1,4);
            var turns = e.ForecastTurnOrder(state, 6, move).Select(t => (t.actor,t.time)).ToArray();
            Assert.IsTrue(e.Apply(state,move).Success);
            Assert.AreEqual(before,Wave(e.EnemiesOf(state)));
            CollectionAssert.AreEqual(turns,e.ForecastTurnOrder(state,6).Select(t => (t.actor,t.time)));
        }

        [Test]
        public void NextRoundIsComposedOneRoundAhead()
        {
            var e = Engine();
            string next = null;
            foreach (var s in Rounds(e))
            {
                if (next != null) Assert.AreEqual(next,Wave(e.EnemiesOf(s)));
                Assert.AreEqual(Math.Min(s.Round+1,22),s.Rival.Advanced);
                if (s.Round < 22) next = Wave(e.PreviewRival(s,s.Round+1));
            }
        }

        private static UnitDefinition Caster(Element element) =>
            new UnitDefinition("mage", "Mage", Race.None, element, 30, 8, 5, maxMana: 100,
                ultimate: new SkillDefinition("Sort", SkillTrigger.ManaFull, TargetRule.EnemyMelee,
                    new[] { SkillEffect.Damage(100) }));

        [TestCase(1, 0, 3, 3)]
        [TestCase(2, 5, 5, 4)]
        public void ShortRangeFrontContestsSafeCenterWithinItsSeat(int players, int start, int x, int line)
        {
            var wave = new[]
            {
                new UnitPlacement(new UnitDefinition("tir", "Tir", Race.None, Element.None, 30, 8, 5, range: 4),
                    CombatSide.Enemy, BoardRow.Back, start),
                new UnitPlacement(new UnitDefinition("mur", "Mur", Race.None, Element.None, 80, 5, 5, range: 1),
                    CombatSide.Enemy, BoardRow.Front, start)
            };
            UnitPlacement[] Place(TerrainKind kind) => Arrange(wave, Array.Empty<TerrainCell>(),
                center: new TerrainCell(CombatSide.Player, BoardRow.Front, -1, kind, HexCoord.At(x, line)), players: players);
            var safe = Place(TerrainKind.Spring);
            Assert.AreEqual(start, safe[0].Column);
            Assert.AreEqual(BoardRow.Back, safe[0].Row);
            Assert.That(safe[1].Column, Is.InRange(start + 2, start + 4));
            Assert.AreEqual(start, Place(TerrainKind.Thorns)[1].Column);
        }

        [TestCase(TerrainKind.Thorns)]
        [TestCase(TerrainKind.Embers)]
        [TestCase(TerrainKind.Frost)]
        public void TerrainRewardsTheRightUnitsAndLeavesDangerEmpty(TerrainKind danger)
        {
            const CombatSide side = CombatSide.Enemy;
            var wave = new[]
            {
                new UnitPlacement(Unit("soldat"), side, BoardRow.Front, 0),
                new UnitPlacement(Caster(Element.Flame), side, BoardRow.Front, 1),
                new UnitPlacement(new UnitDefinition("mur", "Mur", Race.None, Element.None, 150, 3, 3),
                    side, BoardRow.Back, 2)
            };
            var terrain = new[]
            {
                new TerrainCell(side, BoardRow.Front, 0, TerrainKind.Spring),
                new TerrainCell(side, BoardRow.Back, 2, TerrainKind.Altar),
                new TerrainCell(side, BoardRow.Front, 1, danger)
            };
            var result = Arrange(wave, terrain);
            Assert.IsTrue(terrain[0].Matches(result[2]));
            Assert.IsTrue(terrain[1].Matches(result[1]));
            Assert.IsFalse(result.Any(terrain[2].Matches));
            Assert.AreEqual(3, result.Select(p => (p.Row, p.Column)).Distinct().Count());
            Assert.AreEqual(0, wave[0].Column);
            CollectionAssert.AreEqual(result.Select(p => (p.Row, p.Column)),
                Arrange(wave, terrain).Select(p => (p.Row, p.Column)));
        }

        [Test]
        public void VisibleAttackAndElementalPairChangeTheGuardedColumn()
        {
            var wave = new[] { new UnitPlacement(Unit("garde"), CombatSide.Enemy, BoardRow.Back, 0) };
            var visible = new[]
            {
                new UnitPlacement(new UnitDefinition("fort", "Fort", Race.None, Element.None, 50, 20, 5),
                    CombatSide.Player, BoardRow.Front, 1),
                new UnitPlacement(Caster(Element.Flame), CombatSide.Player, BoardRow.Back, 3),
                new UnitPlacement(Caster(Element.Poison), CombatSide.Player, BoardRow.Back, 4)
            };
            var terrain = Array.Empty<TerrainCell>();
            Assert.AreEqual(1, Arrange(wave, terrain, visible)[0].Column);
            var guard = Arrange(wave, terrain, visible, true)[0];
            Assert.AreEqual((BoardRow.Front, 3), (guard.Row, guard.Column));
        }

        [Test]
        public void BossRoundsStayHandWritten()
        {
            var e = Engine();
            foreach (int n in new[] {1,2})
            foreach (var s in Rounds(e,n).Where(s => e.Plan[s.Round].Boss))
                Assert.AreEqual(Wave(e.PlaceEnemies(s, e.Plan.Enemies(Unit,s.Round,n))),Wave(e.EnemiesOf(s)));
        }

        [Test]
        public void ChiefIsAlwaysPresent()
        {
            var e = Engine(3);
            foreach (var s in Rounds(e).Where(s => !e.Plan[s.Round].Boss))
            {
                var chief = e.Plan[s.Round].Chief;
                var cell = e.EnemiesOf(s).First(x => x.Placement.Definition.Id == chief.id && x.Placement.Definition.Stars == chief.stars);
                Assert.AreEqual((chief.id,chief.stars),(cell.Placement.Definition.Id,cell.Placement.Definition.Stars));
                Assert.AreEqual(chief.id == "ysold" ? 2*chief.stars+1 : chief.stars,cell.Weight);
            }
        }

        [Test]
        public void RetryKeepsTeam()
        {
            var e = Engine();
            var s = Rounds(e).ElementAt(6);
            var before = s.Rival.Interest;
            var teams = s.Rival.Teams.ToArray();
            var wave = Wave(e.EnemiesOf(s));
            s.Players[0].Units.Clear();
            s.Players[0].Units.Add(new RunUnit { Id = "human" });
            s.Phase = RunPhase.Combat;
            Assert.IsTrue(e.ApplyCombatResult(s,CombatSimulator.Run(e.BuildCombatSetup(s))).Success);
            Assert.AreEqual((7,1),(s.Round,s.Attempt));
            Assert.AreEqual(before - 1, s.Rival.Interest);
            CollectionAssert.AreEqual(teams, s.Rival.Teams);
            Assert.AreEqual(wave,Wave(e.EnemiesOf(s)));
        }

        [Test]
        public void PlanIsHeldForTheAct()
        {
            var e = Engine();
            string previous = "";
            foreach (var s in Rounds(e))
            {
                string plan = s.Rival.Teams[0].Plan;
                Assert.AreEqual(s.Round == 1 || s.Round == 8 || s.Round == 15,plan != previous);
                previous = plan;
            }
        }

        [Test]
        public void PaletteIsExclusive()
        {
            var e = Engine();
            foreach (var s in Rounds(e))
            {
                foreach (var c in s.Rival.Teams[0].Cells.Skip(1))
                    Assert.IsTrue(RivalTables.Allowed(e.Plan[s.Round].Act,c.Id));
                foreach (var u in s.Rival.Sides[0].Army.Units)
                    Assert.IsTrue(RivalTables.Allowed(e.Plan[s.Rival.Advanced].Act,u.Id));
            }
        }

        [Test]
        public void PoolConservation()
        {
            var e = Engine();
            foreach (var s in Rounds(e,2))
            {
                Assert.IsTrue(e.ValidateLoad(s).Success);
                foreach (var side in s.Rival.Sides)
                foreach (var stock in side.Pool)
                {
                    Assert.GreaterOrEqual(stock.Remaining,0);
                    Assert.AreEqual(RivalTables.StockSize(stock.Id),stock.Remaining +
                        side.Army.Units.Where(u => u.Id == stock.Id).Sum(u => RivalTables.Copies(u.Stars)));
                }
            }
        }

        [Test]
        public void StarCapRespected()
        {
            var e = Engine(3);
            foreach (var s in Rounds(e))
            {
                var cells = s.Rival.Teams[0].Cells;
                Assert.LessOrEqual(cells.Count,e.Plan[s.Round].RivalSlots+1);
                Assert.AreEqual(cells.Count,cells.Select(c => (c.Row,c.Column)).Distinct().Count());
                Assert.IsTrue(cells.All(c => (uint)c.Column < 5));
                Assert.IsTrue(cells.Skip(1).All(c => c.Stars <= e.Plan[s.Round].RivalMaxStars));
                Assert.IsTrue(s.Rival.Sides[0].Army.Units.All(u => u.Stars <= e.Plan[s.Rival.Advanced].RivalMaxStars));
            }
        }

        [Test]
        public void RivalUsesActualRangeAndCoversTheScoutedShooter()
        {
            var units = new List<RunUnit> { new RunUnit { Id = "archer" }, new RunUnit { Id = "pion" } };
            var scout = new ScoutReport { RangedThreat = 1 };
            RivalPlacement.Place(units, RunPlan.Long22[10], scout, new Pcg32(1, 0),
                lookup: id => new UnitDefinition(id, id, Race.None, Element.None, 30, 5, 5, range: id == "archer" ? 2 : 4));
            Assert.AreEqual((BoardRow.Front, 1), (units[0].Row, units[0].Column));
            Assert.AreEqual(BoardRow.Back, units[1].Row);
        }

        [Test]
        public void PlacementRules()
        {
            var units = new[] {"pion","archer","grimoire","alchimiste","fou"}.Select(id => new RunUnit { Id = id }).ToList();
            var scout = new ScoutReport { TopAttackFront = 1, FragileBack = {4,0} };
            RivalPlacement.Place(units,RunPlan.Long22[10],scout,new Pcg32(1,0));
            Assert.AreEqual(BoardRow.Front,units[0].Row);
            Assert.AreEqual(1,units[0].Column);
            Assert.IsTrue(units.Skip(1).All(u => u.Row == BoardRow.Back));
            Assert.AreEqual(4,units.Last().Column);
        }

        private static (int seen, int bishops, int units) ScoutSample(int level, bool fragile, int seeds)
        {
            var e = Engine(level);
            int seen = 0, bishops = 0, units = 0;
            for (ulong seed = 1; seed <= (ulong)seeds; seed++)
            {
                var s = e.Create(seed);
                if (fragile)
                    for (int i = 0; i < 2; i++)
                        s.Players[0].Units.Add(new RunUnit { Id = "human", Row = BoardRow.Back, Column = i });
                e.AdvanceRival(s,13);
                foreach (var team in s.Rival.Teams.Where(t => t.Round >= 8))
                {
                    int count = team.Cells.Skip(1).Count(c => c.Id == "fou");
                    if (count > 0) seen++;
                    bishops += count;
                    units += team.Cells.Count - 1;
                }
            }
            return (seen,bishops,units);
        }

        [Test]
        public void ScoutingFavorsBishopsOnlyWhenEnabled()
        {
            Assert.AreEqual(ScoutSample(0,false,20),ScoutSample(0,true,20));
            Assert.Greater(ScoutSample(1,true,20).seen,ScoutSample(1,false,20).seen);
        }

        [Test, Explicit("Calibrage R2 sur 200 graines (§9.3, règle 14)")]
        public void ScoutingMovesPurchases()
        {
            double Share(int level, bool fragile)
            {
                var sample = ScoutSample(level,fragile,200);
                return 100.0 * sample.bishops / sample.units;
            }
            Assert.AreEqual(Share(0,false),Share(0,true));
            double baseline = Share(1,false), adapted = Share(1,true);
            Console.WriteLine($"Part de fous : {baseline:F2} % → {adapted:F2} %");
            Assert.GreaterOrEqual(adapted-baseline,15);
        }

        [Test]
        public void ItemRules()
        {
            var e = Engine();
            int[] gifts = {4,6,9,11,13,16,18,20};
            foreach (var s in Rounds(e))
            {
                var a = s.Rival.Sides[0].Army;
                CollectionAssert.AreEquivalent(gifts.Where(k => k <= s.Rival.Advanced),a.Inventory.Select(i => i.InstanceId));
                Assert.IsTrue(a.Inventory.All(i => i.Definition.Rarity == ItemRarity.Common));
                foreach (var c in s.Rival.Teams[0].Cells)
                    Assert.AreEqual(c.Items.Length,c.Items.Select(id => e.ItemById(id).Slot).Distinct().Count());
            }
        }

        [Test]
        public void RivalItemsReachCombat()
        {
            var e = Engine();
            var s = Rounds(e).ElementAt(10);
            var wearer = s.Rival.Teams[0].Cells.First(c => c.Items.Length > 0);
            s.Players[0].Units[0].Items = wearer.Items.Select((id,i) => new ItemInstance { Id = id, InstanceId = i+1 }).ToList();
            var mods = e.BuildCombatSetup(s).StartModifiers;
            var a = mods.Single(m => m.Side == CombatSide.Player && m.Sources.Count > 0);
            var b = mods.Single(m => m.Side == CombatSide.Enemy && m.Row == wearer.Row && m.Column == wearer.Column);
            Assert.AreEqual((a.Attack,a.MaxHealth,a.Armor,a.Mana),(b.Attack,b.MaxHealth,b.Armor,b.Mana));
            CollectionAssert.AreEqual(a.Sources.Select(x => x.effects),b.Sources.Select(x => x.effects));
            Assert.IsTrue(b.Sources.All(x => x.instanceId >= 1000000));
        }

        [Test]
        public void DifficultyLevelsAreOrdered()
        {
            for (int level = 0; level < 4; level++)
            {
                var settings = new RivalSettings(Unit,level);
                Assert.AreEqual(new[] {35,12,4,0}[level],settings.Error);
                Assert.AreEqual(new[] {16,20,22,25}[level],settings.Income(RunPlan.Long22[12],false));
                var e = Engine(level);
                foreach (var s in Rounds(e))
                foreach (var enemy in e.EnemiesOf(s))
                {
                    var d = enemy.Placement.Definition;
                    Assert.AreEqual(RunPlan.Long22[s.Round].EnemyDefinition(Unit(d.Id),d.Stars).MaxHealth,d.MaxHealth);
                }
            }
        }

        [Test]
        public void AnnouncementsExist()
        {
            foreach (string key in "plan.nuee plan.revenants plan.pieces plan.archives plan.gardiens plan.choeur boss.7 boss.14 boss.22 adapt.back adapt.mana adapt.wall".Split(' '))
            {
                string text = RivalTables.Text["rival."+key];
                Assert.IsNotEmpty(text);
                Assert.LessOrEqual(text.Length,56);
            }
        }

        [Test]
        public void DuoBuildsTwoSides()
        {
            var e = Engine(3);
            foreach (var s in Rounds(e,2))
            {
                Assert.AreEqual(2,s.Rival.Sides.Length);
                var enemies = e.EnemiesOf(s);
                var line = e.Plan[s.Round];
                if (line.Hand) Assert.That(enemies.Single(x => x.Weight == 0).Placement.Definition.MaxHealth, Is.InRange(48 * line.PercentFor(2) / 100 - 2, 48 * line.PercentFor(2) / 100)); // #133 : PV de la Main à l’échelle du round, arrondis
                else for (int j = 0; j < 2; j++)
                    Assert.IsTrue(enemies.Any(x => x.Placement.Column / ColumnsPerPlayer == j && x.Placement.Definition.Stars == line.Chief.stars &&
                        x.Placement.Definition.Id == line.Chief.id));
            }
            var duo = e.Create(11,2);
            duo.Players[1].Units[0].Column = 9;
            Assert.AreEqual(0,RivalScout.Read(e,duo,0).TopAttackFront);
            Assert.AreEqual(4,RivalScout.Read(e,duo,1).TopAttackFront);
        }

        [Test]
        public void DuoClientsStayInSync()
        {
            CollectionAssert.AreEqual(Rounds(Engine(),2).Select(RivalFingerprint).ToArray(),
                Rounds(Engine(),2).Select(RivalFingerprint).ToArray());
        }

        [Test]
        public void LegacyModesLoadAndReplayWithCurrentWaves()
        {
            foreach (int rounds in new[] {7,22})
            {
                var old = Engine(rounds:rounds,enabled:false);
                var active = Engine(rounds:rounds);
                var s = old.Create(9);
                // Capturé en recompilant la révision v4, avant l'ajout du Rival.
                Assert.AreEqual(rounds == 7 ? "Xsg9rA4rPWanEWiOIX4tKJXTJ7c5OZx6KYNSbJwsFdA=" :
                    "V2XRGdqPlNpIReY8qjygxK5/6rupwsD/ekzvAdX7PvM=",s.CatalogFingerprint);
                ulong[] fingerprints =
                {
                    1471734497268450455UL, 969869239921087221UL, 710672238870721812UL,
                    6076349789165845253UL, 11482935721135135118UL, 11035492346377362813UL,
                    rounds == 7 ? 13948756389210418397UL : 13908231866745774595UL // #176 : seul le mini-boss du parcours long change.
                };
                s.Version = 4;
                Assert.IsTrue(active.ValidateLoad(s).Success);
                Assert.IsNull(s.Rival);
                Assert.AreEqual(RunEngine.CurrentVersion, s.Version);
                if (rounds == 7) Assert.IsNull(active.Create(9).Rival);
                var actual = new ulong[7];
                for (int k = 1; k <= 7; k++)
                {
                    s.Round = k;
                    actual[k-1] = CombatFingerprint.Compute(CombatSimulator.Run(active.BuildCombatSetup(s)).Events);
                }
                string got = string.Join(", ", actual);
                Assert.AreEqual(string.Join(", ", fingerprints), got, "mode " + rounds + " rounds : " + got);
            }
        }

        [Test]
        public void RivalCompositionIsFast()
        {
            var e = Engine();
            var timer = new Stopwatch();
            for (ulong i = 0; i <= 50; i++)
            {
                if (i > 0) timer.Start();
                var s = e.Create(i);
                e.AdvanceRival(s,22);
                timer.Stop();
            }
            Console.WriteLine($"22 rounds : {timer.Elapsed.TotalMilliseconds/50:F2} ms");
            Assert.Less(timer.Elapsed.TotalMilliseconds/50,20);
        }
    }
}
