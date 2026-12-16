using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    // Récompense de l'élite (#045) : fenêtre à trois cartes (effet lisible), choix puis confirmation, ensuite le
    // choix du porteur parmi les unités du plateau. L'interface envoie ChooseLoot puis MoveItem.
    public sealed partial class PrototypeGameController
    {
        private VisualElement _relicOverlay;
        private int _relicPromptRound, _merchantPromptRound;
        private Action<int> _pickRelic;
        private Action _confirmRelic;

        private void OpenModal(string classes)
        {
            ClearItem();
            CloseRelic();
            HideTip();
            _relicOverlay = Box(_session.Page.parent, "veil awakeningVeil");
            _session.Page.SetEnabled(false);
            KitWindow(_relicOverlay, "awakening " + classes);
        }

        private VisualElement RelicModal => _relicOverlay?.Q(className: "awakening");

        private VisualElement _expeditionHud;

        private static (string glyph, string title, string effect, string hint) ExpeditionCard(ExpeditionRelic relic) => relic switch
        {
            ExpeditionRelic.SootFuse => ("encensoir", "Mèche de suie",
                "À la mort d’un ennemi embrasé, le feu gagne ses voisins (+2, max. 15) et rend 25 mana à sa source.",
                "Auron Flamme brûle à chaque attaque · 3 sur 2 actions"),
            ExpeditionRelic.MadPendulum => ("cadran", "Balancier fou",
                "Agir deux fois entre deux actions ennemies donne +2 ATQ (max. +20), avec un délai minimal de 5 instants.",
                "Auron gagne 30 % de Hâte sur son Ultime · 2 actions"),
            ExpeditionRelic.CollectorPurse => ("dice", "Bourse du percepteur",
                "Gagnez 1 intérêt par tranche de 8 lueurs (max. 8), mais une relance coûte 2 dès 20 lueurs.",
                "Épargne · Fusions"),
            ExpeditionRelic.CrackedVial => ("orbe", "Fiole fêlée",
                "À la mort d’un ennemi, son poison passe au plus proche et chaque dose au-delà de 10 inflige 6 dégâts.",
                "Les lances d’Auron posent 3 doses · Poison"),
            ExpeditionRelic.GromvirWhistle => ("eperon", "Sifflet de Gromvir",
                "Vos trois premières invocations tuées infligent 10 dégâts au tueur et à ses voisins et activent le don gobelin acquis.",
                "Auron · Lien d’essence · Peuple gobelin"),
            ExpeditionRelic.SplitMirror => ("sceau", "Miroir fendu",
                "Deux partenaires peuvent assister un Ultime (+75 % au total) et Bis rend 25 % de mana jusqu’à 4 fois.",
                "Auron Flamme ou Néant · Reflets"),
            ExpeditionRelic.CoffinNail => ("coffin_nail", "Clou de cercueil",
                "Tant qu’un allié a du bouclier, chaque coup direct renvoie 30 % du bouclier actuel (2 à 18) à l’attaquant.",
                "Auron commence avec +10 bouclier · Terre / Céleste / Ordre"),
            ExpeditionRelic.SurveyorCompass => ("surveyor_compass", "Compas d’arpenteur",
                "Double l’effet des cases de terrain occupées par vos unités et ajoute 1 Autel ou Pierre runique par combat.",
                "Placement tactique · Terrains · Synergies"),
            ExpeditionRelic.ClockworkFrost => ("clockwork_frost", "Givre d’horloge",
                "Chaque Étourdissement, Gel ou Ralentissement inflige 6 dégâts bruts et −10 mana. Immunité Gel réduite à 1 action.",
                "L’Ultime d’Auron ralentit ses cibles · Contrôle"),
            ExpeditionRelic.DawnBanner or ExpeditionRelic.NightBanner => ("sceau",
                T(relic == ExpeditionRelic.DawnBanner ? "ui.banner.dawn" : "ui.banner.night"), T("ui.banner.effect"), T("ui.banner.hint")),
            _ => ("revenant_bell", "Cloche des revenants",
                "Vendre une recrue (coût ≥ 2 ou ★★+) offre +1 relance gratuite (1/round). Chaque vente (max. 3) donne +1 Atq / +4 PV (×2 dès ★★) au combattant le plus à gauche.",
                "Auron à gauche · Ventes tactiques · Fusions")
        };

        private static string RelicHint(ExpeditionRelic relic, HeroTree tree)
        {
            string name = Heroes.Name(tree.Hero);
            return relic switch
            {
                ExpeditionRelic.SootFuse when tree.Hero != 0 && tree.Hero != 2 => "Recrutez des alliés qui infligent Brûlure.",
                ExpeditionRelic.SootFuse when tree.Hero == 2 => "Peikko · Feu liquide ajoute Brûlure 3 sur 2 actions.",
                ExpeditionRelic.CoffinNail when tree.Hero == 4 => "Fab · +10 bouclier au départ, renvoi sur le rang protégé.",
                ExpeditionRelic.RevenantBell when tree.Hero == 5 => "Lysanne · placez l’allié à renforcer à gauche avant de vendre.",
                ExpeditionRelic.GromvirWhistle when tree.Hero == 6 => "Yunnah · les esprits des marées explosent à leur mort.",
                ExpeditionRelic.GromvirWhistle when tree.Hero != 0 => "Invocations et Peuple gobelin",
                ExpeditionRelic.SplitMirror when tree.Hero != 0 => name + " · Combinaisons et Reflets",
                ExpeditionRelic.CrackedVial => name + " applique 3 doses de poison par attaque.",
                ExpeditionRelic.ClockworkFrost => name + " ralentit les ennemis touchés par son Ultime.",
                ExpeditionRelic.SurveyorCompass when tree.Hero == 2 => "Peikko · double l’effet de sa source.",
                _ => ExpeditionCard(relic).hint.Replace("Auron", name)
            };
        }

        private static void RelicArt(VisualElement parent, ExpeditionRelic relic, int size)
        {
            var texture = PrototypeGlyphs.RelicIcon(relic);
            if (texture != null)
            {
                var image = Add(parent, new Image { image = texture, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "relicIcon");
                image.style.width = image.style.height = size;
                return;
            }
            Glyph(parent, ExpeditionCard(relic).glyph, Math.Max(2, size / 12));
        }

        private static string RarityTag(ItemRarity rarity) => rarity switch
        {
            ItemRarity.CommonEngine => "Moteur",
            ItemRarity.RareEngine => "Rare moteur",
            ItemRarity.Relic => "Relique",
            ItemRarity.Starter => "Départ",
            _ => "Commun"
        };

        private void ShowExpedition(int seat)
        {
            OpenModal("relicModal");
            var modal = RelicModal;
            string title = State.Round == 1 ? "Offrande du Seuil" : "Grande Halte";
            Text(modal, title + (State.Players.Length == 2 ? $" · J{seat + 1}" : ""), "title center");
            Text(modal, State.Players.Length == 2 ? "Prêt du Domaine · choisissez une relique pour cette expédition."
                : "Choisissez une relique pour toute l’expédition.", "muted wrap center");
            var row = Box(modal, "row awakeningCards");
            row.style.width = Length.Percent(100);
            var choices = State.Players[seat].RelicChoices;
            for (int i = 0; i < choices.Length; i++)
            {
                int slot = i;
                var info = ExpeditionCard(choices[i]);
                var card = Click(row, "", () =>
                {
                    CloseRelic();
                    Send(new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = seat, Round = State.Round, Slot = slot });
                    if (!_session.Run.Remote || _session.Run.Link.IsHost) FocusPreparation();
                }, "awakeningCard relicCard", quiet: true);
                RelicArt(Box(card, "awakeningArt"), choices[i], 52);
                Text(card, info.title, "gold name wrap center");
                Text(card, info.effect, "wrap center");
                Text(card, RelicHint(choices[i], State.Players[seat].Tree), "muted wrap center");
            }
            modal.schedule.Execute(() => row.Q<Button>()?.Focus());
        }

        private void RefreshExpedition()
        {
            if (_expeditionHud == null) return;
            _expeditionHud.Clear();
            // Une seule pastille dans la barre du haut : plusieurs reliques la feraient chevaucher les vagues annoncées.
            var relics = Player.ExpeditionRelics;
            if (relics.Count == 0) return;
            var chip = Box(_expeditionHud, "hudChip expeditionChip");
            RelicArt(chip, relics[relics.Count - 1], _mobile ? 24 : 28);
            if (relics.Count > 1) Text(chip, "×" + relics.Count, "expeditionCount");
            Tooltip(chip, true, false, () =>
            {
                foreach (var relic in relics)
                {
                    var info = ExpeditionCard(relic);
                    Text(_tip, info.title, "gold wrap");
                    Text(_tip, info.effect, "detail wrap");
                    Text(_tip, RelicHint(relic, Player.Tree), "detail wrap");
                }
            });
        }

        private void ShowPacts(int player)
        {
            OpenModal("relicModal");
            var modal = RelicModal;
            Text(Box(modal, "row awakeningTitle"), $"Acte {_session.Run.Engine.Plan[State.Round].Act} · Pacte" +
                (State.Players.Length > 1 ? $" · J{player + 1}" : ""), "title");
            bool vote = State.Round == 8 && State.Players.Length == 2;
            Text(modal, vote ? "Vote commun · la graine départage les voix." : "Choisissez un engagement pour toute la partie.", "muted wrap center");
            var row = Box(modal, "row awakeningCards");
            row.style.width = Length.Percent(100);
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var rule = ManorRules.Card(State.Players[player].Choices[i]);
                var card = Click(row, "", () =>
                {
                    CloseRelic();
                    Send(new Command { Kind = CommandKind.ChoosePact, PlayerId = player, Round = State.Round, Slot = slot });
                    // Attendre l'écho avant de chercher le prochain pacte.
                    if (_session.Run.Remote && !_session.Run.Link.IsHost) return;
                    if (vote && Player.Pacts.Count == 2)
                    {
                        OpenModal("relicModal");
                        Text(RelicModal, "Pacte commun · " + ManorRules.Card(Player.Pacts[1]).title, "gold wrap center");
                        Click(RelicModal, "Continuer", () => { CloseRelic(); FocusPreparation(); }, "primary");
                    }
                    else FocusPreparation();
                }, "awakeningCard relicCard", quiet: true);
                if (_mobile)
                {
                    card.style.paddingLeft = card.style.paddingRight = 5;
                    card.style.flexShrink = 0;
                }
                Text(card, rule.title, "gold name wrap center");
                Text(card, rule.price, "wrap center");
                Text(card, rule.gain, "wrap center");
                Text(card, rule.example, "muted wrap center");
            }
            modal.schedule.Execute(() => row.Q<Button>()?.Focus());
        }

        private void ShowCounters(Counter[] counters, int round, bool reserved)
        {
            OpenModal("relicModal");
            var modal = RelicModal;
            Text(modal, $"Round {round} · Terrain", "title");
            for (int i = 0; i < counters.Length; i++)
                Text(modal, (i == 0 && reserved ? "Le Duc a reconnu votre formation · " : "") +
                    ManorRules.Describe(counters[i]), "gold wrap center");
            var back = Click(Box(modal, "row relicFooter"), "Retour", () =>
            {
                CloseRelic();
                if (_mapOverlay != null) _session.Page.SetEnabled(false);
            }, "primary relicConfirm");
            modal.schedule.Execute(() => back.Focus());
        }

        /// <summary>Étape 1 : trois cartes (objets ou relique d'expédition) ; un clic sélectionne, « Prendre » confirme.</summary>
        private void ShowRelicChoice()
        {
            if (Player.Loot.Count == 0 || Player.Ready) return;
            _relicPromptRound = State.Round;
            OpenModal("relicModal");
            var modal = RelicModal;
            bool halt = State.Round > 1 && _session.Run.Engine.Plan[State.Round - 1].Halt;
            bool treasure = State.Rival != null && _session.Run.Engine.Map(State)[State.Round].Doors[State.CurrentRoom] == RoomKind.Treasure;
            string heading = halt ? "Grande halte · Relique au choix"
                : Player.RelicPending ? T("ui.relic.title")
                : treasure ? "Trésor · 1 choix parmi 3" : "Butin · 1 choix parmi 3";
            Text(Box(modal, "row awakeningTitle"), heading, "title");
            Text(modal, "Choisissez une récompense parmi ces trois offres.", "muted wrap center");
            var row = Box(modal, "row awakeningCards");
            var cards = new Dictionary<int, Button>();
            int? picked = null;
            var footer = Box(modal, "row relicFooter");
            var later = Click(footer, T("ui.awakening.later"), CloseRelic, "choice later");
            var confirm = Click(footer, "Choisis un objet", () => _confirmRelic?.Invoke(), "primary relicConfirm", quiet: true);
            confirm.SetEnabled(false);
            string OfferTitle(string id) => RunEngine.TryParseRelicOffer(id, out var er)
                ? ExpeditionCard(er).title : _session.Run.Engine.ItemById(id).Name;
            _pickRelic = relic =>
            {
                picked = relic;
                foreach (var pair in cards) pair.Value.EnableInClassList("selected", pair.Key == relic);
                confirm.text = T("ui.relic.confirm", OfferTitle(Player.Loot[relic]));
                confirm.SetEnabled(true);
            };
            _confirmRelic = () =>
            {
                if (picked == null) return;
                bool isExpRelic = RunEngine.TryParseRelicOffer(Player.Loot[picked.Value], out _);
                int next = State.NextItemId;
                CloseRelic();
                Send(Command.ChooseLoot(Me, State.Round, picked.Value));
                if (isExpRelic) return;
                var item = Player.Chest.Find(x => x.InstanceId == next);
                if (item != null) ShowRelicBearer(item);
            };
            for (int i = 0; i < Player.Loot.Count; i++)
            {
                int index = i;
                string entryId = Player.Loot[i];
                var card = Click(row, "", () => _pickRelic(index), "awakeningCard relicCard");
                if (RunEngine.TryParseRelicOffer(entryId, out var expRelic))
                {
                    var info = ExpeditionCard(expRelic);
                    RelicArt(Box(card, "awakeningArt"), expRelic, 52);
                    Text(card, info.title, "gold name wrap center");
                    Text(card, RunEngine.Banner(expRelic) ? T("ui.banner.offer") : "Relique d’expédition · " + info.effect, "detail wrap");
                }
                else
                {
                    var def = _session.Run.Engine.ItemById(entryId);
                    ItemArt(Box(card, "awakeningArt"), def, 48);
                    Text(card, def.Name, "gold name");
                    Text(card, SlotName(def.Slot) + " · " + RarityTag(def.Rarity) + " · " + def.Description, "detail wrap");
                }
                cards[i] = card;
            }
            modal.schedule.Execute(() => row.Q<Button>()?.Focus());
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => later.Focus());
        }

        private bool HasMerchantOffers => Player.MerchantOffers != null && Player.MerchantOffers.Any(id => !string.IsNullOrEmpty(id));

        /// <summary>Salle Marchand (#136) : étal de 3 offres visibles à prix distincts (4 / 7 / 12 lueurs).</summary>
        private void ShowMerchant()
        {
            if (!HasMerchantOffers || Player.Ready) return;
            _merchantPromptRound = State.Round;
            OpenModal("relicModal");
            var modal = RelicModal;
            Text(Box(modal, "row awakeningTitle"), $"Marchand · {Player.Lueurs} lueurs", "title");
            Text(modal, "Achat libre parmi ces 3 offres (max. 1 relique d’expédition par acte).", "muted wrap center");
            var row = Box(modal, "row awakeningCards");
            row.style.width = Length.Percent(100);
            int act = _session.Run.Engine.Plan[State.Round].Act;
            for (int i = 0; i < Player.MerchantOffers.Length; i++)
            {
                int slot = i;
                string entryId = Player.MerchantOffers[i];
                int price = Player.MerchantPrices[i];
                bool sold = string.IsNullOrEmpty(entryId);
                ExpeditionRelic expRelic = default;
                bool isRelic = !sold && RunEngine.TryParseRelicOffer(entryId, out expRelic);
                bool blockedRelic = isRelic && (Player.MerchantRelicAct == act || RunEngine.Banner(expRelic) && State.Players.Any(p => p.BoardRelicAct == act) || State.Players.Any(p => p.ExpeditionRelics.Contains(expRelic)));
                bool chestFull = !sold && !isRelic && Player.Chest.Count >= RunEngine.ChestSize;
                bool canBuy = !sold && !blockedRelic && !chestFull && Player.Lueurs >= price;
                var card = Click(row, "", () =>
                {
                    if (!canBuy) return;
                    Send(Command.BuyMerchantSlot(Me, State.Round, slot));
                    if (HasMerchantOffers) ShowMerchant();
                    else CloseRelic();
                }, "awakeningCard relicCard", quiet: true);
                card.SetEnabled(canBuy);
                if (sold)
                {
                    Text(card, "Acheté", "muted name center");
                    continue;
                }
                if (isRelic)
                {
                    var info = ExpeditionCard(expRelic);
                    RelicArt(Box(card, "awakeningArt"), expRelic, 52);
                    Text(card, info.title, "gold name wrap center");
                    Text(card, RunEngine.Banner(expRelic) ? T("ui.banner.offer") : "Relique d’expédition · " + info.effect, "detail wrap");
                }
                else
                {
                    var def = _session.Run.Engine.ItemById(entryId);
                    ItemArt(Box(card, "awakeningArt"), def, 48);
                    Text(card, def.Name, "gold name wrap center");
                    Text(card, SlotName(def.Slot) + " · " + RarityTag(def.Rarity) + " · " + def.Description, "detail wrap");
                }
                string status = blockedRelic ? "Limite d’acte atteinte" : chestFull ? "Malle pleine" : $"Acheter · {price} lueurs";
                Text(card, status, canBuy ? "gold center merchantPrice" : "muted center merchantPrice");
            }
            var footer = Box(modal, "row relicFooter");
            var close = Click(footer, "Fermer", CloseRelic, "choice later");
            modal.schedule.Execute(() => (row.Q<Button>() ?? close).Focus());
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => CloseRelic());
        }

        private void ShowRelicBearer(ItemInstance item)
        {
            var def = Definition(item);
            OpenModal("relicModal");
            var modal = RelicModal;
            Text(modal, T("ui.relic.bearer.title", def.Name), "title");
            Text(modal, def.Description, "gold wrap center");
            var row = Box(modal, "row bearers");
            foreach (var unit in Player.Units.OrderBy(u => u.OnBench).ThenBy(u => u.Row).ThenBy(u => u.Column))
            {
                var card = Click(row, "", () => { CloseRelic(); Equip(item, unit); }, "bearer", quiet: true);
                Portrait(card, unit.Id);
                Text(card, _session.Run.Engine.DefinitionOf(unit, Me).Name, "name count");
                Text(card, (unit.OnBench ? "Banc " : RowName(unit.Row) + " ") + (unit.Column + 1), "gold");
            }
            var footer = Box(modal, "row relicFooter");
            var keep = Click(footer, "Garder dans la Malle", CloseRelic, "choice later");
            modal.schedule.Execute(() => keep.Focus());
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => CloseRelic());
        }

        private void CloseRelic()
        {
            if (_relicOverlay == null) return;
            _relicOverlay.RemoveFromHierarchy();
            _relicOverlay = null;
            _menuBack = null;
            _pickRelic = null;
            _confirmRelic = null;
            _session.Page.SetEnabled(true);
        }

        private bool RelicUnworn => Player.Inventory.Any(x => Definition(x).Rarity == ItemRarity.Relic &&
            !Player.Units.Any(u => !u.OnBench && u.Items.Contains(x)));

        private ItemDefinition Definition(ItemInstance item) => _session.Run.Engine.ItemById(item.Id);
        private static string SlotName(ItemSlot slot) => slot == ItemSlot.Weapon ? "Arme" : "Parure";
        private VisualElement _chest, _detail, _dragIcon, _preview;
        private Label _saleTarget;
        private Button _equipButton;

        private static void StockHeading(VisualElement parent, string icon, int count, int max, string hint)
        {
            var heading = Box(parent, "row stockHeading");
            heading.tooltip = hint;
            Icon(heading, icon);
            heading.Add(HudControls.Number($"{count}/{max}", "hudBody"));
        }
        private ItemInstance _held;
        private RunUnit _hoverUnit;

        private void Chest(VisualElement side)
        {
            StockHeading(side, "Shield", Player.Chest.Count, RunEngine.ChestSize, "Malle");
            if (Player.Loot.Count > 0) Click(_mobile ? _guide : _reserve, "Butin", ShowRelicChoice, "stockLoot");
            if (HasMerchantOffers) Click(_mobile ? _guide : _reserve, "Marchand", ShowMerchant, "stockLoot");
            _chest = Box(side, "chest");
            for (int i = 0; i < RunEngine.ChestSize; i++)
            {
                var item = Player.Chest.ElementAtOrDefault(i);
                var slot = Box(_chest, item == null ? "socket vacant" : "socket occupied");
                if (item != null) ItemSource(slot, item, 32, true);
            }
            _chest.RegisterCallback<ClickEvent>(_ => { if (_held != null && !Player.Chest.Contains(_held)) ReturnItem(); });
        }

        private static void ItemArt(VisualElement parent, ItemDefinition def, int size)
        {
            var frame = Box(parent, "itemFrame quality" + def.Rarity);
            frame.style.width = frame.style.height = size;
            var image = Add(frame, new Image { pickingMode = PickingMode.Ignore }, "itemImage");
            var sprite = Resources.Load<Sprite>("Items/" + def.Id);
            if (sprite != null) image.sprite = sprite;
            else image.image = Resources.Load<Texture2D>("Items/" + def.Id) ??
                PrototypeGlyphs.Get(def.Id switch { "plume" => "lame", "linceul" => "mantille", _ => def.Id });
            frame.pickingMode = PickingMode.Ignore;
        }

        private RunUnit Bearer(BoardRow row, int column) =>
            State.Players.SelectMany(p => p.Units).FirstOrDefault(u => !u.OnBench && u.Row == row && u.Column == column);

        private RunUnit Bearer(CombatUnitInfo info) => info.Side == CombatSide.Player && !info.IsSummon
            ? Bearer(info.StartRow, info.StartColumn) : null;

        private void Dots(VisualElement cell, RunUnit unit, bool interactive = false, bool projected = false)
        {
            if (unit == null || _mobile && cell.ClassListContains("turn")) return;
            ItemInstance At(ItemSlot slot)
            {
                var current = unit.Equipped(slot);
                if (!projected || _held == null || Definition(_held).Slot != slot) return current;
                if (unit == _hoverUnit) return _held;
                return current == _held ? null : current;
            }
            if (At(ItemSlot.Weapon) == null && At(ItemSlot.Adornment) == null) return;
            void Dot(ItemSlot type)
            {
                var socket = Box(cell, "socket dot" + type);
                socket.userData = type;
                var item = At(type);
                bool compact = cell.ClassListContains("turn") && cell.parent != _timeline;
                if (item != null)
                {
                    if (_mobile)
                    {
                        ItemArt(socket, Definition(item), 16);
                        socket.pickingMode = PickingMode.Ignore;
                    }
                    else ItemSource(socket, item, compact ? 14 : 18, interactive);
                }
                else
                {
                    Text(socket, type == ItemSlot.Weapon ? "A" : "P", "emptySocket").pickingMode = PickingMode.Ignore;
                    socket.pickingMode = PickingMode.Ignore;
                }
            }
            Dot(ItemSlot.Weapon);
            Dot(ItemSlot.Adornment);
        }

        private void ItemSource(VisualElement socket, ItemInstance item, int size, bool interactive)
        {
            var def = Definition(item);
            ItemArt(socket, def, size);
            Tooltip(socket, false, false, () =>
            {
                Text(_tip, def.Name + " · " + SlotName(def.Slot) + (ManorItems.IsEngine(def.Rarity) ? " · " + RarityTag(def.Rarity) : ""), "gold");
                Text(_tip, def.Description, "detail");
            });
            if (!interactive || Player.Ready) return;
            socket.focusable = true;
            socket.RegisterCallback<NavigationCancelEvent>(_ => ClearItem());
            socket.RegisterCallback<ClickEvent>(e => e.StopPropagation());
            socket.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
                if (_held == null) PickItem(item);
                else DropItem(socket.worldBound.center);
            });
            int pointer = -1;
            Vector2 start = default;
            bool placing = false;
            socket.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!e.isPrimary || e.button != 0) return;
                e.StopPropagation();
                placing = _held != null;
                if (!placing) PickItem(item);
                start = e.position;
                pointer = e.pointerId;
                socket.CapturePointer(pointer);
            });
            socket.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pointer != e.pointerId || _held == null) return;
                Vector2 pos = e.position;
                if (_dragIcon == null && (pos - start).sqrMagnitude < 64) return;
                DragItem(pos);
            });
            socket.RegisterCallback<PointerUpEvent>(e =>
            {
                if (pointer != e.pointerId) return;
                e.StopPropagation();
                pointer = -1;
                socket.ReleasePointer(e.pointerId);
                if (placing || _dragIcon != null) DropItem(e.position);
            });
            void Cancel()
            {
                if (pointer < 0) return;
                pointer = -1;
                ClearItem();
            }
            socket.RegisterCallback<PointerCancelEvent>(_ => Cancel());
            socket.RegisterCallback<PointerCaptureOutEvent>(_ => Cancel());
        }

        private string Refusal(ItemInstance item, RunUnit unit)
        {
            if (Player.Ready) return "Déjà prêt.";
            var old = unit.Equipped(Definition(item).Slot);
            if (old == item) return "Déjà équipé.";
            if (old?.Id == item.Id) return "Doublon interdit.";
            if (old != null && !Player.Chest.Contains(item) && Player.Chest.Count >= RunEngine.ChestSize)
                return "Malle pleine.";
            return null;
        }

        private void PickItem(ItemInstance item)
        {
            HideTip();
            StopAim();
            _held = item;
            if (_mobile) _rival.style.display = DisplayStyle.None;
            _shop.SetEnabled(false);
            _notice.text = "";
            _audio.Play(Sound.BoardPickup);
            foreach (var (unit, cell) in _unitCells)
                cell.AddToClassList(Refusal(item, unit) == null ? "itemValid" : "itemInvalid");
            _chest.EnableInClassList("itemValid", !Player.Chest.Contains(item) && Player.Chest.Count < RunEngine.ChestSize);
            _saleTarget.text = "Jeter · sans remboursement";
            _detail = _mobile ? Add(_session.Page, new ScrollView(), "equipBubble") : Box(_session.Page, "equipBubble");
            var def = Definition(item);
            var head = Box(_detail, "row");
            ItemArt(head, def, 28);
            Text(head, def.Name + " · " + SlotName(def.Slot), "gold grow wrap");
            Text(_detail, def.Description, "detail");
            _preview = Box(_detail, "comparison");
            Text(_preview, "Choisissez une unité du plateau ou du banc.", "detail");
            if (!Player.Chest.Contains(item)) Click(_detail, "Ranger dans la Malle", ReturnItem, "itemOption", quiet: true);
            if (State.Players.Length > 1) Click(_detail, "Donner à l’allié", () => FromChest(item, true), "itemOption", quiet: true);
            var actions = Box(_detail, "row controls");
            _equipButton = Click(actions, "Confirmer", () =>
            {
                if (_hoverUnit != null) Equip(_held, _hoverUnit);
            }, "primary grow", quiet: true);
            _equipButton.SetEnabled(false);
            Click(actions, "Annuler", () => ClearItem());
            OnSizeChanged(_detail, _ => PlaceEquipment());
            _detail.RegisterCallback<NavigationCancelEvent>(_ => ClearItem());
        }

        private void PlaceEquipment()
        {
            if (_held == null || !(_detail.layout.width > 0) || !(_detail.layout.height > 0)) return;
            if (_mobile)
            {
                SetPosition(_detail, _session.Page.layout.width - _detail.layout.width, 46);
                return;
            }
            // Suivre la hauteur du porteur, en restant au-delà des runes ennemies.
            var anchor = _unitCells.Find(x => x.unit == _hoverUnit).cell ?? _chest;
            var bounds = Rect.MinMaxRect(232, 108, _session.Page.layout.width - 4, _guide.layout.yMin - 8);
            var target = _session.Page.WorldToLocal(anchor.worldBound);
            target.xMax = bounds.xMax - _detail.layout.width - 8;
            var rect = HudControls.Place(bounds, target, _detail.layout.size);
            SetPosition(_detail, rect.x, rect.y);
        }

        private void ClearItem(bool resetForecast = true)
        {
            if (_held == null) return;
            _held = null;
            if (_mobile) _rival.style.display = DisplayStyle.Flex;
            _shop.SetEnabled(true);
            _notice.text = Player.RelicPending ? T("error.relic_pending") :
                RunEngine.PendingAwakenings(Player).Count > 0 ? T("error.awakening_pending") : "";
            _hoverUnit = null;
            _dragIcon?.RemoveFromHierarchy();
            _dragIcon = null;
            _detail.RemoveFromHierarchy();
            _chest.RemoveFromClassList("itemValid");
            foreach (var (_, cell) in _unitCells)
            {
                cell.RemoveFromClassList("itemValid");
                cell.RemoveFromClassList("itemInvalid");
                cell.RemoveFromClassList("itemOver");
            }
            _saleTarget.style.display = DisplayStyle.None;
            if (resetForecast && _forecast.panel != null) Forecast();
        }

        private void DragItem(Vector2 pos)
        {
            if (_dragIcon == null)
            {
                _saleTarget.style.display = DisplayStyle.Flex;
                _dragIcon = Box(_session.Page, "dragItem");
                _dragIcon.pickingMode = PickingMode.Ignore;
                ItemArt(_dragIcon, Definition(_held), 36);
            }
            var local = _session.Page.WorldToLocal(pos);
            SetPosition(_dragIcon, local.x + 10, local.y + 10);
            PreviewItem(_unitCells.FindLast(x => x.cell.worldBound.Contains(pos)).unit);
        }

        private void PreviewItem(RunUnit unit)
        {
            if (_held == null || _hoverUnit == unit) return;
            _hoverUnit = unit;
            PlaceEquipment();
            foreach (var entry in _unitCells) entry.cell.EnableInClassList("itemOver", entry.unit == unit);
            _preview.Clear();
            string reason = unit == null ? "Choisissez une unité." : Refusal(_held, unit);
            _equipButton.SetEnabled(reason == null);
            if (reason != null)
            {
                Text(_preview, reason, "red");
                Forecast();
                return;
            }
            Equipment(_preview, unit, _held);
            Forecast(Command.MoveItem(Me, State.Round, _held.InstanceId, unit.InstanceId));
        }

        private void DropItem(Vector2 pos)
        {
            if (_held == null) return;
            if (_shop.worldBound.Contains(pos)) { Discard(); return; }
            var target = _unitCells.FindLast(x => x.cell.worldBound.Contains(pos));
            if (target.unit != null)
            {
                foreach (var child in target.cell.Children())
                    if (child.userData is ItemSlot slot && child.worldBound.Contains(pos) && slot != Definition(_held).Slot)
                    {
                        RejectItem("Emplacement requis : " + SlotName(Definition(_held).Slot));
                        return;
                    }
                Equip(_held, target.unit);
            }
            else if (_chest.worldBound.Contains(pos)) ReturnItem();
            else ClearItem();
        }

        private void RejectItem(string message)
        {
            ClearItem();
            _notice.text = message;
            _audio.Play(Sound.ShopDenied);
        }

        private void ReturnItem()
        {
            var item = _held;
            ClearItem();
            if (!Player.Chest.Contains(item)) Send(Command.UnequipItem(Me, State.Round, item.InstanceId));
        }

        private void ConfirmItem(string question, string label, Action accept)
        {
            OpenModal("relicModal");
            var modal = RelicModal;
            Text(modal, question, "title wrap center");
            var row = Box(modal, "row relicFooter");
            var cancel = Click(row, "Annuler", CloseRelic, "choice later");
            Click(row, label, () => { CloseRelic(); accept(); }, "primary relicConfirm", quiet: true);
            modal.schedule.Execute(() => cancel.Focus());
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => CloseRelic());
        }

        private void Equip(ItemInstance item, RunUnit unit)
        {
            string reason = Refusal(item, unit);
            if (reason != null) { RejectItem(reason); return; }
            ClearItem();
            var old = unit.Equipped(Definition(item).Slot);
            void Move() => Send(Command.MoveItem(Me, State.Round, item.InstanceId, unit.InstanceId));
            if (old == null) Move();
            else ConfirmItem($"Remplacer {Definition(old).Name} par {Definition(item).Name} ?\nL’objet remplacé retourne à la Malle.", "Remplacer", Move);
        }

        private void Discard()
        {
            var item = _held;
            if (Definition(item).Rarity == ItemRarity.Starter) { RejectItem("Broche protégée."); return; }
            ClearItem();
            ConfirmItem($"Jeter {Definition(item).Name} sans remboursement ?", "Jeter", () => FromChest(item, false));
        }

        private void FromChest(ItemInstance item, bool gift)
        {
            ClearItem();
            if (gift && (State.Players[1 - Me].Ready || State.Players[1 - Me].Chest.Count >= RunEngine.ChestSize))
            {
                RejectItem(State.Players[1 - Me].Ready ? "Allié déjà prêt." : "Malle alliée pleine.");
                return;
            }
            if (!Player.Chest.Contains(item))
            {
                Send(Command.UnequipItem(Me, State.Round, item.InstanceId));
                if (!Player.Chest.Contains(item)) return;
            }
            Send(gift ? Command.GiveItem(Me, State.Round, item.InstanceId) :
                Command.DiscardItem(Me, State.Round, item.InstanceId));
        }

        private void Equipment(VisualElement parent, RunUnit unit, ItemInstance incoming = null)
        {
            int owner = Array.FindIndex(State.Players, p => p.Units.Contains(unit));
            var def = _session.Run.Engine.PreparedDefinition(State, unit, owner);
            Text(parent, incoming == null ? "Équipement" : def.Name, "gold center");
            var items = new List<ItemInstance>(unit.Items);
            foreach (var slot in new[] { ItemSlot.Weapon, ItemSlot.Adornment })
            {
                bool replacing = incoming != null && Definition(incoming).Slot == slot;
                var item = unit.Equipped(slot);
                if (replacing)
                {
                    items.Remove(item);
                    items.Add(incoming);
                }
                string label = item == null ? "Libre" : Definition(item).Name + " · " + Definition(item).Description;
                if (replacing) label = (item == null ? "Libre" : Definition(item).Name) + " → " + Definition(incoming).Name;
                if (incoming != null) continue;
                Text(parent, SlotName(slot) + " · " + label, replacing ? "gold center wrap" : "detail");
            }

            // Même ordre que RunCombat.StartBonuses, sans toucher à la liste du porteur.
            var deployed = State.Players.SelectMany(p => p.Units).Where(u => !u.OnBench);
            var tiers = RunEngine.SynergyTiers(DeployedDefinitions(), RuneMembers());
            bool hasHero = deployed.Any(u => u.Hero);
            var settings = new CombatSettings(minimumDelay: 8);
            int[] Values(List<ItemInstance> loadout)
            {
                int attack = def.Attack, hp = def.MaxHealth, armor = def.Armor, mana = def.StartingMana;
                int advance = 0, recovery = 0, offensiveMana = def.ManaPerAttack ?? settings.ManaPerBasicAttack;
                if (hasHero && loadout.Count > 0) mana += 20;
                if (def.Element == Element.Void && tiers.abyss >= 3) attack += 2;
                if (def.Race == Race.Goblin || def.Race == Race.Hobgoblin || def.Race == Race.GoblinSpirit)
                    mana += tiers.goblins >= 3 ? 20 : tiers.goblins >= 2 ? 10 : 0;
                foreach (var item in loadout)
                {
                    var effect = Definition(item).Effects;
                    attack += effect.Attack + (unit.Id == effect.SpecialBearer ? effect.ExtraAttack : 0);
                    hp += effect.Health;
                    armor += effect.Armor;
                    mana += effect.Mana;
                    advance += effect.FirstAdvance;
                    recovery += effect.Recovery;
                    offensiveMana += effect.OffensiveMana;
                    if (effect.Rule == ItemRule.GoldenScale)
                    {
                        int steps = Math.Min(8, Math.Max(0, State.Players[owner].Lueurs) / 6);
                        attack += steps;
                        hp += 3 * steps;
                    }
                }
                int delay = Math.Max(settings.MinimumDelay, settings.BasicActionCost * settings.ReferenceSpeed / def.Speed);
                return new[] { attack, hp, armor, Math.Min(mana, Math.Max(0, def.MaxMana - 10)),
                    Math.Max(settings.MinimumDelay, delay - Math.Min(advance, delay / 2)),
                    Math.Max(settings.MinimumDelay, delay - recovery), offensiveMana };
            }
            var before = Values(incoming == null ? new List<ItemInstance>() : unit.Items);
            var after = Values(items);
            var labels = new[] { "Atq", "PV", "Armure", "Mana initial", "1er tour (temps)", "Délai offensif", "Mana/offensif" };
            var stats = new List<string>();
            for (int i = 0; i < labels.Length; i++)
            {
                if (before[i] == after[i]) continue;
                bool gain = i == 4 || i == 5 ? before[i] > after[i] : before[i] < after[i];
                string color = before[i] == after[i] ? "#fff3dc" : gain ? "#90ffad" : "#ffac99";
                stats.Add($"{labels[i]} {before[i]} → <color={color}>{after[i]}</color>");
            }
            if (stats.Count > 0) Text(parent, string.Join("   ", stats), "detail");
            if (items.Any(x => Definition(x).Effects.Rule == ItemRule.ChameleonSeal))
            {
                var mate = State.Players[owner].Units.FirstOrDefault(u => !u.OnBench && u != unit && u.Column == unit.Column);
                var borrowed = mate != null ? _session.Run.Engine.PreparedDefinition(State, mate, owner).Element
                    : State.Players[owner].Units.FirstOrDefault(u => u.Hero) is RunUnit h ? _session.Run.Engine.PreparedDefinition(State, h, owner).Element : Element.None;
                if (borrowed != Element.None && borrowed != def.Element)
                    Text(parent, "Élément emprunté (Caméléon) : " + PrototypeText.ElementName(borrowed), "gold detail wrap");
            }
        }
    }
}
