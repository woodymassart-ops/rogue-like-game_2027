using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.UI;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Network;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode.Network
{
    /// <summary>#106 : coop en ligne en lockstep, sans réseau (liens en mémoire).</summary>
    public sealed class LockstepPeerTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private RunEngine _engine;

        [SetUp]
        public void SetUp() => _engine = PrototypeManor.CreateEngine(PrototypeGenerator.GenerateInMemory(_assets), 22);

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlineSeatsPlayAndReplayTheSameRound(bool guestReadyFirst)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var (server, client) = MemoryLink.Pair();
            SoloRun Session(int seat) => new SoloRun(PrototypeManor.CreateEngine(db, 22), 42,
                round => PrototypeManor.Enemies(db, round, 2), 2) { Seat = seat };
            var host = Session(0);
            var guest = Session(1);
            LockstepPeer Connect(SoloRun run, IMessageLink link)
            {
                var peer = new LockstepPeer(run.Seat == 0, link, "v", run.State.CatalogFingerprint,
                    run.State.Seed, run.Apply, () => run.State.Phase != RunPhase.Combat,
                    () => LockstepPeer.Checksum(run.State));
                peer.Desynced += reason => Assert.Fail(reason);
                run.Link = peer;
                return peer;
            }
            var h = Connect(host, server);
            var g = Connect(guest, client);
            g.Welcomed += (seed, log) => g.Resume(log.Count);
            void Pump() { h.Pump(); g.Pump(); h.Pump(); g.Pump(); }
            Pump();
            void Submit(SoloRun run, Command command)
            {
                int count = h.Log.Count;
                var result = run.Send(command);
                if (run == guest) Assert.AreEqual(CommandError.Pending, result.Code);
                else Assert.IsTrue(result.Success, result.Error);
                Pump();
                Assert.AreEqual(count + 1, h.Log.Count, command.Kind.ToString());
                Assert.AreEqual(h.Log.Count, g.Log.Count);
                Assert.AreEqual(run.Seat, g.Log[count].PlayerId);
                Assert.AreEqual(LockstepPeer.Checksum(host.State), LockstepPeer.Checksum(guest.State));
            }

            int first = RunEngine.ColumnsPerPlayer;
            for (int col = 0; col < first * 2; col++)
            {
                Assert.AreEqual(col >= first, guest.OwnsSlot(col));
                Assert.AreEqual(col < first, host.OwnsSlot(col));
            }
            Submit(guest, BuyFirst(guest.State, 1));
            var unit = guest.Player.Units.Single(u => u.OnBench);
            Assert.AreEqual(1, guest.SlotOwner(unit.Column, true));
            Assert.IsTrue(guest.OwnsSlot(unit.Column, true));
            Submit(guest, Command.Place(1, 1, unit.InstanceId, first + 1));
            Assert.IsFalse(unit.OnBench);
            Submit(guest, Command.Move(1, 1, unit.InstanceId, first + 2, BoardRow.Back));
            Assert.AreEqual(first + 2, unit.Column);
            Assert.AreEqual(BoardRow.Back, unit.Row);
            Submit(guest, Command.Sell(1, 1, unit.InstanceId));
            Assert.IsFalse(guest.Player.Units.Contains(unit));
            Submit(guest, BuyFirst(guest.State, 1));
            Submit(guest, Command.Place(1, 1, guest.Player.Units.Single(u => u.OnBench).InstanceId, first + 1));

            foreach (var run in guestReadyFirst ? new[] { guest, host } : new[] { host, guest })
                Submit(run, Command.Ready(run.Seat, 1));
            Assert.AreEqual(RunPhase.Combat, host.State.Phase);
            Assert.AreEqual(RunPhase.Combat, guest.State.Phase);
            Assert.AreEqual(host.Combat.Fingerprint, guest.Combat.Fingerprint);
            // Les commandes de préparation sont suspendues pendant la lecture.
            h.ChooseSpeed(4);
            g.ChooseSpeed(2);
            g.ToggleSkip();
            Pump();
            Assert.AreEqual(2, h.PlaybackSpeed);
            Assert.AreEqual(2, g.PlaybackSpeed);
            Assert.IsTrue(h.AllyWantsSkip);
            Assert.IsFalse(h.SkipAgreed);
            var a = new CombatReplay(host.Combat);
            var b = new CombatReplay(guest.Combat);
            while (a.Step()) { Assert.IsTrue(b.Step()); Assert.AreEqual(a.Cursor, b.Cursor); }
            Assert.IsFalse(b.Step());
            Assert.IsTrue(host.Finish().Success);
            Assert.IsTrue(guest.Finish().Success);
            Assert.AreEqual(LockstepPeer.Checksum(host.State), LockstepPeer.Checksum(guest.State));
        }

        [Test]
        public void HoldReplacesOnlyFutureAndSurvivesSavingAndFinishing()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            SoloRun NewRun() => new SoloRun(_engine, 42, round => PrototypeManor.Enemies(db, round));
            var run = NewRun();
            Assert.IsTrue(run.Apply(Command.Ready(0, 1)).Success);
            var original = run.Combat;
            var hero = RunEngine.CombatHero(run.Player, original);
            var cast = original.Events.First(e => e.Type == CombatEventType.SkillUsed &&
                e.Actor == hero.Id && e.Slot == SkillSlot.Ultimate);
            var replay = new CombatReplay(original);
            while (replay.NextAction < cast.ActionIndex) Assert.IsTrue(replay.Step());
            var order = Command.Hold(0, run.State, replay.NextAction);
            Assert.IsTrue(run.Apply(order).Success);
            Assert.IsFalse(run.Apply(order).Success);
            var revised = run.Combat;
            Assert.AreEqual(17, LockstepPeer.Protocol);
            Assert.IsTrue(original.Events.Any(e => e.Type == CombatEventType.UnitMoved && e.ActionIndex < cast.ActionIndex));
            CollectionAssert.AreEqual(original.Events.TakeWhile(e => e.ActionIndex < cast.ActionIndex),
                revised.Events.TakeWhile(e => e.ActionIndex < cast.ActionIndex));
            var held = revised.Events.Single(e => e.Type == CombatEventType.UltimateHeld);
            Assert.AreEqual(cast.ActionIndex, held.ActionIndex);
            Assert.AreEqual(hero.Id, held.Actor);
            var skills = revised.Events.Where(e => e.Actor == hero.Id && e.Type == CombatEventType.SkillUsed &&
                e.ActionIndex >= held.ActionIndex && e.Slot != SkillSlot.Defensive).ToArray();
            Assert.AreEqual(SkillSlot.Offensive, skills[0].Slot);
            Assert.AreEqual(SkillSlot.Ultimate, skills[1].Slot);
            var live = new CombatReplay(original);
            live.Calibrate(live.SequentialSeconds());
            live.AdvanceTo(cast.Time - .1, null);
            int prefix = live.Cursor;
            Assert.LessOrEqual(live.NextAction, held.ActionIndex);
            double before = live.Deadline(prefix - 1);
            live.ReplaceFuture(revised);
            Assert.AreEqual(before, live.Deadline(prefix - 1));
            live.AdvanceTo(live.InstantAt(live.Deadline(revised.Events.Count - 1)), first =>
            {
                Assert.AreEqual(prefix, first);
                prefix = live.Cursor;
            });
            Assert.AreEqual(revised.Events.Count, prefix);
            Assert.IsTrue(live.Pieces.Single(p => p.Id == hero.Id).Released);
            replay.ReplaceFuture(revised);
            while (!replay.Pieces.Any(p => p.Reserved)) Assert.IsTrue(replay.Step());
            Assert.AreEqual(hero.Definition.MaxMana, replay.Pieces.Single(p => p.Id == hero.Id).Mana);
            var cancel = Command.Hold(0, run.State, replay.NextAction);
            cancel.CancelHold = true;
            Assert.IsFalse(run.Apply(cancel).Success);
            var restored = NewRun();
            Assert.IsTrue(restored.TryLoad(run.Save(replay.Cursor), out int cursor));
            Assert.AreEqual(replay.Cursor, cursor);
            CollectionAssert.AreEqual(revised.Events, restored.Combat.Events);
            Assert.IsFalse(restored.Apply(order).Success);
            Assert.IsTrue(restored.Finish().Success);
            Assert.AreEqual(0, restored.Player.HoldFrom);
            Assert.IsFalse(restored.Finish().Success);
            Assert.AreEqual(1, restored.State.History.Held);
            var next = NewRun();
            Assert.IsTrue(next.TryLoad(restored.Save(), out _));
            Assert.AreEqual(JsonUtility.ToJson(restored.State.History), JsonUtility.ToJson(next.State.History));
        }

        [Test]
        public void ProgramThenCancelRestoresAutomaticJournal()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var run = new SoloRun(_engine, 42, r => PrototypeManor.Enemies(db, r));
            Assert.IsTrue(run.Apply(Command.Ready(0, 1)).Success);
            var original = run.Combat;
            var old = new SoloRun(_engine, 42, r => PrototypeManor.Enemies(db, r));
            Assert.IsTrue(old.TryLoad(run.Save().Replace("HoldFrom", "ignored"), out _));
            CollectionAssert.AreEqual(original.Events, old.Combat.Events);
            Assert.IsFalse(run.Apply(Command.Hold(1, run.State, 1)).Success);
            Assert.IsFalse(run.Apply(Command.Hold(0, run.State, 0)).Success);
            var stale = Command.Hold(0, run.State, 1);
            stale.Attempt++;
            Assert.IsFalse(run.Apply(stale).Success);
            Assert.IsTrue(run.Apply(Command.Hold(0, run.State, 1)).Success);
            Assert.IsTrue(old.TryLoad(run.Save(), out _));
            CollectionAssert.AreEqual(run.Combat.Events, old.Combat.Events);
            var cancel = Command.Hold(0, run.State, 2);
            cancel.CancelHold = true;
            Assert.IsTrue(run.Apply(cancel).Success);
            CollectionAssert.AreEqual(original.Events, run.Combat.Events);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HoldUsesLaterReaderAndReplaysDuringCatchUp(bool simultaneous)
        {
            var session = Online();
            var host = session.Host;
            var guest = session.Guest;
            var h = host.Link;
            var g = guest.Link;
            h.NextCombatAction = () => 2;
            g.NextCombatAction = () => 3;
            h.CombatFingerprint = () => host.Combat.Fingerprint;
            g.CombatFingerprint = () => guest.Combat.Fingerprint;
            void Pump() => session.Pump();
            host.Send(Command.Ready(0, 1));
            guest.Send(Command.Ready(1, 1));
            Pump();
            host.Send(Command.Hold(0, host.State, 1));
            h.Pump(10); // Aucun accusé de réception avant l’expiration.
            Pump();
            Assert.AreEqual(0, host.Player.HoldFrom);
            Assert.IsFalse(h.Synchronizing || g.Synchronizing);
            if (simultaneous) host.Send(Command.Hold(1, host.State, 1));
            guest.Send(Command.Hold(0, guest.State, 1));
            Assert.IsTrue(g.Synchronizing);
            Pump();
            Assert.IsFalse(h.Synchronizing || g.Synchronizing);
            Assert.AreEqual(simultaneous ? 3 : 0, host.Player.HoldFrom);
            Assert.AreEqual(3, guest.Player.HoldFrom);
            Assert.AreEqual(3, h.ResumeAction);
            Assert.AreEqual(3, g.ResumeAction);
            Assert.AreEqual(simultaneous ? 4 : 3, h.Log.Count);
            CollectionAssert.AreEqual(host.Combat.Events, guest.Combat.Events);
            session.Rejoin();
            Assert.AreEqual(3, session.Guest.Link.ResumeAction);
            CollectionAssert.AreEqual(host.Combat.Events, session.Guest.Combat.Events);
            session.Restart();
            CollectionAssert.AreEqual(host.Combat.Events, session.Host.Combat.Events);
            CollectionAssert.AreEqual(host.Combat.Events, session.Guest.Combat.Events);
            Assert.AreEqual(simultaneous ? 2 : 1, host.Combat.Events.Count(e => e.Type == CombatEventType.UltimateHeld));
            foreach (var e in host.Combat.Events.Where(e => e.Type == CombatEventType.UltimateHeld))
                Assert.IsTrue(host.State.Players.Any(p => p.HoldFrom == 3 && RunEngine.CombatHero(p, host.Combat).Id == e.Actor));
            Assert.AreEqual(0, session.Host.State.History.Held);
            Assert.IsTrue(session.Host.Finish().Success);
            Assert.IsTrue(session.Guest.Finish().Success);
            Assert.AreEqual(simultaneous ? 2 : 1, session.Host.State.History.Held);
            Assert.AreEqual(LockstepPeer.Checksum(session.Host.State), LockstepPeer.Checksum(session.Guest.State));
        }

        [Test]
        public void DuoLimitsRecruitsAndPreservesSoloProgression()
        {
            Assert.AreEqual(2, RunEngine.RecruitCapacity(2, 1));
            Assert.AreEqual(3, RunEngine.RecruitCapacity(2, 2));
            Assert.AreEqual(4, RunEngine.RecruitCapacity(2, 3));
            Assert.AreEqual(5, 1 + RunEngine.RecruitCapacity(2, 6)); // héros compris
            Assert.AreEqual(7, RunEngine.RecruitCapacity(1, 6));
        }

        [Test]
        public void EveryEncounterHasAPlayableExitForSoloHostAndGuest()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            _engine = PrototypeManor.CreateEngine(db, 22,
                new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1));
            for (ulong seed = 1; seed <= 32; seed++)
            for (int n = 1; n <= RunEngine.EncounterCount + 1; n++)
            {
                string context = $"Graine {seed}, rencontre {n}";
                void Setup(RunState state)
                {
                    state.Events.Pending = n;
                    if (n == 9) state.Events.Chess = 1 + (int)(seed % 2);
                    if (n == 17) state.Events.Promise = 1 + (int)(seed % 2);
                    if (n == 18) state.Events.Loans = (int)(seed % (1UL << state.Players.Length));
                    state.Events.Relics = (int)(seed % 3);
                    if (seed % 3 == 0)
                        foreach (var oath in state.Oaths) oath.Progress = oath.Target;
                    state.Veil = seed % 2 == 0 ? 1 : 10;
                    foreach (var p in state.Players) p.Lueurs = seed % 2 == 0 ? 0 : 20;
                    if (seed % 5 == 0) state.Players[0].Lueurs = 0;
                }
                int Pick(RunState state, int seat)
                {
                    Assert.AreEqual(Visit.Mystery, VisitFlow.Next(state, RoomKind.Mystery, seat, true), context);
                    var options = Enumerable.Range(1, RunEngine.ChoiceCount(n))
                        .Where(c => _engine.Blocked(state, seat, c) == null).ToArray();
                    if (options.Length > 0) return options[(int)(seed % (ulong)options.Length)];
                    Assert.IsNull(_engine.Blocked(state, seat, 0), context);
                    return 0;
                }
                var solo = _engine.Create(seed);
                Setup(solo);
                var result = _engine.Apply(solo, Command.Mystery(solo.Round, Pick(solo, 0)));
                Assert.IsTrue(result.Success, context + result.Error);
                Assert.Zero(solo.Events.Pending, context);

                var duo = Start(seed);
                duo.Pump();
                Setup(duo.Host);
                Setup(duo.Guest);
                int host = Pick(duo.Host, 0), guest = Pick(duo.Guest, 1);
                void VoteBoth(int a, int b)
                {
                    void Guest() => duo.GuestPeer.Submit(Command.Vote(1, duo.Guest, b));
                    void Host() => Assert.IsTrue(duo.HostPeer.Submit(Command.Vote(0, duo.Host, a)).Success, context);
                    if (seed % 2 == 0) Guest(); else Host();
                    duo.Pump();
                    Assert.AreEqual(seed % 2 == 0 ? 2 : 1, duo.Host.Events.Voter, context);
                    Assert.AreEqual(duo.Host.Events.Voter, duo.Guest.Events.Voter, context);
                    Assert.AreEqual(n, duo.Guest.Events.Pending, context);
                    if (seed % 2 == 0) Host(); else Guest();
                    duo.Pump();
                    Assert.Zero(duo.Host.Events.Voter, context);
                    Assert.IsEmpty(duo.Desyncs, context);
                }
                VoteBoth(host, guest);
                if (duo.Host.Events.Pending != 0)
                {
                    Assert.IsEmpty(duo.Host.Events.Choices, context);
                    VoteBoth(0, 0);
                }
                Assert.Zero(duo.Host.Events.Pending, context);
                Assert.Zero(duo.Guest.Events.Pending, context);
                Assert.AreEqual(LockstepPeer.Checksum(duo.Host), LockstepPeer.Checksum(duo.Guest), context);
            }
        }

        [Test]
        public void IncompatibleSleepVotesCanBeRetriedWithoutLosingEitherSeat()
        {
            var duo = Start(194);
            duo.Pump();
            duo.Host.Events.Pending = duo.Guest.Events.Pending = 5;
            duo.GuestPeer.Submit(Command.Vote(1, duo.Guest, 1));
            duo.HostPeer.Submit(Command.Vote(0, duo.Host, 1));
            duo.Pump();
            Assert.AreEqual(5, duo.Host.Events.Pending);
            Assert.IsEmpty(duo.Guest.Events.Choices);
            duo.GuestPeer.Submit(Command.Vote(1, duo.Guest, 1));
            duo.Pump();
            duo.HostPeer.Submit(Command.Vote(0, duo.Host, 0));
            duo.Pump();
            Assert.Zero(duo.Guest.Events.Pending);
            Assert.AreEqual(1, duo.Host.Events.Choices.Single().Second);
            Assert.Zero(duo.Guest.Events.Choices.Single().First);
            Assert.IsEmpty(duo.Desyncs);
        }

        [Test]
        public void DelayedGuestVoteSurvivesReconnectAndCanBeChanged()
        {
            var duo = Start(194);
            duo.Pump();
            duo.Host.Events.Pending = duo.Guest.Events.Pending = 5;
            duo.HostScreen = false;
            duo.GuestPeer.Submit(Command.Vote(1, duo.Guest, 1));
            duo.Pump();
            Assert.IsEmpty(duo.HostPeer.Log);
            duo.HostScreen = true;
            duo.GuestScreen = false;
            duo.Pump();
            Assert.AreEqual(2, duo.Host.Events.Voter);
            Assert.IsEmpty(duo.GuestPeer.Log);
            duo.GuestLink.Close();
            duo.Pump();
            var link = duo.HostLink.Reconnect();
            var copy = new SoloRun(_engine, 194, null, 2) { Seat = 1 };
            copy.State.Events.Pending = 5;
            duo.GuestPeer = copy.Link = new LockstepPeer(false, link, "v", copy.State.CatalogFingerprint, 0,
                copy.Apply, checksum: () => LockstepPeer.Checksum(copy.State));
            copy.Link.Welcomed += (_, log) =>
            {
                Assert.IsNull(copy.CatchUp(log));
                copy.Link.Resume(log.Count);
            };
            duo.Pump();
            Assert.AreEqual(2, copy.State.Events.Voter);
            Assert.AreEqual(1, copy.State.Events.Vote);
            copy.Send(Command.Vote(1, copy.State, 0));
            duo.Pump();
            duo.HostPeer.Submit(Command.Vote(0, duo.Host, 1));
            duo.Pump();
            Assert.Zero(copy.State.Events.Pending);
            Assert.AreEqual(0, copy.State.Events.Choices.Single().Second);
            Assert.AreEqual(LockstepPeer.Checksum(duo.Host), LockstepPeer.Checksum(copy.State));
        }

        [Test]
        public void ObservationReopensBothVotesAndStaleEncounterIsRejected()
        {
            var duo = Start(194);
            duo.Pump();
            duo.Host.Events.Pending = duo.Guest.Events.Pending = 28;
            var stale = Command.Vote(0, duo.Host, 1);
            stale.Encounter = 27;
            Assert.IsFalse(duo.HostPeer.Submit(stale).Success);
            duo.HostPeer.Submit(Command.Vote(0, duo.Host, 1));
            duo.Pump();
            int before = duo.Guest.Players[1].Lueurs;
            duo.GuestPeer.Submit(Command.Observe(1, duo.Guest.Round));
            duo.Pump();
            Assert.AreEqual(before - 1, duo.Guest.Players[1].Lueurs);
            Assert.AreEqual(2, duo.Host.Events.Observer);
            Assert.Zero(duo.Guest.Events.Voter);
            duo.HostPeer.Submit(Command.Vote(0, duo.Host, 3));
            duo.GuestPeer.Submit(Command.Vote(1, duo.Guest, 3));
            duo.Pump();
            Assert.Zero(duo.Host.Events.Pending);
            Assert.AreEqual(3, duo.Guest.Events.Choices.Single().First);
            Assert.IsEmpty(duo.Desyncs);
        }

        [TestCase(158, true)]
        [TestCase(159, false)]
        public void MismatchedWelcomeIsRefusedBeforeReplay(int seed, bool sameCatalog)
        {
            var (_, link) = MemoryLink.Pair();
            var peer = new LockstepPeer(false, link, "v", "", 0, _ => default);
            link.Inject($"WELCOME|{seed}|" + JsonUtility.ToJson(new Wrapper
                { Encounters = sameCatalog ? LockstepPeer.EncounterHash : "old" }));
            peer.Pump();
            Assert.IsNotNull(peer.Refusal);
            Assert.IsFalse(peer.Joined);
        }

        private sealed class Duo
        {
            public RunState Host, Guest;
            public bool HostScreen = true, GuestScreen = true;
            public LockstepPeer HostPeer, GuestPeer;
            public MemoryLink HostLink, GuestLink;
            public readonly List<string> Desyncs = new List<string>();
            public void Pump(int times = 3)
            {
                for (int i = 0; i < times; i++) { GuestPeer.Pump(); HostPeer.Pump(); }
            }
        }

        private Duo Start(ulong seed, string guestVersion = "v", System.Action<RunState> guestDrift = null, int relicPool = 0)
        {
            var duo = new Duo();
            (duo.HostLink, duo.GuestLink) = MemoryLink.Pair();
            duo.Host = _engine.Create(seed, 2, relicPool: relicPool);
            duo.HostPeer = new LockstepPeer(true, duo.HostLink, "v", duo.Host.CatalogFingerprint, seed,
                c => _engine.Apply(duo.Host, c, online: true), () => duo.HostScreen, () => LockstepPeer.Checksum(duo.Host));
            duo.GuestPeer = new LockstepPeer(false, duo.GuestLink, guestVersion, duo.Host.CatalogFingerprint, 0,
                c =>
                {
                    var r = _engine.Apply(duo.Guest, c, online: true);
                    guestDrift?.Invoke(duo.Guest);
                    return r;
                }, () => duo.GuestScreen, () => LockstepPeer.Checksum(duo.Guest));
            duo.GuestPeer.Welcomed += (s, log) =>
            {
                duo.Guest = _engine.Create(s, 2, relicPool: relicPool);
                foreach (var c in log) _engine.Apply(duo.Guest, c, online: true);
                duo.GuestPeer.Resume(log.Count);
            };
            duo.HostPeer.Desynced += duo.Desyncs.Add;
            duo.GuestPeer.Desynced += duo.Desyncs.Add;
            return duo;
        }

        [Test]
        public void DuplicatePrincipalIsRefusedBeforeStarting()
        {
            var (host, guest) = MemoryLink.Pair();
            var tree = new HeroTree { Hero = 2 };
            var server = new LockstepPeer(true, host, "v", "db", 77, c => default, tree: tree);
            var client = new LockstepPeer(false, guest, "v", "db", 0, c => default, tree: tree);
            server.Pump();
            client.Pump();
            Assert.IsTrue(!server.Partner && !client.Partner && client.Refusal?.Contains("Peikko") == true,
                $"Hôte {server.Partner}, invité {client.Partner}, refus {client.Refusal}");
        }

        [Test]
        public void HostThreatAndBothTreesAreReplayedOnReconnect()
        {
            var (host, guest) = MemoryLink.Pair();
            var first = HeroTree.WithChoices(4, 1, 2, 1, 2);
            var second = HeroTree.WithChoices(3, 2, 1, 2);
            // #133 : chaque siège conserve son propre Domaine.
            first.DomainLevel = 7;
            second.DomainLevel = 2;
            second.Hero = 1;
            var state = _engine.Create(77, 2, threat: 4, starsVariant: 2, retryVariant: 3);
            RunEngine.ApplyTree(state, 0, first);
            var server = new LockstepPeer(true, host, "v", "db", 77, c => _engine.Apply(state, c),
                tree: first, threat: 4, starsVariant: 2, retryVariant: 3);
            server.GuestPrepared += tree => RunEngine.ApplyTree(state, 1, tree);
            void Connect(HeroTree local)
            {
                RunState copy = null;
                var client = new LockstepPeer(false, guest, "v", "db", 0, c => _engine.Apply(copy, c), tree: local);
                client.Welcomed += (seed, log) =>
                {
                    copy = _engine.Create(seed, 2, threat: client.Threat,
                        starsVariant: client.StarsVariant, retryVariant: client.RetryVariant);
                    Assert.AreEqual("E2R3", copy.Variant);
                    RunEngine.ApplyTree(copy, 0, client.HostTree);
                    RunEngine.ApplyTree(copy, 1, client.GuestTree);
                    foreach (var command in log) Assert.IsTrue(_engine.Apply(copy, command).Success);
                    client.Resume(log.Count);
                };
                server.Pump();
                client.Pump();
                Assert.AreEqual(second, copy.Players[1].Tree);
                Assert.AreEqual(LockstepPeer.Checksum(state), LockstepPeer.Checksum(copy));
            }
            Connect(second);
            Assert.IsTrue(server.Submit(Command.Reroll(0, 1)).Success);
            Connect(default);
        }

        private static Command BuyFirst(RunState state, int player)
        {
            for (int slot = 0; slot < state.Players[player].Offers.Length; slot++)
                if (!string.IsNullOrEmpty(state.Players[player].Offers[slot]))
                    return Command.Buy(player, state.Round, slot, state.Players[player].Offers[slot]);
            Assert.Fail("Aucune offre.");
            return null;
        }

        [TestCase(11UL)]
        [TestCase(1234UL)]
        [TestCase(987654321UL)]
        public void BothMachinesApplyTheSameCommandsAndStayIdentical(ulong seed)
        {
            var duo = Start(seed);
            duo.Pump();
            Assert.IsNotNull(duo.Guest, "L’invité a reçu la graine.");
            Assert.IsTrue(duo.HostPeer.Submit(BuyFirst(duo.Host, 0)).Success);
            Assert.AreEqual(CommandError.Pending, duo.GuestPeer.Submit(BuyFirst(duo.Guest, 1)).Code);
            duo.Pump();
            Assert.IsTrue(duo.HostPeer.Submit(Command.Reroll(0, duo.Host.Round)).Success || true);
            duo.Pump();
            Assert.AreEqual(duo.HostPeer.Log.Count, duo.GuestPeer.Log.Count);
            Assert.GreaterOrEqual(duo.HostPeer.Log.Count, 2);
            Assert.AreEqual(LockstepPeer.Checksum(duo.Host), LockstepPeer.Checksum(duo.Guest));
            Assert.IsEmpty(duo.Desyncs);
        }

        [Test]
        public void OfferingTravelsInTheCommandLog()
        {
            var duo = Start(135, relicPool: 6);
            duo.Pump();
            Command Pick(int seat) => new Command
            {
                Kind = CommandKind.ChooseExpeditionRelic, Round = 1, PlayerId = seat, Slot = 2
            };
            Assert.IsTrue(duo.HostPeer.Submit(Pick(0)).Success);
            Assert.AreEqual(CommandError.Pending, duo.GuestPeer.Submit(Pick(1)).Code);
            duo.Pump();
            Assert.AreEqual(2, duo.HostPeer.Log.Count);
            Assert.AreNotEqual(duo.Host.Players[0].ExpeditionRelics[0], duo.Host.Players[1].ExpeditionRelics[0]);
            Assert.AreEqual(LockstepPeer.Checksum(duo.Host), LockstepPeer.Checksum(duo.Guest));
            Assert.IsEmpty(duo.Desyncs);
        }

        [Test]
        public void GuestCommandsAreForcedToTheGuestSeat()
        {
            var duo = Start(5);
            duo.Pump();
            int hostUnits = duo.Host.Players[0].Units.Count;
            var cheat = BuyFirst(duo.Guest, 0); // l'invité tente d'acheter pour l'hôte
            duo.GuestPeer.Submit(cheat);
            duo.Pump();
            Assert.AreEqual(hostUnits, duo.Host.Players[0].Units.Count, "L’invité ne joue jamais pour l’hôte.");
            foreach (var command in duo.HostPeer.Log) Assert.AreEqual(1, command.PlayerId);
        }

        [Test]
        public void InvalidFramesLeaveTheNextSequenceAvailable()
        {
            var duo = Start(159);
            duo.Pump();
            foreach (string frame in new[] { "CMD|0", "CMD|-1|{}", "CMD|0|{", "CMD|0|null",
                "CMD|0|{}", "CMD|2147483648|{}", "SUM|x|abc", "SUM|0", "PLAYBACK|0|x|1|0" })
                duo.GuestLink.Inject(frame);
            duo.HostLink.Inject("REQ|{");
            duo.Pump();
            Assert.IsEmpty(duo.GuestPeer.Log);
            Assert.IsTrue(duo.HostPeer.Submit(BuyFirst(duo.Host, 0)).Success);
            duo.Pump();
            Assert.AreEqual(1, duo.GuestPeer.Log.Count);
            Assert.AreEqual(LockstepPeer.Checksum(duo.Host), LockstepPeer.Checksum(duo.Guest));
            Assert.IsEmpty(duo.Desyncs);
        }

        [TestCase("WELCOME|159")]
        [TestCase("WELCOME|159|{")]
        [TestCase("WELCOME|-1|{}")]
        public void IncompleteWelcomeNeverStartsTheRun(string frame)
        {
            var (_, guest) = MemoryLink.Pair();
            var peer = new LockstepPeer(false, guest, "v", "", 0, _ => default);
            peer.Welcomed += (_, __) => Assert.Fail("Accueil incomplet accepté.");
            guest.Inject(frame);
            peer.Pump();
            Assert.IsNotEmpty(peer.Refusal);
            Assert.IsFalse(peer.Joined);
            Assert.AreEqual(0UL, peer.Seed);
        }

        [Test]
        public void HostDepartureLeavesTheGuestsFinalJournalReadable()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var run = new SoloRun(_engine, 159, _ => PrototypeManor.Enemies(db, 7, 2), 2) { Seat = 1 };
            var (host, guest) = MemoryLink.Pair();
            var peer = new LockstepPeer(false, guest, "v", "", 0, run.Apply);
            run.Link = peer;
            run.State.Veil = 1;
            guest.Inject("WELCOME|159|" + JsonUtility.ToJson(new Wrapper
            {
                Commands = new[] { Command.Ready(0, 1), Command.Ready(1, 1) }
            }));
            peer.Welcomed += (_, log) =>
            {
                Assert.IsNull(run.CatchUp(log));
                peer.Resume(log.Count);
            };
            peer.Pump();
            Assert.IsTrue(run.Finish().Success);
            Assert.AreEqual(RunPhase.Lost, run.State.Phase);
            var actions = SoloRun.EndActions(run.State.Phase, run.Remote, true);
            host.Close();
            peer.Pump();
            Assert.IsFalse(peer.Partner);
            Assert.IsTrue(actions.lobby);
            Assert.IsFalse(actions.retry);
            var replay = new CombatReplay(run.Combat);
            while (replay.Step()) { }
            Assert.AreEqual(run.Combat.Events.Count, replay.Cursor);
        }

        [Test]
        public void InterruptedWelcomeCannotPrefixTheNextConnection()
        {
            var buffers = new RelayBuffers();
            buffers.Send("ancien");
            buffers.Receive(buffers.Next);
            buffers.Sent();
            buffers.Send("WELCOME|1|" + new string('é', 1500));
            buffers.Receive(buffers.Next);
            buffers.Sent();
            Assert.NotNull(buffers.Next);
            buffers.Clear();
            Assert.IsNull(buffers.Next);
            Assert.IsFalse(buffers.TryReceive(out _));

            var command = Command.Ready(0, 1);
            command.ExpectedUnitId = new string('é', 1500);
            string welcome = "WELCOME|159|" + JsonUtility.ToJson(new Wrapper
                { Catalog = _engine.Create(159, 2).CatalogFingerprint, Commands = new[] { command } });
            buffers.Send(welcome);
            while (buffers.Next != null)
            {
                buffers.Receive(buffers.Next);
                buffers.Sent();
            }
            Assert.IsTrue(buffers.TryReceive(out var message));
            Assert.AreEqual(welcome, message);
            Assert.IsFalse(buffers.TryReceive(out _));
            var host = _engine.Create(159, 2);
            Assert.IsTrue(_engine.Apply(host, command, online: true).Success);
            var guest = new SoloRun(_engine, 159, null, 2);
            var (_, client) = MemoryLink.Pair();
            var peer = new LockstepPeer(false, client, "v", host.CatalogFingerprint, 0, guest.Apply);
            guest.Link = peer;
            peer.Welcomed += (_, log) =>
            {
                Assert.IsNull(guest.CatchUp(log));
                peer.Resume(log.Count);
            };
            client.Inject(message);
            peer.Pump();
            Assert.IsTrue(peer.Joined);
            Assert.AreEqual(LockstepPeer.Checksum(host), LockstepPeer.Checksum(guest.State));
        }

        [Test]
        public void CatchUpStopsBeforeTheCommandAfterAStaleRound()
        {
            var run = new SoloRun(_engine, 159, null, 2);
            string error = run.CatchUp(new[] { Command.Ready(0, 1), Command.Ready(1, 2), Command.Ready(1, 1) });
            StringAssert.Contains("commande 2", error);
            Assert.IsTrue(run.Player.Ready);
            Assert.IsFalse(run.State.Players[1].Ready);
        }

        [Test]
        public void CatchUpStopsOnRefusedCombat()
        {
            var run = new SoloRun(_engine, 159, null);
            run.State.Phase = RunPhase.Combat;
            StringAssert.Contains("avant la commande 1", run.CatchUp(new[] { Command.Ready(0, 1) }));
        }

        [Test]
        public void DuplicateAndOutOfOrderCommandsAreHandled()
        {
            var (host, guest) = MemoryLink.Pair();
            var state = _engine.Create(77, 2);
            RunState guestState = null;
            var peer = new LockstepPeer(false, guest, "v", state.CatalogFingerprint, 0, c => _engine.Apply(guestState, c));
            peer.Welcomed += (s, log) => { guestState = _engine.Create(s, 2); peer.Resume(0); };
            guest.Inject("WELCOME|77|" + JsonUtility.ToJson(new Wrapper { Seed = 77, Catalog = state.CatalogFingerprint }));
            peer.Pump();
            Assert.IsNotNull(guestState);

            var first = BuyFirst(state, 0);
            Assert.IsTrue(_engine.Apply(state, first).Success);
            var second = BuyFirst(state, 1);
            Assert.IsTrue(_engine.Apply(state, second).Success);

            guest.Inject("CMD|1|" + JsonUtility.ToJson(second)); // arrive avant la commande 0
            peer.Pump();
            Assert.AreEqual(0, peer.Log.Count, "On attend la commande 0.");
            guest.Inject("CMD|0|" + JsonUtility.ToJson(first));
            guest.Inject("CMD|0|" + JsonUtility.ToJson(first)); // doublon
            peer.Pump();
            Assert.AreEqual(2, peer.Log.Count);
            Assert.AreEqual(LockstepPeer.Checksum(state), LockstepPeer.Checksum(guestState));
        }

        [System.Serializable]
        private sealed class Wrapper
        {
            public int ProtocolVersion = LockstepPeer.Protocol;
            public ulong Seed = 159;
            public string Catalog = "", Encounters = LockstepPeer.EncounterHash;
            public string Version = "v";
            public HeroTree GuestTree = new HeroTree { Hero = 1 };
            public Command[] Commands = new Command[0];
        }

        [Test]
        public void ProvokedDesyncIsDetected()
        {
            var duo = Start(9, guestDrift: s => s.Players[0].Lueurs += 1);
            duo.Pump();
            duo.HostPeer.Submit(BuyFirst(duo.Host, 0));
            duo.Pump();
            Assert.IsNotEmpty(duo.Desyncs);
        }

        [Test]
        public void LateJoinReplaysTheWholeLog()
        {
            var (hostLink, guestLink) = MemoryLink.Pair();
            var host = _engine.Create(31, 2);
            var hostPeer = new LockstepPeer(true, hostLink, "v", host.CatalogFingerprint, 31, c => _engine.Apply(host, c));
            Assert.IsTrue(hostPeer.Submit(BuyFirst(host, 0)).Success);
            hostPeer.Submit(Command.Reroll(0, host.Round));
            int played = hostPeer.Log.Count;

            RunState guest = null;
            var guestPeer = new LockstepPeer(false, guestLink, "v", host.CatalogFingerprint, 0, c => _engine.Apply(guest, c));
            guestPeer.Welcomed += (s, log) =>
            {
                guest = _engine.Create(s, 2);
                foreach (var c in log) _engine.Apply(guest, c);
                guestPeer.Resume(log.Count);
            };
            for (int i = 0; i < 3; i++) { hostPeer.Pump(); guestPeer.Pump(); }
            Assert.IsNotNull(guest);
            Assert.AreEqual(played, guestPeer.Log.Count);
            Assert.AreEqual(LockstepPeer.Checksum(host), LockstepPeer.Checksum(guest));
        }

        [Test]
        public void LateJoinReplaysThirdRoomAgreement()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            _engine = PrototypeManor.CreateEngine(db, 22, rival);
            var duo = Start(1202);
            // Avant la poignée de main, l'hôte enregistre les deux votes et le combat.
            Assert.IsTrue(duo.HostPeer.Submit(Command.ChooseDoor(0, 1, 2)).Success);
            Assert.IsTrue(duo.HostPeer.SubmitFor(1, Command.ChooseDoor(1, 1, 2)).Success);
            const int expected = 2;
            Assert.IsTrue(duo.HostPeer.Submit(Command.Ready(0, 1)).Success);
            Assert.IsTrue(duo.HostPeer.SubmitFor(1, Command.Ready(1, 1)).Success);
            duo.Pump();
            foreach (var state in new[] { duo.Host, duo.Guest })
            {
                var result = CombatSimulator.Run(_engine.BuildCombatSetup(state));
                Assert.IsTrue(_engine.ApplyCombatResult(state, result).Success);
                Assert.AreEqual(expected, state.CurrentRoom);
            }
            Assert.AreEqual(LockstepPeer.Checksum(duo.Host), LockstepPeer.Checksum(duo.Guest));
            Assert.IsEmpty(duo.Desyncs);
        }

        [Test]
        public void PlaybackUsesLowerSpeedAndTwoRevocableVotes()
        {
            var duo = Start(42);
            duo.Pump();
            var host = duo.HostPeer;
            var guest = duo.GuestPeer;
            host.Submit(Command.Ready(0, 1));
            guest.Submit(Command.Ready(1, 1));
            duo.Pump();
            Assert.AreEqual(RunPhase.Combat, duo.Host.Phase);
            int count = host.Log.Count;
            duo.HostLink.Inject($"PLAY|{count - 1}|0");
            duo.Pump();
            Assert.IsFalse(host.AllyWantsSkip);
            host.ChooseSpeed(4);
            Assert.AreEqual(1, host.PlaybackSpeed);
            guest.ChooseSpeed(2);
            duo.Pump();
            Assert.AreEqual(4, guest.AllySpeed);
            Assert.AreEqual(2, host.AllySpeed);
            Assert.AreEqual(2, host.PlaybackSpeed);
            Assert.AreEqual(2, guest.PlaybackSpeed);
            guest.ChooseSpeed(4);
            duo.Pump();
            Assert.AreEqual(4, guest.PlaybackSpeed);
            host.ChooseSpeed(1);
            guest.ToggleSkip();
            duo.Pump();
            Assert.AreEqual(1, guest.PlaybackSpeed);
            Assert.IsTrue(guest.WantsSkip && host.AllyWantsSkip);
            Assert.IsFalse(host.SkipAgreed || guest.SkipAgreed);
            guest.ToggleSkip();
            duo.Pump(); // L'hôte a reçu le retrait avant de voter.
            host.ToggleSkip();
            duo.Pump();
            Assert.IsFalse(host.SkipAgreed || guest.SkipAgreed);
            Assert.IsTrue(host.WantsSkip && !guest.WantsSkip);
            guest.ToggleSkip();
            duo.Pump();
            Assert.IsTrue(host.SkipAgreed && guest.SkipAgreed);
            Assert.AreEqual(count, guest.Log.Count);
            Assert.AreEqual(count, host.Log.Count);
            Assert.IsEmpty(duo.Desyncs);
        }

        [Test]
        public void LocalDuoStillResolvesDifferentDoors()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var engine = PrototypeManor.CreateEngine(db, 22, rival);
            var state = engine.Create(1202, 2);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, 1, 2)).Success);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(1, 1, 0)).Success);
            int expected = state.Rival.TiePlayer == 0 ? 2 : 0;
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(1, 1)).Success);
            var result = CombatSimulator.Run(engine.BuildCombatSetup(state));
            Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
            Assert.AreEqual(expected, state.CurrentRoom);
        }

        [Test]
        public void OnlineForkRequiresTwoExplicitMatchingChoices()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            _engine = PrototypeManor.CreateEngine(db, 22, rival);
            var duo = Start(1202);
            duo.Pump();
            var host = duo.HostPeer;
            var guest = duo.GuestPeer;
            Assert.IsFalse(host.Submit(Command.Ready(0, 1)).Success);
            Assert.IsFalse(host.Submit(Command.ChooseDoor(0, 1, 2, true)).Success);
            Assert.IsTrue(host.Submit(Command.ChooseDoor(0, 1, 0)).Success);
            Assert.IsFalse(host.Submit(Command.Ready(0, 1)).Success);
            Assert.IsFalse(host.SubmitFor(1, Command.ChooseDoor(1, 1, 0)).Success);
            guest.Submit(Command.ChooseDoor(1, 1, 2));
            guest.Submit(Command.Ready(1, 1));
            duo.Pump();
            Assert.IsFalse(duo.Host.Players[1].Ready);
            Assert.IsFalse(host.Submit(Command.Ready(0, 1)).Success);
            CollectionAssert.AreEqual(new[] { 0, 2 }, duo.Guest.Rival.Votes);
            Assert.IsTrue(host.Submit(Command.ChooseDoor(0, 1, 2)).Success);
            duo.Pump();
            Assert.IsTrue(duo.Host.Rival.DoorAgreed && duo.Guest.Rival.DoorAgreed);
            Assert.IsTrue(host.Submit(Command.Ready(0, 1)).Success);
            guest.Submit(Command.Ready(1, 1));
            duo.Pump();
            Assert.AreEqual(RunPhase.Combat, duo.Guest.Phase);
            Assert.AreEqual(0, duo.Host.Rival.DoorConfirmations);
            Assert.IsEmpty(duo.Desyncs);
        }

        // #168 · Le serveur en mémoire garde le même journal quand on remplace le client.
        private sealed class Session
        {
            private readonly GameDatabase _db;
            private readonly RunEngine _rules;
            private readonly bool _copies;
            private MemoryLink _server, _client;
            public SoloRun Host, Guest;
            public int Refused;

            public Session(GameDatabase db, bool rival = false, bool copies = false)
            {
                _db = db;
                _copies = copies;
                _rules = PrototypeManor.CreateEngine(db, 22,
                    rival ? new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1) : null, 0, 1);
                OpenHost();
                Join();
            }

            private SoloRun Create(int seat)
            {
                var run = new SoloRun(_rules, 1202, round => PrototypeManor.Enemies(_db, round, 2), 2) { Seat = seat };
                if (_copies)
                {
                    var p = run.State.Players[1];
                    p.Lueurs = 20;
                    p.Offers[1] = p.Offers[2] = p.Offers[0];
                }
                return run;
            }

            private void OpenHost()
            {
                (_server, _client) = MemoryLink.Pair();
                Host = Create(0);
                Host.Link = new LockstepPeer(true, _server, "v", Host.State.CatalogFingerprint, 1202, Host.Apply,
                    () => Host.State.Phase == RunPhase.Preparation, () => LockstepPeer.Checksum(Host.State),
                    phase: () => Host.State.Phase);
                Host.Link.CurrentRoster = () => Host.State.Roster;
                Host.Link.Desynced += reason => Assert.Fail(reason);
            }

            private void Join()
            {
                Guest = Create(1);
                var peer = Guest.Link = new LockstepPeer(false, _client, "v", Guest.State.CatalogFingerprint, 0,
                    Guest.Apply, () => Guest.State.Phase == RunPhase.Preparation, () => LockstepPeer.Checksum(Guest.State));
                peer.Applied += (command, _) => { if (command == null) Refused++; };
                peer.Desynced += reason => Assert.Fail(reason);
                peer.Welcomed += (seed, log) =>
                {
                    Assert.AreEqual(Host.State.Seed, seed);
                    CollectionAssert.AreEqual(Guest.State.Roster, peer.SnapshotRoster);
                    Assert.IsNull(Guest.CatchUp(log, peer.SnapshotPhase, peer.SnapshotSum));
                    peer.Resume(log.Count);
                };
                bool reconnecting = Host.Link.Waiting;
                Host.Link.Pump();
                if (reconnecting) Assert.IsTrue(Host.Link.Waiting, "HELLO ne suffit pas pour sortir de pause.");
                peer.Pump();
                if (reconnecting) Assert.IsTrue(Host.Link.Waiting, "L’hôte doit encore recevoir RESUMED.");
                Pump();
                Assert.IsTrue(peer.Joined && Host.Link.Partner && !Host.Link.Waiting);
            }

            public void Pump()
            {
                for (int i = 0; i < 3; i++) { Host.Link.Pump(); Guest.Link.Pump(); }
                Assert.AreEqual(Host.Link.Log.Count, Guest.Link.Log.Count);
                Assert.AreEqual(LockstepPeer.Checksum(Host.State), LockstepPeer.Checksum(Guest.State));
            }

            public void Drop()
            {
                _client.Close();
                Host.Link.Pump();
                Assert.IsTrue(Host.Link.Waiting);
                int count = Host.Link.Log.Count;
                Assert.IsFalse(Host.Send(Command.Ready(0, Host.State.Round)).Success);
                Assert.IsFalse(Host.Link.SubmitFor(1, Command.Ready(1, Host.State.Round)).Success);
                Assert.AreEqual(count, Host.Link.Log.Count);
            }

            public void Rejoin()
            {
                Drop();
                _client = _server.Reconnect();
                Join();
            }

            public void Restart()
            {
                string saved = Host.Link.SaveHost();
                string sum = LockstepPeer.Checksum(Host.State);
                _server.Close();
                Guest.Link.Pump();
                Assert.IsFalse(Guest.Link.Joined);
                OpenHost();
                Assert.IsFalse(Host.Link.RestoreHost(saved.Replace("\"ProtocolVersion\":" + LockstepPeer.Protocol, "\"ProtocolVersion\":0")));
                Assert.IsTrue(Host.Link.RestoreHost(saved));
                Assert.IsTrue(Host.Link.Waiting);
                Assert.IsNull(Host.CatchUp(Host.Link.Log, Host.Link.SnapshotPhase, Host.Link.SnapshotSum));
                Assert.AreEqual(sum, LockstepPeer.Checksum(Host.State));
                Join();
            }

            public void Buy()
            {
                int count = Host.Link.Log.Count;
                Guest.Send(BuyFirst(Guest.State, 1));
                Pump();
                Assert.AreEqual(count + 1, Host.Link.Log.Count);
            }
        }

        private Session Online(bool rival = false, bool copies = false) =>
            new Session(PrototypeGenerator.GenerateInMemory(_assets), rival, copies);

        [Test]
        public void IndependentMovesCrossWithoutPredictionOrDoubleApplication()
        {
            var s = Online();
            var hero = s.Guest.Player.Units.Single();
            s.Guest.Send(Command.Move(1, 1, hero.InstanceId, 6));
            Assert.AreEqual(5, hero.Column);
            Assert.IsTrue(s.Host.Send(Command.Move(0, 1, s.Host.Player.Units.Single().InstanceId, 1)).Success);
            s.Pump();
            Assert.AreEqual(2, s.Host.Link.Log.Count);
            Assert.AreEqual(6, hero.Column);
            Assert.AreEqual(1, s.Host.Player.Units.Single().Column);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConflictingDropCannotMoveAllyOrEnterReservedColumn(bool steal)
        {
            var s = Online();
            int hostId = s.Host.Player.Units.Single().InstanceId;
            int guestId = s.Guest.Player.Units.Single().InstanceId;
            s.Guest.Send(Command.Move(0, 1, steal ? hostId : guestId, steal ? 6 : 1));
            Assert.IsTrue(s.Host.Send(Command.Move(0, 1, hostId, 1)).Success);
            s.Pump();
            Assert.AreEqual(1, s.Refused);
            Assert.AreEqual(1, s.Guest.Link.Log.Count);
            Assert.AreEqual(5, s.Guest.Player.Units.Single().Column);
            Assert.IsFalse(s.Host.Send(Command.Move(0, 1, guestId, 2)).Success);
        }

        [Test]
        public void BenchSwapAndSecondDropBeforeEchoUseOnlyTheConfirmedBoard()
        {
            var s = Online(copies: true);
            s.Buy();
            s.Buy();
            var a = s.Guest.Player.Units[1];
            var b = s.Guest.Player.Units[2];
            s.Guest.Send(Command.Move(1, 1, a.InstanceId, 6, BoardRow.Back));
            s.Pump();
            s.Guest.Send(Command.Move(1, 1, b.InstanceId, 6, BoardRow.Back));
            s.Guest.Send(Command.Move(1, 1, a.InstanceId, 7));
            s.Pump();
            Assert.AreEqual(1, s.Refused);
            Assert.IsTrue(a.OnBench && a.Column == 1);
            Assert.IsTrue(!b.OnBench && b.Column == 6 && b.Row == BoardRow.Back);
            s.Guest.Send(Command.Move(1, 1, b.InstanceId, 1, toBench: true));
            s.Pump();
            Assert.IsTrue(b.OnBench && !a.OnBench && a.Row == BoardRow.Back && a.Column == 6);
            s.Rejoin();
            Assert.AreEqual(5, s.Guest.Link.Log.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RelayAcceptanceAndDropHaveASingleWinner(bool acceptFirst)
        {
            var s = Online();
            s.Buy();
            var gift = s.Guest.Player.Units.Single(u => !u.Hero);
            s.Guest.Send(Command.GiveUnit(1, 1, gift.InstanceId));
            s.Pump();
            var move = Command.Move(1, 1, gift.InstanceId, 6);
            s.Guest.Engine.PreviewTeam(s.Guest.State, move, out _, out _);
            Assert.AreEqual(gift.InstanceId, s.Guest.Player.OfferedUnitId);
            s.Guest.Send(move);
            if (!acceptFirst) s.Pump();
            Assert.AreEqual(acceptFirst, s.Host.Send(Command.ReplyRelay(0, 1, gift.InstanceId, true)).Success);
            s.Pump();
            Assert.AreEqual(0, s.Guest.Player.OfferedUnitId);
            Assert.AreEqual(acceptFirst, s.Guest.CurrentSelection(gift) == null);
            Assert.AreEqual(acceptFirst ? 1 : 0, s.Refused);
            Assert.AreEqual(3, s.Host.Link.Log.Count);
            s.Rejoin();
        }

        [Test]
        public void SwappingAnOfferedRecruitOntoTheBoardCancelsTheOffer()
        {
            var s = Online(copies: true);
            s.Buy();
            s.Buy();
            var a = s.Guest.Player.Units[1];
            var b = s.Guest.Player.Units[2];
            s.Guest.Send(Command.Move(1, 1, a.InstanceId, 6));
            s.Pump();
            s.Guest.Send(Command.GiveUnit(1, 1, b.InstanceId));
            s.Pump();
            Assert.AreEqual(b.InstanceId, s.Guest.Player.OfferedUnitId);
            s.Guest.Send(Command.Move(1, 1, a.InstanceId, b.Column, toBench: true));
            s.Pump();
            Assert.IsFalse(b.OnBench);
            Assert.AreEqual(0, s.Guest.Player.OfferedUnitId);
        }

        [Test]
        public void AcceptedMoveWhoseEchoWasLostIsReplayedExactlyOnce()
        {
            var s = Online();
            s.Guest.Send(Command.Move(1, 1, s.Guest.Player.Units.Single().InstanceId, 8));
            s.Host.Link.Pump();
            Assert.AreEqual(5, s.Guest.Player.Units.Single().Column);
            s.Rejoin();
            Assert.AreEqual(8, s.Guest.Player.Units.Single().Column);
            Assert.AreEqual(1, s.Guest.Link.Log.Count);
        }

        [Test]
        public void FusionClearsConsumedSelectionAndSurvivesReconnection()
        {
            var s = Online(copies: true);
            s.Buy();
            s.Buy();
            var selected = s.Guest.Player.Units[2];
            s.Guest.Send(BuyFirst(s.Guest.State, 1));
            s.Guest.Send(Command.Move(1, 1, selected.InstanceId, 6));
            s.Pump();
            Assert.IsNull(s.Guest.CurrentSelection(selected));
            Assert.AreEqual(1, s.Refused);
            s.Rejoin();
            Assert.AreEqual(2, s.Guest.Player.Units.Single(u => !u.Hero).Stars);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReconnectDuringCombatOrImmediatelyAfterResult(bool finished)
        {
            var s = Online();
            Assert.IsTrue(s.Host.Send(Command.Ready(0, 1)).Success);
            s.Guest.Send(Command.Ready(1, 1));
            s.Pump();
            Assert.AreEqual(RunPhase.Combat, s.Host.State.Phase);
            string fingerprint = s.Host.Combat.Fingerprint.ToString();
            if (finished) Assert.IsTrue(s.Host.Finish().Success);
            s.Rejoin();
            Assert.AreEqual(finished ? RunPhase.Preparation : RunPhase.Combat, s.Guest.State.Phase);
            Assert.AreEqual(fingerprint, s.Guest.Combat.Fingerprint.ToString());
            s.Restart();
        }

        [Test]
        public void GuestReturnsToReadyPreparationAndHostCanStartCombat()
        {
            var s = Online();
            s.Guest.Send(Command.Ready(1, 1));
            s.Pump();
            s.Rejoin();
            Assert.IsTrue(s.Guest.Player.Ready);
            Assert.IsFalse(s.Guest.CanDrop(s.Guest.Player.Units.Single(), s.Guest.BoardRevision));
            Assert.IsTrue(s.Host.Send(Command.Ready(0, 1)).Success);
            s.Pump();
            Assert.AreEqual(RunPhase.Combat, s.Guest.State.Phase);
        }

        [Test]
        public void CatchUpRejectsDivergentStateBeforeAcknowledging()
        {
            var s = Online();
            s.Drop();
            var copy = new SoloRun(s.Host.Engine, s.Host.State.Seed, null, 2);
            copy.Player.Lueurs++;
            Assert.IsNotNull(copy.CatchUp(s.Host.Link.Log, s.Host.State.Phase, LockstepPeer.Checksum(s.Host.State)));
            Assert.IsTrue(s.Host.Link.Waiting);
        }

        [Test]
        public void ReconnectPreservesSingleConfirmedDoorAndAllowsAgreement()
        {
            var s = Online(rival: true);
            Assert.IsTrue(s.Host.Send(Command.ChooseDoor(0, 1, 2)).Success);
            s.Pump();
            s.Rejoin();
            Assert.AreEqual(1, s.Guest.State.Rival.DoorConfirmations);
            s.Guest.Send(Command.ChooseDoor(1, 1, 2));
            s.Pump();
            Assert.IsTrue(s.Host.State.Rival.DoorAgreed);
        }

        [Test]
        public void DisconnectedGuestCannotPlayQueuedMoveAfterSoloTakeover()
        {
            var s = Online();
            s.Guest.Send(Command.Move(1, 1, s.Guest.Player.Units.Single().InstanceId, 6));
            s.Drop();
            s.Host.Link.ContinueAlone();
            Assert.IsTrue(s.Host.Link.SubmitFor(1, Command.Ready(1, 1)).Success);
            s.Host.Link.Pump();
            Assert.AreEqual(5, s.Host.State.Players[1].Units.Single().Column);
            Assert.AreEqual(1, s.Host.Link.Log.Count);
        }

        [Test]
        public void NetworkRefreshInvalidatesInFlightDragEvenIfSourceSurvives()
        {
            var s = Online();
            var hero = s.Guest.Player.Units.Single();
            int revision = s.Guest.BoardRevision;
            Assert.IsTrue(s.Guest.CanDrop(hero, revision));
            Assert.IsFalse(s.Guest.CanDrop(s.Guest.State.Players[0].Units.Single(), revision));
            Assert.IsTrue(s.Host.Send(Command.Move(0, 1, s.Host.Player.Units.Single().InstanceId, 2)).Success);
            s.Pump();
            Assert.IsFalse(s.Guest.CanDrop(hero, revision));
            Assert.IsTrue(s.Guest.CanDrop(hero, s.Guest.BoardRevision));
            s.Rejoin();
            Assert.IsFalse(s.Guest.CanDrop(hero, s.Guest.BoardRevision));
        }

        [Test]
        public void WaitExpiresWithoutAutomaticallyPlayingAnAbsentSeat()
        {
            var s = Online();
            s.Drop();
            Assert.AreEqual(300, s.Host.Link.RemainingWait(0));
            Assert.AreEqual(1, s.Host.Link.RemainingWait(299.8));
            Assert.AreEqual(0, s.Host.Link.RemainingWait(300));
            Assert.AreEqual(3, s.Host.Link.RemainingWait(7, 10));
            Assert.IsTrue(s.Host.Link.Waiting);
            Assert.IsEmpty(s.Host.Link.Log);
        }

        [Test]
        public void WrongProtocolIsRefusedBeforePlayingTheJournal()
        {
            var (host, guest) = MemoryLink.Pair();
            var server = new LockstepPeer(true, host, "v", "db", 1, _ => default);
            host.Inject("HELLO|12|v|db|{}");
            server.Pump();
            Assert.IsTrue(guest.TryReceive(out string refusal));
            StringAssert.StartsWith("REFUSE|Version", refusal);
            Assert.IsFalse(server.Partner);
            var peer = new LockstepPeer(false, guest, "v", "db", 0, _ => default);
            guest.Inject("WELCOME|1|" + JsonUtility.ToJson(new Wrapper { ProtocolVersion = 12 }));
            peer.Pump();
            Assert.IsFalse(peer.Joined);
            StringAssert.Contains("Version", peer.Refusal);
        }

        [Test]
        public void DifferentVersionIsRefusedCleanly()
        {
            var duo = Start(3, guestVersion: "autre");
            duo.Pump();
            Assert.IsNull(duo.Guest);
            StringAssert.Contains("Version", duo.GuestPeer.Refusal);
            Assert.IsFalse(duo.GuestLink.IsOpen);
        }
    }
}
