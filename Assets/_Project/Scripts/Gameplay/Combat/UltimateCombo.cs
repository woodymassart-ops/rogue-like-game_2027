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
                (Element.Nature, Element.Flame) => UltimateCombo.Brasier,
                (Element.Poison, Element.Flame) => UltimateCombo.Vapeurs,
                (Element.Earth, Element.Gravity) => UltimateCombo.Eboulement,
                (Element.Void, Element.Celestial) => UltimateCombo.Eclipse,
                (Element.Void, Element.Abyssal) => UltimateCombo.Gouffre,
                (Element.Crystallization, Element.Destruction) => UltimateCombo.Eclats,
                (Element.Crystallization, Element.Flame) => UltimateCombo.Fonte,
                (Element.Earth, Element.Nature) => UltimateCombo.Racines,
                (Element.Celestial, Element.Flame) => UltimateCombo.Aurore,
                (Element.Abyssal, Element.Poison) => UltimateCombo.Corruption,
                _ => UltimateCombo.None
            };
        }
    }

    internal sealed partial class CombatRun
    {
        /// <summary>Éclipse : 1,5 action de mana (BALANCE §1.4 : +10 par action), volée à la cible et rendue au lanceur.</summary>
        internal const int EclipseMana = 15;

        /// <summary>Éboulement et Racines : un peu moins que l'étourdissement du Kobold (25 tics).</summary>
        internal const int ComboStunTicks = 20;

        private UltimateCombo FindCombo(CombatUnit caster, int announcement)
        {
            if (caster.Side != CombatSide.Player || caster.IsSummon) return UltimateCombo.None;

            CombatUnit partner = null;
            var combo = UltimateCombo.None;
            foreach (var ally in Allies())
            {
                if (ally == caster || ally.IsSummon || ally.IsCharmed(_time)) continue;
                var pair = UltimateCombos.Pair(caster.Definition.Element, ally.Definition.Element);
                if (pair == UltimateCombo.None) continue;

                // Conserver le premier choix local jusqu'au premier partenaire de l'autre joueur.
                bool remote = Owner(ally) != Owner(caster);
                if (partner != null && !remote) continue;
                partner = ally;
                combo = pair;
                if (remote) break;
            }
            if (partner != null)
                // Le replay lit l'assistance juste après SkillUsed, avant les défensifs et protections.
                _events.Insert(announcement, new CombatEvent(CombatEventType.Combo, _actionIndex, _time,
                    caster.Id, partner.Id, (int)combo, 0, 0, 0));
            return combo;
        }

        private void ResolveCombo(UltimateCombo combo, CombatUnit caster, List<CombatUnit> targets,
            List<CombatUnit> warded, int damage)
        {
            if (combo == UltimateCombo.Aurore)
            {
                var wounded = Allies().Where(u => !u.IsCharmed(_time))
                    .OrderByDescending(u => u.MaxHealth - u.Health).FirstOrDefault();
                if (damage >= 2 && wounded != null && wounded.Health < wounded.MaxHealth)
                    ApplyEffect(caster, wounded, SkillEffect.Heal(0, damage / 2), SkillSlot.Ultimate);
                return;
            }

            // Un seul effet secondaire, sur la première cible adverse non protégée.
            var target = targets.Find(u => u.Side != caster.Side && warded?.Contains(u) != true);
            if (target == null) return;
            if (combo == UltimateCombo.Vapeurs || combo == UltimateCombo.Eclats)
            {
                int splash = combo == UltimateCombo.Vapeurs ? 6 : (int)(damage * 30L / 100);
                if (splash > 0)
                    foreach (var neighbour in _units)
                    {
                        if (!neighbour.IsAlive || neighbour.Side != target.Side || warded?.Contains(neighbour) == true ||
                            !Targeting.AreOrthogonalNeighbours(target, neighbour)) continue;
                        DealDamage(caster, neighbour, splash, true);
                        if (combo == UltimateCombo.Eclats) break;
                    }
            }
            if (!target.IsAlive) return;
            switch (combo)
            {
                case UltimateCombo.Brasier:
                case UltimateCombo.Vapeurs:
                    DealDamage(caster, target, 6, true);
                    break;
                case UltimateCombo.Eboulement:
                case UltimateCombo.Racines:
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
                    target.Corrupted = true;
                    break;
            }
        }
    }
}
