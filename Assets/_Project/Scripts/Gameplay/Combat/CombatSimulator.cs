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
    /// Une simulation, en tics (docs/BALANCE.md §1.3 et §7). À chaque pas :
    /// 1. on prend l'unité vivante dont l'instant d'action est le plus petit (départage : alternance des camps
    ///    en commençant par le joueur à chaque nouvel instant, puis colonne la plus à gauche, puis identifiant) ;
    /// 2. si une vague du Silence est due à cet instant ou avant, elle passe d'abord, puis on recalcule l'acteur ;
    /// 3. si l'instant suivant (vague ou action) est ≥ TimeLimit, le combat est nul ;
    /// 4. sinon l'unité lance son Ultime si sa jauge est pleine, sinon son Offensif ;
    /// 5. fin du combat vérifiée, puis seulement les Défensifs dont la condition est remplie (réactions).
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
        private long _lastActionTime = -1;
        private CombatSide _lastActingSide = CombatSide.Enemy;
        private int _silenceWaves;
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
                long waveTime = _settings.SilenceStartTime + (long)_settings.SilenceInterval * _silenceWaves;
                long nextTime = Math.Min(waveTime, actor.NextActionTime);
                if (nextTime >= _settings.TimeLimit)
                {
                    _time = _settings.TimeLimit;
                    End(CombatOutcome.Draw, CombatEndReason.TimeLimit);
                    break;
                }

                if (waveTime <= actor.NextActionTime)
                {
                    // À égalité, la vague passe avant l'acteur ; l'acteur est recalculé (il a pu mourir).
                    _time = waveTime;
                    SilenceWave();
                    CheckEnd();
                    ResolveReactions();
                    continue;
                }

                _actionIndex++;
                _time = actor.NextActionTime;
                _lastActionTime = _time;
                _lastActingSide = actor.Side;
                Emit(CombatEventType.TurnStarted, actor.Id, -1, 0, 0, 0);
                TakeTurn(actor);
                CheckEnd();
                ResolveReactions();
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

        /// <summary>Délai = coût × ReferenceSpeed / vitesse, division entière (arrondi vers le bas), minimum 1 tic.</summary>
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

        /// <summary>
        /// Départage de la frise (BALANCE §1.3) : à un nouvel instant, le joueur commence ; au même instant que la
        /// dernière action, c'est l'autre camp. Puis colonne la plus à gauche, puis identifiant (pas de rang).
        /// </summary>
        private bool ActsBefore(CombatUnit a, CombatUnit b)
        {
            if (a.NextActionTime != b.NextActionTime)
                return a.NextActionTime < b.NextActionTime;
            if (a.Side != b.Side)
            {
                CombatSide lastSide = a.NextActionTime == _lastActionTime ? _lastActingSide : CombatSide.Enemy;
                return a.Side != lastSide;
            }
            if (a.Column != b.Column)
                return a.Column < b.Column;
            return a.Id < b.Id;
        }

        private void TakeTurn(CombatUnit actor)
        {
            UnitDefinition definition = actor.Definition;

            if (definition.Ultimate != null && actor.Mana >= definition.MaxMana)
            {
                // L'Ultime consomme toute la jauge avant de produire ses effets.
                ChangeMana(actor, actor, -actor.Mana);
                actor.NextActionTime = _time + Delay(_settings.UltimateActionCost, definition.Speed);
                CastSkill(actor, definition.Ultimate, SkillSlot.Ultimate);
                return;
            }

            // Le délai est posé avant les effets : un étourdissement de soi-même s'ajoute à la prochaine action.
            actor.NextActionTime = _time + Delay(_settings.BasicActionCost, definition.Speed);
            CastSkill(actor, definition.Offensive, SkillSlot.Offensive);
            if (actor.IsAlive)
                ChangeMana(actor, actor, definition.ManaPerAttack ?? _settings.ManaPerBasicAttack);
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
                    target.Shield = ClampToInt((long)target.Shield + amount);
                    Emit(CombatEventType.ShieldGained, source.Id, target.Id, amount, 0, target.Shield);
                    break;
                }

                case EffectKind.Stun:
                    target.NextActionTime += effect.Flat;
                    Emit(CombatEventType.Stunned, source.Id, target.Id, effect.Flat, 0, ClampToInt(target.NextActionTime));
                    break;

                case EffectKind.ManaGain:
                    ChangeMana(source, target, effect.Flat);
                    break;

                case EffectKind.ManaDrain:
                    ChangeMana(source, target, -effect.Flat);
                    break;

                case EffectKind.ManaSteal:
                {
                    int stolen = Math.Min(effect.Flat, target.Mana);
                    ChangeMana(source, target, -stolen);
                    if (target != source)
                        ChangeMana(source, source, stolen); // au-delà de la jauge du voleur : perdu
                    break;
                }

                default:
                    throw new InvalidOperationException($"Effect {effect.Kind} is not applied per target.");
            }
        }

        /// <summary>
        /// Coup d'une unité : critique éventuel (tiré seulement si la chance est non nulle), puis armure
        /// (au moins 1 dégât), puis bouclier, puis PV. La victime survivante gagne son mana « par coup reçu ».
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

            target.HasBeenHit = true;
            ApplyDamage(source.Id, target, ClampToInt(amount), true, flags);
            if (target.IsAlive)
                ChangeMana(source, target, target.Definition.ManaPerHitTaken ?? _settings.ManaPerHitTaken);
        }

        /// <summary>Retire les dégâts du bouclier (si autorisé) puis des PV, journalise, gère la mort.</summary>
        private void ApplyDamage(int sourceId, CombatUnit target, int damage, bool shieldAbsorbs, int flags)
        {
            int absorbed = shieldAbsorbs ? Math.Min(target.Shield, damage) : 0;
            target.Shield -= absorbed;
            int lost = Math.Min(target.Health, damage - absorbed);
            target.Health -= lost;
            Emit(CombatEventType.Damage, sourceId, target.Id, lost, absorbed, target.Health, flags);

            if (!target.IsAlive)
            {
                // Mort et sortie du plateau : l'unité ne joue plus et libère sa case.
                target.Shield = 0;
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
                Emit(CombatEventType.ManaChanged, source.Id, target.Id, target.Mana - before, 0, target.Mana);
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
                Emit(CombatEventType.PositionChanged, source.Id, target.Id, (int)target.Side, (int)to, column);
                if (other != null)
                    Emit(CombatEventType.PositionChanged, source.Id, other.Id, (int)other.Side, (int)from, column);
            }
        }

        /// <summary>
        /// Vague n du Silence sur tous les combattants vivants (ordre des identifiants) : base + pas × (n - 1).
        /// Elle ignore l'armure et les boucliers, ne donne pas de mana et ne compte pas comme un coup reçu.
        /// </summary>
        private void SilenceWave()
        {
            _silenceWaves++;
            int damage = ClampToInt(_settings.SilenceBaseDamage + (long)_settings.SilenceDamageStep * (_silenceWaves - 1));
            Emit(CombatEventType.SilenceTick, -1, -1, damage, _silenceWaves, 0);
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
        /// Teste les Défensifs non encore testés dont la condition est remplie, dans l'ordre des identifiants, et
        /// recommence tant qu'un Défensif a changé l'état. Sans assez de mana, le Défensif est raté pour le combat
        /// (BALANCE §1.4), sauf si DefensiveWaitsForMana. Chaque Défensif part au plus une fois : la boucle est finie.
        /// Rien ne se déclenche une fois le combat terminé.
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
                    if (skill == null || !unit.IsAlive || unit.DefensiveUsed || !IsReactionReady(unit, skill))
                        continue;

                    if (unit.Mana < skill.ManaCost)
                    {
                        if (_settings.DefensiveWaitsForMana)
                            continue;

                        unit.DefensiveUsed = true;
                        Emit(CombatEventType.DefensiveFailed, unit.Id, -1, skill.ManaCost, 0, unit.Mana);
                        continue;
                    }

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
                case SkillTrigger.SelfHealthAtOrBelow:
                    return IsAtOrBelow(unit, skill);

                case SkillTrigger.FirstDamageTaken:
                    return unit.HasBeenHit;

                case SkillTrigger.AllyHealthAtOrBelow:
                    foreach (CombatUnit ally in _units)
                    {
                        if (ally.IsAlive && ally.Side == unit.Side && IsAtOrBelow(ally, skill))
                            return true;
                    }

                    return false;

                default:
                    return false;
            }
        }

        /// <summary>Seuil inclusif sans division : PV × dénominateur ≤ PVmax × numérateur (BALANCE §1.2).</summary>
        private static bool IsAtOrBelow(CombatUnit unit, SkillDefinition skill)
        {
            return (long)unit.Health * skill.ThresholdDenominator <= (long)unit.Definition.MaxHealth * skill.ThresholdNumerator;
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

        private static int ClampToInt(long value)
        {
            return value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;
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

            return new CombatResult(_outcome, _endReason, _actionIndex, _time,
                new ReadOnlyCollection<CombatEvent>(_events), new ReadOnlyCollection<CombatUnitInfo>(infos));
        }
    }
}
