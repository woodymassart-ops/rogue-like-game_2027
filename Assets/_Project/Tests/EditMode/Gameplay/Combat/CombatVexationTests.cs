using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>#101 : Vexation des Esprits du manoir (roster-jdr.md §1). À deux Esprits différents, le premier tombé revient bouder à 1 PV, une seule fois par camp.</summary>
    public sealed class CombatVexationTests
    {
        private static UnitPlacement[] Board(bool twoSpirits, int foeAttack = 30)
        {
            var list = new List<UnitPlacement>
            {
                Place(Unit("spirit-a", 10, 4, speed: 3, race: Race.Spirit), CombatSide.Player, BoardRow.Front, 0),
                Place(twoSpirits ? Unit("spirit-b", 10, 4, speed: 3, race: Race.Spirit) : Unit("human", 10, 4, speed: 3),
                    CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("brute", 400, foeAttack, speed: 6), CombatSide.Enemy, BoardRow.Front, 0)
            };
            return list.ToArray();
        }

        private static List<CombatEvent> Sulks(CombatResult result) =>
            OfType(result, CombatEventType.Summoned).FindAll(e =>
                result.Units[e.Target].Definition.Id.StartsWith("bouderie-"));

        [Test]
        public void FirstFallenSpiritReturnsOnceAtOneHealth()
        {
            CombatResult result = Run(Rules(timeLimit: 2000), Board(true));
            List<CombatEvent> sulks = Sulks(result);
            Assert.That(sulks.Count, Is.EqualTo(1), "Un seul retour par camp.");
            CombatUnitInfo echo = result.Units[sulks[0].Target];
            Assert.That(echo.Definition.MaxHealth, Is.EqualTo(1));
            Assert.That(echo.Definition.Id, Is.EqualTo("bouderie-spirit-a"));
            Assert.That(sulks[0].Side, Is.EqualTo(CombatSide.Player));
            Assert.That(sulks[0].Column, Is.EqualTo(0), "Il revient sur sa propre case.");
        }

        [Test]
        public void VexationNeedsTwoDifferentSpirits()
        {
            CombatResult result = Run(Rules(timeLimit: 2000), Board(false));
            Assert.That(Sulks(result), Is.Empty);
        }

        [Test]
        public void VexationIsDeterministic()
        {
            CombatResult a = Run(Rules(timeLimit: 2000), Board(true));
            CombatResult b = Run(Rules(timeLimit: 2000), Board(true));
            Assert.That(a.EndTime, Is.EqualTo(b.EndTime));
            Assert.That(a.Events.Count, Is.EqualTo(b.Events.Count));
            Assert.That(a.Outcome, Is.EqualTo(b.Outcome));
        }
    }
}
