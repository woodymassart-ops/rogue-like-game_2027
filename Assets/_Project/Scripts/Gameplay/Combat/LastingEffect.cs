using System;

namespace RogueLikeGame.Gameplay.Combat
{
    internal sealed class LastingEffect
    {
        public CombatUnit Source, Partner;
        public EffectKind Kind;
        public bool FromTile;
        public int Power, Remaining, Stolen, BurnStacks;
        public bool ArmorPierce;
        public bool Stacks => Kind == EffectKind.Poison || Kind == EffectKind.Bleed;
    }

    internal sealed partial class CombatRun
    {
        private static long SpeedPercent(CombatUnit unit)
        {
            int slow = 0;
            foreach (var effect in unit.Effects)
            {
                if (effect.Kind == EffectKind.Haste) return 100L + effect.Power;
                if (effect.Kind == EffectKind.Slow) slow = Math.Max(slow, effect.Power);
            }
            return Math.Max(50, 100 - slow);
        }

        // Ne change que le travail restant, hors étourdissement. Une action déjà prête le reste.
        private void Reschedule(CombatUnit unit, long previous)
        {
            long speed = SpeedPercent(unit);
            long start = Math.Max(_time, unit.StunnedUntil);
            long left = unit.NextActionTime - start;
            if (previous != speed && left > 0)
            {
                // Conserver le reste pour qu'une annulation immédiate restaure la date exacte.
                long work = left * previous + unit.SpeedRemainder;
                long delay = Math.Max(1, work / speed);
                unit.SpeedRemainder = work - delay * speed;
                if (Has(unit, Run.ExpeditionRelic.MadPendulum))
                    delay = Math.Max(Math.Min(5, left), delay);
                unit.NextActionTime = start + delay;
            }
        }

        private void NotifyEffect(CombatEventType type, CombatUnit unit, LastingEffect effect)
        {
            int counter = 0;
            foreach (var other in unit.Effects)
                if (other.Kind == effect.Kind)
                    counter = Math.Max(counter, other.Stacks ? other.Power : other.Remaining);
            Emit(type, effect.Source.Id, unit.Id, (int)effect.Kind, counter, 0);
        }

        private void EndEffect(CombatUnit unit, LastingEffect effect)
        {
            unit.Effects.Remove(effect);
            NotifyEffect(CombatEventType.EffectEnded, unit, effect);
            if (effect.Partner != null)
            {
                var other = effect.Partner.Effects.Find(e => e.Kind == EffectKind.SoulLink);
                other.Partner = null;
                EndEffect(effect.Partner, other);
            }
            if (effect.Stolen > 0 && effect.Source.IsAlive)
                ChangeMana(unit, effect.Source, effect.Stolen);
        }

        private void Purify(CombatUnit unit)
        {
            for (int i = unit.Effects.Count - 1; i >= 0; i--)
                if (unit.Effects[i].Kind == EffectKind.Corruption)
                    EndEffect(unit, unit.Effects[i]);
        }

        // Ordre de l’enum, puis ordre de pose pour les lanceurs de Corruption.
        private static void InsertEffect(CombatUnit unit, LastingEffect effect)
        {
            int index = unit.Effects.FindIndex(e => e.Kind > effect.Kind);
            unit.Effects.Insert(index < 0 ? unit.Effects.Count : index, effect);
        }

        private void ApplyLasting(CombatUnit source, CombatUnit unit, SkillEffect skill)
        {
            var kind = skill.Kind;
            if (kind == EffectKind.Freeze &&
                unit.Effects.Exists(e => e.Kind == EffectKind.Freeze || e.Kind == EffectKind.FrostWard)) return;
            if (kind == EffectKind.SoulLink)
            {
                if (unit == source || !source.IsAlive) return;
                BreakLink(source);
                BreakLink(unit);
                var mirror = new LastingEffect { Source = source, Partner = unit, Kind = kind, Remaining = skill.Count };
                InsertEffect(source, mirror);
                NotifyEffect(CombatEventType.EffectApplied, source, mirror);
            }
            long previous = SpeedPercent(unit);
            if ((kind == EffectKind.Slow && previous > 100) || (kind == EffectKind.Haste && previous < 100))
            {
                EndEffect(unit, unit.Effects.Find(e => e.Kind == EffectKind.Slow || e.Kind == EffectKind.Haste));
                Reschedule(unit, previous);
                return;
            }

            var active = unit.Effects.Find(e => !e.FromTile && e.Kind == kind &&
                (kind != EffectKind.Corruption || e.Source == source));
            if (active == null)
            {
                active = new LastingEffect { Kind = kind };
                InsertEffect(unit, active);
            }
            if (kind == EffectKind.SoulLink) active.Partner = source;
            if (kind == EffectKind.Mark) active.Power = active.Remaining = 0;
            if (active.Stacks)
                active.Power = (int)Math.Min(kind == EffectKind.Poison ? 10 : 5, (long)active.Power + skill.Flat);
            else if (kind == EffectKind.Burn && source.HasRule(Run.ItemRule.LiveEmber))
            {
                if (active.Power == 0)
                {
                    active.BurnStacks = 1;
                    active.Power = Math.Min(15, skill.Flat);
                }
                else
                {
                    if (active.BurnStacks == 0) active.BurnStacks = 1;
                    if (active.BurnStacks < 5)
                    {
                        active.BurnStacks++;
                        active.Power = Math.Min(15, active.Power + skill.Flat);
                    }
                    else active.Power = Math.Min(15, Math.Max(active.Power, skill.Flat));
                }
                active.ArmorPierce = true;
            }
            else
            {
                if (skill.Flat < active.Power) return;
                if (skill.Flat > active.Power) active.Remaining = 0;
                active.Power = skill.Flat;
            }
            active.Source = source;
            active.Remaining = kind == EffectKind.Freeze ? 1 : Math.Max(active.Remaining, skill.Count);
            if (kind == EffectKind.Freeze) active.Power = skill.Count;
            Reschedule(unit, previous);
            NotifyEffect(CombatEventType.EffectApplied, unit, active);
            if ((kind == EffectKind.Freeze || kind == EffectKind.Slow) && source != unit &&
                source.Side != unit.Side && Has(source, Run.ExpeditionRelic.ClockworkFrost))
                ApplyClockworkFrost(source, unit);
        }

        private void Heal(CombatUnit source, CombatUnit unit, int amount, bool periodic)
        {
            if (unit.Effects.Exists(e => e.Kind == EffectKind.Burn)) amount /= 2;
            int restored = Math.Min(amount, unit.MaxHealth - unit.Health);
            unit.Health += restored;
            if (periodic)
                Emit(CombatEventType.EffectTick, source.Id, unit.Id, (int)EffectKind.Regeneration, restored, 0);
            else
                Emit(CombatEventType.Heal, source.Id, unit.Id, restored, 0, unit.Health);

            int excess = amount - restored;
            if (excess > 0 && unit.HasRule(Run.ItemRule.AegisHammer) && unit.AegisOverheal < 40)
            {
                int gain = Math.Min(excess, 40 - unit.AegisOverheal);
                unit.AegisOverheal += gain;
                unit.Shield = ClampToInt((long)unit.Shield + gain);
                Emit(CombatEventType.ShieldGained, source.Id, unit.Id, gain, 0, unit.Shield);
            }

            var poison = unit.Effects.Find(e => e.Kind == EffectKind.Poison);
            if (poison == null || restored == 0) return;
            if (--poison.Power == 0) EndEffect(unit, poison);
            else NotifyEffect(CombatEventType.EffectUpdated, unit, poison);
        }

        // Début d'action, avant le choix de compétence. La brûlure reste active pour
        // le dernier soin simultané. On décompte ensuite les durées, avant le nouveau délai.
        private void TickEffects(CombatUnit unit)
        {
            if (unit.Terrain == TerrainKind.Thorns)
            {
                ApplyDamage(-1, unit, Has(unit, Run.ExpeditionRelic.SurveyorCompass) ? 4 : 2, false, CombatEventFlags.None);
                if (!unit.IsAlive) return;
            }
            if (unit.Terrain == TerrainKind.Spring)
            {
                int power = Has(unit, Run.ExpeditionRelic.SurveyorCompass) ? 4 : 2;
                if (!unit.Effects.Exists(e => e.Kind == EffectKind.Regeneration && e.Power >= power))
                    ApplyEffect(unit, unit, SkillEffect.Lasting(EffectKind.Regeneration, power, 1), SkillSlot.Offensive);
            }
            if (unit.Effects.Count == 0) return;
            for (int i = 0; i < unit.Effects.Count; i++)
            {
                var effect = unit.Effects[i];
                if (effect.Kind == EffectKind.Regeneration)
                    Heal(effect.Source, unit, effect.Power, true);
                else if (effect.Kind <= EffectKind.Corruption)
                {
                    Hurt(unit, effect);
                    if (!unit.IsAlive) return;
                }
            }
            for (int i = 0; i < unit.Effects.Count;)
            {
                var effect = unit.Effects[i];
                if (effect.Kind >= EffectKind.Mark) { i++; continue; }
                if (effect.Kind != EffectKind.Bleed && --effect.Remaining == 0)
                    EndEffect(unit, effect);
                else
                {
                    if (!effect.Stacks) NotifyEffect(CombatEventType.EffectUpdated, unit, effect);
                    i++;
                }
            }
        }

        private void TickBleed(CombatUnit unit)
        {
            var bleed = unit.Effects.Find(e => e.Kind == EffectKind.Bleed);
            if (bleed == null) return;
            Hurt(unit, bleed);
            if (unit.IsAlive && --bleed.Remaining == 0) EndEffect(unit, bleed);
        }

        private static bool IsMuted(CombatUnit unit) => unit.Effects.Exists(e => e.Kind == EffectKind.Mute);

        private void BreakLink(CombatUnit unit)
        {
            var link = unit.Effects.Find(e => e.Kind == EffectKind.SoulLink);
            if (link != null) EndEffect(unit, link);
        }

        private bool SkipFrozenTurn(CombatUnit unit)
        {
            if (!unit.Effects.Exists(e => e.Kind == EffectKind.Freeze)) return false;
            unit.NextActionTime = _time + Delay(unit, _settings.BasicActionCost, unit.Definition.Speed, SpeedPercent(unit));
            return true;
        }

        // Ces états couvrent aussi la dernière action. Seule la cible décompte le lien.
        private void FinishEffects(CombatUnit unit)
        {
            for (int i = unit.Effects.Count - 1; i >= 0; i--)
            {
                var effect = unit.Effects[i];
                if (effect.Kind < EffectKind.Mark || effect.Partner != null && effect.Source == unit) continue;
                if (--effect.Remaining == 0)
                {
                    EndEffect(unit, effect);
                    if (effect.Kind == EffectKind.Freeze)
                    {
                        effect.Kind = EffectKind.FrostWard;
                        effect.Remaining = Has(effect.Source, Run.ExpeditionRelic.ClockworkFrost) ? 1 : effect.Power;
                        unit.Effects.Add(effect);
                        NotifyEffect(CombatEventType.EffectApplied, unit, effect);
                    }
                    continue;
                }
                NotifyEffect(CombatEventType.EffectUpdated, unit, effect);
                if (effect.Partner == null) continue;
                var mirror = effect.Partner.Effects.Find(e => e.Kind == EffectKind.SoulLink);
                mirror.Remaining = effect.Remaining;
                NotifyEffect(CombatEventType.EffectUpdated, effect.Partner, mirror);
            }
        }

        private void Hurt(CombatUnit unit, LastingEffect effect)
        {
            int armor = unit.GetArmor(_time);
            int damage = effect.Kind == EffectKind.Poison
                ? effect.Power
                : effect.Kind == EffectKind.Burn && (effect.ArmorPierce || effect.Source.HasRule(Run.ItemRule.LiveEmber))
                    ? Math.Max(1, effect.Power - (armor - armor / 2))
                    : Math.Max(1, effect.Power - armor);
            ApplyDamage(effect.Source.Id, unit, damage, true, CombatEventFlags.None, effect);
        }
    }
}
