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
            Assert.IsFalse(p.Buy(0));
            p.Archives = 120;
            for (int b = 0; b < 3; b++)
            {
                for (int n = 1; n <= 4; n++)
                {
                    int before = p.Archives;
                    Assert.IsTrue(p.Buy(b));
                    Assert.AreEqual(before - 4 * n, p.Archives);
                }
                Assert.IsFalse(p.Buy(b));
            }
            p = JsonUtility.FromJson<CampProfile>(JsonUtility.ToJson(p));
            Assert.IsTrue(p.Migrate());
            Assert.AreEqual(120, p.Tree.Refund);
            p.ResetTree();
            p.ResetTree();
            Assert.AreEqual(120, p.Archives);
            Assert.AreEqual(0, p.Tree.Refund);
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
                var foe = new UnitDefinition("test", "Cible", Race.None, Element.None, 100, 4, 5);
                var enemies = new[] { new RunEnemy(new UnitPlacement(foe, CombatSide.Enemy, BoardRow.Front, 0), 1) };
                for (int i = 0; i <= 5; i++)
                {
                    var s = engine.Create(17, threat: i);
                    Assert.AreEqual(baseline.Veil - (i > 0 ? 2 : 0), s.Veil);
                    Assert.AreEqual(baseline.Players[0].Lueurs - (i >= 4 ? 1 : 0), s.Players[0].Lueurs);
                    Assert.AreEqual(i == 5 ? 2 : i >= 3 ? 1 : 0, s.ChallengeMode);
                    RunEngine.ApplyTree(s, 0, new HeroTree { Blade = 4, Guard = 4, Veil = 4 });
                    Assert.IsTrue(s.Players[0].FreeRoll);
                    Assert.IsTrue(engine.ValidateLoad(s).Success);
                    s.Round = 7;
                    var setup = engine.BuildCombatSetup(s, enemies);
                    var hero = setup.Placements.First(x => x.Side == CombatSide.Player).Definition;
                    Assert.AreEqual(Race.None, hero.Race);
                    Assert.AreEqual(83, hero.MaxHealth);
                    Assert.AreEqual(8, hero.Attack);
                    Assert.IsTrue(hero.Offensive.Effects.Any(e => e.Kind == EffectKind.Burn));
                    var mods = setup.StartModifiers.Where(x => x.Side == CombatSide.Enemy);
                    Assert.AreEqual(i == 5 ? 20 : i >= 2 ? 10 : 0, mods.Sum(x => x.MaxHealth));
                    Assert.AreEqual(i == 5 ? 2 : i >= 3 ? 1 : 0, mods.Sum(x => x.Attack));
                }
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
                string json = old.Save().Replace("\"Threat\":0,", "")
                    .Replace("\"Tree\":{\"Blade\":0,\"Guard\":0,\"Veil\":0},", "");
                var resumed = new SoloRun(engine, 1, null);
                Assert.IsTrue(resumed.TryLoad(json, out _));
                Assert.AreEqual(2, resumed.State.ChallengeMode);
                Assert.AreEqual(0, resumed.State.Threat);
                Assert.AreEqual(0, resumed.Player.Tree.Refund);

                var current = new SoloRun(engine, 88, null, threat: 4);
                RunEngine.ApplyTree(current.State, 0, new HeroTree { Veil = 4, Blade = 3 });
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

        [TestCase(10, RunPhase.Lost, 1, 0, 1, 0, 260, 8)]
        [TestCase(22, RunPhase.Won, 2, 1, 3, 1, 700, 20)]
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
            Assert.AreEqual(10, profile.Archives);
            Assert.AreEqual(10, profile.LastGain);
            Assert.AreEqual(1, profile.Paid.Count);
        }

        [Test]
        public void CircuitWrapsAndReverses()
        {
            var current = CampPlace.Gate;
            foreach (var next in new[] { CampPlace.Chapel, CampPlace.Tent, CampPlace.Fire, CampPlace.Workshop, CampPlace.Gate })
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
                    Assert.AreEqual(8, profile.Archives);
                }
                var another = Start();
                another.State.Round = 22;
                another.State.MiniBossWins = 2;
                another.State.BossWins = 1;
                another.State.EliteWins = 3;
                another.State.Phase = RunPhase.Won;
                Assert.IsTrue(profile.Settle(another.RunId, another.State));
                Assert.AreEqual(28, profile.Archives);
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
    }
}
