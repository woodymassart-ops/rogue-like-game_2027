using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Point d'entrée du moteur de combat automatique (C# pur, déterministe, entiers uniquement).</summary>
    public static class CombatSimulator
    {
        /// <summary>Joue le combat jusqu'au bout et renvoie le résultat et le journal complet.</summary>
        public static CombatResult Run(CombatSetup setup)
        {
            if (setup == null)
                throw new ArgumentNullException(nameof(setup));

            return new CombatRun(setup).Execute();
        }
    }

    /// <summary>
    /// Une simulation. Déroulé d'une action :
    /// 1. l'unité vivante à l'instant de frise le plus petit agit (départage : camp qui n'a pas agi en dernier,
    ///    puis rang avant, puis colonne la plus à gauche, puis identifiant) ;
    /// 2. si le Silence est tombé, il frappe d'abord tous les combattants ;
    /// 3. l'unité passe son tour si elle est étourdie, lance son Ultime si sa jauge est pleine, sinon son Offensif ;
    /// 4. les Défensifs dont la condition est remplie se déclenchent (réactions) ;
    /// 5. on vérifie la fin du combat.
    /// </summary>
    internal sealed class CombatRun
    {
        private readonly CombatSettings _settings;
        private readonly CombatBoard _board;
        private readonly List<CombatUnit> _units = new List<CombatUnit>();
        private readonly List<CombatEvent> _events = new List<CombatEvent>();
        private readonly Pcg32 _critRandom;

        private int _actionIndex;
        private long _time;
        private CombatSide _lastActingSide = CombatSide.Enemy; // le camp des joueurs gagne la toute première égalité
        private int _silenceTicks;
        private bool _isOver;
        private CombatOutcome _outcome;
        private CombatEndReason _endReason;

        public CombatRun(CombatSetup setup)
        {
            _settings = setup.Settings;
            _board = new CombatBoard(_settings.Columns);
            _critRandom = new Pcg32(setup.RandomState).Fork("combat/crit");

            // Ordre canonique (camp, rang, colonne) : le résultat ne dépend pas de l'ordre de la liste de placement.
            var placements = new List<UnitPlacement>(setup.Placements);
            placements.Sort(ComparePlacement);
            foreach (UnitPlacement placement in placements)
                AddUnit(placement.Definition, placement.Side, placement.Row, placement.Column, false, -1);
        }

        public CombatResult Execute()
        {
            Emit(CombatEventType.CombatStarted, -1, -1, _settings.Columns, _units.Count, 0);
            foreach (CombatUnit unit in _units)
                Emit(CombatEventType.UnitPlaced, unit.Id, -1, (int)unit.Side, (int)unit.Row, unit.Column);

            while (!_isOver)
            {
                if (_actionIndex >= _settings.MaxActions)
                {
                    End(CombatOutcome.Draw, CombatEndReason.TimeLimit);
                    break;
                }

                CombatUnit actor = NextActor();
                _actionIndex++;
                _time = actor.NextActionTime;
                _lastActingSide = actor.Side;
                Emit(CombatEventType.TurnStarted, actor.Id, -1, 0, 0, 0);

                if (_actionIndex > _settings.SilenceAfterActions)
                {
                    SilenceTick();
                    ResolveReactions();
                    CheckEnd();
                    if (_isOver)
                        break;
                }

                if (actor.IsAlive)
                    TakeTurn(actor);

                ResolveReactions();
                CheckEnd();
            }

            Emit(CombatEventType.CombatEnded, -1, -1, (int)_outcome, (int)_endReason, 0);
            return BuildResult();
        }

        private static int ComparePlacement(UnitPlacement a, UnitPlacement b)
        {
            if (a.Side != b.Side)
                return a.Side < b.Side ? -1 : 1;
            if (a.Row != b.Row)
                return a.Row < b.Row ? -1 : 1;
            return a.Column.CompareTo(b.Column); // unique par camp et rang (validé par CombatSetup)
        }

        private CombatUnit AddUnit(UnitDefinition definition, CombatSide side, BoardRow row, int column,
            bool isSummon, int summonerId)
        {
            var unit = new CombatUnit(_units.Count, definition, side, row, column, isSummon, summonerId);
            unit.NextActionTime = _time + Delay(_settings.BasicActionCost, definition.Speed);
            _units.Add(unit);
            _board.Place(unit, row, column);
            return unit;
        }

        /// <summary>Délai = coût × vitesse de référence / vitesse, division entière (arrondi vers le bas), minimum 1.</summary>
        private long Delay(int cost, int speed)
        {
            long delay = (long)cost * _settings.ReferenceSpeed / speed;
            return delay < 1 ? 1 : delay;
        }

        private CombatUnit NextActor()
        {
            CombatUnit best = null;
            foreach (CombatUnit unit in _units)
            {
                if (unit.IsAlive && (best == null || ActsBefore(unit, best)))
                    best = unit;
            }

            return best;
        }

        private bool ActsBefore(CombatUnit a, CombatUnit b)
        {
            if (a.NextActionTime != b.NextActionTime)
                return a.NextActionTime < b.NextActionTime;
            if (a.Side != b.Side)
                return a.Side != _lastActingSide; // alternance des camps (GDD §4.3)
            if (a.Row != b.Row)
                return a.Row < b.Row;
            if (a.Column != b.Column)
                return a.Column < b.Column;
            return a.Id < b.Id;
        }

        private void TakeTurn(CombatUnit actor)
        {
            UnitDefinition definition = actor.Definition;

            if (actor.StunTurns > 0)
            {
                actor.StunTurns--;
                Emit(CombatEventType.TurnSkipped, actor.Id, -1, actor.StunTurns, 0, 0);
                actor.NextActionTime = _time + Delay(_settings.BasicActionCost, definition.Speed);
                return;
            }

            if (definition.Ultimate != null && actor.Mana >= definition.MaxMana)
            {
                // L'Ultime consomme toute la jauge avant de produire ses effets.
                ChangeMana(actor, actor, -actor.Mana);
                actor.NextActionTime = _time + Delay(_settings.UltimateActionCost, definition.Speed);
                CastSkill(actor, definition.Ultimate, SkillSlot.Ultimate);
                return;
            }

            actor.NextActionTime = _time + Delay(_settings.BasicActionCost, definition.Speed);
            CastSkill(actor, definition.Offensive, SkillSlot.Offensive);
            if (actor.IsAlive)
                ChangeMana(actor, actor, _settings.ManaPerBasicAttack);
        }

        private void CastSkill(CombatUnit caster, SkillDefinition skill, SkillSlot slot)
        {
            var targets = new List<CombatUnit>();
            Targeting.Select(skill.Targeting, caster, _units, targets);
            Emit(CombatEventType.SkillUsed, caster.Id, targets.Count > 0 ? targets[0].Id : -1, (int)slot, targets.Count, 0);

            foreach (SkillEffect effect in skill.Effects)
            {
                if (!caster.IsAlive)
                    break;

                if (effect.Kind == EffectKind.Summon)
                {
                    Summon(caster, effect.SummonUnit);
                    continue;
                }

                if (effect.Kind == EffectKind.SwapRows)
                {
                    SwapRows(caster, effect.Scope == EffectScope.Self ? new List<CombatUnit> { caster } : targets);
                    continue;
                }

                if (effect.Scope == EffectScope.Self)
                {
                    ApplyEffect(caster, caster, effect);
                    continue;
                }

                foreach (CombatUnit target in targets)
                {
                    if (target.IsAlive)
                        ApplyEffect(caster, target, effect);
                }
            }
        }

        private void ApplyEffect(CombatUnit source, CombatUnit target, SkillEffect effect)
        {
            switch (effect.Kind)
            {
                case EffectKind.Damage:
                    DealDamage(source, target, effect.ComputeAmount(source.Definition.Attack));
                    break;

                case EffectKind.Heal:
                {
                    int missing = target.Definition.MaxHealth - target.Health;
                    int healed = Math.Min(effect.ComputeAmount(source.Definition.Attack), missing);
                    target.Health += healed;
                    Emit(CombatEventType.Heal, source.Id, target.Id, healed, 0, target.Health);
                    break;
                }

                case EffectKind.Shield:
                {
                    int amount = effect.ComputeAmount(source.Definition.Attack);
                    long total = (long)target.Shield + amount;
                    target.Shield = total > int.MaxValue ? int.MaxValue : (int)total;
                    Emit(CombatEventType.ShieldGained, source.Id, target.Id, amount, target.Shield, 0);
                    break;
                }

                case EffectKind.Stun:
                    target.StunTurns = Math.Max(target.StunTurns, effect.Flat);
                    Emit(CombatEventType.Stunned, source.Id, target.Id, target.StunTurns, 0, 0);
                    break;

                case EffectKind.ManaGain:
                    ChangeMana(source, target, effect.Flat);
                    break;

                case EffectKind.ManaDrain:
                    ChangeMana(source, target, -effect.Flat);
                    break;

                default:
                    throw new InvalidOperationException($"Effect {effect.Kind} is not applied per target.");
            }
        }

        /// <summary>
        /// Coup d'une unité : critique éventuel (tiré seulement si la chance est non nulle), puis armure
        /// (au moins 1 dégât), puis bouclier, puis PV. La victime survivante gagne du mana.
        /// </summary>
        private void DealDamage(CombatUnit source, CombatUnit target, int rawAmount)
        {
            if (rawAmount <= 0)
                return;

            long amount = rawAmount;
            int flags = CombatEventFlags.None;
            int critChance = source.Definition.CritChancePercent;
            if (critChance > 0 && _critRandom.Chance(critChance, 100))
            {
                amount = amount * _settings.CritDamagePercent / 100;
                flags |= CombatEventFlags.Critical;
            }

            amount -= target.Definition.Armor;
            if (amount < 1)
                amount = 1;
            int damage = amount > int.MaxValue ? int.MaxValue : (int)amount;

            ApplyDamage(source.Id, target, damage, true, flags);
            if (target.IsAlive)
                ChangeMana(source, target, _settings.ManaPerHitTaken);
        }

        /// <summary>Retire les dégâts du bouclier (si autorisé) puis des PV, journalise, gère la mort.</summary>
        private void ApplyDamage(int sourceId, CombatUnit target, int damage, bool shieldAbsorbs, int flags)
        {
            int absorbed = shieldAbsorbs ? Math.Min(target.Shield, damage) : 0;
            target.Shield -= absorbed;
            int lost = Math.Min(target.Health, damage - absorbed);
            target.Health -= lost;
            target.HasBeenHit = true;
            Emit(CombatEventType.Damage, sourceId, target.Id, lost, absorbed, target.Health, flags);

            if (!target.IsAlive)
            {
                // Mort et sortie du plateau : l'unité ne joue plus et libère sa case.
                target.Shield = 0;
                target.StunTurns = 0;
                _board.Remove(target);
                Emit(CombatEventType.UnitDied, sourceId, target.Id, 0, 0, 0);
            }
        }

        private void ChangeMana(CombatUnit source, CombatUnit target, int delta)
        {
            int before = target.Mana;
            long after = (long)before + delta;
            if (after < 0)
                after = 0;
            if (after > target.Definition.MaxMana)
                after = target.Definition.MaxMana;

            target.Mana = (int)after;
            if (target.Mana != before)
                Emit(CombatEventType.ManaChanged, source.Id, target.Id, target.Mana - before, target.Mana, 0);
        }

        private void Summon(CombatUnit caster, UnitDefinition definition)
        {
            // Pas de case libre : l'invocation échoue sans événement.
            if (!_board.TryFindFreeCell(caster.Side, caster.Row, caster.Column, out BoardRow row, out int column))
                return;

            CombatUnit summoned = AddUnit(definition, caster.Side, row, column, true, caster.Id);
            Emit(CombatEventType.Summoned, caster.Id, summoned.Id, (int)summoned.Side, (int)row, column);
        }

        /// <summary>
        /// Chaque cible passe dans l'autre rang de sa colonne, en échangeant sa place avec l'occupant éventuel.
        /// Une colonne n'est échangée qu'une fois par effet (sinon deux cibles de la même colonne s'annuleraient).
        /// </summary>
        private void SwapRows(CombatUnit source, List<CombatUnit> targets)
        {
            var swappedColumns = new bool[2, _board.Columns];
            foreach (CombatUnit target in targets)
            {
                if (!target.IsAlive || swappedColumns[(int)target.Side, target.Column])
                    continue;

                int column = target.Column;
                swappedColumns[(int)target.Side, column] = true;
                BoardRow from = target.Row;
                BoardRow to = from == BoardRow.Front ? BoardRow.Back : BoardRow.Front;
                CombatUnit other = _board.Get(target.Side, to, column);

                _board.Remove(target);
                if (other != null)
                {
                    _board.Remove(other);
                    _board.Place(other, from, column);
                }

                _board.Place(target, to, column);
                Emit(CombatEventType.PositionChanged, source.Id, target.Id, (int)to, column, 0);
                if (other != null)
                    Emit(CombatEventType.PositionChanged, source.Id, other.Id, (int)from, column, 0);
            }
        }

        /// <summary>
        /// Le Silence frappe tous les combattants vivants (ordre des identifiants) : dégâts = base + pas × (n - 1)
        /// au n-ième coup. Il ignore l'armure et les boucliers et ne donne pas de mana.
        /// </summary>
        private void SilenceTick()
        {
            _silenceTicks++;
            long amount = _settings.SilenceBaseDamage + (long)_settings.SilenceDamageStep * (_silenceTicks - 1);
            int damage = amount > int.MaxValue ? int.MaxValue : (int)amount;
            Emit(CombatEventType.SilenceTick, -1, -1, damage, _silenceTicks, 0);
            if (damage <= 0)
                return;

            int count = _units.Count;
            for (int i = 0; i < count; i++)
            {
                CombatUnit unit = _units[i];
                if (unit.IsAlive)
                    ApplyDamage(-1, unit, damage, false, CombatEventFlags.Silence);
            }
        }

        /// <summary>
        /// Déclenche les Défensifs prêts (condition remplie, mana suffisant, pas encore utilisés), dans l'ordre
        /// des identifiants, et recommence tant qu'un Défensif a changé l'état. Chaque Défensif ne part
        /// qu'une fois, la boucle est donc finie. Une condition remplie sans assez de mana reste en attente.
        /// </summary>
        private void ResolveReactions()
        {
            bool fired = true;
            while (fired && !_isOver)
            {
                fired = false;
                for (int i = 0; i < _units.Count && !_isOver; i++)
                {
                    CombatUnit unit = _units[i];
                    SkillDefinition skill = unit.Definition.Defensive;
                    if (skill == null || !unit.IsAlive || unit.DefensiveUsed || unit.Mana < skill.ManaCost
                        || !IsReactionReady(unit, skill))
                        continue;

                    unit.DefensiveUsed = true;
                    ChangeMana(unit, unit, -skill.ManaCost);
                    CastSkill(unit, skill, SkillSlot.Defensive);
                    fired = true;
                    CheckEnd();
                }
            }
        }

        private bool IsReactionReady(CombatUnit unit, SkillDefinition skill)
        {
            switch (skill.Trigger)
            {
                case SkillTrigger.SelfHealthBelowPercent:
                    return IsBelowPercent(unit, skill.ThresholdPercent);

                case SkillTrigger.FirstDamageTaken:
                    return unit.HasBeenHit;

                case SkillTrigger.AllyHealthBelowPercent:
                    foreach (CombatUnit ally in _units)
                    {
                        if (ally.IsAlive && ally.Side == unit.Side && IsBelowPercent(ally, skill.ThresholdPercent))
                            return true;
                    }

                    return false;

                default:
                    return false;
            }
        }

        /// <summary>PV &lt; seuil % des PV max, comparé sans division : PV × 100 &lt; PVmax × seuil.</summary>
        private static bool IsBelowPercent(CombatUnit unit, int thresholdPercent)
        {
            return (long)unit.Health * 100 < (long)unit.Definition.MaxHealth * thresholdPercent;
        }

        /// <summary>Les invocations ne comptent pas pour la victoire (GDD §4.6).</summary>
        private void CheckEnd()
        {
            if (_isOver)
                return;

            bool playerStanding = false;
            bool enemyStanding = false;
            foreach (CombatUnit unit in _units)
            {
                if (!unit.IsAlive || unit.IsSummon)
                    continue;
                if (unit.Side == CombatSide.Player)
                    playerStanding = true;
                else
                    enemyStanding = true;
            }

            if (playerStanding && enemyStanding)
                return;
            if (!playerStanding && !enemyStanding)
                End(CombatOutcome.Draw, CombatEndReason.MutualElimination);
            else
                End(playerStanding ? CombatOutcome.Victory : CombatOutcome.Defeat, CombatEndReason.Elimination);
        }

        private void End(CombatOutcome outcome, CombatEndReason reason)
        {
            _isOver = true;
            _outcome = outcome;
            _endReason = reason;
        }

        private void Emit(CombatEventType type, int actor, int target, int value, int value2, int value3, int flags = 0)
        {
            _events.Add(new CombatEvent(type, _actionIndex, _time, actor, target, value, value2, value3, flags));
        }

        private CombatResult BuildResult()
        {
            var infos = new List<CombatUnitInfo>(_units.Count);
            foreach (CombatUnit unit in _units)
            {
                infos.Add(new CombatUnitInfo(unit.Id, unit.Definition, unit.Side, unit.StartRow, unit.StartColumn,
                    unit.IsSummon, unit.SummonerId, unit.Health));
            }

            return new CombatResult(_outcome, _endReason, _actionIndex,
                new ReadOnlyCollection<CombatEvent>(_events), new ReadOnlyCollection<CombatUnitInfo>(infos));
        }
    }
}
