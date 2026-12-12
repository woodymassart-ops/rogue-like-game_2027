using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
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
            defense.Configure("mur", "Mur", SkillTrigger.SelfHealthBelowPercent, TargetRule.Self,
                new[] { new SkillEffectData(EffectKind.Shield, 15) }, 20, 50);
            var ult = Create<SkillData>();
            ult.Configure("zone", "Zone", SkillTrigger.ManaFull, TargetRule.EnemyFrontRow,
                new[] { new SkillEffectData(EffectKind.Damage, 8), new SkillEffectData(EffectKind.Stun, 1) });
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
            Assert.That(result.Defensive.ThresholdPercent, Is.EqualTo(50));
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
                thresholdPercent: 50);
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
    }
}
