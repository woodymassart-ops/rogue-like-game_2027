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
        private const string TutorialKey = LocalOptions.TutorialKey;
        private Lesson _lesson;
        private bool _retry;
        private static readonly string[] Lessons = { "", "tuto.01.buy", "tuto.02.place", "tuto.03.ranks",
            "tuto.04.preview", "tuto.05.ready", "tuto.06.timeline", "tuto.07.result" };

        private bool NoBudget => Current == Step.Buy &&
            !Player.Offers.Any(id => !string.IsNullOrEmpty(id) && PurchaseError(id, _session.Run.Engine.UnitPrice(State, Player, id)) == CommandError.None);

        private void Observe(bool ally)
        {
            _lesson = Preparation.Advance(_lesson, Current, ally, !ally);
            if (!ally)
            {
                _session.Selected = null;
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
            else if (_mobile)
                message = _lesson switch
                {
                    Lesson.Buy => T("tuto.touch.buy"),
                    Lesson.Place => T("tuto.touch.place"),
                    Lesson.Preview => T("tuto.touch.preview"),
                    _ => message
                };
            if (_lesson == Lesson.Place && _session.Selected?.OnBench != true) message = T("tuto.place.select");
            if (_lesson == Lesson.Timeline) message = "La barre dorée se remplit avant chaque action. Tu peux retenir une Ultime.";
            if (_lesson == Lesson.Ranks || _lesson == Lesson.Preview)
            {
                var hint = Text(copy, message, "detail");
                hint.style.fontSize = 14;
            }
            else Text(copy, "Peikko · " + message, "detail");
            Click(line, T("ui.skip"), () =>
            {
                bool preparing = _lesson < Lesson.Timeline;
                CompleteTutorial();
                line.RemoveFromHierarchy();
                if (preparing) RefreshPreparation(false);
                else if (_replay != null) { _stage.RemoveFromClassList("dim"); Banner(); }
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

        private VisualElement DragGhost(RunUnit unit, out Label line)
        {
            var ghost = Box(_session.Page, "ghost onboard");
            Portrait(ghost, unit.Id);
            line = Text(ghost, "", "roleLine");
            if (!_mobile)
            {
                float s = PresentationMath.DesktopBoardScale;
                ghost.style.scale = new Scale(new Vector3(s, s, 1));
                line.style.scale = new Scale(new Vector3(1f / s, 1f / s, 1));
                line.style.transformOrigin = new TransformOrigin(0, 0);
            }
            BeginRoleHints(unit);
            return ghost;
        }

        private Action _cancelPlacement;

        private void Drag(VisualElement cell, RunUnit unit, Action select)
        {
            int pointer = -1, revision = -1;
            Vector2 start = default;
            VisualElement target = null, ghost = null;
            Label line = null;
            void Reset()
            {
                if (_cancelPlacement == Cancel) _cancelPlacement = null;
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
            void Cancel()
            {
                int captured = pointer;
                Reset();
                if (captured >= 0 && cell.HasPointerCapture(captured)) cell.ReleasePointer(captured);
            }
            cell.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !e.isPrimary || pointer != -1) return;
                _cancelPlacement?.Invoke();
                _cancelPlacement = Cancel;
                revision = _session.Run.BoardRevision;
                pointer = e.pointerId;
                start = e.position;
                cell.CapturePointer(pointer);
                e.StopPropagation();
            });
            cell.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_longPress != null || _held != null || pointer != e.pointerId || unit == null) return;
                Vector2 pos = e.position;
                if (ghost == null)
                {
                    if ((pos - start).sqrMagnitude < 64) return;
                    HideTip();
                    _audio.Play(Sound.BoardPickup);
                    ghost = DragGhost(unit, out line);
                }
                var hovered = _destinations.FindLast(x => HitSlot(x, pos));
                var local = _session.Page.WorldToLocal(hovered != null && hovered.ClassListContains("tile")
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
                else if (dragging && destination != null && destination != cell && _session.Run.CanDrop(unit, revision))
                    ((Action<RunUnit>)destination.userData)(unit);
            });
            cell.RegisterCallback<PointerCancelEvent>(_ => Reset());
            cell.RegisterCallback<PointerCaptureOutEvent>(_ => Reset());
            cell.RegisterCallback<DetachFromPanelEvent>(_ => Reset());
        }

        // Prototype local : passer la main sans changer le propriétaire de la préparation.
        private void Relay(int owner, int index = 0, string message = null)
        {
            HideTip();
            var overlay = Box(_session.Page.parent, "veil");
            _session.Page.SetEnabled(false);
            var modal = Box(overlay, "summary compact teamPreview relayPanel");
            var player = State.Players[owner];
            var ally = State.Players[1 - owner];
            int round = State.Round;
            _cancelPlacement = Close;
            void Close()
            {
                if (_cancelPlacement != Close) return;
                _cancelPlacement = null;
                overlay.RemoveFromHierarchy();
                _session.Page.SetEnabled(true);
                FocusFirst();
            }
            void Open(int side, int selected = 0, string feedback = null)
            {
                Close();
                Relay(side, selected, feedback);
            }
            void Act(Command command, int next, string feedback)
            {
                var result = _session.Run.Send(command);
                if (result.Code == CommandError.Pending) { Close(); return; }
                if (!result.Success) { Open(owner, index, result.Error); return; }
                int fusionStars = result.Fusions.Count > 0 ? result.Fusions.Max(f => f.Stars) : 0;
                _audio.CommandSound(command.Kind, fusionStars);
                _session.Selected = null;
                RefreshPreparation(true);
                Open(_session.Run.Remote ? Me : next, 0, result.Fusions.Count > 0 ? "Fusion réussie !" : feedback);
            }

            Text(modal, owner == Me ? "Relais · ton banc" : "Relais · banc allié", "title");
            string Name(string id) => DataFor(id).DisplayName;
            var gift = ally.Units.Find(u => u.InstanceId == ally.OfferedUnitId);
            if (gift != null)
            {
                Text(modal, "On te propose " + Name(gift.Id) + Stars(gift.Stars), "gold center");
                bool fusion = gift.Stars < 3 && player.Units.Count(u =>
                    !u.Hero && u.Id == gift.Id && u.Stars == gift.Stars) >= 2;
                Text(modal, message ?? (fusion ? "Fusion à la réception" :
                    player.Units.Count(u => u.OnBench) >= RunEngine.BenchSize ?
                    "Banc plein · la recrue reste chez le donneur" : "Transfert gratuit avec son équipement"), "detail center");
                var reply = Box(modal, "row");
                void Reply(bool accept) => Act(Command.ReplyRelay(owner, round, gift.InstanceId, accept),
                    owner, accept ? "Recrue reçue" : "Offre refusée");
                Click(reply, "Refuser", () => Reply(false), "grow choice", quiet: true).Focus();
                Click(reply, "Accepter", () => Reply(true), "grow primary", quiet: true);
                return;
            }

            Text(modal, string.IsNullOrEmpty(ally.RequestedCopy) ? "L’allié ne cherche aucune copie" :
                "L’allié cherche " + Name(ally.RequestedCopy), "gold center");
            Text(modal, message ?? (player.RelayUsed ? "Relais utilisé pour ce round" :
                "Une proposition gratuite par round, même en cas de refus"), "detail center");
            var units = player.Units.Where(u => !u.Hero).OrderByDescending(u => u.OnBench)
                .ThenBy(u => u.Column).ThenBy(u => u.InstanceId).ToArray();
            if (units.Length > 0)
            {
                var unit = units[Math.Min(index, units.Length - 1)];
                var pick = Box(modal, "row");
                Click(pick, "‹", () => Open(owner, (index + units.Length - 1) % units.Length), "relayArrow");
                string place = unit.OnBench ? "Banc " + (unit.Column + 1) : "Plateau";
                Text(pick, place + " · " + Name(unit.Id) + Stars(unit.Stars), "grow detail center");
                Click(pick, "›", () => Open(owner, (index + 1) % units.Length), "relayArrow");
                var actions = Box(modal, "row");
                bool wanted = player.RequestedCopy == unit.Id;
                Click(actions, wanted ? "Retirer la demande" : "Chercher une copie",
                    () => Act(Command.RequestCopy(owner, round, wanted ? null : unit.Id), owner,
                        wanted ? "Demande retirée" : "Copie signalée à l’allié"), quiet: true);
                Click(actions, "Proposer", () => Act(Command.GiveUnit(owner, round, unit.InstanceId),
                    1 - owner, null), "grow primary", quiet: true).SetEnabled(unit.OnBench && !unit.PendingAwakening && !player.RelayUsed);
            }
            else Text(modal, "Aucune recrue disponible", "detail center");
            var footer = Box(modal, "row");
            Click(footer, "Fermer", Close, "grow choice").Focus();
            if (!_session.Run.Remote) Click(footer, "Passer la main", () => Open(1 - owner));
        }

        private void PreviewMove(Command command)
        {
            var changes = TeamChanges(command);
            if (changes.Count == 0) { Send(command); return; }
            HideTip();
            var overlay = Box(_session.Page.parent, "veil");
            _session.Page.SetEnabled(false);
            var modal = Box(overlay, "summary compact teamPreview");
            _cancelPlacement = Close;
            Text(modal, "Déplacement · équipe", "title");
            ShowChanges(modal, changes);
            void Close()
            {
                _cancelPlacement = null;
                overlay.RemoveFromHierarchy();
                _session.Page.SetEnabled(true);
                FocusFirst();
            }
            var buttons = Box(modal, "row sellButtons");
            Click(buttons, T("ui.sell.cancel"), Close, "grow choice").Focus();
            Click(buttons, "Déplacer", () => { if (_cancelPlacement != Close) return; Close(); Send(command); }, "grow primary", quiet: true);
        }

        // La commande part seulement à l'expiration. Aucun état du moteur à restaurer.
        private void Sell(RunUnit unit)
        {
            if (unit == null || unit.Hero) { _notice.text = T("error.sell_impossible"); return; }
            HideTip();
            if (!_options.Confirm)
            {
                Send(Command.Sell(Me, State.Round, unit.InstanceId));
                return;
            }
            var overlay = Box(_session.Page.parent, "veil");
            _session.Page.SetEnabled(false);
            var modal = Box(overlay, "summary compact");
            string name = DataFor(unit.Id).DisplayName + Stars(unit.Stars);
            // Fenêtre compacte : portrait, nom, gain annoncé, puis le compte à rebours sur « Annuler ».
            var heading = Box(modal, "row sellHead");
            Portrait(heading, unit.Id);
            var words = Box(heading, "grow");
            Text(words, name, "title");
            if (unit.Stars > 1) StarRow(words, unit.Stars, 2);
            int value = _session.Run.Sale(unit);
            Text(words, value == 1 ? T("ui.sell.value.one") : T("ui.sell.value", value), "gold");
            if (unit.Items.Count > 0)
                Text(modal, "Retour à la Malle · " + string.Join(", ", unit.Items.Select(x => Definition(x).Name)), "detail");
            var changes = TeamChanges(Command.Sell(Me, State.Round, unit.InstanceId));
            if (changes.Count > 0)
            {
                modal.AddToClassList("teamPreview");
                ShowChanges(modal, changes);
            }
            var prompt = Text(modal, T("ui.confirm", name), "detail center");
            _cancelPlacement = Close;
            void Close()
            {
                _cancelPlacement = null;
                overlay.RemoveFromHierarchy();
                _session.Page.SetEnabled(true);
                FocusFirst();
            }
            var buttons = Box(modal, "row sellButtons");
            var cancel = Click(buttons, T("ui.sell.cancel"), Close, "grow choice");
            cancel.Focus();
            Button confirm = null;
            // Woody (16/12) : une fois la vente validée, elle est immédiate (plus de compte à rebours de 3 s).
            confirm = Click(buttons, T("ui.sell.button", _session.Run.Sale(unit)), () =>
            {
                if (_cancelPlacement != Close) return;
                Close();
                Send(Command.Sell(Me, State.Round, unit.InstanceId));
            }, "grow primary");
        }
    }
}
