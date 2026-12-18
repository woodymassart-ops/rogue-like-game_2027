using System;
using System.Linq;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.EditorTools;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode.Data
{
    public class PrototypeDataTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var asset in _assets) UnityEngine.Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        private SkillData Attack()
        {
            var skill = Create<SkillData>();
            skill.Configure("attaque", "Attaque", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { new SkillEffectData(EffectKind.Damage, percent: 100) });
            return skill;
        }

        private UnitData Unit(string id, SkillData attack, int speed = 5)
        {
            var unit = Create<UnitData>();
            unit.Configure(id, "Test", Race.Dwarf, Element.Earth, 0, BoardRow.Front,
                12, 8, 1, speed, 0, attack);
            return unit;
        }

        private CombatSettingsData Settings()
        {
            var settings = Create<CombatSettingsData>();
            settings.Configure(new CombatSettings(referenceSpeed: 1, basicActionCost: 120, ultimateActionCost: 180));
            return settings;
        }

        [Test]
        public void ConvertsAllSlotsAndCopiesValues()
        {
            var defense = Create<SkillData>();
            defense.Configure("mur", "Mur", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                new[] { new SkillEffectData(EffectKind.Shield, 15) }, 20, 1, 2);
            var ult = Create<SkillData>();
            ult.Configure("zone", "Zone", SkillTrigger.ManaFull, TargetRule.EnemyFrontRow,
                new[] { new SkillEffectData(EffectKind.Damage, 8), new SkillEffectData(EffectKind.Stun, 20) });
            var unit = Create<UnitData>();
            unit.Configure("test", "Test", Race.Dwarf, Element.Earth, 2, BoardRow.Front,
                60, 6, 1, 5, 60, Attack(), defense, ult, 10, 7);
            Assert.That(unit.Validate(), Is.Empty);
            var result = unit.ToDefinition();
            Assert.That(result.Id, Is.EqualTo("test"));
            Assert.That(result.StartingMana, Is.EqualTo(10));
            Assert.That(result.CritChancePercent, Is.EqualTo(7));
            Assert.That(result.Offensive.Effects[0].Percent, Is.EqualTo(100));
            Assert.That(result.Defensive.ManaCost, Is.EqualTo(20));
            Assert.That(result.Defensive.ThresholdNumerator, Is.EqualTo(1));
            Assert.That(result.Defensive.ThresholdDenominator, Is.EqualTo(2));
            Assert.That(result.Ultimate.Targeting, Is.EqualTo(TargetRule.EnemyFrontRow));
            Assert.That(result.Ultimate.Effects[1].Kind, Is.EqualTo(EffectKind.Stun));
        }

        [Test]
        public void ReportsMultipleInvalidFields()
        {
            var unit = Create<UnitData>();
            unit.Configure(" ", "Test", Race.None, Element.None, 1, BoardRow.Front,
                10, -1, 0, 0, 0, Attack(), Attack(), Attack(), 1);
            string errors = string.Join("\n", unit.Validate());
            foreach (var word in new[] { "identifiant", "attaque", "vitesse", "mana", "défensif", "ultime" })
                StringAssert.Contains(word, errors);
            Assert.Throws<InvalidOperationException>(() => unit.ToDefinition());
        }

        [Test]
        public void RejectsInvalidEffectsAndThreshold()
        {
            var skill = Create<SkillData>();
            skill.Configure("test", "Test", SkillTrigger.EveryTurn, TargetRule.Self,
                new[] { new SkillEffectData(EffectKind.Stun), new SkillEffectData(EffectKind.Heal, -1) },
                thresholdNumerator: 1, thresholdDenominator: 2);
            Assert.That(skill.Validate().Count, Is.EqualTo(3));
        }

        [Test]
        public void OnlyExplicitlyDescriptiveSkillsCanOmitEffects()
        {
            var skill = Create<SkillData>();
            skill.Configure("charme", "Charme", SkillTrigger.ManaFull, TargetRule.EnemyRanged,
                Array.Empty<SkillEffectData>(), limitations: "Changement de camp.");
            Assert.That(skill.Validate(), Is.Not.Empty);
            skill.Configure("charme", "Charme", SkillTrigger.ManaFull, TargetRule.EnemyRanged,
                Array.Empty<SkillEffectData>(), limitations: "Changement de camp.", descriptionOnly: true);
            Assert.That(skill.Validate(), Is.Empty);
            Assert.That(skill.ToDefinition(), Is.Null);
        }

        [Test]
        public void RejectsRecursiveSummons()
        {
            var skill = Attack();
            var unit = Unit("test", skill);
            skill.Configure("appel", "Appel", SkillTrigger.EveryTurn, TargetRule.Self,
                new[] { new SkillEffectData(EffectKind.Summon, summonUnit: unit) });
            StringAssert.Contains("cycle", string.Join("\n", unit.Validate()));
            Assert.Throws<InvalidOperationException>(() => unit.ToDefinition());
        }

        [Test]
        public void DatabaseChecksReferencesAndGlobalUniqueness()
        {
            var db = Create<GameDatabase>();
            var attack = Attack();
            var unit = Unit("test", attack);
            db.Configure(Settings(), new GameEntry[] { unit });
            StringAssert.Contains("hors base", string.Join("\n", db.Validate()));
            db.Configure(Settings(), new GameEntry[] { unit, attack });
            Assert.That(db.Validate(), Is.Empty);
            Assert.That(db.FindById("test"), Is.SameAs(unit));
            Assert.That(db.FindById("absent"), Is.Null);
            db.Configure(Settings(), new GameEntry[] { unit, attack, Unit("attaque", attack) });
            StringAssert.Contains("en double", string.Join("\n", db.Validate()));
        }

        [Test]
        public void PrototypeConvertsEveryUnitAndCompletesManorRoundOne()
        {
            var database = PrototypeGenerator.GenerateInMemory(_assets);
            var units = new Dictionary<string, UnitDefinition>();
            foreach (var entry in database.Entries)
            {
                if (!(entry is UnitData unit)) continue;
                if (unit.Defensive != null)
                    Assert.That(unit.Defensive.ManaCost, Is.LessThanOrEqualTo(unit.MaxMana), unit.Id);
                var definition = unit.ToDefinition();
                if (unit.Defensive != null) Assert.IsNotNull(definition.Defensive, unit.Id);
                if (unit.Ultimate != null) Assert.IsNotNull(definition.Ultimate, unit.Id);
                units.Add(unit.Id, definition);
            }
            Assert.That(units.Count, Is.EqualTo(85));
            Assert.AreEqual(TargetRule.EnemyMelee, units["primas"].Ultimate.Targeting);
            Assert.AreEqual(TargetRule.EnemyHighestAttack, units["kelemis"].Ultimate.Targeting);
            var fracture = units["kelemis"].Ultimate.Effects[1];
            Assert.AreEqual(EffectKind.ArmorBuff, fracture.Kind);
            Assert.AreEqual(-1, fracture.StatAmount);
            Assert.AreEqual(60, fracture.Flat);
            Assert.AreEqual(TargetRule.EnemyFrontRow, units["gileon"].Ultimate.Targeting);
            var slow = units["gileon"].Ultimate.Effects[1];
            Assert.AreEqual(EffectKind.Slow, slow.Kind);
            Assert.AreEqual(25, slow.Flat);
            Assert.AreEqual(2, slow.Count);
            CollectionAssert.Contains(CombatFamilies.Reflets, "gileon");
            CollectionAssert.Contains(CombatFamilies.Labyrinthe, "kelemis");
            Assert.AreEqual(EffectKind.Heal, units["nerath"].Defensive.Effects[0].Kind);
            Assert.AreEqual(TargetRule.EnemyLowestHealth, units["nerath"].Ultimate.Targeting);
            Assert.AreEqual(TargetRule.EnemyColumn, units["ryujin"].Ultimate.Targeting);
            Assert.AreEqual(EffectKind.Stun, units["ryujin"].Ultimate.Effects[1].Kind);
            Assert.AreEqual(TargetRule.AllyFrontRow, units["eldrichter"].Ultimate.Targeting);
            Assert.AreEqual(EffectKind.Shield, units["eldrichter"].Ultimate.Effects[0].Kind);
            var settings = database.Settings.ToDefinition();
            Assert.That(new[] { settings.SilenceStartTime, settings.SilenceInterval, settings.SilenceBaseDamage,
                settings.SilenceDamageStep, settings.TimeLimit }, Is.EqualTo(new[] { 300, 20, 2, 2, 500 }));
            Assert.That(units["ignaf"].Ultimate.Effects[1].Flat, Is.EqualTo(20));
            Assert.That(units["dagslys"].Defensive.ThresholdNumerator, Is.EqualTo(1));
            Assert.That(units["dagslys"].Defensive.ThresholdDenominator, Is.EqualTo(3));
            foreach (var id in new[] { "nox", "ysold", "spectre" })
                Assert.That(units[id].Offensive.Effects[1].Kind, Is.EqualTo(EffectKind.ManaSteal), id);
            Assert.That(units["ysold"].ManaPerHitTaken, Is.EqualTo(2));
            Assert.That(units["varimas"].ManaPerHitTaken, Is.EqualTo(2));
            Assert.That(units["auron"].ManaPerHitTaken, Is.Null);

            // BALANCE, simulation 1 : les deux équipes occupent le rang avant.
            var placements = new List<UnitPlacement>();
            var team = new[] { "thierry", "auron", "haraald", "objet-anime" };
            for (int i = 0; i < team.Length; i++)
                placements.Add(new UnitPlacement(units[team[i]], CombatSide.Player, BoardRow.Front, i));
            for (int i = 0; i < 3; i++)
                placements.Add(new UnitPlacement(units["guerrier"], CombatSide.Enemy, BoardRow.Front, i));

            var result = CombatSimulator.Run(new CombatSetup(placements, 42UL, settings));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.Elimination));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
        }

        [TestCase(1, "goule chandelier majordome rats")]
        [TestCase(2, "araignee-tombes pretre-corrompu golem-os feu-follet")]
        [TestCase(3, "chevalier-noir sorciere-sang gargouille heraut")]
        public void BestiaryAppearsInFixedAndRivalWaves(int act, string roster)
        {
            var ids = roster.Split(' ');
            var rounds = RunPlan.Long22.Rounds.Where(r => r.Act == act && !r.Boss).ToArray();
            CollectionAssert.IsSubsetOf(ids, rounds.Select(r => r.Chief.id).ToArray());
            CollectionAssert.IsSubsetOf(ids, rounds.SelectMany(r => r.Wave).Select(c => c.id).ToArray());
        }

        [TestCase(7, "chandelier-mere")]
        [TestCase(14, "orelie")]
        public void MiniBossChangesUltimateOnceAtHalfHealth(int round, string id)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            UnitDefinition Lookup(string key) => ((UnitData)db.FindById(key)).ToDefinition();
            var boss = RunPlan.Long22.Enemies(Lookup, round, 2).Single(e => e.Placement.Definition.Id == id)
                .Placement.Definition;
            var attacker = new UnitDefinition("test", "Test", Race.None, Element.None,
                5000, boss.MaxHealth / 16 + boss.Armor, 4);
            CombatResult Fight() => CombatSimulator.Run(new CombatSetup(new[]
            {
                new UnitPlacement(attacker, CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(boss, CombatSide.Enemy, BoardRow.Back, 0)
            }, 116UL));

            var result = Fight();
            var change = result.Events.Single(e => e.Type == CombatEventType.PhaseChanged);
            // #129 : le seuil est en pourcentage ; avec les PV mis à l’échelle, le coup qui le franchit tombe juste en dessous.
            Assert.That(change.Value3, Is.InRange(boss.MaxHealth / 2 - attacker.Attack, boss.MaxHealth / 2));
            var after = result.Events.SkipWhile(e => e.Type != CombatEventType.PhaseChanged);
            if (round == 7)
                Assert.IsTrue(after.Any(e => e.Type == CombatEventType.EffectApplied && e.Effect == EffectKind.Burn &&
                    e.Value2 == 3));
            else
                Assert.IsTrue(after.Any(e => e.Type == CombatEventType.Damage && e.Actor == change.Actor && e.Value == 18));
            Assert.AreEqual(CombatFingerprint.Compute(result.Events), CombatFingerprint.Compute(Fight().Events));
            var replay = new CombatReplay(result);
            int announcements = 0;
            bool used = false;
            while (replay.Step())
            {
                if (replay.PhaseChangedThisStep)
                {
                    Assert.AreEqual(4, replay.Level);
                    StringAssert.Contains("phase", replay.Announcement);
                    announcements++;
                }
                if (announcements > 0 && replay.Ultimate)
                {
                    StringAssert.Contains(boss.PhaseTwo.Name, replay.Message);
                    used = true;
                }
            }
            Assert.AreEqual(1, announcements);
            Assert.IsTrue(used);
        }

        [Test]
        public void InMemoryDefinitionsRunToVictory()
        {
            var attack = Attack();
            var setup = new CombatSetup(new[]
            {
                new UnitPlacement(Unit("joueur", attack).ToDefinition(), CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(Unit("ennemi", attack, 4).ToDefinition(), CombatSide.Enemy, BoardRow.Front, 0)
            }, 42UL, Settings().ToDefinition());
            var result = CombatSimulator.Run(setup);
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(result.ActionCount, Is.EqualTo(3));
            Assert.That(result.Events[result.Events.Count - 1].Time, Is.EqualTo(48));
        }

        [Test]
        public void AllAwakeningsAreDistinctUniqueFlavorsAndValidInCombat()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var recruits = db.Entries.OfType<UnitData>().Where(u => u.Cost > 0)
                .OrderBy(u => u.Id, StringComparer.Ordinal).ToArray();
            var pairs = new HashSet<string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.Ordinal);
            var flavors = new HashSet<string>(StringComparer.Ordinal);
            var dummy = new UnitDefinition("cible", "Cible", Race.None, Element.None, 80, 4, 4);

            static string EffectSig(SkillEffect e) =>
                $"{e.Kind}:{e.Scope}:{e.Percent}:{e.Flat}:{e.StatAmount}:{e.Count}:{e.StrongestOnly}";

            static string SkillSig(SkillDefinition s) => s == null ? "" :
                $"{s.Trigger}|{s.Targeting}|{s.ManaCost}|{s.ThresholdNumerator}/{s.ThresholdDenominator}|" +
                string.Join(",", s.Effects.Select(EffectSig));

            static string Sig(AwakeningDefinition a) =>
                $"{a.Slot}|{a.Targeting}|{a.ExtraTargets}|{a.ExtraCharges}|{a.DurationBonus}|{a.StartingMana}|" +
                string.Join(",", a.ExtraEffects.Select(EffectSig)) + "|" + SkillSig(a.GrantedSkill);

            foreach (var unit in recruits)
            {
                var set = PrototypeAwakenings.For(unit.Id);
                Assert.IsNotNull(set, $"Éveils absents pour {unit.Id}");
                Assert.AreEqual(2, set.Awakenings.Count, unit.Id);


                string s1 = Sig(set.Awakenings[0]);
                string s2 = Sig(set.Awakenings[1]);
                Assert.AreNotEqual(s1, s2, $"Deux Éveils ★★★ identiques pour {unit.Id}");
                string pair = string.CompareOrdinal(s1, s2) <= 0 ? s1 + " || " + s2 : s2 + " || " + s1;
                Assert.IsTrue(pairs.Add(pair), $"Couple d'Éveils ★★★ en double pour {unit.Id} : {pair}");

                foreach (var a in set.Awakenings)
                {
                    Assert.IsNotEmpty(a.Name, a.Id);
                    Assert.IsNotEmpty(a.Description, a.Id);
                    Assert.IsTrue(names.Add(a.Name), $"Nom d'Éveil en double : {a.Name} ({a.Id})");
                    string flavor = PrototypeAwakenings.Flavor(a.Id);
                    Assert.IsNotEmpty(flavor, $"Phrase d'ambiance absente : {a.Id}");
                    Assert.IsTrue(flavors.Add(flavor), $"Phrase d'ambiance en double : « {flavor} » ({a.Id})");
                    StringAssert.DoesNotContain("Auron", a.Name + " " + a.Description + " " + flavor, a.Id);
                    StringAssert.DoesNotContain("Défensif", a.Description, a.Id);
                }

                // Vérifier l'application réelle ★★ (options 1 et 2) et ★★★ + combat déterministe.
                var def = unit.ToDefinition();
                foreach (var a in set.Awakenings)
                {
                    var two = RunEngine.AtStars(def, 2, a);
                    var three = RunEngine.AtStars(def, 3, a);
                    foreach (var variant in new[] { two, three })
                    {
                        var setup = new CombatSetup(new[]
                        {
                            new UnitPlacement(variant, CombatSide.Player, unit.RecommendedRow, 1),
                            new UnitPlacement(dummy, CombatSide.Enemy, BoardRow.Front, 1)
                        }, 157UL);
                        var fight = CombatSimulator.Run(setup);
                        Assert.Greater(fight.ActionCount, 0, $"{unit.Id}/{a.Id}");
                        Assert.AreEqual(fight.Fingerprint, CombatSimulator.Run(setup).Fingerprint, $"{unit.Id}/{a.Id}");
                    }
                }
            }
        }
    }
}
