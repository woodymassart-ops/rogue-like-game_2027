using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class PrototypePresentationTests
    {
        [Test]
        public void ManorReplaysMatchAllSevenReferenceFights()
        {
            var assets = new System.Collections.Generic.List<UnityEngine.ScriptableObject>();
            try
            {
                var database = PrototypeGenerator.GenerateInMemory(assets);
                var fingerprints = new[] { "C1EF557125E6A6EE", "6413614C9CFF5822", "2178CF1C1653CB1C",
                    "CA706530D3E83C66", "E2F57F76E88F4301", "47B2EC7E194EE14B", "5F70F8713876F2C2" };
                for (int round = 1; round <= fingerprints.Length; round++)
                {
                    var players = BalanceTeam.Manor(round).Build(database).Where(p => p.Side == CombatSide.Player);
                    var enemies = PrototypeManor.Enemies(database, round).Select(e => e.Placement);
                    var result = CombatSimulator.Run(new CombatSetup(players.Concat(enemies), 22UL, database.Settings.ToDefinition()));
                    Assert.That(result.Fingerprint.ToString("X16"), Is.EqualTo(fingerprints[round - 1]));
                    var replay = new CombatReplay(result);
                    while (replay.Step()) { }
                    Assert.That(replay.Pieces.Count(), Is.EqualTo(result.Units.Count));
                    foreach (var piece in replay.Pieces)
                    {
                        Assert.That(piece.Health, Is.EqualTo(result.Units[piece.Id].FinalHealth));
                        Assert.That(piece.Dead, Is.EqualTo(!result.Units[piece.Id].IsAlive));
                    }
                }
                var solo = new SoloRun(PrototypeManor.CreateEngine(database), 17, r => PrototypeManor.Enemies(database, r));
                while (solo.State.Phase == RunPhase.Preparation)
                {
                    Assert.That(solo.Send(Command.Ready(0, solo.State.Round)).Success);
                    Assert.That(solo.Finish().Success);
                }
                Assert.That(solo.State.Phase, Is.EqualTo(RunPhase.Lost));
                Assert.That(solo.State.Veil, Is.Zero);
            }
            finally
            {
                foreach (var asset in assets) UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void InitiativeUsesOnlyFutureTurnsAndMarksUltimates()
        {
            CombatEvent Event(CombatEventType type, int actor, int slot = 0) =>
                new CombatEvent(type, 1, 24, actor, -1, slot, 0, 0, 0);
            var log = new[] { Event(CombatEventType.TurnStarted, 3), Event(CombatEventType.TurnStarted, 2),
                Event(CombatEventType.SkillUsed, 2, (int)SkillSlot.Ultimate), Event(CombatEventType.Damage, 2),
                Event(CombatEventType.TurnStarted, 0) };
            var next = CombatReplay.Upcoming(log, 1).ToArray();
            Assert.That(next.Select(t => t.actor), Is.EqualTo(new[] { 2, 0 }));
            Assert.That(next[0].slot, Is.EqualTo(SkillSlot.Ultimate));
            Assert.That(CombatReplay.Upcoming(log, 1, 1).Count(), Is.EqualTo(1));
        }

        [Test]
        public void OfferIsLocalized()
        {
            Assert.That(PrototypeText.Initials("Crocs-de-Suie"), Is.EqualTo("CD"));
            Assert.That(PrototypeText.Offer(Race.Dwarf, Element.Earth, 1), Is.EqualTo("Nain · Terre\nCommune"));
        }

        private static UnitDefinition Unit(string id, int hp = 10) =>
            new UnitDefinition(id, id, Race.None, Element.Earth, hp, 10, 5);

        [Test]
        public void SelectionSwapsAndSurfacesEngineErrors()
        {
            var run = new SoloRun(new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) }, Unit("auron")), 17, null);
            Assert.That(run.Send(Command.Sell(0, 1, 1)).Error, Is.EqualTo("Vente impossible."));
            Assert.That(run.Send(Command.Buy(0, 1, 0, "a")).Success);
            int id = run.Player.Units.Last().InstanceId;
            Assert.That(run.Send(Command.Move(0, 1, id, 1)).Success);
            Assert.That(run.Send(Command.Move(0, 1, id, 0)).Success);
            Assert.That(run.Player.Units.First().Column, Is.EqualTo(1));
        }

        [Test]
        public void SevenWinsReplayAndSkipResolveIdenticallyWithEliteReward()
        {
            SoloRun NewRun() => new SoloRun(new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) }, Unit("auron", 100)),
                17, _ => new[] { new RunEnemy(new UnitPlacement(Unit("e", 1), CombatSide.Enemy, BoardRow.Front, 0), 1) });
            var watched = NewRun();
            var skipped = NewRun();
            for (int round = 1; round <= 7; round++)
            {
                foreach (var run in new[] { watched, skipped })
                {
                    if (round == 7) Assert.That(run.Send(Command.ChooseRelic(0, round, Relic.ControlSeal)).Success);
                    Assert.That(run.Send(Command.Ready(0, round)).Success);
                    if (run == watched)
                    {
                        var replay = new CombatReplay(run.Combat);
                        while (replay.Step()) { }
                        foreach (var p in replay.Pieces)
                            Assert.That(p.Health, Is.EqualTo(run.Combat.Units[p.Id].FinalHealth));
                    }
                    int before = run.Player.Lueurs;
                    Assert.That(run.Finish().Success);
                    Assert.That(run.Income, Is.EqualTo(run.Player.Lueurs - before));
                    Assert.That(run.Finish().Success, Is.False);
                }
                Assert.That(skipped.Combat.Fingerprint, Is.EqualTo(watched.Combat.Fingerprint));
            }
            Assert.That(watched.State.Phase, Is.EqualTo(RunPhase.Won));
        }
    }
}
