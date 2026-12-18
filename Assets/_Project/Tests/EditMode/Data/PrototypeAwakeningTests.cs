using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode.Data
{
    /// <summary>#042 : Éveils du roster et réserve qui rend la ★★★ atteignable (BALANCE §4.2).</summary>
    public sealed class PrototypeAwakeningTests
    {
        private readonly List<ScriptableObject> _created = new List<ScriptableObject>();
        private GameDatabase _database;

        [SetUp]
        public void Generate() => _database = PrototypeGenerator.GenerateInMemory(_created);

        [TearDown]
        public void Destroy()
        {
            foreach (var asset in _created) Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void EveryRecruitHasTwoWorkingAwakeningsAtThreeStars()
        {
            var engine = PrototypeManor.CreateEngine(_database);
            var recruits = _database.Entries.OfType<UnitData>().Where(u => u.Cost > 0).ToList();
            CollectionAssert.AreEquivalent(recruits.Select(u => u.Id).Append("auron"), PrototypeAwakenings.UnitIds);
            var names = new HashSet<string>();
            foreach (var data in recruits)
            {
                var options = engine.AwakeningOptions(data.Id);
                Assert.AreEqual(2, options.Count, data.Id);
                Assert.IsNull(engine.Transcendence(data.Id));
                foreach (var awakening in options)
                {
                    var original = data.ToDefinition();
                    var baseSkill = awakening.Slot == SkillSlot.Offensive ? original.Offensive :
                        awakening.Slot == SkillSlot.Defensive ? original.Defensive : original.Ultimate;
                    Assert.IsTrue(awakening.ExtraTargets > 0 || awakening.ExtraEffects.Count > 0 ||
                        (awakening.Targeting ?? awakening.GrantedSkill?.Targeting ?? baseSkill.Targeting) != baseSkill.Targeting ||
                        (awakening.GrantedSkill != null && awakening.GrantedSkill.Trigger != baseSkill.Trigger),
                        awakening.Id + " ne change ni cible, ni effet, ni déclencheur.");
                    Assert.IsTrue(names.Add(awakening.Name), "Nom en double : " + awakening.Name);
                    Assert.IsNotEmpty(awakening.Description, awakening.Id);
                    StringAssert.StartsWith(data.Id + ".", awakening.Id);
                }

                foreach (int stars in new[] { 2, 3 })
                for (int choice = 0; choice < 2; choice++)
                {
                    var unit = RunEngine.AtStars(data.ToDefinition(), stars, options[choice]);
                    var slot = options[choice].Slot == SkillSlot.Offensive ? unit.Offensive : unit.Defensive;
                    Assert.IsNotNull(slot, $"{data.Id} : {options[choice].Name} n'agit sur aucune compétence.");
                    if (stars == 3) Assert.IsNotNull(unit.Ultimate, data.Id);
                    Assert.AreSame(stars == 3 ? options[choice] : null, unit.Awakening);
                    var result = CombatSimulator.Run(new CombatSetup(new[]
                    {
                        new UnitPlacement(unit, CombatSide.Player, data.RecommendedRow, 0),
                        new UnitPlacement(RunEngine.AtStars(data.ToDefinition(), stars), CombatSide.Enemy, data.RecommendedRow, 0)
                    }, 31UL, _database.Settings.ToDefinition()));
                    Assert.AreEqual(CombatEventType.CombatEnded, result.Events.Last().Type, data.Id);
                }
            }
        }

        [Test]
        public void AurunHasBothChoicesWhenRecruitedByFab()
        {
            var engine = PrototypeManor.CreateEngine(_database, hero: 4);
            Assert.AreEqual(2, engine.AwakeningOptions("auron").Count);
        }

        [Test]
        public void ThreeStarsAreReachableAtEveryCost()
        {
            CollectionAssert.AreEqual(new[] { 0, 14, 12, 11, 10, 9 }, PrototypeManor.ReserveCopies);
            var engine = PrototypeManor.CreateEngine(_database, finalRound: 22);
            // BALANCE §4.2 : sur 200 graines, 100 %, 100 % et 89 % ; ici 20 graines et un seuil prudent.
            foreach (var (target, rank) in new[] { ("thierry", 2), ("brok", 3), ("ignaf", 5) })
            {
                // Roster tournant : seules comptent les parties où la cible est dans la rotation.
                var seeds = Enumerable.Range(1, 200).Select(seed => (ulong)seed * 7919UL)
                    .Where(seed => engine.Create(seed).Reserve.First(x => x.Id == target).Remaining > 0).Take(20).ToList();
                Assert.AreEqual(20, seeds.Count);
                int reached = seeds.Count(seed => Hunt(engine, seed, target, rank) > 0);
                Assert.GreaterOrEqual(reached, 12, $"{target} : ★★★ atteinte sur {reached} graines sur 20.");
            }
        }

        [Test]
        public void ExpeditionRosterCoversEveryFamilyAndRarityWithoutPrincipals()
        {
            var families = _database.Entries.OfType<SynergyData>()
                .Where(s => s.Id != "prismatiques" && !s.IsPersonal).ToArray();
            Assert.AreEqual(10, families.Length);
            UnitDefinition Def(string id) => ((UnitData)_database.FindById(id)).ToDefinition();
            var core = PrototypeManor.Core.Select(Def).ToArray();
            Assert.AreEqual(20, core.Length);
            foreach (var family in families)
                Assert.GreaterOrEqual(core.Count(u => UI.SynergyView.Belongs(family, u)), 2, family.Id);
            var solo = PrototypeManor.CreateEngine(_database);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, PrototypeManor.Core.Select(solo.GetCost).Distinct());
            for (int first = 0; first < Heroes.Count; first++)
            for (int other = -1; other < Heroes.Count; other++)
            {
                if (first == other) continue;
                int players = other < 0 ? 1 : 2;
                var engine = PrototypeManor.CreateEngine(_database, hero: first, partner: other < 0 ? null : (int?)other);
                for (ulong seed = 1; seed <= 16; seed++)
                {
                    var state = engine.Create(seed, players);
                    var ids = state.Roster;
                    Assert.AreEqual(32, ids.Distinct().Count());
                    CollectionAssert.IsSubsetOf(PrototypeManor.Core, ids);
                    var pool = engine.ShopPool(state);
                    CollectionAssert.AreEquivalent(ids.Except(state.Oaths.Where(o => !o.Open).Select(o => o.Id)), pool);
                    Assert.IsTrue(ids.Where(id => engine.GetCost(id) < 3).All(pool.Contains));
                    Assert.IsTrue(pool.Any(id => engine.GetCost(id) == 3));
                    Assert.IsTrue(pool.Any(id => engine.GetCost(id) == 4));
                    Assert.IsTrue(state.Oaths.Any(o => o.Goal == OathGoal.Secret && !o.Open));
                    CollectionAssert.AreEquivalent(ids, state.Reserve.Where(s => s.Remaining > 0).Select(s => s.Id));
                    Assert.False(ids.Contains(Heroes.Id(first)) || other >= 0 && ids.Contains(Heroes.Id(other)));
                    Assert.GreaterOrEqual(ids.Count(id => engine.GetCost(id) == 4), 3);
                    Assert.IsTrue(ids.Any(id => engine.GetCost(id) == 5));
                    var recruits = ids.Select(Def).ToArray();
                    foreach (var family in families)
                        Assert.GreaterOrEqual(recruits.Count(u => UI.SynergyView.Belongs(family, u)), 4, family.Id);
                    foreach (var player in state.Players)
                        CollectionAssert.IsSubsetOf(player.Offers.Where(id => !string.IsNullOrEmpty(id)).Distinct(), pool);
                }
            }
        }

        [Test]
        public void OathListsAreSeededAndHeroAffinitiesAreShared()
        {
            var goals = new HashSet<OathGoal>();
            for (int hero = 0; hero < Heroes.Count; hero++)
            {
                var engine = PrototypeManor.CreateEngine(_database, hero: hero);
                for (ulong seed = 1; seed <= 160; seed++)
                {
                    var book = engine.Create(seed).Oaths;
                    Assert.IsTrue(book.Any(o => o.Affinity && o.Open));
                    Assert.IsTrue(book.Any(o => !o.Open && engine.GetCost(o.Id) == 3));
                    goals.UnionWith(book.Where(o => !o.Open).Select(o => o.Goal));
                }
            }
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(OathGoal)), goals);
            var pair = PrototypeManor.CreateEngine(_database, hero: 0, partner: 2);
            var duo = pair.Create(17, 2);
            Assert.IsTrue(pair.ShopPool(duo).Contains("elise"));
            Assert.IsTrue(pair.ShopPool(duo).Contains("idole"));
            Assert.IsFalse(pair.ShopPool(pair.Create(17)).Contains("elise"));
        }

        [Test]
        public void GuestPurchaseOpensSharedShopAndAwardsOneRollPerSeat()
        {
            var engine = PrototypeManor.CreateEngine(_database, 22, hero: 0, partner: 4);
            var state = Enumerable.Range(1, 100).Select(i => engine.Create((ulong)i, 2))
                .First(s => s.Players[1].Offers.Contains("thierry"));
            int slot = System.Array.IndexOf(state.Players[1].Offers, "thierry");
            Assert.IsFalse(engine.Apply(state, Command.Buy(1, 1, slot, "elise")).Success);
            Assert.IsFalse(engine.ShopPool(state).Contains("ipapip"));
            Assert.IsTrue(engine.Apply(state, Command.Buy(1, 1, slot, "thierry")).Success);
            Assert.IsTrue(engine.ShopPool(state).Contains("ipapip"));
            var loaded = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(loaded).Success);
            for (int i = 0; i < 2; i++)
            {
                var p = loaded.Players[i];
                Assert.IsTrue(p.OathRoll);
                int before = p.Lueurs;
                Assert.IsTrue(engine.Apply(loaded, Command.Reroll(i, 1)).Success);
                Assert.IsFalse(p.OathRoll);
                Assert.AreEqual(before, p.Lueurs);
            }
            Assert.IsFalse(engine.ShopPool(engine.Create(state.Seed, 2)).Contains("ipapip"));
            loaded.Oaths[0].Progress = -1;
            Assert.IsFalse(engine.ValidateLoad(loaded).Success);
        }

        [Test]
        public void EpicOathsLeaveOneRecruitFreeEvenWithoutToltaakAndSeredon()
        {
            var engine = PrototypeManor.CreateEngine(_database);
            var state = Enumerable.Range(1, 512).Select(seed => engine.Create((ulong)seed))
                .First(s => !s.Roster.Contains("toltaak") && !s.Roster.Contains("seredon"));
            string[] epics = { "eldrichter", "gileon", "kelemis", "nerath", "primas", "ryujin" };
            var free = epics.First(state.Roster.Contains);
            Assert.IsTrue(engine.ShopPool(state).Contains(free));
            Assert.IsFalse(state.Oaths.Any(o => o.Id == free));
            Assert.IsTrue(engine.ValidateLoad(state).Success);
        }

        [TestCase("primas", "auron", OathGoal.Eclipse)]
        [TestCase("kelemis", "fab", OathGoal.Speed)]
        [TestCase("gileon", "lysanne", OathGoal.Debuffs)]
        [TestCase("nerath", "dorchadas", OathGoal.Kills)]
        [TestCase("ryujin", "yunnah", OathGoal.Ultimates)]
        [TestCase("eldrichter", "fab", OathGoal.Shields)]
        public void EpicOathSharesThePartnersAffinity(string id, string partner, OathGoal goal)
        {
            var engine = PrototypeManor.CreateEngine(_database, hero: partner == "auron" ? 1 : 0, partner: Heroes.Index(partner));
            foreach (int players in new[] { 1, 2 })
            {
                var state = Enumerable.Range(1, 128).Select(seed => engine.Create((ulong)seed, players))
                    .First(s => s.Oaths.Any(o => o.Id == id));
                var oath = state.Oaths.Single(o => o.Id == id);
                Assert.AreEqual(goal, oath.Goal);
                Assert.AreEqual(players == 2, oath.Affinity);
                Assert.AreEqual(players == 2, engine.ShopPool(state).Contains(id));
            }
        }

        [TestCase(1, true)]
        [TestCase(2, false)]
        public void SecretRespondsToTheResolvedPromise(int choice, bool unlocked)
        {
            var engine = PrototypeManor.CreateEngine(_database, 22,
                new RivalSettings(id => ((UnitData)_database.FindById(id)).ToDefinition()));
            var state = engine.Create(7);
            state.Events.Pending = 3;
            Assert.IsFalse(engine.Apply(state, Command.Mystery(1, 99)).Success);
            Assert.IsFalse(engine.ShopPool(state).Contains("simplepaul"));
            Assert.IsTrue(engine.Apply(state, Command.Mystery(1, choice)).Success);
            Assert.AreEqual(unlocked, engine.ShopPool(state).Contains("simplepaul"));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BowingToTheDukeOpensOnlyTheMirrorsPage(int choice)
        {
            var engine = PrototypeManor.CreateEngine(_database, 22,
                new RivalSettings(id => ((UnitData)_database.FindById(id)).ToDefinition()));
            var state = Enumerable.Range(1, 256).Select(seed => engine.Create((ulong)seed))
                .First(s => s.Roster.Contains("enversiere"));
            state.Events.Pending = 6;
            state.Players[0].Lueurs = 4;
            Assert.IsFalse(engine.ShopPool(state).Contains("enversiere"));
            Assert.IsTrue(engine.Apply(state, Command.Mystery(1, choice)).Success);
            Assert.AreEqual(choice == 2, engine.ShopPool(state).Contains("enversiere"));
            Assert.IsFalse(engine.ShopPool(state).Contains("simplepaul"));
        }

        [TestCase(OathGoal.Ultimates)]
        [TestCase(OathGoal.Eclipse)]
        public void OneMarkedTargetCompletesThePortraitAndOnlyTheDrawnUltimateGoal(OathGoal goal)
        {
            var engine = PrototypeManor.CreateEngine(_database, 22, hero: 2);
            var state = Enumerable.Range(1, 512).Select(seed => engine.Create((ulong)seed))
                .First(s => s.Roster.Contains("enversiere") && s.Oaths.Any(o => o.Id == "sourdent" && o.Goal == goal));
            var portrait = state.Oaths.Single(o => o.Id == "enversiere");
            var jaws = state.Oaths.Single(o => o.Id == "sourdent");
            Assert.IsFalse(portrait.Affinity || jaws.Affinity);
            portrait.Progress = 39;
            if (goal == OathGoal.Ultimates) jaws.Progress = 11;
            Assert.IsFalse(portrait.Open || jaws.Open);
            state.Events.Mana[0] = 70;
            var target = new UnitDefinition("cible", "Cible", Race.None, Element.None, 35, 1, 1);
            var wave = new[] { new RunEnemy(new UnitPlacement(target, CombatSide.Enemy, BoardRow.Front, 0), 1) };
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, state.Round)).Success);
            var result = CombatSimulator.Run(engine.BuildCombatSetup(state, wave));
            Assert.IsFalse(portrait.Open || jaws.Open);
            Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
            Assert.IsTrue(engine.ShopPool(state).Contains("enversiere"));
            Assert.AreEqual(goal == OathGoal.Ultimates, engine.ShopPool(state).Contains("sourdent"));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void QueenSacrificeOpensOnlyTheWatchersPage(int choice)
        {
            var engine = PrototypeManor.CreateEngine(_database, 22,
                new RivalSettings(id => ((UnitData)_database.FindById(id)).ToDefinition()));
            var state = Enumerable.Range(1, 256).Select(seed => engine.Create((ulong)seed))
                .First(s => s.Roster.Contains("mechambre"));
            state.Events.Pending = 4;
            state.Players[0].Lueurs = 4;
            Assert.IsFalse(engine.ShopPool(state).Contains("mechambre"));
            Assert.IsTrue(engine.Apply(state, Command.Mystery(1, choice)).Success);
            Assert.AreEqual(choice == 2, engine.ShopPool(state).Contains("mechambre"));
            Assert.IsFalse(engine.ShopPool(state).Contains("simplepaul"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PeaksRequireAHarpyVictoryOrEightWins(bool harpy)
        {
            var engine = PrototypeManor.CreateEngine(_database, 22);
            var state = Enumerable.Range(1, 128).Select(seed => engine.Create((ulong)seed))
                .First(s => new[] { "dalleva", "don-gabriel", "maitre-brumes" }.All(s.Roster.Contains));
            Assert.AreEqual(OathGoal.Shields, state.Oaths.Single(o => o.Id == "dalleva").Goal);
            Assert.AreEqual(OathGoal.Healing, state.Oaths.Single(o => o.Id == "don-gabriel").Goal);
            if (harpy) state.Players[0].Units.Add(new RunUnit { Id = "harpie", InstanceId = state.NextUnitId++,
                Row = BoardRow.Back, Column = 1 });
            var target = new UnitDefinition("cible", "Cible", Race.None, Element.None, 1, 1, 3);
            var wave = new[] { new RunEnemy(new UnitPlacement(target, CombatSide.Enemy, BoardRow.Front, 0), 1) };
            for (int i = 0; i < (harpy ? 1 : 8); i++)
            {
                if (state.Players[0].RelicPending)
                    Assert.IsTrue(engine.Apply(state, Command.ChooseLoot(0, state.Round, 0)).Success);
                Assert.IsFalse(engine.ShopPool(state).Contains("maitre-brumes"));
                Assert.IsTrue(engine.Apply(state, Command.Ready(0, state.Round)).Success);
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, wave));
                Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
            }
            Assert.IsTrue(engine.ShopPool(state).Contains("maitre-brumes"));
            Assert.AreEqual(!harpy, engine.ShopPool(state).Contains("simplepaul"));
        }

        [Test]
        public void SixVictoriesOpenLegendaryOnlyForThisExpedition()
        {
            var engine = PrototypeManor.CreateEngine(_database, 22);
            var state = Enumerable.Range(1, 128).Select(seed => engine.Create((ulong)seed))
                .First(s => s.Roster.Contains("mechambre"));
            var target = new UnitDefinition("cible", "Cible", Race.None, Element.None, 1, 1, 3);
            var enemies = new[] { new RunEnemy(new UnitPlacement(target, CombatSide.Enemy, BoardRow.Front, 0), 1) };
            for (int i = 0; i < 6; i++)
            {
                Assert.IsFalse(engine.ShopPool(state).Contains("simplepaul"));
                Assert.IsTrue(engine.Apply(state, Command.Ready(0, state.Round)).Success);
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, enemies));
                Assert.AreEqual(i, state.Oaths.Single(o => o.Id == "simplepaul").Progress);
                Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
                Assert.IsFalse(engine.ApplyCombatResult(state, result).Success);
                state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(engine.ValidateLoad(state).Success);
            }
            Assert.IsTrue(engine.ShopPool(state).Contains("simplepaul"));
            Assert.IsFalse(engine.ShopPool(engine.Create(state.Seed)).Contains("simplepaul"));
            Assert.IsFalse(engine.ShopPool(state).Contains("mechambre"));
            if (state.Players[0].RelicPending)
                Assert.IsTrue(engine.Apply(state, Command.ChooseLoot(0, state.Round, 0)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, state.Round)).Success);
            Assert.IsTrue(engine.ApplyCombatResult(state, CombatSimulator.Run(engine.BuildCombatSetup(state, enemies))).Success);
            Assert.IsTrue(engine.ShopPool(state).Contains("mechambre"));
        }

        [Test]
        public void DailyRosterAgreesAcrossPeersAndSurvivesSave()
        {
            ulong seed = RunTicket.DailySeed(new System.DateTimeOffset(2026, 12, 18, 12, 0, 0, System.TimeSpan.Zero));
            var engine = PrototypeManor.CreateEngine(_database, 22, hero: 3, partner: 4);
            var state = engine.Create(seed, 2);
            var peer = PrototypeManor.CreateEngine(_database, 22, hero: 3, partner: 4);
            CollectionAssert.AreEqual(state.Roster, peer.Create(seed, 2).Roster);
            CollectionAssert.AreEqual(state.Oaths.Select(o => o.Goal), peer.Create(seed, 2).Oaths.Select(o => o.Goal));
            CollectionAssert.AreNotEquivalent(state.Roster, peer.Create(seed + 1, 2).Roster);
            var loaded = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(peer.ValidateLoad(loaded).Success);
            CollectionAssert.AreEqual(state.Roster, loaded.Roster);
            loaded.Players[0].Offers[0] = loaded.Reserve.First(s => !loaded.Roster.Contains(s.Id)).Id;
            Assert.IsFalse(peer.ValidateLoad(loaded).Success);
        }

        [Test]
        public void LegacySaveUsesFullCatalogueAndKeepsOffers()
        {
            var engine = PrototypeManor.CreateEngine(_database);
            var state = engine.Create(31, legacyRotation: true);
            Assert.IsNull(state.Roster);
            var offers = state.Players[0].Offers.ToArray();
            Assert.IsTrue(engine.ValidateLoad(state).Success);
            Assert.IsTrue(state.Reserve.All(s => s.Remaining > 0));
            CollectionAssert.AreEquivalent(state.Reserve.Select(s => s.Id), engine.ShopPool(state));
            CollectionAssert.AreEqual(offers, state.Players[0].Offers);
        }

        [Test]
        public void PortalKeepsFavouriteAndOnlyOffersUnlockedHeroes()
        {
            var p = CampProfile.New();
            CollectionAssert.AreEquivalent(new[] { 0, 4 }, p.HeroOffers(17));
            p.Archives = 100;
            Assert.IsTrue(p.SelectHero(5));
            var choices = p.HeroOffers(17);
            Assert.AreEqual(3, choices.Distinct().Count());
            CollectionAssert.Contains(choices, 5);
            CollectionAssert.AreEqual(choices, p.HeroOffers(17));
        }

        // Bot de BALANCE §4.2 : la moitié des lueurs part dans l'équipe, le reste chasse la cible. Round de la ★★★, ou 0.
        private static int Hunt(RunEngine engine, ulong seed, string target, int rank)
        {
            var state = engine.Create(seed);
            var p = state.Players[0];
            void Play(Command command)
            {
                var response = engine.Apply(state, command);
                Assert.IsTrue(response.Success,
                    $"{target}, graine {seed}, tour {state.Round}, {command.Kind} : {response.Code} {response.Error}");
            }

            int cost = engine.GetCost(target);
            var mob = new UnitDefinition("mob", "mob", Race.None, Element.None, 1, 0, 1);
            while (state.Phase == RunPhase.Preparation)
            {
                int round = state.Round;
                p.Lueurs -= p.Lueurs / 2;
                while (p.Rank < rank && p.Lueurs >= p.UpgradeCost)
                    Play(Command.LevelUpOutpost(0, round));
                while (true)
                {
                    for (int i = 0; i < p.Offers.Length; i++)
                        if (p.Offers[i] == target && p.Lueurs >= cost)
                            Play(Command.Buy(0, round, i, target));
                    if (p.Units.Any(u => u.Id == target && u.Stars == 3)) return round;
                    if (p.Lueurs < cost + 1) break;
                    Play(Command.Reroll(0, round));
                }

                foreach (var unit in RunEngine.PendingAwakenings(p))
                    Play(Command.ChooseAwakening(0, round, unit.InstanceId, 0));
                if (p.Loot.Count > 0)
                {
                    if (p.Chest.Count == RunEngine.ChestSize)
                    {
                        var spare = p.Chest.First(x => x.Definition.Rarity == ItemRarity.Common);
                        Play(Command.DiscardItem(0, round, spare.InstanceId));
                    }
                    int orb = p.Loot.IndexOf("orbe");
                    Play(Command.ChooseLoot(0, round, orb >= 0 ? orb : 0));
                    if (orb >= 0)
                        Play(Command.MoveItem(0, round, p.Chest.Single(x => x.Id == "orbe").InstanceId,
                            p.Units.First(u => !u.OnBench).InstanceId));
                }
                Play(Command.Ready(0, round));
                var enemy = new RunEnemy(new UnitPlacement(mob, CombatSide.Enemy, BoardRow.Front, 0), 1);
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, new[] { enemy }));
                var applied = engine.ApplyCombatResult(state, result);
                Assert.IsTrue(applied.Success, $"{target}, graine {seed}, tour {round}, ApplyCombatResult : {applied.Error}");
            }

            return 0;
        }
    }
}
