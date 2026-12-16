using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.UI;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    /// <summary>#045 : rythme des attaques, forme des projectiles, étapes d'élan et de zone, lecture des synergies.</summary>
    public sealed class AttackPresentationTests
    {
        [Test]
        public void EveryFamilyHasADistinctManorIcon()
        {
            var families = UnityEditor.AssetDatabase.FindAssets("t:SynergyData", new[] { "Assets/_Project/Data/Prototype" })
                .Select(guid => UnityEditor.AssetDatabase.LoadAssetAtPath<SynergyData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
            Assert.That(families.Length, Is.GreaterThanOrEqualTo(9));
            var icons = families.Select(PrototypeGameController.FamilyIcon).ToArray();
            Assert.That(icons, Is.Unique);
            foreach (var icon in icons)
                Assert.That(Resources.Load<Texture2D>("Manor/" + icon), Is.Not.Null, icon);
        }

        [Test]
        public void CutInShortensWithSpeedAndDisappearsAtFourOrReduced()
        {
            Assert.That(PresentationMath.CutInSeconds(1, false), Is.EqualTo(.8f).Within(1e-4));
            Assert.That(PresentationMath.CutInSeconds(2, false), Is.EqualTo(.4f).Within(1e-4));
            Assert.That(PresentationMath.CutInSeconds(4, false), Is.Zero);
            Assert.That(PresentationMath.CutInSeconds(1, true), Is.Zero);
            Assert.That(PresentationMath.StepSeconds(true, false, false), Is.EqualTo(PresentationMath.Wind));
            Assert.That(PresentationMath.StepSeconds(false, true, true), Is.GreaterThan(PresentationMath.StepSeconds(false, true, false)));
        }

        [Test]
        public void MeleeLungeAnticipatesStrikesThenReturnsToRest()
        {
            Assert.That(PresentationMath.Lunge(.2f, true), Is.LessThan(0), "recul d'anticipation");
            Assert.That(PresentationMath.Lunge(PresentationMath.Wind - .001f, true), Is.EqualTo(.5f).Within(.01f), "frappe à mi-chemin");
            Assert.That(PresentationMath.Lunge(PresentationMath.Wind + .1f, true), Is.InRange(0f, .5f), "retour");
            Assert.That(PresentationMath.Lunge(PresentationMath.Wind + .3f, true), Is.Zero, "repos exact");
            for (float t = 0; t < 1.2f; t += .01f)
                Assert.That(Mathf.Abs(PresentationMath.Lunge(t, false)), Is.LessThanOrEqualTo(.05f + 1e-4), "distance : à peine un geste");
        }

        [Test]
        public void ProjectileFliesDuringTheStrikeOnly()
        {
            Assert.That(PresentationMath.Flight(.1f), Is.LessThan(0));
            Assert.That(PresentationMath.Flight(.25f), Is.EqualTo(0).Within(1e-4));
            Assert.That(PresentationMath.Flight(PresentationMath.Wind - .001f), Is.EqualTo(1).Within(.01f));
            Assert.That(PresentationMath.Flight(PresentationMath.Wind), Is.LessThan(0));
            float previous = -1;
            for (float t = .25f; t < PresentationMath.Wind; t += .01f)
            {
                float u = PresentationMath.Flight(t);
                Assert.That(u, Is.GreaterThanOrEqualTo(previous));
                previous = u;
            }
            Assert.That(PresentationMath.AimAlpha(PresentationMath.Wind), Is.Zero);
            Assert.That(PresentationMath.AimAlpha(.3f), Is.EqualTo(1));
        }

        private static SkillDefinition Skill(TargetRule rule, SkillTrigger trigger = SkillTrigger.EveryTurn) =>
            new SkillDefinition("s", trigger, rule, new[] { SkillEffect.Damage(100) });

        private static UnitDefinition Unit(string id, BoardRow row, TargetRule offensive, SkillDefinition ultimate = null) =>
            new UnitDefinition(id, id, Race.Human, Element.Void, 50, 5, 5, maxMana: ultimate == null ? 0 : 50,
                offensive: Skill(offensive), ultimate: ultimate, preferredRow: row);

        [Test]
        public void RangeUsesOffensiveTargetingEvenWhenRowSuggestsOtherwise()
        {
            var melee = Unit("contact", BoardRow.Back, TargetRule.EnemyMelee);
            var ranged = Unit("distance", BoardRow.Front, TargetRule.EnemyRanged);
            Assert.AreEqual(("razolnilas", "Corps à corps"), UiText.AttackRange(melee.Offensive.Targeting));
            Assert.AreEqual(("bow", "Distance"), UiText.AttackRange(ranged.Offensive.Targeting));
            Assert.AreEqual(("bow", "Distance"), UiText.AttackRange(TargetRule.EnemyBackRowFirst));
        }

        [Test]
        public void StrikeKindFollowsTargetingAndWeapon()
        {
            Assert.That(StrikeStyle.Of(Unit("guerrier", BoardRow.Front, TargetRule.EnemyMelee), SkillSlot.Offensive), Is.EqualTo(StrikeKind.Melee));
            Assert.That(StrikeStyle.Of(Unit("archer-elite", BoardRow.Back, TargetRule.EnemyRanged), SkillSlot.Offensive), Is.EqualTo(StrikeKind.Arrow));
            Assert.That(StrikeStyle.Of(Unit("crocs", BoardRow.Back, TargetRule.EnemyRanged), SkillSlot.Offensive), Is.EqualTo(StrikeKind.Bomb));
            Assert.That(StrikeStyle.Of(Unit("dorchadas", BoardRow.Back, TargetRule.EnemyRanged), SkillSlot.Offensive), Is.EqualTo(StrikeKind.Spell));
            var thierry = Unit("thierry", BoardRow.Front, TargetRule.EnemyMelee, Skill(TargetRule.EnemyColumn, SkillTrigger.ManaFull));
            Assert.That(StrikeStyle.Of(thierry, SkillSlot.Offensive), Is.EqualTo(StrikeKind.Melee));
            Assert.That(StrikeStyle.Of(thierry, SkillSlot.Ultimate), Is.EqualTo(StrikeKind.Spear), "la lance traverse la colonne");
            var healer = Unit("dagslys", BoardRow.Back, TargetRule.EnemyRanged, Skill(TargetRule.AllyAll, SkillTrigger.ManaFull));
            Assert.That(StrikeStyle.Of(healer, SkillSlot.Ultimate), Is.EqualTo(StrikeKind.Support));
        }

        [Test]
        public void ReplaySeparatesTheWindUpAndHitsAnAreaInOneStep()
        {
            var sweeper = new UnitDefinition("sweeper", "sweeper", Race.Human, Element.Void, 100, 5, 6,
                offensive: Skill(TargetRule.EnemyAll), preferredRow: BoardRow.Front);
            var placements = new[] { new UnitPlacement(sweeper, CombatSide.Player, BoardRow.Front, 0) }
                .Concat(Enumerable.Range(0, 3).Select(i => new UnitPlacement(
                    new UnitDefinition("dummy" + i, "dummy", Race.Human, Element.Earth, 500, 0, 3,
                        offensive: new SkillDefinition("idle", SkillTrigger.EveryTurn, TargetRule.EnemyMelee, new[] { SkillEffect.Damage(0) })),
                    CombatSide.Enemy, BoardRow.Front, i)));
            var result = CombatSimulator.Run(new CombatSetup(placements, 7, new CombatSettings(silenceStartTime: 100000, timeLimit: 60)));
            int caster = result.Units.First(u => u.Definition.Id == "sweeper").Id;
            var replay = new CombatReplay(result);
            bool checkedOnce = false;
            while (replay.Step())
            {
                if (!replay.Casting || replay.Caster != caster) continue;
                Assert.That(replay.Pieces.Any(p => p.Hit), Is.False, "l'élan ne frappe pas encore");
                Assert.That(replay.CastTargets.Count, Is.EqualTo(3));
                Assert.That(replay.Step(), Is.True);
                Assert.That(replay.Caster, Is.EqualTo(caster), "le lanceur reste connu pendant l'impact");
                Assert.That(replay.Pieces.Count(p => p.Hit), Is.EqualTo(3), "les trois cibles sont touchées ensemble");
                checkedOnce = true;
                break;
            }
            Assert.That(checkedOnce, Is.True);
        }

        [Test]
        public void SynergyLinesCountDistinctUnitsAndSortByActivity()
        {
            var earth = ScriptableObject.CreateInstance<SynergyData>();
            var goblins = ScriptableObject.CreateInstance<SynergyData>();
            try
            {
                earth.Configure("terre", "Terre", Element.Earth, new[] { new SynergyData.Tier(2, "a"), new SynergyData.Tier(4, "b") });
                goblins.Configure("gobelins", "Gobelins", Element.None, new[] { new SynergyData.Tier(2, "a"), new SynergyData.Tier(3, "b") },
                    Race.Goblin, Race.Hobgoblin);
                UnitDefinition U(string id, Element element, Race race) => new UnitDefinition(id, id, race, element, 10, 1, 5);
                var deployed = new[]
                {
                    U("nox", Element.Void, Race.Goblin), U("thierry", Element.Earth, Race.Wombrat),
                    U("thierry", Element.Earth, Race.Wombrat), U("brok", Element.Earth, Race.Dwarf)
                };
                var lines = SynergyView.Lines(new[] { goblins, earth }, deployed);
                Assert.That(lines.Select(l => l.Data), Is.EqualTo(new[] { earth, goblins }), "active d'abord");
                Assert.That(lines[0].Count, Is.EqualTo(2), "une copie compte une fois");
                Assert.That(lines[0].Reached, Is.EqualTo(1));
                Assert.That(lines[0].Goal, Is.EqualTo(4));
                Assert.That(lines[1].Reached, Is.Zero);
                Assert.That(lines[1].Goal, Is.EqualTo(2));
                Assert.That(SynergyView.Progresses(earth, deployed, U("haraald", Element.Earth, Race.Dwarf)), Is.True);
                Assert.That(SynergyView.Progresses(earth, deployed, U("thierry", Element.Earth, Race.Wombrat)), Is.False, "déjà posé");
                Assert.That(SynergyView.Progresses(goblins, deployed, U("haraald", Element.Earth, Race.Dwarf)), Is.False);
                Assert.That(SynergyView.Lines(new[] { goblins, earth }, new UnitDefinition[0]), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(earth);
                Object.DestroyImmediate(goblins);
            }
        }
    }
}
