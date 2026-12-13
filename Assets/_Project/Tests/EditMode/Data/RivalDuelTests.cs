using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.EditorTools;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode.Data
{
    public sealed class RivalDuelTests
    {
        [TestCase(1), TestCase(2), Explicit("200 graines, six rounds et deux orientations")]
        public void RivalBeatsRandomRival(int players)
        {
            var assets = new List<ScriptableObject>();
            try
            {
                var arena = new RivalArena(PrototypeGenerator.GenerateInMemory(assets));
                var fights = Enumerable.Range(1, 200).SelectMany(s => arena.Duel((ulong)s, players)).ToArray();
                foreach (var group in fights.GroupBy(x => x.round))
                {
                    double rate = group.Average(x => x.score);
                    Assert.AreEqual(400, group.Count());
                    Console.WriteLine($"{players}J R{group.Key} : {rate:P2}, {group.Average(x => x.ticks):F1} tics" +
                        (rate < .65 ? " !" : ""));
                }
                double total = fights.Average(x => x.score);
                Console.WriteLine($"{players}J : {total:P2} sur {fights.Length} combats");
                Assert.AreEqual(2400, fights.Length);
                Assert.GreaterOrEqual(total, .75);
                foreach (var group in fights.GroupBy(x => x.round))
                    Assert.GreaterOrEqual(group.Average(x => x.score), .65, $"R{group.Key}");
            }
            finally
            {
                foreach (var asset in assets) UnityEngine.Object.DestroyImmediate(asset);
            }
        }
    }
}
