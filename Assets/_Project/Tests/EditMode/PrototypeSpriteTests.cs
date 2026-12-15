using System;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.UI;
using UnityEditor;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public class PrototypeSpriteTests
    {
        [Test]
        public void EveryUnitAndPeikkoHavePixelArtAtSourceSize()
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/Prototype/GameDatabase.asset");
            Assert.IsNotNull(database);
            var units = database.Entries.OfType<UnitData>().Select(u => u.Id).ToArray();
            Assert.IsNotEmpty(units);
            CollectionAssert.IsSubsetOf(new[]
            {
                "goule", "chandelier", "majordome", "rats", "araignee-tombes", "pretre-corrompu",
                "golem-os", "feu-follet", "chevalier-noir", "sorciere-sang", "gargouille", "heraut", "chandelier-mere"
            }, units);
            var elites = new[] { "guerrier", "archer", "slime", "petit-slime", "spectre",
                "alchimiste", "pion", "tour", "fou" };
            foreach (string id in units.Concat(new[] { "peikko" }).Concat(elites.Select(e => e + "-elite")).Distinct())
            for (int pose = 0; pose < 5; pose++)
            {
                string key = $"PrototypeUnits/{id}_{pose}";
                string path = $"{PrototypeSpriteGenerator.Folder}/{id}_{pose}.png";
                if (pose > 0 && !System.IO.File.Exists(path)) continue;
                var sprite = Resources.Load<Sprite>(key);
                Assert.IsNotNull(sprite, key);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                Assert.AreEqual(new Vector2(width, height), sprite.rect.size, key);
                Assert.IsTrue(sprite.texture.isReadable, key);
                Assert.AreEqual(32f, sprite.pixelsPerUnit, key);
                Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode, key);
                Assert.AreEqual(path, AssetDatabase.GetAssetPath(sprite));
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, key);
                Assert.IsFalse(importer.mipmapEnabled, key);
            }
        }

        [Test]
        public void ManorImagesKeepTheirPixelGrid()
        {
            foreach (string key in new[] { "Panel", "Rest", "Hover", "Down", "Common", "Uncommon",
                "Rare", "Enemy", "Night", "Light", "Heart", "Sword", "Shield", "Mana", "Veil",
                "Earth", "Void", "Celestial", "Abyssal", "Nature", "Flame", "Rarity" })
            {
                var art = Resources.Load<Texture2D>("Manor/" + key);
                Assert.IsNotNull(art, key);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(art));
                Assert.AreEqual(FilterMode.Point, art.filterMode, key);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, key);
                Assert.IsFalse(importer.mipmapEnabled, key);
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                Assert.AreEqual(w, art.width, key);
                Assert.AreEqual(h, art.height, key);
            }
        }

        [Test]
        public void EveryLastingEffectAndTerrainKindHasLoadablePixelArtIcon()
        {
            static void CheckIcon(string key, Texture2D art, int expectedSize)
            {
                Assert.IsNotNull(art, key);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(art));
                Assert.IsNotNull(importer, key);
                Assert.AreEqual(FilterMode.Point, art.filterMode, key);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, key);
                Assert.IsFalse(importer.mipmapEnabled, key);
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                Assert.AreEqual(w, art.width, key);
                Assert.AreEqual(h, art.height, key);
                Assert.AreEqual(expectedSize, w, key);
                Assert.AreEqual(expectedSize, h, key);
            }

            foreach (EffectKind kind in Enum.GetValues(typeof(EffectKind)))
            {
                if (kind < EffectKind.Poison || kind > EffectKind.FrostWard) continue;
                string key = PrototypeGlyphs.EffectIconPath(kind);
                Assert.IsNotNull(key, kind.ToString());
                CheckIcon(key, PrototypeGlyphs.EffectIcon(kind), 32);
            }

            foreach (TerrainKind kind in Enum.GetValues(typeof(TerrainKind)))
            {
                if (kind == TerrainKind.None) continue;
                string key = PrototypeGlyphs.TerrainIconPath(kind);
                Assert.IsNotNull(key, kind.ToString());
                CheckIcon(key, PrototypeGlyphs.TerrainIcon(kind), 64);
            }
        }

        [Test]
        public void AuronWalkHasSixteenUniformPixelArtFrames()
        {
            int count = 0;
            int expectedWidth = 0, expectedHeight = 0;
            foreach (string direction in PrototypeGlyphs.AuronWalkDirections)
            for (int frame = 0; frame < PrototypeGlyphs.AuronWalkFramesPerDirection; frame++)
            {
                string key = PrototypeGlyphs.AuronWalkPath(direction, frame);
                var art = PrototypeGlyphs.AuronWalk(direction, frame);
                Assert.IsNotNull(art, key);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(art));
                Assert.IsNotNull(importer, key);
                Assert.AreEqual(FilterMode.Point, art.filterMode, key);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, key);
                Assert.IsFalse(importer.mipmapEnabled, key);
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                Assert.AreEqual(w, art.width, key);
                Assert.AreEqual(h, art.height, key);
                if (count == 0)
                {
                    expectedWidth = w;
                    expectedHeight = h;
                    Assert.Greater(expectedWidth, 0, key);
                    Assert.Greater(expectedHeight, 0, key);
                }
                else
                {
                    Assert.AreEqual(expectedWidth, w, key);
                    Assert.AreEqual(expectedHeight, h, key);
                }
                count++;
            }
            Assert.AreEqual(16, count);
        }
    }
}
