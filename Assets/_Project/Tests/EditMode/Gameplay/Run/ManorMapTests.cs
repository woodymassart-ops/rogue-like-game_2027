using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    public sealed class ManorMapTests
    {
        [Test]
        public void TenThousandSeedsGiveValidMaps()
        {
            for (ulong seed = 0; seed < 10000; seed++)
            {
                var map = ManorMap.Generate(seed);
                Assert.IsNull(ManorMap.Validate(map), "graine " + seed);
            }
        }

        [Test]
        public void SameSeedGivesSameMap()
        {
            for (ulong seed = 1; seed <= 50; seed++)
                Assert.AreEqual(Signature(ManorMap.Generate(seed)), Signature(ManorMap.Generate(seed)));
        }

        [Test]
        public void SeedsVaryTheMap()
        {
            var signatures = new HashSet<string>();
            for (ulong seed = 0; seed < 200; seed++)
                signatures.Add(Signature(ManorMap.Generate(seed)));
            Assert.Greater(signatures.Count, 190);
        }

        [Test]
        public void EveryLayoutAndSideIsReachable()
        {
            var layouts = new HashSet<string>();
            var leftKinds = new HashSet<RoomKind>();
            for (ulong seed = 0; seed < 5000; seed++)
            {
                var map = ManorMap.Generate(seed);
                layouts.Add(string.Join("|", map.Act(0).Where(c => c.Local is >= 2 and <= 5)
                    .Select(c => string.Join(",", c.Doors.Take(2).OrderBy(k => (int)k)))));
                foreach (var column in map.Act(1).Where(c => c.IsFork)) leftKinds.Add(column.Doors[0]);
            }
            Assert.AreEqual(ManorMap.LayoutCount, layouts.Count);
            CollectionAssert.IsSubsetOf(new[] { RoomKind.Mystery, RoomKind.Rest, RoomKind.Merchant,
                RoomKind.Treasure, RoomKind.Combat }, leftKinds);
        }

        [Test]
        public void FixedColumnsFollowTheRunPlan()
        {
            var map = ManorMap.Generate(42);
            foreach (int round in new[] { 1, 8, 15 }) Assert.AreEqual(RoomKind.Combat, map[round].Doors.Single());
            foreach (int round in new[] { 6, 13, 20 }) Assert.IsTrue(map[round].Doors.Any(k => k is RoomKind.Rest or RoomKind.Merchant));
            Assert.AreEqual(RoomKind.MiniBoss, map[7].Doors.Single());
            Assert.AreEqual(RoomKind.MiniBoss, map[14].Doors.Single());
            Assert.AreEqual(RoomKind.Vigil, map[21].Doors.Single());
            Assert.AreEqual(RoomKind.FinalBoss, map[22].Doors.Single());
            Assert.AreEqual(15, map.Columns.Count(c => c.IsFork));
        }

        [Test]
        public void ActsAreIndependentStreams()
        {
            // Changer de graine change chaque acte ; deux actes d'une même carte ne sont pas tirés en série.
            int sameActs = 0;
            for (ulong seed = 0; seed < 300; seed++)
            {
                var map = ManorMap.Generate(seed);
                if (ActSignature(map, 0) == ActSignature(map, 1)) sameActs++;
            }
            Assert.Less(sameActs, 30);
        }

        private static string ActSignature(ManorMap map, int act) =>
            string.Join("|", map.Act(act).Select(c => string.Join(",", c.Doors.Select((k, i) => k + ":" + string.Join(".", c.Exits(i))))));

        private static string Signature(ManorMap map) =>
            string.Join("/", Enumerable.Range(0, ManorMap.Acts).Select(a => ActSignature(map, a)));
    }
}
