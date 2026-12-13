using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Tests.EditMode.Data
{
    internal sealed class RivalArena
    {
        private readonly RunEngine _smart, _random;

        public RivalArena(GameDatabase db)
        {
            RunEngine Engine(RivalPolicy policy) => PrototypeManor.CreateEngine(db, 22,
                new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), policy: policy));
            _smart = Engine(RivalPolicy.Smart);
            _random = Engine(RivalPolicy.Random);
        }

        public IEnumerable<(int round, double score, long ticks)> Duel(ulong seed, int players)
        {
            // Aucun plateau humain à espionner. Même flux de boutique, stocks indépendants.
            RunState Start(RunEngine engine)
            {
                var state = engine.Create(seed, players);
                foreach (var player in state.Players) player.Units.Single().OnBench = true;
                engine.AdvanceRival(state, 21);
                // BuildCombatSetup exige deux camps. Seules les cellules ennemies seront reprises.
                foreach (var player in state.Players) player.Units.Single().OnBench = false;
                return state;
            }
            var smart = Start(_smart);
            var random = Start(_random);
            foreach (int round in new[] { 5, 9, 12, 16, 19, 21 })
            {
                smart.Round = random.Round = round;
                var a = _smart.BuildCombatSetup(smart);
                var b = _random.BuildCombatSetup(random);
                ulong combatSeed = (seed << 8) | (uint)round;
                foreach (bool swap in new[] { false, true })
                {
                    var result = CombatSimulator.Run(swap ? Match(b, a, combatSeed) : Match(a, b, combatSeed));
                    double score = result.Outcome == CombatOutcome.Draw ? .5 :
                        (result.Outcome == CombatOutcome.Victory) != swap ? 1 : 0;
                    yield return (round, score, result.EndTime);
                }
            }
        }

        private static CombatSetup Match(CombatSetup left, CombatSetup right, ulong seed)
        {
            // Réutiliser les bonus calculés par le moteur, avec des sources distinctes par camp.
            var units = left.Placements.Where(p => p.Side == CombatSide.Enemy)
                .Select(p => new UnitPlacement(p.Definition, CombatSide.Player, p.Row, p.Column));
            var bonuses = left.StartModifiers.Where(m => m.Side == CombatSide.Enemy)
                .Select(m => new CombatStartModifier(CombatSide.Player, m.Row, m.Column,
                mana: m.Mana, attack: m.Attack, armor: m.Armor, maxHealth: m.MaxHealth,
                equipment: m.Sources.Select(s => (s.instanceId + 1_000_000, s.effects)), capStartingMana: m.CapStartingMana));
            return new CombatSetup(units.Concat(right.Placements.Where(p => p.Side == CombatSide.Enemy)), seed, left.Settings,
                bonuses.Concat(right.StartModifiers.Where(m => m.Side == CombatSide.Enemy)));
        }
    }
}
