using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using UnityEditor;
using RogueLikeGame.UI;
using RogueLikeGame.Gameplay.Run;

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

        [Test]
        public void HeroNameIsConsistentAcrossVisibleTexts()
        {
            Assert.That(Unit("auron").Name, Is.EqualTo("Aurun"));
            Assert.That(Heroes.Name(0), Is.EqualTo(Unit("auron").Name));
            var texts = UiText.VisibleTexts
                .Concat(_database.Entries.Select(e => e.DisplayName))
                .Concat(_database.Entries.OfType<ItemData>().Select(i => i.ToDefinition().Description))
                .Concat(_database.Entries.OfType<SynergyData>().SelectMany(s => s.Tiers.Select(t => t.Description)))
                .Concat(ManorItems.All.Select(i => i.Description))
                .Concat(Enumerable.Range(0, Heroes.Count).SelectMany(HeroTreeCatalog.For)
                    .SelectMany(t => new[] { t.Title, t.BaseSummary, t.First.Name, t.First.Description,
                        t.Second.Name, t.Second.Description }));
            foreach (var text in texts)
                Assert.That(text ?? "", Does.Not.Contain("Auron"));
            foreach (var unit in _database.Entries.OfType<UnitData>())
            {
                var set = PrototypeAwakenings.For(unit.Id);
                if (set == null) continue;
                foreach (var a in set.Awakenings)
                    if (a != null) Assert.That($"{a.Name} {a.Description} {PrototypeAwakenings.Flavor(a.Id)}", Does.Not.Contain("Auron"));
            }
        }

        [Test]
        public void CombatReportUsesEffectiveHealthChangesByInstance()
        {
            var events = new[]
            {
                new CombatEvent(CombatEventType.Damage, 1, 0, 0, 1, 7, 3, 0, 0),
                new CombatEvent(CombatEventType.Damage, 1, 0, -1, 0, 4, 0, 0, 0),
                new CombatEvent(CombatEventType.Heal, 1, 0, 0, 0, 2, 0, 0, 0),
                new CombatEvent(CombatEventType.Heal, 1, 0, 1, 1, 0, 0, 0, 0),
                new CombatEvent(CombatEventType.EffectTick, 2, 1, 0, 1, (int)EffectKind.Poison, -3, 1, 0),
                new CombatEvent(CombatEventType.EffectTick, 2, 1, 1, 1, (int)EffectKind.Regeneration, 1, 0, 0)
            };
            Assert.That(CombatReplay.Totals(events, 0), Is.EqualTo((10, 2, 4)));
            Assert.That(CombatReplay.Totals(events, 1), Is.EqualTo((0, 1, 10)));
        }

        private UnitDefinition Unit(string id)
        {
            var data = _database.FindById(id) as UnitData;
            Assert.That(data, Is.Not.Null, id);
            return data.ToDefinition(principal: id == "auron");
        }

        private CombatResult Run(IEnumerable<UnitPlacement> placements)
        {
            return CombatSimulator.Run(new CombatSetup(placements, 22UL, _database.Settings.ToDefinition()));
        }

        [Test]
        public void LysanneRestoresOneFallenAllyOnlyOnce()
        {
            var victim = new UnitDefinition("victime", "Allié", Race.None, Element.None, 40, 1, 3);
            var enemy = new UnitDefinition("adversaire", "Adversaire", Race.None, Element.None, 500, 60, 6);
            var result = Run(new[]
            {
                new UnitPlacement(victim, CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(Unit("lysanne"), CombatSide.Player, BoardRow.Back, 0),
                new UnitPlacement(enemy, CombatSide.Enemy, BoardRow.Front, 0)
            });
            var events = result.Events.Where(e => e.Target == 0 &&
                (e.Type == CombatEventType.Heal || e.Type == CombatEventType.UnitDied)).ToArray();
            string report = string.Join(", ", events.Select(e => $"{e.Time} · {e.Type} · {e.Amount}"));
            Assert.IsTrue(events.Length == 2 && events[0].Type == CombatEventType.Heal &&
                events[0].Amount == 10 && events[1].Type == CombatEventType.UnitDied, report);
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
                    // #157 : mesurer le plateau de référence face à la courbe réelle et avec le héros du run.
                    if (!tutorial && side == CombatSide.Enemy)
                        unit = RunPlan.Long22[round].EnemyDefinition(unit, 1);
                    if (!tutorial && ids[i] == "auron")
                    {
                        var engine = PrototypeManor.CreateEngine(_database, 22);
                        var state = engine.Create(1);
                        state.HeroXp = round - 1 + (round > 6 ? 1 : 0);
                        unit = engine.PreparedDefinition(state, state.Players[0].Units.Single(u => u.Hero), 0);
                    }
                    // #042 : plateau de 5 colonnes, la 4e file ennemie passe en colonne 4 (PrototypeManor.Wave).
                    placements.Add(new UnitPlacement(unit, side, row, side == CombatSide.Enemy && i == 3 ? 4 : i));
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

        // #159 · Dès R5, Aurun niveau 2 lance Essence partagée à 16 dégâts et 12 soins.
        [TestCase(1, CombatOutcome.Victory, 90, "0397E2492AD0FD6C")]
        [TestCase(2, CombatOutcome.Victory, 120, "A93405F014423351")]
        [TestCase(3, CombatOutcome.Victory, 100, "70E9EA06AA01DB23")]
        [TestCase(4, CombatOutcome.Victory, 144, "1AD1A722044B29DC")]
        [TestCase(5, CombatOutcome.Victory, 225, "6693A648E860CED8")]
        [TestCase(6, CombatOutcome.Victory, 168, "EB760F4E3F8E81A0")]
        [TestCase(7, CombatOutcome.Defeat, 380, "A57D4E56FDBC1BD9")]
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
