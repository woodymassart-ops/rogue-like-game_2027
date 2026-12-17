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
        [TestCase(1, "BD567B6393753A77")]
        [TestCase(2, "79750381BFBC8812")]
        [TestCase(3, "24E15A1CDCBCE4C3")]
        [TestCase(4, "DAAFA038AAE4E2EE")]
        [TestCase(5, "909CEDCD4C834D59")]
        [TestCase(6, "D045C9E51A2F8187")]
        [TestCase(7, "330F32FAEFE69C93")]
        [TestCase(8, "4248F771AD78A05F")]
        [TestCase(9, "F6DE3D5054D3E56D")]
        [TestCase(10, "8BADC1463D954A8A")]
        [TestCase(11, "1D7B9131F07DDE5D")]
        [TestCase(12, "B6DC9B0A1C899EA2")]
        [TestCase(13, "435FA423571E2231")]
        [TestCase(14, "9318549B7917D056")]
        [TestCase(15, "15081C25CDCA9E32")]
        [TestCase(16, "6AB5C12ED9007725")]
        [TestCase(17, "8911184E884DDBE5")]
        [TestCase(18, "84DDB653E56392F9")]
        [TestCase(19, "A7F2EF60E9F8955D")]
        [TestCase(20, "5FB1937D9D1DD3BD")]
        [TestCase(21, "E095812F581529B5")]
        [TestCase(22, "55C345CBE39B5058")]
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
