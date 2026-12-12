using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using UnityEditor;

namespace RogueLikeGame.Tests.EditMode.Data
{
    public sealed class PrototypeCombatTests
    {
        private GameDatabase _database;

        [SetUp]
        public void LoadPrototype()
        {
            _database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/Prototype/GameDatabase.asset");
            Assert.That(_database, Is.Not.Null);
            Assert.That(_database.Validate(), Is.Empty);
        }

        private UnitDefinition Unit(string id)
        {
            var data = _database.FindById(id) as UnitData;
            Assert.That(data, Is.Not.Null, id);
            return data.ToDefinition();
        }

        private CombatResult Run(IEnumerable<UnitPlacement> placements)
        {
            return CombatSimulator.Run(new CombatSetup(placements, 22UL, _database.Settings.ToDefinition()));
        }

        [Test]
        public void EveryUnitCanActInAMirrorMatch()
        {
            var units = _database.Entries.OfType<UnitData>().ToArray();
            Assert.That(units.Length, Is.GreaterThanOrEqualTo(24));
            foreach (var data in units)
            {
                var unit = data.ToDefinition();
                var result = Run(new[]
                {
                    new UnitPlacement(unit, CombatSide.Player, data.RecommendedRow, 0),
                    new UnitPlacement(unit, CombatSide.Enemy, data.RecommendedRow, 0)
                });
                Assert.That(result.Events.Any(e => e.Type == CombatEventType.SkillUsed && e.Actor == 0), Is.True, data.Id);
                Assert.That(result.Events.Last().Type, Is.EqualTo(CombatEventType.CombatEnded), data.Id);
            }
        }

        [TestCase("ysold")]
        [TestCase("varimas")]
        public void FirstHitGivesTwoMana(string id)
        {
            var result = Run(new[]
            {
                new UnitPlacement(Unit("thierry"), CombatSide.Player, BoardRow.Front, 1),
                new UnitPlacement(Unit(id), CombatSide.Enemy, BoardRow.Back, 1)
            });
            var gain = result.Events.First(e => e.Type == CombatEventType.ManaChanged && e.Target == 1);
            Assert.That(gain.Time, Is.EqualTo(20));
            Assert.That(gain.Amount, Is.EqualTo(2));
        }

        // BALANCE §6.2, avant tout échange local. Colonnes de gauche à droite, null = case vide.
        private CombatResult Manor(int round, bool tutorial = false)
        {
            var placements = new List<UnitPlacement>();
            void Row(CombatSide side, BoardRow row, params string[] ids)
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    if (ids[i] == null) continue;
                    var unit = ids[i] == "guerrier2" ? TwoStarWarrior() : Unit(ids[i]);
                    placements.Add(new UnitPlacement(unit, side, row, i));
                }
            }

            Row(CombatSide.Player, BoardRow.Front, "thierry", "auron", "haraald", "objet-anime");
            if (!tutorial) Row(CombatSide.Player, BoardRow.Back, null, "dorchadas", "crocs");

            const CombatSide enemy = CombatSide.Enemy;
            switch (round)
            {
                case 1:
                case 2:
                    Row(enemy, BoardRow.Front, "guerrier", "guerrier", "guerrier");
                    if (round == 2) Row(enemy, BoardRow.Back, null, "archer", "archer");
                    break;
                case 3:
                    Row(enemy, BoardRow.Front, "slime", "slime", "slime", "slime");
                    Row(enemy, BoardRow.Back, null, "archer");
                    break;
                case 4:
                    Row(enemy, BoardRow.Front, "spectre", "guerrier", "spectre", "guerrier");
                    Row(enemy, BoardRow.Back, null, "archer", "archer");
                    break;
                case 5:
                    Row(enemy, BoardRow.Front, "spectre", "guerrier2", "guerrier2", "slime");
                    Row(enemy, BoardRow.Back, "archer", "alchimiste", null, "archer");
                    break;
                case 6:
                    Row(enemy, BoardRow.Front, "spectre", "guerrier2", "guerrier2", "spectre");
                    Row(enemy, BoardRow.Back, null, "ysold");
                    break;
                case 7:
                    Row(enemy, BoardRow.Front, "pion", "tour", "pion", "pion");
                    Row(enemy, BoardRow.Back, null, "varimas", "fou");
                    break;
            }
            return Run(placements);
        }

        private UnitDefinition TwoStarWarrior()
        {
            var w = Unit("guerrier");
            return new UnitDefinition(w.Id, w.Name, w.Race, w.Element, 2 * w.MaxHealth, 2 * w.Attack,
                w.Speed, w.Armor, w.MaxMana, w.StartingMana, w.CritChancePercent, w.Offensive, w.Defensive,
                w.Ultimate, w.ManaPerAttack, w.ManaPerHitTaken);
        }

        [TestCase(1, CombatOutcome.Victory, 100, "C1EF557125E6A6EE")]
        [TestCase(2, CombatOutcome.Victory, 144, "6413614C9CFF5822")]
        [TestCase(3, CombatOutcome.Victory, 150, "2178CF1C1653CB1C")]
        [TestCase(4, CombatOutcome.Victory, 190, "CA706530D3E83C66")]
        [TestCase(5, CombatOutcome.Defeat, 240, "E2F57F76E88F4301")]
        [TestCase(6, CombatOutcome.Defeat, 380, "47B2EC7E194EE14B")]
        [TestCase(7, CombatOutcome.Defeat, 380, "5F70F8713876F2C2")]
        public void ManorReferenceTeam(int round, CombatOutcome outcome, int ticks, string fingerprint)
        {
            var result = Manor(round);
            Assert.That(result.Outcome, Is.EqualTo(outcome));
            Assert.That(result.EndTime, Is.EqualTo(ticks));
            Assert.That(result.Fingerprint.ToString("X16"), Is.EqualTo(fingerprint));
        }

        [Test]
        public void BalanceSimulationOne()
        {
            var result = Manor(1, tutorial: true);
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(result.EndTime, Is.EqualTo(170));
            Assert.That(result.CountSurvivors(CombatSide.Player), Is.EqualTo(4));
        }
    }
}
