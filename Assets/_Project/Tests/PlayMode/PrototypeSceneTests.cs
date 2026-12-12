using System.Collections;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RogueLikeGame.Tests.PlayMode
{
    public class PrototypeSceneTests
    {
        [UnityTest]
        public IEnumerator PrototypeStartsSoloWithAuron()
        {
            const string path = "Assets/_Project/Scenes/Prototype.unity";
            Assert.That(SceneUtility.GetBuildIndexByScenePath(path), Is.EqualTo(0),
                "Exécuter PrototypeSceneBuilder.Create avant les tests PlayMode.");
            yield return SceneManager.LoadSceneAsync(path);
            yield return null;
            var controller = Object.FindAnyObjectByType<PrototypeGameController>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.State.Phase, Is.EqualTo(RunPhase.Preparation));
            Assert.That(controller.State.Players, Has.Length.EqualTo(1));
            Assert.That(controller.State.Players[0].Units[0].Id, Is.EqualTo("auron"));
        }
    }
}
