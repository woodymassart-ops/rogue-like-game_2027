using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace RogueLikeGame.EditorTools
{
    public static class UiFontBuilder
    {
        private const string Folder = "Assets/_Project/UI/Fonts/";

        // Premier import du projet, une fois les TTF disponibles.
        [InitializeOnLoadMethod]
        private static void ScheduleGeneration()
        {
            EditorApplication.delayCall += () =>
            {
                if (AssetDatabase.LoadAssetAtPath<FontAsset>(Folder + "ManorDigits.asset") == null)
                    Generate();
            };
        }

        [MenuItem("Rogue Like Game/UI/Polices")]
        public static void Generate()
        {
            var symbols = LoadOrCreate("ManorSymbols", 512);
            var main = LoadOrCreate("PixelifySans", 1024);
            var digits = LoadOrCreate("ManorDigits", 512);
            digits.fallbackFontAssetTable = new List<FontAsset> { main };
            Populate(digits, "0123456789+\u2212-/\u00D7%.");
            main.fallbackFontAssetTable = new List<FontAsset> { symbols };
            Populate(symbols, "→▲▼○●★");
            Populate(main, "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                "ÀÂÆÇÉÈÊËÎÏÔŒÙÛÜŸàâæçéèêëîïôœùûüÿ’«»·…");
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset("Assets/_Project/UI/Prototype.uss", ImportAssetOptions.ForceUpdate);
        }

        private static FontAsset LoadOrCreate(string name, int size)
        {
            string path = Folder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(Folder + name + ".ttf");
            if (source == null) throw new InvalidOperationException("Police introuvable : " + name);
            var font = FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA,
                size, size, AtlasPopulationMode.Dynamic, false);
            if (font == null) throw new InvalidOperationException("Création impossible : " + name);
            font.name = name;
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            return font;
        }

        private static void Populate(FontAsset font, string characters)
        {
            font.TryAddCharacters(characters, out string missing);
            if (!string.IsNullOrEmpty(missing))
                throw new InvalidOperationException($"{font.name} — glyphes manquants : {missing}");
            EditorUtility.SetDirty(font.atlasTexture);
            EditorUtility.SetDirty(font);
        }
    }
}
