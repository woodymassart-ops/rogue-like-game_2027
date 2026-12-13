using NUnit.Framework;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public class ManorSceneTests
    {
        [TestCase(1, 22, ManorScene.Salon)]
        [TestCase(7, 22, ManorScene.Salon)]
        [TestCase(8, 22, ManorScene.Bibliotheque)]
        [TestCase(14, 22, ManorScene.Bibliotheque)]
        [TestCase(15, 22, ManorScene.Crypte)]
        [TestCase(21, 22, ManorScene.Crypte)]
        [TestCase(22, 22, ManorScene.Crypte)]
        [TestCase(7, 7, ManorScene.Salon)]
        public void DecorParEtape(int round, int finalRound, ManorScene expected)
        {
            Assert.AreEqual(expected, ManorScenes.SceneFor(round, finalRound));
        }
    }
}
