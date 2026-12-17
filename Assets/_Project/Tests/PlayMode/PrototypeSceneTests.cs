using System.Collections;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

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

            var root = controller.GetComponent<UIDocument>().rootVisualElement;
            var mixed = new Label("Terre 2/4 · −5 PV · 8");
            root.Add(mixed);
            var market = new VisualElement();
            market.AddToClassList("market");
            var offer = new VisualElement();
            offer.AddToClassList("offer");
            var ribbon = new Label("Alchimiste de l’Église");
            ribbon.AddToClassList("ribbon");
            offer.Add(ribbon);
            market.Add(offer);
            root.Add(market);
            yield return null;
            yield return null;
            var font = mixed.resolvedStyle.unityFontDefinition.fontAsset;
            mixed.RemoveFromHierarchy();
            Assert.That(font, Is.Not.Null);
            Assert.That(font.name, Is.EqualTo("ManorDigits"));
            Assert.That(font.sourceFontFile.name, Is.EqualTo("ManorDigits"));
            Assert.That(font.atlasPopulationMode, Is.EqualTo(UnityEngine.TextCore.Text.AtlasPopulationMode.Dynamic));
            foreach (char digit in "0123456789+\u2212-/\u00D7%.")
                Assert.That(font.HasCharacter(digit, false, true), Is.True, digit.ToString());
            var letters = font.fallbackFontAssetTable[0];
            Assert.That(letters.name, Is.EqualTo("PixelifySans"));
            foreach (char c in "Terre PV Alchimiste de l’Église")
            {
                if (c == ' ') continue;
                Assert.That(font.HasCharacter(c, false, true), Is.False, c.ToString());
                Assert.That(letters.HasCharacter(c, false, true), Is.True, c.ToString());
            }
            Assert.That(ribbon.resolvedStyle.unityFontDefinition.fontAsset, Is.SameAs(font));
            Assert.That(ribbon.resolvedStyle.paddingLeft, Is.EqualTo(4f)); // #169.2 : cartes de boutique simplifiées, nom plus large
            Assert.That(ribbon.resolvedStyle.paddingRight, Is.EqualTo(4f));
            Assert.That(ribbon.resolvedStyle.textOverflow, Is.EqualTo(TextOverflow.Ellipsis));
            Assert.That(ribbon.resolvedStyle.unityTextOverflowPosition, Is.EqualTo(TextOverflowPosition.End));
            market.RemoveFromHierarchy();
            LogAssert.NoUnexpectedReceived();
        }
    }
}
