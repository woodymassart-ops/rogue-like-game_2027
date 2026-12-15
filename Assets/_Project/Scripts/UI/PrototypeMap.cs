using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    public static class ManorPlan
    {
        public static bool Revealed(MapColumn column, int index, int round, string route,
            System.Collections.Generic.IReadOnlyList<int> exits) =>
            column.Doors[index] is RoomKind.MiniBoss or RoomKind.FinalBoss ||
            (column.Round <= round && route[column.Round - 1] == '0' + index) ||
            (column.Round == round + 1 && exits.Contains(index));

        // Pourcentage du plan, flux visuel indépendant de la simulation.
        public static int CenterPercent(ulong seed, MapColumn column, int index)
        {
            var rng = new Gameplay.Random.Pcg32(seed, (ulong)(0x504C414E + column.Round * 4 + index));
            return 52 + (2 * index + 1 - column.Doors.Count) * 11 + rng.NextInt(7) - 3;
        }

        public static Texture2D Scene(RoomKind kind) =>
            kind is RoomKind.Mystery or RoomKind.Rest or RoomKind.Merchant or RoomKind.Treasure
                ? Resources.Load<Texture2D>("Manor/Scene" + kind) : null;
    }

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
            HideTip();
            _positionMapPawn = null;
            _mapOverlay.RemoveFromHierarchy();
            _mapOverlay = null;
            _session.Page.SetEnabled(true);
            FocusFirst();
        }

        private int _mapPromptRound;

        private bool MapChoicePending => State.Rival != null && State.Round < _session.Run.Engine.FinalRound &&
            _session.Run.Engine.Map(State)[State.Round + 1].IsFork;

        private void OpenMap() => MapScreen.Show(this);

        private static class MapScreen
        {
            public static void Show(PrototypeGameController ui)
            {
                if (ui._mapOverlay != null || ui.State.Events.Pending != 0) return;
                ui._audio.Play(Sound.MetaPage, forcedTake: 0);
                ui.HideTip();
                ui._session.Page.SetEnabled(false);
                ui._mapOverlay = Box(ui._session.Page.parent, "veil");
                var panel = Box(ui._mapOverlay, "manorMap routePanel");
                ui._tip.BringToFront();
                var map = ui._session.Run.Engine.Map(ui.State);
                int next = ui.State.Round + 1;
                var target = map[next];
                var columns = map.Act(target.Act).ToArray();
                var rival = ui.State.Rival;
                var exits = map[next - 1].Exits(ui.State.CurrentRoom);
                bool duo = ui.State.Players.Length == 2 &&
                    (exits.Count > 1 || target.Doors[exits[0]] == RoomKind.Merchant);
                bool online = ui._peer != null;
                bool agreement = online && exits.Count > 1;
                bool waiting = false;
                int confirmations = rival.DoorConfirmations;
                int player = online ? ui.Me : 0;
                var votes = (int[])rival.Votes.Clone();
                var vetoes = (bool[])rival.Vetoes.Clone();
                var buys = ui.State.Players.Select(p => p.BuyAtMerchant).ToArray();
                int choice = votes[player];
                string act = new[] { "Salon", "Bibliothèque", "Crypte" }[target.Act];
                var header = Box(panel, "row");
                Text(header, $"Plan du manoir · Acte {target.Act + 1} · {act}", "grow title");
                Text(header, "Voile  ", "gold");
                header.Add(HudControls.Number(ui.State.Veil.ToString(), "gold"));
                var purse = Text(header, "", "gold");
                var pressure = Box(panel, "row pressure");
                Text(pressure, "Intérêt du duc  ");
                pressure.Add(HudControls.Number(rival.Interest.ToString(), "gold"));
                Text(pressure, " / 5  ");
                for (int k = 0; k < 5; k++) Box(pressure, k < rival.Interest ? "pip lit" : "pip");
                string cause = string.Join(" · ", new[] { rival.LastCombatCauses, rival.Causes }.Where(x => !string.IsNullOrEmpty(x)));
                Text(pressure, cause.Length > 0 ? "  " + cause : "  Aucune variation", "gold");
                var floor = Box(panel, "planFloor grow");
                var scroll = Add(floor, new ScrollView(ScrollViewMode.Vertical), "grow routeScroll");
                var preview = Box(floor, "planPreview");
                var caption = Text(preview, "", "center gold");
                var scene = Box(preview, "roomScene");
                Text(preview, "Choisis une porte éclairée.\nLe couloir doré indique ton trajet.", "center planSummary");
                var controls = duo ? Box(panel, "row") : null;
                var graph = Box(scroll, "mapGraph");
                scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(e =>
                    graph.style.height = Mathf.Max(columns.Length * 68, e.newRect.height));
                graph.style.backgroundImage = Resources.Load<Texture2D>("Manor/PlanPaper");
                int step = target.Local - 1;
                var markers = new VisualElement[target.Doors.Count, 2];
                var info = Box(panel, "row");
                var detail = Text(info, "", "center mapDetail grow");
                var alert = ui.Click(info, "", () => ui.ShowCounters(RunEngine.PreviewCounters(ui.State, choice), next,
                    RunEngine.ReservedFor(ui.State, choice)), "counterAlert");
                alert.style.height = 44;
                var nodes = new VisualElement[columns.Length, 4];
                Button merchant = null, confirm = null;
                Button switcher = null, veto = null;
                if (duo)
                {
                    switcher = ui.Click(controls, "", () =>
                    {
                        if (online) return;
                        player = 1 - player;
                        choice = votes[player];
                        Refresh();
                    }, "grow");
                    switcher.AddToClassList("voteSummary");
                    switcher.SetEnabled(!online);
                    veto = ui.Click(controls, "", () => { vetoes[player] = !vetoes[player]; Refresh(); }, "grow");
                }
                VisualElement pawn = null;
                var footer = Box(panel, "row");
                ui.Click(footer, "Retour", ui.CloseMap, "grow");
                ui.Click(footer, "Copier le billet", () => GUIUtility.systemCopyBuffer = ui.State.Ticket.ToString(), "grow");
                merchant = ui.Click(footer, "", () => { buys[player] = !buys[player]; Refresh(); }, "grow");
                confirm = ui.Click(footer, "Confirmer", () =>
                {
                    if (ui._mapMoving) return;
                    if (agreement)
                    {
                        waiting = true;
                        ui.Send(Command.ChooseDoor(player, ui.State.Round, choice));
                        Refresh();
                        return;
                    }
                    ui.StartCoroutine(Travel());
                }, "primary grow", quiet: true);

                System.Collections.IEnumerator Travel()
                {
                    ui._mapMoving = true;
                    panel.SetEnabled(false);
                    if (!agreement) choice = votes[Mathf.Max(0, rival.WinningPlayer(votes, vetoes))];
                    Refresh();
                    // Le pion marche le long du couloir : petits bonds, empreintes dorées, puis arrivée marquée.
                    const float walk = 1.25f;
                    float nextStep = 0;
                    for (float t = 0; t < walk; t += Time.unscaledDeltaTime)
                    {
                        float f = Mathf.SmoothStep(0, 1, t / walk);
                        ui._positionMapPawn(f);
                        pawn.style.translate = new Translate(0, -Mathf.Abs(Mathf.Sin(t * Mathf.PI * 5)) * 5);
                        if (t >= nextStep)
                        {
                            nextStep += 0.11f;
                            var print = Box(graph, "mapStep");
                            print.pickingMode = PickingMode.Ignore;
                            print.style.left = pawn.resolvedStyle.left + 14;
                            print.style.top = pawn.resolvedStyle.top + 28;
                            pawn.BringToFront();
                        }
                        yield return null;
                    }
                    ui._positionMapPawn(1);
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
                    ui._mapMoving = false;
                    ui.CloseMap();
                    for (int i = 0; i < votes.Length; i++)
                    {
                        if ((online && i != player) || ui.State.Players[i].Ready) continue;
                        if (!agreement && (votes[i] != rival.Votes[i] || vetoes[i] != rival.Vetoes[i]))
                            ui.Send(Command.ChooseDoor(i, ui.State.Round, votes[i], vetoes[i]));
                        bool order = target.Doors[votes[i]] == RoomKind.Merchant && buys[i];
                        if (order != ui.State.Players[i].BuyAtMerchant) ui.Send(Command.ToggleMerchant(i, ui.State.Round));
                    }
                }

                string Description(MapColumn column, int index)
                {
                    var kind = column.Doors[index];
                    string item = kind is RoomKind.Merchant or RoomKind.Treasure
                        ? ui._session.Run.Engine.RoomItem(ui.State.Seed, column.Round, index).Name : "";
                    string effect = kind switch
                    {
                        RoomKind.Rest => "+2 Voile ou une relance si plein",
                        RoomKind.Merchant => item + " · 2 lueurs",
                        RoomKind.Treasure => item + " · offert",
                        RoomKind.Mystery => ui._session.Run.Engine.FollowUp(ui.State, column.Round) != 0
                            ? "Suite d’une rencontre" : "Rencontre au choix · départ possible",
                        RoomKind.Combat when column.IsFork => "Une relance gratuite",
                        RoomKind.MiniBoss => "Victoire · accès à l’acte suivant",
                        RoomKind.Vigil => "Dernière étape avant le duc",
                        RoomKind.FinalBoss => "Victoire · fin de la partie",
                        _ => "Butin du combat"
                    };
                    string risk = map.Audacious(column.Round, index, rival.Level) ? "\nRival +1 cran · +2 lueurs si gagné" : "";
                    return $"R{column.Round} · {RoomName(kind)}\n{effect}{risk}";
                }

                for (int i = columns.Length - 1; i >= 0; i--)
                {
                    var column = columns[i];
                    var lane = Box(graph, "row mapLane");
                    Text(lane, "R" + column.Round, column == target ? "mapRound gold" : "mapRound");
                    if (i == 0 || i == columns.Length - 1)
                        Text(lane, i == 0 ? "Entrée" : target.Act == 2 ? "Duc" : "Escalier", "mapRound gold");
                    for (int j = 0; j < column.Doors.Count; j++)
                    {
                        int index = j;
                        bool accessible = column == target && exits.Contains(j);
                        var node = accessible
                            ? ui.Click(lane, "", () => { waiting = false; votes[player] = choice = index; Refresh(); }, "mapRoom")
                            : Box(lane, "mapRoom");
                        node.style.left = Length.Percent(ManorPlan.CenterPercent(map.Seed, column, j));
                        nodes[i, j] = node;
                        var door = Box(node, "planDoor");
                        door.pickingMode = PickingMode.Ignore;
                        if (!ManorPlan.Revealed(column, j, ui.State.Round, ui.State.Route, exits))
                        {
                            node.AddToClassList("fog");
                            Text(node, "?", "center planUnknown").pickingMode = PickingMode.Ignore;
                            continue;
                        }
                        if (i == columns.Length - 1 && target.Act != 2)
                        {
                            var stairs = Box(node, "planStairs");
                            stairs.pickingMode = PickingMode.Ignore;
                            for (int k = 0; k < 5; k++)
                                Box(stairs, "planTread").pickingMode = PickingMode.Ignore;
                        }
                        var threats = accessible ? RunEngine.PreviewCounters(ui.State, j) : System.Array.Empty<Counter>();
                        ui.Tooltip(node, false, false, () =>
                        {
                            Text(ui._tip, Description(column, index), "detail");
                            foreach (var counter in threats) Text(ui._tip, ManorRules.Describe(counter), "detail");
                        });
                        var art = Box(node, "mapArt");
                        art.pickingMode = PickingMode.Ignore;
                        art.style.backgroundImage = Resources.Load<Texture2D>("Manor/Plan" + column.Doors[j]);
                        bool suite = column.Doors[j] == RoomKind.Mystery && ui._session.Run.Engine.FollowUp(ui.State, column.Round) != 0;
                        string badge = map.Audacious(column.Round, j, rival.Level) ? "+1" : suite ? "?!" : threats.Length > 0 ? "!" : "";
                        if (badge.Length > 0) Text(node, badge, "mapBadge center").pickingMode = PickingMode.Ignore;
                        if (i < step && ui.State.Route[column.Round - 1] == '0' + j)
                            node.AddToClassList("visited");
                        if (duo && accessible)
                        {
                            Text(node, (j + 1).ToString(), "mapIndex center").pickingMode = PickingMode.Ignore;
                            for (int p = 0; p < 2; p++)
                            {
                                var mark = Box(node, p == 0 ? "doorVote firstVote" : "doorVote secondVote");
                                mark.pickingMode = PickingMode.Ignore;
                                markers[j, p] = mark;
                            }
                        }
                    }
                }

                graph.schedule.Execute(() =>
                {
                    if (ui._mapMoving) return;
                    if (online && duo)
                    {
                        int other = 1 - player;
                        if (agreement && waiting && rival.DoorAgreed && rival.Votes[player] == choice)
                        {
                            votes[other] = choice;
                            ui.StartCoroutine(Travel());
                            return;
                        }
                        if (confirmations != rival.DoorConfirmations || votes[other] != rival.Votes[other] ||
                            vetoes[other] != rival.Vetoes[other])
                        {
                            confirmations = rival.DoorConfirmations;
                            votes[other] = rival.Votes[other];
                            vetoes[other] = rival.Vetoes[other];
                            Refresh();
                        }
                    }
                    if (ui._reduced) return;
                    float pulse = 1.04f + 0.06f * Mathf.Sin(Time.unscaledTime * 4);
                    foreach (int j in exits)
                        nodes[step, j].style.scale = new Scale(new Vector3(pulse, pulse, 1));
                }).Every(40);

                pawn = Box(graph, "mapPawn");
                pawn.pickingMode = PickingMode.Ignore;
                pawn.style.backgroundImage = Resources.Load<Texture2D>("Manor/PlanPawn");
                Vector2 Center(VisualElement room) => graph.WorldToLocal(room.worldBound.center);
                float progress = 0;
                ui._positionMapPawn = fraction =>
                {
                    progress = fraction;
                    var end = Center(nodes[step, choice]);
                    var start = step == 0 ? end + Vector2.up * 22 : Center(nodes[step - 1, ui.State.CurrentRoom]);
                    float mid = (start.y + end.y) / 2;
                    var first = new Vector2(start.x, mid);
                    var last = new Vector2(end.x, mid);
                    float rise = Mathf.Abs(start.y - mid);
                    float span = Mathf.Abs(end.x - start.x);
                    float distance = fraction * (2 * rise + span);
                    var position = distance < rise ? Vector2.Lerp(start, first, distance / rise)
                        : distance < rise + span ? Vector2.Lerp(first, last, (distance - rise) / span)
                        : rise > 0 ? Vector2.Lerp(last, end, (distance - rise - span) / rise) : end;
                    pawn.style.left = Mathf.Round(position.x) - 16;
                    pawn.style.top = Mathf.Round(position.y) - 16;
                };
                graph.RegisterCallback<GeometryChangedEvent>(_ => ui._positionMapPawn?.Invoke(progress));

                graph.generateVisualContent += context =>
                {
                    var pen = context.painter2D;
                    // Tracer l’or en dernier pour conserver les tronçons partagés.
                    for (int pass = 0; pass < 4; pass++)
                    for (int i = 1; i < columns.Length; i++)
                    for (int a = 0; a < columns[i - 1].Doors.Count; a++)
                    foreach (int b in columns[i - 1].Exits(a))
                    {
                        var from = nodes[i - 1, a];
                        var to = nodes[i, b];
                        bool visited = from.ClassListContains("visited");
                        if (pass == 2 && !(visited && to is Button)) continue;
                        if (pass == 3 && !(visited && (to.ClassListContains("visited") ||
                            to.ClassListContains("selectedRoom")))) continue;
                        var start = Center(from);
                        var end = Center(to);
                        pen.strokeColor = pass == 0 ? new Color32(38, 23, 46, 255) :
                            pass == 1 ? new Color32(104, 79, 99, 255) :
                            pass == 2 ? new Color32(255, 230, 185, 255) : new Color32(255, 184, 57, 255);
                        pen.lineWidth = pass == 0 ? 12 : 7;
                        pen.BeginPath();
                        pen.MoveTo(start);
                        float mid = (start.y + end.y) / 2;
                        pen.LineTo(new Vector2(start.x, mid));
                        pen.LineTo(new Vector2(end.x, mid));
                        pen.LineTo(end);
                        pen.Stroke();
                    }
                };

                void Refresh()
                {
                    for (int j = 0; j < target.Doors.Count; j++)
                        nodes[target.Local - 1, j].EnableInClassList("selectedRoom", j == choice);
                    if (duo)
                    {
                        foreach (int j in exits)
                        for (int p = 0; p < 2; p++)
                            markers[j, p].style.display = votes[p] == j &&
                                (!agreement || p == player || rival.DoorConfirmed(p)) ? DisplayStyle.Flex : DisplayStyle.None;
                    }
                    graph.MarkDirtyRepaint();
                    var room = target.Doors[choice];
                    caption.text = RoomName(room);
                    scene.style.backgroundImage = ManorPlan.Scene(room) ?? Resources.Load<Texture2D>("Manor/Plan" + room);
                    var team = rival.Preview(next, choice);
                    string plan = T(ui._session.Run.Engine.Plan[next].Hand ? "door.boss" : "door.plan." + team.Plan);
                    var owner = ui.State.Players[player];
                    purse.text = $"    {owner.Lueurs} lueurs";
                    bool buy = buys[player];
                    if (agreement)
                    {
                        int other = 1 - player;
                        string ally = rival.DoorConfirmed(other) ? $"salle {votes[other] + 1}" : "en attente";
                        string status = waiting ? "En attente de l'allié" : "Confirmez la même salle";
                        switcher.text = $"Moi · salle {choice + 1}    Allié · {ally}\n{status}";
                        confirm.text = waiting ? "En attente…" : "Confirmer";
                        confirm.SetEnabled(!waiting && !owner.Ready);
                        veto.style.display = DisplayStyle.None;
                    }
                    else if (duo)
                    {
                        int winner = rival.WinningPlayer(votes, vetoes);
                        string Vote(int i) => $"J{i + 1} · salle {votes[i] + 1}" + (vetoes[i] ? " (veto)" : "");
                        string turn = online ? $"Tu es J{player + 1}" : $"J{player + 1} · changer de joueur";
                        switcher.text = $"{Vote(0)}   {Vote(1)}\n{turn}";
                        confirm.text = winner < 0 ? "Confirmer" : $"Salle {votes[winner] + 1} · confirmer";
                        veto.text = !rival.CanVeto(player) ? "Veto déjà utilisé" :
                            vetoes[player] ? "Retirer mon veto" : (ui._mobile ? "Utiliser mon veto\n(1 par acte)" : "Utiliser mon veto (1 par acte)");
                        veto.style.display = exits.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
                        veto.SetEnabled(!owner.Ready && rival.CanVeto(player));
                    }
                    foreach (int j in exits) nodes[step, j].SetEnabled(!owner.Ready);
                    bool full = owner.Chest.Count >= RunEngine.ChestSize;
                    bool trade = room == RoomKind.Merchant;
                    merchant.style.display = trade ? DisplayStyle.Flex : DisplayStyle.None;
                    merchant.text = buy ? "Annuler achat" : "Acheter · 2";
                    merchant.SetEnabled(!owner.Ready && (buy || (!full && owner.Lueurs >= RunEngine.MerchantPrice)));
                    string effect = room switch
                    {
                        RoomKind.Rest when ui.State.Veil < ui._session.Run.Engine.VeilLimit(ui.State.Threat) => "+2 Voile",
                        RoomKind.Rest or RoomKind.Combat when target.IsFork => "1 relance gratuite",
                        RoomKind.Merchant or RoomKind.Treasure when full => "Malle pleine",
                        RoomKind.Merchant or RoomKind.Treasure => ui._session.Run.Engine.RoomItem(ui.State.Seed, next, choice).Name +
                            (trade ? (buy ? " · achat prévu" : " · 2 lueurs") : " · offert"),
                        RoomKind.Mystery => ui._session.Run.Engine.FollowUp(ui.State,next) switch
                        {
                            9 => "?! Le duc attend ton coup",
                            17 => "?! Bertrande t’attend",
                            18 => "?! Pinchon t’attend",
                            _ => "Gain inconnu · tu pourras partir"
                        },
                        RoomKind.Elite => "Butin du combat",
                        _ => "Passage obligatoire"
                    };
                    string gain = map.Audacious(next, choice, rival.Level)
                        ? " · +1 cran · +2 si gagné" : " · sans surcoût";
                    var counters = RunEngine.PreviewCounters(ui.State, choice);
                    alert.style.display = counters.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    alert.text = counters.Length == 1 ? ManorRules.Describe(counters[0]).Split('·')[0] : $"{counters.Length} lots";
                    alert.tooltip = string.Join("\n", counters.Select(ManorRules.Describe));
                    detail.text = $"R{next} · {RoomName(room)} · {plan}{gain}\n{effect}";
                }
                Refresh();
                var selected = nodes[step, choice];
                selected.Focus();
                selected.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    scroll.scrollOffset = new Vector2(0, Mathf.Max(0, Center(selected).y - scroll.contentViewport.layout.height / 2));
                    ui._positionMapPawn?.Invoke(progress);
                });
            }
        }
    }
}
