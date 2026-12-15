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
        [TestCase(2, "78DAA507C6F92738")]
        [TestCase(3, "0EF8852C9756F4A0")]
        [TestCase(4, "05E91D934E9DC593")]
        [TestCase(5, "14060535D7EC1A21")]
        [TestCase(6, "68C6447C6F31C133")]
        [TestCase(7, "5745AA9203D17200")]
        [TestCase(8, "BBAABE18CA638660")]
        [TestCase(9, "6E89D1430D76F577")]
        [TestCase(10, "4A0D8122EF7EEF93")]
        [TestCase(11, "3F41651A8C85A5D0")]
        [TestCase(12, "C117832BE9557030")]
        [TestCase(13, "B51E1B1428FB9167")]
        [TestCase(14, "52A172E7CDD82157")]
        [TestCase(15, "84E0ADB38C4F0D1F")]
        [TestCase(16, "78424365993881AF")]
        [TestCase(17, "D20E8453ADC9C30E")]
        [TestCase(18, "4D20C4814F02FE86")]
        [TestCase(19, "C003EB8E62C7D503")]
        [TestCase(20, "B35C0DA618E1AD2B")]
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
            Assert.That(stats.Units.Sum(u => u.Damage), Is.EqualTo(events
                .Where(e => e.Type == CombatEventType.Damage && e.Actor >= 0).Sum(e => e.Amount)));
            Assert.That(stats.Units.Sum(u => u.Healing), Is.EqualTo(events
                .Where(e => e.Type == CombatEventType.Heal).Sum(e => e.Amount)));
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
