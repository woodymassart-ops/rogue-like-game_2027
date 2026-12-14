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
        private System.Action<float> _positionMapPawn;
        private bool _mapMoving;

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
            if (_mapMoving) return;
            _positionMapPawn = null;
            _mapOverlay.RemoveFromHierarchy();
            _mapOverlay = null;
            _page.SetEnabled(true);
            FocusFirst();
        }

        private int _mapPromptRound;

        private bool MapChoicePending => State.Rival != null && State.Round < _run.Engine.FinalRound &&
            _run.Engine.Map(State)[State.Round + 1].IsFork;

        private void OpenMap()
        {
            if (_mapOverlay != null) return;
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
            graph.style.backgroundImage = Resources.Load<Texture2D>("Manor/PlanPaper");
            int step = target.Local - 1;
            int scale = _mobile ? 1 : 2;
            var markers = new VisualElement[2, 2];
            var info = Box(panel, "row");
            var detail = Text(info, "", "center mapDetail grow");
            var alert = Click(info, "", () => ShowCounters(RunEngine.PreviewCounters(State, choice), next,
                RunEngine.ReservedFor(State, choice)), "counterAlert");
            alert.style.height = 44;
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
            VisualElement pawn = null;
            var footer = Box(panel, "row");
            Click(footer, "Retour", CloseMap, "grow");
            Click(footer, "Copier le billet", () => GUIUtility.systemCopyBuffer = State.Ticket.ToString(), "grow");
            merchant = Click(footer, "", () => { buys[player] = !buys[player]; Refresh(); }, "grow");
            confirm = Click(footer, "Confirmer", () =>
            {
                if (!_mapMoving) StartCoroutine(Travel());
            }, "primary grow");

            System.Collections.IEnumerator Travel()
            {
                _mapMoving = true;
                panel.SetEnabled(false);
                choice = votes[Mathf.Max(0, rival.WinningPlayer(votes, vetoes))];
                Refresh();
                // Le pion marche le long du couloir : petits bonds, empreintes dorées, puis arrivée marquée.
                const float walk = 1.25f;
                float nextStep = 0;
                for (float t = 0; t < walk; t += Time.unscaledDeltaTime)
                {
                    float f = Mathf.SmoothStep(0, 1, t / walk);
                    _positionMapPawn(f);
                    pawn.style.translate = new Translate(0, -Mathf.Abs(Mathf.Sin(t * Mathf.PI * 5)) * 5 * scale);
                    if (t >= nextStep)
                    {
                        nextStep += 0.11f;
                        var print = Box(graph, "mapStep");
                        print.pickingMode = PickingMode.Ignore;
                        print.style.left = pawn.resolvedStyle.left + 14 * scale;
                        print.style.top = pawn.resolvedStyle.top + 28 * scale;
                        pawn.BringToFront();
                    }
                    yield return null;
                }
                _positionMapPawn(1);
                pawn.style.translate = new Translate(0, 0);
                var room = nodes[step, choice];
                var arrival = Text(panel, "→ " + RoomName(target.Doors[choice]), "mapArrival center");
                arrival.pickingMode = PickingMode.Ignore;
                for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime)
                {
                    float pulse = 1 + 0.18f * Mathf.Sin(Mathf.Clamp01(t / 0.35f) * Mathf.PI);
                    room.style.scale = new Scale(new Vector3(pulse, pulse, 1));
                    arrival.style.opacity = Mathf.Clamp01(t / 0.25f);
                    yield return null;
                }
                room.style.scale = new Scale(Vector3.one);
                yield return new WaitForSecondsRealtime(0.35f);
                _mapMoving = false;
                CloseMap();
                for (int i = 0; i < votes.Length; i++)
                {
                    if (State.Players[i].Ready) continue;
                    if (votes[i] != rival.Votes[i] || vetoes[i] != rival.Vetoes[i])
                        Send(Command.ChooseDoor(i, State.Round, votes[i], vetoes[i]));
                    bool order = target.Doors[votes[i]] == RoomKind.Merchant && buys[i];
                    if (order != State.Players[i].BuyAtMerchant) Send(Command.ToggleMerchant(i, State.Round));
                }
            }

            for (int i = 0; i < columns.Length; i++)
            {
                var column = columns[i];
                var lane = Box(graph, "grow mapLane");
                Text(lane, (_mobile ? "R" : "Round ") + column.Round,
                    column == target ? "mapRound center gold" : "mapRound center");
                var stack = Box(lane, "grow mapStack");
                for (int j = 0; j < column.Doors.Count; j++)
                {
                    int index = j;
                    string name = RoomName(column.Doors[j]);
                    if (column.Doors[j] == RoomKind.Mystery) name = _run.Engine.FollowUp(State,column.Round) == 0 ? "?" : "?!";
                    var node = column == target
                        ? Click(stack, "", () => { votes[player] = choice = index; Refresh(); }, "mapRoom")
                        : Box(stack, "mapRoom");
                    nodes[i, j] = node;
                    var threats = column == target ? RunEngine.PreviewCounters(State, j) : System.Array.Empty<Counter>();
                    node.tooltip = name + string.Concat(threats.Select(c => "\n" + ManorRules.Describe(c)));
                    if (threats.Length > 0) name += " !";
                    var art = Box(node, "mapArt");
                    art.pickingMode = PickingMode.Ignore;
                    art.style.backgroundImage = Resources.Load<Texture2D>("Manor/Plan" + column.Doors[j]);
                    if (!_mobile) Text(node, name, "mapCaption center").pickingMode = PickingMode.Ignore;
                    if (i < step && State.Route[column.Round - 1] == '0' + j)
                        node.AddToClassList("visited");
                    else if (i != step) node.style.opacity = i < step ? 0.44f : 0.78f;
                    if (duo && i == step)
                        for (int p = 0; p < 2; p++)
                        {
                            var mark = Box(node, p == 0 ? "doorVote firstVote" : "doorVote secondVote");
                            mark.pickingMode = PickingMode.Ignore;
                            markers[j, p] = mark;
                        }
                }
            }

            pawn = Box(graph, "mapPawn");
            pawn.pickingMode = PickingMode.Ignore;
            pawn.style.backgroundImage = Resources.Load<Texture2D>("Manor/PlanPawn");
            Vector2 Center(VisualElement room) => graph.WorldToLocal(room.worldBound.center);
            float progress = 0;
            _positionMapPawn = fraction =>
            {
                progress = fraction;
                var end = Center(nodes[step, choice]);
                var start = step == 0 ? new Vector2(16 * scale, end.y)
                    : Center(nodes[step - 1, State.Route[next - 2] - '0']);
                // Même coude à mi-distance que le tracé à l’encre.
                float half = (end.x - start.x) / 2;
                float rise = Mathf.Abs(end.y - start.y);
                float distance = fraction * (2 * half + rise);
                float x = start.x + Mathf.Min(half, distance) + Mathf.Max(0, distance - half - rise);
                float y = Mathf.MoveTowards(start.y, end.y, Mathf.Clamp(distance - half, 0, rise));
                pawn.style.left = Mathf.Round(x) - 16 * scale;
                pawn.style.top = Mathf.Round(y) - 16 * scale;
            };
            graph.RegisterCallback<GeometryChangedEvent>(_ => _positionMapPawn?.Invoke(progress));

            graph.generateVisualContent += context =>
            {
                var pen = context.painter2D;
                // Tracer l’or en dernier pour conserver les tronçons partagés.
                for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < columns.Length; i++)
                for (int a = 0; a < columns[i - 1].Doors.Count; a++)
                for (int b = 0; b < columns[i].Doors.Count; b++)
                {
                    var from = nodes[i - 1, a];
                    var to = nodes[i, b];
                    bool lit = from.ClassListContains("visited") &&
                        (to.ClassListContains("visited") || to.ClassListContains("selectedRoom"));
                    if (pass == 2 && !lit) continue;
                    var start = Center(from);
                    var end = Center(to);
                    float mid = Mathf.Round((start.x + end.x) / 2);
                    pen.strokeColor = pass == 0 ? new Color32(38, 23, 46, 255) :
                        pass == 1 ? new Color32(104, 79, 99, 255) : new Color32(255, 207, 89, 255);
                    pen.lineWidth = scale * (pass == 0 ? 9 : 5);
                    pen.BeginPath();
                    pen.MoveTo(start);
                    if (start.y != end.y)
                    {
                        pen.LineTo(new Vector2(mid, start.y));
                        pen.LineTo(new Vector2(mid, end.y));
                    }
                    pen.LineTo(end);
                    pen.Stroke();
                }
            };

            void Refresh()
            {
                for (int j = 0; j < target.Doors.Count; j++)
                    nodes[target.Local - 1, j].EnableInClassList("selectedRoom", j == choice);
                if (duo)
                    for (int j = 0; j < 2; j++)
                    for (int p = 0; p < 2; p++)
                        markers[j, p].style.display = votes[p] == j ? DisplayStyle.Flex : DisplayStyle.None;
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
                var counters = RunEngine.PreviewCounters(State, choice);
                alert.style.display = counters.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                alert.text = counters.Length == 1 ? ManorRules.Describe(counters[0]).Split('·')[0] : $"{counters.Length} contres";
                alert.tooltip = string.Join("\n", counters.Select(ManorRules.Describe));
                detail.text = $"R{next} · {RoomName(room)} · {plan}{gain}\n{effect}";
            }
            Refresh();
            nodes[target.Local - 1, choice].Focus();
        }
    }
}
