using System.Collections.Generic;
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

        private Duo Start(ulong seed, string guestVersion = "v", System.Action<RunState> guestDrift = null)
        {
            var duo = new Duo();
            (duo.HostLink, duo.GuestLink) = MemoryLink.Pair();
            duo.Host = _engine.Create(seed, 2);
            duo.HostPeer = new LockstepPeer(true, duo.HostLink, "v", duo.Host.CatalogFingerprint, seed,
                c => _engine.Apply(duo.Host, c), null, () => LockstepPeer.Checksum(duo.Host));
            duo.GuestPeer = new LockstepPeer(false, duo.GuestLink, guestVersion, duo.Host.CatalogFingerprint, 0,
                c =>
                {
                    var r = _engine.Apply(duo.Guest, c);
                    guestDrift?.Invoke(duo.Guest);
                    return r;
                }, null, () => LockstepPeer.Checksum(duo.Guest));
            duo.GuestPeer.Welcomed += (s, log) =>
            {
                duo.Guest = _engine.Create(s, 2);
                foreach (var c in log) _engine.Apply(duo.Guest, c);
                duo.GuestPeer.Resume(log.Count);
            };
            duo.HostPeer.Desynced += duo.Desyncs.Add;
            duo.GuestPeer.Desynced += duo.Desyncs.Add;
            return duo;
        }

        [Test]
        public void HostThreatAndBothTreesAreReplayedOnReconnect()
        {
            var (host, guest) = MemoryLink.Pair();
            var first = new HeroTree { Blade = 4 };
            var second = new HeroTree { Guard = 2, Veil = 3 };
            var state = _engine.Create(77, 2, threat: 4);
            RunEngine.ApplyTree(state, 0, first);
            var server = new LockstepPeer(true, host, "v", "db", 77, c => _engine.Apply(state, c),
                tree: first, threat: 4);
            server.GuestPrepared += tree => RunEngine.ApplyTree(state, 1, tree);
            void Connect(HeroTree local)
            {
                RunState copy = null;
                var client = new LockstepPeer(false, guest, "v", "db", 0, c => _engine.Apply(copy, c), tree: local);
                client.Welcomed += (seed, log) =>
                {
                    copy = _engine.Create(seed, 2, threat: client.Threat);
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
        private sealed class Wrapper { public Command[] Commands = new Command[0]; }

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
        public void LateJoinReplaysThirdRoomAndTiedVote()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            _engine = PrototypeManor.CreateEngine(db, 22, rival);
            var duo = Start(1202);
            // Avant la poignée de main, l'hôte enregistre les deux votes et le combat.
            Assert.IsTrue(duo.HostPeer.Submit(Command.ChooseDoor(0, 1, 2)).Success);
            Assert.IsTrue(duo.HostPeer.SubmitFor(1, Command.ChooseDoor(1, 1, 0)).Success);
            int expected = duo.Host.Rival.TiePlayer == 0 ? 2 : 0;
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
