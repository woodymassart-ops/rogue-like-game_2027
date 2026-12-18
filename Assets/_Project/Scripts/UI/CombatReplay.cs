using static RogueLikeGame.UI.UiText;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Gameplay.Combat.CombatEventType;

namespace RogueLikeGame.UI
{
    // Projection du journal. Les valeurs finales de CombatUnitInfo ne sont jamais affichées en avance.
    public sealed class CombatReplay
    {
        // Les événements de tenue du journal restent silencieux au niveau local.
        public static int Intensity(CombatEvent e, int maximum = 0, bool important = false,
            bool guardian = false, bool comeback = false) => e.Type switch
        {
            PhaseChanged => 4,
            CombatEnded when e.Outcome == CombatOutcome.Victory && (guardian || comeback) => 4,
            SkillUsed when e.Slot == SkillSlot.Ultimate => 3,
            Combo => 3,
            UnitDied => important ? 3 : 2,
            Damage when e.Absorbed > 0 || (e.Flags & CombatEventFlags.Critical) != 0 => 2,
            EffectTick when e.Value3 > 0 => 2,
            Damage or Heal or EffectTick when maximum > 0 && System.Math.Abs((long)e.HealthChange) * 4 >= maximum => 2,
            ShieldGained or Stunned or EffectNegated or StatusApplied or Summoned or SilenceTick or UltimateHeld => 2,
            EffectApplied when e.Effect is EffectKind.Freeze or EffectKind.Mute => 2,
            CombatStarted or UnitPlaced or TurnStarted or SkillUsed or Damage or Heal or ManaChanged or
                UnitMoved or PositionChanged or CombatEnded or DefensiveFailed or StatChanged or EffectApplied or
                EffectUpdated or EffectTick or EffectEnded => 1,
            _ => throw new System.ArgumentOutOfRangeException(nameof(e))
        };

        public int Level { get; private set; }
        internal readonly List<int> StepLevels = new List<int>();
        public string Announcement { get; private set; }
        private readonly bool _guardian;
        private readonly int[] _heroes;
        private bool _outnumbered;

        public static string EffectName(EffectKind kind) => kind switch
        {
            EffectKind.Poison => "Poison",
            EffectKind.Burn => "Brûlure",
            EffectKind.Corruption => "Corruption",
            EffectKind.Regeneration => "Régénération",
            EffectKind.Bleed => "Saignement",
            EffectKind.Haste => "Accélération",
            EffectKind.Slow => "Ralentissement",
            EffectKind.Mark => "Marque",
            EffectKind.SoulLink => "Lien d’âme",
            EffectKind.Mute => "Mutisme",
            EffectKind.Freeze => "Gel",
            EffectKind.FrostWard => "Immunité au Gel",
            _ => ""
        };

        internal static string Counter(EffectKind kind, int count, bool compact = false)
        {
            bool stacks = kind is EffectKind.Poison or EffectKind.Bleed;
            if (compact) return count + (stacks ? " ch." : " act.");
            return count + (stacks ? " charge" : " action") + (count > 1 ? "s" : "");
        }

        public sealed class Piece
        {
            public UnitDefinition Unit { get; }
            public int Id { get; }
            public CombatSide Side { get; }
            public BoardRow Row { get; internal set; }
            public int Column { get; internal set; }
            public HexCoord Hex { get; internal set; }
            public int Health, Maximum, Mana, Shield;
            public bool Dead;
            public bool InPhaseTwo { get; internal set; }
            public SkillDefinition CurrentUltimate => InPhaseTwo ? Unit.PhaseTwo : Unit.Ultimate;
            public bool Dying, Critical;
            public int ShieldDelta, DamageTaken;
            public bool Heavy { get; internal set; }
            public bool Reserved, Released;
            internal readonly int[] Counters = new int[(int)EffectKind.FrostWard + 1];
            internal bool Active(string key, long time) => Until.TryGetValue(T(key), out long end) && end > time;

            internal string UltimateBlock(long time)
            {
                if (Counters[(int)EffectKind.Freeze] > 0) return EffectName(EffectKind.Freeze);
                if (Counters[(int)EffectKind.Mute] > 0) return EffectName(EffectKind.Mute);
                if (Active("ui.status.charm", time)) return T("ui.status.charm");
                if (Active("ui.status.stunned", time)) return T("ui.status.stunned");
                return null;
            }
            internal string DetailStatus(long time)
            {
                string status = Status(time);
                if (Unit.MaxMana <= 0 || Mana < Unit.MaxMana || CurrentUltimate == null ||
                    !(UltimateBlock(time) is string reason)) return status;
                return "Ultime bloquée · " + reason +
                    (string.IsNullOrEmpty(status) || status == reason ? "" : " · " + status);
            }
            internal int Revision;
            internal EffectKind? Tick;
            public bool Acting { get; internal set; }
            public bool Hit { get; internal set; }
            public string Impact { get; internal set; }
            internal readonly Dictionary<string, long> Until = new Dictionary<string, long>();
            public string Status(long time) => string.Join(" · ", Until.Where(x => x.Value > time).Select(x => x.Key));

            internal Piece(CombatUnitInfo info)
            {
                Unit = info.Definition;
                Id = info.Id;
                Side = info.Side;
                Health = Maximum = Unit.MaxHealth;
                Mana = Unit.StartingMana;
            }
        }

        private CombatResult _result;
        public int NextAction => Cursor == 0 ? 1 : _result.Events[Cursor - 1].ActionIndex + 1;

        // Le moteur a vérifié le préfixe, y compris les impacts restant dans l’action courante.
        public void ReplaceFuture(CombatResult revised)
        {
            _result = revised;
            IndexActions();
            if (_deadlines != null) BuildClock();
        }

        // Les intervalles vides au-delà de 14 instants comptent pour 45 %.
        // On garde une pente constante dans chaque intervalle, y compris à 4×.
        private double[] _deadlines;
        private double _pace;

        public void Calibrate(float previousSeconds)
        {
            _pace = 1;
            BuildClock();
            _pace = PresentationMath.SecondsPerInstant(_deadlines[_deadlines.Length - 1], previousSeconds);
            for (int i = 0; i < _deadlines.Length; i++) _deadlines[i] *= _pace;
        }

        private void BuildClock()
        {
            _deadlines = new double[_result.Events.Count];
            double weighted = 0;
            long last = 0;
            for (int i = 0; i < _deadlines.Length; i++)
            {
                long time = _result.Events[i].Time;
                long gap = time - last;
                weighted += System.Math.Min(14, gap) + .45 * System.Math.Max(0, gap - 14);
                _deadlines[i] = weighted * _pace;
                last = time;
            }
        }

        public double Deadline(int index) => _deadlines[index];

        public double InstantAt(double seconds)
        {
            if (seconds < 0) return seconds / _pace;
            int index = System.Array.BinarySearch(_deadlines, seconds);
            if (index >= 0) return _result.Events[index].Time;
            index = ~index;
            if (index == _deadlines.Length) return _result.Events[index - 1].Time;
            double start = index > 0 ? _deadlines[index - 1] : 0;
            long previous = index > 0 ? _result.Events[index - 1].Time : 0;
            return previous + (_result.Events[index].Time - previous) * ((seconds - start) / (_deadlines[index] - start));
        }

        public long NextEventTime => Cursor < _result.Events.Count ? _result.Events[Cursor].Time : long.MaxValue;

        // Step conserve les frontières utiles au son, au journal et aux réactions.
        // Aucune attente entre deux groupes, même si plusieurs acteurs partagent un instant.
        public void AdvanceTo(double instant, System.Action<int> present)
        {
            while (NextEventTime <= instant && Cursor < _result.Events.Count)
            {
                int first = Cursor;
                Step();
                present?.Invoke(first);
            }
        }

        private readonly Dictionary<int, List<int>> _turns = new();
        private void IndexActions()
        {
            _turns.Clear();
            for (int i = 0; i < _result.Events.Count; i++)
            {
                var e = _result.Events[i];
                if (e.Type != TurnStarted) continue;
                if (!_turns.TryGetValue(e.Actor, out var turns)) _turns[e.Actor] = turns = new List<int>();
                turns.Add(i);
            }
        }

        public float ActionCharge(int id, double time)
        {
            if (!_turns.TryGetValue(id, out var turns)) return 0;
            int index = turns.BinarySearch(Cursor);
            if (index < 0) index = ~index;
            if (index >= turns.Count) return 0;
            long last = index == 0 ? 0 : _result.Events[turns[index - 1]].Time;
            long next = _result.Events[turns[index]].Time;
            return (float)System.Math.Max(0, System.Math.Min(1, (time - last) / System.Math.Max(1, next - last)));
        }

        public Piece TargetFor(Piece actor)
        {
            for (int i = Cursor; i < _result.Events.Count; i++)
            {
                var e = _result.Events[i];
                if (e.Actor == actor.Id && e.Type == SkillUsed && _pieces.TryGetValue(e.Target, out var target)
                    && !target.Dead && target.Side != actor.Side) return target;
            }
            Piece closest = null;
            int best = int.MaxValue;
            foreach (var other in Pieces)
            {
                int distance = other.Hex.Distance(actor.Hex);
                if (!other.Dead && other.Side != actor.Side && distance < best) { closest = other; best = distance; }
            }
            return closest;
        }
        private readonly Dictionary<int, Piece> _pieces = new Dictionary<int, Piece>();
        public IEnumerable<Piece> Pieces => _pieces.Values;
        public bool PhaseChangedThisStep { get; private set; }
        public bool ReleaseThisStep { get; private set; }
        public bool Ultimate { get; private set; }
        /// <summary>Vrai à l'étape qui contient l'annonce d'une compétence (élan de l'attaquant).</summary>
        public bool Casting { get; private set; }
        /// <summary>Lanceur de l'action en cours, conservé pendant ses impacts jusqu'au tour suivant ; -1 sinon.</summary>
        public int Caster { get; private set; } = -1;
        public SkillDefinition CastUltimate => _pieces[Caster].CurrentUltimate;
        public Piece Assistant { get; private set; }
        public string AssistanceText => Assistant == null ? null : T("ui.combat.assist", Assistant.Unit.Name, ComboName);
        public string ComboName { get; private set; }
        public SkillSlot CastSlot { get; private set; }
        private readonly List<int> _castTargets = new List<int>();
        /// <summary>Unités touchées par l'action en cours (dégâts, soins, boucliers, états), lues dans le journal.</summary>
        public IReadOnlyList<int> CastTargets => _castTargets;
        private bool _volley;
        private readonly HashSet<int> _struck = new HashSet<int>();
        public int Cursor { get; private set; }
        public long Time { get; private set; }
        public int Actor { get; private set; } = -1;
        private readonly HashSet<int> _announced = new HashSet<int>();
        public string AwakeningName { get; private set; }
        public string Message { get; private set; }
        public string Headline { get; private set; }
        public string JournalMessage { get; private set; }
        public EffectKind? StepEffect { get; private set; }
        // Les événements portent les PV effectifs, hors absorption et soins excédentaires.
        public static (int dealt, int healed, int taken) Totals(IEnumerable<CombatEvent> events, int id)
        {
            int dealt = 0, healed = 0, taken = 0;
            foreach (var e in events)
            {
                int change = e.HealthChange;
                if (change < 0)
                {
                    if (e.Actor == id && e.Target != id) dealt -= change;
                    if (e.Target == id) taken -= change;
                }
                else if (e.Actor == id) healed += change;
            }
            return (dealt, healed, taken);
        }

        public CombatReplay(CombatResult result, bool guardian = false, params int[] heroes)
        {
            _result = result;
            _guardian = guardian;
            _heroes = heroes;
            IndexActions();
        }

        // Mesure du lecteur historique sur le journal réel (hors hit-stop).
        public float SequentialSeconds(System.Func<string, float> deathTime = null)
        {
            var replay = new CombatReplay(_result, _guardian, _heroes);
            float seconds = 2.5f;
            replay.Step();
            while (replay.Step())
            {
                bool ultimate = replay.Caster >= 0 && replay.CastSlot == SkillSlot.Ultimate;
                bool impact = replay.Pieces.Any(p => p.Hit || p.Impact != null || p.ShieldDelta != 0);
                float step = ultimate && replay.Casting ? .75f : PresentationMath.StepSeconds(replay.Casting, impact, ultimate);
                if (replay.Level == 4) step = System.Math.Max(step, 1.35f);
                else if (replay.Announcement != null) step = System.Math.Max(step, .75f);
                foreach (var piece in replay.Pieces)
                    if (piece.Dying) step = System.Math.Max(step, deathTime?.Invoke(piece.Unit.Id) ?? 0);
                seconds += step;
            }
            return seconds;
        }

        internal bool IsHero(int id) => id >= 0 && System.Array.IndexOf(_heroes, id) >= 0;

        public static IEnumerable<(int actor, long time, SkillSlot? slot)> Upcoming(
            IReadOnlyList<CombatEvent> events, int cursor, int count = 8)
        {
            for (int i = cursor; i < events.Count && count > 0; i++)
            {
                var turn = events[i];
                if (turn.Type != TurnStarted) continue;
                SkillSlot? slot = null;
                for (int j = i + 1; j < events.Count && events[j].Type != TurnStarted; j++)
                    if (events[j].Type == SkillUsed && events[j].Actor == turn.Actor &&
                        events[j].Slot is SkillSlot.Offensive or SkillSlot.Periodic or SkillSlot.Ultimate)
                    {
                        slot = events[j].Slot;
                        break;
                    }
                yield return (turn.Actor, turn.Time, slot);
                count--;
            }
        }

        // Une étape visible regroupe les changements simultanés (notamment les échanges de cases).
        public bool Step()
        {
            if (Cursor == _result.Events.Count) return false;
            ReleaseThisStep = PhaseChangedThisStep = Ultimate = Casting = false;
            Level = 1;
            StepLevels.Clear();
            Announcement = null;
            StepEffect = null;
            Assistant = null;
            ComboName = null;
            AwakeningName = null;
            _struck.Clear();
            foreach (var piece in Pieces)
            {
                piece.Impact = null;
                piece.Tick = null;
                piece.Dying = piece.Critical = piece.Heavy = false;
                piece.ShieldDelta = piece.DamageTaken = 0;
                piece.Acting = piece.Hit = false;
            }
            int start = Cursor;
            var messages = new List<string>();
            do
            {
                var e = _result.Events[Cursor++];
                Time = e.Time;
                Apply(e, messages);
                // L'assistance partage l'élan de l'Ultime, sans retarder les impacts.
                while (e.Type == SkillUsed && Cursor < _result.Events.Count && _result.Events[Cursor].Type == Combo)
                    Apply(_result.Events[Cursor++], messages);
                // L'annonce d'une compétence forme sa propre étape : c'est l'élan, les impacts suivent.
                if (Cursor == _result.Events.Count || e.Type == SkillUsed) break;
                var next = _result.Events[Cursor];
                // Une compétence de zone touche toutes ses cibles dans la même étape (une fois chacune).
                bool volley = _volley && next.ActionIndex == e.ActionIndex && next.Actor == Caster &&
                    (next.Type == Damage || next.Type == Heal) && !_struck.Contains(next.Target);
                if (next.Type == TurnStarted || next.Type == SilenceTick || next.Time != Time ||
                    (messages.Count > 0 && !volley && (next.Type == SkillUsed || next.Type == EffectTick || next.Type == Damage || next.Type == Heal))) break;
            } while (Cursor < _result.Events.Count);
            // Un contre trois réellement visible, jamais un état intermédiaire de dégâts de zone.
            if (!_outnumbered && Pieces.Any(p => p.Dying))
            {
                var alive = Pieces.Where(p => !p.Dead && !_result.Units[p.Id].IsSummon);
                _outnumbered = alive.Count(p => p.Side == CombatSide.Player) == 1 &&
                    alive.Count(p => p.Side == CombatSide.Enemy) >= 3;
            }
            Headline = Summarize(start, messages);
            Message = string.Join("   /   ", messages);
            JournalMessage = AwakeningName == null ? Message : string.Join("\n", messages);
            return true;
        }

        // Une seule conséquence dans le bandeau. Le journal conserve toute la salve.
        private string Summarize(int start, List<string> messages)
        {
            for (int i = start; i < Cursor; i++)
            {
                var e = _result.Events[i];
                if (e.Type != Damage && e.Type != Heal && e.Type != ShieldGained) continue;
                if (!_pieces.TryGetValue(e.Target, out var target)) continue;
                string effect = e.Type switch
                {
                    Damage when e.Amount == 0 && e.Absorbed > 0 => T("ui.combat.absorb", e.Absorbed),
                    Damage => T("ui.combat.damage", e.Amount),
                    Heal => T("ui.combat.heal", e.Amount),
                    _ => T("ui.combat.ward", e.Amount)
                };
                if (!_pieces.TryGetValue(e.Actor, out var source) || source == target)
                    return T("ui.combat.log.skill", target.Unit.Name, effect);
                return T("ui.combat.target", source.Unit.Name, target.Unit.Name, effect);
            }
            if (Casting && CastTargets.Count > 0 && _pieces.TryGetValue(CastTargets[0], out var first))
            {
                string targets = CastTargets.Count == 1 ? first.Unit.Name :
                    T("ui.combat.others", first.Unit.Name, CastTargets.Count - 1);
                string skill = CastSlot == SkillSlot.Ultimate ? T("ui.combat.turn_ult") :
                    CastSlot == SkillSlot.Periodic ? T("ui.combat.turn_special") :
                    CastSlot == SkillSlot.Offensive ? T("ui.combat.basic") :
                    CastSlot == SkillSlot.Defensive ? T("ui.combat.guard") : T("ui.combat.attack");
                return T("ui.combat.target", _pieces[Caster].Unit.Name, targets, skill);
            }
            return messages.FirstOrDefault() ?? Headline ?? T("ui.combat.start");
        }

        private void EndAction()
        {
            Caster = -1;
            _castTargets.Clear();
            _volley = false;
        }

        // Cibles de l'action : tout ce que le lanceur touche avant le tour suivant ou la compétence suivante.
        private void BeginAction(CombatEvent cast)
        {
            Casting = true;
            Caster = cast.Actor;
            CastSlot = cast.Slot;
            _castTargets.Clear();
            CollectTargets(cast, Cursor, _castTargets);
            _volley = _castTargets.Count > 1;
        }

        internal void CollectTargets(CombatEvent cast, int start, List<int> targets)
        {
            for (int i = start; i < _result.Events.Count; i++)
            {
                var e = _result.Events[i];
                if (e.Type == TurnStarted || e.Type == SilenceTick || e.Type == SkillUsed || e.ActionIndex != cast.ActionIndex) break;
                bool touch = e.Type == EffectApplied || e.Type == Damage || e.Type == Heal || e.Type == ShieldGained || e.Type == Stunned ||
                    e.Type == StatusApplied || e.Type == StatChanged || e.Type == EffectNegated;
                if (cast.Slot == SkillSlot.Ultimate && e.Actor == cast.Actor)
                {
                    if (_result.Units[cast.Actor].Definition.Id == "virecric" && e.Type == ManaChanged && e.Amount > 0) touch = true;
                    if (_result.Units[cast.Actor].Definition.Id == "mere-braisiere" && e.Type == Heal && e.Amount == 0) touch = false;
                }
                if (touch && e.Actor == cast.Actor && e.Target >= 0 && !targets.Contains(e.Target)) targets.Add(e.Target);
            }
            if (targets.Count == 0 && cast.Target >= 0) targets.Add(cast.Target);
        }

        private void Apply(CombatEvent e, List<string> messages)
        {
            _pieces.TryGetValue(e.Target, out var p);
            bool important = e.Type == UnitDied && !_result.Units[e.Target].IsSummon &&
                (IsHero(e.Target) || p.Unit.PhaseTwo != null || (_guardian && p.Side == CombatSide.Enemy &&
                    !Pieces.Any(other => other.Side == p.Side && !_result.Units[other.Id].IsSummon &&
                        other.Unit.MaxHealth > p.Unit.MaxHealth)));
            int level = Intensity(e, p?.Maximum ?? 0, important, _guardian, _outnumbered);
            if (e.Type == SkillUsed && e.Slot == SkillSlot.Ultimate &&
                _pieces[e.Actor].Unit.Id is "maitre-brumes" or "don-gabriel") level = 4;
            StepLevels.Add(level);
            if (level > Level)
            {
                Level = level;
                Announcement = e.Type switch
                {
                    SkillUsed when level == 4 => _pieces[e.Actor].CurrentUltimate.Name,
                    PhaseChanged => "Deuxième phase !",
                    CombatEnded when level == 4 => _guardian ? "Gardien vaincu !" : "Victoire à contre-courant !",
                    UnitDied when important => T("ui.combat.ko", p.Unit.Name),
                    _ => null
                };
            }
            switch (e.Type)
            {
                case UltimateHeld:
                    _pieces[e.Actor].Reserved = true;
                    break;
                case UnitPlaced:
                case Summoned:
                    int id = e.Type == UnitPlaced ? e.Actor : e.Target;
                    p = new Piece(_result.Units[id]);
                    _pieces.Add(id, p);
                    goto case PositionChanged;
                case UnitMoved:
                    _pieces[e.Actor].Hex = e.Hex;
                    break;
                case PositionChanged:
                    p.Hex = e.Hex;
                    p.Row = e.Row;
                    p.Column = e.Column;
                    break;
                case TurnStarted:
                    EndAction();
                    Actor = e.Actor;
                    _pieces[Actor].Until.Remove(T("ui.hidden_turn"));
                    break;
                case PhaseChanged:
                    p.InPhaseTwo = true;
                    PhaseChangedThisStep = true;
                    messages.Add($"{p.Unit.Name} · Deuxième phase !");
                    break;
                case SkillUsed:
                    if (e.Slot == SkillSlot.Ultimate && _pieces[e.Actor].Reserved)
                    {
                        _pieces[e.Actor].Reserved = false;
                        _pieces[e.Actor].Released = true;
                        ReleaseThisStep = true;
                    }
                    Ultimate |= e.Slot == SkillSlot.Ultimate;
                    BeginAction(e);
                    _pieces[e.Actor].Acting = true;
                    var unit = _pieces[e.Actor].Unit;
                    if (unit.Awakening?.Slot == e.Slot && _result.Units[e.Actor].AwakeningAction == e.ActionIndex &&
                        _announced.Add(e.Actor))
                    {
                        AwakeningName = unit.Awakening.Name;
                        messages.Add($"{unit.Name} · Éveil · {AwakeningName}");
                    }
                    string skill = e.Slot switch
                    {
                        SkillSlot.Ultimate => _pieces[e.Actor].CurrentUltimate?.Name,
                        SkillSlot.Defensive => unit.Defensive?.Name,
                        SkillSlot.Periodic => unit.Periodic?.Name,
                        SkillSlot.OnDeath => unit.OnDeath?.Name ?? T("ui.combat.last_breath"),
                        _ => unit.Offensive?.Name
                    };
                    messages.Add(T("ui.combat.log.skill", unit.Name, skill));
                    break;
                case Combo:
                    string name = T("ui.combo." + (UltimateCombo)e.Value);
                    ComboName = Assistant == null ? name : ComboName + " + " + p.Unit.Name + " · " + name;
                    Assistant ??= p;
                    messages.Add(AssistanceText);
                    break;
                case EffectApplied:
                case EffectUpdated:
                case EffectEnded:
                    int before = p.Counters[e.Value];
                    p.Counters[e.Value] = e.Value2;
                    p.Revision++;
                    if (e.Type != EffectUpdated && e.Effect >= EffectKind.Poison && e.Effect <= EffectKind.FrostWard && !StepEffect.HasValue)
                        StepEffect = e.Effect;
                    if (e.Type == EffectApplied)
                    {
                        string source = _pieces.TryGetValue(e.Actor, out var from) ? from.Unit.Name + " " : "";
                        string verb = before == 0 ? "applique" : e.Value2 > before ? "renforce" : "renouvelle";
                        messages.Add($"{source}{verb} {EffectName(e.Effect)} sur {p.Unit.Name} · {Counter(e.Effect, e.Value2)}");
                    }
                    if (e.Type == EffectEnded)
                        messages.Add($"{p.Unit.Name} · fin de {EffectName(e.Effect)}" +
                            (e.Value2 > 0 ? $" · reste {Counter(e.Effect, e.Value2)}" : ""));
                    break;
                case EffectTick:
                    p.Tick = e.Effect;
                    if (e.Effect >= EffectKind.Poison && e.Effect <= EffectKind.FrostWard) StepEffect = e.Effect;
                    p.Health += e.Value2;
                    p.Shield -= e.Value3;
                    p.ShieldDelta -= e.Value3;
                    p.Heavy = level >= 2 && e.Value2 != 0 && e.Value3 == 0;
                    p.Hit = e.Effect != EffectKind.Regeneration;
                    if (e.Value2 != 0) p.Impact = (p.Hit ? "−" : "+") + System.Math.Abs(e.Value2);
                    string delta = e.Value2 > 0 ? $"gagne {e.Value2}" : $"perd {-e.Value2}";
                    messages.Add($"{p.Unit.Name} {delta} PV · {EffectName(e.Effect)}" +
                        (e.Value3 > 0 ? $" · bouclier −{e.Value3}" : ""));
                    break;
                case Damage:
                    _struck.Add(e.Target);
                    p.Hit = true;
                    p.Critical = (e.Flags & CombatEventFlags.Critical) != 0;
                    p.Heavy = level >= 2 && e.Amount > 0 && e.Absorbed == 0;
                    p.DamageTaken = e.Amount;
                    p.ShieldDelta -= e.Absorbed;
                    p.Health = e.After;
                    p.Shield -= e.Absorbed;
                    p.Impact = e.Amount == 0 && e.Absorbed > 0 ? null : $"−{e.Amount}";
                    messages.Add(T("ui.combat.log.damage", p.Unit.Name, e.Amount) + (e.Absorbed > 0 ? "  " + T("ui.combat.log.shield_absorb", e.Absorbed) : ""));
                    break;
                case Heal:
                    _struck.Add(e.Target);
                    p.Heavy = level >= 2;
                    p.Health = e.After;
                    if (e.Amount == 0) break;
                    p.Impact = $"+{e.Amount}";
                    messages.Add(T("ui.combat.log.heal", p.Unit.Name, e.Amount));
                    break;
                case ShieldGained: p.ShieldDelta += e.Amount; p.Shield = e.After; break;
                case ManaChanged: p.Mana = e.After; break;
                case Stunned: p.Until[T("ui.status.stunned")] = e.After; break;
                case UnitDied:
                    p.Dying = p.Dead = true;
                    messages.Add(T("ui.combat.ko", p.Unit.Name));
                    break;
                case SilenceTick:
                    EndAction();
                    Actor = -1;
                    messages.Add(T("ui.combat.log.silence", e.WaveNumber));
                    break;
                case DefensiveFailed:
                    messages.Add(T("ui.combat.log.no_mana", _pieces[e.Actor].Unit.Name));
                    break;
                case StatChanged:
                    if (e.Stat == UnitStat.MaxHealth)
                    {
                        p.Maximum += e.Amount;
                        p.Health += e.Amount;
                    }
                    else
                    {
                        string stat = e.Stat == UnitStat.Attack ? T("ui.stat.attack") : T("ui.stat.armor");
                        p.Until[$"{stat} {e.Amount:+0;-0}"] = e.Value3 == 0 ? long.MaxValue : Time + e.Value3;
                    }
                    break;
                case StatusApplied:
                case EffectNegated:
                    string label = e.Status switch
                    {
                        CombatStatus.Taunt => T("ui.status.taunt"), CombatStatus.Charm => T("ui.status.charm"),
                        CombatStatus.Stealth => e.Value2 == 0 ? T("ui.hidden_turn") : T("ui.status.hidden"),
                        CombatStatus.HitNegation => T("ui.status.dodge"), _ => T("ui.status.ultshield")
                    };
                    bool charges = e.Status == CombatStatus.HitNegation || e.Status == CombatStatus.UltimateWard;
                    p.Until[label] = charges ? (e.Value3 > 0 ? long.MaxValue : 0)
                        : e.Value3 == 0 ? long.MaxValue : e.Value3;
                    if (e.Type == EffectNegated) messages.Add(T("ui.combat.log.negated", p.Unit.Name) + " · " + label);
                    break;
            }
        }
    }
}
