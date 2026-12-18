using System;
using RogueLikeGame.Gameplay.Run;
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
    /// 4. sinon l'unité lance son Ultime si sa jauge est pleine, sinon son action périodique si elle est due, sinon son
    ///    Offensif (une unité charmée ne lance que son Offensif) ;
    /// 5. compétences à la mort, fin du combat vérifiée, puis seulement les Défensifs dont la condition est remplie
    ///    (réactions). Les Défensifs immédiats (coup mortel, premier coup, première Ultime adverse) partent pendant le coup.
    /// Les bonus de départ (CombatStartModifier) sont appliqués au tic 0, après les événements UnitPlaced.
    /// </summary>
    internal sealed partial class CombatRun
    {
        private readonly CombatSettings _settings;
        private readonly CombatBoard _board;
        private readonly List<CombatUnit> _units = new List<CombatUnit>();
        private readonly List<CombatEvent> _events = new List<CombatEvent>();
        private readonly List<CombatUnit> _pendingDeaths = new List<CombatUnit>();
        private readonly List<CombatStartModifier> _startModifiers;
        private readonly Pcg32 _critRandom;

        private int _actionIndex;
        private int _pursuitActions;
        private long _time;
        private long _lastActionTime = -1;
        private CombatSide _lastActingSide = CombatSide.Enemy;
        private int _silenceWaves;
        private bool _isOver;
        private readonly bool[] _vexationUsed = new bool[2];

        /// <summary>Bis (Reflets, 2 membres) : une fois par combat, après un Ultime allié, un autre Reflet gagne la moitié de sa jauge.</summary>
        private readonly bool[] _bisUsed = new bool[2];

        /// <summary>Relève (Ordre, 2 membres) : une fois par combat, le premier membre frappé abrite ses voisins.</summary>
        private readonly bool[] _releveUsed = new bool[2];

        /// <summary>Détour : le premier coup mortel du camp laisse sa cible à 1 PV.</summary>
        private readonly bool[] _detourUsed = new bool[2];
        private (bool Detour, bool Bis, bool Releve) _playerTriggers;

        private void ShieldNeighbours(CombatUnit source, int amount)
        {
            foreach (var ally in new List<CombatUnit>(_units))
                if (ally.Side == source.Side && ally.IsAlive && Targeting.AreNeighbours(ally, source))
                    ApplyEffect(source, ally, SkillEffect.Shield(0, amount), SkillSlot.Defensive);
        }

        /// <summary>Deux membres distincts hors invocations ou un membre sur une pierre runique.</summary>
        private bool FamilyActive(string[] family, CombatSide side) => _depth[(int)side].Count(family) >= 2;

        private static bool Spirit(CombatUnit unit) => !unit.IsSummon &&
            CombatFamilies.SpiritMember(unit.Definition);
        private CombatOutcome _outcome;
        private CombatEndReason _endReason;

        public CombatRun(CombatSetup setup)
        {
            _rules = setup;
            _settings = setup.Settings;
            _board = new CombatBoard(_settings.Columns);
            _critRandom = new Pcg32(setup.RandomState).Fork("combat/crit");

            // Ordre canonique (camp, rang, colonne) : le résultat ne dépend pas de l'ordre de la liste de placement.
            var placements = new List<UnitPlacement>(setup.Placements);
            placements.Sort(ComparePlacement);
            foreach (UnitPlacement placement in placements)
            {
                var unit = AddUnit(placement.Definition, placement.Side, placement.Row, placement.Column, false, -1, false);
                if (placement.Side == CombatSide.Player)
                    setup.Holds.TryGetValue((placement.Row, placement.Column), out unit.HoldFrom);
            }

            // Tri stable par case : l'ordre de la liste ne compte qu'entre modificateurs d'une même case.
            _startModifiers = new List<CombatStartModifier>(setup.StartModifiers);
            for (int i = 1; i < _startModifiers.Count; i++)
            {
                CombatStartModifier current = _startModifiers[i];
                int j = i - 1;
                while (j >= 0 && CompareCell(_startModifiers[j], current) > 0)
                {
                    _startModifiers[j + 1] = _startModifiers[j];
                    j--;
                }

                _startModifiers[j + 1] = current;
            }
        }

        public CombatResult Execute()
        {
            Play(int.MaxValue, null);
            Emit(CombatEventType.CombatEnded, -1, -1, (int)_outcome, (int)_endReason, 0);
            return BuildResult();
        }

        internal void Play(int limit, List<(int, long, UnitPlacement)> forecast)
        {
            Emit(CombatEventType.CombatStarted, -1, -1, _settings.Columns, _units.Count, 0);
            foreach (CombatUnit unit in _units)
                Emit(CombatEventType.UnitPlaced, unit.Id, -1, (int)unit.Side, (int)unit.Row, unit.Column);
            ApplyStartModifiers();
            ApplyTerrain();
            ApplyFamilies();
            OpenEncounter();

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
                    ResolveDeaths();
                    CheckEnd();
                    ResolveReactions();
                    continue;
                }

                _actionIndex++;
                _time = actor.NextActionTime;
                _lastActionTime = _time;
                _lastActingSide = actor.Side;
                Emit(CombatEventType.TurnStarted, actor.Id, -1, 0, 0, 0);
                if (forecast != null && forecast.Count < limit)
                {
                    forecast.Add((actor.Id, _time, new UnitPlacement(actor.Definition, actor.Side,
                        actor.StartRow, actor.StartColumn)));
                    if (forecast.Count >= limit) return;
                }
                actor.SpeedRemainder = 0;
                TickEffects(actor);
                if (!actor.IsAlive)
                {
                    ResolveDeaths();
                    CheckEnd();
                    ResolveReactions();
                    continue;
                }
                if (!SkipFrozenTurn(actor)) TakeTurn(actor);
                FinishEffects(actor);
                ResolveDeaths();
                CheckEnd();
                ResolveReactions();
            }
        }

        private static int ComparePlacement(UnitPlacement a, UnitPlacement b)
        {
            if (a.Side != b.Side)
                return a.Side < b.Side ? -1 : 1;
            if (a.Row != b.Row)
                return a.Row < b.Row ? -1 : 1;
            return a.Column.CompareTo(b.Column); // unique par camp et rang (validé par CombatSetup)
        }

        private static int CompareCell(CombatStartModifier a, CombatStartModifier b)
        {
            if (a.Side != b.Side)
                return a.Side < b.Side ? -1 : 1;
            if (a.Row != b.Row)
                return a.Row < b.Row ? -1 : 1;
            return a.Column.CompareTo(b.Column);
        }

        /// <summary>
        /// Bonus de départ (tic 0, après UnitPlaced), modificateur par modificateur : PV max, attaque, armure, bouclier,
        /// mana (plafonné à la jauge), puis compétence à la mort et changements de l'Offensif. Source = -1.
        /// </summary>
        /// <summary>Remontage (Atelier, 2 membres) : l'allié devant un membre commence avec du mana. Arme la Tournée.</summary>
        private void ApplyFamilies()
        {
            foreach (CombatSide side in new[] { CombatSide.Player, CombatSide.Enemy })
            {
                var depth = _depth[(int)side] = new FamilyDepth(side, this);
                depth.Open(this, side);
                if (!FamilyActive(CombatFamilies.Atelier, side)) continue;
                foreach (var back in _units)
                    if (back.Side == side && back.Row == BoardRow.Back && !back.IsSummon && CombatFamilies.Has(CombatFamilies.Atelier, back.Definition))
                    {
                        CombatUnit front = _units.Find(u => u.Side == side && u.Row == BoardRow.Front && u.Hex.SameLine(back.Hex));
                        if (front != null && front.IsAlive) ChangeMana(back, front, CombatFamilies.RemontageMana);
                    }
            }
        }

        private void ApplyStartModifiers()
        {
            var changedOffensives = new List<CombatUnit>();
            var targetingOverrides = new List<TargetRule?>();
            var extraEffects = new List<List<SkillEffect>>();

            foreach (CombatStartModifier modifier in _startModifiers)
            {
                CombatUnit unit = _board.Get(modifier.Side, modifier.Row, modifier.Column);
                int advance = 0;
                foreach (var source in modifier.Sources)
                {
                    var effect = source.effects;
                    advance += effect.FirstAdvance;
                    unit.Recovery += effect.Recovery;
                    unit.OffensiveMana += effect.OffensiveMana;
                    unit.LowHealthMana += effect.LowHealthMana;
                    unit.HalfStun |= effect.HalfStun;
                    unit.NormalUltimate |= effect.NormalUltimate;
                    if (effect.Priority > unit.Priority) unit.Priority = effect.Priority;
                    if (effect.Rule != ItemRule.None) unit.RulesMask |= 1 << (int)effect.Rule;
                }
                if (modifier.BonusElement != Element.None)
                    unit.BonusElement = modifier.BonusElement;
                if (advance > 0)
                    unit.NextActionTime = Math.Max(Floor(unit), unit.NextActionTime - Math.Min(advance, unit.NextActionTime / 2));
                if (modifier.MaxHealth > 0)
                {
                    unit.MaxHealth = ClampToInt((long)unit.MaxHealth + modifier.MaxHealth);
                    unit.Health = unit.MaxHealth;
                    Emit(CombatEventType.StatChanged, -1, unit.Id, modifier.MaxHealth, (int)UnitStat.MaxHealth, 0);
                }

                if (modifier.Attack != 0)
                {
                    unit.AddModifier(UnitStat.Attack, modifier.Attack, long.MaxValue, false);
                    Emit(CombatEventType.StatChanged, -1, unit.Id, modifier.Attack, (int)UnitStat.Attack, 0);
                }

                if (modifier.Armor != 0)
                {
                    unit.AddModifier(UnitStat.Armor, modifier.Armor, long.MaxValue, false);
                    Emit(CombatEventType.StatChanged, -1, unit.Id, modifier.Armor, (int)UnitStat.Armor, 0);
                }

                if (modifier.Shield > 0)
                {
                    unit.Shield = ClampToInt((long)unit.Shield + modifier.Shield);
                    Emit(CombatEventType.ShieldGained, -1, unit.Id, modifier.Shield, 0, unit.Shield);
                }

                int mana = modifier.Mana;
                if (modifier.CapStartingMana)
                    mana = Math.Min(mana, Math.Max(0, unit.Definition.MaxMana - 10) - unit.Mana);
                if (mana != 0) ChangeMana(-1, unit, mana);

                if (modifier.OnDeath != null)
                    unit.DeathSkills.Add(modifier.OnDeath);

                if (modifier.OffensiveTargeting.HasValue || modifier.OffensiveExtraEffects.Count > 0)
                {
                    int index = changedOffensives.IndexOf(unit);
                    if (index < 0)
                    {
                        index = changedOffensives.Count;
                        changedOffensives.Add(unit);
                        targetingOverrides.Add(null);
                        extraEffects.Add(new List<SkillEffect>());
                    }

                    if (modifier.OffensiveTargeting.HasValue)
                        targetingOverrides[index] = modifier.OffensiveTargeting;
                    extraEffects[index].AddRange(modifier.OffensiveExtraEffects);
                }
            }

            for (int i = 0; i < changedOffensives.Count; i++)
            {
                CombatUnit unit = changedOffensives[i];
                SkillDefinition original = unit.Offensive;
                var effects = new List<SkillEffect>(original.Effects);
                effects.AddRange(extraEffects[i]);
                unit.Offensive = original.With(targetingOverrides[i], effects);
            }
        }

        private CombatUnit AddUnit(UnitDefinition definition, CombatSide side, BoardRow row, int column,
            bool isSummon, int summonerId, bool countsForVictory, HexCoord? position = null)
        {
            var unit = new CombatUnit(_units.Count, definition, side, row, column, isSummon, summonerId, countsForVictory);
            unit.NextActionTime = _time + Delay(unit, _settings.BasicActionCost, definition.Speed);
            _units.Add(unit);
            _board.Place(unit, row, column, position);
            return unit;
        }

        /// <summary>Délai = coût × ReferenceSpeed / vitesse, division entière (arrondi vers le bas), minimum 1 tic.</summary>
        private long Delay(CombatUnit unit, int cost, int speed, long percent = 100)
        {
            long work = (long)cost * _settings.ReferenceSpeed;
            long rate = speed * percent;
            long delay = percent == 100 ? work / speed : work * 100 / rate;
            return Math.Max(Floor(unit), delay);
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
        /// dernière action, c'est l'autre camp. Puis identifiant.
        /// </summary>
        private bool ActsBefore(CombatUnit a, CombatUnit b)
        {
            if (a.NextActionTime != b.NextActionTime)
                return a.NextActionTime < b.NextActionTime;
            if (a.Priority != b.Priority && (a.Side != b.Side ||
                a.Priority == TiePriority.Always || b.Priority == TiePriority.Always))
                return a.Priority > b.Priority;
            if (a.Side != b.Side)
            {
                CombatSide lastSide = a.NextActionTime == _lastActionTime ? _lastActingSide : CombatSide.Enemy;
                return a.Side != lastSide;
            }
            return a.Id < b.Id;
        }

        private void TakeTurn(CombatUnit actor)
        {
            UnitDefinition definition = actor.Definition;
            actor.HiddenUntilNextAction = false;
            actor.ActionCount++;
            Pendulum(actor);
            SkillDefinition periodic = definition.Periodic;
            if (periodic != null && actor.ActionCount % periodic.ActionInterval == 0)
                actor.PeriodicPending = true;

            // Une unité charmée ne lance ni Ultime ni action périodique (BALANCE §6.3).
            bool charmed = actor.IsCharmed(_time);
            bool ready = !charmed && !IsMuted(actor) && definition.Ultimate != null && actor.Mana >= definition.MaxMana;
            bool held = ready && actor.HoldFrom > 0 && _actionIndex >= actor.HoldFrom;
            if (held)
            {
                actor.HoldFrom = 0;
                Emit(CombatEventType.UltimateHeld, actor.Id, -1, 0, 0, 0);
            }
            else if (ready)
            {
                // L'Ultime consomme toute la jauge avant de produire ses effets.
                ChangeMana(actor, actor, -actor.Mana);
                actor.NextActionTime = _time + Delay(actor, actor.NormalUltimate
                    ? _settings.BasicActionCost : _settings.UltimateActionCost, definition.Speed, SpeedPercent(actor));
                CastSkill(actor, actor.InPhaseTwo ? definition.PhaseTwo : definition.Ultimate, SkillSlot.Ultimate);
                _depth[(int)actor.Side].AfterUltimate(this, actor);
                if (actor.IsAlive && definition.Principal && Has(actor, ExpeditionRelic.MadPendulum))
                    ApplyLasting(actor, actor, SkillEffect.Lasting(EffectKind.Haste, 30, 2));
                if (actor.IsAlive && actor.HasRule(ItemRule.OverdriveGear))
                {
                    ApplyLasting(actor, actor, SkillEffect.Lasting(EffectKind.Haste, 30, 2));
                    CombatUnit mate = null;
                    foreach (var u in _units)
                        if (u != actor && u.IsAlive && u.Side == actor.Side && u.Hex.SameLine(actor.Hex) &&
                            (mate == null || u.Hex.Distance(actor.Hex) < mate.Hex.Distance(actor.Hex))) mate = u;
                    if (mate != null && mate.IsAlive)
                    {
                        long floor = Math.Max(_time, mate.StunnedUntil) + Floor(mate);
                        if (mate.NextActionTime > floor)
                            mate.NextActionTime = Math.Max(floor, mate.NextActionTime - 4);
                    }
                }
                bool mirror = Has(actor, ExpeditionRelic.SplitMirror);
                if (actor.IsAlive && (mirror ? _echoes < 4 && FamilyActive(CombatFamilies.Reflets, actor.Side) : !_bisUsed[(int)actor.Side] && FamilyActive(CombatFamilies.Reflets, actor.Side)))
                    foreach (var echo in _units)
                        if ((!mirror || Owner(echo) == Owner(actor)) && echo != actor && echo.Side == actor.Side && echo.IsAlive && !echo.IsSummon &&
                            CombatFamilies.Has(CombatFamilies.Reflets, echo.Definition))
                        {
                            if (mirror) _echoes++;
                            _bisUsed[(int)actor.Side] = true;
                            if (actor.Side == CombatSide.Player) _playerTriggers.Bis = true;
                            ChangeMana(actor, echo, echo.Definition.MaxMana / (mirror ? 4 : 2));
                            break;
                        }
                return;
            }

            // Le délai est posé avant les effets : un étourdissement de soi-même s'ajoute à la prochaine action.
            actor.NextActionTime = _time + Delay(actor, _settings.BasicActionCost, definition.Speed, SpeedPercent(actor));
            if (!held && !charmed && actor.PeriodicPending)
            {
                // Action périodique à la place de l'Offensif : même délai, même gain de mana (BALANCE §6.4).
                actor.PeriodicPending = false;
                CastSkill(actor, periodic, SkillSlot.Periodic);
            }
            else
            {
                if (actor.Recovery > 0)
                    actor.NextActionTime = Math.Max(_time + Floor(actor), actor.NextActionTime - actor.Recovery);
                var skill = PassageSkill(actor, actor.Offensive);
                var targets = new List<CombatUnit>();
                // Après deux tentatives par combattant sans contact, rompre les poursuites croisées.
                bool breakPursuit = _pursuitActions >= 2 * _units.Count;
                Targeting.Select(skill, actor, _units, targets, _time, !charmed && breakPursuit);
                if (targets.Count > 0 && (targets[0].Side == actor.Side) == charmed &&
                    actor.Hex.Distance(targets[0].Hex) > definition.Range)
                {
                    int cost = ClampToInt(Delay(actor, 60, definition.Speed, SpeedPercent(actor)));
                    actor.NextActionTime = _time + cost;
                    _pursuitActions++;
                    if (_board.Step(actor, targets[0], breakPursuit))
                    {
                        Emit(CombatEventType.UnitMoved, actor.Id, targets[0].Id, actor.Hex.Q, actor.Hex.R, cost);
                        EnterTile(actor);
                        OnUnitMoved();
                    }
                    return;
                }
                actor.PreviousStep = null;
                actor.Reversals = 0;
                if (targets.Count > 0 && targets[0].Side != actor.Side) _pursuitActions = 0;
                if (skill != actor.Offensive) actor.Passage = false;
                CastSkill(actor, skill, SkillSlot.Offensive, targets);
                if (actor.IsAlive && !actor.TourneeServed && FamilyActive(CombatFamilies.Chope, actor.Side) && !actor.IsSummon &&
                    CombatFamilies.Has(CombatFamilies.Chope, actor.Definition))
                {
                    actor.TourneeServed = true;
                    foreach (var ally in new List<CombatUnit>(_units))
                        if (ally.Side == actor.Side && ally.IsAlive && Targeting.AreNeighbours(ally, actor))
                            ApplyEffect(actor, ally, SkillEffect.Heal(0, CombatFamilies.TourneeHeal), SkillSlot.Offensive);
                }
                if (actor.IsAlive && actor.OffensiveMana > 0)
                    ChangeMana(actor, actor, actor.OffensiveMana);
            }

            if (actor.IsAlive)
                ChangeMana(actor, actor, definition.ManaPerAttack ?? _settings.ManaPerBasicAttack);
        }

        private static SkillDefinition PassageSkill(CombatUnit caster, SkillDefinition skill)
        {
            if (caster.Passage && skill.ExtraTargets == 0 &&
                skill.Targeting is TargetRule.EnemyMelee or TargetRule.EnemyRanged or TargetRule.EnemyBackRowFirst
                    or TargetRule.EnemyLowestHealth or TargetRule.EnemyHighestAttack or TargetRule.EnemyIsolated
                    or TargetRule.EnemyBackRowLowestHealth or TargetRule.EnemyHighestMana)
            {
                return skill.With(TargetRule.EnemyHighestMana);
            }
            return skill;
        }

        /// <summary>
        /// Cibles choisies une fois, puis effets dans l'ordre. Pour une Ultime, les cibles adverses testent d'abord leur
        /// Défensif FirstEnemyUltimate et consomment une protection d'Ultime : les effets ne les touchent pas. Une
        /// compétence à la mort (OnDeath) s'exécute alors que son lanceur est mort ; ses effets de portée Self sont ignorés.
        /// </summary>
        private void CastSkill(CombatUnit caster, SkillDefinition skill, SkillSlot slot, List<CombatUnit> targets = null)
        {
            if (targets == null)
            {
                targets = new List<CombatUnit>();
                Targeting.Select(skill, caster, _units, targets, _time);
            }
            // Une compétence de soutien peut aussi viser un ennemi (Soupe brûlante).
            // Le ciblage allié reste séparé des cibles de l'annonce et des protections.
            var allTargets = targets;
            CombatUnit melee = null;
            foreach (var effect in skill.Effects)
                if (effect.Scope == EffectScope.MeleeEnemy)
                {
                    var enemies = new List<CombatUnit>();
                    Targeting.Select(skill.With(TargetRule.EnemyMelee, extraTargets: 0), caster, _units, enemies, _time);
                    if (enemies.Count != 0)
                    {
                        melee = enemies[0];
                        if (!targets.Contains(melee)) allTargets = new List<CombatUnit>(targets) { melee };
                    }
                    break;
                }
            Emit(CombatEventType.SkillUsed, caster.Id, allTargets.Count > 0 ? allTargets[0].Id : -1, (int)slot, allTargets.Count, 0);

            int announcement = _events.Count;
            if (caster.Effects.Count > 0 && slot != SkillSlot.OnDeath && allTargets.Count > 0)
                foreach (var hit in skill.Effects)
                    if (hit.Kind == EffectKind.Damage && (hit.Flat > 0 || hit.Percent > 0))
                    {
                        TickBleed(caster);
                        if (!caster.IsAlive) return;
                        break;
                    }

            // Les anciens Éveils sans impulsion s'activent avec la compétence elle-même.
            void Activate()
            {
                caster.AwakeningAction = _actionIndex;
                Purify(caster);
            }
            bool pending = caster.AwakeningAction < 0 && caster.Definition.Awakening?.Slot == slot &&
                !caster.IsCharmed(_time);
            if (pending)
            {
                bool pulse = false;
                foreach (var effect in skill.Effects)
                    if (effect.Scope is EffectScope.OpeningAllies or EffectScope.OpeningEnemies) pulse = true;
                if (!pulse) Activate();
            }

            long damage = 0;
            List<CombatUnit> warded = slot == SkillSlot.Ultimate ? ResolveUltimateWards(caster, allTargets) : null;
            var (combo, partner) = slot == SkillSlot.Ultimate && allTargets.Exists(u =>
                u.IsAlive && u.Side != caster.Side && warded?.Contains(u) != true)
                ? FindCombo(caster, announcement) : (UltimateCombo.None, null);
            var (second, secondPartner) = combo != UltimateCombo.None && Has(caster, ExpeditionRelic.SplitMirror)
                ? FindCombo(caster, announcement + 1, partner.Id) : (UltimateCombo.None, null);
            int assistance = second != UltimateCombo.None ? 75 : combo != UltimateCombo.None ? 50 : 0;
            // Figer la jauge avant les dégâts et le gain de mana du coup reçu.
            bool halfMana = targets.Count == 1 && targets[0].Mana <= targets[0].Definition.MaxMana / 2;
            int healedNeighbours = 0;
            bool fromTheDead = slot == SkillSlot.OnDeath;

            foreach (SkillEffect effect in skill.Effects)
            {
                if (!fromTheDead && !caster.IsAlive)
                    break;

                if (effect.Scope == EffectScope.MeleeEnemy)
                {
                    if (melee != null && melee.IsAlive && warded?.Contains(melee) != true)
                        damage += ApplyEffect(caster, melee, effect, slot, assistance);
                    continue;
                }

                if (effect.Kind == EffectKind.Summon)
                {
                    Summon(caster, effect);
                    continue;
                }

                if (effect.Kind == EffectKind.SwapRows)
                {
                    SwapRows(caster, effect.Scope == EffectScope.Self ? new List<CombatUnit> { caster } : Unwarded(targets, warded));
                    continue;
                }

                if (effect.Kind == EffectKind.SwapWithCaster)
                {
                    SwapWithCaster(caster, Unwarded(targets, warded));
                    continue;
                }

                if (effect.Scope == EffectScope.Self)
                {
                    if (caster.IsAlive)
                        ApplyEffect(caster, caster, effect, slot);
                    continue;
                }

                if (effect.Scope is EffectScope.OpeningAllies or EffectScope.OpeningEnemies)
                {
                    if (!pending) continue;
                    bool friendly = effect.Scope == EffectScope.OpeningAllies;
                    foreach (var target in new List<CombatUnit>(_units))
                        if (target.IsAlive && !target.IsCharmed(_time) && (target.Side == caster.Side) == friendly)
                        {
                            if (caster.AwakeningAction < 0) Activate();
                            damage += ApplyEffect(caster, target, effect, slot);
                        }
                    continue;
                }

                if (effect.Scope == EffectScope.SelfAndNeighbours)
                {
                    foreach (var ally in _units)
                    {
                        if (!ally.IsAlive || ally.Side != caster.Side || ally.IsCharmed(_time) ||
                            ally != caster && !Targeting.AreNeighbours(ally, caster)) continue;
                        int before = ally.Health;
                        ApplyEffect(caster, ally, effect, slot);
                        if (ally != caster && ally.Health > before) healedNeighbours++;
                    }
                    continue;
                }

                if (effect.Scope is EffectScope.AlliedFront or EffectScope.AlliedColumn)
                {
                    bool inverted = caster.IsCharmed(_time);
                    foreach (var ally in _units)
                        if (ally.IsAlive && !ally.IsCharmed(_time) && (ally.Side == caster.Side) != inverted &&
                            (effect.Scope == EffectScope.AlliedFront ? ally.Rank == BoardRow.Front : ally.Hex.SameLine(caster.Hex)))
                            ApplyEffect(caster, ally, effect, slot);
                    continue;
                }

                if (effect.Scope == EffectScope.AdjacentAllies)
                {
                    // Ordre des identifiants : déterministe. Les voisins sont lus au moment de l'effet.
                    for (int i = 0; i < _units.Count; i++)
                    {
                        CombatUnit unit = _units[i];
                        if (unit != caster && unit.IsAlive && unit.Side == caster.Side && !unit.IsCharmed(_time)
                            && Targeting.AreNeighbours(unit, caster))
                            ApplyEffect(caster, unit, effect, slot);
                    }

                    continue;
                }

                if (effect.Scope == EffectScope.WhileShielded && caster.Shield <= 0) continue;
                var resolved = effect;
                if (effect.Scope == EffectScope.HalfMana)
                {
                    if (effect.Kind == EffectKind.Mute && !halfMana) continue;
                    if (effect.Kind == EffectKind.Damage && halfMana)
                        resolved = SkillEffect.Damage(effect.Percent, effect.Flat * 2);
                }
                if (skill.Targeting == TargetRule.EnemyRangedColumn && targets.Count >= 2 && effect.Kind == EffectKind.Damage)
                    resolved = SkillEffect.Damage(effect.Percent, effect.Flat + 10);
                if (effect.Scope == EffectScope.FallenAllies)
                {
                    int fallen = 0;
                    // Le retour d’un Esprit crée une invocation. Seul le corps initial compte.
                    foreach (var ally in _units)
                        if (ally.Side == caster.Side && !ally.IsSummon && !ally.IsAlive && ++fallen == 2) break;
                    resolved = SkillEffect.Heal(effect.Percent, effect.Flat + 5 * fallen);
                }
                if (effect.Kind == EffectKind.Damage && effect.Scope == EffectScope.Targets && healedNeighbours > 0)
                    resolved = SkillEffect.Damage(effect.Percent, effect.Flat + 6 * Math.Min(3, healedNeighbours));

                for (int i = 0; i < targets.Count; i++)
                {
                    if ((effect.Scope == EffectScope.PrimaryTarget && i != 0) || (effect.Scope == EffectScope.SecondaryTargets && i == 0))
                        continue;

                    CombatUnit target = targets[i];
                    if (effect.Scope is EffectScope.DirectFront or EffectScope.OtherFront)
                    {
                        bool direct = caster.Hex.SameLine(target.Hex) && caster.Hex.InRing(target.Hex) && caster.Hex.InArc(target.Hex, caster.Side);
                        if (direct != (effect.Scope == EffectScope.DirectFront)) continue;
                    }
                    if (target.IsAlive && (warded == null || !warded.Contains(target)))
                        damage += ApplyEffect(caster, target, resolved, slot, assistance);
                }
            }

            if (slot == SkillSlot.Ultimate && caster.IsAlive && caster.Definition.Principal &&
                Has(caster, ExpeditionRelic.ClockworkFrost))
                foreach (var enemy in allTargets)
                    if (enemy.IsAlive && enemy.Side != caster.Side && warded?.Contains(enemy) != true)
                        ApplyLasting(caster, enemy, SkillEffect.Lasting(EffectKind.Slow, 25, 2));

            if (combo != UltimateCombo.None && caster.IsAlive)
                ResolveCombo(combo, caster, partner, allTargets, warded, ClampToInt(damage));
            if (second != UltimateCombo.None && caster.IsAlive)
                ResolveCombo(second, caster, secondPartner, allTargets, warded, ClampToInt(damage));
        }

        private static List<CombatUnit> Unwarded(List<CombatUnit> targets, List<CombatUnit> warded)
        {
            if (warded == null)
                return targets;

            var list = new List<CombatUnit>(targets);
            list.RemoveAll(warded.Contains);
            return list;
        }

        /// <summary>Cibles adverses d'une Ultime : Défensif FirstEnemyUltimate, puis consommation d'une protection d'Ultime.</summary>
        private List<CombatUnit> ResolveUltimateWards(CombatUnit caster, List<CombatUnit> targets)
        {
            List<CombatUnit> warded = null;
            foreach (CombatUnit target in targets)
            {
                if (!target.IsAlive || target.Side == caster.Side)
                    continue;

                SkillDefinition defensive = target.Definition.Defensive;
                if (defensive != null && defensive.Trigger == SkillTrigger.FirstEnemyUltimate)
                    TryImmediateDefensive(target);

                if (target.UltimateWards > 0)
                {
                    target.UltimateWards--;
                    Emit(CombatEventType.EffectNegated, caster.Id, target.Id, (int)CombatStatus.UltimateWard, 0, target.UltimateWards);
                    if (warded == null)
                        warded = new List<CombatUnit>();
                    warded.Add(target);
                }
            }

            return warded;
        }

        /// <summary>Défensif immédiat (LethalHit, FirstHitReceived, FirstEnemyUltimate) : mêmes règles de mana que les réactions.</summary>
        private void TryImmediateDefensive(CombatUnit unit)
        {
            SkillDefinition skill = unit.Definition.Defensive;
            if (unit.DefensiveUsed || !unit.IsAlive || unit.IsCharmed(_time))
                return;

            if (unit.Mana < skill.ManaCost)
            {
                if (_settings.DefensiveWaitsForMana)
                    return;

                unit.ConsumeDefensive(true);
                Emit(CombatEventType.DefensiveFailed, unit.Id, -1, skill.ManaCost, 0, unit.Mana);
                return;
            }

            unit.ConsumeDefensive(false);
            ChangeMana(unit, unit, -skill.ManaCost);
            CastSkill(unit, skill, SkillSlot.Defensive);
        }

        /// <summary>Attaque du lanceur pour une compétence : modificateurs, et malus hors rang sur l'Offensif seulement (BALANCE §1.5).</summary>
        private int AttackOf(CombatUnit unit, SkillSlot slot)
        {
            BoardRow? preferred = unit.Definition.PreferredRow;
            bool offRow = slot == SkillSlot.Offensive && preferred.HasValue && unit.Rank != preferred.Value;
            return unit.GetAttack(_time, offRow ? -_settings.OffRowAttackPenalty : 0);
        }

        private int ApplyEffect(CombatUnit source, CombatUnit target, SkillEffect effect, SkillSlot slot, int assisted = 0)
        {
            switch (effect.Kind)
            {
                case EffectKind.Damage:
                    // Seul un effet explicitement nul (0 % et 0 fixe) ne frappe pas ; tout autre coup fait au moins 1.
                    if (effect.Percent == 0 && effect.Flat == 0)
                        break;
                    if (slot == SkillSlot.Offensive && source.Side != target.Side)
                    {
                        if (source.Definition.Principal)
                        {
                            if (Has(source, ExpeditionRelic.CrackedVial))
                                ApplyLasting(source, target, SkillEffect.Lasting(EffectKind.Poison, 3, 3));
                            if (source.Definition.Element == Element.Flame && Has(source, ExpeditionRelic.SootFuse))
                                ApplyLasting(source, target, SkillEffect.Lasting(EffectKind.Burn, 3, 2));
                        }
                        if (source.HasRule(ItemRule.AlambicDart))
                        {
                            ApplyLasting(source, target, SkillEffect.Lasting(EffectKind.Poison, 2, 3));
                            if ((target.Effects.Find(e => e.Kind == EffectKind.Poison)?.Power ?? 0) >= 5)
                                ApplyLasting(source, target, SkillEffect.Lasting(EffectKind.Mark, 25, 2));
                        }
                    }
                    int raw = effect.ComputeAmount(AttackOf(source, slot));
                    if (slot == SkillSlot.Offensive && source.HasRule(ItemRule.AegisHammer) && source.Shield > 0)
                        raw = ClampToInt((long)raw + Math.Min(30, source.Shield / 2));
                    return DealDamage(source, target, raw, assisted: assisted);

                case EffectKind.Heal:
                {
                    Heal(source, target, effect.ComputeAmount(AttackOf(source, slot)), false);
                    break;
                }

                case EffectKind.Shield:
                {
                    int amount = effect.ComputeAmount(AttackOf(source, slot));
                    target.Shield = ClampToInt((long)target.Shield + amount);
                    Emit(CombatEventType.ShieldGained, source.Id, target.Id, amount, 0, target.Shield);
                    break;
                }

                case EffectKind.Stun:
                    int stun = target.HalfStun ? effect.Flat / 2 : effect.Flat;
                    target.StunnedUntil = Math.Max(_time, target.StunnedUntil) + stun;
                    target.NextActionTime += stun;
                    Emit(CombatEventType.Stunned, source.Id, target.Id, stun, 0, ClampToInt(target.NextActionTime));
                    if (source.Side != target.Side && Has(source, ExpeditionRelic.ClockworkFrost))
                        ApplyClockworkFrost(source, target);
                    break;

                case EffectKind.ManaGain:
                    ChangeMana(source, target, effect.Flat);
                    break;

                case EffectKind.ManaDrain:
                {
                    int before = target.Mana;
                    ChangeMana(source, target, -effect.Flat);
                    ApplyInkSiphon(source, target, before - target.Mana);
                    break;
                }

                case EffectKind.ManaSteal:
                {
                    int stolen = Math.Min(effect.Flat, target.Mana);
                    ChangeMana(source, target, -stolen);
                    if (target != source)
                        ChangeMana(source, source, stolen); // au-delà de la jauge du voleur : perdu
                    ApplyInkSiphon(source, target, stolen);
                    break;
                }

                case EffectKind.AttackBuff:
                case EffectKind.ArmorBuff:
                {
                    UnitStat stat = effect.Kind == EffectKind.AttackBuff ? UnitStat.Attack : UnitStat.Armor;
                    long expiresAt = effect.Flat == 0 ? long.MaxValue : _time + effect.Flat;
                    target.AddModifier(stat, effect.StatAmount, expiresAt, effect.StrongestOnly);
                    Emit(CombatEventType.StatChanged, source.Id, target.Id, effect.StatAmount, (int)stat, effect.Flat);
                    break;
                }

                case EffectKind.Taunt:
                    target.TauntUntil = Math.Max(target.TauntUntil, _time + effect.Flat);
                    Emit(CombatEventType.StatusApplied, source.Id, target.Id, (int)CombatStatus.Taunt, effect.Flat,
                        ClampToInt(target.TauntUntil));
                    break;

                case EffectKind.Stealth:
                    if (effect.Flat == 0)
                        target.HiddenUntilNextAction = true;
                    else
                        target.HiddenUntil = Math.Max(target.HiddenUntil, _time + effect.Flat);
                    Emit(CombatEventType.StatusApplied, source.Id, target.Id, (int)CombatStatus.Stealth, effect.Flat,
                        effect.Flat == 0 ? 0 : ClampToInt(target.HiddenUntil));
                    break;

                case EffectKind.Charm:
                    target.CharmedUntil = Math.Max(target.CharmedUntil, _time + effect.Flat);
                    Emit(CombatEventType.StatusApplied, source.Id, target.Id, (int)CombatStatus.Charm, effect.Flat,
                        ClampToInt(target.CharmedUntil));
                    break;

                case EffectKind.NegateNextHit:
                    target.HitNegations = ClampToInt((long)target.HitNegations + effect.Flat);
                    Emit(CombatEventType.StatusApplied, source.Id, target.Id, (int)CombatStatus.HitNegation, effect.Flat,
                        target.HitNegations);
                    break;

                case EffectKind.NegateNextUltimate:
                    target.UltimateWards = ClampToInt((long)target.UltimateWards + effect.Flat);
                    Emit(CombatEventType.StatusApplied, source.Id, target.Id, (int)CombatStatus.UltimateWard, effect.Flat,
                        target.UltimateWards);
                    break;

                case >= EffectKind.Poison and <= EffectKind.Freeze:
                    ApplyLasting(source, target, effect);
                    break;

                default:
                    throw new InvalidOperationException($"Effect {effect.Kind} is not applied per target.");
            }
            return 0;
        }

        /// <summary>
        /// Coup d'une unité : critique éventuel (tiré seulement si la chance est non nulle), puis armure (au moins 1 dégât,
        /// même pour une valeur brute de 0, BALANCE §1.2). Ensuite, avant l'application : Défensif immédiat de la cible
        /// (FirstHitReceived, ou LethalHit si le coup la mettrait à 0 PV), puis annulation par une charge NegateNextHit
        /// (le coup annulé ne compte pas comme coup reçu, BALANCE §1.4). Sinon bouclier, puis PV ; la victime survivante
        /// gagne son mana « par coup reçu ».
        /// </summary>
        private int DealDamage(CombatUnit source, CombatUnit target, int rawAmount, bool fixedDamage = false, int assisted = 0)
        {
            long amount = rawAmount < 0 ? 0 : rawAmount;
            int flags = CombatEventFlags.None;
            int critChance = source.Definition.CritChancePercent;
            if (!fixedDamage && critChance > 0 && _critRandom.Chance(critChance, 100))
            {
                amount = amount * _settings.CritDamagePercent / 100;
                flags |= CombatEventFlags.Critical;
            }

            if (source.Terrain == TerrainKind.Altar)
                amount = amount * (Has(source, ExpeditionRelic.SurveyorCompass) ? 140 : 120) / 100;
            amount -= target.GetArmor(_time);
            if (amount < 1)
                amount = 1;
            if (assisted > 0) amount += amount * assisted / 100;
            int damage = ClampToInt(amount);

            SkillDefinition defensive = target.Definition.Defensive;
            if (defensive != null && !target.DefensiveUsed
                && (defensive.Trigger == SkillTrigger.FirstHitReceived
                    || (defensive.Trigger == SkillTrigger.LethalHit && IncomingShare(target, damage) >= (long)target.Shield + target.Health)))
            {
                TryImmediateDefensive(target);
                if (!target.IsAlive)
                    return 0;
            }

            if (target.HitNegations > 0)
            {
                target.HitNegations--;
                if (target.MistCharges > 0) target.MistCharges--;
                Emit(CombatEventType.EffectNegated, source.Id, target.Id, (int)CombatStatus.HitNegation, 0, target.HitNegations);
                return 0;
            }

            target.HasBeenHit = true;
            target.RearmDefensive();
            if (target.Shield > 0 && Has(target, ExpeditionRelic.CoffinNail))
                ReflectShield(source, target);
            int before = target.Health;
            ApplyDamage(source.Id, target, damage, true, flags);
            if (target.IsAlive && target.Terrain == TerrainKind.Embers)
                ApplyEffect(source, target, SkillEffect.Lasting(EffectKind.Burn,
                    Has(target, ExpeditionRelic.SurveyorCompass) ? 2 : 1, 2), SkillSlot.Offensive);
            if (!_releveUsed[(int)target.Side] && FamilyActive(CombatFamilies.Ordre, target.Side) && !target.IsSummon && CombatFamilies.Has(CombatFamilies.Ordre, target.Definition))
            {
                _releveUsed[(int)target.Side] = true;
                if (target.Side == CombatSide.Player) _playerTriggers.Releve = true;
                ShieldNeighbours(target, CombatFamilies.ReleveShield);
                _depth[(int)target.Side].Relief(this, target);
            }
            if (target.IsAlive)
                ChangeMana(source, target, target.Definition.ManaPerHitTaken ?? _settings.ManaPerHitTaken);
            return before - target.Health;
        }

        private void Detour(CombatUnit unit)
        {
            var next = _board.NearestFree(unit.Hex, unit.Side, false);
            Shift(unit, unit, next);
        }

        /// <summary>Retire les dégâts du bouclier (si autorisé) puis des PV, journalise, gère la mort.</summary>
        private static int MarkedDamage(CombatUnit unit, int damage)
        {
            var mark = unit.Effects.Find(e => e.Kind == EffectKind.Mark);
            return mark == null ? damage : ClampToInt(damage * (100L + mark.Power) / 100);
        }

        private static int IncomingShare(CombatUnit unit, int damage) =>
            MarkedDamage(unit, unit.Effects.Exists(e => e.Kind == EffectKind.SoulLink) ? damage - damage / 2 : damage);

        private void ApplyDamage(int sourceId, CombatUnit target, int damage, bool shieldAbsorbs, int flags, LastingEffect tick = null)
        {
            // Part impaire à la cible. Chaque part reçoit sa propre Marque et son bouclier.
            var partner = target.Effects.Find(e => e.Kind == EffectKind.SoulLink)?.Partner;
            int shared = partner == null ? 0 : damage / 2;
            ReceiveDamage(sourceId, target, damage - shared, shieldAbsorbs, flags, tick);
            if (shared > 0)
                ReceiveDamage(sourceId, partner, shared, shieldAbsorbs, flags, tick);
        }

        private void ReceiveDamage(int sourceId, CombatUnit target, int damage, bool shieldAbsorbs, int flags, LastingEffect tick)
        {
            damage = MarkedDamage(target, damage);
            if (_rules.BossRound && _indirect && target.Side != CombatSide.Player && RunPlan.IsBoss(target.Definition.Id))
                damage = Math.Min(damage, (int)(target.MaxHealth * 15L / 100));
            int absorbed = shieldAbsorbs ? Math.Min(target.Shield, damage) : 0;
            target.Shield -= absorbed;
            int lost = Math.Min(target.Health, damage - absorbed);
            bool detour = sourceId >= 0 && !target.IsSummon && lost == target.Health && !_detourUsed[(int)target.Side] &&
                FamilyActive(CombatFamilies.Labyrinthe, target.Side);
            if (detour)
            {
                _detourUsed[(int)target.Side] = true;
                if (target.Side == CombatSide.Player) _playerTriggers.Detour = true;
                lost--;
            }
            target.Health -= lost;
            if (tick == null)
                Emit(CombatEventType.Damage, sourceId, target.Id, lost, absorbed, target.Health, flags);
            else
            {
                if (tick.Kind == EffectKind.Corruption) tick.Stolen = ClampToInt((long)tick.Stolen + lost);
                Emit(CombatEventType.EffectTick, sourceId, target.Id, (int)tick.Kind, -lost, absorbed);
            }
            if (target.IsAlive && !target.InPhaseTwo && target.Definition.PhaseTwo != null &&
                100L * target.Health <= (long)target.MaxHealth * target.Definition.PhaseThreshold)
            {
                target.InPhaseTwo = true;
                Emit(CombatEventType.PhaseChanged, target.Id, target.Id, 2, 0, target.Health);
            }
            if (detour)
            {
                // Le palier est acquis au coup mortel, avant la sortie éventuelle de la rune.
                var depth = _depth[(int)target.Side];
                Detour(target);
                depth.Escape(this, target);
            }
            if (target.IsAlive && target.LowHealthMana > 0 && 2L * target.Health < target.MaxHealth)
            {
                ChangeMana(target, target, target.LowHealthMana);
                target.LowHealthMana = 0;
            }

            // Résurrection immédiate avant libération de la case et effets de mort.
            if (!target.IsAlive)
            {
                foreach (var priest in _units)
                {
                    if (priest.Side != target.Side || !priest.IsAlive || priest.ResurrectionUsed ||
                        priest.Definition.Id != "lysanne") continue;
                    priest.ResurrectionUsed = true;
                    target.Health = Math.Max(1, target.MaxHealth / 4);
                    Emit(CombatEventType.Heal, priest.Id, target.Id, target.Health, 0, target.Health);
                    break;
                }
            }

            if (!target.IsAlive)
            {
                // Le corps réserve sa case jusqu'au choix canonique parmi les morts simultanées.
                bool reserve = Spirit(target) && !_vexationUsed[(int)target.Side] && _depth[(int)target.Side].Spirits >= 2;
                target.Shield = 0;
                if (_rules.Relics.Length > 0) RememberDeath(target, sourceId);
                while (target.Effects.Count > 0) EndEffect(target, target.Effects[0]);
                if (!reserve) _board.Remove(target);
                if (!reserve && target.Terrain == TerrainKind.Rune) LeaveRune(target);
                Emit(CombatEventType.UnitDied, sourceId, target.Id, 0, 0, 0);
                if (target.Killer != null || target.DyingBurn != null || target.DyingPoison != null ||
                    AnyReboundBell(target.Side) || reserve || target.DeathSkills.Count > 0 || _rules.Pacts.Length > 0)
                    _pendingDeaths.Add(target);
            }
        }

        /// <summary>
        /// Compétences à la mort, dans l'ordre des morts (et des compétences de chaque unité), avant le test de fin de
        /// combat : une invocation qui compte pour la victoire (petits slimes) peut donc le prolonger.
        /// </summary>
        private void ResolveDeaths()
        {
            for (int i = 0; i < _pendingDeaths.Count; i++)
            {
                CombatUnit dead = _pendingDeaths[i];
                bool returnHere = Spirit(dead) && !_vexationUsed[(int)dead.Side] && _depth[(int)dead.Side].Spirits >= 2;
                if (returnHere)
                {
                    for (int j = i + 1; j < _pendingDeaths.Count; j++)
                    {
                        var other = _pendingDeaths[j];
                        if (other.Side != dead.Side || !Spirit(other)) continue;
                        if (other.Line < dead.Line || (other.Line == dead.Line && other.Id < dead.Id))
                        {
                            _pendingDeaths[j] = dead;
                            dead = _pendingDeaths[i] = other;
                        }
                    }
                    _vexationUsed[(int)dead.Side] = true;
                    for (int j = i + 1; j < _pendingDeaths.Count; j++)
                        if (_pendingDeaths[j].Side == dead.Side && Spirit(_pendingDeaths[j]))
                            _board.Remove(_pendingDeaths[j]);
                }
                ReactToDeath(dead);
                foreach (SkillDefinition skill in dead.DeathSkills)
                    CastSkill(dead, skill, SkillSlot.OnDeath);
                if (returnHere)
                {
                    _board.Remove(dead);
                    if (dead.Terrain == TerrainKind.Rune) LeaveRune(dead);
                    var echo = new UnitDefinition("bouderie-" + dead.Definition.Id,
                        dead.Definition.Id == "fee" ? "Luciole vexée" : dead.Definition.Name + " boude",
                        Race.None, Element.None, 1, Math.Max(1, dead.Definition.Attack / 2), dead.Definition.Speed);
                    Spawn(dead, echo, dead.Row, dead.Column, true);
                }
                Transfer(dead);
            }

            _pendingDeaths.Clear();
        }

        private void ChangeMana(CombatUnit source, CombatUnit target, int delta)
        {
            ChangeMana(source.Id, target, delta);
        }

        private void ChangeMana(int sourceId, CombatUnit target, int delta)
        {
            if (delta > 0 && IsMuted(target)) return;
            int before = target.Mana;
            long after = (long)before + delta;
            if (after < 0)
                after = 0;
            if (after > target.Definition.MaxMana)
                after = target.Definition.MaxMana;

            target.Mana = (int)after;
            if (target.Mana != before)
                Emit(CombatEventType.ManaChanged, sourceId, target.Id, target.Mana - before, 0, target.Mana);
        }

        /// <summary>Count invocations, une par case libre ; les suivantes échouent sans événement si le camp est plein.</summary>
        private void Summon(CombatUnit caster, SkillEffect effect)
        {
            int missing = effect.Count;
            if (caster.Definition.Principal)
                foreach (var unit in _units)
                    if (unit.IsAlive && unit.IsSummon && unit.SummonerId == caster.Id)
                    {
                        // Seul Peikko complète un poste double sans remplacer la tourelle survivante.
                        if (caster.Definition.Id != "peikko") return;
                        missing--;
                        if (missing == 0) return;
                    }
            for (int i = 0; i < missing; i++)
            {
                BoardRow row;
                int column;
                bool found = effect.Placement == SummonPlacement.LeftmostFrontRow
                    ? _board.TryFindFreeCell(caster.Side, BoardRow.Front, 0, out row, out column)
                    : _board.TryFindFreeCell(caster.Side, caster.Definition.Principal
                        ? effect.SummonUnit.PreferredRow ?? caster.Row : caster.Row, caster.Column, out row, out column);
                if (!found)
                    return;

                Spawn(caster, effect.SummonUnit, row, column, effect.CountsForVictory, effect.Placement);
            }
        }

        private void Spawn(CombatUnit caster, UnitDefinition definition, BoardRow row, int column, bool victory,
            SummonPlacement placement = SummonPlacement.NearCaster)
        {
            var position = placement == SummonPlacement.LeftmostFrontRow ? _board.FirstFreeFront(caster.Side, caster.Hex) :
                !caster.IsAlive && _board.At(caster.Hex) == null ? caster.Hex :
                _board.NearestFree(caster.Hex, caster.Side, definition.PreferredRow != BoardRow.Back);
            CombatUnit summoned = AddUnit(definition, caster.Side, row, column, true, caster.Id, victory, position);
            Emit(CombatEventType.Summoned, caster.Id, summoned.Id, (int)summoned.Side, (int)row, column);
            EnterTile(summoned);
            if (definition.Id == "bouderie-invite")
                ApplyEffect(summoned, summoned, SkillEffect.Taunt(_settings.TimeLimit), SkillSlot.Offensive);
        }

        /// <summary>Le lanceur vivant échange sa case avec la première cible vivante de son camp (Roque, BALANCE §6.4).</summary>
        private void SwapWithCaster(CombatUnit caster, List<CombatUnit> targets)
        {
            if (!caster.IsAlive)
                return;

            foreach (CombatUnit target in targets)
            {
                if (target == caster || !target.IsAlive || target.Side != caster.Side)
                    continue;

                BoardRow casterRow = caster.Row;
                int casterColumn = caster.Column;
                BoardRow targetRow = target.Row;
                int targetColumn = target.Column;
                _board.Remove(caster);
                _board.Remove(target);
                var old = caster.Hex;
                _board.Place(caster, targetRow, targetColumn, target.Hex);
                _board.Place(target, casterRow, casterColumn, old);
                Emit(CombatEventType.PositionChanged, caster.Id, caster.Id, (int)caster.Side, (int)targetRow, targetColumn);
                Emit(CombatEventType.PositionChanged, caster.Id, target.Id, (int)target.Side, (int)casterRow, casterColumn);
                EnterTile(caster);
                EnterTile(target);
                OnUnitMoved();
                OnUnitMoved();
                return;
            }
        }

        private void Shift(CombatUnit source, CombatUnit unit, HexCoord destination)
        {
            _board.Remove(unit);
            _board.Place(unit, unit.Row, unit.Column, destination);
            Emit(CombatEventType.PositionChanged, source.Id, unit.Id, (int)unit.Side, (int)unit.Row, unit.Column);
            EnterTile(unit);
            OnUnitMoved();
        }

        private void SwapRows(CombatUnit source, List<CombatUnit> targets)
        {
            var moved = new HashSet<int>();
            foreach (var target in targets)
            {
                if (!target.IsAlive || moved.Contains(target.Id)) continue;
                var destination = target.Hex.PushPull(target.Side, target.Rank == BoardRow.Back);
                if (!_board.Contains(destination)) continue;
                var other = _board.At(destination);
                if (other != null && (other.Side != target.Side || moved.Contains(other.Id))) continue;
                var old = target.Hex;
                if (other != null)
                {
                    if (!other.IsAlive) continue;
                    // Les deux adresses du lecteur restent uniques, même loin des cases initiales.
                    _board.Remove(target);
                    _board.Remove(other);
                    (target.Row, other.Row) = (other.Row, target.Row);
                    (target.Column, other.Column) = (other.Column, target.Column);
                }
                Shift(source, target, destination);
                moved.Add(target.Id);
                if (other == null) continue;
                Shift(source, other, old);
                moved.Add(other.Id);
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
        /// (BALANCE §1.4), sauf si DefensiveWaitsForMana. Chaque Défensif part au plus Charges fois : la boucle est finie.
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
                    if (skill == null || !unit.IsAlive || unit.DefensiveUsed || unit.IsCharmed(_time)
                        || !IsReactionReady(unit, skill))
                        continue;

                    if (unit.Mana < skill.ManaCost)
                    {
                        if (_settings.DefensiveWaitsForMana)
                            continue;

                        unit.ConsumeDefensive(true);
                        Emit(CombatEventType.DefensiveFailed, unit.Id, -1, skill.ManaCost, 0, unit.Mana);
                        continue;
                    }

                    unit.ConsumeDefensive(false);
                    ChangeMana(unit, unit, -skill.ManaCost);
                    CastSkill(unit, skill, SkillSlot.Defensive);
                    fired = true;
                    ResolveDeaths();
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

                case SkillTrigger.AdjacentAllyHealthAtOrBelow:
                    foreach (CombatUnit ally in _units)
                    {
                        if (ally != unit && ally.IsAlive && ally.Side == unit.Side && Targeting.AreNeighbours(ally, unit)
                            && IsAtOrBelow(ally, skill))
                            return true;
                    }

                    return false;

                default:
                    // Les Défensifs immédiats (LethalHit, FirstHitReceived, FirstEnemyUltimate) sont testés ailleurs.
                    return false;
            }
        }

        /// <summary>Seuil inclusif sans division : PV × dénominateur ≤ PVmax × numérateur (BALANCE §1.2).</summary>
        private static bool IsAtOrBelow(CombatUnit unit, SkillDefinition skill)
        {
            return (long)unit.Health * skill.ThresholdDenominator <= (long)unit.MaxHealth * skill.ThresholdNumerator;
        }

        /// <summary>
        /// Les invocations ne comptent pas pour la victoire (GDD §4.6), sauf celles marquées CountsForVictory ; une unité
        /// charmée ne compte pour aucun camp (BALANCE §6.3).
        /// </summary>
        private void CheckEnd()
        {
            if (_isOver)
                return;

            bool playerStanding = false;
            bool enemyStanding = false;
            foreach (CombatUnit unit in _units)
            {
                if (!unit.IsAlive || (unit.IsSummon && !unit.CountsForVictory) || unit.IsCharmed(_time))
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
            if (type == CombatEventType.UnitPlaced) flags = _units[actor].Hex.Packed;
            if (type is CombatEventType.Summoned or CombatEventType.PositionChanged) flags = _units[target].Hex.Packed;
            _events.Add(new CombatEvent(type, _actionIndex, _time, actor, target, value, value2, value3, flags));
        }

        private CombatResult BuildResult()
        {
            var infos = new List<CombatUnitInfo>(_units.Count);
            foreach (CombatUnit unit in _units)
            {
                infos.Add(new CombatUnitInfo(unit.Id, unit.Definition, unit.Side, unit.StartRow, unit.StartColumn,
                    unit.IsSummon, unit.SummonerId, unit.Health, unit.CountsForVictory, unit.AwakeningAction));
            }

            return new CombatResult(_outcome, _endReason, _actionIndex, _time,
                new ReadOnlyCollection<CombatEvent>(_events), new ReadOnlyCollection<CombatUnitInfo>(infos), _playerTriggers, _tiles.AsReadOnly());
        }
    }
}
