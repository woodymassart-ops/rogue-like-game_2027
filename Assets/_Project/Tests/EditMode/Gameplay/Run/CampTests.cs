using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;
using static RogueLikeGame.Gameplay.Run.CampChoice;

namespace RogueLikeGame.Tests.EditMode.Gameplay
{
    public sealed class CampTests
    {
        [Test]
        public void TreeCostsPersistAndResetExactlyOnce()
        {
            var p = CampProfile.New();
            Assert.IsFalse(p.UnlockTier(1));
            Assert.IsFalse(p.UnlockTier(2));
            p.Archives = HeroTree.MaxCost; // 40 Archives (4 + 8 + 12 + 16)
            for (int tier = 1; tier <= HeroTree.TierCount; tier++)
            {
                int before = p.Archives;
                Assert.AreEqual(4 * tier, HeroTree.Cost(tier));
                Assert.IsTrue(p.UnlockTier(tier));
                Assert.AreEqual(before - 4 * tier, p.Archives);
                Assert.AreEqual(1, p.Tree.Choice(tier), "Option 1 active par défaut au déblocage.");
            }
            Assert.IsFalse(p.UnlockTier(HeroTree.TierCount + 1));
            Assert.AreEqual(0, p.Archives);
            p = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(p));
            Assert.IsTrue(p.Migrate());
            Assert.IsTrue(p.Validate());
            Assert.AreEqual(HeroTree.MaxCost, p.Tree.Refund);
            p.ResetTree();
            p.ResetTree();
            Assert.AreEqual(HeroTree.MaxCost, p.Archives);
            Assert.AreEqual(0, p.Tree.Refund);
            Assert.AreEqual(0, p.Tree.Unlocked);
            Assert.AreEqual(0, p.Tree.ActiveCount);
        }

        [Test]
        public void TreeChoicesAreMutuallyExclusiveAndFreeToSwitch()
        {
            Assert.AreEqual(HeroTree.TierCount, HeroTreeCatalog.Tiers.Length);
            foreach (var tier in HeroTreeCatalog.Tiers)
            {
                Assert.AreEqual(HeroTree.Cost(tier.Tier), tier.Cost);
                Assert.IsNotEmpty(tier.First.Name);
                Assert.IsNotEmpty(tier.First.Description);
                Assert.IsNotEmpty(tier.Second.Name);
                Assert.IsNotEmpty(tier.Second.Description);
            }

            var p = CampProfile.New();
            p.Archives = 24; // Débloque paliers 1 (4), 2 (8), 3 (12) ; palier 4 (16) reste verrouillé.
            Assert.IsTrue(p.UnlockNextTier(1));
            Assert.IsTrue(p.UnlockNextTier(2));
            Assert.IsTrue(p.UnlockNextTier(1));
            Assert.AreEqual(0, p.Archives);
            Assert.IsFalse(p.UnlockTier(4));
            Assert.IsFalse(p.SelectOption(4, 1), "Palier verrouillé non sélectionnable.");
            Assert.IsFalse(p.SelectOption(1, 3), "Option hors bornes refusée.");
            Assert.IsFalse(p.SelectOption(1, -1), "Option négative refusée.");

            for (int tier = 1; tier <= 3; tier++)
            {
                Assert.IsTrue(p.SelectOption(tier, 1));
                Assert.IsTrue(p.Tree.IsActive(tier, 1));
                Assert.IsFalse(p.Tree.IsActive(tier, 2));

                // Changement gratuit vers l'option 2 : désactive l'option 1.
                Assert.IsTrue(p.SelectOption(tier, 2));
                Assert.IsFalse(p.Tree.IsActive(tier, 1));
                Assert.IsTrue(p.Tree.IsActive(tier, 2));
                Assert.AreEqual(0, p.Archives);

                // Retour gratuit au trait de base (0) puis réactivation de l'option 1.
                Assert.IsTrue(p.SelectOption(tier, 0));
                Assert.IsFalse(p.Tree.IsActive(tier, 1));
                Assert.IsFalse(p.Tree.IsActive(tier, 2));
                Assert.IsTrue(p.SelectOption(tier, 1));
            }

            p = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(p));
            Assert.IsTrue(p.Validate());
            Assert.AreEqual(3, p.Tree.Unlocked);
            Assert.AreEqual(1, p.Tree.Choice1);
            Assert.AreEqual(1, p.Tree.Choice2);
            Assert.AreEqual(1, p.Tree.Choice3);
            Assert.AreEqual(0, p.Tree.Choice4);

            // Invariant : un choix sur un palier verrouillé invalide le profil.
            p.Tree.Choice4 = 1;
            Assert.IsFalse(p.Tree.Valid);
            Assert.IsFalse(p.Validate());
        }

        [TestCase(2, 0, 0, 5, 2, 5, 12)]
        [TestCase(2, 1, 0, 16, 2, 20, 12)]
        [TestCase(1, 1, 1, 0, 2, 0, 12)]
        [TestCase(4, 4, 4, 3, 4, 83, 40)]
        [TestCase(0, 0, 0, 10, 0, 10, 0)]
        public void LegacyV3TreeMigratesWithoutLosingArchivesOrProgress(
            int blade, int guard, int veil, int wallet,
            int expectedUnlocked, int expectedWallet, int expectedRefund)
        {
            string json = $@"{{""Version"":3,""Archives"":{wallet},""Paid"":[""r1""],""Unlocked"":[],""Tree"":{{""Blade"":{blade},""Guard"":{guard},""Veil"":{veil}}}}}";
            var p = JsonUtility.FromJson<CampProfile>(json);
            int totalBefore = wallet + p.Tree.LegacyRefund;
            Assert.IsTrue(p.Migrate());
            Assert.IsTrue(p.Validate());
            Assert.AreEqual(CampProfile.CurrentVersion, p.Version);
            Assert.AreEqual(expectedUnlocked, p.Tree.Unlocked);
            Assert.AreEqual(expectedWallet, p.Archives);
            Assert.AreEqual(expectedRefund, p.Tree.Refund);
            Assert.AreEqual(totalBefore, p.Archives + p.Tree.Refund, "Aucune Archive perdue ni créée.");
            Assert.AreEqual(0, p.Tree.Blade);
            Assert.AreEqual(0, p.Tree.Guard);
            Assert.AreEqual(0, p.Tree.Veil);
            for (int t = 1; t <= HeroTree.TierCount; t++)
                Assert.AreEqual(t <= expectedUnlocked ? 1 : 0, p.Tree.Choice(t), $"Palier {t}");

            // Idempotence et résistance aux profils v3 corrompus.
            Assert.IsTrue(p.Migrate());
            Assert.IsTrue(p.Validate());
            var bad = JsonUtility.FromJson<CampProfile>(
                @"{""Version"":3,""Archives"":10,""Paid"":[],""Unlocked"":[],""Tree"":{""Blade"":5,""Guard"":0,""Veil"":0}}");
            Assert.IsFalse(bad.Migrate());
            Assert.IsFalse(bad.Validate());
        }

        [Test]
        public void LegacyPurchasesRefundOnce()
        {
            var p = JsonUtility.FromJson<CampProfile>(
                @"{""Version"":2,""Archives"":3,""Paid"":[""done""],""Unlocked"":[1,2,3,4,5,6,7],""Kit"":{""Talent"":1,""Tool"":5}}");
            Assert.IsTrue(p.Migrate());
            Assert.IsTrue(p.Migrate());
            Assert.AreEqual(45, p.Archives);
            Assert.AreEqual(0, p.Kit.Cost);
            Assert.IsEmpty(p.Unlocked);
            Assert.Contains("done", p.Paid);
        }

        [Test]
        public void OnlyVictoryAtFrontierOpensOneLevel()
        {
            var p = CampProfile.New();
            var state = new RunState { Round = 22, Players = new[] { new PlayerState() }, Phase = RunPhase.Lost };
            Assert.IsTrue(p.Settle("lost", state));
            Assert.IsFalse(p.ChooseThreat(1));
            state.Phase = RunPhase.Won;
            for (int i = 0; i <= 5; i++)
            {
                Assert.IsTrue(p.ChooseThreat(i));
                state.Threat = i;
                Assert.AreEqual(510 * (10 + i) / 10, new RunScore(state).Total);
                Assert.IsTrue(p.Settle("win" + i, state));
                Assert.IsFalse(p.Settle("win" + i, state));
                Assert.AreEqual(System.Math.Min(5, i + 1), p.MaxThreat);
            }
            Assert.IsFalse(p.ChooseThreat(6));
        }

        [Test]
        public void GoblinAndSpiritHeroesDoNotJoinRacialSynergies()
        {
            UnitDefinition Hero(Race race) => new UnitDefinition("auron", "Auron", race, Element.Celestial, 70, 6, 5);
            var engine = new RunEngine(System.Array.Empty<CatalogUnit>(), Hero(Race.Goblin), Hero(Race.Spirit));
            var unit = new RunUnit { Hero = true, Id = "auron" };
            for (int seat = 0; seat < 2; seat++)
            {
                var definition = engine.DefinitionOf(unit, seat);
                Assert.AreEqual(Race.None, definition.Race);
                Assert.AreEqual(Element.Celestial, definition.Element);
            }
        }

        [Test]
        public void HeroRaceIsNeutralAndThreatStacks()
        {
            var assets = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(assets);
                var engine = PrototypeManor.CreateEngine(db, 22);
                var baseline = engine.Create(17);
                var baselineHero = engine.PreparedDefinition(baseline, baseline.Players[0].Units.Single(u => u.Hero), 0);
                var foe = new UnitDefinition("test", "Cible", Race.None, Element.None, 100, 4, 5);
                var enemies = new[] { new RunEnemy(new UnitPlacement(foe, CombatSide.Enemy, BoardRow.Front, 0), 1) };
                var chosen = HeroTree.WithChoices(4, 1, 2, 1, 1); // Flamme, Lances de braise, Rempart, Jugement en ligne
                for (int i = 0; i <= 5; i++)
                {
                    var s = engine.Create(17, threat: i);
                    Assert.AreEqual(baseline.Veil - (i > 0 ? 2 : 0), s.Veil);
                    Assert.AreEqual(baseline.Players[0].Lueurs - (i >= 4 ? 1 : 0), s.Players[0].Lueurs);
                    Assert.AreEqual(i == 5 ? 2 : i >= 3 ? 1 : 0, s.ChallengeMode);
                    int lueursBefore = s.Players[0].Lueurs;
                    RunEngine.ApplyTree(s, 0, chosen);
                    Assert.AreEqual(lueursBefore, s.Players[0].Lueurs, "Aucun bonus de Lueurs gratuit.");
                    Assert.IsFalse(s.Players[0].FreeRoll, "Aucune relance gratuite.");
                    Assert.IsTrue(engine.ValidateLoad(s).Success);
                    s.Round = 7;
                    var setup = engine.BuildCombatSetup(s, enemies);
                    var hero = setup.Placements.First(x => x.Side == CombatSide.Player).Definition;
                    Assert.AreEqual(Race.None, hero.Race);
                    Assert.AreEqual(Element.Flame, hero.Element);
                    Assert.AreEqual(baselineHero.MaxHealth * 108 / 100, hero.MaxHealth); // #157 : +2 % par palier (plafond méta +15 %)
                    Assert.AreEqual(baselineHero.Attack - 1, hero.Attack);
                    Assert.AreEqual(baselineHero.Armor, hero.Armor);
                    Assert.AreEqual(0, hero.CritChancePercent);
                    Assert.IsTrue(hero.Offensive.Effects.Any(e => e.Kind == EffectKind.Burn));
                    Assert.AreEqual(TargetRule.SelfAndAdjacentAllies, hero.Defensive.Targeting);
                    Assert.AreEqual(TargetRule.EnemyColumn, hero.Ultimate.Targeting);
                    var mods = setup.StartModifiers.Where(x => x.Side == CombatSide.Enemy);
                    Assert.AreEqual(i == 5 ? 20 : i >= 2 ? 10 : 0, mods.Sum(x => x.MaxHealth));
                    Assert.AreEqual(i == 5 ? 2 : i >= 3 ? 1 : 0, mods.Sum(x => x.Attack));
                }
            }
            finally { foreach (var asset in assets) Object.DestroyImmediate(asset); }
        }

        [Test]
        public void DomainSurvivesTreeResetAndRemainsSpecificToEachSeat()
        {
            var profile = CampProfile.New();
            profile.Archives = 82;
            while (profile.UnlockNextTier()) { }
            while (profile.Unlock(profile.NextUpgrade)) { }
            Assert.AreEqual(0, profile.Archives);
            Assert.AreEqual(15, profile.RunTree.HealthBonus);
            profile.ResetTree();
            Assert.AreEqual(40, profile.Archives);
            Assert.AreEqual(7, profile.RunTree.HealthBonus);
            Assert.IsTrue(profile.Validate());

            var assets = new List<ScriptableObject>();
            try
            {
                var engine = PrototypeManor.CreateEngine(PrototypeGenerator.GenerateInMemory(assets), 22);
                var state = engine.Create(17, 2);
                int Health(int seat) => engine.PreparedDefinition(state,
                    state.Players[seat].Units.Single(u => u.Hero), seat).MaxHealth;
                int first = Health(0), second = Health(1);
                RunEngine.ApplyTree(state, 1, profile.ForHero(1));
                Assert.AreEqual(first, Health(0));
                Assert.AreEqual(second * 107 / 100, Health(1));
                Assert.AreEqual(second * 107 / 100, Health(1), "Le bonus ne se cumule pas à chaque aperçu.");
            }
            finally
            {
                foreach (var asset in assets) UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void ExclusiveChoicesStayWithinPowerBoundsAndPreserveBaseFingerprint()
        {
            var assets = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(assets);
                var engine = PrototypeManor.CreateEngine(db, 22);
                var baseState = engine.Create(17);
                var baseHero = engine.PreparedDefinition(baseState, baseState.Players[0].Units.Single(u => u.Hero), 0);

                // Empreinte sans arbre strictement déterministe et identique à la base.
                var baseFight1 = CombatSimulator.Run(engine.BuildCombatSetup(baseState, PrototypeManor.Enemies(db, 1, 1)));
                var baseFight2 = CombatSimulator.Run(engine.BuildCombatSetup(engine.Create(17), PrototypeManor.Enemies(db, 1, 1)));
                Assert.AreEqual(baseFight1.Fingerprint, baseFight2.Fingerprint);

                // Toutes les 81 combinaisons valides restent bornées en stats et sans bonus économiques.
                for (int c1 = 0; c1 <= 2; c1++)
                for (int c2 = 0; c2 <= 2; c2++)
                for (int c3 = 0; c3 <= 2; c3++)
                for (int c4 = 0; c4 <= 2; c4++)
                {
                    var tree = HeroTree.WithChoices(4, c1, c2, c3, c4);
                    var s = engine.Create(17);
                    RunEngine.ApplyTree(s, 0, tree);
                    Assert.AreEqual(baseState.Players[0].Lueurs, s.Players[0].Lueurs);
                    Assert.IsFalse(s.Players[0].FreeRoll);
                    var unit = s.Players[0].Units.Single(u => u.Hero);
                    Assert.AreEqual(c2 == 1 ? BoardRow.Back : BoardRow.Front, unit.Row);
                    var def = engine.PreparedDefinition(s, unit, 0);
                    Assert.AreEqual(Race.None, def.Race);
                    Assert.AreEqual(baseHero.MaxHealth * 108 / 100, def.MaxHealth); // #157 : +2 % par palier
                    Assert.LessOrEqual(def.Attack, baseHero.Attack);
                    Assert.AreEqual(baseHero.Armor, def.Armor);
                    Assert.AreEqual(baseHero.Speed, def.Speed);
                    Assert.AreEqual(0, def.CritChancePercent);
                    int mana = baseHero.StartingMana + (c1 == 1 ? 25 : 0) + (c3 == 2 ? 15 : 0);
                    Assert.AreEqual(System.Math.Min(def.MaxMana, mana), def.StartingMana);
                    if (c2 == 1)
                        Assert.AreEqual(c1 == 2 ? 2 : 4, def.Offensive.Effects[0].Flat);
                    if (c3 == 1)
                        Assert.AreEqual(14, def.Defensive.Effects[0].Flat);
                    if (c4 == 1)
                        Assert.AreEqual(14, def.Ultimate.Effects[0].Flat);
                    if (c3 == 2)
                        Assert.Less(def.Defensive.Effects[0].Flat, baseHero.Defensive.Effects[0].Flat);
                }

                // Vérifier les options 2 de chaque palier (Néant, Lances de portée, Élan tactique, Lien d'essence).
                var alt = engine.Create(17);
                RunEngine.ApplyTree(alt, 0, HeroTree.WithChoices(4, 2, 1, 2, 2));
                var altHeroUnit = alt.Players[0].Units.Single(u => u.Hero);
                var altDef = engine.PreparedDefinition(alt, altHeroUnit, 0);
                Assert.AreEqual(Element.Void, altDef.Element);
                Assert.AreEqual(BoardRow.Back, altDef.PreferredRow);
                Assert.AreEqual(TargetRule.EnemyBackRowFirst, altDef.Offensive.Targeting);
                Assert.AreEqual(15, altDef.StartingMana);
                Assert.IsTrue(altDef.Ultimate.Effects.Any(e => e.Kind == EffectKind.Summon));

                // Aucun bouclier cumulable caché dans StartBonuses (même à 4 paliers débloqués).
                var altSetup = engine.BuildCombatSetup(alt, PrototypeManor.Enemies(db, 1, 1));
                var heroMod = altSetup.StartModifiers.FirstOrDefault(m =>
                    m.Side == CombatSide.Player && m.Row == altHeroUnit.Row && m.Column == altHeroUnit.Column);
                Assert.AreEqual(0, heroMod?.Shield ?? 0);

                // Déterminisme en combat pour deux builds exclusifs complets.
                var runA = CombatSimulator.Run(altSetup);
                var altCopy = engine.Create(17);
                RunEngine.ApplyTree(altCopy, 0, HeroTree.WithChoices(4, 2, 1, 2, 2));
                var runB = CombatSimulator.Run(engine.BuildCombatSetup(altCopy, PrototypeManor.Enemies(db, 1, 1)));
                Assert.AreEqual(runA.Fingerprint, runB.Fingerprint);
            }
            finally { foreach (var asset in assets) Object.DestroyImmediate(asset); }
        }

        [Test]
        public void CheckpointsKeepLegacyRulesAndNewTrees()
        {
            var assets = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(assets);
                var engine = PrototypeManor.CreateEngine(db, 22);
                var old = new SoloRun(engine, 77, null, challengeMode: 2);
                string emptyTree = JsonUtility.ToJson(default(HeroTree));
                string json = old.Save().Replace("\"Threat\":0,", "")
                    .Replace("\"Tree\":" + emptyTree + ",", "");
                var resumed = new SoloRun(engine, 1, null);
                Assert.IsTrue(resumed.TryLoad(json, out _));
                Assert.AreEqual(2, resumed.State.ChallengeMode);
                Assert.AreEqual(0, resumed.State.Threat);
                Assert.AreEqual(0, resumed.Player.Tree.Refund);

                // Reprise d'une sauvegarde de partie v3 avec anciens rangs Blade/Guard/Veil.
                string legacyRunJson = old.Save().Replace("\"Tree\":" + emptyTree, "\"Tree\":{\"Blade\":2,\"Guard\":1,\"Veil\":0}");
                Assert.IsTrue(resumed.TryLoad(legacyRunJson, out _));
                Assert.AreEqual(2, resumed.Player.Tree.Unlocked);
                Assert.AreEqual(1, resumed.Player.Tree.Choice1);
                Assert.AreEqual(1, resumed.Player.Tree.Choice2);
                Assert.AreEqual(0, resumed.Player.Tree.Blade);

                var current = new SoloRun(engine, 88, null, threat: 4);
                RunEngine.ApplyTree(current.State, 0, HeroTree.WithChoices(4, 2, 1, 2, 1));
                Assert.IsTrue(resumed.TryLoad(current.Save(), out _));
                Assert.AreEqual(current.Player.Tree, resumed.Player.Tree);
                Assert.AreEqual(current.Player.Lueurs, resumed.Player.Lueurs);
                Assert.AreEqual(4, resumed.State.Threat);
            }
            finally { foreach (var asset in assets) Object.DestroyImmediate(asset); }
        }

        [TestCase(Spur, CampPlace.Workshop)]
        [TestCase(Front, CampPlace.Tent)]
        [TestCase(Guard, CampPlace.Chapel)]
        public void BuildingsFollowUnlocksEvenWithEmptyKit(CampChoice choice, CampPlace place)
        {
            var profile = CampProfile.New();
            profile.Archives = 8;
            Assert.AreEqual(1, CampHub.Version(profile, CampPlace.Fire));
            Assert.IsTrue(profile.Unlock(choice));
            foreach (CampPlace site in System.Enum.GetValues(typeof(CampPlace)))
                Assert.AreEqual(site == place || site == CampPlace.Fire ? 2 : 1, CampHub.Version(profile, site));
        }

        // #133 : progression par distance, indépendante du score.
        [TestCase(10, RunPhase.Lost, 1, 0, 1, 0, 260, 4)]
        [TestCase(22, RunPhase.Won, 2, 1, 3, 1, 700, 9)]
        [TestCase(1, RunPhase.Lost, 0, 0, 0, 0, 30, 1)]
        public void ScoreConvertsToArchives(int round, RunPhase phase, int mini, int boss,
            int elites, int stars, int total, int gain)
        {
            var player = new PlayerState { Lueurs = 18 };
            if (stars > 0) player.Units.Add(new RunUnit { Stars = 3 });
            var run = new RunState { Round = round, Phase = phase, MiniBossWins = mini,
                BossWins = boss, EliteWins = elites, Players = new[] { player } };
            var score = new RunScore(run);
            Assert.AreEqual(total, score.Total);
            Assert.AreEqual(gain, score.Archives);
            var profile = CampProfile.New();
            Assert.IsTrue(profile.Settle("test", run));
            Assert.AreEqual(gain, profile.Archives);
        }

        [Test]
        public void DuoSharesOneReceiptAndTipsSurviveReload()
        {
            var run = new RunState { Round = 14, Attempt = 1, Phase = RunPhase.Lost, MiniBossWins = 1,
                Players = new[] { new PlayerState { Lueurs = 8 }, new PlayerState { Lueurs = 10 } } };
            run.Players[1].Units.Add(new RunUnit { Stars = 3, OnBench = true });
            var score = new RunScore(run);
            Assert.AreEqual(340, score.Total);
            Assert.AreEqual(3, score.Tips.Count);
            StringAssert.Contains("18 lueurs", score.Tips[0]);
            StringAssert.Contains("réserve", score.Tips[1]);
            StringAssert.Contains("2 fois", score.Tips[2]);
            var profile = CampProfile.New();
            Assert.IsTrue(profile.Settle("duo", run));
            profile = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(profile));
            run = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(run));
            CollectionAssert.AreEqual(score.Tips, new RunScore(run).Tips);
            Assert.IsTrue(profile.Migrate());
            Assert.IsFalse(profile.Settle("duo", run));
            Assert.AreEqual(5, profile.Archives);
            Assert.AreEqual(5, profile.LastGain);
            Assert.AreEqual(1, profile.Paid.Count);
        }

        [Test]
        public void BestiaryHasAStoryForEveryCharacter()
        {
            var assets = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(assets);
                foreach (var unit in db.Entries.OfType<UnitData>())
                    Assert.IsNotEmpty(UiText.Story(unit.Id, "bio"), unit.Id);
            }
            finally
            {
                foreach (var asset in assets) Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void BestiaryMigratesAndCountsUniqueDiscoveriesAfterReload()
        {
            var profile = CampProfile.New();
            profile.Version = 7;
            profile.Archives = 12;
            profile.Discovered = null;
            Assert.IsTrue(profile.Migrate());
            Assert.AreEqual(0, profile.DiscoveryCount);
            Assert.IsFalse(profile.Discover(""));
            Assert.IsTrue(profile.Discover("auron"));
            Assert.IsTrue(profile.Discover("brok"));
            var loaded = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(profile));
            Assert.IsTrue(loaded.Migrate());
            Assert.IsFalse(loaded.Discover("auron"));
            Assert.AreEqual(2, loaded.DiscoveryCount);
            Assert.Contains("brok", loaded.Discovered);
            Assert.AreEqual(12, loaded.Archives);
        }

        [Test]
        public void CircuitWrapsAndReverses()
        {
            var current = CampPlace.Gate;
            foreach (var next in new[] { CampPlace.Chapel, CampPlace.Tent, CampPlace.Fire, CampPlace.Workshop, CampPlace.Bestiary, CampPlace.Gate })
            {
                Assert.AreEqual(next, CampHub.Step(current, true));
                Assert.AreEqual(current, CampHub.Step(next, false));
                current = next;
            }
        }

        [Test]
        public void CheckpointRestoresKitAndReceiptAcrossTwoLoads()
        {
            var assets = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(assets);
                SoloRun Start() => new SoloRun(PrototypeManor.CreateEngine(db, 22), 17, null);
                var run = Start();
                int before = run.Player.Lueurs;
                Assert.IsTrue(run.Engine.PrepareCamp(run.State, new CampKit { Talent = Front, Tool = Spur }));
                Assert.AreEqual(before - 1, run.Player.Lueurs);
                Assert.IsFalse(run.Engine.PrepareCamp(run.State, new CampKit { Tool = Incense }));
                string save = run.Save();
                var profile = CampProfile.New();
                Assert.IsFalse(profile.Settle(run.RunId, run.State));
                for (int i = 0; i < 2; i++)
                {
                    var resumed = Start();
                    Assert.IsTrue(resumed.TryLoad(save, out _));
                    Assert.AreEqual(run.RunId, resumed.RunId);
                    Assert.AreEqual(Front, resumed.Player.Camp.Talent);
                    Assert.AreEqual(2, resumed.Player.Units[0].Items.Count);
                    resumed.State.Round = 10;
                    resumed.State.MiniBossWins = 1;
                    resumed.State.EliteWins = 1;
                    resumed.State.Phase = RunPhase.Lost;
                    Assert.AreEqual(i == 0, profile.Settle(resumed.RunId, resumed.State));
                    profile = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(profile));
                    Assert.IsTrue(profile.Migrate());
                    Assert.AreEqual(4, profile.Archives);
                }
                var another = Start();
                another.State.Round = 22;
                another.State.MiniBossWins = 2;
                another.State.BossWins = 1;
                another.State.EliteWins = 3;
                another.State.Phase = RunPhase.Won;
                Assert.IsTrue(profile.Settle(another.RunId, another.State));
                Assert.AreEqual(13, profile.Archives);
            }
            finally { foreach (var asset in assets) Object.DestroyImmediate(asset); }
        }

        [Test]
        public void SwitchFreeOfChargeAndRejectOverspend()
        {
            var p = CampProfile.New();
            p.Archives = 24;
            Assert.IsFalse(p.Unlock(Back));
            Assert.IsFalse(p.Select(new CampKit { Talent = Front }));
            foreach (var c in new[] { Front, Back, Guard, Spur }) Assert.IsTrue(p.Unlock(c));
            Assert.IsFalse(p.Unlock(Spur));
            Assert.IsFalse(p.Unlock(Assault));
            Assert.IsTrue(p.Select(new CampKit { Talent = Front, Tool = Spur }));
            Assert.IsTrue(p.Select(new CampKit { Talent = Back, Tool = Spur }));
            Assert.IsFalse(p.Select(new CampKit { Talent = Front, Tool = Spur, Ultimate = Guard }));
            Assert.AreEqual(Back, p.Kit.Talent);
            Assert.AreEqual(3, p.Kit.Cost);
            Assert.AreEqual(0, p.Archives);
            Assert.IsTrue(p.Select(default));
        }

        [Test]
        public void MigrationPreservesWalletAndPaidRuns()
        {
            var p = new CampProfile { Version = 1, Archives = 8, Paid = new List<string> { "old" } };
            Assert.IsTrue(p.Migrate());
            Assert.AreEqual(CampProfile.CurrentVersion, p.Version);
            Assert.IsFalse(p.Settle("old", new RunState { Round = 9, Phase = RunPhase.Lost }));
            Assert.AreEqual(8, p.Archives);
            Assert.AreEqual(0, p.Kit.Cost);
            Assert.IsTrue(p.Unlock(Spur));
            Assert.IsTrue(p.Migrate());
            Assert.IsTrue(p.Owns(Spur));
            p.Version++;
            Assert.IsFalse(p.Migrate());
        }

        [Test]
        public void MetaHealthBonusIsCappedAtFifteenPercentAndDomainUpgradesUnlockVariety()
        {
            var profile = CampProfile.New();
            Assert.AreEqual(0, profile.RunTree.HealthBonus);
            Assert.AreEqual(3, profile.RelicPool);
            Assert.AreEqual(2, profile.EngineItemPool);

            profile.Archives = 82;
            while (profile.UnlockNextTier()) { }
            Assert.AreEqual(8, profile.RunTree.HealthBonus);
            foreach (var choice in new[] { Front, Back, Guard, Assault, Spur, Incense, Hourglass })
                Assert.IsTrue(profile.Unlock(choice), choice.ToString());
            Assert.AreEqual(HeroTree.MaxHealthBonus, profile.RunTree.HealthBonus);
            Assert.AreEqual(15, profile.RunTree.HealthBonus);
            Assert.GreaterOrEqual(profile.RelicPool, 5);
            Assert.GreaterOrEqual(profile.EngineItemPool, 4);

            // Même un instantané manipulé ne dépasse pas +15 % PV.
            var maxed = new HeroTree { Unlocked = HeroTree.TierCount, DomainLevel = CampProfile.DomainMax };
            Assert.LessOrEqual(maxed.HealthBonus, HeroTree.MaxHealthBonus);

            var assets = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(assets);
                var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
                var engine = PrototypeManor.CreateEngine(db, 22, rival);
                var state = engine.Create(17, 2, relicPool: profile.RelicPool, engineItemPool: profile.EngineItemPool);
                foreach (var seat in new[] { 0, 1 })
                    Assert.IsTrue(engine.Apply(state, new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = seat, Round = 1 }).Success);
                int costBefore = state.Players[0].UpgradeCost;
                RunEngine.ApplyTree(state, 0, profile.RunTree);
                var p = state.Players[0];

                // Front : +1 relance gratuite au round 1.
                Assert.IsTrue(p.FreeRoll);
                // Hourglass : -1 lueur sur le premier agrandissement au round 1.
                Assert.AreEqual(costBefore - 1, p.UpgradeCost);
                // Back : 1re recrue commune (coût 1) offerte au round 1.
                string common = db.Entries.OfType<UnitData>().First(u => u.Cost == 1).Id;
                p.Offers[0] = common;
                p.Offers[1] = common;
                Assert.AreEqual(0, engine.UnitPrice(state, p, common));
                int lueurs = p.Lueurs;
                Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, common)).Success);
                Assert.AreEqual(lueurs, p.Lueurs, "La première commune au round 1 est offerte.");
                Assert.AreEqual(1, engine.UnitPrice(state, p, common), "La deuxième commune retrouve son prix normal.");

                // Incense : relance gratuite après Mystère (le veto reste unique par acte).
                Assert.IsTrue(state.Rival.CanVeto(0));
                state.Rival.Spent[0] = true;
                Assert.IsFalse(state.Rival.CanVeto(0));
                state.Events.Pending = 4;
                p.FreeRoll = false;
                Assert.IsTrue(engine.Apply(state, Command.Mystery(1, 0, 0)).Success);
                Assert.IsTrue(p.FreeRoll, "Fil d’Ariane accorde une relance gratuite après un Mystère.");

                // Isoler la transition de salle du tirage des équipes du Rival.
                void Advance(RunState s)
                {
                    Assert.IsTrue(engine.Apply(s, Command.Ready(0, s.Round)).Success);
                    if (s.Phase == RunPhase.Preparation) return;
                    s.EnemyWeights = new[] { new EnemyWeight { Row = BoardRow.Front, Column = 0 } };
                    var win = CombatSimulator.Run(new CombatSetup(new[]
                    {
                        new UnitPlacement(new UnitDefinition("a", "A", Race.None, Element.None, 100, 50, 5),
                            CombatSide.Player, BoardRow.Front, 0),
                        new UnitPlacement(new UnitDefinition("b", "B", Race.None, Element.None, 1, 0, 1),
                            CombatSide.Enemy, BoardRow.Front, 0)
                    }, 17UL));
                    Assert.IsTrue(engine.ApplyCombatResult(s, win).Success);
                }

                // Spur : -1 lueur sur les objets (non-reliques) du Marchand.
                int merchantRound = Enumerable.Range(2, 18).First(r => engine.Map(state)[r].Doors.Contains(RoomKind.Merchant));
                int merchantDoor = engine.Map(state)[merchantRound].Doors.ToList().IndexOf(RoomKind.Merchant);
                var plain = engine.Create(17, 1, relicPool: 5, engineItemPool: 4);
                var discounted = engine.Create(17, 1, relicPool: 5, engineItemPool: 4);
                RunEngine.ApplyTree(discounted, 0, profile.RunTree);
                foreach (var run in new[] { plain, discounted })
                {
                    run.Round = merchantRound - 1;
                    run.Rival.Votes[0] = merchantDoor;
                    run.Players[0].RelicChoices = System.Array.Empty<ExpeditionRelic>();
                    Advance(run);
                }
                Assert.AreEqual(plain.Players[0].MerchantPrices[0] - 1, discounted.Players[0].MerchantPrices[0]);
                Assert.AreEqual(plain.Players[0].MerchantPrices[1] - 1, discounted.Players[0].MerchantPrices[1]);
                if (RunEngine.TryParseRelicOffer(plain.Players[0].MerchantOffers[2], out _))
                    Assert.AreEqual(RunEngine.MerchantRelicPrice, discounted.Players[0].MerchantPrices[2]);

                // Guard : relance gratuite en salle Repos même si le Voile est soigné.
                int restRound = Enumerable.Range(2, 18).First(r => engine.Map(state)[r].Doors.Contains(RoomKind.Rest));
                int restDoor = engine.Map(state)[restRound].Doors.ToList().IndexOf(RoomKind.Rest);
                var rested = engine.Create(17, 1, relicPool: 5, engineItemPool: 4);
                RunEngine.ApplyTree(rested, 0, profile.RunTree);
                rested.Round = restRound - 1;
                rested.Veil = 10;
                rested.Rival.Votes[0] = restDoor;
                rested.Players[0].RelicChoices = System.Array.Empty<ExpeditionRelic>();
                Advance(rested);
                Assert.IsTrue(rested.Players[0].FreeRoll, "Foyer béni accorde la relance gratuite au Repos.");

                // Assault : relance gratuite au début des actes II (R8) et III (R15).
                var actRun = engine.Create(17, 1, relicPool: 5, engineItemPool: 4);
                RunEngine.ApplyTree(actRun, 0, profile.RunTree);
                actRun.Round = 7;
                actRun.Players[0].FreeRoll = false;
                actRun.Players[0].RelicChoices = System.Array.Empty<ExpeditionRelic>();
                Advance(actRun);
                Assert.AreEqual(8, actRun.Round);
                Assert.IsTrue(actRun.Players[0].FreeRoll, "Souffle d'acte accorde une relance gratuite au R8.");
            }
            finally { foreach (var asset in assets) Object.DestroyImmediate(asset); }
        }

        [Test]
        public void SaveMigrationKeepsPreviousPurchasesAndLegacyDomainFallback()
        {
            var profile = CampProfile.New();
            profile.Archives = 60;
            Assert.IsTrue(profile.UnlockTier(1, 2));
            Assert.IsTrue(profile.UnlockTier(2, 1));
            Assert.IsTrue(profile.Unlock(Front));
            Assert.IsTrue(profile.Unlock(Guard));
            Assert.IsTrue(profile.Unlock(Spur));

            // Simuler une ancienne sauvegarde v8 dépourvue de DomainMask.
            string json = JsonUtility.ToJson(profile).Replace("\"DomainMask\":0,", "");
            var loaded = JsonUtility.FromJson<CampProfile>(json);
            Assert.IsTrue(loaded.Migrate());
            Assert.IsTrue(loaded.Owns(Front));
            Assert.IsTrue(loaded.Owns(Guard));
            Assert.IsTrue(loaded.Owns(Spur));
            Assert.AreEqual(2, loaded.Tree.Unlocked);
            Assert.AreEqual(2, loaded.Tree.Choice1);
            Assert.AreEqual(1, loaded.Tree.Choice2);
            Assert.AreEqual(7, loaded.RunTree.HealthBonus); // 2*2 + 3 = 7
            Assert.IsTrue(loaded.RunTree.HasDomain(Front));
            Assert.IsTrue(loaded.RunTree.HasDomain(Guard));
            Assert.IsTrue(loaded.RunTree.HasDomain(Spur));
            Assert.IsFalse(loaded.RunTree.HasDomain(Back));

            // Instantané de run hérité (DomainLevel > 0, DomainMask == 0) reste rétrocompatible.
            var legacyTree = new HeroTree { Unlocked = 3, Choice1 = 1, Choice2 = 1, Choice3 = 1, DomainLevel = 3 };
            Assert.IsTrue(legacyTree.Valid);
            Assert.AreEqual(9, legacyTree.HealthBonus);
            Assert.IsTrue(legacyTree.HasDomain(Front));
            Assert.IsTrue(legacyTree.HasDomain(Back));
            Assert.IsTrue(legacyTree.HasDomain(Guard));
            Assert.IsFalse(legacyTree.HasDomain(Assault));
        }

        [Test]
        public void DomainBadgesReflectAffordablePurchasesPerBuilding()
        {
            var profile = CampProfile.New();
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Tent));
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Chapel));
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Workshop));

            profile.Archives = 4;
            Assert.AreEqual(2, CampHub.AffordableCount(profile, CampPlace.Tent)); // Palier 1 + Front
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Chapel));
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Workshop));

            profile.Archives = 8;
            Assert.IsTrue(CampHub.CanBuyAt(profile, CampPlace.Tent));
            Assert.IsTrue(CampHub.CanBuyAt(profile, CampPlace.Chapel));
            Assert.IsTrue(CampHub.CanBuyAt(profile, CampPlace.Workshop));

            profile.Archives = 82;
            while (profile.UnlockNextTier()) { }
            while (profile.Unlock(profile.NextUpgrade)) { }
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Tent));
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Chapel));
            Assert.AreEqual(0, CampHub.AffordableCount(profile, CampPlace.Workshop));
        }
    }
}
