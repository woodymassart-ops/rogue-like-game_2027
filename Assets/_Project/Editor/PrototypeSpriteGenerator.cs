using System.IO;
using UnityEditor;
using UnityEngine;

namespace RogueLikeGame.EditorTools
{
    public static class PrototypeSpriteGenerator
    {
        public const string Folder = "Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits";

        [MenuItem("Rogue Like Game/Art/Générer les sprites du prototype")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            foreach (var pair in PrototypePixelArt.Draw())
                WriteFrames(pair.Key, pair.Value);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void WriteFrames(string id, PrototypePixelArt art)
        {
            int size = art.Size;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                for (int pose = 0; pose < 5; pose++)
                {
                    var pixels = art.Frame(pose);
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int rgb = pixels[x, y];
                        texture.SetPixel(x, size - 1 - y, rgb == 0 ? Color.clear :
                            (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                    }
                    texture.Apply();
                    File.WriteAllBytes($"{Folder}/{id}_{pose}.png", texture.EncodeToPNG());
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }

    internal sealed class PrototypeSpriteImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            // Interface et décor (fond, plateau) : textures pour UI Toolkit, pixels nets à échelle entière.
            if (assetPath.StartsWith("Assets/_Project/Art/UI/", System.StringComparison.Ordinal) ||
                assetPath.StartsWith("Assets/_Project/Art/Decor/", System.StringComparison.Ordinal) ||
                assetPath.StartsWith("Assets/_Project/Art/Items/", System.StringComparison.Ordinal))
            {
                var art = (TextureImporter)assetImporter;
                art.textureType = TextureImporterType.Default;
                art.filterMode = FilterMode.Point;
                art.npotScale = TextureImporterNPOTScale.None;
                art.mipmapEnabled = false;
                art.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!assetPath.StartsWith(PrototypeSpriteGenerator.Folder + "/", System.StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.isReadable = true; // Pieds et silhouette blanche calculés une fois par pose.
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
