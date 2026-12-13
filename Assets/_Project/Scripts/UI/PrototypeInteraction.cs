using System;
using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private const string TutorialKey = "Manor.Peikko.Done";
        private Lesson _lesson;
        private bool _retry;
        private static readonly string[] Lessons = { "", "tuto.01.buy", "tuto.02.place", "tuto.03.ranks",
            "tuto.04.preview", "tuto.05.ready", "tuto.06.timeline", "tuto.07.result" };

        private bool NoBudget => Current == Step.Buy &&
            !Player.Offers.Any(id => !string.IsNullOrEmpty(id) && DataFor(id).Cost <= Player.Lueurs);

        private void Observe(bool ally)
        {
            _lesson = Preparation.Advance(_lesson, Current, ally, !ally);
            if (!ally)
            {
                _selected = null;
                RefreshPreparation(false);
            }
        }

        private void CompleteTutorial()
        {
            _lesson = Lesson.Off;
            PlayerPrefs.SetInt(TutorialKey, 1);
            PlayerPrefs.Save();
        }

        private void Bubble(VisualElement parent)
        {
            var line = Box(parent, "row bubble");
            var copy = Box(line, "grow");
            string message = T(_retry && _lesson == Lesson.Buy ? "tuto.retry" : Lessons[(int)_lesson]);
            if (_lesson == Lesson.Buy && NoBudget) message = T("ui.no_budget");
            else if (_mobile && _lesson == Lesson.Buy) message = "Touche une carte, puis Acheter.";
            if (_mobile && _lesson == Lesson.Ready) message = "Prêt ? Tes lueurs restantes sont conservées.";
            if (_lesson == Lesson.Ranks) message += " " + T("ui.inspect");
            if (_lesson == Lesson.Preview) message += " " + T("ui.preview");
            Text(copy, "Peikko · " + message, "detail");
            Click(line, T("ui.skip"), () =>
            {
                bool preparing = _lesson < Lesson.Timeline;
                CompleteTutorial();
                line.RemoveFromHierarchy();
                if (preparing) RefreshPreparation(false);
                else if (_replay != null) { _timeline.parent.RemoveFromClassList("target"); _stage.RemoveFromClassList("dim"); Banner(); }
            }, "skip");
        }

        private readonly System.Collections.Generic.List<VisualElement> _destinations =
            new System.Collections.Generic.List<VisualElement>();
        private readonly System.Collections.Generic.Dictionary<VisualElement, Func<RunUnit, Command>> _moveTargets =
            new System.Collections.Generic.Dictionary<VisualElement, Func<RunUnit, Command>>();

        private void Drop(VisualElement target, Action<RunUnit> action)
        {
            target.userData = action;
            _destinations.Add(target);
        }

        private void Drag(VisualElement cell, RunUnit unit, Action select)
        {
            int pointer = -1;
            Vector2 start = default;
            VisualElement target = null, ghost = null;
            Label line = null;
            void Reset()
            {
                target?.RemoveFromClassList("hoverDrop");
                ghost?.RemoveFromHierarchy();
                if (ghost != null)
                {
                    EndRoleHints();
                    if (_forecast.panel != null) Forecast();
                }
                target = ghost = null;
                line = null;
                pointer = -1;
            }
            cell.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !e.isPrimary || pointer != -1) return;
                pointer = e.pointerId;
                start = e.position;
                cell.CapturePointer(pointer);
                e.StopPropagation();
            });
            cell.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_held != null || pointer != e.pointerId || unit == null) return;
                Vector2 pos = e.position;
                if (ghost == null)
                {
                    if ((pos - start).sqrMagnitude < 64) return;
                    HideTip();
                    _audio.Play(Sound.BoardPickup);
                    ghost = Box(_page, "ghost onboard");
                    Portrait(ghost, unit.Id);
                    line = Text(ghost, "", "roleLine");
                    BeginRoleHints(unit);
                }
                var hovered = _destinations.FindLast(x => HitSlot(x, pos));
                var local = _page.WorldToLocal(hovered != null && hovered.ClassListContains("tile")
                    ? hovered.worldBound.center : pos);
                SetPosition(ghost, local.x, local.y);
                target?.RemoveFromClassList("hoverDrop");
                if (hovered != target)
                {
                    target = hovered;
                    Forecast(target != null && target != cell && _moveTargets.TryGetValue(target, out var move)
                        ? move(unit) : null);
                }
                target?.AddToClassList("hoverDrop");
                UpdateRoleHints(unit, target, line);
                e.StopPropagation();
            });
            cell.RegisterCallback<PointerUpEvent>(e =>
            {
                if (pointer != e.pointerId) return;
                bool dragging = ghost != null;
                var destination = dragging ? _destinations.FindLast(x => HitSlot(x, e.position)) : null;
                cell.ReleasePointer(pointer);
                Reset();
                e.StopPropagation();
                if (!dragging && _longPress == null && cell.worldBound.Contains(e.position)) select();
                else if (dragging && destination != null && destination != cell)
                    ((Action<RunUnit>)destination.userData)(unit);
            });
            cell.RegisterCallback<PointerCancelEvent>(_ => Reset());
            cell.RegisterCallback<PointerCaptureOutEvent>(_ => Reset());
            cell.RegisterCallback<DetachFromPanelEvent>(_ => Reset());
        }

        private void PreviewMove(Command command)
        {
            var changes = TeamChanges(command);
            if (changes.Count == 0) { Send(command); return; }
            HideTip();
            var overlay = Box(_page.parent, "veil");
            _page.SetEnabled(false);
            var modal = Box(overlay, "summary compact teamPreview");
            Text(modal, "Déplacement · équipe", "title");
            ShowChanges(modal, changes);
            void Close()
            {
                overlay.RemoveFromHierarchy();
                _page.SetEnabled(true);
                FocusFirst();
            }
            var buttons = Box(modal, "row sellButtons");
            Click(buttons, T("ui.sell.cancel"), Close, "grow choice").Focus();
            Click(buttons, "Déplacer", () => { Close(); Send(command); }, "grow primary");
        }

        // La commande part seulement à l'expiration. Aucun état du moteur à restaurer.
        private void Sell(RunUnit unit)
        {
            if (unit == null || unit.Hero) { _notice.text = T("error.sell_impossible"); return; }
            HideTip();
            var overlay = Box(_page.parent, "veil");
            _page.SetEnabled(false);
            var modal = Box(overlay, "summary compact");
            string name = DataFor(unit.Id).DisplayName + Stars(unit.Stars);
            // Fenêtre compacte : portrait, nom, gain annoncé, puis le compte à rebours sur « Annuler ».
            var heading = Box(modal, "row sellHead");
            Portrait(heading, unit.Id);
            var words = Box(heading, "grow");
            Text(words, name, "title");
            if (unit.Stars > 1) StarRow(words, unit.Stars, 2);
            int value = _run.Sale(unit);
            Text(words, value == 1 ? T("ui.sell.value.one") : T("ui.sell.value", value), "gold");
            if (unit.Items.Count > 0)
                Text(modal, "Retour à la Malle · " + string.Join(", ", unit.Items.Select(x => Definition(x).Name)), "detail");
            var changes = TeamChanges(Command.Sell(0, State.Round, unit.InstanceId));
            if (changes.Count > 0)
            {
                modal.AddToClassList("teamPreview");
                ShowChanges(modal, changes);
            }
            var prompt = Text(modal, T("ui.confirm", name), "detail center");
            void Close()
            {
                overlay.RemoveFromHierarchy();
                _page.SetEnabled(true);
                FocusFirst();
            }
            var buttons = Box(modal, "row sellButtons");
            var cancel = Click(buttons, T("ui.sell.cancel"), Close, "grow choice");
            cancel.Focus();
            void Delay()
            {
                prompt.text = T("ui.sell.pending");
                float end = Time.realtimeSinceStartup + 3;
                _salePortrait = heading;
                _saleTime = Time.unscaledTime + 3;
                int shown = -1;
                void Tick()
                {
                    int left = Mathf.CeilToInt(end - Time.realtimeSinceStartup);
                    if (left > 0)
                    {
                        if (shown != left) cancel.text = T("ui.undo", name, left);
                        shown = left;
                        return;
                    }
                    Close();
                    Send(Command.Sell(0, State.Round, unit.InstanceId));
                }
                Tick();
                ScheduleGuarded(modal, Tick).Every(100);
            }
            if (unit.Stars < 2 && changes.Count == 0) Delay();
            else
            {
                Button confirm = null;
                confirm = Click(buttons, T("ui.sell.button", _run.Sale(unit)), () =>
                {
                    confirm.RemoveFromHierarchy();
                    cancel.Focus();
                    Delay();
                }, "grow primary");
            }
        }
    }
}
