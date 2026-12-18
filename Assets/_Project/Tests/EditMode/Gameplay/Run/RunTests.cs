using System.Linq;
using System.Collections.Generic;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using static RogueLikeGame.Gameplay.Run.CommandKind;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    public sealed class RunTests
    {
        private static UnitDefinition Unit(string id, int health = 20, int attack = 10, int speed = 5) =>
            new UnitDefinition(id, id, Race.None, Element.None, health, attack, speed);

        private readonly RunEngine _engine = new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) });
        private RunState _state;
        [SetUp]
        public void ResetState() => _state = null;

        [Test]
        public void Version14MigratesBetweenBattlesButRejectsOldTimeline()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) }, Unit("hero"));
            var state = engine.Create(42);
            state.Version = 14;
            Assert.IsTrue(engine.ValidateLoad(state).Success);
            Assert.AreEqual(15, state.Version);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            state.Version = 14;
            Assert.IsFalse(engine.ValidateLoad(state).Success);
        }

        [Test]
        public void LegacyHeroSaveUsesCurrentDisplayName()
        {
            RunEngine Engine(string name) => new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) },
                new UnitDefinition("auron", name, Race.None, Element.None, 70, 6, 5));
            var save = Engine("Auron Steinhart").Create(42);
            var current = Engine("Aurun");
            var loaded = current.ValidateLoad(save);
            Assert.That(loaded.Success, Is.True, loaded.Error);
            var hero = save.Players[0].Units.Single(u => u.Hero);
            Assert.That(hero.Id, Is.EqualTo("auron"));
            Assert.That(current.PreparedDefinition(save, hero, 0).Name, Is.EqualTo("Aurun"));
        }

        private PlayerState P => _state.Players[0];

        private Command Cmd(CommandKind kind, int slot = 0, int unit = 0, int col = 0,
            int player = 0, int amount = 0, bool bench = false, BoardRow row = BoardRow.Front) =>
            new Command { Round = _state?.Round ?? 1, ExpectedUnitId = "a", Kind = kind, PlayerId = player, Slot = slot, UnitId = unit,
                Column = col, Amount = amount, ToBench = bench, Row = row };

        private void Ok(Command command)
        {
            var result = _engine.Apply(_state, command);
            Assert.IsTrue(result.Success, result.Error);
        }

        private void Reject(Command command)
        {
            string snapshot = JsonUtility.ToJson(_state);
            var result = _engine.Apply(_state, command);
            Assert.IsFalse(result.Success);
            Assert.IsNotEmpty(result.Error);
            Assert.AreEqual(snapshot, JsonUtility.ToJson(_state));
        }

        [Test]
        public void ForecastSkipsEmptyBoardAndInactivePhases()
        {
            var state = _engine.Create(17);
            state.Players[0].Units.Clear();
            var wave = new[] { new RunEnemy(new UnitPlacement(Unit("tank"), CombatSide.Enemy, BoardRow.Front, 0), 1) };
            Assert.IsEmpty(_engine.ForecastTurnOrder(state, wave, 6));
            state.Players[0].Units.Add(new RunUnit { Id = "a", InstanceId = state.NextUnitId++, OnBench = false });
            foreach (var phase in new[] { RunPhase.Combat, RunPhase.Won, RunPhase.Lost })
            {
                state.Phase = phase;
                Assert.IsEmpty(_engine.ForecastTurnOrder(state, wave, 6));
            }
        }

        [Test]
        public void ForecastMatchesCombatAndLeavesTheBoardUntouched()
        {
            foreach (ulong seed in new ulong[] { 0, 17, ulong.MaxValue })
            foreach (int speed in new[] { 3, 5, 9 })
            {
                var engine = new RunEngine(new[] { new CatalogUnit(Unit("a", 100), 1, 10) }, Unit("hero", 200));
                var state = engine.Create(seed);
                var player = state.Players[0];
                var recruit = new RunUnit { Id = "a", InstanceId = state.NextUnitId++, OnBench = true };
                player.Units.Add(recruit);
                var wave = new[]
                {
                    new RunEnemy(new UnitPlacement(Unit("tank", 300, 6, speed), CombatSide.Enemy, BoardRow.Front, 2), 1),
                    new RunEnemy(new UnitPlacement(Unit("fragile", 1), CombatSide.Enemy, BoardRow.Front, 0), 1)
                };
                var move = Command.Move(0, 1, recruit.InstanceId, 3, BoardRow.Back);
                var weights = state.EnemyWeights;
                var preview = engine.ForecastTurnOrder(state, wave, 8, move);
                Assert.AreEqual(8, preview.Count);
                Assert.IsTrue(recruit.OnBench);
                Assert.AreEqual(0, recruit.Column);
                Assert.AreSame(weights, state.EnemyWeights);
                Assert.IsEmpty(engine.ForecastTurnOrder(state, wave, 8, Command.Move(0, 1, recruit.InstanceId, 0)));
                Assert.IsTrue(engine.Apply(state, move).Success);
                var forecast = engine.ForecastTurnOrder(state, wave, 8);
                Assert.AreSame(weights, state.EnemyWeights);
                Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
                var combat = CombatSimulator.Run(engine.BuildCombatSetup(state, wave));
                var actual = combat.Events.Where(e => e.Type == CombatEventType.TurnStarted).Take(8)
                    .Select(e => (e.Actor, e.Time)).ToArray();
                CollectionAssert.AreEqual(actual, preview.Select(t => (t.actor, t.time)));
                CollectionAssert.AreEqual(actual, forecast.Select(t => (t.actor, t.time)));
                foreach (var turn in forecast)
                {
                    var unit = combat.Units[turn.actor];
                    var p = turn.placement;
                    Assert.AreEqual((unit.Definition.Id, unit.Side, unit.StartRow, unit.StartColumn),
                        (p.Definition.Id, p.Side, p.Row, p.Column));
                }
            }
        }

        [Test]
        public void ForecastSwapsOnlyInPreviewAndStopsAtElimination()
        {
            UnitDefinition Shooter(string id) => new UnitDefinition(id, id, Race.None, Element.None, 20, 10, 5, range: 12);
            var engine = new RunEngine(new[] { new CatalogUnit(Shooter("a"), 1, 10) }, Shooter("hero"));
            var state = engine.Create(43); // #134 : sans Brume pour que le premier coup élimine la cible.
            var hero = state.Players[0].Units.Single();
            var recruit = new RunUnit { Id = "a", InstanceId = state.NextUnitId++, Column = 1 };
            state.Players[0].Units.Add(recruit);
            var wave = new[] { new RunEnemy(new UnitPlacement(Unit("target", 1), CombatSide.Enemy, BoardRow.Front, 0), 1) };
            var swap = Command.Move(0, 1, recruit.InstanceId, 0);
            Assert.AreEqual("a", engine.ForecastTurnOrder(state, wave, 6, swap).Single().placement.Definition.Id);
            Assert.AreEqual("hero", engine.ForecastTurnOrder(state, wave, 6).Single().placement.Definition.Id);
            Assert.AreEqual(0, hero.Column);
            Assert.AreEqual(1, recruit.Column);
        }

        [Test]
        public void EveryPromotedPrototypeUnitFinishesCombat()
        {
            var created = new List<ScriptableObject>();
            try
            {
                var db = PrototypeGenerator.GenerateInMemory(created);
                var units = db.Entries.OfType<UnitData>().ToArray();
                Assert.GreaterOrEqual(units.Length, 24);
                foreach (int stars in new[] { 2, 3 })
                foreach (var data in units)
                {
                    var unit = RunEngine.AtStars(data.ToDefinition(), stars);
                    if (data.Id == "dorchadas")
                        Assert.AreEqual(int.MaxValue, unit.Ultimate.Effects.Single(x => x.Kind == EffectKind.ManaDrain).Flat);
                    var result = CombatSimulator.Run(new CombatSetup(new[]
                    {
                        new UnitPlacement(unit, CombatSide.Player, data.RecommendedRow, 0),
                        new UnitPlacement(unit, CombatSide.Enemy, data.RecommendedRow, 0)
                    }, 23UL, db.Settings.ToDefinition()));
                    Assert.AreEqual(CombatEventType.CombatEnded, result.Events.Last().Type, data.Id);
                }
            }
            finally
            {
                foreach (var asset in created) Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void PromotionPreservesTriggersAndCapsNumericEffects()
        {
            var effects = new[]
            {
                SkillEffect.ArmorBuff(4, 40), SkillEffect.AttackBuff(-2, strongestOnly: true),
                SkillEffect.Taunt(40), SkillEffect.Stealth(24), SkillEffect.Charm(40),
                SkillEffect.Stealth(), SkillEffect.NegateNextHit(2), SkillEffect.NegateNextUltimate(),
                SkillEffect.ManaDrain(int.MaxValue), SkillEffect.ManaGain(5), SkillEffect.ManaSteal(5),
                SkillEffect.Summon(Unit("spawn"), 2, SummonPlacement.LeftmostFrontRow, true),
                SkillEffect.Damage(100, int.MaxValue), SkillEffect.Stun(int.MaxValue),
                SkillEffect.AttackBuff(3, 10), SkillEffect.Heal(0, 8), SkillEffect.Shield(0, 10)
            };
            var periodic = new SkillDefinition("P", SkillTrigger.EveryNthAction, TargetRule.AllyWithUnitId,
                effects, actionInterval: 3, targetUnitId: "ally");
            var death = new SkillDefinition("D", SkillTrigger.OnDeath, TargetRule.AllyAll,
                new[] { SkillEffect.Heal(0, 2) });
            var unit = new UnitDefinition("u", "u", Race.None, Element.None, int.MaxValue, int.MaxValue,
                5, preferredRow: BoardRow.Back, periodic: periodic, onDeath: death);
            foreach (int level in new[] { 1, 2 })
            {
                var promoted = RunEngine.AtStars(unit, level + 1);
                int factor = 1 << level;
                Assert.AreEqual(int.MaxValue, promoted.MaxHealth);
                Assert.AreEqual(int.MaxValue, promoted.Attack);
                Assert.AreEqual(BoardRow.Back, promoted.PreferredRow);
                Assert.AreEqual(3, promoted.Periodic.ActionInterval);
                Assert.AreEqual("ally", promoted.Periodic.TargetUnitId);
                Assert.AreEqual(2 * factor, promoted.OnDeath.Effects.Single().Flat);
                var e = promoted.Periodic.Effects;
                Assert.AreEqual(4 + 2 * level, e[0].StatAmount);
                Assert.AreEqual(-2 - level, e[1].StatAmount);
                Assert.IsTrue(e[1].StrongestOnly);
                foreach (int i in new[] { 0, 2, 3, 4, 14 }) Assert.AreEqual(effects[i].Flat + 10 * level, e[i].Flat);
                foreach (int i in new[] { 1, 5, 6, 7, 8, 9 }) Assert.AreEqual(effects[i].Flat, e[i].Flat);
                Assert.AreEqual(5 * factor, e[10].Flat);
                Assert.AreEqual(2, e[11].Count);
                Assert.IsTrue(e[11].CountsForVictory);
                Assert.AreEqual(SummonPlacement.LeftmostFrontRow, e[11].Placement);
                Assert.AreEqual(20 * factor, e[11].SummonUnit.MaxHealth);
                Assert.AreEqual(int.MaxValue, e[12].Flat);
                Assert.AreEqual(int.MaxValue, e[13].Flat);
                Assert.AreEqual(3, e[14].StatAmount);
                Assert.AreEqual(8 * factor, e[15].Flat);
                Assert.AreEqual(10 * factor, e[16].Flat);
            }
        }

        [Test]
        public void StaleCommandsAndInvalidSalesAreAtomic()
        {
            _state = _engine.Create(23);
            Reject(Command.Reroll(0, 2));
            Reject(Command.Buy(0, 1, 0, "b"));
            Assert.AreEqual(CommandError.Round, _engine.Apply(_state, Command.Ready(0, 0)).Code);
            Assert.AreEqual(CommandError.OfferChanged, _engine.Apply(_state, Command.Buy(0, 1, 0, "b")).Code);
            var result = _engine.Apply(_state, Command.Buy(0, 1, 0, "a"));
            Assert.AreEqual(1, result.CreatedInstanceIds.Single());
            Assert.AreEqual(1, _engine.GetCost("a"));
            Assert.AreEqual(1, _engine.SellValue(P.Units.Single()));
            _state.Reserve = System.Array.Empty<Stock>();
            Reject(Command.Sell(0, 1, 1));
            Assert.AreEqual(CommandError.InvalidState, _engine.ValidateLoad(_state).Code);
        }

        [Test]
        public void SavesRequireMatchingVersionCatalogAndHeroes()
        {
            var state = _engine.Create(2);
            var changed = new RunEngine(new[] { new CatalogUnit(Unit("a", 21), 1, 10) });
            Assert.AreEqual(CommandError.Catalog, changed.ValidateLoad(state).Code);
            Assert.IsNotEmpty(changed.ValidateLoad(state).Error);
            var hero = new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) }, Unit("h"));
            Assert.AreEqual(CommandError.Catalog, hero.ValidateLoad(state).Code);
            state.Version = 0;
            Assert.AreEqual(CommandError.Version, _engine.ValidateLoad(state).Code);
            Assert.IsNotEmpty(_engine.ValidateLoad(state).Error);
        }

        [Test]
        public void DuoAlternatesPriorityAndKeepsSeparateStreamsAndHeroes()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 1) }, Unit("left"), Unit("right"));
            var state = engine.Create(42, 2);
            var left = state.Players[0];
            var right = state.Players[1];
            Assert.AreEqual("left", engine.Create(42).Players.Single().Units.Single().Id);
            Assert.AreEqual("a", left.Offers[0]);
            var before = right.ShopRandom;
            Assert.IsTrue(engine.Apply(state, Command.Reroll(0, 1)).Success);
            Assert.AreEqual(before, right.ShopRandom);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Unready(0, 1)).Success);
            Assert.IsFalse(left.Ready);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(1, 1)).Success);
            Assert.IsFalse(engine.Apply(state, Command.Unready(1, 1)).Success);
            var setup = engine.BuildCombatSetup(state, new[] { Enemy("e") });
            Assert.AreEqual("right", setup.Placements[1].Definition.Id);
            Assert.IsTrue(engine.ApplyCombatResult(state, CombatSimulator.Run(setup)).Success);
            Assert.AreEqual("a", right.Offers[0]);
            Assert.AreEqual(new Pcg32(42, 0).Fork("shop/p1/round-2").GetState().Seed, right.ShopRandom.Seed);
            Assert.IsTrue(engine.Apply(state, Command.Buy(1, 2, 0, "a")).Success);
            Assert.IsFalse(engine.Apply(state, Command.Move(1, 2, 3, 3)).Success);
        }

        [Test]
        public void SwapsKeepSlotsAndRespectCapacity()
        {
            _state = _engine.Create(42);
            Ok(Command.Buy(0, 1, 0, "a"));
            Ok(Command.Buy(0, 1, 1, "a"));
            Ok(Command.Move(0, 1, 1, 1, toBench: true));
            Assert.AreEqual(0, P.Units[1].Column);
            Ok(Command.Place(0, 1, 1, 2));
            Ok(Command.Place(0, 1, 2, 3));
            Ok(Command.Move(0, 1, 2, 2));
            Assert.AreEqual(3, P.Units[0].Column);
            P.Units.Add(new RunUnit { InstanceId = 3, Id = "a", Stars = 2, OnBench = true });
            Ok(Command.Move(0, 1, 3, 3));
            Assert.IsTrue(P.Units[0].OnBench);
            Assert.IsFalse(P.Units[2].OnBench);
        }

        [Test]
        public void CelestialHaloNeedsTwoDistinctCelestials()
        {
            CatalogUnit Entry(string id) =>
                new CatalogUnit(new UnitDefinition(id, id, Race.Human, Element.Celestial, 20, 5, 5, maxMana: 60), 1, 10);
            var engine = new RunEngine(new[] { Entry("a"), Entry("b"), Entry("c"), Entry("d") });
            var state = engine.Create(1, 1);
            void Add(string id, int col, BoardRow row = BoardRow.Back) =>
                state.Players[0].Units.Add(new RunUnit { Id = id, Column = col, Row = row, InstanceId = state.NextUnitId++ });
            CombatSetup Setup() => engine.BuildCombatSetup(state, new[] { Enemy("enemy") });
            Add("a", 0);
            Add("a", 1);
            Assert.IsEmpty(Setup().StartModifiers, "Deux exemplaires de la même unité ne font pas une famille.");
            Add("b", 2);
            Assert.AreEqual(10, Setup().StartModifiers.Single(x => x.Column == 2).Shield);
            Add("c", 0, BoardRow.Front);
            Assert.AreEqual(10, Setup().StartModifiers.Single(x => x.Column == 0 && x.Row == BoardRow.Front).Shield);
            Add("d", 1, BoardRow.Front);
            Assert.AreEqual(20, Setup().StartModifiers.Single(x => x.Column == 0 && x.Row == BoardRow.Front).Shield);
        }

        [Test]
        public void SharedBoardUsesDistinctSynergyTiers()
        {
            CatalogUnit Entry(string id, Element element, Race race = Race.None) =>
                new CatalogUnit(new UnitDefinition(id, id, race, element, 20, 5, 5, maxMana: 60), 1, 10);
            var engine = new RunEngine(new[]
            {
                Entry("a", Element.Earth), Entry("b", Element.Earth, Race.Hobgoblin),
                Entry("c", Element.Earth), Entry("d", Element.Earth),
                Entry("e", Element.Void, Race.Goblin), Entry("f", Element.Void), Entry("g", Element.Void, Race.Goblin),
                Entry("h", Element.Void, Race.Goblin)
            });
            var state = engine.Create(1, 2);
            void Add(string id, int col, BoardRow row = BoardRow.Front) =>
                state.Players[col / RunEngine.ColumnsPerPlayer].Units.Add(new RunUnit { Id = id, Column = col, Row = row, InstanceId = state.NextUnitId++ });
            CombatSetup Setup() => engine.BuildCombatSetup(state, new[] { Enemy("enemy") });
            Add("a", 0);
            Add("a", 1);
            Assert.IsEmpty(Setup().StartModifiers);
            Add("b", 3);
            Add("e", 2);
            Add("f", 4);
            var first = Setup().StartModifiers;
            Assert.AreEqual(8, first.Single(x => x.Column == 0).Shield);
            var goblin = first.Single(x => x.Column == 2);
            Assert.AreEqual(1, goblin.Mana);
            Assert.AreEqual(1, goblin.OnDeath.Effects.Single().Flat);
            Assert.AreEqual(TargetRule.EnemyBackRowFirst, goblin.OffensiveTargeting);
            Assert.AreEqual(3, goblin.OffensiveExtraEffects.Single().Flat);
            Add("c", 5);
            Add("d", 0, BoardRow.Back);
            Add("g", 3, BoardRow.Back);
            var third = Setup().StartModifiers.Single(x => x.Column == 2);
            Assert.AreEqual(1, third.Mana);
            Assert.AreEqual(3, third.OffensiveExtraEffects.Single().Flat);
            Add("h", 6);
            var setup = Setup();
            Assert.AreEqual(18, setup.StartModifiers.Single(x => x.Column == 0).Shield);
            goblin = setup.StartModifiers.Single(x => x.Column == 2);
            Assert.AreEqual(6, goblin.Mana);
            Assert.AreEqual(8, goblin.OnDeath.Effects.Single().Flat);
            Assert.AreEqual(6, goblin.OffensiveExtraEffects.Single().Flat);
            Assert.AreEqual(0, goblin.Attack);
            Assert.AreEqual(CombatOutcome.Victory, CombatSimulator.Run(setup).Outcome);
        }

        [Test]
        public void AuronBroochAndEquippedRelicStackOnce()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("thierry"), 1, 10) }, Unit("auron"));
            foreach (var relic in new[] { Relic.Razolnilas, Relic.ControlSeal, Relic.AbyssalOrb })
            {
                var state = engine.Create(1);
                state.Players[0].RelicPending = true;
                Assert.IsTrue(engine.Apply(state, Command.ChooseRelic(0, 1, relic)).Success);
                Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, "thierry")).Success);
                Assert.IsTrue(engine.Apply(state, Command.Move(0, 1, 2, 1)).Success);
                Assert.IsTrue(engine.Apply(state, Command.EquipRelic(0, 1, 2)).Success);
                var mods = engine.BuildCombatSetup(state, new[] { Enemy("e") }).StartModifiers;
                Assert.AreEqual(20, mods.Single(x => x.Column == 0).Mana);
                var bearer = mods.Single(x => x.Column == 1);
                Assert.AreEqual(relic == Relic.ControlSeal ? 40 : 20, bearer.Mana);
                Assert.AreEqual(relic == Relic.Razolnilas ? 5 : 0, bearer.Attack);
                Assert.AreEqual(relic == Relic.AbyssalOrb ? 20 : 0, bearer.MaxHealth);
                Assert.IsTrue(engine.Apply(state, Command.EquipRelic(0, 1, 0)).Success);
                Assert.AreEqual(1, engine.BuildCombatSetup(state, new[] { Enemy("e") }).StartModifiers.Count);
            }
        }

        [Test]
        public void InvalidCommandsNeverChangeState()
        {
            _state = _engine.Create(42);
            Reject(null);
            Reject(Cmd(None));
            Reject(Cmd(BuyUnit, player: -1));
            Reject(Cmd(BuyUnit, PlayerState.ShopSlots));
            Reject(Cmd(ToggleLock, -1));
            Reject(Cmd(Ready));
            Reject(Cmd(GiveUnit));
            Reject(Cmd(GiveLueurs, amount: 1));
            Reject(Cmd(ChooseRelic));
            Reject(Cmd(MoveUnit, unit: 1));
            Reject(Cmd(SellUnit, unit: 1));
            Ok(Cmd(BuyUnit));
            Reject(Cmd(BuyUnit));
            Reject(Cmd(ToggleLock));
            Ok(Cmd(LevelUpOutpost));
            Assert.AreEqual(0, P.Lueurs);
            Reject(Cmd(LevelUpOutpost));
            Reject(Cmd(Reroll));
            Reject(Cmd(BuyUnit, 1));
        }

        [Test]
        public void BoardCapacityRowsAndBench()
        {
            _state = _engine.Create(2);
            Ok(Cmd(BuyUnit));
            Ok(Cmd(PlaceUnit, unit: 1, col: 4));
            Reject(Cmd(PlaceUnit, unit: 1, col: 5));
            Ok(Cmd(MoveUnit, unit: 1, col: 3));
            Ok(Cmd(MoveUnit, unit: 1, col: 3, row: BoardRow.Back));
            Ok(Cmd(BuyUnit, 1));
            Ok(Cmd(MoveUnit, unit: 2, col: 3, row: BoardRow.Back));
            Assert.IsTrue(P.Units[0].OnBench);
            Ok(Cmd(PlaceUnit, unit: 2, col: 3));
            Ok(Cmd(PlaceUnit, unit: 1, col: 2));
            P.Units.Add(new RunUnit { Id = "a", Stars = 2, OnBench = true, InstanceId = 3 });
            Reject(Cmd(PlaceUnit, unit: 3));
            Reject(Cmd(MoveUnit, unit: 1, bench: true, col: 6));
            Ok(Cmd(MoveUnit, unit: 1, bench: true, col: 5));
            Ok(Cmd(PlaceUnit, unit: 3));
            Assert.AreEqual(2, P.Units.Count(x => !x.OnBench));
        }

        [Test]
        public void FullBenchAllowsImmediateFusionOnly()
        {
            _state = _engine.Create(3);
            Ok(Cmd(BuyUnit));
            for (int i = 1; i < 6; i++)
                P.Units.Add(new RunUnit { InstanceId = 10 + i, Id = "other" + i, Column = i, OnBench = true });
            Reject(Cmd(BuyUnit, 1));
            Ok(Cmd(PlaceUnit, unit: 1));
            Ok(Cmd(BuyUnit, 1));
            Ok(Cmd(BuyUnit, 2));
            Assert.AreEqual(2, P.Units.Single(x => !x.OnBench).Stars);
        }

        [Test]
        public void CascadeKeepsBoardCellAndSaleReturnsNineCopies()
        {
            _state = _engine.Create(17);
            P.Lueurs = 10;
            Ok(Cmd(BuyUnit));
            Ok(Cmd(PlaceUnit, unit: 1, col: 2));
            for (int i = 1; i < 5; i++) Ok(Cmd(BuyUnit, i));
            Ok(Cmd(Reroll));
            for (int i = 0; i < 3; i++) Ok(Cmd(BuyUnit, i));
            var cascade = _engine.Apply(_state, Command.Buy(0, 1, 3, "a"));
            Assert.AreEqual(9, cascade.CreatedInstanceIds.Single());
            CollectionAssert.AreEqual(new[] { 2, 3 }, cascade.Fusions.Select(x => x.Stars));
            Assert.AreEqual(1, cascade.Fusions.Last().InstanceId);
            var unit = P.Units.Single();
            Assert.AreEqual(3, unit.Stars);
            Assert.AreEqual(2, unit.Column);
            Assert.AreEqual(0, _state.Reserve.Single().Remaining);
            var setup = _engine.BuildCombatSetup(_state, new[] { Enemy("b") });
            Assert.AreEqual(80, setup.Placements[0].Definition.MaxHealth);
            Assert.AreEqual(40, setup.Placements[0].Definition.Attack);
            Ok(Cmd(SellUnit, unit: 1));
            Assert.AreEqual(9, _state.Reserve.Single().Remaining);
            Assert.AreEqual(6, P.Lueurs);
        }

        [Test]
        public void RelayResetsOnlyAtNextPreparation()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 20) }, Unit("hero"));
            var state = engine.Create(42, 2);
            var donor = state.Players[0];
            Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, "a")).Success);
            int id = donor.Units.Single(u => !u.Hero).InstanceId;
            Assert.IsTrue(engine.Apply(state, Command.GiveUnit(0, 1, id)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(1, 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Unready(1, 1)).Success);
            Assert.AreEqual(0, donor.OfferedUnitId);
            Assert.IsFalse(engine.Apply(state, Command.GiveUnit(0, 1, id)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(1, 1)).Success);
            var setup = engine.BuildCombatSetup(state, new[] { Enemy("e") });
            Assert.IsTrue(engine.ApplyCombatResult(state, CombatSimulator.Run(setup)).Success);
            Assert.IsTrue(engine.Apply(state, Command.GiveUnit(0, 2, id)).Success);
            Assert.AreEqual(CommandError.Round, engine.Apply(state, Command.ReplyRelay(1, 1, id, true)).Code);
            Assert.IsTrue(engine.Apply(state, Command.ReplyRelay(1, 2, id, true)).Success);
        }

        [Test]
        public void DeclineConsumesOnlyTheDonorsOffer()
        {
            _state = _engine.Create(9, 2);
            Ok(Cmd(BuyUnit));
            Ok(Cmd(BuyUnit, player: 1));
            Ok(Command.GiveUnit(0, 1, 1));
            Reject(Command.ReplyRelay(0, 1, 1, true));
            Reject(Command.ReplyRelay(1, 1, 2, true));
            Ok(Command.ReplyRelay(1, 1, 1, false));
            Reject(Command.GiveUnit(0, 1, 1));
            Reject(Command.ReplyRelay(1, 1, 1, true));
            Assert.AreEqual(1, P.Units.Single().InstanceId);
            Ok(Command.GiveUnit(1, 1, 2));
            Ok(Command.ReplyRelay(0, 1, 2, true));
            Assert.IsEmpty(_state.Players[1].Units);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, P.Units.Select(u => u.InstanceId));
            Assert.IsTrue(_state.Players.All(p => p.Lueurs == 5));
        }

        [Test]
        public void FullBenchRejectsAtomicallyButAllowsFusion()
        {
            _state = _engine.Create(9, 2);
            Ok(Cmd(BuyUnit));
            var ally = _state.Players[1];
            for (int i = 0; i < RunEngine.BenchSize; i++)
                ally.Units.Add(new RunUnit { Id = "b" + i, OnBench = true, Column = i, InstanceId = _state.NextUnitId++ });
            Ok(Command.GiveUnit(0, 1, 1));
            Reject(Command.ReplyRelay(1, 1, 1, true));
            ally.Units[0].Id = ally.Units[1].Id = "a";
            Ok(Command.ReplyRelay(1, 1, 1, true));
            Assert.IsEmpty(P.Units);
            Assert.AreEqual(5, ally.Units.Count);
            Assert.AreEqual(2, ally.Units.Single(u => u.Id == "a").Stars);
        }

        [Test]
        public void RelaySurvivesReloadAndExpiresAfterSale()
        {
            _state = _engine.Create(9, 2);
            _state.Version = 5;
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
            Assert.AreEqual(RunEngine.CurrentVersion, _state.Version);
            Ok(Cmd(BuyUnit));
            Ok(Command.GiveUnit(0, 1, 1));
            _state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(_state));
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
            Assert.AreEqual(1, P.OfferedUnitId);
            Ok(Cmd(SellUnit, unit: 1));
            Assert.AreEqual(0, P.OfferedUnitId);
            Reject(Command.ReplyRelay(1, 1, 1, true));
        }

        [Test]
        public void DuoSharesStockAndTransfersOnlyBenchUnits()
        {
            _state = _engine.Create(9, 2);
            var ally = _state.Players[1];
            Assert.AreEqual(0, _state.Reserve.Single().Remaining);
            Reject(Cmd(GiveLueurs, amount: 0));
            Reject(Cmd(GiveLueurs, amount: 7));
            Ok(Cmd(GiveLueurs, amount: 2));
            Assert.AreEqual(4, P.Lueurs);
            Assert.AreEqual(8, ally.Lueurs);
            Ok(Cmd(BuyUnit));
            Ok(Cmd(BuyUnit, player: 1));
            Ok(Cmd(BuyUnit, 1, player: 1));
            Reject(Cmd(SellUnit, unit: 2));
            Reject(Cmd(PlaceUnit, unit: 1, col: 5));
            Ok(Cmd(PlaceUnit, unit: 1, col: 4));
            Ok(Cmd(PlaceUnit, unit: 1));
            Reject(Cmd(GiveUnit, unit: 1));
            Ok(Cmd(MoveUnit, unit: 1, bench: true));
            Ok(Command.RequestCopy(1, 1, "a"));
            Ok(Command.GiveUnit(0, 1, 1));
            Assert.AreEqual(1, P.Units.Count);
            var transfer = _engine.Apply(_state, Command.ReplyRelay(1, 1, 1, true));
            Assert.IsNull(ally.RequestedCopy);
            Reject(Command.ReplyRelay(1, 1, 1, true));
            Assert.IsTrue(transfer.Success);
            Assert.IsEmpty(transfer.CreatedInstanceIds);
            Assert.AreEqual(2, transfer.Fusions.Single().InstanceId);
            Assert.IsEmpty(P.Units);
            Assert.AreEqual(2, ally.Units.Single().Stars);
            Reject(Cmd(PlaceUnit, unit: 2, player: 1, col: 2));
            Ok(Cmd(PlaceUnit, unit: 2, player: 1, col: 5));
            Ok(Cmd(BuyUnit, 1));
            Ok(Cmd(PlaceUnit, unit: 4));
            Ok(Cmd(Ready));
            Assert.AreEqual(RunPhase.Preparation, _state.Phase);
            Reject(Cmd(Ready));
            Ok(Cmd(Ready, player: 1));
            Assert.AreEqual(RunPhase.Combat, _state.Phase);
            Assert.AreEqual(10, _engine.BuildCombatSetup(_state, new[] { Enemy("b") }).Settings.Columns);
        }

        [Test]
        public void SaleAndLockedRefreshConserveCopies()
        {
            _state = _engine.Create(11);
            Ok(Cmd(BuyUnit));
            Ok(Cmd(SellUnit, unit: 1));
            Assert.AreEqual(6, P.Lueurs);
            for (int i = 1; i <= 3; i++) Ok(Cmd(BuyUnit, i));
            Ok(Cmd(SellUnit, unit: 2));
            Assert.AreEqual(5, P.Lueurs);
            Assert.AreEqual(8, _state.Reserve.Single().Remaining); // 6 offres depuis #104
            Ok(Cmd(ToggleLock, 4));
            Ok(Cmd(Reroll));
            Assert.AreEqual(4, P.Lueurs);
            Assert.IsTrue(P.Locked[4]);
            Assert.AreEqual(4, _state.Reserve.Single().Remaining);
            Ok(Cmd(BuyUnit));
            Ok(Cmd(PlaceUnit, unit: 5));
            Resolve(Enemy("b"));
            Assert.IsFalse(P.Locked[4]);
            Assert.AreEqual("a", P.Offers[4]);
            Assert.AreEqual(3, _state.Reserve.Single().Remaining);
        }

        [Test]
        public void IncomeIncludesPrePaymentSavingsAndCappedBonuses()
        {
            Assert.AreEqual(6, RunEngine.Income(1, 0, 0, 0));
            Assert.AreEqual(6, RunEngine.Income(2, 9, 1, 1));
            Assert.AreEqual(9, RunEngine.Income(3, 10, 2, 2));
            Assert.AreEqual(8, RunEngine.Income(4, 29, -3, 0));
            Assert.AreEqual(13, RunEngine.Income(6, 30, -4, 3));
            Assert.AreEqual(15, RunEngine.Income(8, 99, 5, 9));
        }

        private static RunEnemy Enemy(string id, int col = 0, int hp = 1, int attack = 1, int speed = 1,
            int weight = 1, bool loot = true) =>
            new RunEnemy(new UnitPlacement(Unit(id, hp, attack, speed), CombatSide.Enemy, BoardRow.Front, col), weight, loot);

        private void Start(int round)
        {
            _state = _engine.Create(23);
            _state.Round = round;
            Ok(Cmd(BuyUnit));
            Ok(Cmd(PlaceUnit, unit: 1));
        }

        private void Resolve(params RunEnemy[] enemies)
        {
            Ok(Cmd(Ready));
            Reject(Cmd(Reroll));
            var result = CombatSimulator.Run(_engine.BuildCombatSetup(_state, enemies));
            Assert.IsTrue(_engine.ApplyCombatResult(_state, result).Success);
            Assert.IsFalse(_engine.ApplyCombatResult(_state, result).Success);
        }

        [Test]
        public void StreakLootInterestAndUpgradeDiscount()
        {
            Start(1);
            P.Lueurs = 10;
            Resolve(Enemy("a"), Enemy("b", 1), Enemy("c", 2), Enemy("sans-butin", 3, loot: false));
            Assert.AreEqual(17, P.Lueurs);
            Assert.AreEqual(4, P.UpgradeCost);
            Ok(Cmd(LevelUpOutpost));
            Resolve(Enemy("a"));
            Assert.AreEqual(7, P.UpgradeCost);
            Assert.AreEqual(20, P.Lueurs);
            Assert.AreEqual(2, _state.Streak);
            Resolve(Enemy("b", 0, 100, 100, 10));
            Assert.AreEqual(-1, _state.Streak);
            Assert.AreEqual(17, _state.Veil);
            Assert.AreEqual(6, P.UpgradeCost);
            P.Lueurs = 24;
            for (int i = 0; i < 3; i++) Ok(Cmd(LevelUpOutpost));
            Assert.AreEqual(0, P.Lueurs);
            Reject(Cmd(LevelUpOutpost));
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void EliteScoreRequiresVictoryAndIgnoresDuplicateResult(bool win, int expected)
        {
            Start(6);
            Resolve(win ? Enemy("elite") : Enemy("elite", 0, 100, 100, 10));
            Assert.AreEqual(expected, _state.EliteWins);
        }

        [Test]
        public void EliteRewardThenGuardianRetryAndWin()
        {
            Start(6);
            Resolve(Enemy("elite", weight: 3));
            Assert.AreEqual(15, P.Lueurs);
            Reject(Cmd(Ready));
            Reject(Cmd(ChooseRelic, 3));
            Ok(Cmd(ChooseRelic, 2));
            Assert.AreEqual(Relic.AbyssalOrb, P.Relics.Single());
            Resolve(Enemy("boss", 0, 100, 100, 10, 0), Enemy("pion", 1));
            Assert.AreEqual(13, _state.Veil);
            Assert.AreEqual(8, _state.Round);
            Resolve(Enemy("boss", weight: 0));
            Assert.AreEqual(RunPhase.Won, _state.Phase);
            Reject(Cmd(BuyUnit));
        }

        [Test]
        public void LegacyCheckpointStartsHistoryAtResumeAndRejectsFutureRounds()
        {
            Start(2);
            string legacy = JsonUtility.ToJson(_state).Replace("\"History\"", "\"PreviousHistory\"");
            _state = JsonUtility.FromJson<RunState>(legacy);
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
            Resolve(Enemy("a"));
            var entry = _state.History.Rounds.Single();
            Assert.AreEqual(2, entry.Round);
            entry.Round = _state.Round + 1;
            Assert.AreEqual(CommandError.InvalidState, _engine.ValidateLoad(_state).Code);
        }

        [Test]
        public void HistorySurvivesCheckpointWithoutCountingReplayTwice()
        {
            Start(1);
            Resolve(Enemy("a"), Enemy("b", 1));
            Assert.AreEqual(2, _state.History.Mvp.Damage);
            Assert.AreEqual(1, _state.History.ReversalRound);
            Assert.AreEqual(2, _state.History.Enemies);
            var original = _state;
            Ok(Cmd(Ready));
            var wave = new[] { Enemy("c", hp: 4) };
            var setup = _engine.BuildCombatSetup(original, wave);
            var resumed = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(original));
            Assert.IsTrue(_engine.ValidateLoad(resumed).Success);
            Assert.AreEqual(1, resumed.History.Rounds.Count);
            var result = CombatSimulator.Run(setup);
            Assert.IsTrue(_engine.ApplyCombatResult(original, result).Success);
            Assert.IsTrue(_engine.ApplyCombatResult(resumed, CombatSimulator.Run(_engine.BuildCombatSetup(resumed, wave))).Success);
            Assert.AreEqual(JsonUtility.ToJson(original.History), JsonUtility.ToJson(resumed.History));
            Assert.AreEqual(6, resumed.History.Mvp.Damage);
            Assert.AreEqual(2, resumed.History.Rounds.Count);
            Assert.AreEqual(20, resumed.History.Rounds.Last().Veil);
        }

        [Test]
        public void HistoryCountsAlliedCombinationsInVictories()
        {
            var spell = new SkillDefinition("Feu", SkillTrigger.ManaFull, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100) });
            var hero = new UnitDefinition("mage", "Mage", Race.None, Element.Flame, 100, 25, 8,
                maxMana: 50, startingMana: 50, ultimate: spell);
            var ally = new UnitDefinition("a", "A", Race.None, Element.Poison, 100, 1, 2);
            var engine = new RunEngine(new[] { new CatalogUnit(ally, 1, 10) }, hero);
            var state = engine.Create(42);
            state.Players[0].Units.Add(new RunUnit { Id = "a", InstanceId = state.NextUnitId++, Column = 1 });
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
            var result = CombatSimulator.Run(engine.BuildCombatSetup(state, new[] { Enemy("mur", hp: 20) }));
            Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
            Assert.AreEqual(UltimateCombo.Brasier, state.History.Best.Kind);
            Assert.AreEqual(1, state.History.Best.Wins);
            Assert.AreEqual(1, state.History.Best.Uses);
        }

        [Test]
        public void HistoryRanksCostsAndIncludesTerminalLoss()
        {
            Start(1);
            Resolve(Enemy("a"));
            Resolve(Enemy("b"));
            Resolve(Enemy("elite", hp: 100, attack: 100, speed: 10, weight: 3));
            _state.Veil = 1;
            Resolve(Enemy("boss", hp: 100, attack: 100, speed: 10));
            CollectionAssert.AreEqual(new[] { 3, 4, 1 }, _state.History.Hardest.Select(r => r.Round));
            Assert.AreEqual(0, _state.History.Rounds.Last().Veil);
            Assert.AreEqual(4, _state.History.Rounds.Count);
        }

        [Test]
        public void WeightedDefeatAndVeilCaps()
        {
            Start(6);
            Resolve(Enemy("elite", 0, 100, 100, 10, 3), Enemy("soldat", 1, 77, weight: 2));
            Assert.AreEqual(11, _state.Veil);
            Assert.AreEqual(8, RunEngine.VeilLoss(5, 9, false));
            Assert.AreEqual(10, RunEngine.VeilLoss(6, 9, false));
            Assert.AreEqual(5, RunEngine.VeilLoss(7, 9, true));
            Assert.AreEqual(1, RunEngine.VeilLoss(1, 1, true));
            _state.Veil = 2;
            Resolve(Enemy("boss", 0, 100, 100, 10, 0));
            Assert.AreEqual(0, _state.Veil);
            Assert.AreEqual(RunPhase.Lost, _state.Phase);
        }

        [Test]
        public void GuardianWeightsSurviveReloadAndIgnoreServantHealth()
        {
            Start(7);
            Ok(Command.Ready(0, 7));
            var setup = _engine.BuildCombatSetup(_state, new[]
            {
                Enemy("same", 2, 60, 100, 10, weight: 1),
                Enemy("same", 0, 100, 100, 10, weight: 0),
                Enemy("same", 1, 120, 100, 10, weight: 1)
            });
            var saved = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(_state));
            Assert.IsTrue(_engine.ValidateLoad(saved).Success);
            Assert.IsTrue(_engine.ApplyCombatResult(saved, CombatSimulator.Run(setup)).Success);
            Assert.AreEqual(12, saved.Veil);
        }

        [Test]
        public void TimeLimitHalvesLoss()
        {
            Start(1);
            Ok(Cmd(Ready));
            var placements = _engine.BuildCombatSetup(_state, new[] { Enemy("a") }).Placements;
            var result = CombatSimulator.Run(new CombatSetup(placements, 1UL, new CombatSettings(timeLimit: 1)));
            Assert.IsTrue(_engine.ApplyCombatResult(_state, result).Success);
            Assert.AreEqual(19, _state.Veil);
        }

        [Test]
        public void RarityThresholdsAndPricesAcrossAllRanks()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("1"), 1, 10),
                new CatalogUnit(Unit("2"), 2, 8), new CatalogUnit(Unit("3"), 3, 6) });
            int[] first = { 75, 60, 45, 30, 20 };
            int[] second = { 100, 95, 85, 75, 65 };
            for (ulong seed = 0; seed < 40; seed++)
            {
                var state = engine.Create(seed);
                var player = state.Players[0];
                player.Lueurs = 100;
                var rng = new Pcg32(seed, 0).Fork("shop/p0/round-1");
                for (int i = 0; i < 5; i++)
                {
                    if (i > 0)
                    {
                        Assert.IsTrue(engine.Apply(state, Cmd(LevelUpOutpost)).Success);
                        Assert.IsTrue(engine.Apply(state, Cmd(Reroll)).Success);
                    }
                    int[] stock = { 0, 10, 8, 6 };
                    foreach (string offer in player.Offers)
                    {
                        int roll = rng.NextInt(100);
                        int cost = roll < first[i] ? 1 : roll < second[i] ? 2 : 3;
                        rng.NextInt(stock[cost]--);
                        Assert.AreEqual(cost.ToString(), offer);
                    }
                    int before = player.Lueurs;
                    int price = int.Parse(player.Offers[0]);
                    Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, player.Offers[0])).Success);
                    Assert.AreEqual(before - price, player.Lueurs);
                    Assert.IsTrue(engine.Apply(state, Cmd(SellUnit, unit: i + 1)).Success);
                    Assert.AreEqual(before - (price == 1 ? 0 : 1), player.Lueurs);
                }
            }
        }

        [Test]
        public void ExhaustionNeverDuplicatesReservedCopies()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("only"), 1, 2) });
            var state = engine.Create(123, 2);
            Assert.AreEqual(2, state.Players[0].Offers.Count(x => x == "only"));
            Assert.IsTrue(state.Players[1].Offers.All(string.IsNullOrEmpty));
            Assert.IsFalse(engine.Apply(state, Cmd(BuyUnit, player: 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.Buy(0, 1, 0, "only")).Success);
            Assert.IsTrue(engine.Apply(state, Cmd(SellUnit, unit: 1)).Success);
            Assert.IsTrue(engine.Apply(state, Cmd(Reroll, player: 1)).Success);
            Assert.AreEqual(1, state.Players[1].Offers.Count(x => x == "only"));
        }

        [Test]
        public void SkillsScaleFlatAmountsButKeepAttackPercentAndArmor()
        {
            var skill = new SkillDefinition("Test", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(120, 4), SkillEffect.Stun(20), SkillEffect.Summon(Unit("spawn")) });
            var original = new UnitDefinition("x", "x", Race.None, Element.None, 10, 6, 4, 3, offensive: skill);
            var scaled = RunEngine.AtStars(original, 3);
            Assert.AreEqual(3, scaled.Armor);
            Assert.AreEqual(120, scaled.Offensive.Effects[0].Percent);
            Assert.AreEqual(16, scaled.Offensive.Effects[0].Flat);
            Assert.AreEqual(40, scaled.Offensive.Effects[1].Flat);
            Assert.AreEqual(80, scaled.Offensive.Effects[2].SummonUnit.MaxHealth);
            Assert.AreEqual(4, original.Offensive.Effects[0].Flat);
        }

        [Test]
        public void ReplayAndSavePreserveRandomStreamAndCatalogOrderIndependence()
        {
            var catalog = new[] { new CatalogUnit(Unit("a"), 1, 10), new CatalogUnit(Unit("b"), 2, 8),
                new CatalogUnit(Unit("c"), 1, 10), new CatalogUnit(Unit("d"), 3, 6) };
            string Replay(bool reload, bool reverse)
            {
                var engine = new RunEngine(reverse ? catalog.Reverse() : catalog);
                var state = engine.Create(ulong.MaxValue);
                var commands = new[] { Cmd(ToggleLock), Cmd(Reroll), Cmd(BuyUnit, 1), Cmd(PlaceUnit, unit: 1),
                    Cmd(Reroll), Cmd(Reroll), Cmd(Ready) };
                string locked = state.Players[0].Offers[0];
                for (int i = 0; i < commands.Length; i++)
                {
                    if (reload && i == 4) state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
                    if (commands[i].Kind == BuyUnit) commands[i].ExpectedUnitId = state.Players[0].Offers[1];
                    Assert.IsTrue(engine.ValidateLoad(state).Success);
                    var command = JsonUtility.FromJson<Command>(JsonUtility.ToJson(commands[i]));
                    Assert.IsTrue(engine.Apply(state, command).Success);
                    Assert.AreEqual(locked, state.Players[0].Offers[0]);
                }
                string before = JsonUtility.ToJson(state);
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, new[] { Enemy("b") }));
                Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
                return before + JsonUtility.ToJson(state);
            }
            string expected = Replay(false, false);
            Assert.AreEqual(expected, Replay(false, false));
            Assert.AreEqual(expected, Replay(true, true));
        }
    }
}
