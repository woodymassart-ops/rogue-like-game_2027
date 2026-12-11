using System;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay;

namespace RogueLikeGame.Tests.EditMode
{
    public class AssemblySetupTests
    {
        [Test]
        public void GameplayDoesNotReferenceUnityEngine()
        {
            var references = typeof(GameplayAssembly).Assembly.GetReferencedAssemblies();
            var unityEngineReferences = references.Where(reference =>
                reference.Name == "UnityEngine" ||
                reference.Name.StartsWith("UnityEngine.", StringComparison.Ordinal));

            Assert.That(unityEngineReferences, Is.Empty);
        }
    }
}
