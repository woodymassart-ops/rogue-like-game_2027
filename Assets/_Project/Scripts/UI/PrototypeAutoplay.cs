using System;
using System.Collections;
using System.IO;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private static CampProfile _autoCamp;
        private AutoplayPolicy _bot;
        private AutoplayReport _report;
        private double _autoNormal, _combatStart, _combatSeconds, _progress;
        private bool _endCaptured;
        private int _shotNumber, _rolls, _combatRound, _autoVisitor;
        private int AutoSeat => _autoScreen == "evenement" ? _autoVisitor : Me;
        private bool _mid, _routePicked, _prepared;
        private string _autoScreen;

        private void StartAutoplay()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-autoplay")) return;
            string Arg(string name)
            {
                int i = Array.IndexOf(args, name);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            }
            if (!int.TryParse(Arg("-autoplay"), out int count) || count < 1 ||
                !ulong.TryParse(Arg("-seed") ?? "1", out ulong seed) ||
                string.IsNullOrWhiteSpace(Arg("-out")) || seed > ulong.MaxValue - (ulong)(count - 1))
            {
                Application.Quit(2);
                return;
            }
            Application.runInBackground = true;
            AudioListener.volume = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            _options.Speed = 4;
            if (Application.isBatchMode)
                _panel.targetTexture = new RenderTexture(Screen.width, Screen.height, 24);
            Application.logMessageReceived += AutoError;
            StartCoroutine(Autoplay(Arg("-out"), count, seed, args.Contains("-duo") ? 2 : 1));
        }

        private void AutoError(string message, string stack, LogType type)
        {
            if (type is LogType.Exception or LogType.Error or LogType.Assert)
                _report?.Log(type == LogType.Assert ? "assertion" : "erreur", type + " · " + message + "\n" + stack, State, Me);
        }

        private IEnumerator Autoplay(string root, int count, ulong seed, int players)
        {
            bool failed = false;
            for (int i = 0; i < count; i++, seed++)
            {
                var game = AutoGame(root, seed, players);
                while (true)
                {
                    try
                    {
                        if (!game.MoveNext()) break;
                    }
                    catch (Exception e)
                    {
                        failed = true;
                        Console.Error.WriteLine(e);
                        _report?.Log("erreur", e.ToString(), State, Me);
                        break;
                    }
                    yield return game.Current;
                    if (_report?.Failed == true) break;
                }
                bool interrupted = _report?.Failed == true;
                failed |= interrupted;
                _report?.Finish(State, Me);
                _report = null;
                if (interrupted && i + 1 < count)
                {
                    CloseFusion();
                    CloseAwakening();
                    CloseRelic();
                    if (_mapOverlay != null) CloseMap();
                }
            }
            Application.logMessageReceived -= AutoError;
            Application.Quit(failed ? 1 : 0);
        }

        private IEnumerator AutoGame(string root, ulong seed, int players)
        {
            _report = new AutoplayReport(root, seed, players);
            _bot = new AutoplayPolicy(seed);
            _autoCamp = CampProfile.New();
            _autoCamp.SelectHero(_bot.Pick(2) == 0 ? 0 : 4);
            _partnerHero = _autoCamp.Tree.Hero == 0 ? 4 : 0;
            _autoScreen = null;
            _shotNumber = _combatRound = _autoVisitor = 0;
            _prepared = _routePicked = false;
            _progress = Time.realtimeSinceStartupAsDouble;
            CreateRun(seed, players, forceDiscovery: false);
            Camp(_autoCamp, CampPlace.Gate, () =>
            {
                _previousSeconds = 0;
                _lesson = Lesson.Off;
                _forecastHelp = false;
                _report.Log("départ", string.Join(" + ", State.Players.Select(p => Heroes.Name(p.Tree.Hero))), State, Me);
                EnterPreparation();
            }, duo: players == 2, seed: seed);
            int lastRound = 0, lastSeat = -1;
            Button lastEvent = null;
            while (true)
            {
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                double now = Time.realtimeSinceStartupAsDouble;
                if (now - _progress > 20) throw new TimeoutException("Écran bloqué > 20 s · " + _autoScreen);
                if (_replay != null)
                {
                    if (_clock > _autoNormal) _progress = now;
                    _autoNormal = _clock;
                    if (!_mid && _playTime >= _replay.Deadline(_session.Run.Combat.Events.Count - 1) / 2)
                    {
                        AutoCapture("milieu");
                        _mid = true;
                    }
                    if (!_endCaptured && _ending >= 0)
                    {
                        AutoCapture("fin-combat");
                        _endCaptured = true;
                    }
                    continue;
                }
                if (_fusionOverlay != null || _mapMoving) continue;
                var page = _session.Page;
                var rootUi = _awakeningOverlay ?? _mapOverlay ?? _relicOverlay ?? page;
                if (!rootUi.enabledInHierarchy) continue;
                var buttons = rootUi.Query<Button>().ToList().Where(b => b.enabledInHierarchy && b.visible &&
                    b.resolvedStyle.display != DisplayStyle.None && b.layout.width > 0).ToArray();
                Button Find(string cls) => buttons.FirstOrDefault(b => b.ClassListContains(cls));
                Button Pick(string cls)
                {
                    var choices = buttons.Where(b => b.ClassListContains(cls)).ToArray();
                    return choices.Length == 0 ? null : choices[_bot.Pick(choices.Length)];
                }
                var depart = buttons.FirstOrDefault(b => b.name == "depart");
                string screen = depart != null ? "domaine" : _awakeningOverlay != null ? "eveil" :
                    _mapOverlay != null ? "carte" : _relicOverlay != null ? "relique" :
                    page.Q(className: "summary") != null ? "bilan" :
                    page.Q<Button>(className: "readyButton") != null ? "preparation" : "evenement";
                var currentEvent = Find("eventChoice");
                bool newEvent = screen == "evenement" && lastEvent != currentEvent;
                lastEvent = currentEvent;
                if (screen != _autoScreen || lastRound != State.Round || lastSeat != Me || newEvent)
                {
                    if (screen != _autoScreen || lastRound != State.Round || lastSeat != Me) _progress = now;
                    lastRound = State.Round;
                    lastSeat = Me;
                    _autoScreen = screen;
                    _report.Screen(screen, State, AutoSeat, screen == "bilan" ? _combatRound : State.Round);
                    if (screen == "evenement")
                        _report.Log("événement", page.Q<Label>(className: "title")?.text ?? VisitFlow.Current(_session.Run.Engine, State).ToString(), State, AutoSeat);
                    if (screen != "preparation") AutoCapture(screen == "bilan" && State.Phase != RunPhase.Preparation ? "fin" : screen);
                }
                switch (screen)
                {
                    case "domaine": Submit(depart); break;
                    case "carte":
                        if (!_routePicked && Pick("mapRoom") is Button room)
                        {
                            _routePicked = true;
                            Submit(room);
                        }
                        else
                        {
                            _routePicked = false;
                            Submit(Find("routeConfirm"));
                        }
                        break;
                    case "bilan":
                        var combat = _session.Run.Combat;
                        int hp = combat.Units.Where(u => u.Side == CombatSide.Player).Sum(u => Math.Max(0, u.FinalHealth));
                        var roomName = VisitFlow.RoomName(State.History.Rounds.Last().Room);
                        _report.Log("combat", roomName + " · " + combat.Outcome + " · PV alliés " + hp, State, Me,
                            _combatSeconds, _autoNormal, _combatRound, combat.Outcome.ToString(), hp);
                        if (State.Phase is RunPhase.Won or RunPhase.Lost) yield break;
                        Submit(Find("primary"));
                        break;
                    case "eveil": Submit(Pick("awakeningCard")); break;
                    case "relique":
                        if (Player.Chest.Count >= RunEngine.ChestSize && Find("later") != null)
                            Submit(Find("later"));
                        else Submit(Find("primary") ?? Pick("relicCard") ?? Find("later"));
                        break;
                    case "evenement":
                        if (buttons.Any(b => b.ClassListContains("selected") && b.ClassListContains("relicCard")))
                            Submit(Find("primary"));
                        else Submit(Pick("relicCard") ?? Pick("eventChoice") ??
                            buttons.FirstOrDefault(b => b.text is "Partir" or "Continuer"));
                        break;
                    case "preparation":
                        if (!_prepared)
                        {
                            _prepared = true;
                            _rolls = 1 + _bot.Pick(3);
                            AutoCapture("preparation");
                        }
                        if (EquipFromChest()) break;
                        if (Player.RelicPending)
                        {
                            if (Player.Chest.Count >= RunEngine.ChestSize)
                            {
                                var spare = Player.Chest.FirstOrDefault(x => x.Definition.Rarity != ItemRarity.Starter);
                                if (spare == null) throw new InvalidOperationException("Malle pleine");
                                Send(Command.DiscardItem(Me, State.Round, spare.InstanceId));
                            }
                            else ShowRelicChoice();
                            break;
                        }
                        if (Find("readyButton") == null && RunEngine.PendingAwakenings(Player).Count == 0)
                            throw new InvalidOperationException("Bouton introuvable ou désactivé · Prêt");
                        AutoPrepare();
                        if (_replay != null)
                        {
                            _combatRound = State.Round;
                            _combatStart = Time.realtimeSinceStartupAsDouble;
                            _autoNormal = 0;
                            _mid = _endCaptured = false;
                            _autoScreen = "combat";
                            _report.Screen("combat", State, Me);
                            for (int j = 0; j < players; j++)
                                if (_bot.Pick(4) == 0)
                                {
                                    RequestHold(j);
                                    if (State.Players[j].HoldFrom > 0) _report.Log("ultime", "retenue", State, j);
                                }
                        }
                        break;
                }
            }
        }

        private void Submit(Button button)
        {
            if (button == null) throw new InvalidOperationException("Bouton introuvable · " + _autoScreen);
            string label = string.IsNullOrEmpty(button.text) ? button.Q<Label>()?.text ?? button.name : button.text;
            _report.Log("choix", _autoScreen + " · " + label, State, AutoSeat);
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        private void LogCommand(Command cmd, CommandResult result)
        {
            if (result.Success) _progress = Time.realtimeSinceStartupAsDouble;
            var unit = State.Players[cmd.PlayerId].Units.Find(u => u.InstanceId == cmd.UnitId);
            string action = cmd.Kind switch
            {
                CommandKind.BuyUnit => $"Achat {cmd.ExpectedUnitId} · offre {cmd.Slot}",
                CommandKind.MoveUnit => $"Placement {unit?.Id} #{cmd.UnitId} · {cmd.Row} {cmd.Column}",
                CommandKind.ResolveMystery => $"Mystère · J1 {cmd.Slot} · J2 {cmd.Column}",
                CommandKind.EquipItem => $"Objet #{cmd.ItemId} sur {unit?.Id} #{cmd.UnitId}",
                _ => $"{cmd.Kind} · {cmd.Slot}"
            };
            // Un désaccord de vote local rouvre les choix pour les deux joueurs.
            string refusal = cmd.Kind == CommandKind.ResolveMystery ? "refus" : "erreur";
            _report.Log(result.Success ? "commande" : refusal, result.Success ? action : action + " · " + result.Error,
                State, cmd.PlayerId, round: cmd.Round);
            if (result.Success)
                foreach (var f in result.Fusions)
                    _report.Log("fusion", $"unité {f.InstanceId} · {f.Stars} étoiles", State, cmd.PlayerId);
        }

        private bool EquipFromChest()
        {
            foreach (var item in Player.Chest)
            {
                var target = Player.Units.FirstOrDefault(u => !u.OnBench && u.Equipped(item.Definition.Slot) == null);
                if (target == null) continue;
                Send(Command.EquipItem(Me, State.Round, item.InstanceId, target.InstanceId));
                return true;
            }
            return false;
        }

        private void AutoPrepare()
        {
            int round = State.Round;
            if (RunEngine.PendingAwakenings(Player).Count > 0) { OpenPendingAwakening(); return; }
            var recruit = Player.Units.Where(u => u.OnBench).OrderByDescending(u => u.Stars).FirstOrDefault();
            if (recruit != null && Deployed < Capacity)
            {
                var row = DataFor(recruit.Id).RecommendedRow;
                int width = RunEngine.ColumnsPerPlayer;
                int start = _bot.Pick(width);
                for (int i = 0; i < width * 2; i++)
                {
                    if (i == width) row = row == BoardRow.Front ? BoardRow.Back : BoardRow.Front;
                    int col = Me * width + (start + i) % width;
                    if (Player.Units.Any(u => !u.OnBench && u.Row == row && u.Column == col)) continue;
                    Send(Command.Move(Me, round, recruit.InstanceId, col, row));
                    return;
                }
            }
            if (Deployed >= Capacity && Player.Rank < _session.Run.Engine.MaxRank && Player.Lueurs >= Player.UpgradeCost)
            {
                Send(Command.LevelUpOutpost(Me, round));
                return;
            }
            int best = -1, score = int.MinValue;
            for (int i = 0; i < Player.Offers.Length; i++)
            {
                string id = Player.Offers[i];
                if (string.IsNullOrEmpty(id)) continue;
                int cost = _session.Run.Engine.UnitPrice(State, Player, id);
                if (PurchaseError(id, cost) != CommandError.None) continue;
                int copies = RunEngine.OwnedCopies(Player, id);
                if (copies == 0 && Deployed + Bench >= Capacity && RunEngine.OwnedCopies(Player, id, 2) == 0) continue;
                var data = DataFor(id);
                int allies = Player.Units.Count(u => DataFor(u.Id).Race == data.Race || DataFor(u.Id).Element == data.Element);
                int value = _bot.Score(copies, allies, cost, data.Cost);
                if (value > score) { best = i; score = value; }
            }
            if (best >= 0) { Send(Command.Buy(Me, round, best, Player.Offers[best])); return; }
            if (_rolls-- > 0 && Player.Lueurs >= Player.RerollPrice + 1 && Player.Locked.Any(x => !x))
            {
                Send(Command.Reroll(Me, round));
                return;
            }
            _prepared = false;
            Send(Command.Ready(Me, round));
        }

        private void AutoCapture(string name)
        {
            var previous = RenderTexture.active;
            Texture2D texture = null;
            try
            {
                if (!Application.isBatchMode) texture = ScreenCapture.CaptureScreenshotAsTexture();
                else
                {
                    RenderTexture.active = _panel.targetTexture;
                    texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    texture.Apply();
                }
                int round = _autoScreen == "bilan" ? _combatRound : State.Round;
                string file = $"{++_shotNumber:D3}-M{round:D2}-J{AutoSeat + 1}-{name}.png";
                File.WriteAllBytes(Path.Combine(_report.Folder, file), texture.EncodeToPNG());
                _report.Log("capture", file, State, AutoSeat, round: round);
            }
            finally { RenderTexture.active = previous; if (texture != null) Destroy(texture); }
        }
    }
}
