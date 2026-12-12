using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        // Composition ennemie déjà placée et chiffrée, dans les coordonnées du moteur.
        public CombatSetup BuildCombatSetup(RunState state, IEnumerable<UnitPlacement> enemies)
        {
            var placements = new List<UnitPlacement>();
            foreach (var player in state.Players)
            {
                foreach (var unit in Ordered(player.Units.Where(x => !x.OnBench)))
                {
                    var definition = unit.Hero ? _hero : _catalog[unit.Id].Definition;
                    placements.Add(new UnitPlacement(AtStars(definition, unit.Stars),
                        CombatSide.Player, unit.Row, unit.Column));
                }
            }
            foreach (var enemy in enemies)
            {
                if (enemy.Side != CombatSide.Enemy) throw new ArgumentException("Camp ennemi attendu.", nameof(enemies));
                placements.Add(enemy);
            }
            return new CombatSetup(placements, Stream(state, "combat"),
                new CombatSettings(columns: state.Players.Length == 1 ? 4 : 6));
        }

        public static UnitDefinition AtStars(UnitDefinition unit, int stars)
        {
            if (stars < 1 || stars > 3) throw new ArgumentOutOfRangeException(nameof(stars));
            if (stars == 1) return unit;
            int factor = 1 << (stars - 1);

            SkillEffect ScaleEffect(SkillEffect effect)
            {
                int flat = effect.Flat * factor;
                switch (effect.Kind)
                {
                    case EffectKind.Damage: return SkillEffect.Damage(effect.Percent, flat, effect.Scope);
                    case EffectKind.Heal: return SkillEffect.Heal(effect.Percent, flat, effect.Scope);
                    case EffectKind.Shield: return SkillEffect.Shield(effect.Percent, flat, effect.Scope);
                    case EffectKind.Stun: return SkillEffect.Stun(effect.Flat + 10 * (stars - 1), effect.Scope);
                    case EffectKind.ManaSteal: return SkillEffect.ManaSteal(flat);
                    case EffectKind.ManaDrain: return SkillEffect.ManaDrain(flat, effect.Scope);
                    case EffectKind.Summon: return SkillEffect.Summon(AtStars(effect.SummonUnit, stars));
                    default: return effect;
                }
            }

            SkillDefinition ScaleSkill(SkillDefinition skill) => skill == null ? null :
                new SkillDefinition(skill.Name, skill.Trigger, skill.Targeting, skill.Effects.Select(ScaleEffect),
                    skill.ManaCost, skill.ThresholdNumerator, skill.ThresholdDenominator);

            return new UnitDefinition(unit.Id, unit.Name, unit.Race, unit.Element,
                unit.MaxHealth * factor, unit.Attack * factor, unit.Speed, unit.Armor,
                unit.MaxMana, unit.StartingMana, unit.CritChancePercent,
                ScaleSkill(unit.Offensive), ScaleSkill(unit.Defensive), ScaleSkill(unit.Ultimate),
                unit.ManaPerAttack, unit.ManaPerHitTaken);
        }

        public static int VeilLoss(int round, int survivingWeight, bool attenuated)
        {
            int basis = round < 6 ? 2 : round == 6 ? 4 : 6;
            int loss = Math.Min(round < 6 ? 8 : 10, basis + survivingWeight);
            return attenuated ? Math.Max(1, loss / 2) : loss;
        }

        // Les étoiles ne figurent pas dans CombatUnitInfo. Le Manoir n'a qu'un
        // ennemi promu (guerrier à 60 PV). Pour les autres compositions, fournir
        // les étoiles par case de départ via enemyStars.
        public CommandResult ApplyCombatResult(RunState state, CombatResult result,
            Func<CombatUnitInfo, int> enemyStars = null)
        {
            if (state == null || state.Phase != RunPhase.Combat || result == null)
                return new CommandResult("Aucun combat à résoudre.");

            int killed = 0;
            int weight = 0;
            foreach (var enemy in result.Units)
            {
                if (enemy.Side != CombatSide.Enemy || enemy.IsSummon) continue;
                string id = enemy.Definition.Id;
                if (!enemy.IsAlive)
                {
                    if (id != "petit-slime") killed++;
                    continue;
                }
                if (id == "varimas") continue;
                if (id == "ysold") weight += 3;
                else if (enemyStars != null) weight += enemyStars(enemy);
                else weight += id == "guerrier" && enemy.Definition.MaxHealth == 60 ? 2 : 1;
            }

            bool won = result.Outcome == CombatOutcome.Victory;
            state.Streak = won ? Math.Max(0, state.Streak) + 1 : Math.Min(0, state.Streak) - 1;
            if (!won)
            {
                int loss = VeilLoss(state.Round, weight, result.Outcome == CombatOutcome.Draw);
                state.Veil = Math.Max(0, state.Veil - loss);
            }
            if (state.Veil == 0 || (won && state.Round >= 7))
            {
                state.Phase = won ? RunPhase.Won : RunPhase.Lost;
                return new CommandResult(null);
            }

            bool eliteReward = won && state.Round == 6;
            if (eliteReward)
                foreach (var player in state.Players) player.RelicPending = true;
            state.Round++;
            Prepare(state, eliteReward ? 3 : Math.Min(3, killed / 2));
            return new CommandResult(null);
        }
    }
}
