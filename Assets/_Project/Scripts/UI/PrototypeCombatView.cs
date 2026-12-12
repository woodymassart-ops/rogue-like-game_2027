using static RogueLikeGame.UI.UiText;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private CombatReplay _replay;
        private VisualElement _field;
        private Label _speedLabel;
        private int _speed = 1;
        private float _remaining;
        private VisualElement _timeline;
        private System.Action _animate;
        private float _age, _elapsed, _slide;
        private int _freeze;
        private bool _shake;
        private float _nextFlash;
        private bool _flash;
        private int _nextTurn;

        private void BeginReplay()
        {
            _audio.Theme(Sound.Combat);
            Header();
            _banner.parent.AddToClassList("combatHeader");
            var bar = Box(_page, "row timeline");
            Text(bar, T("ui.combat.timeline"), "muted");
            _timeline = Box(Box(bar, "grow window"), "row");
            _nextTurn = -1;
            _slide = 0;
            _freeze = 0;
            _field = Box(_page, "grow");
            _slots.Clear();
            _speech = null;
            foreach (var side in new[] { CombatSide.Enemy, CombatSide.Player })
            {
                bool enemy = side == CombatSide.Enemy;
                var ranks = enemy ? new[] { BoardRow.Back, BoardRow.Front } : new[] { BoardRow.Front, BoardRow.Back };
                foreach (var rank in ranks)
                {
                    var row = Box(_field, "row fighting");
                    for (int i = 0; i < 4; i++)
                        _slots.Add(new CombatSlot(Box(row, enemy ? "fighter enemy" : "fighter"), side, rank, i));
                }
            }
            var controls = Box(_page, "row controls");
            _log = Text(controls, "", "message grow");
            _speedLabel = Text(controls, T("ui.combat.speed", _speed), "muted");
            foreach (int speed in new[] { 1, 2, 4 })
                Click(controls, T("ui.combat.speed_button", speed), () =>
                {
                    _speed = speed;
                    _speedLabel.text = T("ui.combat.speed", speed);
                }, "refresh");
            Click(controls, T("ui.combat.skip"), FinishReplay, "upgrade");
            _replay = new CombatReplay(_run.Combat);
            _remaining = 2.5f;
            AdvanceReplay();
            DrawFrame();
            _lesson = Preparation.CombatLesson(_lesson);
            if (_lesson == Lesson.Timeline)
            {
                _timeline.parent.AddToClassList("target");
                _field.AddToClassList("dim");
            }
            Banner();
            _speech = Box(_field, "speech");
            foreach (var group in _run.Combat.Units.Where(x => !x.IsSummon).GroupBy(x => x.Side))
            {
                var speaker = group.OrderByDescending(x => x.Definition.MaxHealth).First().Definition;
                Text(_speech, speaker.Name + " " + Story(speaker.Id, "line"), "small grow");
            }
            FocusFirst();
        }

        private bool AdvanceReplay()
        {
            int from = _replay.Cursor;
            if (!_replay.Step()) return false;
            _audio.Replay(_run.Combat, from, _replay.Cursor, _speed);
            return true;
        }

        private void Update()
        {
            _audio.Update();
            if (_replay == null || _shooting) return;
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            _slide = Mathf.Max(0, _slide - dt * 5);
            if (_freeze > 0) _freeze--;
            else
            {
                _remaining -= dt * _speed;
                _age += dt * _speed;
                if (_remaining <= 0)
                {
                    if (!AdvanceReplay()) { FinishReplay(); return; }
                    _remaining = .42f;
                    _age = _elapsed = 0;
                    _freeze = _replay.Pieces.Any(p => p.Dying || p.Critical) ? 3 : 0;
                    _shake = PresentationMath.Shake(_reduced, _replay.Pieces.Any(p => p.Heavy || p.Dying), _replay.Ultimate);
                    _flash = !_reduced && Time.unscaledTime >= _nextFlash && _replay.Pieces.Any(p => p.Hit);
                    if (_flash) _nextFlash = Time.unscaledTime + .34f;
                    DrawFrame();
                }
            }
            float force = _shake ? Mathf.Pow(Mathf.Max(0, 1 - _elapsed * 4), 2) * 5 : 0;
            _field.style.translate = new Translate(Mathf.Round(force * Mathf.Sin(_elapsed * 91)),
                Mathf.Round(force * Mathf.Sin(_elapsed * 127)), 0);
            _timeline.style.translate = new Translate(188 * _slide * _slide, 0, 0);
            _animate?.Invoke();
        }

        private void Timeline()
        {
            var events = _run.Combat.Events;
            int next = _replay.Cursor;
            while (next < events.Count && events[next].Type != CombatEventType.TurnStarted) next++;
            if (_nextTurn == next) return;
            if (_nextTurn >= 0) _slide = 1;
            _nextTurn = next;
            var timeline = _timeline;
            timeline.Clear();
            foreach (var (actor, distance, slot) in Preparation.Queue(events, _replay.Cursor))
            {
                var info = _run.Combat.Units[actor];
                bool enemy = info.Side == CombatSide.Enemy;
                var tile = Box(timeline, enemy ? "turn enemy" : "turn");
                Badge(tile, info.Definition);
                Inspect(tile, info.Definition);
                if (slot == SkillSlot.Ultimate) tile.AddToClassList("ultimate");
                if (slot == SkillSlot.Ultimate || slot == SkillSlot.Periodic)
                    Text(tile, T(slot == SkillSlot.Ultimate ? "ui.combat.turn_ult" : "ui.combat.turn_special"), "turnMark");
                Text(tile, T("ui.turn_distance", distance), "count");
            }
        }

        private readonly System.Collections.Generic.List<CombatSlot> _slots = new System.Collections.Generic.List<CombatSlot>();
        private Label _log;
        private VisualElement _speech;

        private sealed class CombatSlot
        {
            public readonly VisualElement Cell;
            public readonly CombatSide Side;
            public readonly BoardRow Row;
            public readonly int Column;
            private (CombatReplay.Piece, int, int, int, int, bool, string) _last;
            private bool _animated;

            public CombatSlot(VisualElement cell, CombatSide side, BoardRow row, int column)
            {
                Cell = cell;
                Side = side;
                Row = row;
                Column = column;
            }

            public bool Changed(CombatReplay.Piece piece, string status)
            {
                var state = (piece, piece?.Health ?? 0, piece?.Maximum ?? 0, piece?.Mana ?? 0,
                    piece?.Shield ?? 0, piece?.Dead == true, status);
                bool animated = piece != null && (piece.Acting || piece.Hit || piece.Dying ||
                    piece.Impact != null || piece.ShieldDelta != 0);
                bool changed = animated || _animated || !_last.Equals(state);
                _animated = animated;
                _last = state;
                return changed;
            }
        }

        private void DrawFrame()
        {
            _animate = null;
            _speech?.RemoveFromHierarchy();
            _speech = null;
            Timeline();
            foreach (var slot in _slots)
            {
                var p = _replay.Pieces.Where(x => x.Side == slot.Side && x.Row == slot.Row && x.Column == slot.Column)
                    .OrderBy(x => x.Dead).FirstOrDefault();
                var cell = slot.Cell;
                cell.EnableInClassList("acting", p != null && p.Id == _replay.Actor);
                string status = p?.Status(_replay.Time);
                if (!slot.Changed(p, status)) continue;
                cell.Clear();
                if (p == null) continue;
                if (p.Dead && !p.Dying)
                {
                    Text(cell, T("ui.combat.ko", p.Unit.Name), "fallen");
                    continue;
                }
                var content = Box(cell, "fighterContent");
                Inspect(content, p.Unit, piece: p);
                Badge(Box(content, "row"), p.Unit, p);
                var stats = Box(content, "meters");
                Text(stats, p.Unit.Name, "count fighterName");
                Meter(stats, p.Health, p.Maximum, "health");
                Meter(stats, p.Mana, p.Unit.MaxMana, "mana");
                Meter(stats, p.Shield, Mathf.Max(p.Shield, p.Maximum), "shield");
                Text(stats, status, "status count");
                Impact(content, p);
            }
            _log.text = T("ui.combat.tick", _replay.Time) + "  /  " + _replay.Message;
        }

        private void Impact(VisualElement cell, CombatReplay.Piece p)
        {
            void Pop(string value, string kind, int offset)
            {
                var number = Text(cell, value, "impact " + kind);
                number.pickingMode = PickingMode.Ignore;
                _animate += () =>
                {
                    float t = Mathf.Clamp01(_age / .4f);
                    number.style.top = offset + 32 - 24 * Mathf.Sin(t * 2.4f);
                    number.style.opacity = Mathf.Clamp01((1 - t) * 3);
                };
            }
            if (p.Impact != null)
                Pop(p.Impact + (p.Critical ? " !" : ""), p.Hit ? "damage" : "heal", 0);
            if (p.ShieldDelta != 0) Pop($"{p.ShieldDelta:+0;-0}", "ward", 28);
            if (!p.Hit || _reduced) return;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3 + .3f;
                var spark = Box(cell, "spark");
                spark.pickingMode = PickingMode.Ignore;
                _animate += () =>
                {
                    float t = Mathf.Clamp01(_age * 4);
                    float radius = 14 + 34 * t * (2 - t);
                    spark.style.left = 58 + Mathf.Round(radius * Mathf.Cos(angle));
                    spark.style.top = 54 + Mathf.Round(radius * Mathf.Sin(angle) + 10 * t * t);
                    spark.style.opacity = 1 - t;
                };
            }
        }

        private static void Meter(VisualElement parent, int amount, int maximum, string kind)
        {
            var line = Box(parent, "row");
            Icon(line, kind == "health" ? "Heart" : kind == "mana" ? "Mana" : "Shield");
            var fill = Box(Box(line, "track grow"), kind);
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(maximum > 0 ? 100f * amount / maximum : 0);
        }

        private void FinishReplay()
        {
            if (_replay == null) return;
            _replay = null;
            int round = State.Round;
            var result = _run.Finish();
            _audio.Result(_run.Combat.Outcome, _run.VeilLost, _run.Income);
            _animate = null;
            ClearPage();
            FocusFirst();
            var panel = Box(_page, "summary");
            if (!result.Success) { Text(panel, Preparation.Error(result.Code), "error"); return; }
            string outcome = _run.Combat.Outcome switch
            {
                CombatOutcome.Victory => "victory", CombatOutcome.Draw => "draw", _ => "defeat"
            };
            Text(panel, T("ui.result.round", round, T("ui.result." + outcome)), "title");
            Text(panel, T("ui.result.veil_lost", _run.VeilLost) + "    " + T("ui.result.lueurs_gained", _run.Income), "gold");
            _lesson = Preparation.ResultLesson(_lesson);
            if (_lesson == Lesson.Result) Bubble(panel);
            if (State.Phase == RunPhase.Preparation)
            {
                Text(panel, T("ui.result.flavor." + outcome), "detail");
                Click(panel, T("ui.result.next", State.Round), () =>
                {
                    if (_lesson == Lesson.Result) CompleteTutorial();
                    Prepare();
                }, "primary");
            }
            else
            {
                string key = State.Phase == RunPhase.Won ? "ui.victory." : "ui.defeat.";
                Text(panel, T(key + "title"), "title");
                Text(panel, T(key + "body"), "detail");
                Text(panel, T(key + "veil", State.Veil), "muted");
                Click(panel, T("ui.end.retry"), () => Restart(State.Seed), "primary");
                Click(panel, T("ui.end.title_screen"), () => { CreateRun(17); Title(); }, "choice");
            }
        }
    }
}
