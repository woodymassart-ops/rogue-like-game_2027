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
        private VisualElement _moving;
        private float _motion;

        private void BeginReplay()
        {
            Header();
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
        }

        private void Update()
        {
            if (_replay == null) return;
            _remaining -= UnityEngine.Time.unscaledDeltaTime * _speed;
            if (_remaining <= 0)
            {
                if (!_replay.Step()) { FinishReplay(); return; }
                _remaining = .42f;
                DrawFrame();
            }
            if (_moving != null)
                _moving.style.top = _motion * Mathf.Sin(Mathf.PI * _remaining / .42f);
        }

        private void DrawFrame()
        {
            _field.Clear();
            _moving = null;
            var timeline = Box(_field, "row timeline");
            Text(timeline, $"INITIATIVE\nTic {_replay.Time}", "muted");
            foreach (var (actor, time, slot) in CombatReplay.Upcoming(_run.Combat.Events, _replay.Cursor))
            {
                var info = _run.Combat.Units[actor];
                string mark = slot == SkillSlot.Ultimate ? "Ultime" : slot == SkillSlot.Periodic ? "Spécial" : $"t {time}";
                Text(timeline, $"{Initials(info.Definition.Name)} {actor + 1} · {mark}",
                    info.Side == CombatSide.Enemy ? "turn enemy red" : "turn muted");
            }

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
                        if (p.Impact != null) Text(cell, p.Impact, "impact");
                        if (p.Dead)
                        {
                            if (p.Hit) Portrait(cell, p.Unit.Id, p);
                            Text(cell, p.Unit.Name + " · K.O.", "fallen");
                            continue;
                        }
                        var line = Box(cell, "row");
                        Badge(line, p.Unit, p);
                        Text(line, $"{p.Id + 1} · {p.Unit.Name}", "small grow");
                        if (p.Id == _replay.Actor)
                        {
                            _moving = cell;
                            _motion = enemy ? 6 : -6;
                            cell.AddToClassList("acting");
                        }
                        Meter(cell, p.Health, p.Maximum, "health");
                        Meter(cell, p.Mana, p.Unit.MaxMana, "mana");
                        Meter(cell, p.Shield, Mathf.Max(p.Shield, p.Maximum), "shield");
                        Text(cell, $"PV {p.Health}/{p.Maximum}    Mana {p.Mana}    Bouclier {p.Shield}", "small");
                        Text(cell, p.Status(_replay.Time), "status");
                    }
                }
            }
            Text(_field, _replay.Message, "message");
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
            _page.Clear();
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
