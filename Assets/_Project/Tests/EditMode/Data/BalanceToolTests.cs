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

        [TestCase(1, "E2640C7890028CD7")]
        [TestCase(2, "FCBCCE4669AA558D")]
        [TestCase(3, "35E632B1B1FA1358")]
        [TestCase(4, "D3C45F68EB43BC0A")]
        [TestCase(5, "188DAFB683B33AD7")]
        [TestCase(6, "8DCA0C609BD08046")]
        [TestCase(7, "3EEB7275BA23FE3C")]
        [TestCase(8, "19930E1F2509BBAF")]
        [TestCase(9, "B1B1B3BE9B85919D")]
        [TestCase(10, "09C259ABD246AE51")]
        [TestCase(11, "DF57C5ABE4B3F13A")]
        [TestCase(12, "734A90625BA9C2AC")]
        [TestCase(13, "61EC1DED84A3A229")]
        [TestCase(14, "1D8BF7E5BA970448")]
        [TestCase(15, "1AC8428578F995D2")]
        [TestCase(16, "28CFD6DBC5067124")]
        [TestCase(17, "AB813CB8E8F3CB53")]
        [TestCase(18, "22251036CC1EA065")]
        [TestCase(19, "6F592E36EDA7602F")]
        [TestCase(20, "67FB68F6D3D33E0B")]
        [TestCase(21, "FFA4FC89F22FC32A")]
        [TestCase(22, "BC2A7618FA112257")]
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
