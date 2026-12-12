using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Run;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    // Récompense de l'élite (#045) : fenêtre à trois cartes (effet lisible), choix puis confirmation, ensuite le
    // choix du porteur parmi les unités du plateau. L'interface envoie ChooseRelic puis EquipRelic.
    public sealed partial class PrototypeGameController
    {
        private VisualElement _relicOverlay;
        private int _relicPromptRound;
        private Action<Relic> _pickRelic;
        private Action _confirmRelic;

        private static string RelicId(Relic relic) => relic switch
        {
            Relic.ControlSeal => "sceau", Relic.AbyssalOrb => "orbe", _ => "razolnilas"
        };

        private static string RelicIcon(Relic relic) => relic switch
        {
            Relic.ControlSeal => "Mana", Relic.AbyssalOrb => "Heart", _ => "Sword"
        };

        private string RelicName(Relic relic) => _database.FindById(RelicId(relic)).DisplayName;

        /// <summary>Effet écrit à partir des données de la relique (bonus du porteur).</summary>
        private string RelicEffect(Relic relic)
        {
            var data = _database.FindById(RelicId(relic)) as RelicData;
            if (data == null) return "";
            var parts = new List<string>();
            if (data.AttackBonus > 0)
                parts.Add(T("ui.relic.attack", data.AttackBonus) + (data.SpecialBearer != null && data.ExtraAttack > 0
                    ? " " + T("ui.relic.special", data.AttackBonus + data.ExtraAttack, data.SpecialBearer.DisplayName) : ""));
            if (data.HealthBonus > 0) parts.Add(T("ui.relic.health", data.HealthBonus));
            if (data.StartingManaBonus > 0) parts.Add(T("ui.relic.mana", data.StartingManaBonus));
            return T("ui.relic.bearer_effect", string.Join(" · ", parts));
        }

        private void OpenModal(string classes)
        {
            CloseRelic();
            HideTip();
            _relicOverlay = Box(_page.parent, "veil awakeningVeil");
            _page.SetEnabled(false);
            Box(_relicOverlay, "awakening " + classes);
        }

        private VisualElement RelicModal => _relicOverlay?.Q(className: "awakening");

        /// <summary>Étape 1 : trois cartes ; un clic sélectionne, « Prendre » confirme.</summary>
        private void ShowRelicChoice()
        {
            if (!Player.RelicPending) return;
            _relicPromptRound = State.Round;
            OpenModal("relicModal");
            var modal = RelicModal;
            Text(Box(modal, "row awakeningTitle"), T("ui.relic.title"), "title");
            Text(modal, T("ui.relic.hint"), "muted wrap center");
            var row = Box(modal, "row awakeningCards");
            var cards = new Dictionary<Relic, Button>();
            Relic? picked = null;
            var footer = Box(modal, "row relicFooter");
            var later = Click(footer, T("ui.awakening.later"), CloseRelic, "choice later");
            var confirm = Click(footer, T("ui.relic.pick_first"), () => _confirmRelic?.Invoke(), "primary relicConfirm");
            confirm.SetEnabled(false);
            _pickRelic = relic =>
            {
                picked = relic;
                foreach (var pair in cards) pair.Value.EnableInClassList("selected", pair.Key == relic);
                confirm.text = T("ui.relic.confirm", RelicName(relic));
                confirm.SetEnabled(true);
            };
            _confirmRelic = () =>
            {
                if (picked == null) return;
                var relic = picked.Value;
                CloseRelic();
                Send(Command.ChooseRelic(0, State.Round, relic));
                if (Player.Relics.Contains(relic)) ShowRelicBearer();
            };
            foreach (Relic relic in Enum.GetValues(typeof(Relic)))
            {
                var current = relic;
                var card = Add(row, new Button(() => { _audio.Play(Sound.UiClick); _pickRelic(current); }),
                    "action awakeningCard relicCard");
                if (!UnityEngine.Application.isMobilePlatform) card.RegisterCallback<MouseEnterEvent>(_ => _audio.Play(Sound.UiHover));
                var art = Box(card, "awakeningArt");
                Icon(art, RelicIcon(relic));
                art.Q<Image>()?.AddToClassList("relicIcon");
                Text(card, RelicName(relic), "gold name");
                Text(card, RelicEffect(relic), "detail wrap");
                cards[relic] = card;
            }
            modal.schedule.Execute(() => row.Q<Button>()?.Focus());
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => later.Focus());
        }

        /// <summary>Étape 2 : le porteur, parmi les unités posées sur le plateau (seules elles en profitent).</summary>
        private void ShowRelicBearer()
        {
            if (Player.Relics.Count == 0) return;
            var relic = Player.Relics[0];
            OpenModal("relicModal");
            var modal = RelicModal;
            var heading = Box(modal, "row awakeningTitle");
            Icon(heading, RelicIcon(relic));
            Text(heading, T("ui.relic.bearer.title", RelicName(relic)), "title");
            Text(modal, RelicEffect(relic), "gold wrap center");
            Text(modal, T("ui.relic.bearer.hint"), "muted wrap center");
            var row = Box(modal, "row bearers");
            foreach (var unit in Player.Units.Where(u => !u.OnBench).OrderBy(u => u.Row).ThenBy(u => u.Column))
            {
                var current = unit;
                var def = _run.Engine.DefinitionOf(unit, 0);
                var card = Add(row, new Button(() =>
                {
                    _audio.Play(Sound.UiClick);
                    CloseRelic();
                    Send(Command.EquipRelic(0, State.Round, current.InstanceId));
                }), "action bearer");
                if (unit.InstanceId == Player.RelicBearerId) card.AddToClassList("selected");
                Portrait(card, unit.Id);
                Text(card, def.Name, "name count");
                if (unit.Stars > 1) StarRow(card, unit.Stars, 2);
            }
            var footer = Box(modal, "row relicFooter");
            var later = Click(footer, T("ui.relic.bearer.later"), CloseRelic, "choice later");
            modal.schedule.Execute(() => row.Q<Button>()?.Focus());
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => later.Focus());
        }

        private void CloseRelic()
        {
            if (_relicOverlay == null) return;
            _relicOverlay.RemoveFromHierarchy();
            _relicOverlay = null;
            _page.SetEnabled(true);
        }

        /// <summary>Ligne de la colonne de droite : relique à choisir, ou relique portée et bouton « Porteur ».</summary>
        private void RelicLine(VisualElement side)
        {
            if (Player.RelicPending)
            {
                var row = Box(side, "row controls");
                Click(row, T("ui.relic.open"), ShowRelicChoice, "grow pendingAwakening");
                return;
            }
            if (Player.Relics.Count == 0) return;
            var relic = Player.Relics[0];
            var bearer = Player.Units.Find(u => u.InstanceId == Player.RelicBearerId && !u.OnBench);
            // Deux lignes : relique et porteur (lisibles en entier), puis le bouton pour changer de porteur.
            var line = Box(side, "relicLine");
            var top = Box(line, "row relicTop");
            Icon(top, RelicIcon(relic));
            var name = Text(top, bearer == null ? T("ui.relic.unworn") : DataFor(bearer.Id).DisplayName, bearer == null ? "red relicBearer" : "copy relicBearer");
            Click(line, T("ui.relic.bearer.change"), ShowRelicBearer, "relicButton");
            Tooltip(name, true, false, () =>
            {
                Text(_tip, RelicName(relic), "gold");
                Text(_tip, RelicEffect(relic), "detail");
            });
        }

        private bool RelicUnworn => Player.Relics.Count > 0 &&
            !Player.Units.Any(u => u.InstanceId == Player.RelicBearerId && !u.OnBench);
    }
}
