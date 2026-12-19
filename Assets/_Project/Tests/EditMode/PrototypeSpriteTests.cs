using System;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEditor;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public class PrototypeSpriteTests
    {
        [Test]
        public void NewHeroesLoadAtRecruitScale()
        {
            var sizes = new[] { "fab", "lysanne", "yunnah" }.Select(id =>
            {
                var sprite = Resources.Load<Sprite>($"PrototypeUnits/{id}_0");
                return (id, height: sprite == null ? 0f : sprite.rect.height);
            }).ToArray();
            Assert.IsTrue(sizes.All(s => s.height >= 60 && s.height <= 66),
                string.Join(", ", sizes.Select(s => $"{s.id} {s.height} px")));
        }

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
                Assert.IsNotNull(PrototypeGlyphs.TerrainFloor(kind), kind.ToString());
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

        [Test]
        public void LotOneExpeditionRelicsHaveLoadablePixelArtIcons()
        {
            var expected = new[]
            {
                (ExpeditionRelic.SootFuse, "Manor/Relics/soot_fuse"),
                (ExpeditionRelic.MadPendulum, "Manor/Relics/mad_pendulum"),
                (ExpeditionRelic.CollectorPurse, "Manor/Relics/collector_purse"),
                (ExpeditionRelic.CrackedVial, "Manor/Relics/cracked_vial"),
                (ExpeditionRelic.GromvirWhistle, "Manor/Relics/gromvir_whistle"),
                (ExpeditionRelic.SplitMirror, "Manor/Relics/split_mirror")
            };
            var issues = new System.Collections.Generic.List<string>();
            foreach (var (relic, path) in expected)
            {
                string actualPath = PrototypeGlyphs.RelicIconPath(relic);
                if (actualPath != path)
                    issues.Add($"{relic} chemin attendu={path} obtenu={actualPath ?? "<null>"}");
                var art = PrototypeGlyphs.RelicIcon(relic);
                if (art == null)
                {
                    issues.Add($"{relic} texture introuvable à Resources/{path}");
                    continue;
                }
                string assetPath = AssetDatabase.GetAssetPath(art);
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                if (importer == null)
                {
                    issues.Add($"{relic} importer absent ({assetPath})");
                    continue;
                }
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (art.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    importer.mipmapEnabled || w != 64 || h != 64 || art.width != w || art.height != h)
                    issues.Add($"{relic} attendu=(Point,Uncompressed,mip=false,64x64) obtenu=({art.filterMode},{importer.textureCompression},mip={importer.mipmapEnabled},{art.width}x{art.height}/src={w}x{h})");
            }
            Assert.IsEmpty(issues, "Icônes de reliques invalides :\n" + string.Join("\n", issues));
        }
    }
}
