using System;
using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public enum Visit { Preparation, Mystery, Rest, Treasure, Merchant, Offering, Vigil }

    public static class VisitFlow
    {
        public static bool ReturnToMap(RunState state, int seat, bool online, bool fork, bool lootPrompt)
        {
            if (!fork || state.Events.Pending != 0 || lootPrompt) return false;
            return !state.Players.Where((_, i) => !online || i == seat)
                .Any(p => p.RelicChoices.Length > 0 || p.Choices.Length > 0 && p.PactVote == 0);
        }

        // La porte est résolue à la fin du combat précédent. Aucun nouveau tirage à la reprise.
        public static Visit Next(RunState state, RoomKind room, int seat, bool arrived)
        {
            if (state.Events.Pending != 0) return Visit.Mystery;
            var p = state.Players[seat];
            if (p.RelicChoices.Length > 0) return Visit.Offering;
            if (p.Ready) return Visit.Preparation;
            return room switch
            {
                RoomKind.Rest => Visit.Rest,
                RoomKind.Vigil => Visit.Vigil,
                RoomKind.Mystery when p.FreeRoll && !state.Events.Choices.Any(c => c.Round == state.Round) => Visit.Mystery,
                RoomKind.Treasure when p.Loot.Count > 0 || arrived && state.RelicPool == 0 => Visit.Treasure,
                RoomKind.Merchant when p.MerchantOffers?.Any(id => !string.IsNullOrEmpty(id)) == true ||
                    arrived && state.RelicPool == 0 => Visit.Merchant,
                _ => Visit.Preparation
            };
        }
    }

    public sealed partial class PrototypeGameController
    {
        private bool _mapBeforePreparation;
        private Action<bool> _visitReply;
        private Action _refreshVisit;

        private void ContinueVisit()
        {
            if (!_shooting && _mapPromptRound != State.Round && VisitFlow.ReturnToMap(State, Me,
                _session.Run.Remote, MapChoicePending, Player.Loot.Count > 0 && _relicPromptRound != State.Round))
            {
                ClearPage();
                _mapBeforePreparation = true;
                _mapPromptRound = State.Round;
                OpenMap();
                return;
            }
            PrepareAt(CurrentScene);
        }

        private ScrollView VisitPage(RoomKind kind, string title, string story, int choices = 0)
        {
            ClearPage();
            _decor.style.display = DisplayStyle.None;
            var page = Box(_session.Page, "encounter");
            var art = ManorPlan.Scene(kind) ?? ManorPlan.Scene(RoomKind.Mystery) ?? Resources.Load<Texture2D>("Manor/PlanPaper");
            // Le lieu remplit l'écran, assombri ; le récit tient dans un panneau centré (Woody, 16/12 : « une vraie scène »).
            page.style.backgroundImage = art;
            Box(page, "encounterVeil").pickingMode = PickingMode.Ignore;
            bool split = choices >= 3 && !_mobile && Screen.width > Screen.height;
            // Paysage à 3 choix ou plus : image à gauche, choix à droite, dans une rangée à part pour ne pas étirer les autres boutons de la page.
            VisualElement host = page;
            if (split)
            {
                page.AddToClassList("splitVisit");
                host = Box(page, "splitRow grow");
                Box(host, "roomScene").style.backgroundImage = art;
            }
            var list = Add(host, new ScrollView(), "grow eventList");
            if (!split) Box(list, "roomScene").style.backgroundImage = art;
            Text(list, title, "title wrap center");
            if (story.Length > 0) Text(list, story, "detail center");
            return list;
        }

        private static void VisitLine(VisualElement parent, string icon, string label)
        {
            var row = Box(parent, "row visitLine");
            Add(row, new Image { image = Resources.Load<Texture2D>("Manor/" + icon),
                scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "visitIcon");
            Text(row, label, "grow wrap");
        }

        private bool StartVisit(bool arrived)
        {
            if (State.Events.Pending != 0) { OpenMystery(); return true; }
            if (_shooting) return false; // Les fixtures de plateau fixent parfois un trajet fictif.
            var room = State.Rival == null ? RoomKind.Combat :
                _session.Run.Engine.Map(State)[State.Round].Doors[State.CurrentRoom];
            int seat = _session.Run.Remote ? Me : Array.FindIndex(State.Players, p => p.RelicChoices.Length > 0);
            if (seat < 0) seat = Me;
            var visit = VisitFlow.Next(State, room, seat, arrived);
            if (visit == Visit.Preparation) return false;
            ShowVisit(visit, seat);
            return true;
        }

        private void ShowVisit(Visit visit, int seat, string receipt = "", bool handover = true)
        {
            var p = State.Players[seat];
            bool trade = visit == Visit.Merchant, gift = visit == Visit.Offering;
            var (kind, title, story) = visit switch
            {
                Visit.Rest => (RoomKind.Rest, "Repos", "Le feu tient encore. Les ombres reculent derrière la porte."),
                Visit.Vigil => (RoomKind.Rest, "La Veille", "Au-delà de cette porte, le duc vous attend."),
                Visit.Mystery => (RoomKind.Mystery, "Mystère", "Le couloir est désert. Vous avez le temps de changer vos plans."),
                Visit.Merchant => (RoomKind.Merchant, "Marchand", "Le colporteur déplie son étal. Une seule relique par acte."),
                Visit.Offering => (RoomKind.Treasure, State.Round == 1 ? "Offrande du Seuil" : "Grande Halte",
                    "Le Domaine vous prête une relique pour cette expédition."),
                _ => (RoomKind.Treasure, "Trésor", "La serrure cède. Vous pouvez emporter un seul trésor.")
            };
            if (visit == Visit.Treasure && p.QueuedLoot.Count > 0)
                story = "Avant d’ouvrir le coffre, choisissez le butin du combat précédent.";
            if (receipt != "" && !trade && p.Loot.Count == 0)
                story = gift ? "La relique vous accompagnera pendant l’expédition." : "Le coffre se referme derrière vous.";
            if (State.Players.Length == 2) title += $" · J{seat + 1}";
            int count = gift ? p.RelicChoices.Length : trade ? p.MerchantOffers?.Length ?? 0 :
                visit == Visit.Treasure ? p.Loot.Count : 0;
            int choices = trade ? p.MerchantOffers?.Count(id => !string.IsNullOrEmpty(id)) ?? 0 : count;
            var list = VisitPage(kind, title, story, choices);
            if (trade) _merchantPromptRound = State.Round;
            if (visit == Visit.Treasure) _relicPromptRound = State.Round;
            if (receipt.Length > 0) VisitLine(list, trade ? "Light" : "PlanTreasure", receipt);
            bool more = visit switch
            {
                Visit.Merchant => p.MerchantOffers?.Any(id => !string.IsNullOrEmpty(id)) == true,
                Visit.Offering => p.RelicChoices.Length > 0,
                Visit.Treasure => p.Loot.Count > 0,
                _ => false
            };
            Button selected = null, confirm = null;
            Action take = null;
            if (visit is Visit.Rest or Visit.Mystery or Visit.Vigil)
                VisitLine(list, "Veil", (visit == Visit.Rest && !p.FreeRoll ? "Voile restauré · " : "Voile · ") +
                    State.Veil + (p.FreeRoll ? "   ·   +1 relance gratuite" : ""));
            else if (trade) VisitLine(list, "Light", $"{p.Lueurs} lueurs");
            if (State.RelicPool == 0 && !more && receipt == "" && (trade || visit == Visit.Treasure))
            {
                var item = _session.Run.Engine.RoomItem(State.Seed, State.Round, State.CurrentRoom);
                VisitLine(list, "PlanTreasure", item.Name + (trade ? " · Achat décidé sur la carte" : " · Vérifiez votre malle"));
            }
            if (more)
            {
                _refreshVisit = () => ShowVisit(visit, seat, receipt, handover);
                for (int i = 0; i < count; i++) Offer(i);
                if (visit == Visit.Treasure)
                {
                    confirm = Click(list, "Choisissez un trésor", () => take?.Invoke(), "primary eventChoice", quiet: true);
                    confirm.SetEnabled(false);
                }
            }
            if (!gift || !more)
            {
                Click(list, more && !trade ? "Plus tard" : "Continuer", () =>
                {
                    if (handover && !_session.Run.Remote && seat + 1 < State.Players.Length &&
                        (trade || visit == Visit.Treasure || gift && State.Players[seat + 1].RelicChoices.Length > 0))
                        ShowVisit(visit, seat + 1);
                    else ContinueVisit();
                }, "primary eventChoice");
            }
            FocusFirst();

            void Offer(int slot)
            {
                string id = gift ? RunEngine.RelicOfferId(p.RelicChoices[slot]) :
                    trade ? p.MerchantOffers[slot] : p.Loot[slot];
                if (string.IsNullOrEmpty(id)) return;
                int price = trade ? p.MerchantPrices[slot] : 0;
                int act = _session.Run.Engine.Plan[State.Round].Act;
                bool relic = RunEngine.TryParseRelicOffer(id, out var key);
                var item = relic ? null : _session.Run.Engine.ItemById(id);
                var info = relic ? ExpeditionCard(key) : default;
                string name = relic ? info.title : item.Name;
                string reason = gift ? null :
                    relic && State.Players.Any(x => x.ExpeditionRelics.Contains(key)) ? "Relique déjà obtenue" :
                    relic && RunEngine.Banner(key) && State.Players.Any(x => x.BoardRelicAct == act) ? "Bannière déjà choisie" :
                    relic && trade && p.MerchantRelicAct == act ? "Limite d’acte atteinte" :
                    !relic && p.Chest.Count >= RunEngine.ChestSize ? "Malle pleine" :
                    p.Lueurs < price ? "Lueurs insuffisantes" : null;
                Button card = null;
                card = Click(list, "", () =>
                {
                    if (visit != Visit.Treasure) { Choose(); return; }
                    selected?.RemoveFromClassList("selected");
                    selected = card;
                    selected.AddToClassList("selected");
                    take = Choose;
                    confirm.text = "Prendre · " + name;
                    confirm.SetEnabled(true);
                    list.ScrollTo(confirm);
                }, "eventChoice relicCard row", quiet: true);
                if (relic) RelicArt(card, key, 44);
                else ItemArt(card, item, 44);
                var copy = Box(card, "grow");
                Text(copy, name + (trade ? $" · −{price} lueurs" : "") +
                    (reason == null ? "" : " · " + reason), "gold wrap merchantPrice");
                Text(copy, relic ? info.effect : SlotName(item.Slot) + " · " + item.Description, "detail wrap");
                if (gift) Text(copy, RelicHint(key, p.Tree), "muted wrap");
                card.SetEnabled(reason == null);

                void Choose()
                {
                    var command = gift ? new Command { Kind = CommandKind.ChooseExpeditionRelic,
                        PlayerId = seat, Round = State.Round, Slot = slot } :
                        trade ? Command.BuyMerchantSlot(seat, State.Round, slot) : Command.ChooseLoot(seat, State.Round, slot);
                    var result = _session.Run.Send(command);
                    if (result.Code == CommandError.Pending)
                    {
                        _session.Page.SetEnabled(false);
                        _visitReply = Finish;
                    }
                    else Finish(result.Success);

                    void Finish(bool ok)
                    {
                        _session.Page.SetEnabled(true);
                        if (ok) _audio.CommandSound(command.Kind);
                        else _audio.Play(Sound.ShopDenied);
                        string gain = "+ " + name + (trade ? $" · −{price} lueurs" : "");
                        ShowVisit(visit, seat, ok ? (receipt == "" ? gain : receipt + "\n" + gain) : receipt, handover);
                    }
                }
            }
        }
    }
}
