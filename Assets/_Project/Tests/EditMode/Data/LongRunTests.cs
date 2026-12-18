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
    public sealed class LongRunTests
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

        [Test]
        public void Version13ClearsBothKindsOfTwoStarChoiceAndKeepsTheThreeStarChoice()
        {
            var state = _engine.Create(157, legacyRotation: true);
            state.Version = 13;
            state.CatalogFingerprint = "B5oYSiDOXmsctFNZVlNeRTf1rZE7/IFCW6cM0zW1q5Q=";
            var p = state.Players[0];
            p.Units.Add(new RunUnit { Id = "brok", OnBench = true, InstanceId = state.NextUnitId++, Stars = 2, Awakening = 1 });
            p.Units.Add(new RunUnit { Id = "elise", OnBench = true, Column = 1, InstanceId = state.NextUnitId++, Stars = 2, PendingAwakening = true });
            p.Units.Add(new RunUnit { Id = "fab", OnBench = true, Column = 2, InstanceId = state.NextUnitId++, Stars = 3, Awakening = 2 });
            var loaded = _engine.ValidateLoad(state);
            Assert.IsTrue(loaded.Success, loaded.Error);
            Assert.IsEmpty(RunEngine.PendingAwakenings(p));
            Assert.AreEqual(0, p.Units.Single(u => u.Id == "brok").Awakening);
            Assert.AreEqual("fab.2", _engine.ChosenAwakening(p.Units.Single(u => u.Id == "fab")).Id);
            Assert.AreEqual(RunEngine.CurrentVersion, state.Version);
            Assert.IsTrue(_engine.ValidateLoad(state).Success);
        }

        [Test]
        public void Version13DuoRestoresVisitWithoutReplayingAnObsoleteFight()
        {
            var rival = new RivalSettings(id => ((UnitData)_db.FindById(id)).ToDefinition());
            var engine = PrototypeManor.CreateEngine(_db, 22, rival, 0, 1);
            var run = new UI.SoloRun(engine, 42, null, 2);
            var s = run.State;
            var room = engine.Map(s)[2].Doors[0];
            Assert.IsFalse(room is RoomKind.Combat or RoomKind.Elite);
            for (int i = 0; i < 2; i++) Assert.IsTrue(run.Send(Command.Ready(i, 1)).Success);
            Assert.IsTrue(run.Finish().Success);
            if (s.Events.Pending != 0) Assert.IsTrue(run.Send(Command.Mystery(2)).Success);
            Assert.IsFalse(engine.HasCombat(s));
            // En v13, Prêt avait ouvert un journal de combat même dans cette salle.
            s.Version = 13;
            s.CatalogFingerprint = "iMl1EccRjODN9tLhFYgaQ3N/8qUMCOswlsw3wyz5PSM=";
            s.HeroXp = 0;
            s.Phase = RunPhase.Combat;
            foreach (var p in s.Players) p.Ready = true;
            var restored = new UI.SoloRun(engine, 1, null, 2);
            Assert.IsTrue(restored.TryLoad(run.Save(17), out int cursor));
            Assert.AreEqual(0, cursor);
            Assert.IsNull(restored.Combat);
            Assert.AreEqual(RunPhase.Preparation, restored.State.Phase);
            Assert.IsTrue(restored.State.Players.All(p => !p.Ready));
            Assert.AreEqual(1, restored.State.HeroXp);
            Assert.AreEqual(s.Route, restored.State.Route);
        }

        [Test]
        public void HeroLevelsApplyToBothSeatsAndSurviveReload()
        {
            var state = _engine.Create(157, 2);
            state.HeroXp = RunState.MaxHeroXp;
            var loaded = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(_engine.ValidateLoad(loaded).Success);
            Assert.AreEqual(5, loaded.HeroLevel);
            for (int seat = 0; seat < 2; seat++)
            {
                var hero = loaded.Players[seat].Units.Single(u => u.Hero);
                var max = _engine.PreparedDefinition(loaded, hero, seat);
                state.HeroXp = 0;
                var start = _engine.PreparedDefinition(state, hero, seat);
                if (seat == 0)
                {
                    Assert.AreEqual("auron", hero.Id);
                    Assert.AreEqual(180, max.MaxHealth);
                    Assert.AreEqual(15, max.Attack);
                }
                else Assert.AreEqual(start.MaxHealth * 240 / 100, max.MaxHealth);
                Assert.Greater(max.MaxHealth, start.MaxHealth);
                Assert.Greater(max.Attack, start.Attack);
            }
            loaded.HeroXp++;
            Assert.IsFalse(_engine.ValidateLoad(loaded).Success);
        }

        [Test]
        public void PortalStartsWithAuronAndFab()
        {
            var profile = CampProfile.New();
            CollectionAssert.AreEqual(new[] { 0, 4 }, Enumerable.Range(0, Heroes.Count).Where(profile.Available));
            Assert.IsTrue(profile.SelectHero(4));
            CollectionAssert.AreEqual(new[] { 0, 2, 4, 6, 0, 8, 10 }, Enumerable.Range(0, Heroes.Count).Select(Heroes.Runs));
            Assert.AreEqual(40, Heroes.Archives(6));
        }

        [Test]
        public void SynergyDetailSeparatesDistinctUnitsAndStonePoints()
        {
            var family = _db.Entries.OfType<SynergyData>().Single(f => f.Element == Element.Earth);
            var first = ((UnitData)_db.FindById("thierry")).ToDefinition();
            var second = ((UnitData)_db.FindById("brok")).ToDefinition();
            var line = UI.SynergyView.Lines(new[] { family }, new[] { first, first, second }, new[] { second }).Single();
            Assert.AreEqual(3, line.Count);
            Assert.AreEqual("2 unités + 1 point de pierre", line.Contribution);
            var doubled = new UI.SynergyLine(family, line.Members, 2);
            Assert.AreEqual(2, doubled.StonePoints);
            Assert.AreEqual("2 unités + 2 points de pierre", doubled.Contribution);
        }

        [TestCase("maitre-brumes", 4)]
        [TestCase("don-gabriel", 4)]
        [TestCase("dalleva", 3)]
        public void LegendaryCastUsesOnlyItsOwnTargets(string id, int level)
        {
            var caster = ((UnitData)_db.FindById(id)).ToDefinition();
            var friend = new UnitDefinition("ami", "Ami", Race.None, Element.None, 100, 1, 1);
            var foe = new UnitDefinition("cible", "Cible", Race.None, Element.None, 200, 1, 1,
                maxMana: 100, startingMana: 50);
            var cells = new[]
            {
                new UnitPlacement(caster, CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(friend, CombatSide.Player, BoardRow.Front, 1),
                new UnitPlacement(friend, CombatSide.Player, BoardRow.Back, 0),
                new UnitPlacement(foe, CombatSide.Enemy, BoardRow.Front, 0),
                new UnitPlacement(foe, CombatSide.Enemy, BoardRow.Back, 0),
                new UnitPlacement(foe, CombatSide.Enemy, BoardRow.Front, 1)
            };
            var start = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 7, mana: caster.MaxMana);
            var result = CombatSimulator.Run(new CombatSetup(cells, 182, CombatSettings.Default, new[] { start }));
            var cast = result.Events.First(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate);
            var events = result.Events.Where(e => e.ActionIndex == cast.ActionIndex && e.Actor == cast.Actor);
            int[] Hits(CombatEventType type, int amount) => events.Where(e => e.Type == type && e.Amount == amount)
                .Select(e => e.Target).ToArray();
            Assert.AreEqual(5, _engine.GetCost(id));
            if (id == "dalleva")
            {
                CollectionAssert.AreEquivalent(new[] { 0, 1 }, Hits(CombatEventType.ShieldGained, 14));
                CollectionAssert.AreEqual(new[] { 3 }, Hits(CombatEventType.Damage, 24));
            }
            else if (id == "maitre-brumes")
            {
                CollectionAssert.AreEquivalent(new[] { 3, 4, 5 }, Hits(CombatEventType.Damage, 24));
                CollectionAssert.AreEquivalent(new[] { 3, 4, 5 }, Hits(CombatEventType.ManaChanged, -20));
            }
            else
            {
                CollectionAssert.AreEqual(new[] { 3, 4 }, Hits(CombatEventType.Damage, 32));
                CollectionAssert.AreEquivalent(new[] { 0, 2 }, events.Where(e => e.Type == CombatEventType.Heal).Select(e => e.Target));
            }
            var replay = new UI.CombatReplay(result);
            while (replay.Step() && !replay.Ultimate) { }
            Assert.IsTrue(replay.Ultimate);
            Assert.AreEqual(level, replay.Level);
        }

        [TestCase("sourdent", 50, 45, 1)]
        [TestCase("sourdent", 51, 21, 0)]
        [TestCase("enversiere", 0, 15, 1)]
        [TestCase("enversiere", 1, 25, 2)]
        [TestCase("enversiere", 2, 25, 1)]
        public void LastLegendsResolveBeforeHitManaAndMarkOnlySurvivors(string id, int variant, int damage, int effects)
        {
            bool bite = id == "sourdent";
            var caster = ((UnitData)_db.FindById(id)).ToDefinition();
            Assert.AreEqual(5, _engine.GetCost(id));
            var row = bite ? BoardRow.Front : BoardRow.Back;
            var cells = new List<UnitPlacement> { new UnitPlacement(caster, CombatSide.Player, row, 2) };
            void Enemy(int col, BoardRow line, int attack, int hp = 150) =>
                cells.Add(new UnitPlacement(new UnitDefinition("cible" + cells.Count, "Cible", Race.None,
                    Element.None, hp, attack, 1, armor: 3, maxMana: 100, startingMana: bite ? variant : 0,
                    manaPerHitTaken: 10), CombatSide.Enemy, line, col));
            Enemy(2, BoardRow.Front, 1);
            Enemy(0, BoardRow.Front, 9);
            if (!bite && variant > 0) Enemy(2, BoardRow.Back, 2, variant == 2 ? 10 : 150);
            var start = new CombatStartModifier(CombatSide.Player, row, 2, mana: caster.MaxMana);
            var result = CombatSimulator.Run(new CombatSetup(cells, 187, CombatSettings.Default, new[] { start }));
            var cast = result.Events.First(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate);
            var events = result.Events.Where(e => e.ActionIndex == cast.ActionIndex && e.Actor == cast.Actor);
            var hits = events.Where(e => e.Type == CombatEventType.Damage).ToArray();
            Assert.AreEqual(!bite && variant > 0 ? 2 : 1, hits.Length);
            Assert.IsTrue(hits.All(e => result.Units[e.Target].StartColumn == (bite ? 0 : 2)));
            Assert.AreEqual(damage, hits[0].Amount);
            if (!bite && variant == 1) Assert.AreEqual(damage, hits[1].Amount);
            Assert.AreEqual(effects, events.Count(e => e.Type == CombatEventType.EffectApplied &&
                e.Effect == (bite ? EffectKind.Mute : EffectKind.Mark) && e.Value2 == (bite ? 1 : 2)));
        }

        [TestCase("mere-braisiere", 0)]
        [TestCase("mere-braisiere", 3)]
        [TestCase("mechambre", 0)]
        [TestCase("mechambre", 1)]
        [TestCase("mechambre", 3)]
        [TestCase("virecric", 0)]
        [TestCase("virecric", 1)]
        public void SecondLegendaryVolley(string id, int count)
        {
            var caster = ((UnitData)_db.FindById(id)).ToDefinition();
            Assert.AreEqual(5, _engine.GetCost(id));
            bool cook = id == "mere-braisiere", bell = id == "virecric";
            var row = cook ? BoardRow.Front : BoardRow.Back;
            var cells = new List<UnitPlacement> { new UnitPlacement(caster, CombatSide.Player, row, 2) };
            void Friend(int column, BoardRow line, int health = 100) =>
                cells.Add(new UnitPlacement(new UnitDefinition("ami" + column, "Ami", Race.None, Element.None,
                    health, 1, 1, maxMana: 100), CombatSide.Player, line, column));
            if (bell)
            {
                Friend(1, BoardRow.Front);
                if (count > 0) Friend(2, BoardRow.Front);
            }
            else if (cook)
            {
                Friend(1, BoardRow.Front);
                Friend(3, BoardRow.Front);
                Friend(2, BoardRow.Back);
                Friend(0, BoardRow.Back);
            }
            else
            {
                // Le premier Esprit laisse une invocation à 1 PV qui meurt avant le soin.
                if (count > 0) cells.Add(new UnitPlacement(new UnitDefinition("esprit", "Esprit", Race.Spirit,
                    Element.None, 1, 1, 1), CombatSide.Player, BoardRow.Front, 0));
                for (int i = 1; i < count; i++) Friend(i, BoardRow.Front, 1);
            }
            var volley = new SkillDefinition("Salve", SkillTrigger.ManaFull, TargetRule.EnemyAll,
                new[] { SkillEffect.Damage(0, cook && count == 0 ? 0 : 24) });
            var foe = new UnitDefinition("cible", "Cible", Race.None, Element.None, 300, 1, 6,
                maxMana: 100, startingMana: 100, ultimate: volley);
            cells.Add(new UnitPlacement(foe, CombatSide.Enemy, BoardRow.Front, 0));
            cells.Add(new UnitPlacement(new UnitDefinition("fond", "Fond", Race.None, Element.None, 100, 1, cook || bell ? 1 : 5, range: 12),
                CombatSide.Enemy, BoardRow.Back, 0));
            var start = new CombatStartModifier(CombatSide.Player, row, 2, mana: caster.MaxMana);
            var result = CombatSimulator.Run(new CombatSetup(cells, 186, CombatSettings.Default, new[] { start }));
            var cast = result.Events.First(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate &&
                result.Units[e.Actor].Definition.Id == id);
            var events = result.Events.Where(e => e.ActionIndex == cast.ActionIndex && e.Actor == cast.Actor);
            if (cook)
            {
                Assert.AreEqual(10 + 6 * count, events.Single(e => e.Type == CombatEventType.Damage).Amount);
                Assert.AreEqual(4, events.Count(e => e.Type == CombatEventType.Heal));
            }
            else if (bell)
            {
                Assert.AreEqual(count, events.Count(e => e.Type == CombatEventType.ShieldGained && e.Amount == 18));
                Assert.AreEqual(count, events.Count(e => e.Type == CombatEventType.ManaChanged && e.Amount == 30));
                Assert.AreEqual(1, events.Count(e => e.Type == CombatEventType.ManaChanged && e.Amount == 10));
            }
            else
            {
                if (count > 0) Assert.IsTrue(result.Events.Any(e => e.ActionIndex < cast.ActionIndex &&
                    e.Type == CombatEventType.UnitDied && result.Units[e.Target].IsSummon));
                Assert.AreEqual(10 + 5 * System.Math.Min(2, count), events.Single(e => e.Type == CombatEventType.Heal).Amount);
            }
            var replay = new UI.CombatReplay(result);
            while (replay.Step() && !(replay.Ultimate && replay.Caster == cast.Actor)) { }
            Assert.AreEqual(3, replay.Level);
        }

        [Test]
        public void DallevaProtectsThePartnersFrontEvenWithoutARiposte()
        {
            var state = _engine.Create(182, 2);
            var source = new RunUnit { Id = "dalleva", InstanceId = state.NextUnitId++, Column = 2 };
            var ally = new RunUnit { Id = "thierry", InstanceId = state.NextUnitId++, Column = 7 };
            state.Players[0].Units.Add(source);
            state.Players[1].Units.Add(ally);
            var move = Command.Move(1, state.Round, ally.InstanceId, 7, BoardRow.Back, false);
            Assert.IsTrue(_engine.PreviewTeam(state, move, out var before, out var after));
            Assert.IsTrue(before.Coverage.Any(x => x.source == source.InstanceId && x.target == ally.InstanceId &&
                x.effect == EffectKind.Shield && x.flat == 14));
            Assert.IsFalse(after.Coverage.Any(x => x.source == source.InstanceId && x.target == ally.InstanceId));
        }

        [Test]
        public void EachLegendaryHasOneUniqueActiveTrait()
        {
            var legendary = _db.Entries.OfType<UnitData>().Where(u => u.Cost == 5).ToArray();
            var traits = _db.Entries.OfType<SynergyData>().Where(f => f.Tiers[0].Count == 1).ToArray();
            CollectionAssert.AreEquivalent(legendary.Select(u => u.Id), traits.Select(f => f.Units.Single()));
            foreach (var unit in legendary)
            {
                var member = unit.ToDefinition();
                var line = UI.SynergyView.Lines(traits, new[] { member, member }, new[] { member }).Single();
                Assert.AreEqual(1, line.Count);
                Assert.AreEqual(0, line.StonePoints);
                Assert.IsTrue(line.Active);
            }
        }

        [Test]
        public void LegendaryWakeAndEpicRoster()
        {
            var paul = ((UnitData)_db.FindById("simplepaul")).ToDefinition();
            Assert.AreEqual(TargetRule.EnemyAll, paul.Ultimate.Targeting);
            Assert.AreEqual(52, paul.Ultimate.Effects[0].Flat);
            Assert.AreEqual(5, _engine.GetCost("simplepaul"));
            foreach (var id in new[] { "seredon", "canon", "toltaak", "nerath", "ryujin", "eldrichter", "primas", "kelemis", "gileon" }) Assert.AreEqual(4, _engine.GetCost(id));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void SixPurchasesFuseAndPreviewThreeStars(int variant)
        {
            var s = _engine.Create(17, starsVariant: variant);
            var p = s.Players[0];
            p.Lueurs = 30;
            var stock = s.Reserve.First(x => x.Remaining >= 6 && _engine.GetCost(x.Id) == 2);
            int before = stock.Remaining;
            for (int i = 0; i < 6; i++)
            {
                stock.Remaining--;
                p.Offers[0] = stock.Id;
                if (i == 5) Assert.AreEqual(3, RunEngine.FusionStarsOnBuy(p, stock.Id, false, s.PairStars));
                Assert.IsTrue(_engine.Apply(s, Command.Buy(0, 1, 0, stock.Id)).Success);
            }
            var unit = p.Units.Single(x => x.Id == stock.Id);
            Assert.AreEqual(3, unit.Stars);
            Assert.AreEqual(3, unit.GrantedCopies);
            Assert.IsTrue(_engine.Apply(s, Command.Sell(0, 1, unit.InstanceId)).Success);
            Assert.AreEqual(before, stock.Remaining);
        }

        [TestCase(1, true, 6000)]
        [TestCase(2, false, 6667)]
        [TestCase(3, true, 6667)]
        public void OwnedWeightUsesBoardAndBench(int act, bool bench, int expected)
        {
            var owner = new PlayerState();
            owner.Units.Add(new RunUnit { Id = "a", OnBench = bench });
            var pool = new[] { new Stock { Id = "a" }, new Stock { Id = "b" } };
            var rng = new RogueLikeGame.Gameplay.Random.Pcg32(155, 0);
            int count = 0;
            for (int i = 0; i < 10000; i++)
            {
                pool[0].Remaining = pool[1].Remaining = 1;
                if (RunEngine.Draw(pool, 1, rng, _ => 1, act: act, owner: owner) == "a") count++;
            }
            Assert.That(count, Is.InRange(expected - 150, expected + 150));
        }

        [Test]
        public void LegacyCheckpointKeepsControlRulesAndRejectsUnknownVariants()
        {
            string json = JsonUtility.ToJson(_engine.Create(42));
            foreach (string field in new[] { "StarsVariant", "RetryVariant", "DefeatCause" })
                json = json.Replace("\"" + field + "\"", "\"ignored" + field + "\"");
            var state = JsonUtility.FromJson<RunState>(json);
            Assert.IsTrue(_engine.ValidateLoad(state).Success);
            Assert.AreEqual("E0R0", state.Variant);
            state.RetryVariant = 4;
            Assert.IsFalse(_engine.ValidateLoad(state).Success);
        }

        [Test]
        public void WeightedShopReplaysFromCheckpoint()
        {
            var s = _engine.Create(155, starsVariant: 2);
            var p = s.Players[0];
            p.Lueurs = 30;
            Assert.IsTrue(_engine.Apply(s, Command.Buy(0, 1, 0, p.Offers[0])).Success);
            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(s));
            Assert.IsTrue(_engine.ValidateLoad(copy).Success);
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(_engine.Apply(s, Command.Reroll(0, 1)).Success);
                Assert.IsTrue(_engine.Apply(copy, Command.Reroll(0, 1)).Success);
                CollectionAssert.AreEqual(p.Offers, copy.Players[0].Offers);
            }
        }

        [Test]
        public void RetryRewardsSurviveReloadAndExpireOnVictory()
        {
            var state = _engine.Create(42, starsVariant: 3, retryVariant: 3);
            var control = _engine.Create(42);
            state.Round = control.Round = 7;
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                control.Players[0].Lueurs = state.Players[0].Lueurs;
                Resolve(control, PrototypeManor.Enemies(_db, 7));
                Resolve(state, PrototypeManor.Enemies(_db, 7));
                state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(_engine.ValidateLoad(state).Success);
                Assert.AreEqual("E3R3", state.Variant);
                Assert.IsNotEmpty(state.DefeatCause);
                Assert.AreEqual(8 * attempt, state.Determination);
                var p = state.Players[0];
                Assert.AreEqual(control.Players[0].Lueurs + (attempt == 1 ? 4 : 6), p.Lueurs);
                Assert.AreEqual(1, p.BonusFreeRolls);
                int funds = p.Lueurs;
                Assert.IsTrue(_engine.Apply(state, Command.Reroll(0, 7)).Success);
                Assert.AreEqual(funds, p.Lueurs);
                Assert.AreEqual(0, p.BonusFreeRolls);
            }
            state.Attempt = 4;
            Assert.AreEqual(24, state.Determination);
            Resolve(state);
            Assert.AreEqual(8, state.Round);
            Assert.AreEqual(0, state.Determination);
            Assert.AreEqual(0, state.Players[0].BonusFreeRolls);
            Assert.IsEmpty(state.DefeatCause);
        }

        [Test]
        public void DeterminationBoostsBothSeatsOnly()
        {
            var state = _engine.Create(42, 2, retryVariant: 2);
            state.Round = 7;
            state.Attempt = 1;
            foreach (int seat in new[] { 0, 1 })
                Assert.IsTrue(_engine.Apply(state, Command.Ready(seat, 7)).Success);
            var setup = _engine.BuildCombatSetup(state, PrototypeManor.Enemies(_db, 7, 2));
            var allies = setup.StartModifiers.Where(m => m.Side == CombatSide.Player).ToArray();
            Assert.AreEqual(2, allies.Length);
            foreach (var m in allies)
            {
                var u = setup.Placements.Single(c => c.Side == m.Side && c.Row == m.Row && c.Column == m.Column).Definition;
                Assert.AreEqual((u.Attack * 8 + 50) / 100, m.Attack);
                Assert.AreEqual((u.MaxHealth * 8 + 50) / 100, m.MaxHealth);
            }
            Assert.IsFalse(setup.StartModifiers.Any(m => m.Side == CombatSide.Enemy && (m.Attack != 0 || m.MaxHealth != 0)));
        }

        [Test]
        public void FivePricesRespectActAndRank()
        {
            int[] Counts(int act, int rank)
            {
                var rng = new RogueLikeGame.Gameplay.Random.Pcg32(17, 0);
                var pool = Enumerable.Range(1, 5).Select(i => new Stock { Id = i.ToString(), Remaining = 10000 }).ToArray();
                var counts = new int[6];
                for (int i = 0; i < 10000; i++)
                    counts[int.Parse(RunEngine.Draw(pool, rank, rng, int.Parse, act: act))]++;
                return counts;
            }
            var early = Counts(1, 1);
            var mid = Counts(2, 1);
            Assert.Greater(early[1], 7000);
            Assert.AreEqual(0, early[4] + early[5] + mid[5]);
            Assert.Greater(mid[3], early[3]);
            Assert.Greater(mid[4], 0);
            Assert.Greater(Counts(3, 6)[5], Counts(3, 1)[5]);
        }

        [TestCase(1, 1, 1)]
        [TestCase(8, 1, 3)]
        [TestCase(15, 2, 1)]
        public void CommonPairsCascadeAndReturnOnlyRealCopies(int round, int cost, int expected)
        {
            var s = _engine.Create(17);
            s.Round = round;
            var p = s.Players[0];
            p.Lueurs = 30;
            var stock = s.Reserve.First(x => x.Remaining >= 4 && _engine.GetCost(x.Id) == cost);
            for (int i = 0; i < 4; i++)
            {
                stock.Remaining--;
                p.Offers[0] = stock.Id;
                Assert.IsTrue(_engine.Apply(s, Command.Buy(0, round, 0, stock.Id)).Success);
            }
            var last = p.Units.Single(x => x.Id == stock.Id && x.Stars == expected);
            if (expected == 3)
            {
                Assert.AreEqual(5, last.GrantedCopies);
                Assert.AreEqual(4, _engine.SellValue(last));
                if (last.PendingAwakening)
                    Assert.IsTrue(_engine.Apply(s, Command.ChooseAwakening(0, round, last.InstanceId, 0)).Success);
                Assert.IsTrue(_engine.Apply(s, Command.Sell(0, round, last.InstanceId)).Success);
                Assert.AreEqual(30, p.Lueurs);
                Assert.AreEqual(6, _engine.SellValue(new RunUnit { Id = stock.Id, Stars = 3 }));
            }
        }

        [Test]
        public void CommonPairFitsOnFullBenchAndReturnsTwoCopies()
        {
            var s = _engine.Create(17);
            var p = s.Players[0];
            s.Round = 8;
            var stock = s.Reserve.First(x => x.Remaining >= 2 && _engine.GetCost(x.Id) == 1);
            int original = stock.Remaining;
            stock.Remaining -= 2;
            for (int i = 0; i < RunEngine.BenchSize; i++)
                p.Units.Add(new RunUnit { Id = i == 0 ? stock.Id : "seredon", InstanceId = s.NextUnitId++, OnBench = true, Column = i });
            p.Offers[0] = stock.Id;
            Assert.AreEqual(2, RunEngine.FusionStarsOnBuy(p, stock.Id, _engine.PairFusion(s, stock.Id)));
            Assert.IsTrue(_engine.Apply(s, Command.Buy(0, s.Round, 0, stock.Id)).Success);
            var unit = p.Units.Single(x => x.Id == stock.Id);
            Assert.AreEqual(2, unit.Stars);
            Assert.IsTrue(_engine.Apply(s, Command.Sell(0, s.Round, unit.InstanceId)).Success);
            Assert.AreEqual(original, stock.Remaining);
        }

        [TestCase(0, true)]
        [TestCase(0, false)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        public void TavernChargesOnceAndTargetsOnlyOneStar(int stars, bool bench)
        {
            var s = Enumerable.Range(1, 200).Select(i => _engine.Create((ulong)i)).First(run =>
            {
                run.Events.Pending = RunEngine.Tavern;
                return _engine.TavernOffer(run, 0).stars == stars;
            });
            var p = s.Players[0];
            var offer = _engine.TavernOffer(s, 0);
            Assert.AreEqual(stars == 0 ? 8 : stars == 2 ? 9 : 18, offer.price);
            p.Lueurs = offer.price - 1;
            var target = new RunUnit { Id = "thierry", InstanceId = s.NextUnitId++, OnBench = bench, Column = 1 };
            p.Units.Add(target);
            var cmd = Command.Mystery(1, 1, targets: new[] { target.InstanceId, 0 });
            Assert.IsFalse(_engine.Apply(s, cmd).Success);
            p.Lueurs++;
            if (stars == 0) Assert.IsFalse(_engine.Apply(s, Command.Mystery(1, 1)).Success);
            Assert.IsTrue(_engine.Apply(s, cmd).Success);
            Assert.IsFalse(_engine.Apply(s, cmd).Success);
            if (stars == 0) Assert.AreEqual(2, target.Stars);
            else Assert.IsTrue(p.Units.Any(x => x.OnBench && x.Id == offer.id && x.Stars == stars));
        }

        [TestCase(6)]
        [TestCase(7)]
        public void EliteAndBossCanDropBothBanners(int round)
        {
            var drops = new HashSet<ExpeditionRelic>();
            for (ulong seed = 1; seed <= 120 && drops.Count < 2; seed++)
            {
                var state = _engine.Create(seed, relicPool: 3);
                Assert.IsTrue(_engine.Apply(state, new Command { Kind = CommandKind.ChooseExpeditionRelic, Round = 1 }).Success);
                state.Round = round;
                Resolve(state);
                var p = state.Players[0];
                if (!RunEngine.TryParseRelicOffer(p.Loot[2], out var banner)) continue;
                Assert.IsTrue(RunEngine.Banner(banner));
                drops.Add(banner);
                if (p.RelicChoices.Length > 0)
                    Assert.IsTrue(_engine.Apply(state, new Command { Kind = CommandKind.ChooseExpeditionRelic, Round = state.Round }).Success);
                Assert.IsTrue(_engine.Apply(state, Command.ChooseLoot(0, state.Round, 2)).Success);
                Assert.IsTrue(_engine.ValidateLoad(JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state))).Success);
            }
            Assert.AreEqual(2, drops.Count);
        }

        [Test]
        public void MerchantAndEliteShareOneBannerPerAct()
        {
            var s = _engine.Create(17, relicPool: 3);
            var p = s.Players[0];
            Assert.IsTrue(_engine.Apply(s, new Command { Kind = CommandKind.ChooseExpeditionRelic, Round = 1 }).Success);
            p.Rank = 6;
            p.MerchantOffers = new[] { "", "", RunEngine.RelicOfferId(ExpeditionRelic.DawnBanner) };
            p.MerchantPrices = new[] { 4, 7, RunEngine.MerchantRelicPrice };
            p.Lueurs = 12;
            Assert.IsTrue(_engine.Apply(s, Command.BuyMerchantSlot(0, 1, 2)).Success);
            Assert.AreEqual(0, p.Lueurs);
            Assert.AreEqual(8, RunEngine.RecruitCapacity(1, p));
            p.Loot.AddRange(new[] { "dard", "cendre_vive", RunEngine.RelicOfferId(ExpeditionRelic.NightBanner) });
            Assert.IsFalse(_engine.Apply(s, Command.ChooseLoot(0, 1, 2)).Success);
            s.Round = 8;
            Assert.IsTrue(_engine.Apply(s, Command.ChooseLoot(0, 8, 2)).Success);
            Assert.AreEqual(9, RunEngine.RecruitCapacity(1, p));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Preview_CentralShieldUsesSameRowAndResolvesSwap(int owner)
        {
            var state = _engine.Create(17, 2);
            int edge = owner == 0 ? 4 : 5;
            var source = new RunUnit { Id = "brok", InstanceId = state.NextUnitId++, Column = edge, Row = BoardRow.Back };
            var target = new RunUnit { Id = "thierry", InstanceId = state.NextUnitId++, Column = 9 - edge, Row = BoardRow.Front };
            state.Players[owner].Units.Add(source);
            state.Players[1 - owner].Units.RemoveAll(u => u.Column == target.Column);
            state.Players[1 - owner].Units.Add(target);
            var move = Command.Move(owner, state.Round, source.InstanceId, edge, BoardRow.Front, false);
            Assert.IsTrue(_engine.PreviewTeam(state, move, out var before, out var after));
            Assert.IsFalse(before.Coverage.Any(x => x.source == source.InstanceId && x.target == target.InstanceId));
            Assert.IsTrue(after.Coverage.Any(x => x.source == source.InstanceId && x.target == target.InstanceId &&
                x.effect == EffectKind.Shield));
            Assert.AreEqual(BoardRow.Back, source.Row);
            Assert.IsTrue(_engine.Apply(state, move).Success);
            Assert.AreEqual(BoardRow.Front, source.Row);
            Assert.IsFalse(_engine.PreviewTeam(state, Command.Move(owner, state.Round, source.InstanceId,
                target.Column, BoardRow.Front, false), out _, out _));
        }

        [Test]
        public void Preview_BenchSwapSeparatesTeamRegenerationFromConditionalHeal()
        {
            _engine = PrototypeManor.CreateEngine(_db, 22, hero: 2, partner: 0);
            var state = _engine.Create(17, 2);
            var neighbour = state.Players[1].Units.Single(u => u.Hero);
            var healer = new RunUnit { Id = "dagslys", Stars = 3, Awakening = 1,
                InstanceId = state.NextUnitId++, OnBench = true };
            state.Players[0].Units.Add(healer);
            state.Players[0].Units.Add(new RunUnit { Id = "brok", Column = 4, InstanceId = state.NextUnitId++ });
            var move = Command.Move(0, state.Round, healer.InstanceId, 4, BoardRow.Front, false);
            Assert.IsTrue(_engine.PreviewTeam(state, move, out var before, out var after));
            Assert.IsTrue(before.Coverage.Any(x => x.target == neighbour.InstanceId && x.effect == EffectKind.Shield));
            Assert.IsFalse(after.Coverage.Any(x => x.target == neighbour.InstanceId && x.effect == EffectKind.Shield));
            Assert.IsTrue(after.Coverage.Any(x => x.target == neighbour.InstanceId && x.effect == EffectKind.Regeneration &&
                !x.conditional && x.flat == 4));
            Assert.IsTrue(after.Coverage.Any(x => x.target == neighbour.InstanceId && x.effect == EffectKind.Heal && x.conditional));
            Assert.IsTrue(healer.OnBench);
        }

        [TestCase(false, 2)]
        [TestCase(true, 4)]
        public void Preview_SaleCountsDistinctAcrossBothBoardsWithoutConsumingStock(bool duplicate, int expected)
        {
            var engine = PrototypeManor.CreateEngine(_db, 22, new RivalSettings(id =>
                _db.Entries.OfType<UnitData>().First(u => u.Id == id).ToDefinition()));
            var state = Enumerable.Range(1, 100).Select(seed => engine.Create((ulong)seed, 2))
                .First(s => new[] { "brok", "thierry", "haraald", "elena" }
                    .All(id => s.Reserve.Any(stock => stock.Id == id && stock.Remaining >= 2)));
            RunUnit Place(string id, int column)
            {
                state.Reserve.First(s => s.Id == id).Remaining--;
                var unit = new RunUnit { Id = id, InstanceId = state.NextUnitId++, Column = column };
                state.Players[column / 5].Units.Add(unit);
                return unit;
            }
            var sold = Place("brok", 4);
            Place("thierry", 1);
            Place("haraald", 6);
            Place("elena", 7);
            if (duplicate) Place("brok", 8);
            var command = Command.Sell(0, state.Round, sold.InstanceId);
            string original = JsonUtility.ToJson(state);
            Assert.IsTrue(engine.PreviewTeam(state, command, out var before, out var after));
            Assert.AreEqual(original, JsonUtility.ToJson(state));
            Assert.AreEqual(4, RunEngine.SynergyTiers(before.Deployed).earth);
            Assert.AreEqual(expected, RunEngine.SynergyTiers(after.Deployed).earth);
            Assert.IsTrue(engine.Apply(state, command).Success);
            var actual = state.Players.SelectMany((p, i) => p.Units.Select(u => engine.DefinitionOf(u, i)));
            Assert.AreEqual(RunEngine.SynergyTiers(actual), RunEngine.SynergyTiers(after.Deployed));
        }

        [TearDown]
        public void Clear()
        {
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        // #133 : PV après application du coefficient de vague, avant le bonus du boss duo.
        [TestCase(6, 48)] // #163
        [TestCase(7, 131)]
        [TestCase(8, 41)]
        [TestCase(14, 55)]
        [TestCase(15, 39)]
        [TestCase(22, 65)]
        public void DuoHealthAndAttackByRound(int round, int expectedHealth)
        {
            var unit = new UnitDefinition("test", "Test", Race.None, Element.None, 100, 10, 5);
            var line = RunPlan.Long22[round];
            var solo = line.EnemyDefinition(unit, 1);
            var duo = line.EnemyDefinition(unit, 1, 2);
            Assert.AreEqual(line.EnemyPercent, solo.MaxHealth);
            Assert.AreEqual(expectedHealth, duo.MaxHealth);
            int percent = line.PercentFor(2);
            Assert.AreEqual(percent / 10, duo.Attack);
        }

        [Test]
        public void LongRunPlan_HasTwentyTwoRounds()
        {
            Assert.AreEqual(22, _engine.FinalRound);
            var rows = _engine.Plan.Rounds;
            Assert.AreEqual(Enumerable.Range(1, 22), rows.Select(x => x.Round));
            Assert.AreEqual(new[] { 6, 13, 20 }, rows.Where(x => x.Kind == RoundKind.Elite).Select(x => x.Round));
            Assert.AreEqual(new[] { 7, 14 }, rows.Where(x => x.Halt).Select(x => x.Round));
            Assert.AreEqual(RoundKind.FinalBoss, rows.Last().Kind);
            foreach (var row in rows)
            {
                var enemies = PrototypeManor.Enemies(_db, row.Round).ToArray();
                Assert.That(enemies.Length, Is.InRange(1, 10));
                Assert.AreEqual(enemies.Length, row.Wave.Select(x => (x.row, x.column)).Distinct().Count());
                var duo = PrototypeManor.Enemies(_db, row.Round, 2).ToArray();
                Assert.AreEqual(row.Round == 22 ? 15 : 2 * enemies.Length - (row.Boss ? 1 : 0), duo.Length);
                if (!row.Boss) continue;
                var boss = duo.Single(x => x.Weight == 0).Placement.Definition;
                Assert.AreEqual(row.EnemyDefinition(((UnitData)_db.FindById(boss.Id)).ToDefinition(), 1, 2).MaxHealth * 16 / 10, boss.MaxHealth);
                if (boss.Id == "orsolf") Assert.AreEqual(528, boss.OnDeath.Effects.Single().SummonUnit.MaxHealth);
            }
        }

        [Test]
        public void OrsolfDuo_SplitsEscortsAndExtendsOnlyTheFinalFight()
        {
            var wave = PrototypeManor.Wave(22, 2).ToArray();
            Assert.AreEqual(1, wave.Count(x => x.id == "ysold"));
            Assert.AreEqual(1, wave.Count(x => x.id == "orsolf"));
            Assert.AreEqual(15, wave.Select(x => (x.row, x.column)).Distinct().Count());
            for (int p = 0; p < 2; p++)
                Assert.AreEqual(7, wave.Count(x => x.id != "orsolf" && x.column / RunEngine.ColumnsPerPlayer == p));
            foreach (var row in _engine.Plan.Rounds)
            {
                var solo = row.SettingsFor(1);
                var duo = row.SettingsFor(2);
                Assert.AreEqual(row.Round == 22 ? 420 : solo.SilenceStartTime, duo.SilenceStartTime);
                Assert.AreEqual(row.Round == 22 ? 680 : solo.TimeLimit, duo.TimeLimit);
            }
            Assert.AreEqual(360, _engine.Plan[22].SettingsFor(1).SilenceStartTime);
            Assert.AreEqual(560, _engine.Plan[22].SettingsFor(1).TimeLimit);
        }

        [Test]
        public void LongRunPlan_SevenRoundPlanUnchanged()
        {
            var demo = PrototypeManor.CreateEngine(_db);
            Assert.AreEqual(20, demo.Create(1).Veil);
            Assert.AreEqual(5, demo.MaxRank);
            ulong Fight(RunEngine engine, int round)
            {
                var state = engine.Create(37);
                state.Round = round;
                return CombatSimulator.Run(engine.BuildCombatSetup(state, PrototypeManor.Enemies(_db, round))).Fingerprint;
            }
            // Les cases de terrain dépendent du type de round : on ne compare que les rounds de même type.
            for (int r = 1; r <= 7; r++)
                if (demo.Plan[r].Kind == _engine.Plan[r].Kind) Assert.AreEqual(Fight(demo, r), Fight(_engine, r));
        }

        // Empreinte produite par le catalogue v3 avant l'ajout de la Plume et du Linceul.
        // Depuis #101 (lot A du roster JDR), la réserve compte de nouvelles recrues : une sauvegarde v3 est refusée proprement
        // (« Ancien catalogue incompatible »), sans exception ni état partiel.
        [TestCase(7, "NrOUItivf1JQPRR54lLIYMEa5caxT+rXcJ7v1QLG1xs=")]
        [TestCase(22, "jHBFOAZQaYLh32z426VRynQvdIDyJicO4XfTu8ckX/M=")]
        public void VersionThreeFromOlderRosterIsRefusedCleanly(int rounds, string fingerprint)
        {
            var engine = PrototypeManor.CreateEngine(_db, rounds);
            var state = engine.Create(1);
            state.Version = 3;
            state.CatalogFingerprint = fingerprint;
            state.Veil = 13;
            var result = engine.ValidateLoad(state);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(CommandError.Catalog, result.Code);
            Assert.AreEqual(3, state.Version, "Un refus ne migre rien.");
        }

        private CombatResult Resolve(RunState state, IEnumerable<RunEnemy> wave = null)
        {
            var mob = new UnitDefinition("mob", "mob", Race.None, Element.None, 1, 0, 1);
            Assert.IsTrue(_engine.Apply(state, Command.Ready(0, state.Round)).Success);
            var result = CombatSimulator.Run(_engine.BuildCombatSetup(state, wave ?? new[]
                { new RunEnemy(new UnitPlacement(mob, CombatSide.Enemy, BoardRow.Front, 0), 1) }));
            Assert.IsTrue(_engine.ApplyCombatResult(state, result).Success);
            return result;
        }

        [TestCase(RunPhase.Won)]
        [TestCase(RunPhase.Lost)]
        public void OnlineSettlementPreservesAnotherCheckpointEvenIfAlreadyPaid(RunPhase phase)
        {
            var local = new UI.SoloRun(_engine, 42, null);
            local.State.Round = 8;
            var saved = local.Save();
            var remote = new UI.SoloRun(_engine, 42, null, 2);
            remote.State.Phase = phase;
            var profile = CampProfile.New();
            foreach (bool paid in new[] { true, false })
            {
                Assert.AreEqual(paid, profile.Settle(remote.RunId, remote.State));
                Assert.IsFalse(UI.SoloRun.MatchesSave(saved, remote.RunId));
            }
            Assert.IsTrue(UI.SoloRun.MatchesSave(saved, local.RunId));
            Assert.IsTrue(UI.SoloRun.MatchesSave(saved.Replace(local.RunId, ""), remote.RunId));
            var loaded = new UI.SoloRun(_engine, 1, null);
            Assert.IsTrue(loaded.TryLoad(saved, out _));
            Assert.AreEqual(8, loaded.State.Round);
        }

        [TestCase(RunPhase.Preparation, false, false, false, false, false)]
        [TestCase(RunPhase.Combat, true, true, false, false, false)]
        [TestCase(RunPhase.Lost, true, true, false, true, false)]
        [TestCase(RunPhase.Won, true, false, false, true, false)]
        [TestCase(RunPhase.Won, false, true, true, false, true)]
        [TestCase(RunPhase.Lost, false, false, true, false, false)]
        public void EndActionsRespectModeAndSave(RunPhase phase, bool online, bool saved, bool retry, bool lobby, bool confirm)
        {
            Assert.AreEqual((retry, lobby, confirm), UI.SoloRun.EndActions(phase, online, saved));
        }

        [TestCase("absent")]
        [TestCase("double")]
        [TestCase("collision")]
        public void InvalidDeploymentIsRejectedBeforeSimulation(string problem)
        {
            var run = new UI.SoloRun(_engine, 159, null);
            var p = run.Player;
            var hero = p.Units.Single();
            if (problem == "absent") p.Units.Clear();
            else p.Units.Add(new RunUnit { Hero = problem == "double", Id = problem == "double" ? hero.Id : "brok",
                Row = hero.Row, Column = problem == "double" ? (hero.Column + 1) % RunEngine.ColumnsPerPlayer : hero.Column,
                InstanceId = run.State.NextUnitId++ });
            p.Ready = true;
            run.State.Phase = RunPhase.Combat;
            var loaded = new UI.SoloRun(_engine, 1, _ => throw new System.Exception("Simulation prématurée"));
            Assert.IsFalse(loaded.TryLoad(run.Save(), out _));
            Assert.AreEqual(1UL, loaded.State.Seed);
        }

        [TestCase(5, 3)]
        [TestCase(6, 0)]
        [TestCase(7, 0)]
        [TestCase(14, 0)]
        [TestCase(15, 0)]
        public void PreviousJournalOnlyRestartsOnChangedWaves(int round, int expectedCursor)
        {
            UI.SoloRun NewRun() => new UI.SoloRun(_engine, 163, r => PrototypeManor.Enemies(_db, r));
            var original = NewRun();
            original.State.Round = round;
            Assert.IsTrue(original.Apply(Command.Ready(0, round)).Success);
            string json = original.Save(3).Replace("\"ReplayVersion\":5", "\"ReplayVersion\":2");
            var restored = NewRun();
            Assert.IsTrue(restored.TryLoad(json, out int cursor));
            Assert.AreEqual(expectedCursor, cursor);
            Assert.AreEqual(original.RunId, restored.RunId);
        }

        [Test]
        public void PeikkoKeepsLegacyChoicesAndReplaysFromDeployment()
        {
            var engine = PrototypeManor.CreateEngine(_db, 22, hero: 2);
            UI.SoloRun NewRun() => new UI.SoloRun(engine, 166, r => PrototypeManor.Enemies(_db, r));
            var original = NewRun();
            var tree = HeroTree.WithChoices(4, 2, 1, 2, 1);
            tree.Hero = 2;
            RunEngine.ApplyTree(original.State, 0, tree);
            Assert.IsTrue(original.Apply(Command.Ready(0, 1)).Success);
            string json = original.Save(3);
            var loaded = NewRun();
            Assert.IsTrue(loaded.TryLoad(json.Replace("\"ReplayVersion\":5", "\"ReplayVersion\":4"), out int cursor));
            Assert.AreEqual(0, cursor);
            Assert.AreEqual(tree, loaded.Player.Tree);
            Assert.IsTrue(loaded.Combat.Units.Any(u => u.IsSummon && u.Definition.Id == "tourelle-feu"));
            Assert.AreEqual(original.Combat.Fingerprint, loaded.Combat.Fingerprint);
            Assert.IsTrue(NewRun().TryLoad(json, out int current));
            Assert.AreEqual(3, current);
        }

        [Test]
        public void LegacyFamilyJournalRestartsWithoutLosingTheTeam()
        {
            UI.SoloRun NewRun() => new UI.SoloRun(_engine, 165, r => PrototypeManor.Enemies(_db, r));
            var original = NewRun();
            var state = original.State;
            var hero = original.Player.Units.Single(u => u.Hero);
            original.Player.Units.Add(new RunUnit { Id = "haraald", InstanceId = state.NextUnitId++,
                Stars = 1, Column = (hero.Column + 1) % RunEngine.ColumnsPerPlayer, Row = BoardRow.Front });
            Assert.IsTrue(original.Apply(Command.Ready(0, 1)).Success);
            string json = original.Save(3).Replace("\"ReplayVersion\":5", "\"ReplayVersion\":3");
            var loaded = NewRun();
            Assert.IsTrue(loaded.TryLoad(json, out int cursor));
            Assert.AreEqual(0, cursor);
            Assert.AreEqual(original.RunId, loaded.RunId);
            Assert.AreEqual(original.Combat.Fingerprint, loaded.Combat.Fingerprint);
        }

        [Test]
        public void LegacyAurunCombatRestartsPlaybackWithoutLosingTheRun()
        {
            UI.SoloRun NewRun() => new UI.SoloRun(_engine, 159, round => PrototypeManor.Enemies(_db, round));
            var original = NewRun();
            original.State.HeroXp = RunState.LevelCost;
            Assert.IsTrue(original.Apply(Command.Ready(0, 1)).Success);
            string json = original.Save(3);
            var restored = NewRun();
            Assert.IsTrue(restored.TryLoad(json, out int current));
            Assert.AreEqual(3, current);
            Assert.IsTrue(restored.TryLoad(json.Replace("ReplayVersion", "ignored"), out int previous));
            Assert.AreEqual(0, previous);
            Assert.AreEqual(original.RunId, restored.RunId);
            Assert.AreEqual(original.Combat.Fingerprint, restored.Combat.Fingerprint);
        }

        [Test]
        public void HeroPreviewMatchesPreviousLevelAndVisitsGiveNoExperience()
        {
            foreach (RoomKind room in System.Enum.GetValues(typeof(RoomKind)))
            {
                int xp = room switch
                {
                    RoomKind.Combat => 1,
                    RoomKind.Elite => 2,
                    RoomKind.MiniBoss or RoomKind.FinalBoss => 3,
                    _ => 0
                };
                Assert.AreEqual(xp, RunEngine.Experience(room));
            }
            var state = _engine.Create(160);
            var p = state.Players[0];
            p.Tree = HeroTree.WithChoices(4, 1, 2, 1, 1);
            while (state.HeroXp < RunState.MaxHeroXp)
            {
                var before = _engine.PreparedDefinition(state, p.Units.Single(), 0);
                state.HeroXp += RunState.LevelCost;
                var previous = _engine.PreviousHeroDefinition(state, 0);
                Assert.AreEqual(before.MaxHealth, previous.MaxHealth);
                Assert.AreEqual(before.Attack, previous.Attack);
            }
        }

        [Test]
        public void AurunScalesOnlySharedEssence()
        {
            var state = _engine.Create(159);
            var player = state.Players[0];
            UnitDefinition Hero() => _engine.PreparedDefinition(state, player.Units.Single(), 0);
            for (int level = 1; level <= 5; level++)
            {
                state.HeroXp = (level - 1) * RunState.LevelCost;
                CollectionAssert.AreEqual(new[] { 14 + 2 * (level - 1), 10 + 2 * (level - 1) },
                    Hero().Ultimate.Effects.Select(e => e.Flat));
            }
            player.Tree = HeroTree.WithChoices(4, 1, 1, 1, 1);
            Assert.AreEqual(14, Hero().Ultimate.Effects[0].Flat);
            player.Tree = HeroTree.WithChoices(4, 1, 1, 1, 2);
            Assert.AreEqual(6, Hero().Ultimate.Effects[0].Flat);
        }

        [TestCase(1, 1)]
        [TestCase(1, 30)]
        [TestCase(7, 30)]
        public void DefeatKeepsTheCauseAndExplainsTheActualReward(int round, int veil)
        {
            var run = new UI.SoloRun(_engine, 159, _ => PrototypeManor.Enemies(_db, 7), retryVariant: 3);
            run.State.Round = round;
            run.State.Veil = veil;
            Assert.IsTrue(run.Apply(Command.Ready(0, round)).Success);
            Assert.IsTrue(run.Finish().Success);
            Assert.IsNotEmpty(run.State.DefeatCause);
            if (veil == 1)
            {
                Assert.AreEqual(RunPhase.Lost, run.State.Phase);
                CollectionAssert.Contains(new RunScore(run.State).Tips, run.State.DefeatCause);
                Assert.IsNotEmpty(run.Combat.Events);
            }
            else if (round == 1) Assert.AreEqual("Tu avances en salle 2", run.DefeatNextStep());
            else
            {
                StringAssert.Contains("Même gardien, tentative 2", run.DefeatNextStep());
                StringAssert.Contains("+4 lueurs", run.DefeatNextStep());
                StringAssert.Contains("1 relance", run.DefeatNextStep());
                StringAssert.Contains("+8 %", run.DefeatNextStep());
            }
        }

        [TestCase(1, 5)]
        [TestCase(2, 5)]
        public void DukeReinforcementsPersistOnRetry(int players, int divisor)
        {
            var state = _engine.Create(42, players, retryVariant: 3);
            state.Round = 22;
            for (int seat = 0; seat < players; seat++)
                Assert.IsTrue(_engine.Apply(state, Command.Ready(seat, 22)).Success);
            var wave = PrototypeManor.Enemies(_db, 22, players);
            var first = _engine.BuildCombatSetup(state, wave);
            foreach (var enemy in first.Placements.Where(p => p.Side == CombatSide.Enemy))
            {
                var bonus = first.StartModifiers.Single(m => m.Side == enemy.Side &&
                    m.Row == enemy.Row && m.Column == enemy.Column);
                Assert.AreEqual(enemy.Definition.MaxHealth / divisor, bonus.MaxHealth);
                Assert.AreEqual(enemy.Definition.Attack / divisor, bonus.Attack);
            }
            state.Attempt = 1;
            var retry = _engine.BuildCombatSetup(state, wave);
            CollectionAssert.AreEqual(first.StartModifiers.Where(m => m.Side == CombatSide.Enemy).Select(m => (m.Row, m.Column, m.MaxHealth, m.Attack)),
                retry.StartModifiers.Where(m => m.Side == CombatSide.Enemy).Select(m => (m.Row, m.Column, m.MaxHealth, m.Attack)));
            Assert.AreEqual(8, state.Determination);
            Assert.IsTrue(state.Compensation);
        }

        [Test]
        public void BossDefeat_DoesNotAdvanceRound()
        {
            foreach (var (round, loss) in new[] { (7, 10), (14, 12), (22, 15) })
            {
                var state = _engine.Create(42);
                state.Round = round;
                var wave = PrototypeManor.Enemies(_db, round);
                Resolve(state, wave);
                Assert.AreEqual(round, state.Round);
                Assert.AreEqual(1, state.Attempt);
                Assert.AreEqual(30 - loss, state.Veil);
                var offers = state.Players[0].Offers.ToArray();
                if (round == 22) state.Veil = 30;
                var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                Assert.IsTrue(_engine.ValidateLoad(copy).Success);
                Assert.AreEqual(Resolve(state, wave).Fingerprint, Resolve(copy, wave).Fingerprint);
                Assert.AreEqual(2, state.Attempt);
                CollectionAssert.AreNotEqual(offers, state.Players[0].Offers);
                Assert.AreEqual(JsonUtility.ToJson(state), JsonUtility.ToJson(copy));
            }
        }

        [Test]
        public void OrsolfSecondPhase_OnDeathSummons()
        {
            var boss = PrototypeManor.Enemies(_db, 22).Single(x => x.Weight == 0);
            foreach (int hp in new[] { 1, 1000 })
            {
                // La première frappe tue le duc, puis l’Ombre doit avoir le temps d’arriver au contact.
                var strike = new SkillDefinition("Assaut", SkillTrigger.ManaFull, TargetRule.EnemyMelee,
                    new[] { SkillEffect.Damage(100), SkillEffect.Stun(80, EffectScope.Self) });
                var hero = new UnitDefinition("test", "test", Race.None, Element.None, hp, 1000, 4,
                    maxMana: 100, startingMana: 100, ultimate: strike);
                var setup = new CombatSetup(new[] { new UnitPlacement(hero, CombatSide.Player, BoardRow.Front, 2),
                    boss.Placement }, 42UL, CombatSettings.Default);
                var result = CombatSimulator.Run(setup);
                var shadow = result.Units.Single(x => x.Definition.Id == "orsolf-ombre");
                Assert.IsTrue(shadow.IsSummon && shadow.CountsForVictory);
                Assert.AreEqual(2, shadow.StartColumn);
                Assert.AreEqual(hp == 1, shadow.IsAlive);
                Assert.AreEqual(hp == 1 ? CombatOutcome.Defeat : CombatOutcome.Victory, result.Outcome);
            }
        }

        [Test]
        public void ActEnd_HealsVeilAndPaysBonus()
        {
            foreach (var (r, bonus) in new[] { (7, 5), (14, 8) })
            foreach (int veil in new[] { 18, 29 })
            {
                var state = _engine.Create(2);
                state.Round = r;
                state.Veil = veil;
                var result = Resolve(state);
                Assert.AreEqual(veil == 18 ? 24 : 30, state.Veil);
                Assert.AreEqual(6 + RunEngine.Income(r + 1, 6, 1, 3) + bonus, state.Players[0].Lueurs);
                Assert.IsFalse(_engine.ApplyCombatResult(state, result).Success);
                Assert.AreEqual(3, state.Players[0].Loot.Count);
            }
        }

        [Test]
        public void Income_PerRoundTable()
        {
            int[] values = { 6,4,4,5,5,5,6,6,6,6,7,7,7,7,7,8,8,8,8,9,9,9 };
            for (int i = 0; i < values.Length; i++)
            {
                Assert.AreEqual(values[i], RunEngine.Income(i + 1, 0, 0, 0));
                Assert.AreEqual(values[i] + 9, RunEngine.Income(i + 1, 40, 4, 5));
            }
        }

        [Test]
        public void Rank6_EnablesSevenUnitsAndOdds()
        {
            var state = _engine.Create(1);
            var p = state.Players[0];
            p.Lueurs = 100;
            while (p.Rank < 5) Assert.IsTrue(_engine.Apply(state, Command.LevelUpOutpost(0, 1)).Success);
            Assert.AreEqual(12, p.UpgradeCost);
            var waiting = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(_engine.ValidateLoad(waiting).Success);
            for (int i = 0; i < 8; i++)
            {
                if (waiting.Players[0].Loot.Count > 0)
                    Assert.IsTrue(_engine.Apply(waiting, Command.ChooseLoot(0, waiting.Round, 0)).Success);
                Resolve(waiting);
            }
            Assert.AreEqual(6, waiting.Players[0].UpgradeCost);
            Assert.AreEqual((12, 6, 15, 40), RunPlan.Ranks[5]);
            Assert.IsTrue(_engine.Apply(state, Command.LevelUpOutpost(0, 1)).Success);
            for (int i = 1; i <= 8; i++)
            {
                p.Units.Add(new RunUnit { Id = "thierry", InstanceId = i + 1, OnBench = true });
                Assert.AreEqual(i <= 7, _engine.Apply(state, Command.Move(0, 1, i + 1, i % 5,
                    i < 5 ? BoardRow.Front : BoardRow.Back)).Success);
            }
        }

        [Test]
        public void LootCalendar_TenItemsPerRun()
        {
            var state = _engine.Create(1);
            var p = state.Players[0];
            int count = 0;
            while (state.Phase == RunPhase.Preparation)
            {
                int round = state.Round;
                var line = _engine.Plan[round];
                Resolve(state);
                if (p.Loot.Count == 0) continue;
                count++;
                if (!string.IsNullOrEmpty(line.Signature)) Assert.AreEqual(line.Signature, p.Loot[0]);
                if (p.Chest.Count == RunEngine.ChestSize)
                    Assert.IsTrue(_engine.Apply(state, Command.DiscardItem(0, state.Round,
                        p.Chest.First(x => x.Definition.Rarity == ItemRarity.Common).InstanceId)).Success);
                Assert.IsTrue(_engine.Apply(state, Command.ChooseLoot(0, state.Round, 0)).Success);
                Assert.LessOrEqual(p.Chest.Count, RunEngine.ChestSize);
            }
            Assert.AreEqual(RunPhase.Won, state.Phase);
            Assert.AreEqual(10, count);
            Assert.AreEqual(4, state.ClaimedRelics.Distinct().Count());
        }

        [Test]
        public void FullRun_Reproducible()
        {
            // Le tirage de la boutique dépend du catalogue (#101 l'a agrandi) : on prend la première graine gagnante
            // parmi les cent premières (#134), puis on vérifie que la rejouer donne exactement la même partie.
            var sim = new RunSimulation();
            var first = new List<ulong>();
            var second = new List<ulong>();
            RunState a = null;
            ulong seed = 0;
            for (ulong s = 1; s <= 100 && a?.Phase != RunPhase.Won; s++)
            {
                first.Clear();
                seed = s;
                a = sim.Play(_db, s, RunSimulation.Bot.Raisonnable, first, retryVariant: 3);
            }
            var b = sim.Play(_db, seed, RunSimulation.Bot.Raisonnable, second, true, retryVariant: 3);
            Assert.AreEqual(RunPhase.Won, a.Phase, "Aucune victoire du bot raisonnable sur les graines 1 à 100.");
            Assert.AreEqual(22, a.Round);
            Assert.AreEqual(first, second);
            Assert.AreEqual(JsonUtility.ToJson(a), JsonUtility.ToJson(b));
        }
    }
}
