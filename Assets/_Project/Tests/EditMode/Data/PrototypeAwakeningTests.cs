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
        public void ThreeStarsAreReachableAtEveryCost()
        {
            CollectionAssert.AreEqual(new[] { 0, 14, 12, 11 }, PrototypeManor.ReserveCopies);
            var engine = PrototypeManor.CreateEngine(_database, finalRound: 22);
            // BALANCE §4.2 : sur 200 graines, 100 %, 100 % et 89 % ; ici 20 graines et un seuil prudent.
            foreach (var (target, rank) in new[] { ("thierry", 2), ("brok", 3), ("ignaf", 5) })
            {
                int reached = Enumerable.Range(1, 20).Count(seed => Hunt(engine, (ulong)seed * 7919UL, target, rank) > 0);
                Assert.GreaterOrEqual(reached, 12, $"{target} : ★★★ atteinte sur {reached} graines sur 20.");
            }
        }

        // Bot de BALANCE §4.2 : la moitié des lueurs part dans l'équipe, le reste chasse la cible. Round de la ★★★, ou 0.
        private static int Hunt(RunEngine engine, ulong seed, string target, int rank)
        {
            var state = engine.Create(seed);
            var p = state.Players[0];
            int cost = engine.GetCost(target);
            var mob = new UnitDefinition("mob", "mob", Race.None, Element.None, 1, 0, 1);
            while (state.Phase == RunPhase.Preparation)
            {
                int round = state.Round;
                p.Lueurs -= p.Lueurs / 2;
                while (p.Rank < rank && p.Lueurs >= p.UpgradeCost)
                    Assert.IsTrue(engine.Apply(state, Command.LevelUpOutpost(0, round)).Success);
                while (true)
                {
                    for (int i = 0; i < p.Offers.Length; i++)
                        if (p.Offers[i] == target && p.Lueurs >= cost)
                            Assert.IsTrue(engine.Apply(state, Command.Buy(0, round, i, target)).Success);
                    if (p.Units.Any(u => u.Id == target && u.Stars == 3)) return round;
                    if (p.Lueurs < cost + 1) break;
                    Assert.IsTrue(engine.Apply(state, Command.Reroll(0, round)).Success);
                }

                foreach (var unit in RunEngine.PendingAwakenings(p))
                    Assert.IsTrue(engine.Apply(state, Command.ChooseAwakening(0, round, unit.InstanceId, 0)).Success);
                if (p.RelicPending) Assert.IsTrue(engine.Apply(state, Command.ChooseRelic(0, round, Relic.AbyssalOrb)).Success);
                Assert.IsTrue(engine.Apply(state, Command.Ready(0, round)).Success);
                var enemy = new RunEnemy(new UnitPlacement(mob, CombatSide.Enemy, BoardRow.Front, 0), 1);
                var result = CombatSimulator.Run(engine.BuildCombatSetup(state, new[] { enemy }));
                Assert.IsTrue(engine.ApplyCombatResult(state, result).Success);
            }

            return 0;
        }
    }
}
