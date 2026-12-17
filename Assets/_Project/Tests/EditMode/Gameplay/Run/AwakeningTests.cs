using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    /// <summary>#042 : fusion avec Éveils, effets paramétriques, plateau à 5 et 10 colonnes, coop.</summary>
    public sealed class AwakeningTests
    {
        private static readonly AwakeningDefinition Bounce =
            new AwakeningDefinition("a.1", "Rebond", "", SkillSlot.Offensive, extraTargets: 1);
        private static readonly AwakeningDefinition Guard =
            new AwakeningDefinition("a.2", "Garde", "", SkillSlot.Defensive, startingMana: 15,
                grantedSkill: Defensive(SkillTrigger.FirstDamageTaken, TargetRule.Self, 0, SkillEffect.Shield(0, 7)));
        private static readonly AwakeningDefinition Storm =
            new AwakeningDefinition("a.3", "Tempête", "", SkillSlot.Ultimate, TargetRule.EnemyAll);

        private static UnitDefinition Recruit(string id) => Unit(id, 20, 10, maxMana: 50,
            ultimate: Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 5)));

        private static RunEngine Engine(int copies = 12, int finalRound = 7) => new RunEngine(new[]
        {
            new CatalogUnit(Recruit("a"), 1, copies, new[] { Bounce, Guard }, Storm),
            new CatalogUnit(Recruit("plain"), 1, copies)
        }, Unit("hero", 500, 50), finalRound: finalRound);

        private static RunEnemy Mob(int column = 0) =>
            new RunEnemy(new UnitPlacement(Unit("mob", 1, 0), CombatSide.Enemy, BoardRow.Front, column), 1);

        // Donne n copies ★ de l'unité id au joueur, sur le banc, sans passer par la boutique.
        private static void Give(RunState state, int player, string id, int count, int stars = 1)
        {
            for (int i = 0; i < count; i++)
            {
                int slot = 0;
                while (state.Players[player].Units.Any(x => x.OnBench && x.Column == slot)) slot++;
                state.Players[player].Units.Add(new RunUnit
                    { Id = id, Stars = stars, InstanceId = state.NextUnitId++, OnBench = true, Column = slot });
            }
        }

        // Achète l'offre id (en forçant l'étal pour ne pas dépendre du tirage).
        private static CommandResult Buy(RunEngine engine, RunState state, int player, string id)
        {
            state.Players[player].Offers[0] = id;
            state.Players[player].Lueurs = 50;
            return engine.Apply(state, Command.Buy(player, state.Round, 0, id));
        }

        [Test]
        public void AbsentPartnerAwakensVotesDeploysAndAdvancesRound()
        {
            var engine = Engine(finalRound: 22);
            var state = engine.Create(5, 2);
            state.Round = 8;
            var p = state.Players[1];
            p.Units.Clear();
            Give(state, 1, "a", 1, 3);
            p.Units[0].PendingAwakening = true;

            void Apply(Command command)
            {
                var result = engine.Apply(state, command);
                Assert.IsTrue(result.Success, result.Error);
            }

            Apply(engine.NextAbsentCommand(state, 1));
            Assert.AreEqual(1, p.Units[0].Awakening);
            foreach (var voter in state.Players)
                voter.Choices = new[] { Pact.Credit, Pact.Mask, Pact.Breath };
            Apply(new Command { Kind = CommandKind.ChoosePact, PlayerId = 0, Round = 8, Slot = 1 });
            Assert.AreEqual(1, engine.NextAbsentCommand(state, 1).Slot);
            for (int i = 0; i < 6 && !p.Ready; i++)
                Apply(engine.NextAbsentCommand(state, 1));
            Assert.AreEqual(Pact.Mask, p.Pacts.Single());
            Assert.IsFalse(p.Units[0].OnBench);
            Assert.IsTrue(p.Ready);
            Apply(Command.Ready(0, 8));
            Assert.AreEqual(RunPhase.Combat, state.Phase);
            var combat = CombatSimulator.Run(engine.BuildCombatSetup(state, new[] { Mob() }));
            Assert.IsTrue(engine.ApplyCombatResult(state, combat).Success);
            Assert.AreEqual(9, state.Round);
        }

        [Test]
        public void AbsentPartnerMakesRoomForFirstAvailableRelic()
        {
            var engine = Engine();
            var state = engine.Create(5, 2);
            var p = state.Players[1];
            for (int i = 0; i < RunEngine.ChestSize; i++)
                p.Chest.Add(new ItemInstance { Id = "lame", InstanceId = state.NextItemId++ });
            p.RelicPending = true;
            p.Loot.AddRange(new[] { "sceau", "orbe" });
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(engine.Apply(state, engine.NextAbsentCommand(state, 1)).Success);
            Assert.IsTrue(p.Ready);
            Assert.AreEqual("sceau", p.Chest.Last().Id);
            Assert.AreEqual("lame", p.Units[0].Items.Single().Id);
        }

        [Test]
        public void AbsentPartnerBuysWhenEvenTheBenchIsEmpty()
        {
            var engine = Engine();
            var state = engine.Create(5, 2);
            var p = state.Players[1];
            p.Units.Clear();
            p.Lueurs = 1;
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(engine.Apply(state, engine.NextAbsentCommand(state, 1)).Success);
            Assert.IsTrue(p.Ready);
            Assert.IsFalse(p.Units.Single().OnBench);
        }

        [Test]
        public void AbsentPartnerFollowsNewDoorAfterReady()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Recruit("a"), 1, 14) },
                Unit("hero", 500, 50), finalRound: 22, rival: new RivalSettings(Recruit, 1));
            var state = engine.Create(5, 2);
            Assert.IsTrue(engine.Apply(state, Command.Ready(1, 1)).Success);
            Assert.IsTrue(engine.Apply(state, Command.ChooseDoor(0, 1, 1)).Success);
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(engine.Apply(state, engine.NextAbsentCommand(state, 1)).Success);
            Assert.AreEqual(1, state.Rival.Votes[1]);
            Assert.IsTrue(state.Players[1].Ready);
            Assert.IsNull(engine.NextAbsentCommand(state, 1));
        }

        [Test]
        public void AbsentPartnerSharesMysteryVoteWithoutMutatingState()
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Recruit("a"), 1, 14) },
                Unit("hero", 500, 50), finalRound: 22, rival: new RivalSettings(Recruit, 1));
            var state = engine.Create(5, 2);
            state.Events.Pending = 4;
            var command = engine.MysteryWithAbsentPartner(state, 2, 0, null, null, null);
            Assert.AreEqual(4, state.Events.Pending);
            Assert.AreEqual(2, command.Column);
            Assert.IsTrue(engine.Apply(state, command).Success);
            Assert.AreEqual(0, state.Events.Pending);
        }

        [Test]
        public void AbsentPartnerAlreadyReadyNeedsNoCommand()
        {
            var engine = Engine();
            var state = engine.Create(5, 2);
            Assert.IsTrue(engine.Apply(state, Command.Ready(1, 1)).Success);
            Assert.IsNull(engine.NextAbsentCommand(state, 1));
        }

        [Test]
        public void FusionAsksForAnAwakeningThenUnlocksReady()
        {
            var engine = Engine();
            var state = engine.Create(5);
            var p = state.Players[0];
            Give(state, 0, "a", 2);
            Assert.AreEqual(2, RunEngine.OwnedCopies(p, "a"));
            Assert.AreEqual(2, RunEngine.FusionStarsOnBuy(p, "a"));
            Assert.AreEqual(0, RunEngine.FusionStarsOnBuy(p, "plain"));

            var bought = Buy(engine, state, 0, "a");
            Assert.IsTrue(bought.Success, bought.Error);
            var fused = p.Units.Single(x => x.Id == "a");
            Assert.AreEqual(2, bought.Fusions.Single().Stars);
            Assert.IsFalse(fused.PendingAwakening);
            Assert.AreEqual(CommandError.Awakening, engine.Apply(state, Command.ChooseAwakening(0, 1, fused.InstanceId, 0)).Code);
            Give(state, 0, "a", 1, stars: 2);
            Give(state, 0, "a", 2);
            Assert.IsTrue(Buy(engine, state, 0, "a").Success);
            Assert.IsTrue(fused.PendingAwakening);
            Assert.AreSame(fused, RunEngine.PendingAwakenings(p).Single());
            CollectionAssert.AreEqual(new[] { Bounce, Guard }, engine.AwakeningOptions("a"));
            Assert.IsNull(engine.ChosenAwakening(fused));

            Assert.AreEqual(CommandError.PendingAwakening, engine.Apply(state, Command.Ready(0, 1)).Code);
            string before = JsonUtility.ToJson(state);
            Assert.AreEqual(CommandError.Awakening, engine.Apply(state, Command.ChooseAwakening(0, 1, fused.InstanceId, 2)).Code);
            Assert.AreEqual(CommandError.Awakening, engine.Apply(state, Command.ChooseAwakening(0, 1, 999, 0)).Code);
            Assert.AreEqual(before, JsonUtility.ToJson(state));

            Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(0, 1, fused.InstanceId, 1)).Success);
            Assert.AreSame(Guard, engine.ChosenAwakening(fused));
            Assert.IsEmpty(RunEngine.PendingAwakenings(p));
            Assert.AreEqual(CommandError.Awakening, engine.Apply(state, Command.ChooseAwakening(0, 1, fused.InstanceId, 0)).Code);

            var definition = engine.DefinitionOf(fused, 0);
            Assert.AreEqual(3, definition.Stars);
            Assert.AreSame(Guard, definition.Awakening);
            Assert.AreEqual(15, definition.StartingMana);
            Assert.AreEqual(7, definition.Defensive.Effects.Single().Flat);
            Assert.IsTrue(engine.ValidateLoad(JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state))).Success);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
        }

        [Test]
        public void UnitsWithoutAwakeningsNeverWait()
        {
            var engine = Engine();
            var state = engine.Create(5);
            Give(state, 0, "plain", 2);
            Assert.IsTrue(Buy(engine, state, 0, "plain").Success);
            Assert.IsFalse(state.Players[0].Units.Single(x => x.Id == "plain").PendingAwakening);
            Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
        }

        [Test]
        public void ThreeStarsRechoosesAndTranscendsTheUltimate()
        {
            var engine = Engine();
            var state = engine.Create(8);
            var p = state.Players[0];
            Give(state, 0, "a", 2, stars: 2);
            foreach (var u in p.Units) u.Awakening = 1;
            Give(state, 0, "a", 2);
            Assert.AreEqual(3, RunEngine.FusionStarsOnBuy(p, "a"));
            var bought = Buy(engine, state, 0, "a");
            CollectionAssert.AreEqual(new[] { 2, 3 }, bought.Fusions.Select(x => x.Stars));
            var top = p.Units.Single(x => x.Id == "a");
            Assert.AreEqual(3, top.Stars);
            Assert.IsTrue(top.PendingAwakening, "Le joueur rechoisit son Éveil à ★★★.");
            Assert.AreEqual(0, top.Awakening);

            Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(0, 1, top.InstanceId, 0)).Success);
            var definition = engine.DefinitionOf(top, 0);
            Assert.AreEqual(TargetRule.EnemyAll, definition.Ultimate.Targeting);
            Assert.AreEqual(1, definition.Offensive.ExtraTargets);
            Assert.AreEqual(20, definition.Ultimate.Effects.Single().Flat, "Ultime ×4 puis transcendée.");
            Assert.AreEqual(TargetRule.EnemyMelee, RunEngine.AtStars(Recruit("a"), 2, Bounce, Storm).Ultimate.Targeting,
                "L'Ultime transcendée n'existe qu'à ★★★.");
        }

        [Test]
        public void SellingClearsTheAwakeningAndGiftsKeepIt()
        {
            var engine = Engine();
            var state = engine.Create(4, 2);
            var (left, right) = (state.Players[0], state.Players[1]);
            Give(state, 0, "a", 2, stars: 2);
            Give(state, 0, "a", 2);
            Assert.IsTrue(Buy(engine, state, 0, "a").Success);
            var unit = left.Units.Single(x => x.Id == "a");
            Assert.AreEqual(CommandError.PendingAwakening, engine.Apply(state, Command.GiveUnit(0, 1, unit.InstanceId)).Code,
                "Seul le propriétaire choisit l'Éveil.");
            Assert.AreEqual(CommandError.Awakening,
                engine.Apply(state, Command.ChooseAwakening(1, 1, unit.InstanceId, 0)).Code, "L'allié ne choisit pas.");
            Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(0, 1, unit.InstanceId, 0)).Success);
            Assert.IsTrue(engine.Apply(state, Command.GiveUnit(0, 1, unit.InstanceId)).Success);
            Assert.IsTrue(engine.Apply(state, Command.ReplyRelay(1, 1, unit.InstanceId, true)).Success);
            var gift = right.Units.Single(x => x.Id == "a");
            Assert.AreEqual(3, gift.Stars);
            Assert.AreSame(Bounce, engine.ChosenAwakening(gift));
            Assert.IsFalse(gift.PendingAwakening);
            Assert.AreSame(Bounce, engine.DefinitionOf(gift, 1).Awakening);

            state.Reserve.Single(x => x.Id == "a").Remaining = 0; // les étals forcés ont faussé le compte
            Assert.IsTrue(engine.Apply(state, Command.Sell(1, 1, gift.InstanceId)).Success);
            Assert.AreEqual(9, state.Reserve.Single(x => x.Id == "a").Remaining);
            Assert.IsFalse(right.Units.Any(x => x.Id == "a"));
            Give(state, 1, "a", 2);
            Assert.IsTrue(Buy(engine, state, 1, "a").Success);
            Assert.IsFalse(right.Units.Single(x => x.Id == "a").PendingAwakening, "Une nouvelle ★★ repart sans Éveil.");
        }

        [Test]
        public void LoadRejectsIncoherentAwakenings()
        {
            var engine = Engine();
            var state = engine.Create(3);
            Give(state, 0, "a", 1);
            var unit = state.Players[0].Units.Single(x => x.Id == "a");
            RunState Copy() => JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
            Assert.IsTrue(engine.ValidateLoad(Copy()).Success);
            unit.Awakening = 1;
            Assert.AreEqual(CommandError.InvalidState, engine.ValidateLoad(Copy()).Code, "Une ★ n'a pas d'Éveil.");
            unit.Stars = 2;
            unit.Awakening = 3;
            Assert.AreEqual(CommandError.InvalidState, engine.ValidateLoad(Copy()).Code);
            unit.Awakening = 0;
            Assert.IsTrue(engine.ValidateLoad(Copy()).Success);
            unit.Stars = 3;
            Assert.AreEqual(CommandError.InvalidState, engine.ValidateLoad(Copy()).Code, "★★★ sans choix ni attente.");
            unit.PendingAwakening = true;
            Assert.IsTrue(engine.ValidateLoad(Copy()).Success);
            state.Players[0].Ready = true;
            Assert.AreEqual(CommandError.InvalidState, engine.ValidateLoad(Copy()).Code, "Prêt avec un Éveil en attente.");
        }

        [Test]
        public void CombatsWithAwakeningsAreDeterministic()
        {
            ulong Play()
            {
                var engine = Engine();
                var state = engine.Create(77);
                Give(state, 0, "a", 2, stars: 2);
                Give(state, 0, "a", 2);
                Buy(engine, state, 0, "a");
                var unit = state.Players[0].Units.Single(x => x.Id == "a");
                Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(0, 1, unit.InstanceId, 0)).Success);
                Assert.IsTrue(engine.Apply(state, Command.Move(0, 1, unit.InstanceId, 1)).Success);
                Assert.IsTrue(engine.Apply(state, Command.Ready(0, 1)).Success);
                var enemies = Enumerable.Range(0, 5).Select(c => new RunEnemy(new UnitPlacement(
                    Unit("e" + c, 60, 4), CombatSide.Enemy, BoardRow.Front, c), 1));
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, enemies));
                Assert.Greater(result.Events.Count(e => e.Type == CombatEventType.SkillUsed && e.TargetCount == 2), 0,
                    "Le rebond touche deux cibles.");
                var replay = new RogueLikeGame.UI.CombatReplay(result);
                int announcements = 0;
                while (replay.Step())
                {
                    if (replay.AwakeningName == null) continue;
                    Assert.AreEqual(Bounce.Name, replay.AwakeningName);
                    StringAssert.Contains("Éveil · Rebond\n", replay.JournalMessage);
                    announcements++;
                }
                Assert.AreEqual(1, announcements);
                return result.Fingerprint;
            }

            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void ExtraTargetsHitTheSameRowNeighbourFirst()
        {
            var skill = new AwakeningDefinition("x", "x", "", SkillSlot.Offensive, extraTargets: 1)
                .Apply(Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.Damage(100)));
            var result = Run(Rules(), Place(Unit("p", 100, 5, offensive: skill), CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("front1"), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Dummy("front2"), CombatSide.Enemy, BoardRow.Front, 2),
                Place(Dummy("front0"), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("back1"), CombatSide.Enemy, BoardRow.Back, 1));
            var first = HitsBy(result, IdOf(result, "p")).Take(2).ToList();
            CollectionAssert.AreEqual(new[] { IdOf(result, "front1"), IdOf(result, "front0") }, Targets(first));
        }

        [Test]
        public void ExtraChargeRearmsOnTheNextHitOnly()
        {
            var shield = Defensive(SkillTrigger.FirstDamageTaken, TargetRule.Self, 0, SkillEffect.Shield(0, 1));
            int Fired(SkillDefinition defensive)
            {
                var result = Run(Rules(300), Place(Unit("tank", 1000, 0, defensive: defensive), CombatSide.Player, BoardRow.Front, 0),
                    Place(Unit("enemy", 1000, 1), CombatSide.Enemy, BoardRow.Front, 0));
                return SkillsOf(result, IdOf(result, "tank")).Count(e => e.Slot == SkillSlot.Defensive);
            }

            Assert.AreEqual(1, Fired(shield));
            Assert.AreEqual(2, Fired(new AwakeningDefinition("x", "x", "", SkillSlot.Defensive, extraCharges: 1).Apply(shield)));
            Assert.AreEqual(3, Fired(new AwakeningDefinition("x", "x", "", SkillSlot.Defensive, extraCharges: 2).Apply(shield)));
        }

        [Test]
        public void AdjacentAllyEffectsReachOrthogonalNeighboursOnly()
        {
            var forge = new AwakeningDefinition("x", "x", "", SkillSlot.Defensive,
                    extraEffects: new[] { SkillEffect.Shield(0, 9, EffectScope.AdjacentAllies) })
                .Apply(Defensive(SkillTrigger.FirstDamageTaken, TargetRule.Self, 0, SkillEffect.Taunt(10)));
            var result = Run(Rules(100), Place(Unit("smith", 1000, 0, defensive: forge), CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("left"), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("behind"), CombatSide.Player, BoardRow.Back, 1),
                Place(Dummy("diagonal"), CombatSide.Player, BoardRow.Back, 2),
                Place(Unit("enemy", 1000, 1), CombatSide.Enemy, BoardRow.Front, 1));
            var shielded = OfType(result, CombatEventType.ShieldGained).Select(e => e.Target).ToList();
            CollectionAssert.AreEquivalent(new[] { IdOf(result, "left"), IdOf(result, "behind") }, shielded);
            Assert.AreEqual(1, OfType(result, CombatEventType.StatusApplied).Count, "La provocation reste sur le lanceur.");
        }

        [Test]
        public void PriorityTargetDurationManaAndGrantedSkill()
        {
            var striker = new AwakeningDefinition("x", "x", "", SkillSlot.Offensive, TargetRule.EnemyLowestHealth);
            var result = Run(Rules(), Place(striker.ApplyTo(Unit("p", 100, 5)), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("healthy", 90), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("weak", 30), CombatSide.Enemy, BoardRow.Back, 3));
            Assert.AreEqual(IdOf(result, "weak"), HitsBy(result, IdOf(result, "p")).First().Target);

            var longer = new AwakeningDefinition("x", "x", "", SkillSlot.Ultimate, durationBonus: 15)
                .Apply(Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 3), SkillEffect.Stun(20)));
            Assert.AreEqual(3, longer.Effects[0].Flat, "Les dégâts ne sont pas une durée.");
            Assert.AreEqual(35, longer.Effects[1].Flat);

            var unit = Unit("u", 10, 1, maxMana: 30, startingMana: 20);
            Assert.AreEqual(30, new AwakeningDefinition("x", "x", "", SkillSlot.Offensive, startingMana: 25).ApplyTo(unit).StartingMana);
            var granted = Defensive(SkillTrigger.FirstHitReceived, TargetRule.Self, 10, SkillEffect.NegateNextHit());
            var dodge = new AwakeningDefinition("x", "x", "", SkillSlot.Defensive, grantedSkill: granted).ApplyTo(unit);
            Assert.AreEqual(SkillTrigger.FirstHitReceived, dodge.Defensive.Trigger);
            Assert.IsNull(new AwakeningDefinition("x", "x", "", SkillSlot.Defensive, extraCharges: 1).ApplyTo(unit).Defensive);
            Assert.Throws<System.ArgumentException>(() =>
                new AwakeningDefinition("x", "x", "", SkillSlot.Offensive, grantedSkill: granted));
            Assert.Throws<System.ArgumentException>(() => new CatalogUnit(Recruit("z"), 1, 9, new[] { Storm, Bounce }));
        }

        [Test]
        public void BoardIsFiveColumnsPerPlayer()
        {
            var engine = Engine();
            var solo = engine.Create(1);
            Give(solo, 0, "a", 1);
            int unit = solo.Players[0].Units.Single(x => x.Id == "a").InstanceId;
            Assert.IsTrue(engine.Apply(solo, Command.Place(0, 1, unit, 4, BoardRow.Back)).Success);
            Assert.AreEqual(CommandError.Board, engine.Apply(solo, Command.Move(0, 1, unit, 5)).Code);
            Assert.IsTrue(engine.Apply(solo, Command.Ready(0, 1)).Success);
            Assert.AreEqual(5, engine.BuildCombatSetup(solo, new[] { Mob(4) }).Settings.Columns);

            var duo = engine.Create(1, 2);
            Assert.AreEqual(5, duo.Players[1].Units.Single(x => x.Hero).Column, "Le héros du second joueur ouvre sa moitié.");
            Give(duo, 1, "a", 1);
            int right = duo.Players[1].Units.Single(x => x.Id == "a").InstanceId;
            Assert.AreEqual(CommandError.Board, engine.Apply(duo, Command.Place(1, 1, right, 4)).Code);
            Assert.IsTrue(engine.Apply(duo, Command.Place(1, 1, right, 9, BoardRow.Back)).Success);
            Assert.AreEqual(CommandError.Board, engine.Apply(duo, Command.Move(1, 1, right, 10)).Code);
            Assert.IsTrue(engine.Apply(duo, Command.Ready(0, 1)).Success);
            Assert.IsTrue(engine.Apply(duo, Command.Ready(1, 1)).Success);
            var setup = engine.BuildCombatSetup(duo, new[] { Mob(0), Mob(9) });
            Assert.AreEqual(10, setup.Settings.Columns);
            Assert.AreEqual(CombatOutcome.Victory, CombatSimulator.Run(setup).Outcome);
        }

        [Test]
        public void FirstTargetPreviewsTheOpeningStrike()
        {
            var wave = new[]
            {
                new UnitPlacement(Unit("far", 10, 1), CombatSide.Enemy, BoardRow.Front, 4),
                new UnitPlacement(Unit("near", 10, 1), CombatSide.Enemy, BoardRow.Front, 1),
                new UnitPlacement(Unit("back", 10, 1), CombatSide.Enemy, BoardRow.Back, 0)
            };
            var source = new UnitPlacement(Unit("p", 10, 1), CombatSide.Player, BoardRow.Front, 0);
            Assert.AreSame(wave[1], Targeting.FirstTarget(source, wave));
            Assert.IsNull(Targeting.FirstTarget(source, new UnitPlacement[0]));
        }
    }
}
