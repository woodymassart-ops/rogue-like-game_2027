using System.Linq;
using NUnit.Framework;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class AutoplayPolicyTests
    {
        private static int[] Decisions(ulong seed)
        {
            var bot = new AutoplayPolicy(seed);
            return Enumerable.Range(0, 40).Select(i =>
                bot.Score(i % 3, 2, 4, 3) * 10 + bot.Pick(5)).ToArray();
        }

        [TestCase(0UL)]
        [TestCase(212UL)]
        [TestCase(ulong.MaxValue)]
        public void SameSeedReplaysDecisions(ulong seed)
        {
            CollectionAssert.AreEqual(Decisions(seed), Decisions(seed));
            CollectionAssert.AreNotEqual(Decisions(seed), Decisions(17));
        }

        [Test]
        public void FavoursFusionAndSharedFamilies()
        {
            for (ulong seed = 0; seed < 100; seed++)
            {
                int Score(int copies, int allies) => new AutoplayPolicy(seed).Score(copies, allies, 2, 2);
                Assert.Greater(Score(1, 0), Score(0, 3));
                Assert.Greater(Score(0, 2), Score(0, 0));
            }
        }
    }
}
