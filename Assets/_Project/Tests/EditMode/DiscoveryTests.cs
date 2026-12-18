using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class DiscoveryTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private GameDatabase _db;
        private RunEngine _engine;

        [SetUp]
        public void SetUp()
        {
            _db = PrototypeGenerator.GenerateInMemory(_assets);
            _engine = PrototypeManor.CreateEngine(_db, 22);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets) UnityEngine.Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [Test]
        public void DiscoveryOff_PreservesPlansOffersTerrainAndCombatFingerprints()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var baseline = _engine.Create(seed);
                var explicitOff = _engine.Create(seed, discovery: false);
                Assert.IsFalse(baseline.Discovery);
                Assert.IsFalse(explicitOff.Discovery);
                Assert.AreEqual(baseline.CatalogFingerprint, explicitOff.CatalogFingerprint);
                CollectionAssert.AreEqual(baseline.Players[0].Offers, explicitOff.Players[0].Offers);
                CollectionAssert.AreEqual(
                    baseline.Reserve.Select(s => (s.Id, s.Remaining)).ToArray(),
                    explicitOff.Reserve.Select(s => (s.Id, s.Remaining)).ToArray());

                foreach (int round in new[] { 1, 4, 7, 8, 14, 22 })
                {
                    baseline.Round = round;
                    explicitOff.Round = round;
                    CollectionAssert.AreEqual(_engine.TerrainFor(baseline), _engine.TerrainFor(explicitOff));
                    var enemies = PrototypeManor.Enemies(_db, round).ToArray();
                    var a = CombatSimulator.Run(_engine.BuildCombatSetup(baseline, enemies));
                    var b = CombatSimulator.Run(_engine.BuildCombatSetup(explicitOff, enemies));
                    Assert.AreEqual(a.Fingerprint, b.Fingerprint);
                }
            }

            // Partie complète SoloRun : défaut et discovery: false donnent exactement la même suite de combats.
            var defaultRun = new SoloRun(PrototypeManor.CreateEngine(_db), 17, r => PrototypeManor.Enemies(_db, r));
            var offRun = new SoloRun(PrototypeManor.CreateEngine(_db), 17, r => PrototypeManor.Enemies(_db, r), discovery: false);
            while (defaultRun.State.Phase == RunPhase.Preparation)
            {
                Assert.IsTrue(defaultRun.Send(Command.Ready(0, defaultRun.State.Round)).Success);
                Assert.IsTrue(offRun.Send(Command.Ready(0, offRun.State.Round)).Success);
                Assert.AreEqual(defaultRun.Combat.Fingerprint, offRun.Combat.Fingerprint);
                Assert.IsTrue(defaultRun.Finish().Success);
                Assert.IsTrue(offRun.Finish().Success);
            }
            Assert.AreEqual(defaultRun.State.Phase, offRun.State.Phase);
            Assert.AreEqual(defaultRun.State.Veil, offRun.State.Veil);
            Assert.AreEqual(defaultRun.State.Round, offRun.State.Round);
        }

        [Test]
        public void DiscoveryOn_ActOneShopIsLimitedToFourReadableFamiliesAndDeterministic()
        {
            Assert.AreEqual(4, RunEngine.DiscoveryFamilies.Length);
            for (ulong seed = 1; seed <= 25; seed++)
            {
                var a = _engine.Create(seed, discovery: true);
                var b = _engine.Create(seed, discovery: true);
                Assert.IsTrue(a.Discovery);
                Assert.IsTrue(_engine.IsDiscoveryAct(a));

                var pool = _engine.ShopPool(a);
                CollectionAssert.AreEqual(pool.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                    _engine.ShopPool(b).OrderBy(x => x, StringComparer.Ordinal).ToArray());
                Assert.IsNotEmpty(pool);

                // Toutes les recrues de la rotation Acte 1 appartiennent aux 4 familles Découverte (≤ 6 par coût).
                var byCost = new Dictionary<int, int>();
                foreach (string id in pool)
                {
                    var def = ((UnitData)_db.FindById(id)).ToDefinition();
                    Assert.IsTrue(RunEngine.IsDiscoveryUnit(def), $"Recrue hors familles Découverte : {id}");
                    int cost = _engine.GetCost(id);
                    byCost[cost] = byCost.TryGetValue(cost, out int n) ? n + 1 : 1;
                }
                CollectionAssert.IsSubsetOf(new[] { 1, 2, 3 }, byCost.Keys);
                foreach (var count in byCost.Values)
                    Assert.LessOrEqual(count, RunEngine.RotationPerCost);

                CollectionAssert.AreEqual(a.Players[0].Offers, b.Players[0].Offers);

                // Relances sur plusieurs rangs pendant tout l'Acte 1.
                a.Players[0].Lueurs = 50;
                a.Players[0].Rank = 5;
                b.Players[0].Lueurs = 50;
                b.Players[0].Rank = 5;
                for (int round = 1; round <= 7; round++)
                {
                    a.Round = round;
                    b.Round = round;
                    for (int roll = 0; roll < 4; roll++)
                    {
                        Assert.IsTrue(_engine.Apply(a, Command.Reroll(0, round)).Success);
                        Assert.IsTrue(_engine.Apply(b, Command.Reroll(0, round)).Success);
                        CollectionAssert.AreEqual(a.Players[0].Offers, b.Players[0].Offers);
                        foreach (string id in a.Players[0].Offers)
                        {
                            Assert.IsFalse(string.IsNullOrEmpty(id));
                            var def = ((UnitData)_db.FindById(id)).ToDefinition();
                            Assert.IsTrue(RunEngine.IsDiscoveryUnit(def),
                                $"Offre Acte 1 hors mode Découverte (graine {seed}, round {round}) : {id}");
                        }
                    }
                }
            }
        }

        [Test]
        public void DiscoveryOn_ActOneTerrainUsesOnlyTwoSimpleKinds()
        {
            var seen = new HashSet<TerrainKind>();
            var allowed = new HashSet<TerrainKind>(TerrainCell.DiscoveryTerrains);
            Assert.AreEqual(2, allowed.Count);

            for (ulong seed = 1; seed <= 40; seed++)
            {
                var state = _engine.Create(seed, discovery: true);
                for (int round = 1; round <= 7; round++)
                {
                    state.Round = round;
                    var cells = _engine.TerrainFor(state);
                    CollectionAssert.AreEqual(cells, _engine.TerrainFor(state));
                    Assert.That(cells.Length, Is.InRange(2, 3));
                    Assert.AreEqual(2, cells.Select(t => t.Side).Distinct().Count());
                    foreach (var cell in cells)
                    {
                        Assert.IsTrue(allowed.Contains(cell.Kind),
                            $"Terrain inattendu en Acte 1 Découverte (graine {seed}, round {round}) : {cell.Kind}");
                        seen.Add(cell.Kind);
                    }
                }
            }
            CollectionAssert.AreEquivalent(allowed, seen, "Les deux terrains simples doivent apparaître sur l'échantillon.");
        }

        [Test]
        public void DiscoveryOn_ActTwoRestoresNormalRotationAndTerrainAndKeepsSaveValid()
        {
            bool sawNonDiscoveryUnitInAct2 = false;
            bool sawAdvancedTerrainInAct2 = false;
            var simpleTerrains = new HashSet<TerrainKind>(TerrainCell.DiscoveryTerrains);

            for (ulong seed = 1; seed <= 15; seed++)
            {
                var discovery = _engine.Create(seed, discovery: true);
                var normal = _engine.Create(seed, discovery: false);

                // Achat en Acte 1 puis sauvegarde/reprise.
                string boughtId = discovery.Players[0].Offers[0];
                int buySlot = 0;
                discovery.Players[0].Lueurs = 20;
                var buy = _engine.Apply(discovery, Command.Buy(0, 1, buySlot, boughtId));
                Assert.IsTrue(buy.Success);
                int boughtInstance = buy.CreatedInstanceIds[0];

                var reloaded = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(discovery));
                Assert.IsTrue(_engine.ValidateLoad(reloaded).Success);
                Assert.IsTrue(reloaded.Discovery);

                // Passage en Acte 2 : rotation et terrain reviennent exactement à la normale.
                reloaded.Round = 8;
                normal.Round = 8;
                Assert.IsFalse(_engine.IsDiscoveryAct(reloaded));
                // Même progression (l'achat de Thierry peut ouvrir Ipapip).
                CollectionAssert.AreEqual(normal.Roster, reloaded.Roster);
                normal.Oaths = reloaded.Oaths;
                CollectionAssert.AreEquivalent(_engine.ShopPool(normal), _engine.ShopPool(reloaded));
                CollectionAssert.AreEqual(_engine.TerrainFor(normal), _engine.TerrainFor(reloaded));

                // Vente en Acte 2 d'une recrue achetée en Acte 1 : aucune erreur de réserve.
                Assert.IsTrue(_engine.Apply(reloaded, Command.Sell(0, 8, boughtInstance)).Success);

                reloaded.Players[0].Lueurs = 30;
                reloaded.Players[0].Rank = 5;
                for (int r = 0; r < 6; r++)
                {
                    Assert.IsTrue(_engine.Apply(reloaded, Command.Reroll(0, 8)).Success);
                    foreach (string id in reloaded.Players[0].Offers)
                        if (!string.IsNullOrEmpty(id) && !RunEngine.IsDiscoveryUnit(((UnitData)_db.FindById(id)).ToDefinition()))
                            sawNonDiscoveryUnitInAct2 = true;
                }

                for (int round = 8; round <= 15; round++)
                {
                    reloaded.Round = round;
                    normal.Round = round;
                    var cells = _engine.TerrainFor(reloaded);
                    CollectionAssert.AreEqual(_engine.TerrainFor(normal), cells);
                    if (cells.Any(c => !simpleTerrains.Contains(c.Kind)))
                        sawAdvancedTerrainInAct2 = true;
                }
            }

            Assert.IsTrue(sawNonDiscoveryUnitInAct2, "L'Acte 2 doit rouvrir les autres familles.");
            Assert.IsTrue(sawAdvancedTerrainInAct2, "L'Acte 2 doit rouvrir les autres terrains.");
        }

        [Test]
        public void ProfileDiscoveryRules_AutoSoloFirstTwoRunsAtThreatZeroAndNeverDuo()
        {
            var profile = CampProfile.New();
            Assert.IsTrue(profile.UseDiscovery(players: 1));
            Assert.IsFalse(profile.UseDiscovery(players: 2), "Désactivée en duo.");

            // Coupée par la case à cocher.
            profile.DiscoveryDisabled = true;
            Assert.IsFalse(profile.UseDiscovery(players: 1));
            profile = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(profile));
            Assert.IsTrue(profile.Migrate());
            Assert.IsTrue(profile.DiscoveryDisabled);
            Assert.IsFalse(profile.UseDiscovery(players: 1));

            profile.DiscoveryDisabled = false;
            var lost = new RunState { Round = 5, Phase = RunPhase.Lost, Players = new[] { new PlayerState() } };
            Assert.IsTrue(profile.Settle("run-1", lost));
            Assert.IsTrue(profile.UseDiscovery(players: 1), "Toujours active sur la 2e run.");
            Assert.IsFalse(profile.UseDiscovery(players: 1, threat: 1), "Désactivée dès que la Menace > 0.");

            Assert.IsTrue(profile.Settle("run-2", lost));
            Assert.IsFalse(profile.UseDiscovery(players: 1), "Coupée automatiquement après 2 runs.");

            // Le moteur lui-même refuse Découverte en duo ou avec Menace > 0.
            Assert.IsFalse(_engine.Create(17, playerCount: 2, discovery: true).Discovery);
            Assert.IsFalse(_engine.Create(17, playerCount: 1, threat: 1, discovery: true).Discovery);
            var invalid = _engine.Create(17, playerCount: 2, discovery: false);
            invalid.Discovery = true;
            Assert.IsFalse(_engine.ValidateLoad(invalid).Success);
        }

        [Test]
        public void DiscoveryBanners_ShowOncePerTopicAndPersistAcrossReload()
        {
            var profile = CampProfile.New();
            var topics = (DiscoveryTopic[])Enum.GetValues(typeof(DiscoveryTopic));
            Assert.AreEqual(4, topics.Length);

            foreach (var topic in topics)
            {
                Assert.IsFalse(profile.HasSeen(topic));
                Assert.IsTrue(DiscoveryBanners.TryConsume(profile, topic, out var banner));
                Assert.AreEqual(DiscoveryBanners.TagLabel, banner.Tag);
                Assert.IsNotEmpty(banner.Title);
                Assert.IsNotEmpty(banner.Body);
                Assert.IsTrue(profile.HasSeen(topic));

                // Second appel : ne revient jamais.
                Assert.IsFalse(DiscoveryBanners.TryConsume(profile, topic, out _));
            }

            // Persistance JSON du profil.
            var reloaded = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(profile));
            Assert.IsTrue(reloaded.Migrate());
            foreach (var topic in topics)
            {
                Assert.IsTrue(reloaded.HasSeen(topic));
                Assert.IsFalse(DiscoveryBanners.TryConsume(reloaded, topic, out _));
            }

            // Compatibilité avec un ancien profil v3 sans les champs de découverte.
            var legacy = JsonUtility.FromJson<CampProfile>(
                @"{""Version"":3,""Archives"":10,""Paid"":[""r1""],""Unlocked"":[]}");
            Assert.IsTrue(legacy.Migrate());
            Assert.IsTrue(legacy.UseDiscovery(1));
            Assert.IsFalse(legacy.HasSeen(DiscoveryTopic.Terrain));
        }

        [Test]
        public void DiscoveryBanners_DetectPreparationAndCombatTriggersOnceEach()
        {
            var aurun = ((UnitData)_db.FindById("auron")).ToDefinition();
            var thierry = ((UnitData)_db.FindById("thierry")).ToDefinition();
            var dorchadas = ((UnitData)_db.FindById("dorchadas")).ToDefinition();
            var tavernier = ((UnitData)_db.FindById("tavernier")).ToDefinition();

            // Préparation : terrain + combinaison d'éléments (Céleste + Néant = Éclipse).
            var terrain = new[] { new TerrainCell(CombatSide.Player, BoardRow.Front, 0, TerrainKind.Altar) };
            var withoutCombo = DiscoveryBanners.PreparationTopics(terrain, new[] { aurun, thierry }).ToArray();
            CollectionAssert.AreEqual(new[] { DiscoveryTopic.Terrain }, withoutCombo);

            var withCombo = DiscoveryBanners.PreparationTopics(terrain, new[] { aurun, dorchadas }).ToArray();
            CollectionAssert.AreEqual(new[] { DiscoveryTopic.Terrain, DiscoveryTopic.ElementCombo }, withCombo);

            // Combat : Ultime, Combinaison et Effet sur la durée chacun consommé une seule fois.
            var state = _engine.Create(17, discovery: true);
            state.Players[0].Rank = 4;
            state.Players[0].Units.Add(new RunUnit { InstanceId = state.NextUnitId++, Id = "dorchadas", Row = BoardRow.Back, Column = 1 });
            state.Players[0].Units.Add(new RunUnit { InstanceId = state.NextUnitId++, Id = "tavernier", Row = BoardRow.Front, Column = 2 });
            var setup = _engine.BuildCombatSetup(state, PrototypeManor.Enemies(_db, 7));
            var combat = CombatSimulator.Run(setup);
            var replay = new CombatReplay(combat);

            var profile = CampProfile.New();
            var shown = new List<DiscoveryTopic>();
            while (replay.Step())
            {
                foreach (var topic in DiscoveryBanners.CombatTopics(replay))
                    if (DiscoveryBanners.TryConsume(profile, topic, out _))
                        shown.Add(topic);
            }

            Assert.Contains(DiscoveryTopic.Ultimate, shown);
            // #133 : la combinaison n'a lieu que si le combat dure assez ; la préparation la couvre déjà ci-dessus.
            if (combat.Events.Any(e => e.Type == CombatEventType.Combo)) Assert.Contains(DiscoveryTopic.ElementCombo, shown);
            Assert.Contains(DiscoveryTopic.LastingEffect, shown);
            Assert.AreEqual(shown.Distinct().Count(), shown.Count, "Aucun bandeau ne doit s'afficher deux fois.");
        }
    }
}
