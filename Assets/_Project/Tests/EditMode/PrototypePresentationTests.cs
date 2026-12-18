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
                // #195 · Les apparitions et les pas hexagonaux entrent dans le journal.
                var fingerprints = new[] { "1E0ABBF29DAC6A47", "73D21B817FE4E291", "37B8355F2EFC6602",
                    "8A1C21400BBE5DCD", "EDC619FB9409D004", "97245FCA70629400", "58C0BCA37D4A8DAB" };
                var actual = new string[fingerprints.Length];
                for (int round = 1; round <= fingerprints.Length; round++)
                {
                    var players = BalanceTeam.Manor(round).Build(database).Where(p => p.Side == CombatSide.Player);
                    var enemies = PrototypeManor.Enemies(database, round).Select(e => e.Placement);
                    var result = CombatSimulator.Run(new CombatSetup(players.Concat(enemies), 22UL, database.Settings.ToDefinition()));
                    actual[round - 1] = result.Fingerprint.ToString("X16");
                    foreach (int speed in new[] { 1, 2, 4 })
                    {
                        var live = new CombatReplay(result);
                        float before = live.SequentialSeconds();
                        live.Calibrate(before);
                        double elapsed = -PresentationMath.Opening;
                        int cursor = 0, frames = 0;
                        while (live.NextEventTime != long.MaxValue && frames++ < 60000)
                        {
                            elapsed += speed / 60.0;
                            double now = live.InstantAt(elapsed);
                            live.AdvanceTo(now, first =>
                            {
                                Assert.That(first, Is.EqualTo(cursor));
                                while (cursor < live.Cursor)
                                    Assert.That(result.Events[cursor++].Time, Is.LessThanOrEqualTo(now));
                            });
                            Assert.That((double)live.NextEventTime, Is.GreaterThan(now));
                        }
                        Assert.That(cursor, Is.EqualTo(result.Events.Count));
                        double seconds = frames * speed / 60.0 + PresentationMath.Settle + PresentationMath.Return;
                        Assert.That(seconds / before, Is.InRange(.7, 1.15));
                        foreach (var p in live.Pieces)
                        {
                            Assert.That(p.Health, Is.EqualTo(result.Units[p.Id].FinalHealth));
                            Assert.That(p.Dead, Is.EqualTo(!result.Units[p.Id].IsAlive));
                        }
                        Assert.That(result.Fingerprint.ToString("X16"), Is.EqualTo(fingerprints[round - 1]));
                    }
                    var replay = new CombatReplay(result);
                    while (replay.Step())
                    {
                        Assert.That(replay.Headline, Is.Not.Null.And.Not.Empty);
                        StringAssert.DoesNotContain("   /   ", replay.Headline);
                        StringAssert.DoesNotContain(UiText.T("ui.combat.tick", replay.Time), replay.Headline);
                        if (!replay.Message.Contains("   /   ")) continue;
                        Assert.That(replay.JournalMessage, Is.EqualTo(replay.AwakeningName == null
                            ? replay.Message : replay.Message.Replace("   /   ", "\n")));
                    }
                    Assert.That(replay.Pieces.Count(), Is.EqualTo(result.Units.Count));
                    foreach (var piece in replay.Pieces)
                    {
                        Assert.That(piece.Health, Is.EqualTo(result.Units[piece.Id].FinalHealth));
                        Assert.That(piece.Dead, Is.EqualTo(!result.Units[piece.Id].IsAlive));
                    }
                }
                // Toutes les empreintes d'un coup, pour mettre à jour la liste en une passe après un réglage.
                Assert.That(string.Join(", ", actual), Is.EqualTo(string.Join(", ", fingerprints)), "Empreintes : " + string.Join(" ", actual));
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
        public void MovementAndOverlapRespectReducedMotionAndTransitLimits()
        {
            Assert.That(PresentationMath.WalkLift(.1f, false), Is.InRange(3f, 4f));
            Assert.That(PresentationMath.WalkLift(.1f, true), Is.Zero);
            Assert.That(PresentationMath.Knockback(0, 7, false), Is.EqualTo(16));
            Assert.That(PresentationMath.Knockback(.22f, 7, false), Is.Zero);
            Assert.That(PresentationMath.Knockback(0, 7, true), Is.Zero);
            Assert.IsFalse(PresentationMath.ExcessOverlap(.25f, 1));
            Assert.IsFalse(PresentationMath.ExcessOverlap(.26f, .3f));
            Assert.IsTrue(PresentationMath.ExcessOverlap(.26f, .31f));
        }

        [Test]
        public void AnimatedFrontLineAttacksStillLunge()
        {
            var assets = new System.Collections.Generic.List<UnityEngine.ScriptableObject>();
            try
            {
                PrototypeGenerator.GenerateInMemory(assets);
                var units = assets.OfType<UnitData>().ToArray();
                Assert.That(units.Select(unit => unit.Id), Does.Contain("auron").And.Contain("thierry"));
                foreach (var data in units)
                {
                    var unit = data.ToDefinition();
                    bool melee = data.RecommendedRow == BoardRow.Front;
                    Assert.AreEqual(melee, StrikeStyle.IsMeleeFighter(unit), unit.Id);
                    Assert.AreEqual(melee, StrikeStyle.Of(unit, SkillSlot.Offensive, true) == StrikeKind.Melee, unit.Id);
                }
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
        public void CombatOrderSeparatesSkippedTurnsAndReactionsFromScheduledSkills()
        {
            CombatEvent Turn(int actor) => new CombatEvent(CombatEventType.TurnStarted, 1, 24, actor, -1, 0, 0, 0, 0);
            CombatEvent Cast(int actor, SkillSlot slot) =>
                new CombatEvent(CombatEventType.SkillUsed, 1, 24, actor, -1, (int)slot, 0, 0, 0);
            var log = new[]
            {
                Turn(0), Cast(0, SkillSlot.OnDeath),
                Turn(1), Cast(2, SkillSlot.Defensive), Cast(1, SkillSlot.Periodic),
                Turn(2), Cast(2, SkillSlot.Ultimate), Turn(1), Cast(1, SkillSlot.Offensive)
            };
            var turns = Preparation.Queue(log, 0, 3).ToArray();
            Assert.That(turns.Select(t => t.distance), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(turns.Select(t => t.slot), Is.EqualTo(new SkillSlot?[] { null, SkillSlot.Periodic, SkillSlot.Ultimate }));
            Assert.That(Preparation.Queue(log, 0, 6).Last().slot, Is.EqualTo(SkillSlot.Offensive));
        }

        [Test]
        public void OfferIsLocalized()
        {
            Assert.That(PrototypeText.Initials("Crocs-de-Suie"), Is.EqualTo("CD"));
            Assert.That(PrototypeText.Offer(Race.Dwarf, Element.Earth, 1), Is.EqualTo("Nain · Terre\nCommune"));
        }

        private static UnitDefinition Unit(string id, int hp = 10) =>
            new UnitDefinition(id, id, Race.None, Element.Earth, hp, 10, 5);

        [TestCase(false)]
        [TestCase(true)]
        public void ContinueRestoresPurchaseAndReplayWithoutResolvingTwice(bool inCombat)
        {
            SoloRun NewRun(ulong seed) => new SoloRun(
                new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) }, Unit("auron", 100)),
                seed, _ => new[] { new RunEnemy(new UnitPlacement(Unit("e", 1), CombatSide.Enemy, BoardRow.Front, 0), 1) });
            var original = NewRun(17);
            Assert.That(original.Send(Command.Buy(0, 1, 0, "a")).Success);
            int cursor = 0;
            if (inCombat)
            {
                Assert.That(original.Send(Command.Ready(0, 1)).Success);
                var replay = new CombatReplay(original.Combat);
                Assert.That(replay.Step());
                cursor = replay.Cursor;
            }

            var resumed = NewRun(99);
            Assert.That(resumed.TryLoad(original.Save(cursor, Lesson.Place), out int restored));
            Assert.That(resumed.SavedLesson, Is.EqualTo(Lesson.Place));
            Assert.That(restored, Is.EqualTo(cursor));
            Assert.That(resumed.State.Seed, Is.EqualTo(original.State.Seed));
            Assert.That(resumed.Player.Lueurs, Is.EqualTo(original.Player.Lueurs));
            Assert.That(resumed.Player.Units.Select(u => u.Id), Is.EqualTo(original.Player.Units.Select(u => u.Id)));
            Assert.That(resumed.State.Phase, Is.EqualTo(original.State.Phase));
            if (!inCombat)
            {
                Assert.That(resumed.Combat, Is.Null);
                Assert.That(resumed.Send(Command.Ready(0, 1)).Success);
                Assert.That(original.Send(Command.Ready(0, 1)).Success);
            }
            Assert.That(resumed.Combat.Outcome, Is.EqualTo(original.Combat.Outcome));
            Assert.That(resumed.Combat.Fingerprint, Is.EqualTo(original.Combat.Fingerprint));
            Assert.That(resumed.Finish().Success);
            Assert.That(original.Finish().Success);
            Assert.That(resumed.State.Round, Is.EqualTo(original.State.Round));
            Assert.That(resumed.Player.Offers, Is.EqualTo(original.Player.Offers));
            Assert.That(resumed.Player.Lueurs, Is.EqualTo(original.Player.Lueurs));
            Assert.That(resumed.Finish().Success, Is.False);
        }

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
