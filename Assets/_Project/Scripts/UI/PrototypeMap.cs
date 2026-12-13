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
            var map = _run.Engine.Map(State);
            int next = State.Round + 1;
            var target = map[next];
            var columns = map.Act(target.Act).ToArray();
            var rival = State.Rival;
            bool duo = State.Players.Length == 2 && target.IsFork;
            int player = 0;
            var votes = (int[])rival.Votes.Clone();
            var vetoes = (bool[])rival.Vetoes.Clone();
            var buys = State.Players.Select(p => p.BuyAtMerchant).ToArray();
            int choice = votes[0];
            string act = new[] { "Salon", "Bibliothèque", "Crypte" }[target.Act];
            var header = Box(panel, "row");
            Text(header, $"Acte {target.Act + 1} · {act}", "grow title");
            Text(header, "Voile  ", "gold");
            header.Add(HudControls.Number(State.Veil.ToString(), "gold"));
            var purse = Text(header, "", "gold");
            var pressure = Box(panel, "row pressure");
            Text(pressure, "Intérêt du duc  ");
            pressure.Add(HudControls.Number(rival.Interest.ToString(), "gold"));
            Text(pressure, " / 5  ");
            for (int k = 0; k < 5; k++) Box(pressure, k < rival.Interest ? "pip lit" : "pip");
            string cause = string.Join(" · ", new[] { rival.LastCombatCauses, rival.Causes }.Where(x => !string.IsNullOrEmpty(x)));
            Text(pressure, cause.Length > 0 ? "  " + cause : "  Aucune variation", "gold");
            var controls = duo ? Box(panel, "row") : null;
            var graph = Box(panel, "row mapGraph");
            var detail = Text(panel, "", "center mapDetail");
            var nodes = new VisualElement[columns.Length, 2];
            Button merchant = null, confirm = null;
            Button switcher = null, veto = null;
            if (duo)
            {
                switcher = Click(controls, "", () =>
                {
                    player = 1 - player;
                    choice = votes[player];
                    Refresh();
                }, "grow");
                switcher.AddToClassList("voteSummary");
                veto = Click(controls, "", () => { vetoes[player] = !vetoes[player]; Refresh(); }, "grow");
            }
            var footer = Box(panel, "row");
            Click(footer, "Retour", CloseMap, "grow");
            Click(footer, "Copier le billet", () => GUIUtility.systemCopyBuffer = State.Ticket.ToString(), "grow");
            merchant = Click(footer, "", () => { buys[player] = !buys[player]; Refresh(); }, "grow");
            confirm = Click(footer, "Confirmer", () =>
            {
                CloseMap();
                for (int i = 0; i < votes.Length; i++)
                {
                    if (State.Players[i].Ready) continue;
                    if (votes[i] != rival.Votes[i] || vetoes[i] != rival.Vetoes[i])
                        Send(Command.ChooseDoor(i, State.Round, votes[i], vetoes[i]));
                    bool order = target.Doors[votes[i]] == RoomKind.Merchant && buys[i];
                    if (order != State.Players[i].BuyAtMerchant) Send(Command.ToggleMerchant(i, State.Round));
                }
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
                    if (column.Doors[j] == RoomKind.Mystery) name = _run.Engine.FollowUp(State,column.Round) == 0 ? "?" : "?!";
                    else if (_mobile)
                        name = column.Doors[j] switch
                        {
                            RoomKind.Merchant => "Étal",
                            RoomKind.MiniBoss => "Boss",
                            RoomKind.Combat => "Duel",
                            _ => name
                        };
                    VisualElement node = column == target
                        ? Click(stack, name, () => { votes[player] = choice = index; Refresh(); }, "mapRoom")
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
                var owner = State.Players[player];
                purse.text = $"    {owner.Lueurs} lueurs";
                bool buy = buys[player];
                if (duo)
                {
                    int winner = rival.WinningPlayer(votes, vetoes);
                    string Vote(int i) => (votes[i] == 0 ? "haut" : "bas") + (vetoes[i] ? " (veto)" : "");
                    string status = winner < 0 ? "accord" : "désaccord";
                    string turn = player == 0 ? "À toi" : "À ton allié";
                    switcher.text = _mobile
                        ? $"Toi : {Vote(0)} · Allié : {Vote(1)}\n{status} · {turn} · changer de joueur"
                        : $"Toi : porte du {Vote(0)} · Allié : porte du {Vote(1)} — {status}\n{turn} · changer de joueur";
                    confirm.text = winner < 0 ? "Confirmer" : votes[winner] == 0 ? "Porte du haut" : "Porte du bas";
                    veto.text = !rival.CanVeto(player) ? "Veto déjà utilisé" :
                        vetoes[player] ? "Retirer mon veto" : (_mobile ? "Utiliser mon veto\n(1 par acte)" : "Utiliser mon veto (1 par acte)");
                    veto.SetEnabled(!owner.Ready && rival.CanVeto(player));
                    for (int j = 0; j < 2; j++) nodes[target.Local - 1, j].SetEnabled(!owner.Ready);
                }
                bool full = owner.Chest.Count >= RunEngine.ChestSize;
                bool trade = room == RoomKind.Merchant;
                merchant.style.display = trade ? DisplayStyle.Flex : DisplayStyle.None;
                merchant.text = buy ? "Annuler achat" : "Acheter · 2";
                merchant.SetEnabled(!owner.Ready && (buy || (!full && owner.Lueurs >= RunEngine.MerchantPrice)));
                string effect = room switch
                {
                    RoomKind.Rest when State.Veil < _run.Engine.Plan.VeilMax => "+2 Voile",
                    RoomKind.Rest or RoomKind.Combat when target.IsFork => "1 relance gratuite",
                    RoomKind.Merchant or RoomKind.Treasure when full => "Malle pleine",
                    RoomKind.Merchant or RoomKind.Treasure => _run.Engine.RoomItem(State.Seed, next, choice).Name +
                        (trade ? (buy ? " · achat prévu" : " · 2 lueurs") : " · offert"),
                    RoomKind.Mystery => _run.Engine.FollowUp(State,next) switch
                    {
                        9 => "?! Le duc attend ton coup",
                        17 => "?! Bertrande t’attend",
                        18 => "?! Pinchon t’attend",
                        _ => "Gain inconnu · tu pourras partir"
                    },
                    _ => "Passage obligatoire"
                };
                string gain = map.Audacious(next, choice, rival.Level)
                    ? " · +1 cran · +2 si gagné" : " · sans surcoût";
                detail.text = $"R{next} · {RoomName(room)} · {plan}{gain}\n{effect}";
            }
            Refresh();
            nodes[target.Local - 1, choice].Focus();
        }
    }
}
