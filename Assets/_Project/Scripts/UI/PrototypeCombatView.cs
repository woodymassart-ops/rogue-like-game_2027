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
            Header();
            var bar = Box(_page, "row timeline");
            Text(bar, "INITIATIVE", "muted");
            _timeline = Box(Box(bar, "grow window"), "row");
            _nextTurn = -1;
            _slide = 0;
            _freeze = 0;
            _field = Box(_page, "grow");
            var controls = Box(_page, "row controls");
            _speedLabel = Text(controls, $"Vitesse ×{_speed}", "muted grow");
            foreach (int speed in new[] { 1, 2, 4 })
                Click(controls, $"×{speed}", () =>
                {
                    _speed = speed;
                    _speedLabel.text = $"Vitesse ×{speed}";
                }, "refresh");
            Click(controls, "Passer", FinishReplay, "upgrade");
            _replay = new CombatReplay(_run.Combat);
            _remaining = 0;
            FocusFirst();
        }

        private void Update()
        {
            if (_replay == null) return;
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
                    if (!_replay.Step()) { FinishReplay(); return; }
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
            _timeline.style.translate = new Translate(137 * _slide * _slide, 0, 0);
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
            foreach (var (actor, time, slot) in CombatReplay.Upcoming(_run.Combat.Events, _replay.Cursor))
            {
                var info = _run.Combat.Units[actor];
                string mark = slot == SkillSlot.Ultimate ? "Ultime" : slot == SkillSlot.Periodic ? "Spécial" : $"t {time}";
                Text(timeline, $"{Initials(info.Definition.Name)} {actor + 1} · {mark}",
                    info.Side == CombatSide.Enemy ? "turn enemy red" : "turn muted");
            }
        }

        private void DrawFrame()
        {
            _animate = null;
            _field.Clear();
            Timeline();
            foreach (var side in new[] { CombatSide.Enemy, CombatSide.Player })
            {
                bool enemy = side == CombatSide.Enemy;
                Text(_field, enemy ? "ENNEMIS" : "VOTRE ÉQUIPE", enemy ? "red" : "muted");
                var ranks = enemy ? new[] { BoardRow.Back, BoardRow.Front } : new[] { BoardRow.Front, BoardRow.Back };
                foreach (var rank in ranks)
                {
                    var row = Box(_field, "row fighting");
                    for (int i = 0; i < 4; i++)
                    {
                        var cell = Box(row, enemy ? "fighter enemy" : "fighter");
                        var p = _replay.Pieces.Where(x => x.Side == side && x.Row == rank && x.Column == i)
                            .OrderBy(x => x.Dead).FirstOrDefault();
                        if (p == null) continue;
                        if (p.Dead && !p.Dying)
                        {
                            Text(cell, p.Unit.Name + " · K.O.", "fallen");
                            continue;
                        }
                        Inspect(cell, p.Unit);
                        var line = Box(cell, "row");
                        Badge(line, p.Unit, p);
                        var stats = Box(line, "grow");
                        Text(stats, $"{p.Id + 1} · {p.Unit.Name}", "small");
                        if (p.Id == _replay.Actor) cell.AddToClassList("acting");
                        Meter(stats, p.Health, p.Maximum, "health");
                        Meter(stats, p.Mana, p.Unit.MaxMana, "mana");
                        Meter(stats, p.Shield, Mathf.Max(p.Shield, p.Maximum), "shield");
                        Text(stats, $"PV {p.Health}/{p.Maximum}    PM {p.Mana}\nBouclier {p.Shield}", "small");
                        Text(stats, p.Status(_replay.Time), "status");
                        Impact(cell, p);
                    }
                }
            }
            Text(_field, $"Tic {_replay.Time}    /    {_replay.Message}", "message");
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
            var fill = Box(Box(parent, "track"), kind);
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(maximum > 0 ? 100f * amount / maximum : 0);
        }

        private void FinishReplay()
        {
            if (_replay == null) return;
            _replay = null;
            int round = State.Round;
            var result = _run.Finish();
            _animate = null;
            ClearPage();
            FocusFirst();
            var panel = Box(_page, "summary");
            if (!result.Success) { Text(panel, result.Error, "error"); return; }
            string outcome = _run.Combat.Outcome switch
            {
                CombatOutcome.Victory => "Victoire", CombatOutcome.Draw => "Défaite atténuée", _ => "Défaite"
            };
            Text(panel, $"Round {round}   /   {outcome}", "title");
            Text(panel, $"Voile perdu   {_run.VeilLost}       Lueurs gagnées   +{_run.Income}", "gold");
            if (State.Phase == RunPhase.Preparation)
                Click(panel, $"Préparer le round {State.Round}", Prepare, "primary");
            else
            {
                Text(panel, State.Phase == RunPhase.Won ? "Manoir conquis" : "Le Voile est tombé", "title");
                Text(panel, $"Voile restant   {State.Veil}", "muted");
                SeedControls(panel);
                _notice = Text(panel, "", "error");
            }
        }
    }
}
