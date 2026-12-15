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

        [TestCase(1, "AFDA6E74048FA034")]
        [TestCase(2, "18FAA43F7DEF4FC6")]
        [TestCase(3, "2E066F0A498CAEC7")]
        [TestCase(4, "EDD2C2E40B6F8931")]
        [TestCase(5, "01B764A1DF224241")]
        [TestCase(6, "4A713B01D31D43B8")]
        [TestCase(7, "11BE179B92CF7444")]
        [TestCase(8, "B1E6E7268A06C267")]
        [TestCase(9, "2D2B4F9A6D53D452")]
        [TestCase(10, "24E4CA2F0DADAF6E")]
        [TestCase(11, "3F41651A8C85A5D0")]
        [TestCase(12, "9465EBBC1AF7C0CF")]
        [TestCase(13, "8A81293F88DBA116")]
        [TestCase(14, "52A172E7CDD82157")]
        [TestCase(15, "7802FBB1EBD34C39")]
        [TestCase(16, "399F885DA53A17FB")]
        [TestCase(17, "D0CE1EC38FCA3A96")]
        [TestCase(18, "6B936E3F342E6C52")]
        [TestCase(19, "F062E1BCD6B1D510")]
        [TestCase(20, "FB08C95F7147A243")]
        [TestCase(21, "0688D48EDFAE6C85")]
        [TestCase(22, "BFDD71DC2C824D37")]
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
