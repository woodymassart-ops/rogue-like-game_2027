using System;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    public sealed class TerrainTests
    {
        [TestCase(5)]
        [TestCase(10)]
        public void RepeatableDistinctCellsOnBothSides(int columns)
        {
            for (ulong seed = 0; seed < 32; seed++)
            for (int round = 1; round <= 22; round++)
            {
                var counters = ManorRules.Draw(seed, round, 0);
                TerrainCell[] Draw() => TerrainCell.Draw(seed, round, 0, RoomKind.Combat, columns, counters);
                var cells = Draw();
                CollectionAssert.AreEqual(cells, Draw());
                Assert.That(cells.Length, Is.InRange(2, 3));
                Assert.AreEqual(2, cells.Select(t => t.Side).Distinct().Count());
                Assert.AreEqual(cells.Length, cells.Select(t => (t.Side, t.Row, t.Column)).Distinct().Count());
                Assert.IsTrue(cells.All(t => t.Kind != TerrainKind.None && t.Column >= 0 && t.Column < columns));
                int column = Array.IndexOf(counters, Counter.Column);
                if (column >= 0)
                    Assert.IsTrue(cells.Any(t => t.Side != cells[column].Side && t.Column == cells[column].Column));
                for (int i = 0; i < counters.Length; i++)
                    Assert.AreEqual(TerrainCell.Convert(counters[i]), cells[i].Kind);
            }
        }

        [Test]
        public void RingAndArcIncludeBothDiagonalBoundaries()
        {
            var h = HexCoord.At(2, 2);
            var cells = Enumerable.Range(0, 5).SelectMany(x =>
                Enumerable.Range(0, 5).Select(r => HexCoord.At(x, r))).ToArray();
            Assert.AreEqual(6, cells.Count(p => h.InRing(p)));
            Assert.AreEqual(12, cells.Count(p => h.InRing(p, 2)));
            foreach (var side in new[] { CombatSide.Player, CombatSide.Enemy })
            {
                var arc = cells.Where(p => h.InRing(p) && h.InArc(p, side)).ToArray();
                Assert.AreEqual(3, arc.Length);
                Assert.AreEqual(h.PushPull(side, true), arc.Single(p => h.SameLine(p)));
                Assert.AreEqual(h, h.PushPull(side, true).PushPull(side, false));
                Assert.IsFalse(h.InArc(h.PushPull(side, false), side));
            }
        }

        [TestCase(TerrainKind.Mist)]
        [TestCase(TerrainKind.Frost)]
        [TestCase(TerrainKind.Thorns)]
        [TestCase(TerrainKind.Spring)]
        [TestCase(TerrainKind.Altar)]
        [TestCase(TerrainKind.Embers)]
        [TestCase(TerrainKind.Rune)]
        public void CrossingCenterReleasesTileBeforeNextAttack(TerrainKind kind)
        {
            var runner = new UnitDefinition("haraald", "A", Race.Human, Element.Earth, 200, 10, 6, range: 1);
            var units = new[] {
                Place(runner, CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("foe", 300, 10, speed: 2), CombatSide.Enemy, BoardRow.Front, 0)
            };
            var center = new TerrainCell(CombatSide.Player, BoardRow.Front, -1, kind, HexCoord.At(2, 0));
            var setup = new CombatSetup(units, new RogueLikeGame.Gameplay.Random.Pcg32(Seed, 0),
                Rules(85), null, null, center);
            var fight = CombatSimulator.Run(setup);
            var steps = fight.Events.Where(e => e.Type == CombatEventType.UnitMoved).ToArray();
            Assert.AreEqual(2, steps.Length);
            Assert.AreEqual(center.Hex.Value, steps[0].Hex);
            Assert.AreEqual(HexCoord.At(3, 0), steps[1].Hex);
            Assert.AreEqual(kind == TerrainKind.Frost ? 33 : 30, steps[1].Time);
            Assert.AreEqual(10, fight.Events.First(e => e.Actor == 0 && e.Type == CombatEventType.Damage).Amount);
            Assert.AreEqual(10, fight.Events.First(e => e.Actor == 1 && e.Type == CombatEventType.Damage).Amount);
            Assert.AreEqual(kind == TerrainKind.Thorns ? 1 : 0,
                fight.Events.Count(e => e.Type == CombatEventType.Damage && e.Actor == -1));
            Assert.AreEqual(kind == TerrainKind.Spring ? 1 : 0,
                fight.Events.Count(e => e.Type == CombatEventType.EffectTick && e.Effect == EffectKind.Regeneration));
            Assert.IsFalse(fight.Events.Any(e => e.Type == CombatEventType.EffectApplied && e.Effect == EffectKind.Burn));
            Assert.IsFalse(fight.PlayerTriggers.Releve);
        }

        [TestCase(TerrainKind.Mist)]
        [TestCase(TerrainKind.Embers)]
        [TestCase(TerrainKind.Altar)]
        [TestCase(TerrainKind.Rune)]
        public void OccupantGainsCenterBonusOnArrival(TerrainKind kind)
        {
            var runner = new UnitDefinition("haraald", "A", Race.Human, Element.Earth, 200, 10, 6, range: 2);
            var units = new[] {
                Place(runner, CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("foe", 300, 10, speed: 4), CombatSide.Enemy, BoardRow.Front, 0)
            };
            var center = new TerrainCell(CombatSide.Player, BoardRow.Front, -1, kind, HexCoord.At(2, 0));
            var setup = new CombatSetup(units, new RogueLikeGame.Gameplay.Random.Pcg32(Seed, 0),
                Rules(55), null, null, center);
            var fight = CombatSimulator.Run(setup);
            Assert.AreEqual(kind == TerrainKind.Altar ? 12 : 10,
                fight.Events.First(e => e.Actor == 0 && e.Type == CombatEventType.Damage).Amount);
            Assert.AreEqual(kind == TerrainKind.Mist, fight.Events.Any(e =>
                e.Actor == 1 && e.Type == CombatEventType.EffectNegated && e.Status == CombatStatus.HitNegation));
            Assert.AreEqual(kind == TerrainKind.Embers, fight.Events.Any(e =>
                e.Type == CombatEventType.EffectApplied && e.Effect == EffectKind.Burn));
            Assert.AreEqual(kind == TerrainKind.Rune, fight.PlayerTriggers.Releve);
        }

        private static CombatResult Fight(TerrainKind kind, CombatSide side = CombatSide.Player)
        {
            var board = new[]
            {
                Place(Unit("haraald", 100, 10), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("enemy", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0)
            };
            var cells = new[] { new TerrainCell(side, BoardRow.Front, 0, kind) };
            return CombatSimulator.Run(new CombatSetup(board, Seed, Rules(75), null, cells));
        }

        [TestCase(CombatSide.Player)]
        [TestCase(CombatSide.Enemy)]
        public void AltarBoostsDirectHits(CombatSide side)
        {
            var hit = Fight(TerrainKind.Altar, side).Events.First(e => e.Type == CombatEventType.Damage && e.Actor == (int)side);
            Assert.AreEqual(12, hit.Amount);
        }

        [Test]
        public void ThornsCostTwoHealthPerAction()
        {
            var events = Fight(TerrainKind.Thorns).Events;
            var hits = events.Where(e => e.Type == CombatEventType.Damage && e.Actor == -1).ToArray();
            Assert.AreEqual(3, hits.Length);
            Assert.IsTrue(hits.All(e => e.Amount == 2 && e.Target == 0));
        }

        [Test]
        public void MistNegatesOnlyFirstHit()
        {
            var events = Fight(TerrainKind.Mist).Events;
            Assert.AreEqual(1, events.Count(e => e.Type == CombatEventType.EffectNegated));
            Assert.AreEqual(40, events.First(e => e.Type == CombatEventType.Damage && e.Target == 0).Time);
        }

        [Test]
        public void SpringRegeneratesTwoEachTurn()
        {
            Assert.AreEqual(3, Fight(TerrainKind.Spring).Events.Count(e => e.Type == CombatEventType.EffectTick &&
                e.Effect == EffectKind.Regeneration && e.Value2 == 2));
        }

        [Test]
        public void FrostReschedulesFirstAction()
        {
            Assert.AreEqual(32, Fight(TerrainKind.Frost).Events.First(e => e.Type == CombatEventType.TurnStarted && e.Actor == 0).Time);
        }

        [Test]
        public void EmbersBurnAfterHits()
        {
            var events = Fight(TerrainKind.Embers).Events;
            Assert.AreEqual(20, events.First(e => e.Type == CombatEventType.EffectApplied && e.Effect == EffectKind.Burn).Time);
            Assert.AreEqual(3, events.Count(e => e.Type == CombatEventType.EffectTick && e.Effect == EffectKind.Burn && e.Value2 == -1));
        }

        [Test]
        public void RuneActivatesOrderWithOneMember()
        {
            Assert.IsFalse(Fight(TerrainKind.Altar).PlayerTriggers.Releve);
            Assert.IsTrue(Fight(TerrainKind.Rune).PlayerTriggers.Releve);
            var member = Unit("haraald", 100, 10);
            Assert.AreEqual(2, RunEngine.SynergyTiers(new[] { member }, new[] { member }).earth);
        }
    }
}
