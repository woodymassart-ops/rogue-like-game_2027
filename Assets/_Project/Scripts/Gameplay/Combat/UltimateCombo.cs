using System.Collections.Generic;
using System.Linq;

namespace RogueLikeGame.Gameplay.Combat
{
    public enum UltimateCombo
    {
        None = 0,
        Brasier = 1,
        Vapeurs = 2,
        Eboulement = 3,
        Eclipse = 4,
        Gouffre = 5,
        Eclats = 6,
        Fonte = 7,
        Racines = 8,
        Aurore = 9,
        Corruption = 10
    }

    public static class UltimateCombos
    {
        public static IEnumerable<(Element Element, UltimateCombo Combo)> Compatible(Element element)
        {
            foreach (Element other in System.Enum.GetValues(typeof(Element)))
            {
                var combo = Pair(element, other);
                if (combo != UltimateCombo.None) yield return (other, combo);
            }
        }

        public static UltimateCombo Pair(Element a, Element b)
        {
            if ((int)a > (int)b) (a, b) = (b, a);
            return (a, b) switch
            {
                (Element.Poison, Element.Flame) => UltimateCombo.Brasier,
                (Element.Abyssal, Element.Flame) => UltimateCombo.Vapeurs,
                (Element.Earth, Element.Gravity) => UltimateCombo.Eboulement,
                (Element.Void, Element.Celestial) => UltimateCombo.Eclipse,
                (Element.Void, Element.Abyssal) => UltimateCombo.Gouffre,
                (Element.Crystallization, Element.Destruction) => UltimateCombo.Eclats,
                (Element.Crystallization, Element.Flame) => UltimateCombo.Fonte,
                (Element.Earth, Element.Nature) => UltimateCombo.Racines,
                (Element.Celestial, Element.Flame) => UltimateCombo.Aurore,
                (Element.Void, Element.Poison) => UltimateCombo.Corruption,
                _ => UltimateCombo.None
            };
        }
    }

    internal sealed partial class CombatRun
    {
        /// <summary>Éclipse : 0,8 action de mana (BALANCE §1.4 : +10 par action), volée à la cible et rendue au lanceur.</summary>
        internal const int EclipseMana = 8;

        /// <summary>Éboulement : un peu moins que l'étourdissement du Kobold (25 tics).</summary>
        internal const int ComboStunTicks = 20;

        private bool _aurunEclipseUsed;

        private static UltimateCombo PairFor(CombatUnit caster, CombatUnit ally)
        {
            Element c0 = caster.Definition.Element, c1 = caster.BonusElement;
            Element a0 = ally.Definition.Element, a1 = ally.BonusElement;
            var pair = UltimateCombos.Pair(c0, a0);
            if (pair != UltimateCombo.None) return pair;
            if (a1 != Element.None && a1 != a0)
            {
                pair = UltimateCombos.Pair(c0, a1);
                if (pair != UltimateCombo.None) return pair;
            }
            if (c1 != Element.None && c1 != c0)
            {
                pair = UltimateCombos.Pair(c1, a0);
                if (pair != UltimateCombo.None) return pair;
                if (a1 != Element.None && a1 != a0)
                    return UltimateCombos.Pair(c1, a1);
            }
            return UltimateCombo.None;
        }

        private (UltimateCombo combo, CombatUnit partner) FindCombo(CombatUnit caster, int announcement, int excluded = -1)
        {
            if (caster.Side != CombatSide.Player || caster.IsSummon) return (UltimateCombo.None, null);

            CombatUnit partner = null;
            var combo = UltimateCombo.None;
            int best = 0;
            foreach (var ally in Allies())
            {
                if (ally.Id == excluded || ally == caster || ally.IsSummon || ally.IsCharmed(_time)) continue;
                var pair = PairFor(caster, ally);
                if (pair == UltimateCombo.None) continue;

                if (_aurunEclipseUsed && pair == UltimateCombo.Eclipse &&
                    (caster.Definition.Id == "auron" || ally.Definition.Id == "auron")) continue;

                // À propriétaire égal, préférer une recrue à Aurun. Départage dans l'ordre du plateau.
                int priority = (Owner(ally) != Owner(caster) ? 2 : 0) + (ally.Definition.Id == "auron" ? 1 : 2);
                if (priority <= best) continue;
                best = priority;
                partner = ally;
                combo = pair;
                if (best == 4) break;
            }
            if (partner == null) return (UltimateCombo.None, null);
            if (combo == UltimateCombo.Eclipse &&
                (caster.Definition.Id == "auron" || partner.Definition.Id == "auron"))
                _aurunEclipseUsed = true;

            // Le replay lit l'assistance juste après SkillUsed, avant les défensifs et protections.
            _events.Insert(announcement, new CombatEvent(CombatEventType.Combo, _actionIndex, _time,
                caster.Id, partner.Id, (int)combo, 0, 0, 0));
            return (combo, partner);
        }

        private void ApplySingleCombo(UltimateCombo combo, CombatUnit caster, CombatUnit target)
        {
            if (!target.IsAlive) return;
            switch (combo)
            {
                case UltimateCombo.Brasier:
                    ApplyLasting(caster, target, SkillEffect.Lasting(EffectKind.Burn, 2, 3));
                    ApplyLasting(caster, target, SkillEffect.Lasting(EffectKind.Poison, 1, 3));
                    break;
                case UltimateCombo.Eboulement:
                    ApplyEffect(caster, target, SkillEffect.Stun(ComboStunTicks), SkillSlot.Ultimate);
                    break;
                case UltimateCombo.Eclipse:
                    ApplyEffect(caster, target, SkillEffect.ManaSteal(EclipseMana), SkillSlot.Ultimate);
                    break;
                case UltimateCombo.Gouffre:
                    Strip(target, target.Shield);
                    break;
                case UltimateCombo.Fonte:
                    ApplyEffect(caster, target, SkillEffect.ArmorBuff(-2), SkillSlot.Ultimate);
                    break;
                case UltimateCombo.Corruption:
                    ApplyLasting(caster, target, SkillEffect.Lasting(EffectKind.Corruption, 3, 3));
                    break;
            }
        }

        private void ResolveCombo(UltimateCombo combo, CombatUnit caster, CombatUnit partner, List<CombatUnit> targets,
            List<CombatUnit> warded, int damage)
        {
            bool echo = partner != null && partner.IsAlive && partner.HasRule(Run.ItemRule.EchoPrism);
            if (echo) ChangeMana(caster, partner, 20);
            if (combo == UltimateCombo.Aurore)
            {
                var wounded = Allies().Where(u => !u.IsCharmed(_time))
                    .OrderByDescending(u => u.MaxHealth - u.Health).FirstOrDefault();
                if (damage >= 2 && wounded != null && wounded.Health < wounded.MaxHealth)
                {
                    ApplyEffect(caster, wounded, SkillEffect.Heal(0, damage / 2), SkillSlot.Ultimate);
                    if (echo)
                    {
                        var extraAlly = Allies().FirstOrDefault(u => u != wounded && !u.IsCharmed(_time) &&
                            Targeting.AreOrthogonalNeighbours(wounded, u));
                        if (extraAlly != null)
                            ApplyEffect(caster, extraAlly, SkillEffect.Heal(0, damage / 2), SkillSlot.Ultimate);
                    }
                }
                return;
            }

            // Zone centrée sur la première cible adverse non protégée.
            var target = targets.Find(u => u.Side != caster.Side && warded?.Contains(u) != true);
            if (target == null) return;
            if (combo == UltimateCombo.Vapeurs || combo == UltimateCombo.Racines)
            {
                var area = combo == UltimateCombo.Vapeurs
                    ? SkillEffect.Lasting(EffectKind.Burn, 2, 3)
                    : SkillEffect.Lasting(EffectKind.Slow, 30, 2);
                var hit = new List<CombatUnit>();
                foreach (var unit in _units)
                    if (unit.IsAlive && unit.Side == target.Side && warded?.Contains(unit) != true &&
                        (unit == target || Targeting.AreOrthogonalNeighbours(target, unit)))
                    {
                        ApplyLasting(caster, unit, area);
                        hit.Add(unit);
                    }
                if (echo)
                {
                    var extra = _units.FirstOrDefault(u => u.IsAlive && u.Side == target.Side &&
                        warded?.Contains(u) != true && !hit.Contains(u) &&
                        hit.Any(h => Targeting.AreOrthogonalNeighbours(h, u)));
                    if (extra != null) ApplyLasting(caster, extra, area);
                }
                return;
            }
            if (combo == UltimateCombo.Eclats)
            {
                int splash = (int)(damage * 30L / 100);
                int maxSplash = echo ? 2 : 1;
                if (splash > 0)
                    foreach (var neighbour in _units)
                    {
                        if (!neighbour.IsAlive || neighbour.Side != target.Side || warded?.Contains(neighbour) == true ||
                            !Targeting.AreOrthogonalNeighbours(target, neighbour)) continue;
                        DealDamage(caster, neighbour, splash, true);
                        if (--maxSplash == 0) break;
                    }
                return;
            }
            ApplySingleCombo(combo, caster, target);
            if (echo)
            {
                var neighbour = _units.FirstOrDefault(u => u.IsAlive && u != target && u.Side == target.Side &&
                    warded?.Contains(u) != true && Targeting.AreOrthogonalNeighbours(target, u));
                if (neighbour != null) ApplySingleCombo(combo, caster, neighbour);
            }
        }
    }
}
