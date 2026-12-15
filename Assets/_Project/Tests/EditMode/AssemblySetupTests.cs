using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public class AssemblySetupTests
    {
        private const string Gameplay = "RogueLikeGame.Gameplay";
        private const string Data = "RogueLikeGame.Data";

        [Serializable]
        private sealed class AssemblyDefinition
        {
            public string name = string.Empty;
            public string[] references = Array.Empty<string>();
            public string[] precompiledReferences = Array.Empty<string>();
            public bool noEngineReferences = false;
        }

        [TestCase("Scripts/Gameplay", Gameplay)]
        [TestCase("Scripts/Data", Data, Gameplay)]
        // #106 : le réseau s'appuie sur Unity Relay et Transport ; l'interface ouvre la coop en ligne.
        [TestCase("Scripts/Network", "RogueLikeGame.Network", Gameplay, "Unity.Services.Core", "Unity.Services.Authentication",
            "Unity.Services.Multiplayer", "Unity.Networking.Transport", "Unity.Collections")]
        [TestCase("Scripts/UI", "RogueLikeGame.UI", Gameplay, Data, "RogueLikeGame.Network", "Unity.InputSystem")]
        [TestCase("Editor", "RogueLikeGame.EditorTools", Gameplay, Data, "RogueLikeGame.UI")]
        public void AssemblyDeclaresExactlyItsAllowedDependencies(
            string directory, string assemblyName, params string[] expectedReferences)
        {
            var definition = ReadAssemblyDefinition(directory, assemblyName);
            var actualReferences = (definition.references ?? Array.Empty<string>())
                .Select(ResolveReferenceName)
                .ToArray();

            var unexpected = actualReferences.Except(expectedReferences, StringComparer.Ordinal);
            var missing = expectedReferences.Except(actualReferences, StringComparer.Ordinal);
            Assert.That(actualReferences, Is.EquivalentTo(expectedReferences),
                $"{assemblyName} — références en trop [{string.Join(", ", unexpected)}], " +
                $"références manquantes [{string.Join(", ", missing)}], " +
                $"références déclarées [{string.Join(", ", actualReferences)}].");
        }

        [Test]
        public void GameplayDisallowsUnityEngineAndEditorReferences()
        {
            var definition = ReadAssemblyDefinition("Scripts/Gameplay", Gameplay);
            Assert.That(definition.noEngineReferences, Is.True,
                $"{Gameplay} doit déclarer noEngineReferences à true.");

            var engineReferences = (definition.precompiledReferences ?? Array.Empty<string>())
                .Where(reference => reference.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
                    (reference.StartsWith("UnityEngine", StringComparison.OrdinalIgnoreCase) ||
                     reference.StartsWith("UnityEditor", StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            Assert.That(engineReferences, Is.Empty,
                $"{Gameplay} déclare des références moteur précompilées [{string.Join(", ", engineReferences)}].");
        }

        private static AssemblyDefinition ReadAssemblyDefinition(string directory, string assemblyName)
        {
            var path = Path.Combine(Application.dataPath, "_Project", directory, assemblyName + ".asmdef");
            Assert.That(File.Exists(path), Is.True, $"{assemblyName} — fichier asmdef introuvable à {path}.");
            var definition = JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path));
            Assert.That(definition, Is.Not.Null, $"{assemblyName} — fichier asmdef illisible à {path}.");
            Assert.That(definition.name, Is.EqualTo(assemblyName), $"Nom d'assembly inattendu dans {path}.");
            return definition;
        }

        private static string ResolveReferenceName(string reference)
        {
            if (!reference.StartsWith("GUID:", StringComparison.Ordinal))
                return reference;

            var path = AssetDatabase.GUIDToAssetPath(reference.Substring("GUID:".Length));
            if (string.IsNullOrEmpty(path) || Path.GetExtension(path) != ".asmdef")
                return reference;

            var fullPath = Path.Combine(Application.dataPath, "..", path);
            return File.Exists(fullPath)
                ? JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(fullPath)).name
                : reference;
        }
    }
}
