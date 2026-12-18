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
            public RuneSlot Root;
            public VisualElement Content, Charge;
            public Vector2 Home, Pos, Goal;
            public CombatActor Target;
            public bool Melee, Walking, Flash;
            public float HitAge = 10, DeathAge = 10, Force, NextFlash, StepTime;
            public Strike Attack;
            public (int hp, int max, int shield, int mana, int revision, string status, bool dead) Hud;
            public float Direction => Piece.Side == CombatSide.Player ? 1 : -1;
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
            PlanContact();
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
                if (force <= 0 || _reduced) continue;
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
                if (a.Attack != null && a.Attack.Age >= Mathf.Max(a.Attack.Clip?.Duration ?? 0, a.Attack.Wind + .28f))
                    a.Attack = null;
            }
            for (int i = _strikes.Count - 1; i >= 0; i--)
            {
                var s = _strikes[i];
                s.Age += step;
                if (s.Age > Mathf.Max(s.Clip?.Duration ?? 0, s.Wind + .32f)) _strikes.RemoveAt(i);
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
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var pop = _pops[i];
                _age = _clock - pop.born;
                if (_age < .8f) pop.draw();
                else { pop.root.RemoveFromHierarchy(); _pops.RemoveAt(i); }
            }
            float force = _options.Shake && !_reduced ? Mathf.Pow(Mathf.Max(0, 1 - _elapsed * 4), 2) * _shakeForce : 0;
            _stage.style.translate = new Translate(Mathf.Round(force * Mathf.Sin(_elapsed * 91)),
                Mathf.Round(force * Mathf.Sin(_elapsed * 127)), 0);
            _fx.MarkDirtyRepaint();
            return _ending >= PresentationMath.Settle + PresentationMath.Return;
        }

        private void SyncActors()
        {
            if (!_continuous)
            {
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
                        Pos = _actors.TryGetValue(p.Id, out var prior) ? prior.Pos : home,
                        Melee = StrikeStyle.IsMeleeFighter(p.Unit) };
                    slot.Actor = _actors[p.Id] = actor;
                    var info = _session.Run.Combat.Units[p.Id];
                    var bearer = Bearer(info);
                    var enemy = info.Side == CombatSide.Enemy && !info.IsSummon ? EnemyAt(info.StartRow, info.StartColumn) : default;
                    Inspect(content, p.Unit, piece: p, bearer: bearer, enemy: enemy, unitBubble: true);
                    DrawGauges(content, cell, p);
                    Badge(content, p.Unit, p, bearer?.InstanceId ?? ~p.Id);
                    if (enemy.Ghost) RivalDots(content, enemy);
                    if (p.Unit.Stars > 1 || p.Unit.Awakening != null)
                    {
                        var marks = Box(content, "unitMarks");
                        marks.pickingMode = PickingMode.Ignore;
                        if (p.Unit.Stars > 1) StarRow(marks, p.Unit.Stars, 2);
                        if (p.Unit.Awakening != null) Glyph(marks, PrototypeGlyphs.Awakening, 2, "glyph awake");
                    }
                    Dots(content, bearer);
                }
                var hud = (p.Health, p.Maximum, p.Shield, p.Mana, p.Revision, p.Status(_replay.Time), p.Dead);
                if (actor.Charge == null || !actor.Hud.Equals(hud))
                {
                    if (actor.Charge != null) DrawGauges(actor.Content, cell, p);
                    actor.Hud = hud;
                    actor.Charge = actor.Content.Q(className: "chargeFill");
                }
                if (!p.Dead) _living.Add(actor);
                if (p.Dying) actor.DeathAge = 0;
                if (p.Hit)
                {
                    actor.HitAge = 0;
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
            if (_continuous) PlanContact();
        }

        private float Spacing => _duo ? 84 : _mobile ? 94 : 104;

        private void PlanContact()
        {
            foreach (var a in _living)
            {
                var target = _replay.TargetFor(a.Piece);
                a.Target = target != null && _actors.TryGetValue(target.Id, out var other) ? other : null;
                a.Goal = a.Home;
                if (!a.Melee && a.Target != null)
                {
                    float sign = ((_replay.NextAction + a.Piece.Id) & 1) == 0 ? 1 : -1;
                    a.Goal += new Vector2(a.Direction * (9 + sign * 6), Mathf.Clamp(a.Target.Home.y - a.Home.y, -9, 9));
                }
            }
            foreach (var a in _living)
            {
                if (!a.Melee || a.Target == null) continue;
                var t = a.Target;
                var point = t.Melee ? new Vector2(640, (a.Home.y + t.Home.y) * .5f) : t.Goal;
                point.x -= a.Direction * Spacing * (t.Melee ? .5f : 1);
                a.Goal = point;
            }
            // Suivre également une mêlée qui poursuit un tireur hors du centre.
            foreach (var a in _living)
                if (a.Melee && a.Target?.Melee == true && a.Target.Target?.Melee == false)
                    a.Goal = a.Target.Goal - Vector2.right * (a.Direction * Spacing);
            Separate(true);
        }

        // Les postes et les trajectoires partagent les mêmes gabarits. En cas d'égalité,
        // l'ordre stable des cases distribue les assaillants au-dessus et au-dessous.
        private void Separate(bool goals)
        {
            float height = CombatPitch * Logical;
            float top = (_mobile ? 161 : 116) * Logical;
            float bottom = top + 4 * (height - (_mobile ? 2 : 4));
            for (int pass = 0; pass < 12; pass++)
            {
                bool changed = false;
                for (int i = 0; i < _living.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    var a = _living[i];
                    var b = _living[j];
                    var x = goals ? a.Goal : a.Pos;
                    var y = goals ? b.Goal : b.Pos;
                    var delta = x - y;
                    float dx = Spacing - Mathf.Abs(delta.x);
                    float dy = height - Mathf.Abs(delta.y);
                    if (dx <= .5f || dy <= .5f) continue;
                    bool horizontal = dx < dy || Mathf.Abs(delta.y) < 1 && a.Piece.Side != b.Piece.Side;
                    float sign = delta.y == 0 ? 1 : Mathf.Sign(delta.y);
                    // Dans une file pleine, répartir horizontalement la paire bloquée au bord.
                    if (pass >= 6 && dy > height * .2f && (x.y <= top || y.y <= top || x.y >= bottom || y.y >= bottom))
                        horizontal = true;
                    if (horizontal)
                    {
                        float push = (delta.x == 0 ? -a.Direction : Mathf.Sign(delta.x)) * dx * .5f;
                        x.x = Mathf.Clamp(x.x + push, 72, 1208);
                        y.x = Mathf.Clamp(y.x - push, 72, 1208);
                    }
                    else
                    {
                        x.y = Mathf.Clamp(x.y + sign * dy * .5f, top, bottom);
                        y.y = Mathf.Clamp(y.y - sign * dy * .5f, top, bottom);
                    }
                    if (goals) { a.Goal = x; b.Goal = y; }
                    else { a.Pos = x; b.Pos = y; }
                    changed = true;
                }
                if (!changed) break;
            }
        }

        private void MoveActors(float step)
        {
            bool returning = _ending >= PresentationMath.Settle;
            foreach (var a in _living)
            {
                Vector2 goal = returning ? a.Home : _ending >= 0 ? a.Pos : a.Goal;
                float distance = Vector2.Distance(a.Pos, goal);
                float left = returning ? PresentationMath.Return + PresentationMath.Settle - _ending :
                    _clock < PresentationMath.Opening ? PresentationMath.Opening - _clock : .32f;
                float speed = distance / Mathf.Max(step, left + step);
                if (!returning && _clock >= PresentationMath.Opening) speed = Mathf.Max(a.Melee ? 480 : 100, speed);
                a.Walking = distance > 1;
                a.Pos = Vector2.MoveTowards(a.Pos, goal, step * speed);
                if (a.Walking && !_reduced && a.StepTime <= _clock)
                {
                    _footDust.Add((a.Pos, _clock, Mathf.Sign(goal.x - a.Pos.x)));
                    a.StepTime = _clock + .19f;
                }
            }
            if (!returning) Separate(false);
            for (int i = _footDust.Count - 1; i >= 0; i--)
                if (_clock - _footDust[i].born > .26f) _footDust.RemoveAt(i);
            bool depthChanged = false;
            foreach (var slot in _slots)
            {
                var a = slot.Actor;
                if (a == null) continue;
                if (a.Piece.Dead)
                {
                    if (a.DeathAge >= (AnimationsFor(a.Piece.Unit.Id)?.animations.death?.Duration ?? .34f) + .2f)
                    {
                        a.Content.RemoveFromHierarchy();
                        slot.Actor = null;
                        _bodies.Remove(a.Piece.Id);
                    }
                    continue;
                }
                float charge = a.Piece.Active("ui.status.stunned", _replay.Time) ? 0 : _replay.ActionCharge(a.Piece.Id, _instant);
                a.Charge.style.width = Length.Percent(100 * charge);
                var lunge = StrikeOffset(a.Attack, a.Attack?.Age ?? 0);
                var offset = a.Pos - a.Home + lunge - Vector2.right * (a.Direction *
                    PresentationMath.Knockback(a.HitAge, a.Force, _reduced));
                depthChanged |= Mathf.Round(a.Root.Offset.y) != Mathf.Round(offset.y);
                a.Root.Offset = offset;
                a.Root.style.translate = new Translate(Mathf.Round(offset.x), Mathf.Round(offset.y));
                bool marked = false;
                foreach (var s in _strikes)
                    if (s.Age >= 0 && s.Age < s.Wind && s.Slot is SkillSlot.Ultimate or SkillSlot.Periodic &&
                        System.Array.IndexOf(s.Targets, a.Piece.Id) >= 0) { marked = true; break; }
                a.Root.EnableInClassList("castTarget", marked);
                a.Root.EnableInClassList("castSource", a.Attack != null && a.Attack.Age < a.Attack.Wind &&
                    a.Attack.Slot is SkillSlot.Ultimate or SkillSlot.Periodic);
            }
            if (depthChanged && _living.Count > 1) _allyCamp.Sort(Depth);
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
