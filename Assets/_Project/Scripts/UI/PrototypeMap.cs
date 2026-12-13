using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _mapOverlay;

        private static string RoomName(RoomKind room) => room switch
        {
            RoomKind.Rest => "Repos",
            RoomKind.Merchant => "Marchand",
            RoomKind.Treasure => "Trésor",
            RoomKind.Mystery => "Mystère",
            RoomKind.Elite => "Élite",
            RoomKind.MiniBoss => "Gardien",
            RoomKind.FinalBoss => "Duc",
            RoomKind.Vigil => "Veille",
            _ => "Combat"
        };

        private void CloseMap()
        {
            _mapOverlay.RemoveFromHierarchy();
            _mapOverlay = null;
            _page.SetEnabled(true);
            FocusFirst();
        }

        private void OpenMap()
        {
            HideTip();
            _page.SetEnabled(false);
            _mapOverlay = Box(_page.parent, "veil");
            var panel = Box(_mapOverlay, "manorMap");
            var map = _run.Engine.Map(State.Seed);
            int next = State.Round + 1;
            var target = map[next];
            var columns = map.Act(target.Act).ToArray();
            int choice = State.Rival.SelectedDoor;
            bool buy = Player.BuyAtMerchant;
            string act = new[] { "Salon", "Bibliothèque", "Crypte" }[target.Act];
            var header = Box(panel, "row");
            Text(header, $"Acte {target.Act + 1} · {act}", "grow title");
            Text(header, "Voile  ", "gold");
            header.Add(HudControls.Number(State.Veil.ToString(), "gold"));
            Text(header, $"    {Player.Lueurs} lueurs", "gold");
            var graph = Box(panel, "row mapGraph");
            var detail = Text(panel, "", "center mapDetail");
            var footer = Box(panel, "row");
            Click(footer, "Retour", CloseMap, "grow");
            Click(footer, "Copier le billet", () => GUIUtility.systemCopyBuffer = State.Ticket.ToString(), "grow");
            var nodes = new VisualElement[columns.Length, 2];
            Button merchant = null;
            merchant = Click(footer, "", () => { buy = !buy; Refresh(); }, "grow");
            Click(footer, "Confirmer", () =>
            {
                CloseMap();
                if (choice != State.Rival.SelectedDoor) Send(Command.ChooseDoor(0, State.Round, choice));
                bool order = target.Doors[choice] == RoomKind.Merchant && buy;
                if (order != Player.BuyAtMerchant) Send(Command.ToggleMerchant(0, State.Round));
            }, "primary grow");

            for (int i = 0; i < columns.Length; i++)
            {
                var column = columns[i];
                var lane = Box(graph, "grow mapLane");
                Text(lane, "R" + column.Round, column == target ? "gold center" : "center");
                var stack = Box(lane, "grow mapStack");
                for (int j = 0; j < column.Doors.Count; j++)
                {
                    int index = j;
                    string name = RoomName(column.Doors[j]);
                    if (column.Doors[j] == RoomKind.Mystery) name = "?";
                    else if (_mobile)
                        name = column.Doors[j] switch
                        {
                            RoomKind.Merchant => "Étal",
                            RoomKind.MiniBoss => "Boss",
                            RoomKind.Combat => "Duel",
                            _ => name
                        };
                    VisualElement node = column == target
                        ? Click(stack, name, () => { choice = index; Refresh(); }, "mapRoom")
                        : Text(stack, name, "mapRoom center");
                    nodes[i, j] = node;
                    if (column.Round <= State.Round && State.Route[column.Round - 1] == '0' + j)
                        node.AddToClassList("visited");
                }
            }

            // Les deux issues de chaque salle rejoignent toute la colonne suivante.
            graph.generateVisualContent += context =>
            {
                var pen = context.painter2D;
                for (int i = 1; i < columns.Length; i++)
                for (int a = 0; a < columns[i - 1].Doors.Count; a++)
                for (int b = 0; b < columns[i].Doors.Count; b++)
                {
                    var from = nodes[i - 1, a];
                    var to = nodes[i, b];
                    bool lit = from.ClassListContains("visited") &&
                        (to.ClassListContains("visited") || to.ClassListContains("selectedRoom"));
                    pen.strokeColor = lit ? new Color32(255, 207, 89, 255) : new Color32(117, 97, 134, 255);
                    pen.lineWidth = lit ? 5 : 2;
                    pen.BeginPath();
                    pen.MoveTo(graph.WorldToLocal(from.worldBound.center));
                    pen.LineTo(graph.WorldToLocal(to.worldBound.center));
                    pen.Stroke();
                }
            };

            void Refresh()
            {
                for (int j = 0; j < target.Doors.Count; j++)
                    nodes[target.Local - 1, j].EnableInClassList("selectedRoom", j == choice);
                graph.MarkDirtyRepaint();
                var room = target.Doors[choice];
                var team = choice == 0 ? State.Rival.Teams.Single(t => t.Round == next) : State.Rival.OtherTeams[0];
                string plan = T(_run.Engine.Plan[next].Hand ? "door.boss" : "door.plan." + team.Plan);
                bool full = Player.Chest.Count >= RunEngine.ChestSize;
                bool trade = room == RoomKind.Merchant;
                merchant.style.display = trade ? DisplayStyle.Flex : DisplayStyle.None;
                merchant.text = buy ? "Annuler achat" : "Acheter · 2";
                merchant.SetEnabled(buy || (!full && Player.Lueurs >= RunEngine.MerchantPrice));
                string effect = room switch
                {
                    RoomKind.Rest when State.Veil < _run.Engine.Plan.VeilMax => "+2 Voile",
                    RoomKind.Rest or RoomKind.Combat when target.IsFork => "1 relance gratuite",
                    RoomKind.Merchant or RoomKind.Treasure when full => "Malle pleine",
                    RoomKind.Merchant or RoomKind.Treasure => _run.Engine.RoomItem(State.Seed, next, choice).Name +
                        (trade ? (buy ? " · achat prévu" : " · 2 lueurs") : " · offert"),
                    RoomKind.Mystery => "?",
                    _ => "Passage obligatoire"
                };
                int reward = RivalTables.DoorReward(next, choice);
                string gain = reward > 0 ? $" · victoire +{reward}" : "";
                detail.text = $"R{next} · {RoomName(room)} · {plan}{gain}\n{effect}";
            }
            Refresh();
            nodes[target.Local - 1, choice].Focus();
        }
    }
}
