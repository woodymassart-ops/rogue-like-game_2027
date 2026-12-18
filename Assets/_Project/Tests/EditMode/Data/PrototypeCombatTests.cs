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
        private readonly List<UnityEngine.ScriptableObject> _temporaryData = new List<UnityEngine.ScriptableObject>();

        [SetUp]
        public void LoadPrototype()
        {
            _database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/Prototype/GameDatabase.asset");
            Assert.That(_database, Is.Not.Null);
            Assert.That(_database.Validate(), Is.Empty);
            _database = PrototypeManor.WithLongEntries(_database, _temporaryData);
        }

        [TearDown]
        public void ReleasePrototype()
        {
            foreach (var asset in _temporaryData) UnityEngine.Object.DestroyImmediate(asset);
            _temporaryData.Clear();
        }

        [TestCase(0, "celeste,ordre")]
        [TestCase(1, "celeste,reflets")]
        [TestCase(2, "chope,gobelins")]
        [TestCase(3, "neant,reflets")]
        [TestCase(4, "celeste")]
        [TestCase(5, "celeste,ordre")]
        [TestCase(6, "reflets")]
        public void HeroFamiliesFollowTheThirdTier(int index, string expected)
        {
            var engine = PrototypeManor.CreateEngine(_database, 22, hero: index);
            var families = _database.Entries.OfType<SynergyData>();
            var tree = HeroTree.WithChoices(3);
            tree.Hero = index;
            foreach (int choice in new[] { 0, 1, 2 })
            {
                var run = engine.Create(165);
                tree.Choice3 = choice;
                RunEngine.ApplyTree(run, 0, tree);
                run = UnityEngine.JsonUtility.FromJson<RunState>(UnityEngine.JsonUtility.ToJson(run));
                Assert.IsTrue(engine.ValidateLoad(run).Success);
                var hero = run.Players[0].Units.Single(u => u.Hero);
                var def = engine.PreparedDefinition(run, hero, 0);
                var lines = SynergyView.Lines(families, new[] { def, def });
                var ids = expected.Split(',').ToList();
                if (choice != 0) ids.Add(HeroTreeCatalog.TalentFamily(def.Id, choice));
                CollectionAssert.AreEquivalent(ids, lines.Select(l => l.Data.Id));
                Assert.IsTrue(lines.All(l => l.Count == 1));
                foreach (var group in new[] { CombatFamilies.Ordre, CombatFamilies.Atelier,
                    CombatFamilies.Chope, CombatFamilies.Reflets, CombatFamilies.Labyrinthe, CombatFamilies.Prismatiques })
                {
                    var data = families.Single(s => s.Units.SequenceEqual(group));
                    Assert.AreEqual(ids.Contains(data.Id), CombatFamilies.Has(group, def));
                }
            }
        }

        [TestCase(1, 2)]
        [TestCase(2, 1)]
        public void PeikkoOnlyFillsMissingTurretSlots(int ultimate, int limit)
        {
            var tree = HeroTree.WithChoices(4, 1, 2, 1, ultimate);
            tree.Hero = 2;
            var hero = RunEngine.HeroDefinition(Unit("peikko"), tree);
            var dummy = new UnitDefinition("cible", "Cible", Race.None, Element.None, 500, 1, 3);
            var result = Run(new[]
            {
                new UnitPlacement(hero, CombatSide.Player, BoardRow.Back, 0),
                new UnitPlacement(dummy, CombatSide.Enemy, BoardRow.Front, 0)
            });
            int alive = 0, peak = 0;
            foreach (var e in result.Events)
            {
                if (e.Type == CombatEventType.Summoned) alive++;
                if (e.Type == CombatEventType.UnitDied && result.Units[e.Target].IsSummon) alive--;
                peak = System.Math.Max(peak, alive);
            }
            Assert.AreEqual(limit, peak);
        }

        [Test]
        public void PeikkoDuelDeploysBothAmmunitionsAndHitsWithEach()
        {
            var engine = PrototypeManor.CreateEngine(_database, 22, hero: 2);
            var poison = new HeroTree { Hero = 2, Unlocked = 1, Choice1 = 1 };
            var rival = RunEngine.HeroDefinition(Unit("peikko"), poison);
            var run = new SoloRun(engine, 17, _ => new[]
            {
                new RunEnemy(new UnitPlacement(rival, CombatSide.Enemy, BoardRow.Back, 2), 1)
            });
            RunEngine.ApplyTree(run.State, 0, new HeroTree { Hero = 2, Unlocked = 1, Choice1 = 2 });
            Assert.IsTrue(run.Apply(Command.Ready(0, 1)).Success);
            var result = run.Combat;
            foreach (var e in result.Events.Where(e => e.Type == CombatEventType.Summoned))
            {
                var turret = result.Units[e.Target];
                Assert.IsTrue(turret.IsSummon);
                Assert.AreEqual(e.Actor, turret.SummonerId);
                Assert.IsFalse(turret.CountsForVictory);
            }
            bool Fires(string id, EffectKind kind) => result.Events.Any(e =>
                e.Type == CombatEventType.EffectApplied && e.Effect == kind && e.Actor >= 0 &&
                result.Units[e.Actor].Definition.Id == id);
            Assert.IsTrue(Fires("tourelle-feu", EffectKind.Burn));
            Assert.IsTrue(Fires("tourelle-poison", EffectKind.Poison));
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

        [TestCase(0, 1)]
        [TestCase(1, 2)]
        public void PrimasNeedsRemainingShieldForSecondHit(int shield, int hits)
        {
            var placements = new[]
            {
                new UnitPlacement(Unit("primas"), CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(Unit("golem-os"), CombatSide.Enemy, BoardRow.Front, 0)
            };
            var start = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield, mana: 75);
            var result = CombatSimulator.Run(new CombatSetup(placements, 22UL, _database.Settings.ToDefinition(), new[] { start }));
            var cast = result.Events.First(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate);
            Assert.AreEqual("primas", result.Units[cast.Actor].Definition.Id);
            Assert.AreEqual(hits, result.Events.Count(e => e.ActionIndex == cast.ActionIndex &&
                e.Type == CombatEventType.Damage && e.Actor == cast.Actor));
        }

        [TestCase("kelemis")]
        [TestCase("gileon")]
        public void EpicDebuffsFollowDamageAndRespectRanks(string id)
        {
            var placements = new[]
            {
                new UnitPlacement(Unit(id), CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(Unit("golem-os"), CombatSide.Enemy, BoardRow.Front, 0),
                new UnitPlacement(Unit("golem-os"), CombatSide.Enemy, BoardRow.Front, 1),
                new UnitPlacement(Unit("golem-os"), CombatSide.Enemy, BoardRow.Back, 0)
            };
            var modifiers = new[]
            {
                new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, mana: 85, maxHealth: 200),
                new CombatStartModifier(CombatSide.Enemy, BoardRow.Back, 0, attack: 3)
            };
            var events = CombatSimulator.Run(new CombatSetup(placements, 22UL, _database.Settings.ToDefinition(), modifiers)).Events;
            var cast = events.First(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate);
            var effects = events.Where(e => e.ActionIndex == cast.ActionIndex && e.Actor == cast.Actor).ToList();
            var targets = effects.Where(e => e.Type == CombatEventType.Damage).Select(e => e.Target).ToArray();
            if (id == "kelemis")
            {
                CollectionAssert.AreEqual(new[] { 3 }, targets);
                var fracture = effects.Single(e => e.Type == CombatEventType.StatChanged && e.Stat == UnitStat.Armor);
                Assert.AreEqual(3, fracture.Target);
                Assert.AreEqual(-1, fracture.Amount);
                Assert.AreEqual(60, fracture.Value3);
                Assert.Less(effects.FindIndex(e => e.Type == CombatEventType.Damage), effects.IndexOf(fracture));
                return;
            }
            CollectionAssert.AreEqual(new[] { 1, 2 }, targets);
            foreach (int target in targets)
            {
                var end = events.First(e => e.Type == CombatEventType.EffectEnded && e.Effect == EffectKind.Slow && e.Target == target);
                Assert.AreEqual(2, events.Count(e => e.Type == CombatEventType.TurnStarted && e.Actor == target &&
                    e.ActionIndex > cast.ActionIndex && e.ActionIndex <= end.ActionIndex));
            }
        }

        // Deux fronts adverses, dont un doublé sur sa ligne, et un allié juste devant le lanceur.
        [TestCase("brok", 2)]
        [TestCase("thierry", 2)]
        [TestCase("ignaf", 2)]
        [TestCase("haraald", 1)]
        [TestCase("ryujin", 2)]
        [TestCase("eldrichter", 1)]
        [TestCase("gileon", 2)]
        [TestCase("dalleva", 1)]
        [TestCase("don-gabriel", 2)]
        [TestCase("mere-braisiere", 2)]
        [TestCase("virecric", 1)]
        [TestCase("enversiere", 2)]
        [TestCase("elena", 1)]
        [TestCase("rayat", 1)]
        [TestCase("toltaak", 2)]
        [TestCase("harpie", 2)]
        [TestCase("canon", 2)]
        [TestCase("herdoick", 1)]
        [TestCase("peikko", 3)]
        [TestCase("nalthevos", 2)]
        [TestCase("tavernier", 3)]
        [TestCase("ricksack", 1)]
        [TestCase("fab", 1)]
        [TestCase("yunnah", 1)]
        [TestCase("crocs", 3)]
        [TestCase("chandelier", 2)]
        [TestCase("chevalier-noir", 2)]
        [TestCase("chandelier-mere", 2)]
        [TestCase("spectre", 2)]
        public void HexUltimateFootprint(string id, int expected)
        {
            var events = Formation(Unit(id));
            var cast = events.First(e => e.Type == CombatEventType.SkillUsed && e.Actor == 1 && e.Slot == SkillSlot.Ultimate);
            Assert.AreEqual(expected, cast.TargetCount, id);
            if (id == "rayat") Assert.AreEqual(4, cast.Target);
            if (id == "yunnah" || id == "nalthevos")
            {
                var move = events.First(e => e.Type == CombatEventType.PositionChanged && e.Actor == 1);
                var from = events.Single(e => e.Type == CombatEventType.UnitPlaced && e.Actor == move.Target);
                Assert.AreEqual(from.Hex.PushPull(CombatSide.Enemy, false), move.Hex);
            }
        }

        private IReadOnlyList<CombatEvent> Formation(UnitDefinition caster)
        {
            var dummy = new UnitDefinition("dummy", "Cible", Race.Human, Element.None, 1000, 1, 1, range: 12);
            var units = new[] {
                new UnitPlacement(dummy, CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(caster, CombatSide.Player, BoardRow.Back, 0),
                new UnitPlacement(dummy, CombatSide.Enemy, BoardRow.Front, 0),
                new UnitPlacement(dummy, CombatSide.Enemy, BoardRow.Front, 1),
                new UnitPlacement(dummy, CombatSide.Enemy, BoardRow.Back, 0)
            };
            var mods = new[] {
                new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 50),
                new CombatStartModifier(CombatSide.Player, BoardRow.Back, 0, mana: caster.MaxMana)
            };
            return CombatSimulator.Run(new CombatSetup(units, 198UL, _database.Settings.ToDefinition(), mods)).Events;
        }

        [TestCase("fou")]
        [TestCase("orsolf-ombre")]
        public void RearHuntersKeepTheirTargetWhenAdvancing(string id)
        {
            var attack = Formation(Unit(id)).First(e => e.Actor == 1 &&
                (e.Type == CombatEventType.UnitMoved || e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Offensive));
            Assert.AreEqual(4, attack.Target);
        }

        [Test]
        public void OrsolfSlabHitsBothFrontUnits()
        {
            var slab = Formation(Unit("orsolf")).First(e => e.Actor == 1 && e.Type == CombatEventType.SkillUsed &&
                e.Slot == SkillSlot.Periodic);
            Assert.AreEqual(2, slab.TargetCount);
        }

        [TestCase(0, 1, 2)]
        [TestCase(1, 2, 2)]
        [TestCase(2, 2, 3)]
        [TestCase(3, 1, 1)]
        [TestCase(4, 1, 1)]
        [TestCase(5, 2, 1)]
        [TestCase(6, 1, 2)]
        public void HeroTreeUsesCurrentFormation(int index, int choice, int count)
        {
            var tree = HeroTree.WithChoices(4, 2, 2, 1, choice);
            tree.Hero = index;
            var def = RunEngine.HeroDefinition(Unit(Heroes.Id(index)), tree);
            var events = Formation(def);
            var cast = events.First(e => e.Type == CombatEventType.SkillUsed && e.Actor == 1 && e.Slot == SkillSlot.Ultimate);
            Assert.AreEqual(count, cast.TargetCount);
            if (index == 3)
                Assert.AreEqual(4, events.First(e => e.Actor == 1 && e.Type == CombatEventType.UnitMoved).Target);
            if (index == 6)
            {
                Assert.AreEqual(2, events.Count(e => e.ActionIndex == cast.ActionIndex && e.Type == CombatEventType.PositionChanged));
                var summon = events.First(e => e.Type == CombatEventType.Summoned);
                Assert.IsTrue(HexCoord.At(0, 0).InRing(summon.Hex));
            }
        }

        [Test]
        public void OrelieSummonsBooksInFirstFreeFrontHexes()
        {
            var attacker = new UnitDefinition("a", "A", Race.Human, Element.None, 1000, 65, 5, range: 12);
            var fight = Run(new[] {
                new UnitPlacement(Unit("orelie"), CombatSide.Player, BoardRow.Back, 0),
                new UnitPlacement(attacker, CombatSide.Enemy, BoardRow.Front, 0)
            });
            var before = fight.Events.TakeWhile(e => e.Type != CombatEventType.Summoned);
            var position = before.Last(e => e.Actor == 0 &&
                (e.Type == CombatEventType.UnitPlaced || e.Type == CombatEventType.UnitMoved)).Hex;
            var free = Enumerable.Range(0, 5).Select(r => HexCoord.At(1, r))
                .Where(h => h.Distance(position) != 0).Take(2).ToArray();
            var books = fight.Events.Where(e => e.Type == CombatEventType.Summoned).Select(e => e.Hex);
            CollectionAssert.AreEqual(free, books);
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
            var gain = result.Events.First(e => e.Type == CombatEventType.ManaChanged && e.Target == 1 && e.Actor == 0);
            Assert.That(gain.Time, Is.EqualTo(result.Events.First(e => e.Type == CombatEventType.Damage && e.Target == 1).Time));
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
        [TestCase(1, CombatOutcome.Victory, 108, "C4876ABF2A025300")]
        [TestCase(2, CombatOutcome.Victory, 156, "DDA9DC2EBAC21D93")]
        [TestCase(3, CombatOutcome.Victory, 150, "D3E6FF0B8F2DEFFC")]
        [TestCase(4, CombatOutcome.Victory, 165, "00D2A2396E2EB6A5")]
        [TestCase(5, CombatOutcome.Victory, 250, "A74E3EEB3C922352")]
        [TestCase(6, CombatOutcome.Victory, 210, "1F6CA77D489C7A0A")]
        [TestCase(7, CombatOutcome.Defeat, 348, "1741E3BD1FC6232D")]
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
            Assert.That(result.EndTime, Is.EqualTo(168));
            Assert.That(result.CountSurvivors(CombatSide.Player), Is.EqualTo(4));
        }
    }
}
