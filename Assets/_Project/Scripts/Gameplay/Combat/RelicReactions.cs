using System;
using System.Linq;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Gameplay.Combat
{
    internal sealed partial class CombatRun
    {
        private const int MaxChainDepth = 16;
        private int _chain, _chainAction = -1, _whistles, _echoes, _enemyTurns;
        private int _fires, _transfers;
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

        // La file des morts est itérative, y compris pour les doses qui débordent.
        private void ReactToDeath(CombatUnit dead)
        {
            if (dead.Killer == null && dead.DyingBurn == null && dead.DyingPoison == null) return;
            if (_chainAction != _actionIndex) { _chainAction = _actionIndex; _chain = 0; }
            if (++_chain > MaxChainDepth) return;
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
