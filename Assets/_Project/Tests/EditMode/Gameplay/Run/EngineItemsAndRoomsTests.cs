using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.RunLayer
{
    public sealed class EngineItemsAndRoomsTests
    {
        private static RunEngine CreateEngine(UnitDefinition hero = null, bool withRival = false)
        {
            var catalog = new[]
            {
                new CatalogUnit(new UnitDefinition("thierry", "Thierry", Race.None, Element.Earth, 45, 5, 6, maxMana: 50), 1, 20),
                new CatalogUnit(new UnitDefinition("haraald", "Haraald", Race.Dwarf, Element.Earth, 55, 3, 4, armor: 2, maxMana: 50), 1, 20),
                new CatalogUnit(new UnitDefinition("crocs", "Crocs", Race.Goblin, Element.Flame, 34, 6, 5, maxMana: 50), 1, 20),
                new CatalogUnit(new UnitDefinition("elise", "Elise", Race.GoblinSpirit, Element.Poison, 48, 7, 6, maxMana: 60), 2, 20),
                new CatalogUnit(new UnitDefinition("dagslys", "Dagslys", Race.Human, Element.Celestial, 35, 4, 5, maxMana: 60), 2, 20),
                new CatalogUnit(new UnitDefinition("dorchadas", "Dorchadas", Race.Human, Element.Void, 35, 6, 5, maxMana: 60), 2, 20)
            };
            var h = hero ?? new UnitDefinition("auron", "Auron", Race.Human, Element.Celestial, 70, 6, 5, armor: 1, maxMana: 60);
            RivalSettings rival = withRival ? new RivalSettings(id => new UnitDefinition(id, id, Race.None, Element.None, 20, 2, 3), 1) : null;
            return new RunEngine(catalog, h, finalRound: 22, rival: rival);
        }

        private static CombatResult Fight(UnitDefinition[] players, UnitDefinition[] enemies,
            ExpeditionRelic[] relics = null, CombatStartModifier[] modifiers = null, TerrainCell[] terrain = null,
            int timeLimit = 220, bool bossRound = true)
        {
            var board = players.Select((u, i) => Place(u, CombatSide.Player, i < 5 ? BoardRow.Front : BoardRow.Back, i % 5))
                .Concat(enemies.Select((u, i) => Place(u, CombatSide.Enemy, i < 5 ? BoardRow.Front : BoardRow.Back, i % 5)));
            var setup = new CombatSetup(board, Seed, new CombatSettings(minimumDelay: 8, timeLimit: timeLimit), modifiers, terrain)
            {
                BossRound = bossRound
            };
            if (relics != null) setup.Relics = new[] { relics };
            return CombatSimulator.Run(setup);
        }

        private static CombatStartModifier WithItem(BoardRow row, int col, string itemId, int shield = 0, Element bonusElement = Element.None)
        {
            var effects = ManorItems.Find(itemId).Effects;
            return new CombatStartModifier(CombatSide.Player, row, col, shield: shield,
                equipment: new[] { (1, effects) }, bonusElement: bonusElement);
        }

        private static void AssertAllEqual(string context, params (string label, object expected, object actual)[] checks)
        {
            var failures = new List<string>();
            var summary = new List<string>();
            foreach (var (label, expected, actual) in checks)
            {
                bool ok = Equals(expected, actual);
                summary.Add($"{label}: attendu={expected} | obtenu={actual}" + (ok ? "" : " [ECHEC]"));
                if (!ok) failures.Add(label);
            }
            Assert.IsEmpty(failures, $"{context}\n" + string.Join("\n", summary));
        }

        [Test]
        public void ProgressiveUnlockingCoversAllTenRelicsAndTenEngineItems()
        {
            var fresh = CampProfile.New();
            var runs3 = CampProfile.New();
            runs3.Paid.AddRange(new[] { "r1", "r2", "r3" });
            var mid = CampProfile.New();
            mid.Archives = 34;
            var m1 = CampProfile.New();
            m1.MaxThreat = 1;
            var m2 = CampProfile.New();
            m2.MaxThreat = 2;
            var m3 = CampProfile.New();
            m3.MaxThreat = 3;
            var m4 = CampProfile.New();
            m4.MaxThreat = 4;
            var m5 = CampProfile.New();
            m5.MaxThreat = 5;
            var fullArchives = CampProfile.New();
            fullArchives.Archives = 82;

            var legacyV5 = CampProfile.New();
            legacyV5.Version = 5;
            legacyV5.KnownRelics = 5;
            legacyV5.MaxThreat = 1;
            bool migratedV5 = legacyV5.Migrate();

            var engine = CreateEngine();
            var legacyRun = engine.Create(17, relicPool: 6);
            legacyRun.Version = 12;
            legacyRun.EngineItemPool = 0;
            legacyRun.Players[0].QueuedLoot = null;
            legacyRun.Players[0].MerchantOffers = null;
            legacyRun.Players[0].MerchantPrices = null;
            var loadV12 = engine.ValidateLoad(legacyRun);

            AssertAllEqual("Déblocage progressif reliques/objets moteurs et migrations",
                ("neuf.RelicPool", 3, fresh.RelicPool),
                ("neuf.EngineItemPool", 2, fresh.EngineItemPool),
                ("3runs.RelicPool", 4, runs3.RelicPool),
                ("3runs.EngineItemPool", 4, runs3.EngineItemPool),
                ("mi-parcours(34A).RelicPool", 5, mid.RelicPool),
                ("mi-parcours(34A).EngineItemPool", 6, mid.EngineItemPool),
                ("M1.RelicPool", 5, m1.RelicPool),
                ("M1.EngineItemPool", 6, m1.EngineItemPool),
                ("M2.RelicPool", 6, m2.RelicPool),
                ("M2.EngineItemPool", 8, m2.EngineItemPool),
                ("M3.RelicPool", 8, m3.RelicPool),
                ("M3.EngineItemPool", 9, m3.EngineItemPool),
                ("M4.RelicPool", 9, m4.RelicPool),
                ("M4.EngineItemPool", 10, m4.EngineItemPool),
                ("M5.RelicPool", 10, m5.RelicPool),
                ("M5.EngineItemPool", 10, m5.EngineItemPool),
                ("82A.RelicPool", 10, fullArchives.RelicPool),
                ("82A.EngineItemPool", 10, fullArchives.EngineItemPool),
                ("CampV5.Migrate", true, migratedV5),
                ("CampV5.Version", CampProfile.CurrentVersion, legacyV5.Version),
                ("CampV5.KnownEngineItems", 6, legacyV5.KnownEngineItems),
                ("RunV12.Load", true, loadV12.Success),
                ("RunV12.Version", RunEngine.CurrentVersion, legacyRun.Version),
                ("RunV12.EngineItemPool", 8, legacyRun.EngineItemPool));
        }

        [Test]
        public void TreasureAndMerchantOfferChoiceOfThreeAndDuoDisjoint()
        {
            var engine = CreateEngine(withRival: true);
            ulong seed = 42;
            var map = engine.Map(seed);
            var treasureCol = map.Act(1).First(c => c.IsFork && c.Doors.Contains(RoomKind.Treasure));
            var merchantCol = map.Act(0).First(c => c.IsFork && c.Doors.Contains(RoomKind.Merchant));

            List<int> FindPath(int targetRound, int targetDoor)
            {
                var q = new Queue<(int r, int d, List<int> path)>();
                var seen = new HashSet<(int, int)> { (1, 0) };
                q.Enqueue((1, 0, new List<int>()));
                while (q.Count > 0)
                {
                    var (r, d, path) = q.Dequeue();
                    if (r == targetRound && d == targetDoor) return path;
                    if (r >= targetRound) continue;
                    foreach (int next in map[r].Exits(d))
                    {
                        if (!seen.Add((r + 1, next))) continue;
                        var nextPath = new List<int>(path) { next };
                        q.Enqueue((r + 1, next, nextPath));
                    }
                }
                throw new InvalidOperationException($"Aucun chemin vers R{targetRound} porte {targetDoor}");
            }

            RunState AdvanceTo(int players, MapColumn target, RoomKind kind)
            {
                int targetDoor = target.Doors.ToList().IndexOf(kind);
                var path = FindPath(target.Round, targetDoor);
                var s = engine.Create(seed, players, relicPool: RunEngine.TotalRelics, engineItemPool: RunEngine.TotalEngineItems);
                for (int i = 0; i < players; i++)
                    Assert.IsTrue(engine.Apply(s, new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = i, Round = 1, Slot = 0 }).Success);
                foreach (int door in path)
                {
                    if (s.Events.Pending != 0) Assert.IsTrue(engine.Apply(s, Command.Mystery(s.Round)).Success);
                    for (int i = 0; i < players; i++)
                    {
                        if (s.Players[i].RelicChoices.Length > 0)
                            Assert.IsTrue(engine.Apply(s, new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = i, Round = s.Round, Slot = 0 }).Success);
                        while (s.Players[i].Loot.Count > 0)
                            Assert.IsTrue(engine.Apply(s, Command.ChooseLoot(i, s.Round, 0)).Success);
                        while (s.Players[i].Chest.Count > 2)
                            Assert.IsTrue(engine.Apply(s, Command.DiscardItem(i, s.Round, s.Players[i].Chest[0].InstanceId)).Success);
                        s.Players[i].Lueurs = 40;
                        Assert.IsTrue(engine.Apply(s, Command.ChooseDoor(i, s.Round, door)).Success);
                        Assert.IsTrue(engine.Apply(s, Command.Ready(i, s.Round)).Success);
                    }
                    if (s.Phase == RunPhase.Preparation) continue;
                    var setup = engine.BuildCombatSetup(s);
                    var win = CombatSimulator.Run(new CombatSetup(
                        setup.Placements.Where(p => p.Side == CombatSide.Player)
                            .Append(Place(Dummy("e", 1), CombatSide.Enemy, BoardRow.Front, 0)),
                        Seed, setup.Settings));
                    s.EnemyWeights = new[] { new EnemyWeight { Row = BoardRow.Front, Column = 0, Weight = 1, GrantsLoot = true } };
                    Assert.IsTrue(engine.ApplyCombatResult(s, win).Success);
                }
                return s;
            }

            // 1. Trésor Acte 2 en duo : 3 choix par siège, disjoints, et incluant une relique d'expédition.
            var trA = AdvanceTo(2, treasureCol, RoomKind.Treasure);
            var trB = AdvanceTo(2, treasureCol, RoomKind.Treasure);
            var loot0 = trA.Players[0].QueuedLoot.Count > 0 ? trA.Players[0].QueuedLoot : trA.Players[0].Loot;
            var loot1 = trA.Players[1].QueuedLoot.Count > 0 ? trA.Players[1].QueuedLoot : trA.Players[1].Loot;
            var allTreasure = loot0.Concat(loot1).ToArray();
            var trJson = JsonUtility.ToJson(trA);
            var trCopy = JsonUtility.FromJson<RunState>(trJson);
            Assert.AreEqual(Visit.Treasure, VisitFlow.Next(trA, RoomKind.Treasure, 0, true));
            Assert.AreEqual(Visit.Treasure, VisitFlow.Next(trCopy, RoomKind.Treasure, 1, false));
            AssertAllEqual("Trésor Acte 2 duo (1 parmi 3 disjoint + déterminisme + sauvegarde)",
                ("loot0.Count", 3, loot0.Count),
                ("loot1.Count", 3, loot1.Count),
                ("duo.Disjoint", 6, allTreasure.Distinct().Count()),
                ("loot0.HasRelicOffer", true, loot0.Any(id => RunEngine.TryParseRelicOffer(id, out _))),
                ("loot1.HasRelicOffer", true, loot1.Any(id => RunEngine.TryParseRelicOffer(id, out _))),
                ("determinisme", string.Join(",", allTreasure), string.Join(",",
                    (trB.Players[0].QueuedLoot.Count > 0 ? trB.Players[0].QueuedLoot : trB.Players[0].Loot)
                    .Concat(trB.Players[1].QueuedLoot.Count > 0 ? trB.Players[1].QueuedLoot : trB.Players[1].Loot))),
                ("reload.Valid", true, engine.ValidateLoad(trCopy).Success));

            // 2. Marchand Acte 1 en duo : 3 offres (4/7/12), disjointes, achat individuel, max 1 relique/acte.
            var mA = AdvanceTo(2, merchantCol, RoomKind.Merchant);
            var mB = AdvanceTo(2, merchantCol, RoomKind.Merchant);
            var p0 = mA.Players[0];
            var p1 = mA.Players[1];
            var allMerchant = p0.MerchantOffers.Concat(p1.MerchantOffers).ToArray();
            int beforeGold = p0.Lueurs;
            int beforeRelics = p0.ExpeditionRelics.Count;
            var buy0 = engine.Apply(mA, Command.BuyMerchantSlot(0, mA.Round, 0));
            var buy2 = engine.Apply(mA, Command.BuyMerchantSlot(0, mA.Round, 2));
            var buy2Again = engine.Apply(mA, Command.BuyMerchantSlot(0, mA.Round, 2));
            var mCopy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(mA));
            Assert.AreEqual(Visit.Merchant, VisitFlow.Next(mA, RoomKind.Merchant, 0, true));
            Assert.AreEqual(Visit.Merchant, VisitFlow.Next(mCopy, RoomKind.Merchant, 1, false));

            AssertAllEqual("Marchand duo (3 offres 4/7/12 disjointes + achats + limite acte)",
                ("p0.Offers.Length", 3, p0.MerchantOffers.Length),
                ("p1.Offers.Length", 3, p1.MerchantOffers.Length),
                ("duo.Disjoint", 6, allMerchant.Distinct().Count()),
                ("p0.Prices", "4,7,12", string.Join(",", p0.MerchantPrices)),
                ("p1.Prices", "4,7,12", string.Join(",", p1.MerchantPrices)),
                ("determinisme", string.Join(",", allMerchant), string.Join(",", mB.Players[0].MerchantOffers.Concat(mB.Players[1].MerchantOffers))),
                ("buy0.Success", true, buy0.Success),
                ("buy2.Success", true, buy2.Success),
                ("buy2Again.Success", false, buy2Again.Success),
                ("p0.GoldSpent", 16, beforeGold - p0.Lueurs),
                ("p0.RelicsGained", 1, p0.ExpeditionRelics.Count - beforeRelics),
                ("p0.MerchantRelicAct", 1, p0.MerchantRelicAct),
                ("reload.Valid", true, engine.ValidateLoad(mCopy).Success));
        }

        [Test]
        public void FourNewExpeditionRelicsChangeAnnouncedRules()
        {
            // 1. Clou de cercueil : renvoie 40 % du bouclier (3..30) avant absorption, plafonné à 15 % sur boss.
            var tank = Unit("tank", 200, 1, 3);
            var attacker = Unit("att", 200, 10, 6);
            var nailNoRelic = Fight(new[] { tank }, new[] { attacker },
                modifiers: new[] { new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 50) });
            var nailActive = Fight(new[] { tank }, new[] { attacker },
                relics: new[] { ExpeditionRelic.CoffinNail },
                modifiers: new[] { new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 50) });
            var nailBoss = Fight(new[] { tank }, new[] { Unit("orsolf", 100, 10, 6) },
                relics: new[] { ExpeditionRelic.CoffinNail },
                modifiers: new[] { new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 100) });
            int reflectDmg = nailActive.Events.FirstOrDefault(e => e.Type == CombatEventType.Damage && e.Actor == 0 && e.Target == 1 && e.Time == 20).Value;
            int bossReflectDmg = nailBoss.Events.FirstOrDefault(e => e.Type == CombatEventType.Damage && e.Actor == 0 && e.Target == 1 && e.Time == 20).Value;

            // 2. Compas d'arpenteur : +1 case Autel/Pierre runique, Autel doublé (+40 %), Brume 2 charges, Ronces 4 dégâts.
            var eng = CreateEngine();
            var sPlain = eng.Create(77, relicPool: RunEngine.TotalRelics);
            Assert.IsTrue(eng.Apply(sPlain, new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = 0, Round = 1, Slot = 0 }).Success);
            int baseTerrainCount = eng.TerrainFor(sPlain).Length;
            sPlain.Players[0].ExpeditionRelics.Add(ExpeditionRelic.SurveyorCompass);
            var compassTerrain = eng.TerrainFor(sPlain);
            var striker = Unit("striker", 100, 10, 6);
            var altarPlain = Fight(new[] { striker }, new[] { Dummy("mur", 200) },
                terrain: new[] { new TerrainCell(CombatSide.Player, BoardRow.Front, 0, TerrainKind.Altar) });
            var altarCompass = Fight(new[] { striker }, new[] { Dummy("mur", 200) },
                relics: new[] { ExpeditionRelic.SurveyorCompass },
                terrain: new[] { new TerrainCell(CombatSide.Player, BoardRow.Front, 0, TerrainKind.Altar) });
            var mistCompass = Fight(new[] { striker }, new[] { Unit("e", 200, 10, 6) },
                relics: new[] { ExpeditionRelic.SurveyorCompass },
                terrain: new[] { new TerrainCell(CombatSide.Player, BoardRow.Front, 0, TerrainKind.Mist) });

            // 3. Givre d'horloge : Stun/Gel/Slow -> 6 dégâts bruts (ignore armure) + -10 mana ; FrostWard = 1 action.
            var stunner = Unit("stunner", 100, 2, 6, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.Stun(15)));
            var freezer = Unit("freezer", 100, 2, 6, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.Lasting(EffectKind.Freeze, 1, 3)));
            var armoredEnemy = Unit("arm", 100, 1, 3, armor: 8, maxMana: 60, startingMana: 30);
            var frostStun = Fight(new[] { stunner }, new[] { armoredEnemy }, relics: new[] { ExpeditionRelic.ClockworkFrost }, timeLimit: 60);
            var frostFreeze = Fight(new[] { freezer }, new[] { Unit("e", 100, 1, 6, maxMana: 60, startingMana: 20) },
                relics: new[] { ExpeditionRelic.ClockworkFrost }, timeLimit: 120);
            int frostRawDmg = frostStun.Events.FirstOrDefault(e => e.Type == CombatEventType.Damage && e.Actor == 0 && e.Target == 1).Value;
            int frostDrain = frostStun.Events.FirstOrDefault(e => e.Type == CombatEventType.ManaChanged && e.Actor == 0 && e.Target == 1).Value;
            int frostWardDuration = frostFreeze.Events.FirstOrDefault(e => e.Type == CombatEventType.EffectApplied && e.Value == (int)EffectKind.FrostWard).Value2;

            // 4. Cloche des revenants : vente -> +1 relance gratuite (max 2) et +1 ATQ / +4 PV (x2 si ★★, max 4 ventes) sur le plus à gauche.
            var bellState = eng.Create(11, relicPool: RunEngine.TotalRelics);
            bellState.Players[0].RelicChoices = Array.Empty<ExpeditionRelic>();
            bellState.Players[0].ExpeditionRelics.Add(ExpeditionRelic.RevenantBell);
            bellState.Players[0].Lueurs = 20;
            var u1 = new RunUnit { Id = "thierry", InstanceId = bellState.NextUnitId++, OnBench = true, Stars = 1 };
            var u2 = new RunUnit { Id = "haraald", InstanceId = bellState.NextUnitId++, OnBench = true, Stars = 2 };
            bellState.Players[0].Units.AddRange(new[] { u1, u2 });
            bellState.Reserve.Single(x => x.Id == "thierry").Remaining -= 1;
            bellState.Reserve.Single(x => x.Id == "haraald").Remaining -= 3;
            Assert.IsTrue(eng.Apply(bellState, Command.Sell(0, 1, u1.InstanceId)).Success);
            Assert.IsTrue(eng.Apply(bellState, Command.Sell(0, 1, u2.InstanceId)).Success);
            int goldBeforeFreeRoll = bellState.Players[0].Lueurs;
            Assert.IsTrue(eng.Apply(bellState, Command.Reroll(0, 1)).Success);
            var bellSetup = eng.BuildCombatSetup(bellState, new[] { new RunEnemy(Place(Dummy("e", 50), CombatSide.Enemy, BoardRow.Front, 0), 1) });
            var heroMod = bellSetup.StartModifiers.First(m => m.Side == CombatSide.Player && m.Column == 0);

            AssertAllEqual("Les 4 dernières reliques d'expédition modifient la règle annoncée",
                ("CoffinNail.ReflectNoRelic", 0, nailNoRelic.Events.Count(e => e.Type == CombatEventType.Damage && e.Actor == 0 && e.Target == 1 && e.Time == 20)),
                ("CoffinNail.Reflect50Shield(30%)", 15, reflectDmg),
                ("CoffinNail.BossCap15%Of100", 15, bossReflectDmg),
                ("SurveyorCompass.ExtraCellCount", baseTerrainCount + 1, compassTerrain.Length),
                ("SurveyorCompass.ExtraCellKindValid", true, compassTerrain.Last().Kind is TerrainKind.Altar or TerrainKind.Rune),
                ("SurveyorCompass.AltarPlain(120%)", 12, HitsBy(altarPlain, 0)[0].Value),
                ("SurveyorCompass.AltarDoubled(140%)", 14, HitsBy(altarCompass, 0)[0].Value),
                ("SurveyorCompass.MistCharges", 2, mistCompass.Events.First(e => e.Type == CombatEventType.StatusApplied && e.Value == (int)CombatStatus.HitNegation).Value2),
                ("ClockworkFrost.StunRawDmgIgnoreArmor", 6, frostRawDmg),
                ("ClockworkFrost.StunManaDrain", -10, frostDrain),
                ("ClockworkFrost.FrostWardReducedTo1", 1, frostWardDuration),
                ("RevenantBell.FreeRollCost", 0, goldBeforeFreeRoll - bellState.Players[0].Lueurs),
                ("RevenantBell.RemainingFreeRolls", 0, bellState.Players[0].BonusFreeRolls),
                ("RevenantBell.AttackBuff(1+2)", 3, heroMod.Attack),
                ("RevenantBell.HealthBuff(4+8)", 12, heroMod.MaxHealth));
        }

        [Test]
        public void AllTenEngineItemsChangeAnnouncedRules()
        {
            // 1. Dard d'alambic : +2 Poison/Offensif, et Marque à >= 5 doses.
            var dartFight = Fight(new[] { Unit("a", 100, 4, 6) }, new[] { Dummy("mur", 200) },
                modifiers: new[] { WithItem(BoardRow.Front, 0, "dard") }, timeLimit: 100);
            bool dartPoison = dartFight.Events.Any(e => e.Type == CombatEventType.EffectApplied && e.Value == (int)EffectKind.Poison);
            bool dartMark = dartFight.Events.Any(e => e.Type == CombatEventType.EffectApplied && e.Value == (int)EffectKind.Mark);

            // 2. Clochette de rebond : mort alliée -> +15 mana et +2 ATQ (max 8).
            var bellFight = Fight(new[] { Unit("porteur", 200, 4, 3, maxMana: 100), Unit("sac", 1, 1, 3) },
                new[] { Unit("tueur", 200, 10, 6, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyAll, SkillEffect.Damage(100))) },
                modifiers: new[] { WithItem(BoardRow.Front, 0, "clochette") }, timeLimit: 60);
            bool reboundMana = bellFight.Events.Any(e => e.Type == CombatEventType.ManaChanged && e.Actor == 1 && e.Target == 0 && e.Value == 15);
            bool reboundAtk = bellFight.Events.Any(e => e.Type == CombatEventType.StatChanged && e.Actor == 1 && e.Target == 0 && e.Value == 2 && e.Value2 == (int)UnitStat.Attack);

            // 3. Marteau d'égide : Offensif +50% bouclier (max +30) + sur-soin -> bouclier (max +40).
            var healer = Unit("soin", 100, 1, 6, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.AllyAll, SkillEffect.Heal(0, 20)));
            var hammerCarrier = Unit("marteau", 100, 5, 5);
            var hammerFight = Fight(new[] { hammerCarrier, healer }, new[] { Dummy("mur", 300) },
                modifiers: new[] { WithItem(BoardRow.Front, 0, "marteau_egide", shield: 20) }, timeLimit: 60);
            bool hammerOverhealShield = hammerFight.Events.Any(e => e.Type == CombatEventType.ShieldGained && e.Actor == 1 && e.Target == 0 && e.Value == 20);
            int hammerFirstHit = HitsBy(hammerFight, 0)[0].Value; // 5 ATQ + 50% de 40 bouclier (20 départ + 20 sur-soin au tic 20) = 25 !

            // 4. Botte de roque : déplacement -> réapplique terrain + +15 mana + +3 ATQ (max 5).
            var swapper = Unit("swap", 100, 4, 6, maxMana: 60, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.SwapRows(EffectScope.Self)));
            var bootFight = Fight(new[] { swapper }, new[] { Dummy("mur", 200) },
                modifiers: new[] { WithItem(BoardRow.Front, 0, "botte_roque") },
                terrain: new[] { new TerrainCell(CombatSide.Player, BoardRow.Back, 0, TerrainKind.Mist) }, timeLimit: 50);
            bool bootMana = bootFight.Events.Any(e => e.Type == CombatEventType.ManaChanged && e.Target == 0 && e.Value == 15);
            bool bootAtk = bootFight.Events.Any(e => e.Type == CombatEventType.StatChanged && e.Target == 0 && e.Value == 3 && e.Value2 == (int)UnitStat.Attack);
            bool bootMist = bootFight.Events.Any(e => e.Type == CombatEventType.StatusApplied && e.Target == 0 && e.Value == (int)CombatStatus.HitNegation);

            // 5. Cendre vive : Brûlure cumule (max 5 charges, 15) et ignore moitié de l'armure.
            var burner = Unit("pyro", 100, 2, 6, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.Lasting(EffectKind.Burn, 4, 3)));
            var emberTarget = Unit("arm", 200, 1, 2, armor: 4);
            var emberPlain = Fight(new[] { burner }, new[] { emberTarget }, timeLimit: 80);
            var emberItem = Fight(new[] { burner }, new[] { emberTarget }, modifiers: new[] { WithItem(BoardRow.Front, 0, "cendre_vive") }, timeLimit: 80);
            int plainBurnTick = -emberPlain.Events.First(e => e.Type == CombatEventType.EffectTick && e.Value == (int)EffectKind.Burn).Value2; // max(1, 4-4) = 1
            int itemBurnTick = -emberItem.Events.First(e => e.Type == CombatEventType.EffectTick && e.Value == (int)EffectKind.Burn).Value2; // 2 charges (4+4=8) - (4-2)=2 -> 6 !

            // 6. Rouage de survitesse : Ultime -> Hâte +30 % et voisin de colonne avancé de 4 tics.
            var ultCaster = Unit("ult", 100, 5, 6, maxMana: 50, startingMana: 50,
                ultimate: Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(100)));
            var colMate = Unit("mate", 100, 5, 3); // délai normal 40
            var gearPlain = Fight(new[] { ultCaster, Unit("p1", 100, 1, 3), Unit("p2", 100, 1, 3), Unit("p3", 100, 1, 3), Unit("p4", 100, 1, 3), colMate },
                new[] { Dummy("mur", 300) }, timeLimit: 80);
            var gearItem = Fight(new[] { ultCaster, Unit("p1", 100, 1, 3), Unit("p2", 100, 1, 3), Unit("p3", 100, 1, 3), Unit("p4", 100, 1, 3), colMate },
                new[] { Dummy("mur", 300) }, modifiers: new[] { WithItem(BoardRow.Front, 0, "rouage") }, timeLimit: 80);
            bool gearHaste = gearItem.Events.Any(e => e.Type == CombatEventType.EffectApplied && e.Target == 0 && e.Value == (int)EffectKind.Haste);
            long matePlainTurn = gearPlain.Events.First(e => e.Type == CombatEventType.TurnStarted && e.Actor == 5).Time;
            long mateGearTurn = gearItem.Events.First(e => e.Type == CombatEventType.TurnStarted && e.Actor == 5).Time;

            // 7. Prisme d'écho : assistance -> +20 mana au partenaire + duplique effet secondaire sur 1 voisin orthogonal.
            var earthCaster = new UnitDefinition("e", "e", Race.None, Element.Earth, 100, 10, 6, maxMana: 50, startingMana: 50,
                ultimate: Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(100)));
            var gravPartner = new UnitDefinition("g", "g", Race.None, Element.Gravity, 100, 2, 3, maxMana: 60);
            var echoFight = Fight(new[] { earthCaster, gravPartner }, new[] { Dummy("e0", 200), Dummy("e1", 200) },
                modifiers: new[] { WithItem(BoardRow.Front, 1, "prisme_echo") }, timeLimit: 50);
            bool echoPartnerMana = echoFight.Events.Any(e => e.Type == CombatEventType.ManaChanged && e.Target == 1 && e.Value == 20);
            int echoStunTargets = echoFight.Events.Where(e => e.Type == CombatEventType.Stunned).Select(e => e.Target).Distinct().Count();

            // 8. Balance dorée : +1 ATQ / +4 PV par 5 lueurs (max +12/+48) et +1 lueur par ennemi achevé (max +3).
            var runEng = CreateEngine();
            var scaleState = runEng.Create(15);
            scaleState.Players[0].Lueurs = 25; // 5 tranches -> +5 ATQ, +20 PV
            var scaleInst = new ItemInstance { InstanceId = scaleState.NextItemId++, Id = "balance_doree" };
            scaleState.Players[0].Units[0].Items.Clear();
            scaleState.Players[0].Units[0].Items.Add(scaleInst);
            var scaleWave = new[]
            {
                new RunEnemy(Place(Dummy("k1", 1), CombatSide.Enemy, BoardRow.Front, 0), 1, grantsLoot: false),
                new RunEnemy(Place(Dummy("k2", 1), CombatSide.Enemy, BoardRow.Front, 1), 1, grantsLoot: false)
            };
            var scaleSetup = runEng.BuildCombatSetup(scaleState, scaleWave);
            var scaleMod = scaleSetup.StartModifiers.First(m => m.Side == CombatSide.Player && m.Column == 0);
            Assert.IsTrue(runEng.Apply(scaleState, Command.Ready(0, 1)).Success);
            int goldBeforeRes = scaleState.Players[0].Lueurs;
            var scaleRes = CombatSimulator.Run(scaleSetup);
            Assert.IsTrue(runEng.ApplyCombatResult(scaleState, scaleRes).Success);
            // Comparer avec même état sans Balance dorée pour isoler la prime d'achèvement (+2 lueurs).
            var plainScaleState = runEng.Create(15);
            plainScaleState.Players[0].Lueurs = 25;
            plainScaleState.Players[0].Units[0].Items.Clear();
            var plainScaleSetup = runEng.BuildCombatSetup(plainScaleState, scaleWave);
            Assert.IsTrue(runEng.Apply(plainScaleState, Command.Ready(0, 1)).Success);
            Assert.IsTrue(runEng.ApplyCombatResult(plainScaleState, CombatSimulator.Run(plainScaleSetup)).Success);
            int scaleExtraGold = scaleState.Players[0].Lueurs - plainScaleState.Players[0].Lueurs;

            // 9. Siphon d'encre : 50 % du mana drainé/volé -> dégâts directs (max 30) et bouclier.
            var drainer = Unit("drain", 100, 2, 6, offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.ManaDrain(20)));
            var siphonFight = Fight(new[] { drainer }, new[] { Unit("m", 100, 1, 3, maxMana: 50, startingMana: 40) },
                modifiers: new[] { WithItem(BoardRow.Front, 0, "siphon_encre") }, timeLimit: 40);
            int siphonDmg = siphonFight.Events.FirstOrDefault(e => e.Type == CombatEventType.Damage && e.Actor == 0 && e.Target == 1).Value;
            int siphonShield = siphonFight.Events.FirstOrDefault(e => e.Type == CombatEventType.ShieldGained && e.Actor == 0 && e.Target == 0).Value;

            // 10. Cachet de cire caméléon : emprunte l'élément du voisin de colonne (synergie + Combinaison d'Ultime).
            var camState = runEng.Create(15);
            var hero = camState.Players[0].Units[0]; // Auron Céleste en (Front, 0)
            var carrier = new RunUnit { Id = "crocs", InstanceId = camState.NextUnitId++, Row = BoardRow.Back, Column = 0 }; // Flamme en (Back, 0) -> emprunte Céleste d'Auron !
            carrier.Items.Add(new ItemInstance { InstanceId = camState.NextItemId++, Id = "cachet_cameleon" });
            camState.Players[0].Units.Add(carrier);
            Element borrowed = runEng.BorrowedElement(camState, carrier, 0);
            var camSetup = runEng.BuildCombatSetup(camState, new[] { new RunEnemy(Place(Dummy("e", 500), CombatSide.Enemy, BoardRow.Front, 0), 1) });
            var camMod = camSetup.StartModifiers.First(m => m.Side == CombatSide.Player && m.Row == BoardRow.Back && m.Column == 0);
            // En combat : un porteur Neutre qui emprunte Gravité déclenche Éboulement avec un allié Terre !
            var neutralWithCam = new UnitDefinition("cam", "cam", Race.None, Element.None, 100, 10, 6, maxMana: 50, startingMana: 50,
                ultimate: Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(100)));
            var earthAlly = new UnitDefinition("terre", "terre", Race.None, Element.Earth, 100, 2, 3);
            var camComboFight = Fight(new[] { neutralWithCam, earthAlly }, new[] { Dummy("mur", 200) },
                modifiers: new[] { WithItem(BoardRow.Front, 0, "cachet_cameleon", bonusElement: Element.Gravity) }, timeLimit: 40);
            bool camComboTriggered = camComboFight.Events.Any(e => e.Type == CombatEventType.Combo && e.Value == (int)UltimateCombo.Eboulement);

            AssertAllEqual("Les 10 objets moteurs modifient bien la règle annoncée",
                ("1.Dard.Poison", true, dartPoison),
                ("1.Dard.MarkAt5", true, dartMark),
                ("2.Clochette.Mana", true, reboundMana),
                ("2.Clochette.Attack", true, reboundAtk),
                ("3.Marteau.OverhealShield", true, hammerOverhealShield),
                ("3.Marteau.FirstHit(5+20)", 25, hammerFirstHit),
                ("4.Botte.Mana", true, bootMana),
                ("4.Botte.Attack", true, bootAtk),
                ("4.Botte.NoArrivalMist", false, bootMist),
                ("5.Cendre.PlainBurnTick", 1, plainBurnTick),
                ("5.Cendre.StackedHalfArmorTick(3x4-2)", 10, itemBurnTick),
                ("6.Rouage.Haste", true, gearHaste),
                ("6.Rouage.MateAdvance(40->36)", matePlainTurn - 4, mateGearTurn),
                ("7.Prisme.PartnerMana20", true, echoPartnerMana),
                ("7.Prisme.DuplicateStunTo2Targets", 2, echoStunTargets),
                ("8.Balance.StartAttack(+4)", 4, scaleMod.Attack),
                ("8.Balance.StartHealth(+12)", 12, scaleMod.MaxHealth),
                ("8.Balance.KillGold(+2)", 2, scaleExtraGold),
                ("9.Siphon.DirectDmg(50%of20)", 10, siphonDmg),
                ("9.Siphon.Shield(50%of20)", 10, siphonShield),
                ("10.Cameleo.BorrowedCelestial", Element.Celestial, borrowed),
                ("10.Cameleo.CelestialHalo2Shield(10)", 10, camMod.Shield),
                ("10.Cameleo.ComboEboulement", true, camComboTriggered));
        }

        [Test]
        public void LotOneRelicIconsExistOnDiskWithValidPngAndMeta()
        {
            var expected = new[]
            {
                (ExpeditionRelic.SootFuse, "soot_fuse"),
                (ExpeditionRelic.MadPendulum, "mad_pendulum"),
                (ExpeditionRelic.CollectorPurse, "collector_purse"),
                (ExpeditionRelic.CrackedVial, "cracked_vial"),
                (ExpeditionRelic.GromvirWhistle, "gromvir_whistle"),
                (ExpeditionRelic.SplitMirror, "split_mirror")
            };
            var issues = new List<string>();
            foreach (var (relic, file) in expected)
            {
                string expectedRes = "Manor/Relics/" + file;
                string actualRes = PrototypeGlyphs.RelicIconPath(relic);
                if (actualRes != expectedRes)
                    issues.Add($"{relic}: chemin attendu={expectedRes} obtenu={actualRes ?? "<null>"}");
                string pngPath = Path.Combine("Assets", "_Project", "Art", "UI", "Resources", "Manor", "Relics", file + ".png");
                if (!File.Exists(pngPath))
                {
                    issues.Add($"{relic}: PNG absent ({pngPath})");
                    continue;
                }
                var bytes = File.ReadAllBytes(pngPath);
                if (bytes.Length < 24 || bytes[0] != 0x89 || bytes[1] != 0x50 || bytes[2] != 0x4E || bytes[3] != 0x47)
                {
                    issues.Add($"{relic}: signature PNG invalide");
                    continue;
                }
                int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
                int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
                byte colorType = bytes[25];
                if (w != 64 || h != 64 || colorType != 6)
                    issues.Add($"{relic}: attendu=64x64 RGBA(6) obtenu={w}x{h} colorType={colorType}");
                string metaPath = pngPath + ".meta";
                if (!File.Exists(metaPath))
                    issues.Add($"{relic}: .meta absent ({metaPath})");
                else
                {
                    string meta = File.ReadAllText(metaPath);
                    if (!meta.Contains("filterMode: 0") || !meta.Contains("enableMipMap: 0") || !meta.Contains("textureCompression: 0"))
                        issues.Add($"{relic}: .meta sans Point/NoMip/Uncompressed");
                }
            }
            Assert.IsEmpty(issues, "Vérification des icônes de reliques :\n" + string.Join("\n", issues));
        }
    }
}
