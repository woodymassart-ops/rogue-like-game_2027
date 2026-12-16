using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class VisitFlowTests
    {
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
