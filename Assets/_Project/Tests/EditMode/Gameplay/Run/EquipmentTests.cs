using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    public sealed class EquipmentTests
    {
        private RunEngine _engine;
        private RunState _state;
        private PlayerState Owner => _state.Players[0];
        private RunUnit Hero => Owner.Units[0];
        private static UnitDefinition Unit(string id, int speed = 5, SkillDefinition offensive = null,
            SkillDefinition ultimate = null) =>
            new UnitDefinition(id, id, Race.None, Element.None, 500, 5, speed, maxMana: 50,
                offensive: offensive, ultimate: ultimate, manaPerAttack: 10, manaPerHitTaken: 0, range: 12);

        private static RunEnemy[] Wave(UnitDefinition enemy = null) => new[]
        {
            new RunEnemy(new UnitPlacement(enemy ?? Unit("enemy"), CombatSide.Enemy, BoardRow.Front, 0), 1)
        };

        [SetUp]
        public void Start() => Reset();

        private void Reset(int players = 1, int speed = 5, SkillDefinition ultimate = null)
        {
            var awakening = new AwakeningDefinition("a", "a", "", SkillSlot.Offensive, startingMana: 20);
            _engine = new RunEngine(new[] { new CatalogUnit(Unit("thierry"), 1, 30,
                new[] { awakening, awakening }) }, Unit("hero", speed, ultimate: ultimate));
            _state = _engine.Create(42, players);
        }

        private int Add(string id)
        {
            var item = new ItemInstance { Id = id, InstanceId = _state.NextItemId++ };
            Owner.Chest.Add(item);
            if (item.Definition.Rarity == ItemRarity.Relic) _state.ClaimedRelics.Add(id);
            return item.InstanceId;
        }

        private void Ok(Command c)
        {
            var result = _engine.Apply(_state, c);
            Assert.IsTrue(result.Success, result.Error);
        }

        private void Reject(Command c, CommandError reason) => Assert.AreEqual(reason, _engine.Apply(_state, c).Code);
        private void Equip(string id) => Ok(Command.EquipItem(0, 1, Add(id), Hero.InstanceId));
        private CombatResult Fight() => CombatSimulator.Run(_engine.BuildCombatSetup(_state, Wave()));
        private long[] Turns() => _engine.ForecastTurnOrder(_state, Wave(), 20)
            .Where(x => x.placement.Side == CombatSide.Player).Take(3).Select(x => x.time).ToArray();

        [Test]
        public void EverySourceIsReversibleAndForecastIsPure()
        {
            foreach (var def in ManorItems.All)
            {
                Reset();
                var before = Fight().Fingerprint;
                int id = Add(def.Id);
                var equip = Command.EquipItem(0, 1, id, Hero.InstanceId);
                var preview = _engine.ForecastTurnOrder(_state, Wave(), 16, equip);
                Assert.IsEmpty(Hero.Items);
                Assert.AreEqual(id, Owner.Chest.Single().InstanceId);
                Ok(equip);
                var actual = Fight().Events.Where(e => e.Type == CombatEventType.TurnStarted).Take(16);
                CollectionAssert.AreEqual(actual.Select(e => (e.Actor, e.Time)), preview.Select(t => (t.actor, t.time)));
                Ok(Command.UnequipItem(0, 1, id));
                Assert.AreEqual(before, Fight().Fingerprint, def.Id);
            }
        }

        [Test]
        public void TypedReplacementMoveAndFullChest()
        {
            int id = Add("eperon");
            Reject(Command.EquipItem(0, 1, id, 1, ItemSlot.Adornment), CommandError.ItemSlot);
            Ok(Command.EquipItem(0, 1, id, 1));
            Equip("cotte");
            for (int i = 0; i < 6; i++) Add("lame");
            Reject(Command.UnequipItem(0, 1, id), CommandError.ChestFull);
            Ok(Command.EquipItem(0, 1, Owner.Chest[0].InstanceId, 1));
            Assert.AreEqual(2, Hero.Items.Count);
            Assert.AreEqual(id, Owner.Chest.Last().InstanceId);
            Ok(Command.Buy(0, 1, 0, "thierry"));
            int blade = Hero.Equipped(ItemSlot.Weapon).InstanceId;
            Ok(Command.MoveItem(0, 1, blade, 2));
            Reject(Command.Sell(0, 1, 2), CommandError.ChestFull);
            Ok(Command.DiscardItem(0, 1, id));
            Ok(Command.Sell(0, 1, 2));
            Assert.AreEqual(blade, Owner.Chest.Last().InstanceId);
        }

        [Test]
        public void CoopLocksAndRelay()
        {
            Reset(2);
            var ally = _state.Players[1];
            int id = Add("cotte");
            Ok(Command.Ready(1, 1));
            Reject(Command.GiveItem(0, 1, id), CommandError.Ally);
            Ok(Command.Unready(1, 1));
            Ok(Command.GiveItem(0, 1, id));
            Assert.AreEqual(id, ally.Chest.Single().InstanceId);
            Ok(Command.Buy(0, 1, 0, "thierry"));
            Ok(Command.EquipItem(0, 1, Add("pion_duc"), 3));
            Ok(Command.GiveUnit(0, 1, 3));
            Ok(Command.ReplyRelay(1, 1, 3, true));
            Assert.AreEqual("pion_duc", ally.Units.Last().Items.Single().Id);
            Ok(Command.Ready(0, 1));
            Reject(Command.GiveItem(1, 1, id), CommandError.Ally);
            Reject(Command.DiscardItem(0, 1, id), CommandError.AlreadyReady);
            Ok(Command.Ready(1, 1));
            Reject(Command.DiscardItem(1, 1, id), CommandError.Phase);
        }

        [Test]
        public void FusionKeepsSurvivorReturnsOverflowAndRejectsAtomically()
        {
            Ok(Command.Buy(0, 1, 0, "thierry"));
            Ok(Command.Buy(0, 1, 1, "thierry"));
            Ok(Command.EquipItem(0, 1, Add("encensoir"), 2));
            int overflow = Add("lame");
            Ok(Command.EquipItem(0, 1, overflow, 3));
            Ok(Command.EquipItem(0, 1, Add("cotte"), 3));
            for (int i = 0; i < 6; i++) Add("mantille");
            var buy = Command.Buy(0, 1, 2, "thierry");
            Reject(buy, CommandError.ChestFull);
            Assert.AreEqual(3, Owner.Units.Count);
            Ok(Command.DiscardItem(0, 1, Owner.Chest[0].InstanceId));
            Ok(buy);
            Assert.AreEqual(overflow, Owner.Chest.Last().InstanceId);
            var survivor = Owner.Units.Last();
            Assert.AreEqual("encensoir", survivor.Equipped(ItemSlot.Weapon).Id);
            Assert.AreEqual("cotte", survivor.Equipped(ItemSlot.Adornment).Id);
            Reject(Command.ChooseAwakening(0, 1, 2, 0), CommandError.Awakening);
            Ok(Command.Move(0, 1, 2, 1));
            var setup = _engine.BuildCombatSetup(_state, Wave());
            var mod = setup.StartModifiers.Single();
            Assert.AreEqual(25, mod.MaxHealth);
            Assert.AreEqual(2, mod.Sources.Count);
            Assert.AreEqual(30, CombatSimulator.Run(setup).Events.Single(e =>
                e.Type == CombatEventType.ManaChanged && e.Time == 0).After);
        }

        [Test]
        public void TempoAndStunUseIntegerBounds()
        {
            Reset(speed: 6);
            Equip("sablier");
            CollectionAssert.AreEqual(new long[] { 10, 30, 50 }, Turns());
            Equip("eperon");
            CollectionAssert.AreEqual(new long[] { 20, 37, 54 }, Turns());
            Reset(speed: 12);
            Equip("eperon");
            Assert.AreEqual(18, Turns()[1]);
            Equip("mantille");
            var stun = new SkillDefinition("stun", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Stun(9) });
            var result = CombatSimulator.Run(_engine.BuildCombatSetup(_state, Wave(Unit("e", 5, stun))));
            Assert.AreEqual(4, result.Events.First(e => e.Type == CombatEventType.Stunned).Value);
        }

        [Test]
        public void NormalUltimateAndOffensiveMana()
        {
            Reset(ultimate: new SkillDefinition("u", SkillTrigger.ManaFull, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100) }));
            Equip("lame");
            Equip("cadran");
            var events = Fight().Events;
            var ultimate = events.First(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate);
            Assert.AreEqual(120, ultimate.Time);
            Assert.AreEqual(144, events.First(e => e.Type == CombatEventType.TurnStarted &&
                e.Actor == ultimate.Actor && e.Time > ultimate.Time).Time);
        }

        [Test]
        public void TiePriorityAndDukeAdvance()
        {
            Ok(Command.Buy(0, 1, 0, "thierry"));
            Ok(Command.Move(0, 1, 2, 1));
            Ok(Command.EquipItem(0, 1, Add("sceau"), 2));
            var turns = _engine.ForecastTurnOrder(_state, Wave(), 3);
            Assert.AreEqual("thierry", turns[1].placement.Definition.Id);
            Ok(Command.EquipItem(0, 1, Add("pion_duc"), 2));
            Assert.AreEqual(20, Turns()[0]);
        }

        [Test]
        public void LootIsSeededSeparatedAndUniqueEvenAfterDiscard()
        {
            Reset(2);
            string Plan() => string.Join("/", Enumerable.Range(1, 7).Select(round =>
            {
                _state.Round = round;
                var a = _engine.PreviewLoot(_state, 0);
                var b = _engine.PreviewLoot(_state, 1);
                Assert.IsEmpty(a.Intersect(b));
                return string.Join(",", a.Select(x => x.Id));
            }));
            var first = Plan();
            Assert.AreEqual(first, Plan());
            Assert.AreEqual(3, first.Split('/').Count(x => x.Length != 0));
            _state.Round = 6;
            Ok(Command.Ready(0, 6));
            Ok(Command.Ready(1, 6));
            var setup = _engine.BuildCombatSetup(_state, Wave(new UnitDefinition("e","e",Race.None,Element.None,1,1,3)));
            Assert.IsTrue(_engine.ApplyCombatResult(_state, CombatSimulator.Run(setup)).Success);
            Assert.AreEqual(3, Owner.Loot.Count);
            Ok(Command.ChooseLoot(0, 7, 0));
            var item = Owner.Chest.Single();
            Ok(Command.DiscardItem(0, 7, item.InstanceId));
            Assert.IsFalse(_engine.PreviewLoot(_state, 0).Any(x => x.Id == item.Id));
            Reject(Command.ChooseLoot(0, 7, 0), CommandError.Offer);
        }

        [Test]
        public void ForecastOfLegacyRelicDoesNotChangeInventoryOrBearer()
        {
            Owner.RelicPending = true;
            Ok(Command.ChooseRelic(0, 1, Relic.ControlSeal));
            Ok(Command.EquipRelic(0, 1, 1));
            int id = Hero.Items.Single().InstanceId;
            Assert.IsNotEmpty(_engine.ForecastTurnOrder(_state, Wave(), 3, Command.UnequipItem(0, 1, id)));
            Assert.AreEqual(1, Owner.RelicBearerId);
            Assert.AreEqual(Relic.ControlSeal, Owner.Relics.Single());
            Assert.AreEqual(id, Hero.Items.Single().InstanceId);
            Assert.IsEmpty(Owner.Chest);
            Ok(Command.EquipRelic(0, 1, 0));
            Assert.AreEqual(id, Owner.Chest.Single().InstanceId);
        }

        [Test]
        public void CommonOfferCanBeChosenOrCollectedOnReady()
        {
            foreach (bool auto in new[] { true, false })
            {
                Reset();
                while (_engine.PreviewLoot(_state, 0).Count == 0) _state.Round++;
                Assert.That(_state.Round, Is.InRange(2, 4));
                var preview = _engine.PreviewLoot(_state, 0);
                Ok(Command.Ready(0, _state.Round));
                var setup = _engine.BuildCombatSetup(_state,
                    Wave(new UnitDefinition("e", "e", Race.None, Element.None, 1, 1, 3)));
                Assert.IsTrue(_engine.ApplyCombatResult(_state, CombatSimulator.Run(setup)).Success);
                CollectionAssert.AreEqual(preview.Select(x => x.Id), Owner.Loot);
                if (!auto) Ok(Command.ChooseLoot(0, _state.Round, 2));
                Ok(Command.Ready(0, _state.Round));
                Assert.AreEqual(preview[auto ? 0 : 2].Id, Owner.Chest.Single().Id);
                Assert.IsEmpty(Owner.Loot);
            }
        }

        [Test]
        public void GuardianAwardsDukeAndTieBeatsEarlierColumn()
        {
            _state.Round = 7;
            Ok(Command.Ready(0, 7));
            var setup = _engine.BuildCombatSetup(_state,
                Wave(new UnitDefinition("e", "e", Race.None, Element.None, 1, 1, 3)));
            Assert.IsTrue(_engine.ApplyCombatResult(_state, CombatSimulator.Run(setup)).Success);
            Assert.AreEqual("pion_duc", Owner.Chest.Single().Id);
            Reset(speed: 6);
            Ok(Command.Buy(0, 1, 0, "thierry"));
            Ok(Command.Move(0, 1, 2, 1));
            Ok(Command.EquipItem(0, 1, Add("pion_duc"), 2));
            var first = _engine.ForecastTurnOrder(_state, Wave(Unit("e", 6)), 1).Single();
            Assert.AreEqual("thierry", first.placement.Definition.Id);
        }

        [Test]
        public void FullChestBlocksGiftAndClaimWithoutLosingOffer()
        {
            Reset(2);
            for (int i = 0; i < 6; i++) Add("lame");
            Owner.Loot.AddRange(new[] { "cotte", "mantille", "eperon" });
            Reject(Command.ChooseLoot(0, 1, 2), CommandError.ChestFull);
            Assert.AreEqual(3, Owner.Loot.Count);
            var other = _state.Players[1];
            other.Chest.Add(new ItemInstance { Id = "lame", InstanceId = _state.NextItemId++ });
            Reject(Command.GiveItem(1, 1, other.Chest.Single().InstanceId), CommandError.ChestFull);
            Assert.AreEqual(1, other.Chest.Count);
            Ok(Command.DiscardItem(0, 1, Owner.Chest[0].InstanceId));
            Ok(Command.ChooseLoot(0, 1, 2));
            Assert.AreEqual("eperon", Owner.Chest.Last().Id);
        }

        [TestCase(3)]
        [TestCase(7)]
        public void FullChestAllowsReadyWithoutReplacingStoredItems(int round)
        {
            _state.Round = round;
            for (int i = 0; i < RunEngine.ChestSize; i++) Add("lame");
            var stored = Owner.Chest.ToArray();
            Owner.Loot.AddRange(new[] { "cotte", "mantille", "eperon" });
            Ok(Command.Ready(0, round));
            Assert.AreEqual(RunPhase.Combat, _state.Phase);
            Assert.AreEqual(3, Owner.Loot.Count);
            var setup = _engine.BuildCombatSetup(_state,
                Wave(new UnitDefinition("mob", "mob", Race.None, Element.None, 1, 0, 1)));
            Assert.IsTrue(_engine.ApplyCombatResult(_state, CombatSimulator.Run(setup)).Success);
            CollectionAssert.AreEqual(stored, Owner.Chest);
            if (round == _engine.FinalRound)
            {
                Assert.AreEqual(RunPhase.Won, _state.Phase);
                Assert.Contains("pion_duc", Owner.Loot);
            }
        }

        [Test]
        public void OrbTriggersOnceAndAuronBroochCanBeRemoved()
        {
            Equip("orbe");
            var result = CombatSimulator.Run(_engine.BuildCombatSetup(_state, Wave(
                new UnitDefinition("e", "e", Race.None, Element.None, 500, 140, 6, range: 12))));
            Assert.AreEqual(1, result.Events.Count(e => e.Type == CombatEventType.ManaChanged &&
                e.Time % 24 != 0 && e.Amount == 10));
            _engine = new RunEngine(new[] { new CatalogUnit(Unit("x"), 1, 20) }, Unit("auron"));
            _state = _engine.Create(42);
            Assert.AreEqual("broche", Hero.Items.Single().Id);
            Equip("lame");
            Assert.AreEqual(20, _engine.BuildCombatSetup(_state, Wave()).StartModifiers.Single().Mana);
            Ok(Command.UnequipItem(0, 1, Hero.Equipped(ItemSlot.Adornment).InstanceId));
            Ok(Command.UnequipItem(0, 1, Hero.Equipped(ItemSlot.Weapon).InstanceId));
            Assert.IsEmpty(_engine.BuildCombatSetup(_state, Wave()).StartModifiers);
        }

        [Test]
        public void CoopCommandReplayPreservesIdsAndCombat()
        {
            var commands = new[]
            {
                Command.ChooseLoot(0, 7, 0), Command.ChooseLoot(1, 7, 0),
                Command.GiveItem(0, 7, 1), Command.EquipItem(1, 7, 1, 2),
                Command.Ready(1, 7), Command.Ready(0, 7)
            };
            ulong Replay()
            {
                Reset(2);
                _state.Round = 6;
                Ok(Command.Ready(0, 6));
                Ok(Command.Ready(1, 6));
                var setup = _engine.BuildCombatSetup(_state,
                    Wave(new UnitDefinition("e", "e", Race.None, Element.None, 1, 1, 3)));
                Assert.IsTrue(_engine.ApplyCombatResult(_state, CombatSimulator.Run(setup)).Success);
                foreach (var command in commands) Ok(command);
                Assert.IsTrue(_engine.ValidateLoad(_state).Success);
                Assert.AreEqual(1, _state.Players[1].Units.Single().Items.Single().InstanceId);
                return Fight().Fingerprint;
            }
            Assert.AreEqual(Replay(), Replay());
        }

        [Test]
        public void LegacyCoopCollisionKeepsBothBearersAndSlots()
        {
            Reset(2);
            _state.Version = 2;
            foreach (var player in _state.Players)
            {
                player.Relics.Add(Relic.ControlSeal);
                player.RelicBearerId = player.Units.Single().InstanceId;
            }
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
            Assert.AreEqual("sceau", Hero.Equipped(ItemSlot.Adornment).Id);
            Assert.AreEqual("orbe", _state.Players[1].Units.Single().Equipped(ItemSlot.Adornment).Id);
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
        }

        [Test]
        public void VersionTwoBearerMigratesOnceAndDuplicatesFail()
        {
            _state.Version = 2;
            Owner.Relics.Add(Relic.ControlSeal);
            Owner.RelicBearerId = 1;
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
            Assert.IsTrue(_engine.ValidateLoad(_state).Success);
            Assert.AreEqual("sceau", Hero.Items.Single().Id);
            Add("sceau");
            Assert.AreEqual(CommandError.InvalidState, _engine.ValidateLoad(_state).Code);
        }
    }
}
