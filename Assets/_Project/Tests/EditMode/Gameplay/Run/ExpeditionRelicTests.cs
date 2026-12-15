using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    public sealed class ExpeditionRelicTests
    {
        private readonly RunEngine _engine = new RunEngine(new[] { new CatalogUnit(Unit("a", 10, 2), 1, 25) });

        private static Command Pick(int seat = 0, int slot = 0) => new Command
        {
            Kind = CommandKind.ChooseExpeditionRelic, Round = 1, PlayerId = seat, Slot = slot
        };

        [Test]
        public void ArchivesAndThreatSurviveMigrationAndSpending()
        {
            var profile = CampProfile.New();
            Assert.AreEqual(3, profile.RelicPool);
            profile.Version = 4;
            profile.Archives = 12;
            Assert.IsTrue(profile.Migrate());
            Assert.AreEqual(4, profile.KnownRelics);
            Assert.IsTrue(profile.UnlockNextTier());
            Assert.AreEqual(4, profile.RelicPool);
            var win = _engine.Create(42);
            win.Round = 22;
            win.Phase = RunPhase.Won;
            Assert.IsTrue(profile.Settle("a", win));
            Assert.AreEqual(5, profile.KnownRelics);
            win.Threat = 1;
            Assert.IsTrue(profile.Settle("b", win));
            Assert.AreEqual(6, profile.KnownRelics);
            Assert.IsTrue(profile.ChooseThreat(0));
            Assert.AreEqual(6, profile.RelicPool);
            var veteran = CampProfile.New();
            veteran.Paid.AddRange(new[] { "a", "b", "c" });
            Assert.AreEqual(4, veteran.RelicPool);
        }

        [Test]
        public void LegacyAndDiscoveryHaveNoOffering()
        {
            var s = _engine.Create(42);
            s.Version = 11;
            s.Players[0].ExpeditionRelics = null;
            s.Players[0].RelicChoices = null;
            Assert.IsTrue(_engine.ValidateLoad(s).Success);
            Assert.AreEqual(RunEngine.CurrentVersion, s.Version);
            Assert.IsEmpty(s.Players[0].ExpeditionRelics);
            Assert.IsEmpty(s.Players[0].RelicChoices);
            Assert.IsEmpty(_engine.Create(42, discovery: true, relicPool: RunEngine.TotalRelics).Players[0].RelicChoices);
        }

        [Test]
        public void ChoiceGatesShopAndDoesNotAdvanceShopStream()
        {
            var s = _engine.Create(42, relicPool: 3);
            var p = s.Players[0];
            Assert.AreEqual(3, p.RelicChoices.Distinct().Count());
            Assert.IsTrue(p.RelicChoices.All(r => (int)r < 3));
            Assert.IsFalse(_engine.Apply(s, Command.Ready(0, 1)).Success);
            Assert.IsFalse(_engine.Apply(s, Pick(slot: 3)).Success);
            Assert.IsTrue(_engine.Apply(s, Pick()).Success);
            Assert.IsFalse(_engine.Apply(s, Pick()).Success);
            CollectionAssert.AreEqual(_engine.Create(42).Players[0].Offers, p.Offers);
            Assert.IsTrue(_engine.ValidateLoad(s).Success);
        }

        [Test]
        public void DuoOffersDisjointAndIndependentOfCommandOrder()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var a = _engine.Create(seed, 2, relicPool: 3);
                var b = _engine.Create(seed, 2, relicPool: 3);
                Assert.AreEqual(6, a.Players.SelectMany(p => p.RelicChoices).Distinct().Count());
                for (int i = 0; i < 2; i++)
                {
                    Assert.IsTrue(_engine.Apply(a, Pick(i)).Success);
                    Assert.IsTrue(_engine.Apply(b, Pick(1 - i)).Success);
                    Assert.IsTrue(_engine.ValidateLoad(a).Success);
                }
                for (int i = 0; i < 2; i++)
                    CollectionAssert.AreEqual(a.Players[i].ExpeditionRelics, b.Players[i].ExpeditionRelics);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BothHaltsOfferOnlyUnclaimedRelics(int seats)
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("a", 10, 2), 1, 25) },
                Unit("pilier", 100, 50), finalRound: 22);
            var state = engine.Create(7, seats, relicPool: 6);
            var wave = new[] { new RunEnemy(Place(Dummy("mur", 1), CombatSide.Enemy, BoardRow.Front, 0), 0) };
            for (int step = 0; step < 3; step++)
            {
                var all = state.Players.SelectMany(p => p.ExpeditionRelics.Concat(p.RelicChoices)).ToArray();
                Assert.AreEqual(all.Length, all.Distinct().Count());
                for (int seat = 0; seat < seats; seat++)
                {
                    Assert.AreEqual(3, state.Players[seat].RelicChoices.Length,
                        $"Siège {seat} étape {step} : attendu 3 choix disjoints (pool={state.RelicPool}), obtenu {state.Players[seat].RelicChoices.Length} ({string.Join(", ", state.Players[seat].RelicChoices)})");
                    var command = Pick(seat);
                    command.Round = state.Round;
                    Assert.IsTrue(engine.Apply(state, command).Success);
                    Assert.AreEqual(step + 1, state.Players[seat].ExpeditionRelics.Count);
                    if (state.Players[seat].Loot.Count > 0)
                        Assert.IsTrue(engine.Apply(state, Command.ChooseLoot(seat, state.Round, 0)).Success);
                }
                if (step == 2) break;
                state.Round = step == 0 ? 7 : 14;
                for (int seat = 0; seat < seats; seat++)
                    Assert.IsTrue(engine.Apply(state, Command.Ready(seat, state.Round)).Success);
                var setup = engine.BuildCombatSetup(state, wave);
                Assert.IsTrue(engine.ApplyCombatResult(state, CombatSimulator.Run(setup)).Success);
            }
        }

        [Test]
        public void UnitySaveRestoresPendingDuoSeat()
        {
            var state = _engine.Create(23, 2, relicPool: 6);
            Assert.IsTrue(_engine.Apply(state, Pick(1)).Success);
            string json = UnityEngine.JsonUtility.ToJson(state);
            var copy = UnityEngine.JsonUtility.FromJson<RunState>(json);
            Assert.IsTrue(_engine.ValidateLoad(copy).Success);
            CollectionAssert.AreEqual(state.Players[0].RelicChoices, copy.Players[0].RelicChoices);
            CollectionAssert.AreEqual(state.Players[1].ExpeditionRelics, copy.Players[1].ExpeditionRelics);
            copy.Players[0].RelicChoices[0] = copy.Players[1].ExpeditionRelics[0];
            Assert.IsFalse(_engine.ValidateLoad(copy).Success);
        }

        [Test]
        public void OfferingPrecedesPactAndSurvivesResume()
        {
            var state = _engine.Create(19, threat: 5, relicPool: 6);
            Assert.IsTrue(_engine.ValidateLoad(state).Success);
            var pact = new Command { Kind = CommandKind.ChoosePact, Round = 1 };
            Assert.IsFalse(_engine.Apply(state, pact).Success);
            Assert.IsTrue(_engine.Apply(state, Pick()).Success);
            Assert.IsTrue(_engine.ValidateLoad(state).Success);
            Assert.IsTrue(_engine.Apply(state, pact).Success);
            Assert.IsTrue(state.Players[0].Offers.Any(id => !string.IsNullOrEmpty(id)));
        }

        [Test]
        public void PurseChangesOnlyOwnersInterestAndPaidRoll()
        {
            Assert.AreEqual(3, RunEngine.Interest(80, false));
            Assert.AreEqual(8, RunEngine.Interest(80, true));
            Assert.AreEqual(1, RunEngine.Interest(8, true));
            var state = _engine.Create(2, 2, relicPool: 6);
            int seat = System.Array.FindIndex(state.Players, x => x.RelicChoices.Contains(ExpeditionRelic.CollectorPurse));
            var p = state.Players[seat];
            Assert.IsTrue(_engine.Apply(state, Pick(seat, System.Array.IndexOf(p.RelicChoices, ExpeditionRelic.CollectorPurse))).Success);
            p.Lueurs = 20;
            Assert.IsTrue(_engine.Apply(state, Command.Reroll(seat, 1)).Success);
            Assert.AreEqual(18, p.Lueurs);
            Assert.AreEqual(1, p.RerollPrice);
            Assert.AreEqual(1, state.Players[1 - seat].RerollPrice);
        }

        private static CombatResult Fight(ExpeditionRelic? relic, UnitDefinition actor, UnitDefinition[] enemies,
            params UnitDefinition[] allies)
        {
            var board = new[] { actor }.Concat(allies).Select((u, i) => Place(u, CombatSide.Player, BoardRow.Front, i))
                .Concat(enemies.Select((u, i) => Place(u, CombatSide.Enemy, BoardRow.Front, i)));
            var setup = new CombatSetup(board, Seed, new CombatSettings(minimumDelay: 8, timeLimit: 150));
            if (relic.HasValue) setup.Relics = new[] { new[] { relic.Value } };
            setup.BossRound = true;
            return CombatSimulator.Run(setup);
        }

        [Test]
        public void PendulumLowersFloorAndBuildsAttack()
        {
            var runner = Unit("rapide", 100, 4, 30);
            var wall = new[] { Dummy("mur", 500) };
            var plain = Fight(null, runner, wall);
            var fast = Fight(ExpeditionRelic.MadPendulum, runner, wall);
            Assert.AreEqual(8, HitsBy(plain, 0)[0].Time);
            Assert.AreEqual(5, HitsBy(fast, 0)[0].Time);
            Assert.AreEqual(6, HitsBy(fast, 0)[1].Value);
            Assert.AreEqual(24, HitsBy(fast, 0).Max(e => e.Value));
            Assert.AreEqual(fast.Fingerprint, Fight(ExpeditionRelic.MadPendulum, runner, wall).Fingerprint);
        }

        [Test]
        public void FireSpreadsTwiceAndReturnsMana()
        {
            var skill = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                SkillEffect.Lasting(EffectKind.Burn, 2, 2), SkillEffect.Damage(100));
            var caster = Unit("feu", 100, 5, 6, maxMana: 100, offensive: skill);
            var enemies = new[] { Dummy("a", 1), Dummy("b", 4), Dummy("c", 30) };
            var fight = Fight(ExpeditionRelic.SootFuse, caster, enemies);
            Assert.IsTrue(fight.Events.Any(e => e.Type == CombatEventType.ManaChanged && e.Value == 25));
            Assert.IsTrue(fight.Events.Any(e => e.Type == CombatEventType.EffectTick && e.Target == 3 && e.Value2 == -6));
        }

        [TestCase("mur", 36)]
        [TestCase("orsolf", 15)]
        public void ExcessPoisonExplodesAndRespectsBossCap(string id, int expected)
        {
            var skill = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyAll,
                SkillEffect.Lasting(EffectKind.Poison, 8, 3), SkillEffect.Damage(100));
            var caster = Unit("venin", 100, 5, offensive: skill);
            var result = Fight(ExpeditionRelic.CrackedVial, caster, new[] { Dummy("a", 1), Unit(id, 100, 0, armor: 9) });
            Assert.AreEqual(expected, HitsBy(result, 0)[2].Value);
        }

        [Test]
        public void WhistleStopsOnThirdSummon()
        {
            var summon = Skill(SkillTrigger.EveryTurn, TargetRule.Self, SkillEffect.Summon(Dummy("petit", 1), 4));
            var sweep = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyAll, SkillEffect.Damage(100));
            var gift = new SkillDefinition("Peuple gobelin", SkillTrigger.OnDeath, TargetRule.AllyAll,
                new[] { SkillEffect.ManaGain(15) });
            var fight = Fight(ExpeditionRelic.GromvirWhistle,
                Unit("mage", 100, 1, 6, maxMana: 200, offensive: summon, onDeath: gift),
                new[] { Unit("balai", 200, 3, offensive: sweep) });
            Assert.AreEqual(3, fight.Events.Count(e => e.Type == CombatEventType.ManaChanged && e.Value == 15));
            Assert.AreEqual(3, fight.Events.Count(e => e.Type == CombatEventType.Damage && e.Target == 1 && e.Value == 10));
        }

        [Test]
        public void MirrorAddsOneDistinctAssistantAndBothEffects()
        {
            var spell = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(100));
            var caster = Unit("terre", 100, 20, 6, maxMana: 50, startingMana: 50, ultimate: spell);
            var gravity = new UnitDefinition("g", "g", Race.None, Element.Gravity, 100, 1, 3);
            var nature = new UnitDefinition("n", "n", Race.None, Element.Nature, 100, 1, 3);
            var result = Fight(ExpeditionRelic.SplitMirror, caster, new[] { Dummy("mur", 500) }, gravity, nature);
            Assert.AreEqual(35, HitsBy(result, 0)[0].Value);
            Assert.AreEqual(2, OfType(result, CombatEventType.Combo).Take(2).Select(e => e.Target).Distinct().Count());
            Assert.IsNotEmpty(OfType(result, CombatEventType.Stunned));
            Assert.IsTrue(result.Events.Any(e => e.Type == CombatEventType.EffectApplied && e.Value == (int)EffectKind.Slow));
        }

        [Test]
        public void SplitMirrorAllowsFourBisEchoesAtQuarterGauge()
        {
            var spell = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(10));
            var dorchadas = new UnitDefinition("dorchadas", "Dorchadas", Race.None, Element.Void, 200, 1, 6,
                maxMana: 20, startingMana: 20, ultimate: spell, manaPerAttack: 20);
            var dagslys = new UnitDefinition("dagslys", "Dagslys", Race.None, Element.Celestial, 200, 1, 3,
                maxMana: 160, startingMana: 0, ultimate: spell, manaPerAttack: 0);
            var setup = new CombatSetup(
                new[]
                {
                    Place(dorchadas, CombatSide.Player, BoardRow.Front, 0),
                    Place(dagslys, CombatSide.Player, BoardRow.Back, 1),
                    Place(Dummy("mur", 1000), CombatSide.Enemy, BoardRow.Front, 0)
                }, Seed, new CombatSettings(minimumDelay: 8, timeLimit: 400))
            {
                Relics = new[] { new[] { ExpeditionRelic.SplitMirror } }
            };
            var result = CombatSimulator.Run(setup);
            Assert.AreEqual(4, result.Events.Count(e => e.Type == CombatEventType.ManaChanged &&
                e.Actor == 0 && e.Target == 1 && e.Value == 40));
        }

        [Test]
        public void VialFollowsThePrincipalInsteadOfTheRecruitName()
        {
            var results = new System.Collections.Generic.List<string>();
            for (int i = 0; i < Heroes.Count; i++)
            foreach (bool principal in new[] { false, true })
            {
                string id = Heroes.Id(i);
                var unit = new UnitDefinition(id, id, Race.None, Element.Celestial, 100, 5, 6, principal: principal);
                bool applied = Fight(ExpeditionRelic.CrackedVial, unit, new[] { Dummy("mur", 200) })
                    .Events.Any(e => e.Type == CombatEventType.EffectApplied && e.Target == 1 &&
                        e.Value == (int)EffectKind.Poison && e.Value2 == 3);
                results.Add($"{id}/{principal}/{applied}");
            }
            Assert.AreEqual(string.Join(" ", Enumerable.Range(0, Heroes.Count).Select(i =>
                $"{Heroes.Id(i)}/False/False {Heroes.Id(i)}/True/True")), string.Join(" ", results), string.Join(" ", results));
        }

        [Test]
        public void AuronSynergiesActivateForBurnPoisonAndHaste()
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(100));
            var auronFlame = new UnitDefinition("auron", "Auron", Race.None, Element.Flame, 100, 5, 6,
                maxMana: 50, startingMana: 50, ultimate: ult, principal: true);
            var auronCelestial = new UnitDefinition("auron", "Auron", Race.None, Element.Celestial, 100, 5, 6,
                maxMana: 50, startingMana: 50, ultimate: ult, principal: true);
            var wall = new[] { Dummy("mur", 200) };

            var burn = Fight(ExpeditionRelic.SootFuse, auronFlame, wall);
            Assert.IsTrue(burn.Events.Any(e => e.Type == CombatEventType.EffectApplied &&
                e.Target == 1 && e.Value == (int)EffectKind.Burn && e.Value2 == 2));
            Assert.IsTrue(burn.Events.Any(e => e.Type == CombatEventType.EffectTick &&
                e.Target == 1 && e.Value == (int)EffectKind.Burn && e.Value2 == -3));

            var noBurn = Fight(ExpeditionRelic.SootFuse, auronCelestial, wall);
            Assert.IsFalse(noBurn.Events.Any(e => e.Type == CombatEventType.EffectApplied &&
                e.Value == (int)EffectKind.Burn));

            var poison = Fight(ExpeditionRelic.CrackedVial, auronCelestial, wall);
            Assert.IsTrue(poison.Events.Any(e => e.Type == CombatEventType.EffectApplied &&
                e.Target == 1 && e.Value == (int)EffectKind.Poison && e.Value2 == 3));

            var haste = Fight(ExpeditionRelic.MadPendulum, auronFlame, wall);
            Assert.IsTrue(haste.Events.Any(e => e.Type == CombatEventType.EffectApplied &&
                e.Target == 0 && e.Value == (int)EffectKind.Haste && e.Value2 == 2));
        }

        [Test]
        public void LegacyCampVersionThreeMigratesCleanlyToVersionFive()
        {
            var legacy = CampProfile.New();
            legacy.Version = 3;
            legacy.Archives = 20;
            legacy.MaxThreat = 1;
            legacy.Threat = 1;
            Assert.IsTrue(legacy.Migrate());
            Assert.AreEqual(CampProfile.CurrentVersion, legacy.Version);
            Assert.AreEqual(5, legacy.KnownRelics);
            Assert.AreEqual(5, legacy.RelicPool);
            Assert.IsTrue(legacy.Validate());
        }
    }
}
