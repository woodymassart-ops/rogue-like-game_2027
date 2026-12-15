using System;
using System.Linq;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Gameplay.Combat
{
    internal sealed partial class CombatRun
    {
        private const int MaxChainDepth = 16;
        private int _chain, _chainAction = -1, _whistles, _echoes, _enemyTurns;
        private int _fires, _transfers, _thorns, _frosts;
        private const int MaxReactions = 64;
        private bool _indirect;

        private bool Has(CombatUnit unit, ExpeditionRelic relic)
        {
            if (unit.Side != CombatSide.Player || _rules.Relics.Length == 0) return false;
            while (unit.IsSummon && unit.SummonerId >= 0) unit = _units[unit.SummonerId];
            int seat = Owner(unit);
            return seat < _rules.Relics.Length && Array.IndexOf(_rules.Relics[seat], relic) >= 0;
        }

        private int Floor(CombatUnit u) => Has(u, ExpeditionRelic.MadPendulum) ? 5 : _settings.MinimumDelay;

        private void Pendulum(CombatUnit u)
        {
            if (u.Side != CombatSide.Player) _enemyTurns++;
            else if (Has(u, ExpeditionRelic.MadPendulum))
            {
                if (u.LastEnemyTurn == _enemyTurns)
                    u.PendulumAttack = Math.Min(20, u.PendulumAttack + 2);
                u.LastEnemyTurn = _enemyTurns;
            }
        }

        private void RememberDeath(CombatUnit u, int killer)
        {
            if (u.Side != CombatSide.Player)
            {
                foreach (var e in u.Effects)
                {
                    if (e.Kind == EffectKind.Burn && Has(e.Source, ExpeditionRelic.SootFuse)) u.DyingBurn = e;
                    if (e.Kind == EffectKind.Poison && Has(e.Source, ExpeditionRelic.CrackedVial)) u.DyingPoison = e;
                }
            }
            else if (u.IsSummon && Has(u, ExpeditionRelic.GromvirWhistle))
                u.Killer = killer >= 0 ? _units[killer] : u;
        }

        private bool NextChain()
        {
            if (_chainAction != _actionIndex) { _chainAction = _actionIndex; _chain = 0; }
            return ++_chain <= MaxChainDepth;
        }

        private void ReflectShield(CombatUnit attacker, CombatUnit defender)
        {
            if (attacker == null || attacker == defender || attacker.Side == defender.Side || !attacker.IsAlive ||
                defender.Shield <= 0 || _indirect || !Has(defender, ExpeditionRelic.CoffinNail)) return;
            if (_thorns >= MaxReactions || !NextChain()) return;
            _thorns++;
            int reflect = Math.Min(18, Math.Max(2, defender.Shield * 30 / 100));
            _indirect = true;
            ApplyDamage(defender.Id, attacker, reflect, true, CombatEventFlags.None);
            _indirect = false;
        }

        private void ApplyClockworkFrost(CombatUnit source, CombatUnit target)
        {
            if (source == null || target == null || source.Side == target.Side || !target.IsAlive ||
                _indirect || !Has(source, ExpeditionRelic.ClockworkFrost)) return;
            if (_frosts >= MaxReactions || !NextChain()) return;
            _frosts++;
            _indirect = true;
            ApplyDamage(source.Id, target, 6, true, CombatEventFlags.None);
            _indirect = false;
            if (target.IsAlive) ChangeMana(source, target, -10);
        }

        private void ApplyInkSiphon(CombatUnit source, CombatUnit target, int drained)
        {
            if (drained <= 0 || source == null || target == null || source == target ||
                source.Side == target.Side || !source.HasRule(ItemRule.InkSiphon)) return;
            int value = Math.Min(30, drained / 2);
            if (value <= 0) return;
            if (target.IsAlive) ApplyDamage(source.Id, target, value, true, CombatEventFlags.None);
            if (source.IsAlive)
            {
                source.Shield = ClampToInt((long)source.Shield + value);
                Emit(CombatEventType.ShieldGained, source.Id, source.Id, value, 0, source.Shield);
            }
        }

        private bool AnyReboundBell(CombatSide side)
        {
            foreach (var u in _units)
                if (u.IsAlive && u.Side == side && u.HasRule(ItemRule.ReboundBell) && u.ReboundTriggers < 8)
                    return true;
            return false;
        }

        private bool AnyCastlingBoot()
        {
            foreach (var u in _units)
                if (u.IsAlive && u.HasRule(ItemRule.CastlingBoot))
                    return true;
            return false;
        }

        private void OnUnitMoved(CombatUnit moved)
        {
            if (!AnyCastlingBoot()) return;
            if (moved != null && moved.IsAlive)
            {
                TerrainKind arrival = TerrainKind.None;
                foreach (var cell in _rules.Terrain)
                    if (cell.Side == moved.Side && cell.Row == moved.Row && cell.Column == moved.Column)
                    {
                        arrival = cell.Kind;
                        break;
                    }
                moved.Terrain = arrival;
                ApplyArrivalTerrain(moved, arrival);
            }
            foreach (var u in _units)
            {
                if (!u.IsAlive || !u.HasRule(ItemRule.CastlingBoot) || u.CastlingTriggers >= 5) continue;
                u.CastlingTriggers++;
                ChangeMana(u, u, 15);
                u.AddModifier(UnitStat.Attack, 3, long.MaxValue, false);
                Emit(CombatEventType.StatChanged, u.Id, u.Id, 3, (int)UnitStat.Attack, 0);
            }
        }

        // La file des morts est itérative, y compris pour les doses qui débordent.
        private void ReactToDeath(CombatUnit dead)
        {
            foreach (var ally in _units)
            {
                if (ally == dead || !ally.IsAlive || ally.Side != dead.Side ||
                    !ally.HasRule(ItemRule.ReboundBell) || ally.ReboundTriggers >= 8) continue;
                ally.ReboundTriggers++;
                ChangeMana(dead, ally, 15);
                ally.AddModifier(UnitStat.Attack, 2, long.MaxValue, false);
                Emit(CombatEventType.StatChanged, dead.Id, ally.Id, 2, (int)UnitStat.Attack, 0);
            }
            if (dead.Killer == null && dead.DyingBurn == null && dead.DyingPoison == null) return;
            if (!NextChain()) return;
            if (dead.DyingBurn is LastingEffect burn && _fires++ < MaxReactions)
            {
                foreach (var n in _units)
                    if (n.IsAlive && n.Side == dead.Side && Targeting.AreOrthogonalNeighbours(dead, n))
                        ApplyLasting(burn.Source, n, SkillEffect.Lasting(EffectKind.Burn, Math.Min(15, burn.Power + 2), 2));
                if (burn.Source.IsAlive) ChangeMana(burn.Source, burn.Source, 25);
            }
            _indirect = true;
            if (dead.DyingPoison is LastingEffect poison && _transfers++ < MaxReactions)
            {
                var next = _units.Where(u => u.IsAlive && u.Side == dead.Side)
                    .OrderBy(u => Math.Abs(u.Column - dead.Column) + (u.Row == dead.Row ? 0 : 1)).FirstOrDefault();
                if (next != null)
                {
                    int excess = poison.Power + (next.Effects.Find(e => e.Kind == EffectKind.Poison)?.Power ?? 0) - 10;
                    ApplyLasting(poison.Source, next, SkillEffect.Lasting(EffectKind.Poison, poison.Power, 3));
                    if (excess > 0) ApplyDamage(poison.Source.Id, next, excess * 6, true, CombatEventFlags.None);
                }
            }
            if (dead.Killer != null && _whistles++ < 3)
            {
                foreach (var enemy in _units)
                    if (enemy.Side != dead.Side && enemy.IsAlive && dead.Killer.Side == enemy.Side &&
                        (enemy == dead.Killer || Targeting.AreOrthogonalNeighbours(dead.Killer, enemy)))
                        ApplyDamage(dead.Id, enemy, 10, true, CombatEventFlags.None);
                var gift = _units.Where(u => u.Side == dead.Side).SelectMany(u => u.DeathSkills)
                    .FirstOrDefault(s => s.Name == "Peuple gobelin");
                if (gift != null)
                    foreach (var ally in Allies())
                        if (Has(ally, ExpeditionRelic.GromvirWhistle)) ChangeMana(dead, ally, gift.Effects[0].Flat);
            }
            _indirect = false;
        }
    }
}
