using System.Linq;
using RogueLikeGame.Gameplay.Run;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private void OpenMystery() => EventScreen.Show(this);

        private static class EventScreen
        {
            public static void Show(PrototypeGameController ui)
            {
                bool online = ui._session.Run.Remote && !ui._partnerGone;
                int n = ui.State.Events.Pending, player = online ? ui.Me : 0, mask = 0;
                var choices = new int[2];
                var gifts = new int[2];
                var targets = new int[2];
                var donations = new int[2];
                bool duo = ui.State.Players.Length == 2;
                bool availableCard = RunEngine.AvailableEncounter(n, ui.State.Players.Length) &&
                    (n == RunEngine.Tavern || n <= Stories.Length);
                var card = !availableCard ? new[] { "Mystère", "Le couloir est désert." } : n == RunEngine.Tavern
                    ? new[] { UiText.T("ui.tavern.title"), UiText.T("ui.tavern.story") } : Stories[n-1];
                var engine = ui._session.Run.Engine;
                var art = n == RunEngine.Tavern ? RoomKind.Rest : RoomKind.Mystery;
                int veil = ui.State.Veil;
                var before = ui.State.Players.Select(p => p.Inventory.ToDictionary(item => item.InstanceId, item => item.Definition.Name)).ToArray();
                var units = ui.State.Players.Select(p => p.Units.ToDictionary(u => u.InstanceId, u => (u.Id, u.Stars))).ToArray();
                void Result() => ui.MysteryResult(card[0], art, n, before, units, veil);
                int resident = RunEngine.Resident(n);
                int rep = resident == 0 ? 0 : RunEngine.Reputation(ui.State.Events,resident);
                ui._audio.Play(Sound.MetaPage, forcedTake: 2);
                Render();

                void Render(string error = "")
                {
                    int count = availableCard ? RunEngine.ChoiceCount(n) : 0;
                    var panel = ui.VisitPage(art, card[0], "", count);
                    if (ui._report != null) ui._autoVisitor = player;
                    var p = ui.State.Players[player];
                    var header = Box(panel,"row");
                    Text(header,"Voile  ","gold");
                    header.Add(HudControls.Number(ui.State.Veil.ToString(),"gold"));
                    Text(header,$"    {p.Lueurs} lueurs","gold");
                    string who = online || player == 0 ? "À toi" : "À ton allié";
                    var events = ui.State.Events;
                    if (online) ui._mysteryReply = Reply;
                    if (online && events.Voter != 0)
                    {
                        string vote = events.Vote == 0 ? "passer" : "option " + events.Vote;
                        who = events.Voter == player + 1 ? $"Ton choix · {vote} · modifiable" : $"Ton allié · {vote} · à toi";
                    }
                    var status = duo ? Text(panel,who + (RunEngine.Shared(n) ? " · Vote commun" : " · Choix personnel"),"center gold wrap") : null;
                    var scroll = panel;
                    string story = card[1];
                    bool variant = n == 9 && ui.State.Events.Chess == 1 || n == 17 && ui.State.Events.Promise == 2 ||
                        n == 18 && !RunEngine.LoanPaid(ui.State,player);
                    if (variant && n == 9) story = "Ton pion attend sur le pupitre. Dame Orélie tient le score.";
                    if (variant && n == 18) story = "Pinchon est parti en tournée. Il a laissé son manteau. La caisse a disparu.";
                    if (resident != 0)
                    {
                        var face = Residents[resident-1];
                        string gauge = rep < 0 ? "[●··] Trahi" : rep > 0 ? "[··●] Aidé" : "[·●·] Neutre";
                        Text(scroll,face[0] + "   " + gauge,"hint gold");
                        if (rep != 0 && n != 17 && !(variant && n == 18))
                            Text(scroll,face[rep > 0 ? 1 : 2],"detail");
                    }
                    Text(scroll,story,"detail");
                    if (count > 0 && duo && RunEngine.Information(n,3) == Disclosure.Hidden)
                    {
                        if (ui.State.Events.Observer == 0)
                        {
                            ui.Click(scroll,"Observer pour ton allié · −1 lueur" + (p.Lueurs > 0 ? "" : " · Lueurs insuffisantes"),() =>
                            {
                                var observe = Command.Observe(player,ui.State.Round);
                                if (online) { SendVote(observe); return; }
                                var result = ui._session.Run.Send(observe);
                                if (result.Success)
                                {
                                    ui._audio.CommandSound(CommandKind.ObserveMystery);
                                    // Le premier votant peut revoir son choix si son allié observe.
                                    player = 0;
                                    mask = 0;
                                }
                                else ui._audio.Play(Sound.ShopDenied);
                                Render(result.Success ? "" : result.Error);
                            },"eventChoice", quiet: true).SetEnabled(p.Lueurs > 0);
                        }
                        else Text(scroll,ui.State.Events.Observer == player+1
                            ? "Tu as payé une lueur. Ton allié voit le secret."
                            : "Ton allié a percé le secret.","hint");
                    }
                    string Name(RunUnit unit) => unit == null ? "—" : ui.DataFor(unit.Id).DisplayName;
                    void Cycle(int[] ids, (int id,string name)[] options, string caption)
                    {
                        if (options.Length == 0) return;
                        int index = System.Math.Max(0,System.Array.FindIndex(options,x => x.id == ids[player]));
                        ids[player] = options[index].id;
                        if (options.Length == 1) return;
                        ui.Click(scroll,caption + " · " + options[index].name + " · changer",() =>
                        {
                            ids[player] = options[(index+1)%options.Length].id;
                            Render();
                        },"eventChoice");
                    }
                    if (n is 12 or 20 or RunEngine.DuoBook or RunEngine.DuoUrn)
                        Cycle(gifts,RunEngine.BenchGifts(p).Select(u => (u.InstanceId,Name(u))).ToArray(),"Sur ton banc");
                    if (n is 20 or 23 or RunEngine.DuoUrn)
                        Cycle(targets,RunEngine.StarTargets(p).Select(u => (u.InstanceId,Name(u))).ToArray(),"À renforcer");
                    if (n == RunEngine.DuoBook)
                        Cycle(donations,p.Chest.Select(x => (x.InstanceId,x.Definition.Name)).ToArray(),"Dans ta malle");
                    var offer = n == RunEngine.Tavern ? engine.TavernOffer(ui.State, player) : default;
                    if (n == RunEngine.Tavern && offer.stars > 0 && offer.id != null)
                    {
                        var unit = engine.DefinitionOf(new RunUnit { Id = offer.id, Stars = offer.stars }, player);
                        var cardRow = Box(scroll, "row unitHeading");
                        ui.Badge(cardRow, unit);
                        var tags = Box(cardRow, "row unitTags grow");
                        foreach (var family in ui.Synergies.Where(s => SynergyView.Belongs(s, unit)))
                            ui.FamilyChip(tags, family);
                        ui.Inspect(cardRow, unit);
                    }
                    string Location(RunUnit unit) => Name(unit) + (unit.OnBench ? " · banc " : " · " + (unit.Row == RogueLikeGame.Gameplay.Combat.BoardRow.Front ? "avant " : "arrière ")) + (unit.Column + 1);
                    if (n == RunEngine.Tavern && offer.stars == 0)
                        Cycle(targets,RunEngine.SealTargets(p).Select(u => (u.InstanceId,Location(u))).ToArray(),"À renforcer");
                    string gift = Name(RunEngine.Gift(p,gifts[player]));
                    bool playable = false;
                    for (int k = 1; k <= count; k++)
                    {
                        int c = k;
                        string item = ManorItems.Find(RunEngine.EventItem(ui.State,player,c-1)).Name;
                        string label = n switch
                        {
                            RunEngine.Tavern when offer.stars == 0 => UiText.T("ui.tavern.seal",
                                RunEngine.SealTargets(p).Where(u => u.InstanceId == targets[player]).Select(Location).FirstOrDefault() ?? "—", offer.price),
                            RunEngine.Tavern => UiText.T("ui.tavern.recruit", offer.id == null ? "—" : ui.DataFor(offer.id).DisplayName, offer.stars, offer.price),
                            _ when RunEngine.IsVisit(n) => RunEngine.Information(n,c) switch
                            {
                                Disclosure.Vague => card[c+1] + " · Trahir (flou) — " + card[5],
                                Disclosure.Hidden when ui.State.Events.Observer == 2-player =>
                                    $"{card[c+1]} · {RunEngine.ResidentGold(ui.State,player,c):+0;-0;0} lueurs pour toi",
                                Disclosure.Hidden => card[c+1] + " · ???",
                                _ => $"{card[c+1]} · +{RunEngine.ResidentGold(ui.State,player,c)} lueurs · Aider"
                            },
                            3 when c == 2 => $"Promettre, contre salaire · +{6+rep} lueurs. La suite rapporte moins.",
                            19 when c == 1 => $"Le laisser finir · +{8+rep} lueurs. Rival +15 % de budget.",
                            10 when c != 2 => $"Acheter {item} · −{8-rep} lueurs",
                            21 when c > 2 => $"Forger {item} · −8 lueurs",
                            21 => "Fondre deux communs · " + ManorItems.Find(RunEngine.ForgeRelics(ui.State,player).ElementAtOrDefault(c-1) ?? "")?.Name,
                            RunEngine.DuoKey when c < 3 => (c == player + 1 ? "Le coffre pour toi" : "Le coffre pour ton allié") + " · +6 à l’autre si accord",
                            RunEngine.DuoKey => "Forcer · 50 % un commun chacun, sinon −2 Voile",
                            RunEngine.DuoBook => c switch
                            {
                                1 => "Donner 5 lueurs", 2 => "Garder pour soi · +2 lueurs",
                                3 => "Offrir " + gift, _ => "Offrir " + (p.Chest.FirstOrDefault(x => x.InstanceId == donations[player])?.Definition.Name ?? "un objet")
                            },
                            RunEngine.DuoUrn when c == 1 => $"Offrir {gift} comme Revenant · une relique pour l’autre",
                            RunEngine.DuoUrn => $"−3 Voile avec accord · +1 ★ pour {(c-2 == player ? Name(RunEngine.StarTarget(p,targets[player])) : "la recrue de l’autre")} ({(c-2 == player ? "toi" : "allié")})",
                            _ => card[c + (variant ? 3 : 1)]
                        };
                        if ((n,c) is (7,1) or (14,1) or (16,1) or (19,1)) label += " Intérêt du duc +1.";
                        if (n == 23 && c == 1) label += " · " + Name(RunEngine.StarTarget(p,targets[player]));
                        if (n == 13 && c == 1 && (ui.State.Events.Relics >= 2 || !RunEngine.Rare(ui.State).Any()))
                            label = "Lire à voix haute · 40 % un commun, sinon −3 Voile";
                        if (n == RunEngine.DuoBook && c != 2) label += " · +3 lueurs (+5 si don mutuel)";
                        if (n == RunEngine.DuoKey && c == 1)
                            Text(scroll,"Deux demandes pour soi · veto ou tirage, +3 au perdant. Deux cadeaux · +5 chacun.","hint");
                        if (n == 20 || n == 12 && c == 3) label += " · " + (c == 1 || n == 12 ? gift + " → " : "") +
                            (n == 20 ? Name(RunEngine.StarTarget(p,targets[player])) : "Rival");
                        string reason = ui._session.Run.Engine.Blocked(ui.State,player,c,gifts[player],targets[player],donations[player]);
                        if (online) label = c + " · " + label;
                        var button = ui.Click(scroll,label + (reason == null ? "" : " — " + reason),() => Pick(c),"eventChoice", quiet: true);
                        button.AddToClassList("illustrated");
                        Add(button, new Image { image = UnityEngine.Resources.Load<UnityEngine.Texture2D>("Manor/" +
                            (n == RunEngine.Tavern ? "PlanRest" : label.Contains("Voile") ? "Veil" :
                            label.Contains("lueur") ? "Light" : "PlanMystery")), pickingMode = PickingMode.Ignore }, "visitIcon");
                        button.SetEnabled(reason == null);
                        playable |= reason == null;
                    }
                    if (error.Length > 0) Text(panel,error,"error center");
                    var footer = Box(panel,"row");
                    ui.Click(footer,playable ? "Partir" : "Continuer",() => Pick(0), quiet: true);
                    if (count > 0 && duo && RunEngine.Shared(n))
                    {
                        int bit = 1 << player;
                        bool available = ui.State.Rival.CanVeto(player);
                        Button veto = null;
                        string VetoLabel() => (mask & bit) == 0 ? "Utiliser mon veto (1 par acte)" : "Retirer mon veto";
                        veto = ui.Click(footer,available ? VetoLabel() : "Veto déjà utilisé",() =>
                        {
                            mask ^= bit;
                            veto.text = VetoLabel();
                        },"grow voteSummary");
                        veto.SetEnabled(available);
                    }
                    ui.FocusFirst();

                    void SendVote(Command command)
                    {
                        var result = ui._session.Run.Send(command);
                        if (result.Code == CommandError.Pending) status.text = result.Error;
                        else if (result.Success) Reply(command);
                        else Render(result.Error);
                    }

                    void Reply(Command command)
                    {
                        if (command?.PlayerId == player || events.Voter == 0) mask = 0;
                        if (ui.State.Events.Pending == 0)
                        {
                            ui._audio.CommandSound(CommandKind.ResolveMystery);
                            Result();
                            return;
                        }
                        if (command?.PlayerId == player) ui._audio.CommandSound(command.Kind);
                        Render(command == null ? "Choix refusé · réessaie." :
                            command.Kind == CommandKind.VoteMystery && ui.State.Events.Voter == 0
                                ? "Choix incompatibles · choisissez à nouveau ou partez tous les deux." : "");
                    }

                    void Pick(int c)
                    {
                        if (online) SendVote(Command.Vote(player, ui.State, c, mask != 0,
                            gifts[player], targets[player], donations[player]));
                        else PickLocal(c);
                    }
                }

                void PickLocal(int c)
                {
                    choices[player] = c;
                    if (duo && player == 0 && !ui._partnerGone) { ui._audio.Play(Sound.UiClick); player = 1; Render(); return; }
                    var command = ui._partnerGone
                        ? ui._session.Run.Engine.MysteryWithAbsentPartner(ui.State, choices[0], mask, gifts, targets, donations)
                        : Command.Mystery(ui.State.Round,choices[0],choices[1],mask,gifts,targets,donations);
                    var result = ui._session.Run.Send(command);
                    if (ui._report != null) ui.LogCommand(command, result);
                    if (!result.Success) { ui._audio.Play(Sound.ShopDenied); player = mask = 0; Render(result.Error); return; }
                    ui._audio.CommandSound(CommandKind.ResolveMystery);
                    Result();
                }
            }
        }

        private System.Action<Command> _mysteryReply;

        private void MysteryResult(string title, RoomKind art, int n,
            System.Collections.Generic.Dictionary<int, string>[] before,
            System.Collections.Generic.Dictionary<int, (string Id, int Stars)>[] units, int veil)
        {
            var panel = VisitPage(art, title, n == RunEngine.Tavern
                ? "Les voix s’éteignent derrière la porte de la taverne."
                : "La rencontre prend fin. Le manoir garde la trace de tes choix.");
            VisitLine(panel, "Veil", $"Voile {State.Veil} ({State.Veil-veil:+0;-0;0}) · Intérêt du duc {State.Rival.Interest}/5");
            var outcome = State.Events.Choices.LastOrDefault(c => c.Round == State.Round);
            if (outcome?.Winner >= 0)
                Text(panel,outcome.Winner == Me ? "Ton choix l’emporte" : "Ton allié l’emporte","hint");
            for (int i = 0; i < State.Players.Length; i++)
            {
                var p = State.Players[i];
                string who = i == Me ? "Toi" : "Ton allié";
                int change = outcome?.Gold[i] ?? 0;
                VisitLine(panel,"Light",$"{who} · {change:+0;-0;0} lueurs · {p.Lueurs} après revenu");
                var items = p.Inventory.Where(x => !before[i].ContainsKey(x.InstanceId)).Select(x => x.Definition.Name);
                if (items.Any()) VisitLine(panel,"PlanTreasure","+ " + string.Join(" · ",items));
                var lost = before[i].Where(x => p.Inventory.All(item => item.InstanceId != x.Key)).Select(x => x.Value);
                if (lost.Any()) VisitLine(panel,"Down","− " + string.Join(" · ",lost));
                foreach (var u in p.Units)
                    if (!units[i].TryGetValue(u.InstanceId, out var old) || old.Stars != u.Stars)
                        VisitLine(panel,"PlanRest",DataFor(u.Id).DisplayName + " · " + u.Stars + " ★");
                foreach (var oldUnit in units[i].Where(x => p.Units.All(u => u.InstanceId != x.Key)))
                    VisitLine(panel,"Down","− " + DataFor(oldUnit.Value.Id).DisplayName);
            }
            if (n == 11 && !string.IsNullOrEmpty(State.Rival.ActPlan[2]))
                Text(panel,"Crypte · " + UiText.T("door.plan." + State.Rival.ActPlan[2]),"hint");
            Click(panel,"Continuer",ContinueVisit,"primary eventChoice");
            FocusFirst();
        }

        private static readonly string[][] Residents =
        {
            new[] { "Bertrande", "« Pour toi, je sors le beau linge. Celui qui ne mord plus. »", "« Tes poches, je les ai cousues. »" },
            new[] { "Pinchon", "« Pour toi, le prix des vivants. »", "« Mes comptes sont faits. Tu y figures deux fois. »" },
            new[] { "Frère Amadis", "« Je t’ai gardé une place dans mes prières. »", "« Ton absolution attendra. Assieds-toi. »" },
            new[] { "Bertille", "« Je reconnais ce pas. Garde la monnaie. »", "« Je te ferais bien crédit. La cire a meilleure mémoire. »" }
        };

        // Textes français indexés comme le catalogue. Les suites ont deux variantes.
        private static readonly string[][] Stories =
        {
            new[] { "Le râtelier du hall", "Un râtelier d’armes, toutes rouillées sauf une. Quelqu’un l’astique encore, la nuit. Personne n’a voulu dire qui.", "Prendre l’arme luisante · Un objet d’Arme commun.", "Tout emporter · Arme + Parure. 50 % : il s’écroule, Voile −3." },
            new[] { "Les dés du majordome", "Le majordome n’a plus de mains, seulement des phalanges, mais il agite très bien le cornet. « La maison perd rarement, dit-il. Elle perd avec élégance. »", "Miser 3 lueurs · 50 % : +6 lueurs, sinon −3 lueurs.", "Miser 8 lueurs · 40 % : +16 lueurs, sinon −8 lueurs." },
            new[] { "La promesse de Bertrande", "Une gouvernante en tablier t’époussette l’épaule d’une main qui ne touche rien. « Mon médaillon est resté dans la crypte, près d’Orsolf. Jamais pu le lui rendre. »", "Promettre, gratuitement · Voile +2. Suite à la Crypte : tenir parole rapporte.", "Promettre, contre salaire · +6 lueurs. Suite à la Crypte : elle rapporte moins." },
            new[] { "L’échiquier du petit salon", "Une partie d’échecs, abandonnée au trente et unième coup. Sous la tour, un mot : « Joue, ou je jouerai pour toi. — V. »", "Avancer un pion · +3 lueurs. Suite à la Bibliothèque.", "Sacrifier la Dame · −4 lueurs, Intérêt du duc +1. Suite : elle paie." },
            new[] { "La chambre froide", "Quelqu’un dort ici, sous trois couvertures et une toile d’araignée. Il ne ronfle pas, mais l’air est plus doux près de lui.", "Dormir un instant · Voile +3. Pas de revenu de base au prochain round.", "Veiller le dormeur · +20 mana de départ (équipe). 30 % : Voile −1." },
            new[] { "Le portrait du duc", "Le duc te suit des yeux depuis son cadre doré. Quelqu’un a griffonné une moustache. Il n’a pas l’air de vouloir se venger. Pas encore.", "Lui tirer la langue · +6 lueurs. Intérêt du duc +1.", "S’incliner bien bas · −3 lueurs. Intérêt du duc −1." },
            new[] { "Les dalles fendues", "Les dalles du couloir sont fendues d’une ligne trop droite pour être un accident. De l’autre côté, quelqu’un s’impatiente poliment.", "Passer en force · +8 lueurs. Un ennemi +1 ★ au prochain combat.", "Longer le mur · +3 lueurs. 25 % : une dalle cède, Voile −1." },
            new[] { "Le visiteur égaré", "Il tient son chapeau à deux mains, comme un homme qui a oublié pourquoi. « Je suis venu pour une partie, dit-il. Il y a combien de temps, déjà ? »", "L’emmener · Une unité de coût 1 ou 2, tirée au hasard, sur le banc.", "Lui montrer la sortie · +3 lueurs et 1 relance gratuite à la boutique." },
            new[] { "La partie reprend", "L’échiquier a changé de pièce : on l’a posé sur un pupitre de la Bibliothèque. Le duc a gardé ta Dame dans sa poche. Il te laisse le trait.", "Annoncer le mat · 60 % : +12 lueurs, Rival −50 % budget. Sinon Intérêt +1.", "Offrir la nulle · +4 lueurs.", "Pousser l’avantage · 50 % : +4 lueurs, Rival −20 % budget, sinon −2 lueurs.", "Proposer la nulle · +4 lueurs." },
            new[] { "Pinchon, colporteur", "Pinchon pousse sa charrette entre les rayonnages en criant : « Reliures, rabais, sorts garantis ! » La charrette sent la poussière et un peu le soufre.", "Acheter un objet · −8 lueurs. Un objet commun au choix parmi 2.", "Lui prêter 6 lueurs · 70 % : 12 lueurs rendues à la Crypte, sinon perdues." },
            new[] { "Le copiste des coups", "Un Restant copie des parties à la plume, sans lever la tête. « Ce sont les coups du duc, dit-il. Les prochains, aussi. Je peux te les lire. »", "Lire le plan de la Crypte · Plan de l’acte 3 révélé. Boutique à 4 offres, 1 fois.", "Brouiller ses copies · Le Rival ignore ton plateau 1 fois. 25 % : Intérêt +1." },
            new[] { "Le registre des départs", "Dame Orélie tient le registre de ceux qui sont partis. D’une plume fine, elle vient d’y ajouter l’une des vôtres. « Elle reviendra, dit-elle. Ils reviennent tous. »", "Racheter la page · −5 lueurs. Un de tes Revenants revient sur le banc.", "Effacer la ligne · −2 lueurs. Tes 2 prochaines ventes sans Revenant.", "Y inscrire un nom · +8 lueurs. Une unité du banc passe chez le Rival." },
            new[] { "Le grimoire qui murmure", "Un grimoire s’est ouvert tout seul sur un pupitre. Il murmure ton nom, avec le sérieux d’un notaire. On voit bien qu’il aimerait être lu à voix haute.", "Lire à voix haute · 40 % : une relique, sinon Voile −3.", "Lire en silence · +10 mana de départ (équipe) au prochain combat." },
            new[] { "La dîme du Silence", "Un prêtre en robe rouge secoue un tronc devant la porte. « Une pièce pour le Silence, mes enfants. Il passera plus vite. » Il sourit comme un homme qui connaît la fin.", "Payer la dîme · −5 lueurs. Voile +4. Rival +15 % de budget.", "Vider le tronc · +9 lueurs, Intérêt +1. 40 % : les gardes, Voile −2." },
            new[] { "Un gobelin dans les rayonnages", "Un gobelin à l’air de fouineur remplit sa besace de reliures dorées. Il te voit, se fige et dit : « Je range. » Il ne range pas.", "Le dénoncer · +6 lueurs (Orélie est reconnaissante).", "L’aider à emballer · Un objet commun. 40 % : on te surprend, Voile −2.", "Lui dire « frère » · Un gobelin (coût 1) au banc. Il faut 2 gobelins en jeu." },
            new[] { "Le cadran arrêté", "Un cadran sur la cheminée s’est arrêté à minuit moins une. Dessous, un mot : « Ne pas remonter. » Quelqu’un a barré « ne pas ».", "Remonter le cadran · +20 mana de départ (équipe). Un ennemi +1 ★.", "Le remonter à moitié · +10 mana de départ (équipe). Rien d’autre." },
            new[] { "Le médaillon", "Le médaillon pèse moins que l’air. Le Gisant dort sous sa pierre, une main sur la poitrine, comme s’il attendait qu’on lui rapporte quelque chose.", "Le poser sur la tombe · Voile +4 et +15 mana de départ (équipe).", "Le vendre · +10 lueurs. Voile −2 : les fantômes savent.", "Le poser sur la tombe · Voile +2.", "Le vendre · +10 lueurs. Voile −3 : elle t’a payé." },
            new[] { "Pinchon revient", "Il est là. Pinchon t’attendait devant un cercueil transformé en comptoir. La caisse est intacte. Lui aussi, ce qui est plus surprenant.", "Reprendre son dû · +12 lueurs.", "Prendre la marchandise · Un objet commun et +6 lueurs.", "Fouiller le manteau · +3 lueurs.", "Garder le manteau · Un objet de Parure commun." },
            new[] { "Frère Amadis", "Un prêtre en rouge, à genoux, ressoude les scellés d’un sarcophage avec de la cire et beaucoup de prières. « Chut, dit-il. Il est presque réveillé. Je n’ai pas fini. »", "Le laisser finir · +8 lueurs. Rival +15 % de budget.", "Briser les scellés · Voile −2. Rival −30 % de budget.", "Demander où frapper · +20 mana de départ à 1 unité. 50 % : Voile −1." },
            new[] { "Le pacte du premier duc", "Le Gisant ne parle pas. Mais dans la pierre de son lit, une voix de basse propose un marché : « Un nom contre une force. Le nom, je le garde. »", "Donner un nom · +1 ★ à une unité. L’unité donnée devient Revenant.", "Donner du souffle · +1 ★ à une unité. Voile −2." },
            new[] { "La forge funéraire", "Une forge froide au fond d’un caveau : on y fondait le plomb des cercueils. Le marteau est resté sur l’enclume, comme si l’ouvrier était juste sorti.", "Fondre deux objets · 2 objets communs rendus : une relique au choix parmi 2.", "Forger du neuf · −8 lueurs. Un objet commun au choix parmi 3." },
            new[] { "Les tombes pillées", "Le long mur de niches : dans chacune, un squelette en armure, rangé comme un manteau au vestiaire. C’est ici que le duc range son armée. Personne ne garde.", "Piller les niches · Rival −35 % budget. 40 % : réveil des morts, Voile −3.", "Voler un casque · +6 lueurs. Intérêt du duc +1." },
            new[] { "Le sarcophage vide", "Un sarcophage ouvert, vide, avec un coussin. On dirait que l’occupant est parti en voyage, ou que quelqu’un l’a invité à se lever.", "Fouiller le fond · 30 % : +1 ★ · 40 % : +8 lueurs · 30 % : Voile −2", "Prendre le coussin · +3 lueurs." },
            new[] { "Le reliquaire intact", "Un reliquaire a échappé aux pilleurs, faute de les avoir intéressés : il est laid, et lourd. À l’intérieur, quelque chose cliquette doucement.", "L’ouvrir · Un objet commun.", "Le fondre · +9 lueurs.", "Y laisser une offrande · −3 lueurs. Voile +2." },
            new[] { "La clé unique (Salon)", "Un coffre, une clé, deux voyageurs. La serrure est ancienne et très diplomate : elle ne s’ouvre que si l’on s’est mis d’accord, ou si l’on a menti avec aplomb.", "Désigner un bénéficiaire · Le coffre va à celui que tu désignes avec ton allié.", "Forcer la serrure · 50 % : un objet commun chacun, sinon Voile −2." },
            new[] { "Le Grand Livre des dons", "Dame Orélie a ouvert un registre à deux colonnes : « Donné » et « Reçu ». Elle trouve le déséquilibre indécent et propose, avec une petite prime, de l’effacer.", "Offrir à l’autre · Une unité, un objet ou 5 lueurs. +3 lueurs pour toi.", "Garder pour soi · +2 lueurs." },
            new[] { "L’urne des adieux (Crypte)", "Une urne de marbre, deux noms encore à graver. Ici, on offre ce qu’on a de plus cher, et on regarde l’autre dans les yeux en le faisant.", "Offrir une unité · L’autre prend une relique. Ton unité : Revenant.", "Offrir 3 de Voile · L’autre gagne +1 ★ sur une unité. Voile −3 (commun)." },
            new[] { "Le linge de nuit", "Bertrande étend des chemises vides. Une manche rend la monnaie. Sa voisine fouille tes poches.", "Tenir le fil", "Voler les boutons", "Enfiler la manche", "Le cuivre brille. Le fil se tend." },
            new[] { "La roue boiteuse", "Pinchon cale sa charrette avec sa botte. Le moyeu tinte à chaque tour. Des bouts de bourse pendent aux rayons.", "Remettre la cheville", "Vendre sa botte", "Tourner la roue", "Un acheteur rôde. Pinchon aussi." },
            new[] { "La cloche muette", "Frère Amadis bourre la cloche de laine. Des pièces pleuvent du clocher. À chaque chute, une poche se vide.", "Tasser la laine", "Dénoncer le sonneur", "Tirer la corde", "Le duc paie ses espions. Parfois." },
            new[] { "La cire blonde", "Bertille moule des cierges dans des coquilles. Sous la cire, une lueur frémit. La mèche se penche vers ta bourse.", "Prêter la flamme", "Souffler les cierges", "Fendre la coquille", "La cire se revend bien. Gare aux brûlures." },
            new[] { "Le dernier pli", "Bertrande plie un drap à quatre mains. Deux sont à elle. Les autres jouent à pile ou face avec ton argent.", "Plier les coins", "Emporter le drap", "Jouer à pile ou face", "Le drap vaut cher. Il crie au voleur." },
            new[] { "Le juste poids", "Pinchon pèse ses dettes. Le plateau vide déborde de pièces. Une dent d’or dépasse de la fente.", "Redresser le fléau", "Fausser les poids", "Glisser la main", "Le bénéfice est joli si la balance se tait." },
            new[] { "À confesse", "Frère Amadis dort derrière la grille. Le tronc murmure ton nom. Il recrache une pièce, puis déglutit.", "Monter la garde", "Vendre ses secrets", "Répondre au tronc", "Les murs paient bien. Ils répètent tout." },
            new[] { "La mèche noire", "Bertille roule une mèche entre ses doigts. « Elle trouve les trésors. » Une étincelle saute sur ta poche. « Tous. »", "Dévider le fil", "Voler la bobine", "Allumer la mèche", "Du fil d’or. Et une clochette au bout." },
        };
    }
}
