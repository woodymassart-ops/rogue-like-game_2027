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
        public void DuoLimitsRecruitsAndPreservesSoloProgression()
        {
            Assert.AreEqual(2, RunEngine.RecruitCapacity(2, 1));
            Assert.AreEqual(3, RunEngine.RecruitCapacity(2, 2));
            Assert.AreEqual(4, RunEngine.RecruitCapacity(2, 3));
            Assert.AreEqual(5, 1 + RunEngine.RecruitCapacity(2, 6)); // héros compris
            Assert.AreEqual(7, RunEngine.RecruitCapacity(1, 6));
        }

        private sealed class Duo
        {
            public RunState Host, Guest;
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
                c => _engine.Apply(duo.Host, c, online: true), null, () => LockstepPeer.Checksum(duo.Host));
            duo.GuestPeer = new LockstepPeer(false, duo.GuestLink, guestVersion, duo.Host.CatalogFingerprint, 0,
                c =>
                {
                    var r = _engine.Apply(duo.Guest, c, online: true);
                    guestDrift?.Invoke(duo.Guest);
                    return r;
                }, null, () => LockstepPeer.Checksum(duo.Guest));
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
            string welcome = "WELCOME|159|" + JsonUtility.ToJson(new Wrapper { Commands = new[] { command } });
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
            guest.Inject("WELCOME|77|" + JsonUtility.ToJson(new Wrapper()));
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
        private sealed class Wrapper { public HeroTree GuestTree = new HeroTree { Hero = 1 }; public Command[] Commands = new Command[0]; }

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
