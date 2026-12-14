using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>#103 : familles Atelier (Remontage) et Chope salée (Tournée), actives à deux membres différents.</summary>
    public sealed class CombatFamiliesTests
    {
        private static UnitDefinition Foe() => Unit("brute", 400, 1, speed: 1);

        private static int Index(CombatResult result, string id)
        {
            for (int i = 0; i < result.Units.Count; i++)
                if (result.Units[i].Definition.Id == id) return i;
            return -1;
        }

        /// <summary>Mana reçue par « front » de la part de « herdoick » (le Remontage, avant toute action).</summary>
        private static int StartMana(CombatResult result) =>
            OfType(result, CombatEventType.ManaChanged).FindAll(e =>
                e.Target == Index(result, "front") && e.Actor == Index(result, "herdoick")).Sum(e => e.Value);

        [Test]
        public void RemontageGivesManaToTheAllyInFrontOfAnAtelierMember()
        {
            UnitPlacement[] board =
            {
                Place(Unit("front", 50, 1, maxMana: 100), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("herdoick", 50, 1), CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("peikko", 50, 1), CombatSide.Player, BoardRow.Back, 1),
                Place(Foe(), CombatSide.Enemy, BoardRow.Front, 0)
            };
            CombatResult result = Run(Rules(timeLimit: 200), board);
            Assert.That(StartMana(result), Is.EqualTo(CombatFamilies.RemontageMana));
        }

        [Test]
        public void RemontageNeedsTwoDifferentMembers()
        {
            UnitPlacement[] board =
            {
                Place(Unit("front", 50, 1, maxMana: 100), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("herdoick", 50, 1), CombatSide.Player, BoardRow.Back, 0),
                Place(Foe(), CombatSide.Enemy, BoardRow.Front, 0)
            };
            CombatResult result = Run(Rules(timeLimit: 200), board);
            Assert.That(StartMana(result), Is.Zero);
        }

        [Test]
        public void TourneeHealsNeighboursOnceAtTheFirstAttack()
        {
            UnitPlacement[] board =
            {
                Place(Unit("tavernier", 50, 1, speed: 9), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("ricksack", 50, 1, speed: 1), CombatSide.Player, BoardRow.Back, 1),
                Place(Unit("voisin", 50, 1, speed: 1), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("loin", 50, 1, speed: 1), CombatSide.Player, BoardRow.Back, 0),
                Place(Foe(), CombatSide.Enemy, BoardRow.Front, 0)
            };
            CombatResult result = Run(Rules(timeLimit: 400), board);
            int tavernier = Index(result, "tavernier");
            List<CombatEvent> served = OfType(result, CombatEventType.Heal).FindAll(e => e.Actor == tavernier);
            var healed = served.ConvertAll(e => result.Units[e.Target].Definition.Id);
            Assert.That(healed, Does.Contain("voisin").And.Contain("ricksack"), "Voisins orthogonaux servis.");
            Assert.That(healed, Does.Not.Contain("loin"));
            Assert.That(healed.FindAll(id => id == "voisin").Count, Is.EqualTo(1), "Une seule tournée par membre.");
        }

        [Test]
        public void ReleveShieldsTheNeighboursOfTheFirstOrderMemberHit()
        {
            UnitPlacement[] board =
            {
                Place(Unit("haraald", 80, 1), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("elena", 80, 1), CombatSide.Player, BoardRow.Back, 2),
                Place(Unit("voisin", 80, 1), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("brute", 400, 5, speed: 9), CombatSide.Enemy, BoardRow.Front, 0)
            };
            CombatResult result = Run(Rules(timeLimit: 300), board);
            var shields = OfType(result, CombatEventType.ShieldGained).FindAll(e => e.Actor == Index(result, "haraald"));
            Assert.That(shields.Count, Is.EqualTo(1), "Une seule relève par combat.");
            Assert.That(shields[0].Target, Is.EqualTo(Index(result, "voisin")));
            Assert.That(shields[0].Value, Is.EqualTo(CombatFamilies.ReleveShield));
        }

        [Test]
        public void DetourSavesOnlyTheFirstLethalHitWithTwoDistinctGuardians()
        {
            foreach (string second in new[] { "tronc", "porte", "autre" })
            {
                UnitPlacement[] board =
                {
                    Place(Dummy("allie", 10), CombatSide.Player, BoardRow.Front, 0),
                    Place(Dummy("porte", 10), CombatSide.Player, BoardRow.Back, 1),
                    Place(Dummy(second, 10), CombatSide.Player, BoardRow.Back, 2),
                    Place(Unit("brute", 400, 20, speed: 9), CombatSide.Enemy, BoardRow.Front, 0)
                };
                CombatResult result = Run(Rules(timeLimit: 300), board);
                var hits = OfType(result, CombatEventType.Damage);
                var moves = OfType(result, CombatEventType.PositionChanged);
                bool active = second == "tronc";
                Assert.That(hits[0].Target, Is.EqualTo(Index(result, "allie")));
                Assert.That(hits[0].After, Is.EqualTo(active ? 1 : 0), second);
                Assert.That(hits.Skip(1).All(hit => hit.After == 0), Is.True, second);
                Assert.That(moves.Count, Is.EqualTo(active ? 1 : 0), second);
                if (!active) continue;
                Assert.That(moves[0].Target, Is.EqualTo(hits[0].Target));
                Assert.That(moves[0].Row, Is.EqualTo(BoardRow.Front));
                Assert.That(moves[0].Column, Is.EqualTo(1));
                Assert.That(hits[1].Target, Is.EqualTo(hits[0].Target));
            }
        }

        [Test]
        public void BisGivesHalfAGaugeToAnotherReflectAfterAnAllyUltimate()
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 1));
            UnitPlacement[] board =
            {
                Place(Unit("dagslys", 80, 1, speed: 9, maxMana: 10, startingMana: 10, ultimate: ult), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("miguel", 80, 1, speed: 1, maxMana: 100), CombatSide.Player, BoardRow.Back, 2),
                Place(Unit("brute", 400, 1, speed: 1), CombatSide.Enemy, BoardRow.Front, 0)
            };
            CombatResult result = Run(Rules(timeLimit: 300), board);
            var gains = OfType(result, CombatEventType.ManaChanged).FindAll(e =>
                e.Actor == Index(result, "dagslys") && e.Target == Index(result, "miguel"));
            Assert.That(gains.Count, Is.EqualTo(1), "Un seul Bis par combat.");
            Assert.That(gains[0].Value, Is.EqualTo(50));
        }
    }
}
