using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class VisitFlowTests
    {
        [TestCase(1)]
        [TestCase(2)]
        public void VisitReadyAdvancesWithoutReplay(int seats)
        {
            UnitDefinition Weak(string id) => new UnitDefinition(id, id, Race.None, Element.None, 30, 5, 5);
            var engine = new RunEngine(new[] { new CatalogUnit(Weak("human"), 1, 14) },
                new UnitDefinition("hero", "hero", Race.None, Element.None, 5000, 1000, 15),
                finalRound: 22, rival: new RivalSettings(Weak, 1));
            var seen = new HashSet<RoomKind>();
            for (ulong seed = 1; seed <= 30 && seen.Count < 5; seed++)
            {
                var run = new SoloRun(engine, seed, null, seats);
                var s = run.State;
                while (s.Round < 22)
                {
                    int r = s.Round, xp = s.HeroXp, streak = s.Streak;
                    var room = engine.Map(s)[r].Doors[s.CurrentRoom];
                    bool visit = room is RoomKind.Rest or RoomKind.Merchant or RoomKind.Treasure
                        or RoomKind.Vigil or RoomKind.Mystery;
                    if (visit)
                    {
                        seen.Add(room);
                        Assert.IsEmpty(run.Enemies);
                        Assert.IsEmpty(run.Forecast(5));
                        Assert.Throws<System.InvalidOperationException>(() => engine.BuildCombatSetup(s));
                        Assert.AreNotEqual(Visit.Preparation, VisitFlow.Next(s, room, 0, true), room.ToString());
                    }
                    if (s.Events.Pending != 0) Assert.IsTrue(run.Send(Command.Mystery(r)).Success);
                    for (int i = 0; i < seats; i++)
                    {
                        var p = s.Players[i];
                        if (p.Chest.Count == RunEngine.ChestSize)
                            Assert.IsTrue(run.Send(Command.DiscardItem(i, r, p.Chest[0].InstanceId)).Success);
                        if (p.Loot.Count > 0) Assert.IsTrue(run.Send(Command.ChooseLoot(i, r, 0)).Success);
                        var ready = run.Send(Command.Ready(i, r));
                        Assert.IsTrue(ready.Success, $"R{r} · {ready.Error}");
                    }
                    if (visit)
                    {
                        Assert.AreEqual(RunPhase.Preparation, s.Phase, room.ToString());
                        Assert.IsNull(run.Combat);
                        Assert.AreEqual(xp, s.HeroXp);
                        Assert.AreEqual(streak, s.Streak);
                    }
                    else
                    {
                        Assert.IsNotNull(run.Combat);
                        Assert.IsTrue(run.Finish().Success);
                        Assert.AreEqual(xp / RunState.LevelCost != s.HeroXp / RunState.LevelCost, run.LevelUp);
                        int gain = room == RoomKind.Elite ? 2 : room == RoomKind.MiniBoss ? 3 : 1;
                        Assert.AreEqual(System.Math.Min(RunState.MaxHeroXp, xp + gain), s.HeroXp);
                    }
                    Assert.AreEqual(r + 1, s.Round);
                }
            }
            Assert.AreEqual(5, seen.Count);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ActionMatchesCurrentRoomAndXpAlongSelectedRoute(int seats)
        {
            UnitDefinition Weak(string id) => new UnitDefinition(id, id, Race.None, Element.None, 30, 5, 5);
            var engine = new RunEngine(new[] { new CatalogUnit(Weak("human"), 1, 14) },
                new UnitDefinition("hero", "hero", Race.None, Element.None, 5000, 1000, 15),
                finalRound: 22, rival: new RivalSettings(Weak, 1));
            var run = new SoloRun(engine, 3, null, seats);
            var state = run.State;
            // Les deux premières salles rejoignent le trajet testé en R3.
            Step(1, true);
            Step(2, false);
            Step(3, true, "Combat", "Repos", "Combattre · Combat");
            Step(2, false, "Repos", "Combat", "Continuer vers Combat");
            Step(1, true, "Combat", "Marchand", "Combattre · Combat");
            Step(0, false, "Marchand", "Gardien", "Continuer vers Gardien");
            Assert.AreEqual("Combattre · Gardien", VisitFlow.ActionLabel(engine, state));

            void Step(int door, bool fight, string current = null, string next = null, string label = null)
            {
                int round = state.Round, xp = state.HeroXp;
                for (int i = 0; i < seats; i++)
                    Assert.IsTrue(run.Send(Command.ChooseDoor(i, round, door)).Success, $"Porte R{round}");
                Assert.AreEqual(fight, engine.HasCombat(state));
                if (!fight) Assert.IsTrue(VisitFlow.PromptMap(engine, state), $"Carte après visite R{round}");
                if (label != null)
                {
                    Assert.AreEqual(current, VisitFlow.RoomName(VisitFlow.Current(engine, state)));
                    Assert.AreEqual(next, VisitFlow.Destination(engine, state));
                    Assert.AreEqual(label, VisitFlow.ActionLabel(engine, state));
                }
                for (int i = 0; i < seats; i++)
                {
                    Assert.AreEqual(RunPhase.Preparation, state.Phase);
                    Assert.AreEqual(round, state.Round);
                    Assert.IsTrue(run.Send(Command.Ready(i, round)).Success, $"R{round} J{i + 1}");
                }
                Assert.AreEqual(fight, run.Combat != null);
                if (fight) Assert.IsTrue(run.Finish().Success);
                Assert.AreEqual(xp + (fight ? 1 : 0), state.HeroXp);
                Assert.AreEqual(round + 1, state.Round);
            }
        }

        private static RunState Duo() => new RunState
        {
            Players = new[] { new PlayerState(), new PlayerState() },
            RelicPool = 6
        };

        [TestCase(RoomKind.Rest, Visit.Rest)]
        [TestCase(RoomKind.Vigil, Visit.Vigil)]
        [TestCase(RoomKind.Merchant, Visit.Merchant)]
        [TestCase(RoomKind.Treasure, Visit.Treasure)]
        [TestCase(RoomKind.Mystery, Visit.Mystery)]
        public void VisitPrecedesBoardAndReturnsToNextFork(RoomKind room, Visit expected)
        {
            var state = Duo();
            if (room == RoomKind.Mystery) state.Events.Pending = RunEngine.Tavern;
            foreach (var player in state.Players)
            {
                if (room == RoomKind.Merchant) player.MerchantOffers = new[] { "dard" };
                if (room == RoomKind.Treasure) player.Loot.Add("dard");
            }
            Assert.AreEqual(expected, VisitFlow.Next(state, room, 0, true));
            Assert.AreEqual(expected, VisitFlow.Next(state, room, 1, false));
            if (room == RoomKind.Mystery)
            {
                Assert.IsFalse(VisitFlow.ReturnToMap(state, 0, false, true, false));
                state.Events.Pending = 0;
            }
            foreach (var player in state.Players) player.Loot.Clear();
            Assert.IsTrue(VisitFlow.ReturnToMap(state, 0, false, true, false));
            Assert.IsFalse(VisitFlow.ReturnToMap(state, 0, false, false, false));
        }

        [TestCase(RoomKind.Combat)]
        [TestCase(RoomKind.Elite)]
        [TestCase(RoomKind.MiniBoss)]
        [TestCase(RoomKind.FinalBoss)]
        public void BattlesGoStraightToPreparation(RoomKind room)
        {
            Assert.AreEqual(Visit.Preparation, VisitFlow.Next(Duo(), room, 0, true));
        }

        [Test]
        public void OfferingBlocksLocalMapUntilBothSeatsHaveChosen()
        {
            var state = Duo();
            state.Players[1].RelicChoices = new[] { ExpeditionRelic.SootFuse };
            Assert.AreEqual(Visit.Offering, VisitFlow.Next(state, RoomKind.Combat, 1, false));
            Assert.IsFalse(VisitFlow.ReturnToMap(state, 0, false, true, false));
            Assert.IsTrue(VisitFlow.ReturnToMap(state, 0, true, true, false));
            Assert.IsFalse(VisitFlow.ReturnToMap(state, 1, true, true, false));
        }

        [Test]
        public void ResolvedMysteryDoesNotReopenOrConsumeTheFreeRoll()
        {
            var state = Duo();
            state.Players[0].FreeRoll = true;
            Assert.AreEqual(Visit.Mystery, VisitFlow.Next(state, RoomKind.Mystery, 0, true));
            state.Events.Choices.Add(new MysteryDecision { Round = state.Round });
            Assert.AreEqual(Visit.Preparation, VisitFlow.Next(state, RoomKind.Mystery, 0, false));
            Assert.IsTrue(state.Players[0].FreeRoll);
        }
    }
}
