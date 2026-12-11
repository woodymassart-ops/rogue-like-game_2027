using NUnit.Framework;
using RogueLikeGame.Gameplay;

namespace RogueLikeGame.Tests.PlayMode
{
    public class PlayModeSmokeTests
    {
        [Test]
        public void GameplayAssemblyIsLoadable()
        {
            Assert.IsNotNull(typeof(GameplayAssembly));
        }
    }
}
