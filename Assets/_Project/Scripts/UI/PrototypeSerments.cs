using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private readonly HashSet<string> _announcedOaths = new HashSet<string>();
        private Button _bookButton;

        private void BookIcon(VisualElement parent, string id)
        {
            var image = Add(parent, new Image { sprite = Frames(id)[0], scaleMode = ScaleMode.ScaleToFit }, "oathIcon");
            image.pickingMode = PickingMode.Ignore;
            image.style.width = image.style.height = parent is Button ? 36 : 46;
            image.style.flexShrink = 0;
            if (!(parent is Button)) image.style.marginRight = 10;
        }

        private void OathButton(VisualElement hud)
        {
            if (!(State.Oaths?.Length > 0)) return;
            _bookButton = Click(hud, "", OathSheet, "menuToggle oathBook", quiet: true);
            _bookButton.tooltip = "Codex des Serments";
            BookIcon(_bookButton, "grimoire");
        }

        private static string OathText(Oath oath)
        {
            if (oath.Affinity) return "Affinité du héros";
            if (oath.Goal == OathGoal.Portrait) return oath.Open ? "Serment secret accompli" : UiText.T("oath.portrait");
            if (oath.Goal == OathGoal.Queen) return oath.Open ? "Serment secret accompli" : UiText.T("oath.queen");
            if (oath.Goal == OathGoal.Peaks) return oath.Open ? "Serment secret accompli" : UiText.T("oath.peaks");
            if (oath.Goal == OathGoal.Secret) return oath.Open ? "Serment secret accompli" : "???   ·   Une promesse ou des victoires…";
            string goal = oath.Goal switch
            {
                OathGoal.Victory => "Remporter un combat",
                OathGoal.Kills => "Vaincre 4 ennemis",
                OathGoal.Actions => "Cumuler 24 actions en combat",
                OathGoal.Recruit => "Recruter Thierry",
                OathGoal.Shields => "Absorber 100 dégâts avec des boucliers",
                OathGoal.Debuffs => "Appliquer 40 affaiblissements",
                OathGoal.Eclipse => "Déclencher Éclipse (Néant + Céleste)",
                OathGoal.Held => "Vaincre 2 ennemis avec une Ultime retenue",
                OathGoal.Families => "Aligner 3 familles de 2 membres distincts",
                OathGoal.Comeback => "Renverser un combat à 1 contre 3",
                OathGoal.Endurance => "Combattre plus de 300 instants",
                OathGoal.Speed => "Gagner en moins de 40 actions",
                OathGoal.Healing => "Soigner 100 PV",
                OathGoal.Ultimates => "Lancer 12 Ultimes",
                _ => ""
            };
            return oath.Open || oath.Target == 1 ? goal : $"{goal}   ·   {oath.Progress}/{oath.Target}";
        }

        private void OathSheet()
        {
            _audio.Play(Sound.MetaPage);
            void Back() { CloseRelic(); _bookButton?.Focus(); }
            OpenModal("prepMenu oathSheet");
            _menuBack = Back;
            var panel = RelicModal;
            panel.style.width = 690;
            var heading = Box(panel, "row");
            BookIcon(heading, "grimoire");
            Text(heading, "Codex des Serments", "gold grow");
            var close = Click(heading, "Fermer", Back, "choice");
            close.style.width = 116;
            close.schedule.Execute(close.Focus);
            Text(panel, "Cette expédition   ·   Première rare libérée   +1 relance par joueur", "detail wrap");
            foreach (var oath in State.Oaths.OrderByDescending(o => _session.Run.Engine.GetCost(o.Id)))
            {
                var row = Box(panel, "row oathLine");
                row.style.borderTopWidth = 1;
                row.style.borderTopColor = new Color(.92f, .76f, .47f, .32f);
                row.style.minHeight = 55;
                BookIcon(row, oath.Id);
                var body = Box(row, "grow");
                body.style.flexGrow = 1;
                var title = Box(body, "row");
                Text(title, DataFor(oath.Id).DisplayName, "gold grow");
                Text(title, oath.Open ? "Disponible" : "Coût " + _session.Run.Engine.GetCost(oath.Id),
                    oath.Open ? "gold" : "detail");
                Text(body, OathText(oath), "detail wrap");
            }
        }

        private void AnnounceOaths()
        {
            if (!(State.Oaths?.Length > 0)) return;
            var newlyOpen = State.Oaths.Where(o => o.Open && !o.Affinity && _announcedOaths.Add(o.Id)).ToArray();
            if (newlyOpen.Length == 0) return;
            _audio.Play(Sound.BoardRankUp);
            string names = string.Join(", ", newlyOpen.Select(o => DataFor(o.Id).DisplayName));
            Announce(newlyOpen.Length > 1 ? "Serments accomplis" : "Serment accompli", "En boutique   ·   " + names);
        }
    }
}
