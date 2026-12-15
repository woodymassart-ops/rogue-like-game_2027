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
        private static CombatResult Cast(Element partner, CombatSide side = CombatSide.Player, bool duo = false)
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 20));
            var caster = Unit("caster", 400, 1, maxMana: 100, startingMana: 100, ultimate: ult);
            UnitDefinition Mate(string id, Element element) =>
                new UnitDefinition(id, id, Race.Human, element, 100, 1, 1, 0, 0, 0, 0);
            var board = new List<UnitPlacement>
            {
                Place(caster, side, BoardRow.Front, 0),
                Place(Mate("local", partner), side, BoardRow.Front, 1),
                Place(Foe(), side == CombatSide.Player ? CombatSide.Enemy : CombatSide.Player, BoardRow.Front, 0)
            };
            if (duo) board.Add(Place(Mate("remote", Element.Gravity), side, BoardRow.Front, 5));
            return Run(new CombatSettings(columns: duo ? 10 : 5, timeLimit: 30), board.ToArray());
        }

        [Test]
        public void CompatibleElementsMatchEveryPairInBothDirections()
        {
            var pairs = new[]
            {
                (Element.Flame, Element.Poison, UltimateCombo.Brasier),
                (Element.Flame, Element.Abyssal, UltimateCombo.Vapeurs),
                (Element.Earth, Element.Gravity, UltimateCombo.Eboulement),
                (Element.Void, Element.Celestial, UltimateCombo.Eclipse),
                (Element.Void, Element.Abyssal, UltimateCombo.Gouffre),
                (Element.Crystallization, Element.Destruction, UltimateCombo.Eclats),
                (Element.Crystallization, Element.Flame, UltimateCombo.Fonte),
                (Element.Nature, Element.Earth, UltimateCombo.Racines),
                (Element.Celestial, Element.Flame, UltimateCombo.Aurore),
                (Element.Poison, Element.Void, UltimateCombo.Corruption)
            };
            var expected = pairs.Concat(pairs.Select(p => (p.Item2, p.Item1, p.Item3)));
            var actual = System.Enum.GetValues(typeof(Element)).Cast<Element>()
                .SelectMany(e => UltimateCombos.Compatible(e).Select(p => (e, p.Element, p.Combo)));
            Assert.That(actual, Is.EquivalentTo(expected));
        }

        [Test]
        public void OnlyAnExposedEnemyAllowsAssistance()
        {
            CombatResult CastAgainst(TargetRule rule, bool extraEnemy)
            {
                var ward = Defensive(SkillTrigger.FirstEnemyUltimate, TargetRule.Self, 0, SkillEffect.NegateNextUltimate());
                var ult = Skill(SkillTrigger.ManaFull, rule, SkillEffect.Damage(0, 20));
                var caster = Unit("caster", 400, 1, maxMana: 100, startingMana: 100, ultimate: ult);
                var mate = new UnitDefinition("mate", "mate", Race.Human, Element.Gravity, 100, 1, 1, 0, 0, 0, 0);
                var board = new List<UnitPlacement>
                {
                    Place(caster, CombatSide.Player, BoardRow.Front, 0),
                    Place(mate, CombatSide.Player, BoardRow.Front, 1),
                    Place(Unit("ward", 100, 0, defensive: ward), CombatSide.Enemy, BoardRow.Front, 0)
                };
                if (extraEnemy) board.Add(Place(Foe(), CombatSide.Enemy, BoardRow.Front, 1));
                return Run(Rules(timeLimit: 30), board.ToArray());
            }

            var blocked = CastAgainst(TargetRule.EnemyAll, false);
            Assert.That(OfType(blocked, CombatEventType.EffectNegated).Single().Status, Is.EqualTo(CombatStatus.UltimateWard));
            Assert.That(OfType(blocked, CombatEventType.Combo), Is.Empty);
            Assert.That(OfType(CastAgainst(TargetRule.Self, false), CombatEventType.Combo), Is.Empty);

            var partial = CastAgainst(TargetRule.EnemyAll, true);
            var cast = partial.Events.SkipWhile(e => e.Type != CombatEventType.SkillUsed || e.Slot != SkillSlot.Ultimate);
            Assert.That(cast.ElementAt(1).Type, Is.EqualTo(CombatEventType.Combo));
            Assert.That(OfType(partial, CombatEventType.Damage).Single().Amount, Is.EqualTo(30));
        }

        [Test]
        public void CompatiblePartnerAddsHalfTheUltimateDamage()
        {
            int Hit(Element partner) => OfType(Cast(partner), CombatEventType.Damage).First().Amount;
            Assert.That(Hit(Element.Void), Is.EqualTo(20));
            Assert.That(Hit(Element.Gravity), Is.EqualTo(30));
        }

        [Test]
        public void AurunOnlyCombinesEclipseOnceAndYieldsToARecruit()
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 10));
            var caster = new UnitDefinition("mage", "Mage", Race.Human, Element.Void, 100, 1, 5, 0,
                10, 10, 0, ultimate: ult);
            UnitPlacement Ally(string id, int column) => Place(
                new UnitDefinition(id, id, Race.Human, Element.Celestial, 100, 1, 1, 0, 0, 0, 0, principal: id == "auron"),
                CombatSide.Player, BoardRow.Front, column);
            var board = new List<UnitPlacement>
            {
                Ally("auron", 0), Place(caster, CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("cible", 10000), CombatSide.Enemy, BoardRow.Front, 0)
            };
            var solo = Run(Rules(300), board.ToArray());
            Assert.That(OfType(solo, CombatEventType.Combo).Single().Value, Is.EqualTo((int)UltimateCombo.Eclipse));
            board.Add(Ally("recrue", 2));
            var team = Run(Rules(300), board.ToArray());
            var assists = OfType(team, CombatEventType.Combo).ToArray();
            Assert.That(assists.Length, Is.GreaterThan(1));
            Assert.That(assists.All(e => e.Target == Index(team, "recrue")), Is.True);
        }

        [Test]
        public void EnemiesCannotCombine()
        {
            var result = Cast(Element.Gravity, CombatSide.Enemy);
            Assert.That(OfType(result, CombatEventType.Combo), Is.Empty);
            Assert.That(OfType(result, CombatEventType.Damage).First().Amount, Is.EqualTo(20));
        }

        [Test]
        public void OtherPlayersGravityTakesPriorityOverLocalNatureAndStunsOnce()
        {
            var result = Cast(Element.Nature, duo: true);
            var combo = OfType(result, CombatEventType.Combo).Single();
            Assert.That(combo.Actor, Is.EqualTo(Index(result, "caster")));
            Assert.That(combo.Target, Is.EqualTo(Index(result, "remote")));
            Assert.That(combo.Value, Is.EqualTo((int)UltimateCombo.Eboulement));
            var stun = OfType(result, CombatEventType.Stunned).Single();
            Assert.That(stun.Target, Is.EqualTo(Index(result, "brute")));
            Assert.That(stun.Value, Is.EqualTo(20));
        }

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
            Assert.IsTrue(result.PlayerTriggers.Releve);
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
                Assert.AreEqual(active, result.PlayerTriggers.Detour, second);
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
            Assert.IsTrue(result.PlayerTriggers.Bis);
            Assert.That(gains[0].Value, Is.EqualTo(50));
        }
    }
}
