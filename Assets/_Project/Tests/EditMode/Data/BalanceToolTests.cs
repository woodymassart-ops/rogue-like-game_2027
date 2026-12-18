using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode.Data
{
    public sealed class BalanceToolTests
    {
        private readonly List<ScriptableObject> _created = new List<ScriptableObject>();
        private GameDatabase _database;

        [SetUp]
        public void SetUp() => _database = PrototypeGenerator.GenerateInMemory(_created);

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created) Object.DestroyImmediate(asset);
            _created.Clear();
        }

        // #165 · Aurun déclenche Relève avec Haraald dans la formation fixe.
        [TestCase(1, "5C8A19A5EF53B06C")]
        [TestCase(2, "1871578B08F8A089")]
        [TestCase(3, "8540DE83F775DFD2")]
        [TestCase(4, "9D2425EA30EBC470")]
        [TestCase(5, "BA2C0AF1DE4290A5")]
        [TestCase(6, "9793C3BAF34EC8A9")]
        [TestCase(7, "31FF964A075F60FB")]
        [TestCase(8, "4B990223F982214F")]
        [TestCase(9, "8AB32268A51A868A")]
        [TestCase(10, "C1664C0B286298DB")]
        [TestCase(11, "2FBCB97C4F4DDFB6")]
        [TestCase(12, "58035F86C2703246")]
        [TestCase(13, "84D527D53754F9B8")]
        [TestCase(14, "FD21403FBBCEF694")]
        [TestCase(15, "F94E0F165A91ACA8")]
        [TestCase(16, "5C327126A359BEFE")]
        [TestCase(17, "5C3B05EA5A63A721")]
        [TestCase(18, "B17034ADDAA59604")]
        [TestCase(19, "1BA01A3CB692A7A0")]
        [TestCase(20, "48E707BAE967B26C")]
        [TestCase(21, "589A3A2AB42C226A")]
        [TestCase(22, "41F493CDBCDDCEFE")]
        public void PresetMatchesPrototype(int round, string fingerprint)
        {
            var placements = BalanceTeam.Manor(round).Build(_database);
            var result = CombatSimulator.Run(new CombatSetup(placements, 22UL, _database.Settings.ToDefinition()));
            Assert.That(result.Fingerprint.ToString("X16"), Is.EqualTo(fingerprint));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(7)]
        public void SeriesMatchesIndividualLogs(int round)
        {
            var placements = BalanceTeam.Manor(round).Build(_database);
            var settings = _database.Settings.ToDefinition();
            var stats = BalanceStats.Run(placements, settings, 5);
            var runs = Enumerable.Range(1, 5).Select(i =>
                CombatSimulator.Run(new CombatSetup(placements, (ulong)i, settings))).ToArray();
            var events = runs.SelectMany(r => r.Events).ToArray();
            Assert.That(stats.Count, Is.EqualTo(5));
            Assert.That(stats.WinPercent, Is.EqualTo(20 * runs.Count(r => r.Outcome == CombatOutcome.Victory)));
            Assert.That(stats.MeanTicks, Is.EqualTo(runs.Average(r => r.EndTime)));
            Assert.That(stats.MinTicks, Is.EqualTo(runs.Min(r => r.EndTime)));
            Assert.That(stats.MaxTicks, Is.EqualTo(runs.Max(r => r.EndTime)));
            Assert.That(stats.MeanPlayers, Is.EqualTo(runs.Average(r => r.CountSurvivors(CombatSide.Player))));
            Assert.That(stats.MeanEnemies, Is.EqualTo(runs.Average(r => r.CountSurvivors(CombatSide.Enemy))));
            Assert.That(stats.Units.Count(), Is.GreaterThanOrEqualTo(placements.Count));
            Assert.That(stats.Units.Sum(u => u.Deaths), Is.EqualTo(events.Count(e => e.Type == CombatEventType.UnitDied)));
            var ticks = events.Where(e => e.Type == CombatEventType.EffectTick && e.Actor >= 0).ToArray();
            Assert.That(stats.Units.Sum(u => u.Damage), Is.EqualTo(events
                .Where(e => e.Type == CombatEventType.Damage && e.Actor >= 0).Sum(e => (long)e.Amount)
                + ticks.Where(e => e.Value2 < 0).Sum(e => -(long)e.Value2)));
            Assert.That(stats.Units.Sum(u => u.Healing), Is.EqualTo(events
                .Where(e => e.Type == CombatEventType.Heal && e.Actor >= 0).Sum(e => (long)e.Amount)
                + ticks.Where(e => e.Value2 >= 0).Sum(e => (long)e.Value2)));
            if (round == 7) StringAssert.Contains("Silence", BalanceReport.Journal(runs[0]));
        }

        [Test]
        public void CriticalHitsUseConsecutiveSeeds()
        {
            var unit = new UnitDefinition("test", "Test", Race.None, Element.None, 45, 10, 5,
                critChancePercent: 50, offensive: SkillDefinition.BasicMeleeAttack);
            var placements = new[]
            {
                new UnitPlacement(unit, CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(unit, CombatSide.Enemy, BoardRow.Front, 0)
            };
            var settings = _database.Settings.ToDefinition();
            var runs = Enumerable.Range(1, 23).Select(i =>
                CombatSimulator.Run(new CombatSetup(placements, (ulong)i, settings))).ToArray();
            var stats = BalanceStats.Run(placements, settings, runs.Length);
            Assert.That(stats.MinTicks, Is.LessThan(stats.MaxTicks));
            Assert.That(stats.MeanTicks, Is.EqualTo(runs.Average(r => r.EndTime)));
            Assert.That(stats.WinPercent, Is.EqualTo(100.0 * runs.Count(r => r.Outcome == CombatOutcome.Victory) / runs.Length));
            Assert.That(stats.Units.Single(u => u.Label.StartsWith("Joueur")).Damage, Is.EqualTo(runs
                .SelectMany(r => r.Events).Where(e => e.Type == CombatEventType.Damage && e.Actor == 0).Sum(e => e.Amount)));
        }

        [Test]
        public void ThreeStarsScaleEffectsWithoutChangingAssets()
        {
            var team = BalanceTeam.Manor(1);
            var cell = team.At(CombatSide.Player, BoardRow.Front, 0);
            cell.Id = "ignaf";
            cell.Stars = 3;
            var promoted = team.Build(_database)[0].Definition;
            Assert.That(promoted.Attack, Is.EqualTo(44));
            Assert.That(promoted.Ultimate.Effects[0].Flat, Is.EqualTo(32));
            Assert.That(promoted.Ultimate.Effects[1].Flat, Is.EqualTo(40));
            Assert.That(((UnitData)_database.FindById("ignaf")).Attack, Is.EqualTo(11));
        }
    }
}
