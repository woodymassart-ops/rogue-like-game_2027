using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Gameplay.Combat
{
    internal sealed partial class CombatRun
    {
        private readonly CombatSetup _rules;
        private readonly HashSet<int> _legacy = new HashSet<int>();

        private IEnumerable<CombatUnit> Allies() => _units.Where(u => u.IsAlive && u.Side == CombatSide.Player);
        private static int Owner(CombatUnit u) => u.StartColumn / RunEngine.ColumnsPerPlayer;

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
        }

        private void ApplyTerrain()
        {
            foreach (var cell in _rules.Terrain)
            {
                var unit = _board.Get(cell.Side, cell.Row, cell.Column);
                if (unit == null) continue;
                unit.Terrain = cell.Kind;
                ApplyArrivalTerrain(unit, cell.Kind, initial: true);
            }
        }

        private void ApplyArrivalTerrain(CombatUnit unit, TerrainKind kind, bool initial = false)
        {
            if (kind == TerrainKind.None) return;
            bool doubled = Has(unit, ExpeditionRelic.SurveyorCompass);
            if (kind == TerrainKind.Rune && Spirit(unit))
                _vexation[(int)unit.Side] = true;
            if (kind == TerrainKind.Mist)
                ApplyEffect(unit, unit, SkillEffect.NegateNextHit(doubled ? 2 : 1), SkillSlot.Offensive);
            if (kind == TerrainKind.Frost)
                ApplyEffect(unit, unit, SkillEffect.Lasting(EffectKind.Slow, doubled ? 50 : 25, 3), SkillSlot.Offensive);
            if (!initial && kind == TerrainKind.Spring)
                ApplyEffect(unit, unit, SkillEffect.Lasting(EffectKind.Regeneration, doubled ? 4 : 2, 1), SkillSlot.Offensive);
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
