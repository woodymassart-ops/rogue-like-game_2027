using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private sealed class CombatActor
        {
            public CombatReplay.Piece Piece;
            public CombatActor Target;
            public RuneSlot Root;
            public VisualElement Content, Charge, Gauge, Trail, Control;
            public Rect Plate;
            public Vector2 Head;
            public float TrailStart, TrailWidth;
            public bool Mini, Boss, ShowHp;
            public Vector2 Home, Pos, Goal;
            public bool Melee, Walking, Flash;
            public float HitAge = 10, DeathAge = 10, Force, NextFlash, Stride, Turn = 1;
            public readonly List<Vector2> Path = new();
            public int Segment, PlannedUntil = -1;
            public float Elapsed, Duration, Length, Travel;
            public Vector2 Sidestep, Heading;
            public Strike Attack;
            public (int hp, int max, int shield, int mana, int revision, string status, bool dead) Hud;
            public CombatActor Opponent;
            public bool Placed;
            public float Direction, Approach;
            public Vector2 Push, Shift, Foot;
            public Rect Shape;
            public Rect Bounds => new Rect(Home + Root.Offset + Shape.position, Shape.size);
            public bool Connecting => Attack?.Contact != null && Attack.Age >= Attack.Wind && Attack.Age < Attack.Wind + .06f;
        }

        private readonly Dictionary<int, CombatActor> _actors = new();
        private readonly List<CombatActor> _living = new();
        private readonly List<(Vector2 point, float born, float direction)> _footDust = new();
        private readonly List<(System.Action draw, float born, VisualElement root)> _pops = new();
        private bool _continuous;
        private double _instant, _playTime;
        private float _clock, _ending, _nextStop;
        private int _previewCursor;
        private float _previousSeconds;
        private readonly List<int> _targets = new();

        private void ClearMotion()
        {
            _continuous = false;
            _animate = null;
            _actors.Clear();
            _living.Clear();
            _pops.Clear();
            _footDust.Clear();
            _strike = null;
            _strikes.Clear();
            _bodies.Clear();
            if (_stage != null) _stage.style.translate = new Translate(0, 0);
        }

        private void StartClock(bool resume)
        {
            ClearMotion();
            _continuous = !_shooting || _livingShot;
            _clock = _nextStop = _elapsed = _age = _freeze = _shakeForce = 0;
            _ending = -1;
            _previousSeconds = _replay.SequentialSeconds(id => (AnimationsFor(id)?.animations.death?.Duration ?? 0) + .2f);
            _replay.Calibrate(_previousSeconds);
            _playTime = resume && _replay.Cursor > 0 ? _replay.Deadline(_replay.Cursor - 1) : -PresentationMath.Opening;
            _instant = _replay.InstantAt(_playTime);
            _previewCursor = _replay.Cursor;
        }

        private void ResetPreview()
        {
            _previewCursor = _replay.Cursor;
            _strikes.RemoveAll(s => s.EventIndex >= _previewCursor);
            foreach (var actor in _living)
                if (actor.Attack?.EventIndex >= _previewCursor) actor.Attack = null;
            foreach (var a in _living)
            {
                a.PlannedUntil = -1;
                a.Path.Clear();
                a.Goal = a.Pos;
            }
            SyncDestinations();
        }

        // L'anticipation ne lit que les cibles. Elle ne dépense ni mana ni action.
        private void PreviewStrikes()
        {
            var events = _session.Run.Combat.Events;
            while (_previewCursor < events.Count && _replay.Deadline(_previewCursor) - _playTime <= UltImpactTime)
            {
                int index = _previewCursor++;
                var e = events[index];
                if (e.Type != CombatEventType.SkillUsed) continue;
                _targets.Clear();
                _replay.CollectTargets(e, index + 1, _targets);
                var strike = CreateStrike(index, e.Actor, e.Slot, _targets.ToArray());
                strike.Age = strike.Wind - (float)(_replay.Deadline(index) - _playTime);
                _strikes.Add(strike);
            }
            foreach (var strike in _strikes)
            {
                if (strike.Age < 0 || !_actors.TryGetValue(strike.Caster, out var actor) ||
                    strike.Slot == SkillSlot.OnDeath) continue;
                // Un défensif déclenché dans le même instant ne coupe pas la frappe.
                if (actor.Attack != null && (actor.Attack.EventIndex >= strike.EventIndex ||
                    strike.Slot == SkillSlot.Defensive && actor.Attack.Age < actor.Attack.Wind + .08f)) continue;
                actor.Attack = strike;
            }
        }

        private void PresentGroup(int first)
        {
            // Même à 4×, afficher la première image du coup avant la récupération.
            foreach (var strike in _strikes)
                if (strike.EventIndex >= first && strike.EventIndex < _replay.Cursor &&
                    _actors.TryGetValue(strike.Caster, out var caster) && caster.Melee)
                    strike.Age = strike.Wind;
            _audio.Replay(_session.Run.Combat, first, _replay, _speed);
            DrawFrame();
            if (_replay.Casting && _replay.CastSlot == SkillSlot.Ultimate &&
                _session.Run.Combat.Units[_replay.Caster].Side == CombatSide.Player)
                Announce(_replay.CastUltimate?.Name ?? UiText.T("ui.combat.turn_ult"), _replay.AssistanceText);
            CheckCombatDiscovery();
            if (_replay.Announcement != null) Announce(_replay.Announcement);
            foreach (var p in _replay.Pieces)
            {
                if (!p.Hit && !p.Dying) continue;
                bool ult = _replay.Caster >= 0 && _replay.CastSlot == SkillSlot.Ultimate;
                float force = ult ? 7 : PresentationMath.ImpactForce(p.DamageTaken, p.Maximum, p.Critical, p.Dying);
                if (_reduced) continue;
                if (force <= 0 && (!_actors.TryGetValue(_replay.Caster, out var caster) || !caster.Melee)) continue;
                _shakeForce = Mathf.Max(force, _shakeForce * Mathf.Clamp01(1 - _elapsed * 4));
                _elapsed = 0;
                if (_clock >= _nextStop || _freeze > 0)
                {
                    _freeze = Mathf.Max(_freeze, ult ? .065f : p.Dying ? .05f : .035f);
                    _nextStop = _clock + .28f;
                }
            }
        }

        private bool TickCombat(float dt)
        {
            float step = dt * _speed;
            float hold = Mathf.Min(step, _freeze);
            _freeze -= hold;
            step -= hold;
            if (step <= 0) return false;
            _clock += step;
            _portraitTime += step;
            _elapsed += step;
            foreach (var a in _actors.Values)
            {
                a.HitAge += step;
                a.DeathAge += step;
                if (a.Attack != null && a.Attack.PoseTime >= (a.Attack.Clip?.Duration ?? 0) && a.Attack.Age >= a.Attack.Wind + .28f)
                    a.Attack = null;
            }
            for (int i = _strikes.Count - 1; i >= 0; i--)
            {
                var s = _strikes[i];
                s.Age += step;
                if (s.PoseTime > (s.Clip?.Duration ?? 0) && s.Age > s.Wind + .32f) _strikes.RemoveAt(i);
            }
            if (_ending < 0)
            {
                _playTime += step;
                _instant = _replay.InstantAt(_playTime);
                PreviewStrikes();
                _replay.AdvanceTo(_instant, PresentGroup);
                if (_replay.NextEventTime == long.MaxValue) _ending = 0;
            }
            else _ending += step;
            MoveActors(step);
            float force = _options.Shake && !_reduced ? Mathf.Pow(Mathf.Max(0, 1 - _elapsed * 4), 2) * _shakeForce : 0;
            _stage.style.translate = new Translate(Mathf.Round(force * Mathf.Sin(_elapsed * 91)),
                Mathf.Round(force * Mathf.Sin(_elapsed * 127)), 0);
            return _ending >= PresentationMath.Settle + PresentationMath.Return;
        }

        // Les chiffres utilisent la silhouette de la pose qui vient d'être dessinée.
        private void PlaceImpacts()
        {
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var pop = _pops[i];
                _age = _clock - pop.born;
                if (_age < .8f) pop.draw();
                else { pop.root.RemoveFromHierarchy(); _pops.RemoveAt(i); }
            }
        }

        private void SyncActors()
        {
            if (!_continuous)
            {
                _platesLayer.Clear();
                _bossHud.Clear();
                _animate = null;
                _actors.Clear();
                _bodies.Clear();
            }
            _living.Clear();
            foreach (var slot in _slots)
            {
                var cell = slot.Cell;
                var p = _replay.Pieces.FirstOrDefault(x => x.Side == slot.Side && x.Row == slot.Row &&
                    x.Column == slot.Column && !x.Dead);
                p ??= _replay.Pieces.FirstOrDefault(x => x.Side == slot.Side && x.Row == slot.Row &&
                    x.Column == slot.Column && (x.Dying || _continuous && _actors.TryGetValue(x.Id, out var old) && old.Content.parent != null));
                cell.focusable = p != null && !p.Dead;
                if (!_continuous)
                {
                    bool casting = p != null && _replay.Casting && _replay.CastSlot is SkillSlot.Ultimate or SkillSlot.Periodic;
                    cell.EnableInClassList("castSource", casting && p.Id == _replay.Caster);
                    cell.EnableInClassList("castTarget", casting && _replay.CastTargets.Contains(p.Id));
                }
                if (!_continuous || slot.Actor?.Piece != p)
                {
                    slot.Actor?.Gauge?.RemoveFromHierarchy();
                    cell.Clear();
                    slot.Actor = null;
                    cell.Offset = default;
                    cell.style.translate = new Translate(0, 0);
                }
                if (p == null) continue;
                var actor = slot.Actor;
                if (actor == null)
                {
                    var content = Box(cell, "fighterContent onboard");
                    _bodies[p.Id] = content;
                    var home = cell.BoardFeet;
                    actor = new CombatActor { Piece = p, Root = cell, Content = content, Home = home,
                        Pos = _actors.TryGetValue(p.Id, out var prior) ? prior.Pos : _continuous ? HexFeet(p.Hex) : home,
                        Direction = p.Side == CombatSide.Player ? 1 : -1, Melee = p.Unit.Range == 1 };
                    slot.Actor = _actors[p.Id] = actor;
                    var info = _session.Run.Combat.Units[p.Id];
                    var bearer = Bearer(info);
                    var enemy = info.Side == CombatSide.Enemy && !info.IsSummon ? EnemyAt(info.StartRow, info.StartColumn) : default;
                    Inspect(content, p.Unit, piece: p, bearer: bearer, enemy: enemy, unitBubble: true);
                    Badge(content, p.Unit, p, bearer?.InstanceId ?? ~p.Id);
                    if (enemy.Ghost) RivalDots(content, enemy);
                    Dots(content, bearer);
                }
                var hud = (p.Health, p.Maximum, p.Shield, p.Mana, p.Revision, p.Status(_replay.Time), p.Dead);
                if (actor.Charge == null || actor.ShowHp != _options.HealthNumbers || !actor.Hud.Equals(hud))
                {
                    DrawPlate(actor);
                    actor.Hud = hud;
                }
                if (!p.Dead) _living.Add(actor);
                if (p.Dying) actor.DeathAge = 0;
                if (p.Hit)
                {
                    actor.HitAge = 0;
                    actor.Push = Vector2.left * actor.Direction;
                    if (_actors.TryGetValue(_replay.Caster, out var source) && source != actor)
                    {
                        actor.Push = (actor.Pos - source.Pos).normalized;
                        if (p.Dying) actor.Direction = Mathf.Sign(-actor.Push.x);
                    }
                    actor.Force = PresentationMath.ImpactForce(p.DamageTaken, p.Maximum, p.Critical, p.Dying);
                    actor.Flash = !_reduced && _clock >= actor.NextFlash;
                    if (actor.Flash) actor.NextFlash = _clock + .34f * _speed;
                }
                if (p.Hit || p.Impact != null || p.ShieldDelta != 0 || p.Id == _replay.Caster && _replay.Casting)
                {
                    var root = Box(actor.Content, "fighterContent");
                    root.pickingMode = PickingMode.Ignore;
                    if (_continuous) _animate = null;
                    Impact(root, p, cell.LocalFeet);
                    if (_continuous && _animate != null) _pops.Add((_animate, _clock, root));
                    else if (_animate == null) root.RemoveFromHierarchy();
                }
            }
            if (_continuous) SyncDestinations();
        }

        private void SyncDestinations()
        {
            foreach (var actor in _living)
            {
                var goal = HexFeet(actor.Piece.Hex);
                if (goal != actor.Goal && actor.Pos != goal &&
                    (actor.Path.Count == 0 || actor.PlannedUntil < _replay.Cursor && actor.Path[actor.Path.Count - 1] != goal))
                    PlanWalk(actor, goal);
                actor.Goal = goal;
                var target = _replay.TargetFor(actor.Piece);
                actor.Target = target != null && _actors.TryGetValue(target.Id, out var other) ? other : null;
            }
        }

        // Lire uniquement les déplacements jusqu’à la prochaine action de cet acteur.
        // La polyligne échantillonnée donne une abscisse curviligne en pixels.
        private readonly List<Vector2> _waypoints = new();

        private void PlanWalk(CombatActor a, Vector2 goal)
        {
            a.PlannedUntil = -1;
            _waypoints.Clear();
            _waypoints.Add(a.Pos);
            _waypoints.Add(goal);
            var events = _session.Run.Combat.Events;
            double end = _playTime;
            for (int i = _replay.Cursor; i < events.Count; i++)
            {
                var e = events[i];
                if (e.Type == CombatEventType.PositionChanged && e.Target == a.Piece.Id) break;
                if (e.Actor != a.Piece.Id) continue;
                if (e.Type == CombatEventType.SkillUsed) break;
                if (e.Type != CombatEventType.UnitMoved) continue;
                _waypoints.Add(HexFeet(e.Hex));
                a.PlannedUntil = i + 1;
                end = _replay.Deadline(i);
            }
            var path = a.Path;
            path.Clear();
            path.Add(a.Pos);
            a.Length = a.Travel = a.Elapsed = 0;
            a.Segment = 1;
            for (int i = 1; i < _waypoints.Count; i++)
            {
                var p = _waypoints[i - 1];
                var q = _waypoints[i];
                var u = (q - _waypoints[Mathf.Max(0, i - 2)]) * .5f;
                var v = (_waypoints[Mathf.Min(i + 1, _waypoints.Count - 1)] - p) * .5f;
                for (int j = 1; j <= 16; j++)
                {
                    float t = j / 16f;
                    var point = Vector2.Lerp(p, q, t * t * (3 - 2 * t)) + t * (1 - t) * ((1 - t) * u - t * v);
                    a.Length += Vector2.Distance(path[path.Count - 1], point);
                    path.Add(point);
                }
            }
            a.Duration = Mathf.Max(a.Length / 230 + PresentationMath.WalkRamp, (float)(end - _playTime) + .46f);
        }

        private static void AdvanceWalk(CombatActor a, float step)
        {
            if (a.Segment >= a.Path.Count) return;
            a.Elapsed = Mathf.Min(a.Duration, a.Elapsed + step);
            float left = a.Duration - a.Elapsed;
            float target = a.Length * PresentationMath.WalkProgress(a.Elapsed, a.Duration);
            float remaining = target - a.Travel;
            a.Travel = target;
            while (a.Segment < a.Path.Count)
            {
                var next = a.Path[a.Segment];
                float length = Vector2.Distance(a.Pos, next);
                if (remaining < length && left > 0)
                {
                    a.Pos = Vector2.MoveTowards(a.Pos, next, remaining);
                    break;
                }
                a.Pos = next;
                remaining -= length;
                a.Segment++;
            }
        }

        private void MoveActors(float step)
        {
            bool returning = _ending >= PresentationMath.Settle;
            foreach (var a in _living)
            {
                var strike = a.Attack;
                if (a.Melee && strike != null && strike.Contact == null && strike.Kind != StrikeKind.Support)
                    foreach (int id in strike.Targets)
                        if (_actors.TryGetValue(id, out var b) && b.Piece.Side != a.Piece.Side &&
                            a.Piece.Hex.Distance(b.Piece.Hex) == 1)
                        {
                            strike.Contact = b;
                            strike.Kind = StrikeKind.Melee;
                            break;
                        }
                var facing = strike?.Contact ?? a.Target;
                a.Opponent = !returning && a.Melee && facing != null && (!facing.Piece.Dead || a.Connecting) &&
                    a.Piece.Hex.Distance(facing.Piece.Hex) == 1 ? facing : null;
                var previous = a.Pos;
                if (returning)
                {
                    float left = PresentationMath.Return + PresentationMath.Settle - _ending;
                    a.Pos = Vector2.Lerp(a.Pos, a.Home, step / Mathf.Max(step, left + step));
                }
                else if (_ending < 0) AdvanceWalk(a, step);
                var motion = a.Pos - previous;
                a.Walking = motion.sqrMagnitude > .00001f;
                a.Heading = motion.normalized;
                float look = facing == null ? a.Direction : facing.Goal.x - a.Goal.x;
                if (a.Walking && !returning && a.Segment < a.Path.Count)
                    look = a.Path[Mathf.Min(a.Path.Count - 1, a.Segment + 2)].x - a.Pos.x;
                else if (returning) look = motion.x;
                if (Mathf.Abs(look) > .01f && Mathf.Sign(look) != a.Direction)
                {
                    a.Turn = Mathf.MoveTowards(a.Turn, .45f, step * 9);
                    if (a.Turn <= .45f) a.Direction = Mathf.Sign(look);
                }
                else a.Turn = Mathf.MoveTowards(a.Turn, 1, step * 9);
                bool close = a.Opponent != null && Vector2.Distance(a.Pos, a.Goal) < 44;
                a.Approach = a.Connecting && a.Opponent != null ? 1 :
                    Mathf.MoveTowards(a.Approach, close ? 1 : 0, step / .24f);
                float stride = a.Stride;
                a.Stride += motion.magnitude / (_duo ? 32 : 40);
                if (!_reduced && (int)a.Stride > (int)stride)
                    _footDust.Add((a.Pos + a.Sidestep, _clock, a.Direction));
            }
            foreach (var a in _living)
            {
                Vector2 dodge = default;
                if (a.Walking && !returning && a.Approach == 0)
                    foreach (var b in _living)
                    {
                        if (a == b || b == a.Opponent || Vector2.Dot(a.Heading, b.Heading) > .6f) continue;
                        var delta = b.Pos - a.Pos;
                        float weight = Mathf.Clamp01(1 - delta.magnitude / 82);
                        dodge += new Vector2(-a.Heading.y, a.Heading.x) * (22 * weight);
                    }
                a.Sidestep = Vector2.MoveTowards(a.Sidestep, Vector2.ClampMagnitude(dodge, 22), step * 64);
            }
            for (int i = _footDust.Count - 1; i >= 0; i--)
                if (_clock - _footDust[i].born > .26f) _footDust.RemoveAt(i);
            foreach (var slot in _slots)
            {
                var a = slot.Actor;
                if (a == null) continue;
                if (a.Piece.Dead)
                {
                    if (a.DeathAge >= (AnimationsFor(a.Piece.Unit.Id)?.animations.death?.Duration ?? .34f) + .2f)
                    {
                        a.Gauge.RemoveFromHierarchy();
                        a.Content.RemoveFromHierarchy();
                        slot.Actor = null;
                        _bodies.Remove(a.Piece.Id);
                    }
                    continue;
                }
                float charge = a.Piece.Active("ui.status.stunned", _replay.Time) ? 0 : _replay.ActionCharge(a.Piece.Id, _instant);
                a.Charge.style.width = Length.Percent(100 * charge);
                var lunge = a.Opponent == null && a.Attack?.Contact == null ? StrikeOffset(a.Attack, a.Attack?.Age ?? 0) : default;
                a.Foot = a.Pos + a.Sidestep + lunge + a.Push * PresentationMath.Knockback(a.HitAge, a.Force, _reduced);
                bool marked = false;
                foreach (var s in _strikes)
                    if (s.Age >= 0 && s.Age < s.Wind && s.Slot is SkillSlot.Ultimate or SkillSlot.Periodic &&
                        System.Array.IndexOf(s.Targets, a.Piece.Id) >= 0) { marked = true; break; }
                a.Root.EnableInClassList("castTarget", marked);
                a.Root.EnableInClassList("castSource", a.Attack != null && a.Attack.Age < a.Attack.Wind &&
                    a.Attack.Slot is SkillSlot.Ultimate or SkillSlot.Periodic);
            }
        }

        private static Vector2 ContactPoint(Rect a, Rect b)
        {
            var low = Vector2.Max(a.min, b.min);
            var high = Vector2.Min(a.max, b.max);
            return (low + high) * .5f;
        }

        // Après échantillonnage des portraits, dans le repère du plateau.
        // On résout les duels avant leurs flancs pour que les renforts visent
        // la position déplacée. Les pieds logiques ne quittent jamais leur hexagone.
        private void PlaceMelee()
        {
            foreach (var a in _living)
            {
                a.Placed = false;
                if (a.Opponent != null || a.Approach == 0) a.Shift = default;
            }
            foreach (var a in _living) Place(a);

            void Place(CombatActor a)
            {
                if (a.Placed) return;
                a.Placed = true;
                var b = a.Opponent;
                if (b == null || a.Shape.width <= 0 || b.Shape.width <= 0) return;
                bool duel = !b.Piece.Dead && b.Opponent == a;
                if (duel) b.Placed = true;
                else if (!b.Piece.Dead) Place(b);

                var axis = a.Goal - b.Goal;
                var span = (a.Shape.size + b.Shape.size) * .5f;
                bool impact = a.Connecting || duel && b.Connecting;
                float guard = _reduced ? 0 : Mathf.Sin(_clock * 5 + a.Piece.Id);
                float gap = impact ? 2 : 2.5f + guard;
                var separation = new Vector2(Mathf.Sign(axis.x) * (span.x + gap), 0);
                // Trois voisins possibles par côté. À deux, décaler les deux
                // gardes pour laisser la jauge du bas entre les silhouettes.
                int above = 0, below = 0;
                float arrival = 0;
                foreach (var c in _living)
                {
                    if (c == a || c.Opponent != b || Mathf.Sign(c.Goal.x - b.Goal.x) != Mathf.Sign(axis.x)) continue;
                    arrival = Mathf.SmoothStep(0, 1, c.Approach);
                    if (c.Goal.y < a.Goal.y) above++;
                    else below++;
                }
                if (above + below == 1)
                    separation.y = Mathf.Lerp(Mathf.Clamp(axis.y, -span.y * .55f, span.y * .55f),
                        (above - below) * Mathf.Min(span.y * .85f, a.Shape.height * .5f + 16), arrival);
                else if (axis.y != 0)
                {
                    bool flank = above + below == 2;
                    separation.y = Mathf.Sign(axis.y) * (flank ? span.y + gap : span.y * .55f);
                    if (flank) separation.x = Mathf.Sign(axis.x) * span.x * .72f;
                }
                var center = b.Piece.Dead ? b.Bounds.center : b.Foot + b.Shift + b.Shape.center;
                var delta = center + separation - a.Foot - a.Shape.center;
                float weight = impact ? 1 : Mathf.SmoothStep(0, 1, a.Approach);
                if (duel)
                {
                    // Transfert progressif du poids vers l'attaquant.
                    static float Lead(CombatActor actor) => actor.Attack?.Contact == null ? 0 :
                        Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(actor.Attack.Age - actor.Attack.Wind) / .2f);
                    float share = .5f + .22f * (Lead(b) - Lead(a));
                    b.Shift = -delta * (share * weight);
                    delta *= 1 - share;
                }
                a.Shift = delta * weight;
            }
            bool depthChanged = false;
            foreach (var a in _living)
            {
                var foot = a.Foot + (a.Opponent == null ? a.Shift * a.Approach : a.Shift);
                // Garder aussi les grandes poses et la plaque sous la plinthe.
                float scale = _stage.style.scale.value.value.x;
                float clearance = a.Boss ? 0 : (a.Plate.height + 24) / scale;
                float wall = _mobile ? 116 : 82;
                foot.y = Mathf.Clamp(foot.y, Mathf.Max(BackEdge, wall - a.Shape.yMin + clearance), FrontEdge);
                float half = FloorHalf(foot.y);
                foot.x = Mathf.Clamp(foot.x, 640 - half, 640 + half);
                var offset = foot - a.Home;
                depthChanged |= a.Root.Offset.y != offset.y;
                a.Root.Offset = offset;
                a.Root.style.translate = new Translate(offset.x, offset.y);
            }
            if (depthChanged) _allyCamp.Sort(Depth);
            _fx.MarkDirtyRepaint();
        }

        private static int Depth(VisualElement left, VisualElement right)
        {
            if (!(left is RuneSlot a) || !(right is RuneSlot b)) return 0;
            int order = (a.BoardFeet.y + a.Offset.y).CompareTo(b.BoardFeet.y + b.Offset.y);
            return order != 0 ? order : a.BoardFeet.x.CompareTo(b.BoardFeet.x);
        }

        private void PaintDust(Painter2D paint)
        {
            foreach (var dust in _footDust)
            {
                float t = (_clock - dust.born) / .26f;
                for (int i = 0; i < 3; i++)
                    Disc(paint, dust.point + new Vector2(-dust.direction * (4 + i * 6 + 14 * t), -(6 + i * 3) * t),
                        (3 + i) * (1 - t), Fade(new Color32(238, 198, 155, 255), .55f * (1 - t)));
            }
        }
    }
}
