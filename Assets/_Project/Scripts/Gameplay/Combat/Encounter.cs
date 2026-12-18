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

        private readonly List<TerrainCell> _tiles = new List<TerrainCell>();

        private void ApplyTerrain()
        {
            if (_rules.Center.HasValue) _tiles.Add(_rules.Center.Value);
            foreach (var cell in _rules.Terrain)
            {
                var unit = _board.Get(cell.Side, cell.Row, cell.Column);
                var hex = unit?.Hex ?? _board.Home(cell.Side, cell.Row, cell.Column);
                if (unit == null && (_board.At(hex) != null || _tiles.Exists(t => t.Hex.Value.Distance(hex) == 0)))
                    hex = _board.NearestFree(hex, cell.Side, false, _tiles);
                _tiles.Add(new TerrainCell(cell.Side, cell.Row, cell.Column, cell.Kind, hex));
                if (unit != null) EnterTile(unit);
            }
        }

        private void LeaveRune(CombatUnit unit)
        {
            unit.Terrain = TerrainKind.None;
            RefreshFamilies(unit.Side);
        }

        private void RefreshFamilies(CombatSide side)
        {
            var previous = _depth[(int)side];
            if (previous != null) _depth[(int)side] = new FamilyDepth(side, this, previous);
        }

        private void EnterTile(CombatUnit unit)
        {
            if (unit.MistCharges > 0)
            {
                unit.HitNegations -= unit.MistCharges;
                unit.MistCharges = 0;
                Emit(CombatEventType.EffectNegated, unit.Id, unit.Id, (int)CombatStatus.HitNegation, 0, unit.HitNegations);
            }
            var frost = unit.Effects.Find(e => e.FromTile);
            if (frost != null)
            {
                long before = SpeedPercent(unit);
                EndEffect(unit, frost);
                Reschedule(unit, before);
            }
            bool wasRune = unit.Terrain == TerrainKind.Rune;
            unit.Terrain = TerrainKind.None;
            foreach (var tile in _tiles)
                if (tile.Hex.Value.Distance(unit.Hex) == 0)
                {
                    unit.Terrain = tile.Kind;
                    break;
                }
            var kind = unit.Terrain;
            if (wasRune || kind == TerrainKind.Rune) RefreshFamilies(unit.Side);
            if (kind == TerrainKind.None) return;
            bool doubled = Has(unit, ExpeditionRelic.SurveyorCompass);
            if (kind == TerrainKind.Mist)
            {
                unit.MistCharges = doubled ? 2 : 1;
                ApplyEffect(unit, unit, SkillEffect.NegateNextHit(unit.MistCharges), SkillSlot.Offensive);
            }
            if (kind == TerrainKind.Frost)
            {
                long before = SpeedPercent(unit);
                var effect = new LastingEffect { Kind = EffectKind.Slow, Remaining = 3, Source = unit,
                    Power = doubled ? 50 : 25, FromTile = true };
                InsertEffect(unit, effect);
                NotifyEffect(CombatEventType.EffectApplied, unit, effect);
                Reschedule(unit, before);
            }
        }

        private void Transfer(CombatUnit dead)
        {
            int owner = Owner(dead);
            if (dead.Side != CombatSide.Player || dead.IsSummon || owner >= _rules.Pacts.Length) return;
            var pacts = _rules.Pacts[owner];
            var nearby = Allies().Where(u => Owner(u) == owner)
                .OrderBy(u => u.Hex.Distance(dead.Hex)).ThenBy(u => u.Id);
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
