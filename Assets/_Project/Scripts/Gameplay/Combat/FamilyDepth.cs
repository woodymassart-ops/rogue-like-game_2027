using System;
using System.Collections.Generic;
using System.Linq;

namespace RogueLikeGame.Gameplay.Combat
{
    internal sealed partial class CombatRun
    {
        private readonly FamilyDepth[] _depth = new FamilyDepth[2];

        // Photographie avant les invocations. Une pierre ajoute un membre, jamais un second Dormeur.
        private sealed class FamilyDepth
        {
            private readonly List<UnitDefinition> _members;
            private readonly int _earth, _void, _goblins, _halo, _colors, _prisms;
            public readonly int Spirits;
            private bool _first = true, _sleeping;

            public FamilyDepth(CombatSide side, CombatRun run, FamilyDepth previous = null)
            {
                var team = run._units.Where(x => x.Side == side && !x.IsSummon).ToArray();
                _members = team.Select(x => x.Definition).GroupBy(x => x.Id).Select(x => x.First()).ToList();
                var stones = new List<UnitDefinition>();
                foreach (var member in team)
                {
                    UnitDefinition borrowed = null;
                    if (side == CombatSide.Player && run._rules.FamilyExtras != null &&
                        run._rules.FamilyExtras.TryGetValue((member.StartRow, member.StartColumn), out borrowed))
                        _members.Add(borrowed);
                    if (member.Terrain != TerrainKind.Rune) continue;
                    int count = run.Has(member, Run.ExpeditionRelic.SurveyorCompass) ? 2 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        stones.Add(member.Definition);
                        if (borrowed != null) stones.Add(borrowed);
                    }
                }
                _members.AddRange(stones);
                int Total(Func<UnitDefinition, bool> matches) =>
                    side == CombatSide.Enemy && !stones.Any(matches) ? 0 : _members.Count(matches);
                _earth = Total(x => x.Element == Element.Earth);
                _void = Total(CombatFamilies.VoidMember);
                _halo = Total(CombatFamilies.HaloMember);
                _goblins = Total(x => x.Race is Race.Goblin or Race.Hobgoblin or Race.GoblinSpirit);
                Spirits = _members.Count(CombatFamilies.SpiritMember);
                _first = previous?._first ?? true;
                _sleeping = previous?._sleeping ?? (Count(CombatFamilies.Dormeur) > 0);
                _prisms = Count(CombatFamilies.Prismatiques);
                if (_prisms >= 2)
                    _colors = Math.Min(6, team.Select(x => x.Definition.Id).Distinct()
                        .Count(id => id is "simplepaul" or "dalleva" or "maitre-brumes" or "don-gabriel"
                            or "mechambre" or "mere-braisiere" or "virecric" or "sourdent" or "enversiere") + new[] { _earth, _void, _halo, _goblins, Spirits,
                        Count(CombatFamilies.Atelier), Count(CombatFamilies.Chope), Count(CombatFamilies.Ordre),
                        Count(CombatFamilies.Reflets), Count(CombatFamilies.Labyrinthe) }.Count(n => n >= 2));
            }

            public int Count(string[] family) => _members.Count(u => CombatFamilies.Has(family, u));

            private static void Pulse(CombatRun run, CombatUnit actor, SkillEffect effect, BoardRow? row = null, bool enemy = false)
            {
                foreach (var target in run._units)
                    if (target.IsAlive && (target.Side != actor.Side) == enemy && (!row.HasValue || target.Rank == row))
                        run.ApplyEffect(actor, target, effect, SkillSlot.Ultimate);
            }

            public void Open(CombatRun run, CombatSide side)
            {
                if (Count(CombatFamilies.Atelier) >= 4)
                    WindUp(run, run._units.First(u => u.Side == side && CombatFamilies.Has(CombatFamilies.Atelier, u.Definition)));
                foreach (var unit in run._units)
                {
                    if (unit.Side != side || unit.IsSummon) continue;
                    if (_sleeping) run.ApplyEffect(unit, unit, SkillEffect.Shield(0, 4), SkillSlot.Defensive);
                    if (_colors > 0 && CombatFamilies.Has(CombatFamilies.Prismatiques, unit.Definition))
                        run.ChangeMana(unit, unit, 7 * _colors);
                }
            }

            public void Relief(CombatRun run, CombatUnit actor)
            {
                int order = Count(CombatFamilies.Ordre);
                if (order >= 4) Pulse(run, actor, SkillEffect.Shield(0, 10), BoardRow.Front);
                if (order >= 6) Pulse(run, actor, SkillEffect.NegateNextHit(), BoardRow.Back);
                if (order >= 8) Pulse(run, actor, SkillEffect.NegateNextUltimate(EffectScope.Targets));
            }

            public void Escape(CombatRun run, CombatUnit actor)
            {
                int maze = Count(CombatFamilies.Labyrinthe);
                if (maze >= 4) Pulse(run, actor, SkillEffect.Lasting(EffectKind.Slow, 20, 2), BoardRow.Front, true);
                if (maze >= 6) Pulse(run, actor, SkillEffect.ManaDrain(30), enemy: true);
                if (maze >= 8) Pulse(run, actor, SkillEffect.Stun(30), enemy: true);
            }

            private void WindUp(CombatRun run, CombatUnit actor)
            {
                int workshop = Count(CombatFamilies.Atelier);
                if (workshop >= 4) Pulse(run, actor, SkillEffect.ManaGain(12), BoardRow.Back);
                if (workshop >= 6) Pulse(run, actor, SkillEffect.Lasting(EffectKind.Haste, 40, 3));
            }

            public void AfterUltimate(CombatRun run, CombatUnit actor)
            {
                bool wake = _sleeping && !actor.IsSummon && actor.Definition.Id == "simplepaul";
                if (!_first && !wake) return;
                if (wake) _sleeping = false;
                if (wake) Pulse(run, actor, SkillEffect.Heal(0, 12));
                if (!_first) return;
                _first = false;
                if (_prisms >= 4 && _colors > 0) Pulse(run, actor, SkillEffect.Shield(0, 3 * _colors));
                if (_earth >= 4) Pulse(run, actor, SkillEffect.Shield(0, 4), BoardRow.Back);
                if (_earth >= 6) Pulse(run, actor, SkillEffect.Lasting(EffectKind.Slow, 30, 2), enemy: true);
                if (_void >= 4) Pulse(run, actor, SkillEffect.ManaDrain(25), BoardRow.Back, true);
                if (_goblins >= 4) Pulse(run, actor, SkillEffect.ManaGain(8), BoardRow.Front);
                if (_goblins >= 6) Pulse(run, actor, SkillEffect.Lasting(EffectKind.Haste, 25, 2));
                if (_goblins >= 8) Pulse(run, actor, SkillEffect.ManaGain(60));
                if (_halo >= 4) Pulse(run, actor, SkillEffect.Heal(0, 5), BoardRow.Front);
                if (_halo >= 6) Pulse(run, actor, SkillEffect.NegateNextUltimate(EffectScope.Targets));
                if (Spirits >= 4) Pulse(run, actor, SkillEffect.ManaDrain(8), enemy: true);
                if (Spirits >= 4) Pulse(run, actor, SkillEffect.NegateNextHit());

                int inn = Count(CombatFamilies.Chope);
                int mirrors = Count(CombatFamilies.Reflets);
                if (inn >= 4) Pulse(run, actor, SkillEffect.Heal(0, 8));
                if (inn >= 6) Pulse(run, actor, SkillEffect.Lasting(EffectKind.Regeneration, 10, 3));
                if (mirrors >= 4) Pulse(run, actor, SkillEffect.ManaDrain(10), enemy: true);
                if (mirrors >= 6) Pulse(run, actor, SkillEffect.ManaGain(40));
            }
        }
    }
}
