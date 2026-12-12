using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using static RogueLikeGame.Gameplay.Run.CommandKind;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Run
{
    public sealed class RunTests
    {
        private static UnitDefinition Unit(string id, int health = 20, int attack = 10, int speed = 5) =>
            new UnitDefinition(id, id, Race.None, Element.None, health, attack, speed);

        private readonly RunEngine _engine = new RunEngine(new[] { new CatalogUnit(Unit("a"), 1, 10) });
        private RunState _state;
        private PlayerState P => _state.Players[0];

        private static Command Cmd(CommandKind kind, int slot = 0, int unit = 0, int col = 0,
            int player = 0, int amount = 0, bool bench = false, BoardRow row = BoardRow.Front) =>
            new Command { Kind = kind, PlayerId = player, Slot = slot, UnitId = unit,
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
        public void InvalidCommandsNeverChangeState()
        {
            _state = _engine.Create(42);
            Reject(null);
            Reject(Cmd(None));
            Reject(Cmd(BuyUnit, player: -1));
            Reject(Cmd(BuyUnit, 5));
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
            Ok(Cmd(PlaceUnit, unit: 1, col: 3));
            Reject(Cmd(PlaceUnit, unit: 1, col: 4));
            Ok(Cmd(MoveUnit, unit: 1, col: 3, row: BoardRow.Back));
            Ok(Cmd(BuyUnit, 1));
            Reject(Cmd(MoveUnit, unit: 2, col: 3, row: BoardRow.Back));
            Ok(Cmd(PlaceUnit, unit: 2, col: 3));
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
            for (int i = 0; i < 4; i++) Ok(Cmd(BuyUnit, i));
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
            Reject(Cmd(PlaceUnit, unit: 1, col: 3));
            Ok(Cmd(PlaceUnit, unit: 1));
            Reject(Cmd(GiveUnit, unit: 1));
            Ok(Cmd(MoveUnit, unit: 1, bench: true));
            Ok(Cmd(GiveUnit, unit: 1));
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
            Assert.AreEqual(6, _engine.BuildCombatSetup(_state, new[] { Enemy("b") }).Settings.Columns);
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
            Assert.AreEqual(9, _state.Reserve.Single().Remaining);
            Ok(Cmd(ToggleLock, 4));
            Ok(Cmd(Reroll));
            Assert.AreEqual(4, P.Lueurs);
            Assert.IsTrue(P.Locked[4]);
            Assert.AreEqual(5, _state.Reserve.Single().Remaining);
            Ok(Cmd(BuyUnit));
            Ok(Cmd(PlaceUnit, unit: 5));
            Resolve(Enemy("b"));
            Assert.IsFalse(P.Locked[4]);
            Assert.AreEqual("a", P.Offers[4]);
            Assert.AreEqual(4, _state.Reserve.Single().Remaining);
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

        private static UnitPlacement Enemy(string id, int col = 0, int hp = 1, int attack = 1, int speed = 1) =>
            new UnitPlacement(Unit(id, hp, attack, speed), CombatSide.Enemy, BoardRow.Front, col);

        private void Start(int round)
        {
            _state = _engine.Create(23);
            _state.Round = round;
            Ok(Cmd(BuyUnit));
            Ok(Cmd(PlaceUnit, unit: 1));
        }

        private void Resolve(params UnitPlacement[] enemies)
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
            Resolve(Enemy("a"), Enemy("b", 1), Enemy("c", 2), Enemy("petit-slime", 3));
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

        [Test]
        public void EliteRewardThenGuardianRetryAndWin()
        {
            Start(6);
            Resolve(Enemy("ysold"));
            Assert.AreEqual(15, P.Lueurs);
            Reject(Cmd(Ready));
            Reject(Cmd(ChooseRelic, 3));
            Ok(Cmd(ChooseRelic, 2));
            Assert.AreEqual(Relic.AbyssalOrb, P.Relics.Single());
            Resolve(Enemy("varimas", 0, 100, 100, 10), Enemy("pion", 1));
            Assert.AreEqual(13, _state.Veil);
            Assert.AreEqual(8, _state.Round);
            Resolve(Enemy("varimas"));
            Assert.AreEqual(RunPhase.Won, _state.Phase);
            Reject(Cmd(BuyUnit));
        }

        [Test]
        public void WeightedDefeatAndVeilCaps()
        {
            Start(6);
            Resolve(Enemy("ysold", 0, 100, 100, 10), Enemy("guerrier", 1, 60));
            Assert.AreEqual(11, _state.Veil);
            Assert.AreEqual(8, RunEngine.VeilLoss(5, 9, false));
            Assert.AreEqual(10, RunEngine.VeilLoss(6, 9, false));
            Assert.AreEqual(5, RunEngine.VeilLoss(7, 9, true));
            Assert.AreEqual(1, RunEngine.VeilLoss(1, 1, true));
            _state.Veil = 2;
            Resolve(Enemy("varimas", 0, 100, 100, 10));
            Assert.AreEqual(0, _state.Veil);
            Assert.AreEqual(RunPhase.Lost, _state.Phase);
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
                var rng = new Pcg32(seed, 0).Fork("shop/round-1");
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
                    Assert.IsTrue(engine.Apply(state, Cmd(BuyUnit)).Success);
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
            Assert.IsTrue(engine.Apply(state, Cmd(BuyUnit)).Success);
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
