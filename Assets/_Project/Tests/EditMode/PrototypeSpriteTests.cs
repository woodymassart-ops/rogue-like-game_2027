using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using UnityEditor;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public class PrototypeSpriteTests
    {
        [Test]
        public void EveryUnitAndPeikkoHaveFivePixelArtFrames()
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/Prototype/GameDatabase.asset");
            Assert.IsNotNull(database);
            var units = database.Entries.OfType<UnitData>().Select(u => u.Id).ToArray();
            Assert.IsNotEmpty(units);
            var elites = new[] { "guerrier", "archer", "slime", "petit-slime", "spectre",
                "alchimiste", "pion", "tour", "fou" };
            foreach (string id in units.Concat(new[] { "peikko" }).Concat(elites.Select(e => e + "-elite")).Distinct())
            for (int pose = 0; pose < 5; pose++)
            {
                string key = $"PrototypeUnits/{id}_{pose}";
                var sprite = Resources.Load<Sprite>(key);
                Assert.IsNotNull(sprite, key);
                int size = id == "ysold" || id == "varimas" ? 64 : 32;
                Assert.AreEqual(new Vector2(size, size), sprite.rect.size, key);
                Assert.AreEqual(32f, sprite.pixelsPerUnit, key);
                Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode, key);
                string path = $"{PrototypeSpriteGenerator.Folder}/{id}_{pose}.png";
                Assert.AreEqual(path, AssetDatabase.GetAssetPath(sprite));
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, key);
                Assert.IsFalse(importer.mipmapEnabled, key);
            }
        }
    }
}
