using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Gameplay.Combat
{
    internal sealed partial class CombatRun
    {
        private readonly CombatSetup _rules;
        private CombatUnit _carrier;
        internal Action<CombatSide, BoardRow, int> Mark;
        private void MarkCell(CombatUnit unit)
        {
            if (unit != null && !unit.IsSummon) Mark?.Invoke(unit.Side, unit.StartRow, unit.StartColumn);
        }
        private readonly HashSet<Counter> _used = new HashSet<Counter>();
        private readonly HashSet<int> _legacy = new HashSet<int>();

        private IEnumerable<CombatUnit> Allies() => _units.Where(u => u.IsAlive && u.Side == CombatSide.Player);
        private static int Owner(CombatUnit u) => u.StartColumn / RunEngine.ColumnsPerPlayer;
        private bool Consume(Counter c) => _carrier != null && _carrier.IsAlive &&
            _rules.Counters.Contains(c) && _used.Add(c);

        private IEnumerable<CombatStartModifier> Gear(CombatUnit u) =>
            _startModifiers.Where(m => m.Side == u.Side && m.Row == u.StartRow && m.Column == u.StartColumn);

        private void Strip(CombatUnit u, int amount)
        {
            int removed = Math.Min(amount, u.Shield);
            if (removed == 0) return;
            u.Shield -= removed;
            Emit(CombatEventType.ShieldGained, -1, u.Id, -removed, 0, u.Shield);
        }

        private void OpenEncounter()
        {
            for (int i = 0; i < _rules.Pacts.Length; i++)
            {
                var team = Allies().Where(u => Owner(u) == i).OrderBy(u => u.Column);
                var back = team.FirstOrDefault(u => u.Row == BoardRow.Back);
                var front = team.FirstOrDefault(u => u.Row == BoardRow.Front);
                if (back != null && _rules.Pacts[i].Contains(Pact.Passage))
                    back.NoDefense = back.Passage = true;
                if (front != null && _rules.Pacts[i].Contains(Pact.Mask))
                {
                    Strip(front, front.Shield);
                    ApplyEffect(front, front, SkillEffect.Stealth(), SkillSlot.Offensive);
                }
            }
            if (_rules.Counters.Length == 0) return;
            _carrier = _units.Where(u => u.Side == CombatSide.Enemy)
                .OrderByDescending(u => u.Definition.Id is "orsolf" or "chandelier-mere" or "varimas" or "orelie").ThenByDescending(u => u.MaxHealth)
                .ThenBy(u => u.Row).ThenBy(u => u.Column).FirstOrDefault();
            MarkCell(_carrier);
            Trigger(0);
            ResolveDeaths();
            CheckEnd();
        }

        private void Trigger(int action)
        {
            if (action > 3 || _carrier == null || !_carrier.IsAlive) return;
            foreach (var c in _rules.Counters)
            {
                int when = c switch {
                    Counter.Hook => 1, Counter.Drain or Counter.Column or Counter.Tide => 2,
                    Counter.Pillory => 3, Counter.Devour or Counter.Toll => -1, _ => 0 };
                if (when != action || !Consume(c)) continue;
                var targets = new List<CombatUnit>();
                void Select(TargetRule rule) => Targeting.Select(SkillDefinition.BasicAttack(rule), _carrier, _units, targets, _time);
                void Apply(CombatUnit target, SkillEffect effect)
                {
                    if (target.Side == CombatSide.Player) MarkCell(target);
                    ApplyEffect(_carrier, target, effect, SkillSlot.Offensive);
                }
                switch (c)
                {
                    case Counter.Break:
                        foreach (var u in Allies().Where(u => u.Row == BoardRow.Front && u.Shield > 0)) { MarkCell(u); Strip(u, ManorRules.ShieldLoss(_rules.Counters)); }
                        break;
                    case Counter.Guard:
                        foreach (var u in _units.Where(u => u.Side == CombatSide.Enemy && u.Row == BoardRow.Back))
                            Apply(u, SkillEffect.NegateNextHit());
                        break;
                    case Counter.Void:
                    case Counter.Earth:
                        foreach (var u in Allies().Where(u => u.Definition.Element == (c == Counter.Void ? Element.Void : Element.Earth)))
                            Apply(u, SkillEffect.AttackBuff(-2, 48));
                        break;
                    case Counter.Assassin:
                        var bearer = Allies().OrderByDescending(u => Gear(u).Sum(m => m.Sources.Count)).FirstOrDefault();
                        if (bearer != null && Gear(bearer).Sum(m => m.Sources.Count) >= 2) Apply(bearer, SkillEffect.Stun(24));
                        break;
                    case Counter.Hook:
                        Select(TargetRule.EnemyBackRowFirst);
                        targets.RemoveAll(u => u.Row != BoardRow.Back);
                        if (targets.Count > 0) { MarkCell(targets[0]); SwapRows(_carrier, targets); }
                        break;
                    case Counter.Drain:
                    case Counter.Pillory:
                        Select(c == Counter.Drain ? TargetRule.EnemyHighestMana : TargetRule.EnemyHighestAttack);
                        foreach (var u in targets)
                            if (c == Counter.Drain) { MarkCell(u); ChangeMana(_carrier, u, -25); }
                            else Apply(u, SkillEffect.Stun(30));
                        break;
                    default:
                        Select(c == Counter.Reap ? TargetRule.EnemyBackRowLowestHealth :
                            c == Counter.Column ? TargetRule.EnemyColumn : TargetRule.EnemyFrontRow);
                        foreach (var u in targets)
                            if (c == Counter.Column || u.Row == (c == Counter.Reap ? BoardRow.Back : BoardRow.Front))
                            {
                                MarkCell(u);
                                DealDamage(_carrier, u, c == Counter.Reap ? 12 : c == Counter.Column ? 10 : 7, true);
                            }
                        break;
                }
            }
        }

        private void Transfer(CombatUnit dead)
        {
            int owner = Owner(dead);
            if (dead.Side != CombatSide.Player || dead.IsSummon || owner >= _rules.Pacts.Length) return;
            var pacts = _rules.Pacts[owner];
            var nearby = Allies().Where(u => Owner(u) == owner)
                .OrderBy(u => Math.Abs(u.Column - dead.Column) + (u.Row == dead.Row ? 0 : 1)).ThenBy(u => u.Id);
            if (pacts.Contains(Pact.Breath))
            {
                var heir = nearby.FirstOrDefault(u => u.Definition.Element == Element.Void);
                if (heir != null) ChangeMana(dead, heir, Math.Min(25, dead.Mana));
            }
            if (!pacts.Contains(Pact.Legacy)) return;
            var gear = Gear(dead).SelectMany(m => m.Sources).ToArray();
            if (gear.Length == 0 || !_legacy.Add(owner)) return;
            var ally = nearby.FirstOrDefault();
            int bonus = RunEngine.Equipment(dead.Definition.Id, gear).attack;
            if (bonus > 0 && ally != null) ApplyEffect(dead, ally, SkillEffect.AttackBuff(bonus), SkillSlot.OnDeath);
        }
    }
}
