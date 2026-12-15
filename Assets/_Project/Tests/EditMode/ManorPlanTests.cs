using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class ManorPlanTests
    {
        [Test]
        public void FogRevealsOnlyVisitedRoomsExitsAndBoss()
        {
            var map = ManorMap.Generate(128);
            for (int round = 1; round < 22; round++)
            {
                string route = new string('0', round);
                var exits = map[round].Exits(0);
                foreach (var column in map.Act(map[round + 1].Act))
                for (int i = 0; i < column.Doors.Count; i++)
                {
                    bool visible = column.Round is 7 or 14 or 22 ||
                        (column.Round <= round && i == 0) || (column.Round == round + 1 && exits.Contains(i));
                    Assert.AreEqual(visible, ManorPlan.Revealed(column, i, round, route, exits),
                        $"Après R{round}, salle {column.Round}/{i}");
                }
            }
        }

        [Test]
        public void SameSeedGivesSamePositionsWithSpaceBetweenRooms()
        {
            var map = ManorMap.Generate(128);
            var copy = ManorMap.Generate(128);
            foreach (var column in map.Columns)
            {
                int previous = 0;
                for (int i = 0; i < column.Doors.Count; i++)
                {
                    int x = ManorPlan.CenterPercent(map.Seed, column, i);
                    Assert.AreEqual(x, ManorPlan.CenterPercent(copy.Seed, copy[column.Round], i));
                    Assert.GreaterOrEqual(x - previous, 16);
                    Assert.LessOrEqual(x, 90);
                    previous = x;
                }
            }
        }

        [TestCase(RoomKind.Mystery)]
        [TestCase(RoomKind.Rest)]
        [TestCase(RoomKind.Merchant)]
        [TestCase(RoomKind.Treasure)]
        public void SceneLoadsWithoutCompression(RoomKind kind)
        {
            var texture = ManorPlan.Scene(kind);
            Assert.IsNotNull(texture);
            Assert.AreEqual("Scene" + kind, texture.name);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.IsFalse(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(texture.graphicsFormat));
        }
    }
}
