using System.Linq;
using System.Numerics;
using NUnit.Framework;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public class DomainPathsTests
    {
        [Test]
        public void ProjectionKeepsTheLaneWidthAndStopsAtTheNearestEdge()
        {
            var inside = new Vector2(785, 470);
            Assert.That(DomainPaths.Project(inside), Is.EqualTo(inside));
            Assert.That(DomainPaths.Project(new Vector2(820, 470)),
                Is.EqualTo(new Vector2(780 + DomainPaths.Radius, 470)));
        }

        [Test]
        public void GateToChapelUsesTheCentralAvenueAndNorthGardenPath()
        {
            var path = DomainPaths.Route(DomainPaths.Node(0), DomainPaths.Node(1));
            var shortest = new[] { 0, 9, 7, 8, 21, 22, 23, 1 }.Select(DomainPaths.Node);
            Assert.That(path, Is.EqualTo(shortest));
        }

        [Test]
        public void EveryDoorIsReachableFromTheGate()
        {
            for (int door = 1; door < DomainPaths.DoorCount; door++)
            {
                var path = DomainPaths.Route(DomainPaths.Node(0), DomainPaths.Node(door));
                Assert.That(path.Count, Is.GreaterThan(1), $"Porte {door}");
                Assert.That(path.First(), Is.EqualTo(DomainPaths.Node(0)));
                Assert.That(path.Last(), Is.EqualTo(DomainPaths.Node(door)));
                for (int i = 1; i < path.Count; i++)
                for (int step = 1; step <= 20; step++)
                {
                    var point = Vector2.Lerp(path[i - 1], path[i], step / 20f);
                    Assert.That(DomainPaths.Project(point), Is.EqualTo(point));
                }
            }
        }

        [Test]
        public void TwoPointsOnOneSegmentNeedNoDetour()
        {
            var a = new Vector2(780, 420);
            var b = new Vector2(780, 485);
            Assert.That(DomainPaths.Route(a, b), Is.EqualTo(new[] { a, b }));
        }

        [Test]
        public void ForgeDoorStandsClearOfTheAnvil()
        {
            var forge = DomainPaths.Node(4);
            Assert.That(forge.X, Is.GreaterThanOrEqualTo(420f), "Aurun ne doit pas s'arrêter sur l'enclume de la forge.");
            Assert.That(DomainPaths.Project(forge), Is.EqualTo(forge));
        }
    }
}
