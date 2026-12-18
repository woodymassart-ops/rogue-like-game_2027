using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    public sealed class FamilyDepthTests
    {
        // Un coup sur le front suivi de deux Ultimes alliés. Le premier seul doit déclencher les paliers.
        private static CombatResult Fight(string[] ids, Race race = Race.Human, Element element = Element.None,
            bool rune = false, bool lethal = false)
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 1));
            var team = ids.Select((id, i) => Place(new UnitDefinition(id, id, race, element,
                100, 1, i < 2 ? 6 : 1, 0, 100, i < 2 ? 100 : 0, 0, ultimate: ult),
                CombatSide.Player, i % 2 == 0 ? BoardRow.Front : BoardRow.Back, i / 2)).ToList();
            team.Add(Place(Unit("foe", 900, lethal ? 300 : 25, 9, maxMana: 100, startingMana: 60),
                CombatSide.Enemy, BoardRow.Front, 0));
            team.Add(Place(Dummy("reserve", 100, 100, 60), CombatSide.Enemy, BoardRow.Back, 0));
            var stones = rune ? new[] { new TerrainCell(CombatSide.Player, BoardRow.Front, 0, TerrainKind.Rune) } : null;
            return CombatSimulator.Run(new CombatSetup(team, Seed, Rules(22), null, stones));
        }

        private static int Events(CombatResult r, CombatEventType kind, int value) =>
            r.Events.Count(e => e.Type == kind && e.Value == value);

        [Test]
        public void PrismsExcludeThemselvesAndCountOnlyOneSleeper()
        {
            var bare = Fight(new[] { "a", "b", "idole", "ipapip" });
            Assert.Zero(bare.Events.Count(e => e.Time == 0 && e.Type == CombatEventType.ManaChanged));
            var duo = Fight(new[] { "simplepaul", "simplepaul", "idole", "ipapip" });
            Assert.AreEqual(2, Events(duo, CombatEventType.ManaChanged, 14)); // Reflets et Dormeur
            Assert.AreEqual(4, Events(duo, CombatEventType.ShieldGained, 4));
            Assert.AreEqual(1, Events(duo, CombatEventType.Heal, 12));
            Assert.AreEqual(4, duo.Events.Count(e => e.Type == CombatEventType.Heal));
        }

        [Test]
        public void PrismCapAppliesToBothTiers()
        {
            var team = new[] { "simplepaul", "haraald", "idole", "ipapip", "dagslys", "faconneur", "porte" };
            var r = Fight(team, Race.GoblinSpirit, Element.Celestial);
            Assert.AreEqual(4, Events(r, CombatEventType.ManaChanged, 42));
            Assert.AreEqual(team.Length, Events(r, CombatEventType.ShieldGained, 18));
        }

        [Test]
        public void OrderAndMazeReachEightWithAStone()
        {
            var order = Fight(CombatFamilies.Ordre.Take(7).ToArray(), rune: true);
            Assert.AreEqual(7, Events(order, CombatEventType.StatusApplied, (int)CombatStatus.UltimateWard));
            Assert.AreEqual(3, Events(order, CombatEventType.StatusApplied, (int)CombatStatus.HitNegation));
            Assert.GreaterOrEqual(Events(order, CombatEventType.ShieldGained, 10), 4);
            var maze = Fight(CombatFamilies.Labyrinthe.Take(7).ToArray(), rune: true, lethal: true);
            Assert.AreEqual(1, Events(maze, CombatEventType.EffectApplied, (int)EffectKind.Slow));
            Assert.AreEqual(2, Events(maze, CombatEventType.ManaChanged, -30));
            Assert.AreEqual(2, Events(maze, CombatEventType.Stunned, 30));
            Assert.Zero(Events(Fight(CombatFamilies.Labyrinthe.Take(7).ToArray(), lethal: true), CombatEventType.Stunned, 30));
        }

        [Test]
        public void WorkshopInnAndMirrors()
        {
            var shop = Fight(CombatFamilies.Atelier);
            Assert.AreEqual(2, Events(shop, CombatEventType.ManaChanged, 12));
            Assert.AreEqual(CombatFamilies.Atelier.Length, Events(shop, CombatEventType.EffectApplied, (int)EffectKind.Haste));
            var inn = Fight(CombatFamilies.Chope, rune: true);
            Assert.AreEqual(1, Events(inn, CombatEventType.Heal, 8));
            Assert.AreEqual(CombatFamilies.Chope.Length, Events(inn, CombatEventType.EffectApplied, (int)EffectKind.Regeneration));
            var mirrors = Fight(CombatFamilies.Reflets);
            Assert.AreEqual(2, Events(mirrors, CombatEventType.ManaChanged, -10));
            Assert.Greater(Events(mirrors, CombatEventType.ManaChanged, 40), 0);
        }

        [Test]
        public void ElementAndRacePulses()
        {
            string[] ids = Enumerable.Range(1, 8).Select(i => "u" + i).ToArray();
            var earth = Fight(ids, Race.GoblinSpirit, Element.Earth);
            Assert.AreEqual(4, Events(earth, CombatEventType.ShieldGained, 4));
            Assert.AreEqual(2, Events(earth, CombatEventType.EffectApplied, (int)EffectKind.Slow));
            Assert.AreEqual(2, Events(earth, CombatEventType.ManaChanged, -8));
            Assert.AreEqual(8, Events(earth, CombatEventType.StatusApplied, (int)CombatStatus.HitNegation));
            Assert.AreEqual(8, Events(earth, CombatEventType.EffectApplied, (int)EffectKind.Haste));
            Assert.Greater(Events(earth, CombatEventType.ManaChanged, 8), 0);
            Assert.Greater(Events(earth, CombatEventType.ManaChanged, 60), 0);
            var sky = Fight(ids, element: Element.Celestial);
            Assert.AreEqual(1, Events(sky, CombatEventType.Heal, 5));
            Assert.AreEqual(8, Events(sky, CombatEventType.StatusApplied, (int)CombatStatus.UltimateWard));
            Assert.AreEqual(1, Events(Fight(ids, element: Element.Void), CombatEventType.ManaChanged, -25));
        }
    }
}
