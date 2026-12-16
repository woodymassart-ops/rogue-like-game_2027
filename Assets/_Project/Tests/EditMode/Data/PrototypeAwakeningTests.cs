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
        public void EveryRecruitHasTwoWorkingAwakeningsAndATranscendence()
        {
            var engine = PrototypeManor.CreateEngine(_database);
            var recruits = _database.Entries.OfType<UnitData>().Where(u => u.Cost > 0).ToList();
            CollectionAssert.AreEquivalent(recruits.Select(u => u.Id), PrototypeAwakenings.UnitIds);
            var names = new HashSet<string>();
            foreach (var data in recruits)
            {
                var options = engine.AwakeningOptions(data.Id);
                Assert.AreEqual(2, options.Count, data.Id);
                var transcendence = engine.Transcendence(data.Id);
                Assert.AreEqual(SkillSlot.Ultimate, transcendence.Slot, data.Id);
                foreach (var awakening in options.Append(transcendence))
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
                    var unit = RunEngine.AtStars(data.ToDefinition(), stars, options[choice], transcendence);
                    var slot = options[choice].Slot == SkillSlot.Offensive ? unit.Offensive : unit.Defensive;
                    Assert.IsNotNull(slot, $"{data.Id} : {options[choice].Name} n'agit sur aucune compétence.");
                    if (stars == 3) Assert.IsNotNull(unit.Ultimate, data.Id);
                    Assert.AreSame(options[choice], unit.Awakening);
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
        public void GrantedSkillsStillUpgradeOccupiedSlots()
        {
            var engine = PrototypeManor.CreateEngine(_database);
            UnitDefinition Base(string id) => ((UnitData)_database.FindById(id)).ToDefinition();
            var nox = Base("nox");
            Assert.AreEqual(20, nox.Defensive.ManaCost);
            Assert.AreEqual(0, RunEngine.AtStars(nox, 2, engine.AwakeningOptions("nox")[1]).Defensive.ManaCost);

            var brikk = Base("brikk");
            var trap = RunEngine.AtStars(brikk, 3, transcendence: engine.Transcendence("brikk")).Ultimate;
            Assert.Greater(trap.Effects[0].Flat, RunEngine.AtStars(brikk, 3).Ultimate.Effects[0].Flat);
            Assert.AreEqual(50, trap.Effects[1].Flat);
            Assert.AreEqual(TargetRule.EnemyColumn, trap.Targeting);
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
        public void RotationKeepsAtMostSixRecruitsPerCost()
        {
            var engine = PrototypeManor.CreateEngine(_database, finalRound: 22);
            foreach (ulong seed in new ulong[] { 1, 2, 3 })
                foreach (var group in engine.Create(seed).Reserve.Where(x => engine.GetCost(x.Id) > 0).GroupBy(x => engine.GetCost(x.Id)))
                    Assert.AreEqual(System.Math.Min(group.Count(), RunEngine.RotationPerCost), group.Count(x => x.Remaining > 0), $"coût {group.Key}, graine {seed}");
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
