using static RogueLikeGame.UI.UiText;
using System;
using System.Linq;
using System.Threading;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;

namespace RogueLikeGame.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class PrototypeGameController : MonoBehaviour
    {
        [SerializeField] private GameDatabase _database;
        [SerializeField] private StyleSheet _styles;
        private const ulong ReferenceSeed = 17UL;

        // Une seule instance par contrôleur. Les callbacks relisent la partie active après un redémarrage.
        private sealed class ScreenState
        {
            public SoloRun Run;
            public VisualElement Page;
            public RunUnit Selected;
        }

        private readonly ScreenState _session = new ScreenState();
        private Label _notice;
        public RunState State => _session.Run?.State;
        private PlayerState Player => _session.Run.Player;
        private int Me => _session.Run.Seat;

        public void Configure(GameDatabase database, StyleSheet styles)
        {
            _database = database;
            _styles = styles;
        }

        private PrototypeAudio _audio;
        private static bool _traceBoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void BeforeScene()
        {
            _traceBoot = false;
            // Une perte de focus peut suspendre le Player dès la première trame,
            // avant le lancement différé de Shots. Le délai temps réel continue alors à courir.
            var args = Environment.GetCommandLineArgs();
            _shotFolder = ShotFolder(args);
            _autoCamp = _shotFolder == null && args.Contains("-autoplay") ? CampProfile.New() : null;
            if (_shotFolder != null || _autoCamp != null) Application.runInBackground = true;
            StopWatchdog();
            Application.quitting -= StopWatchdog;
            _watchdog = new BootWatchdog();
            Application.quitting += StopWatchdog;
            Boot("BeforeSceneLoad");
            _watchdog.Start();
        }

        internal static void Boot(string step)
        {
            _watchdog?.Mark(step);
            if (!_traceBoot) return;
            Debug.Log($"[Boot] {DateTime.UtcNow:O} {step}");
        }

        private static BootWatchdog _watchdog;

        private static void StopWatchdog()
        {
            _watchdog?.Stop();
            _watchdog = null;
        }

        private sealed class BootWatchdog
        {
            private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
            private readonly string _path = System.IO.Path.Combine(Application.persistentDataPath, "Gel.log");
            private volatile bool _stopped;
            private long _lastFrame;
            private int _frames;
            private volatile string[] _checkpoint;
            private volatile bool _focused = Application.isFocused;
            private readonly bool _background = Application.runInBackground;
            private volatile string _resize;

            public void Focus(bool focused) => _focused = focused;
            public void RepeatedResize(VisualElement element, GeometryChangedEvent change)
            {
                if (_resize != null) return;
                string id = string.IsNullOrEmpty(element.name)
                    ? string.Join(".", element.GetClasses()) : element.name;
                _resize = $"{element.GetType().Name} [{id}] {change.oldRect.size} → {change.newRect.size}";
            }

            public void Mark(string step)
            {
                // Capture coopérative sur le principal, jamais une pile du thread de surveillance.
                _checkpoint = new[] { step, _traceBoot ? new System.Diagnostics.StackTrace(1, true).ToString() : null };
            }

            public void Frame()
            {
                _resize = null;
                Interlocked.Exchange(ref _lastFrame, _clock.ElapsedMilliseconds);
                Interlocked.Increment(ref _frames);
            }

            public void Start()
            {
                new Thread(Watch) { IsBackground = true, Name = "Boot watchdog" }.Start();
            }

            public void Stop() => _stopped = true;

            private void Watch()
            {
                bool startupLogged = false;
                int reported = -1;
                while (!_stopped)
                {
                    Thread.Sleep(200);
                    if (_stopped) return;
                    long now = _clock.ElapsedMilliseconds;
                    int frames = Volatile.Read(ref _frames);
                    bool blocked = now - Interlocked.Read(ref _lastFrame) >= 10000 && reported != frames;
                    if (!blocked && (startupLogged || now < 5000)) continue;
                    var point = _checkpoint;
                    string message = $"[Gel] {DateTime.UtcNow:O} trames={frames}, dernière étape [Boot] : {point[0]}";
                    message += $", focus={_focused}, arrière-plan={_background}";
                    var resize = _resize;
                    if (resize != null) message += $"\n[Gel] Redimensionnements répétés : {resize}";
                    startupLogged = true;
                    if (blocked)
                    {
                        reported = frames;
                        message += $"\n[Gel] trame bloquée depuis 10 s, dernière étape : {point[0]}";
                        if (point[1] != null) message +=
                            $"\nPile du principal au dernier jalon [Boot] :\n{point[1]}";
                    }
                    // Le thread de surveillance ne fait aucun appel au moteur.
                    try { System.IO.File.AppendAllText(_path, message + Environment.NewLine); }
                    catch (Exception error) { Console.Error.WriteLine($"{message} (Gel.log indisponible : {error.Message})"); }
                }
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            _watchdog?.Focus(focused);
            MuteOnBlur(focused);
        }

        private void Awake() => Boot("PrototypeGameController.Awake");
        private void OnEnable() => Boot("PrototypeGameController.OnEnable");

        private void Start()
        {
            Boot("Start / audio");
            _audio = new PrototypeAudio(gameObject);
            Boot("UIDocument / racine");
            var root = GetComponent<UIDocument>().rootVisualElement;
            Boot("UI Toolkit / styles");
            root.styleSheets.Add(_styles);
            root.AddToClassList("night");
            // Les boutons créés après le chargement (carte, Domaine et fenêtres) passent aussi ici.
            if (!Application.isMobilePlatform)
            {
                root.RegisterCallback<MouseEnterEvent>(e =>
                {
                    if (e.target is not Button button || !button.enabledInHierarchy) return;
                    _audio.Play(Sound.UiHover);
                    if (_reduced || button.childCount != 0 || string.IsNullOrEmpty(button.text)) return;
                    // .hoverLift agrandit de 2,5 % autour du centre. Garder le zoom dans les marges.
                    var style = button.resolvedStyle;
                    const float growthPerSide = .025f / 2;
                    if (button.layout.width * growthPerSide <= Mathf.Min(style.marginLeft, style.marginRight) &&
                        button.layout.height * growthPerSide <= Mathf.Min(style.marginTop, style.marginBottom))
                        button.AddToClassList("hoverLift");
                }, TrickleDown.TrickleDown);
                root.RegisterCallback<MouseLeaveEvent>(e =>
                {
                    if (e.target is Button button) button.RemoveFromClassList("hoverLift");
                }, TrickleDown.TrickleDown);
            }

            Boot("SetupPage");
            SetupPage(root);
            Boot("CreateRun");
            CreateRun(ReferenceSeed);
            Boot("Title / musique");
            Title();
#if !MANOR_DEMO
            AutoOnline(Environment.GetCommandLineArgs());
#endif
            Boot("Fin de Start");
        }

        private void Restart(ulong seed)
        {
            CreateRun(seed, State.Players.Length);
            Prepare();
        }

        // La scène peut encore référencer la base à sept rounds avant régénération dans l’éditeur.
        private readonly System.Collections.Generic.List<ScriptableObject> _temporaryData = new();

        private void CreateRun(ulong seed, int players = 1, bool pactShot = false, int onlineSeat = -1, bool? forceDiscovery = null, int shotRelicPool = 0, bool handshake = false, bool demoShot = false)
        {
            _speed = _options.Speed;
            _lesson = players == 1 && PlayerPrefs.GetInt(TutorialKey) == 0 ? Lesson.Buy : Lesson.Off;
            _retry = false;
            ResetDiscoveryQueue();
            _announcedOaths.Clear();

            ClearMotion();
            _session.Selected = null;
            _replay = null;
            _synergyReached.Clear();
            _synergyPrimed = false;
            ClearItem(false);
            _relicPromptRound = 0;
            _pendingLoot = default;
            _merchantPromptRound = 0;
            _mapPromptRound = 0;
            _database = PrototypeManor.WithLongEntries(_database, _temporaryData);
            var rival = new RivalSettings(id => DataFor(id).ToDefinition());
            var profile = _shooting ? null : ReadCamp();
            bool guest = onlineSeat == 1;
            int threat = onlineSeat >= 0 && !handshake ? _peer.Threat : guest ? 0 : profile?.Threat ?? 0;
            bool discovery = forceDiscovery ?? (players == 1 && !pactShot && !guest && profile != null && profile.UseDiscovery(players, threat));
            int relicPool = _shooting ? shotRelicPool : players == 2 ? RunEngine.TotalRelics : profile?.RelicPool ?? 3;
            int enginePool = _shooting ? RunEngine.DefaultEnginePool(shotRelicPool) : players == 2 ? RunEngine.TotalEngineItems : profile?.EngineItemPool ?? 2;
            // Les deux pairs comparent le catalogue commun avant d’exclure les deux titulaires.
            var first = handshake ? default : onlineSeat >= 0 ? _peer.HostTree : profile?.RunTree ?? default;
            HeroTree? second = null;
            if (players == 2)
            {
                int partner = _partnerHero == first.Hero || profile?.Available(_partnerHero) != true
                    ? (first.Hero == 0 ? 4 : 0) : _partnerHero;
                second = handshake ? new HeroTree { Hero = 1 } : onlineSeat >= 0 ? _peer.GuestTree :
                    profile?.ForHero(partner) ?? new HeroTree { Hero = partner };
            }
            _session.Run = new SoloRun(PrototypeManor.CreateEngine(_database, _shooting && demoShot ? 14 : ExpeditionRounds, rival,
                first.Hero, second?.Hero), seed,
                round => PrototypeManor.Enemies(_database, round), players, pactShot ? 2 : 0, threat, discovery,
                relicPool, enginePool,
                onlineSeat >= 0 && !handshake ? _peer.StarsVariant : _options.StarsVariant,
                onlineSeat >= 0 && !handshake ? _peer.RetryVariant : _options.RetryVariant,
                legacyRotation: onlineSeat >= 0 && !handshake && _peer.LegacyRotation);
            if (onlineSeat >= 0) _session.Run.Seat = onlineSeat;
            RunEngine.ApplyTree(State, 0, first);
            if (second.HasValue) RunEngine.ApplyTree(State, 1, second.Value);
        }

        private static T Add<T>(VisualElement parent, T child, string classes) where T : VisualElement
        {
            foreach (string name in classes.Split(' ')) child.AddToClassList(name);
            parent.Add(child);
            return child;
        }

        private static VisualElement Box(VisualElement parent, string classes) =>
            Add(parent, new VisualElement(), classes);
        private static void ScrollOnFocus(ScrollView scroll)
        {
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            scroll.RegisterCallback<FocusInEvent>(e =>
            {
                if (e.target is VisualElement control && scroll.contentContainer.Contains(control) &&
                    control != scroll.contentContainer)
                    scroll.ScrollTo(control);
            });
        }

        private VisualElement KitWindow(VisualElement parent, string classes)
        {
            if (!classes.Contains("optionsPanel"))
            {
                var scroll = Add(parent, new ScrollView(), "windowScroll");
                scroll.contentContainer.style.alignItems = Align.Center;
                scroll.contentContainer.style.flexGrow = 1;
                ScrollOnFocus(scroll);
                parent = scroll;
            }
            var window = Box(parent, classes);
            Box(window, "kitArch").pickingMode = PickingMode.Ignore;
            return window;
        }

        private static Label Text(VisualElement parent, string text, string classes = "copy") =>
            Add(parent, new Label(text), classes);
        private Button Click(VisualElement parent, string text, Action action, string classes = "grow", bool quiet = false)
        {
            var button = Add(parent, new Button(() => { if (!quiet) _audio.Play(Sound.UiClick); action(); })
                { text = text }, "action " + classes);
            if (button.ClassListContains("choice")) button.AddToClassList("secondary");
            return button;
        }

        // L'ordonnanceur UI Toolkit suspend automatiquement les éléments détachés.
        private void AnimateUi(VisualElement owner, float duration, Action<float> draw, float delay = 0, Func<bool> skip = null)
        {
            if (_reduced || _shooting) { draw(1); return; }
            float start = Time.unscaledTime + delay;
            draw(0);
            IVisualElementScheduledItem timer = null;
            timer = owner.schedule.Execute(() =>
            {
                float t = skip?.Invoke() == true ? 1 : Mathf.Clamp01((Time.unscaledTime - start) / duration);
                draw(t);
                if (t >= 1) timer.Pause();
            }).Every(16);
        }

        private void SeedControls(VisualElement menu)
        {
            var row = Box(menu, "row menuSeed");
            Text(row, "Graine · " + State.Seed, "grow center");
            Button copy = null;
            copy = Click(row, "Copier", () =>
            {
                GUIUtility.systemCopyBuffer = State.Seed.ToString();
                copy.text = "Copiée";
            }, "copySeed");
            Click(menu, "Recommencer", () =>
            {
                var panel = MenuPanel(PreparationMenu);
                Text(panel, "Graine ou billet compatible", "detail center");
                var input = Add(panel, new TextField { value = State.Seed.ToString(), maxLength = 128 }, "restartSeed");
                var error = Text(panel, "", "error");
                MenuCancel(panel);
                Click(panel, "Recommencer", () =>
                {
                    if (!ulong.TryParse(input.value, out ulong value) && !State.Ticket.TryReadSeed(input.value, out value))
                    {
                        error.text = T("ui.hud.seed_invalid");
                        return;
                    }
                    CloseRelic();
                    ForgetSave();
                    Restart(value);
                }, "restart");
            }, "restart");
        }

        private void Header(bool preparing = false)
        {
            ClearPage();
            _upkeep = null;
            _banner = Box(_session.Page, "roundPlate");
            SetupOrder(preparing);
            var hud = Box(_session.Page, "row resources");
            if (preparing)
            {
                var strip = Box(hud, "row resourceStrip");
                var veil = Box(strip, "hudChip");
                Icon(veil, "Veil");
                veil.Add(HudControls.Number(State.Veil.ToString()));
                var money = Box(strip, "hudChip purse");
                Icon(money, "Light");
                money.Add(_wallet = HudControls.Number(""));
                _upkeep = Box(hud, "hudChip upkeep");
                _upkeep.Add(_upkeepLabel = HudControls.Number(""));
                Tooltip(_upkeep, true, false, () => Text(_tip, T("ui.hud.upkeep",
                    RunEngine.UpkeepUnits(State, Player), RivalTables.DuoUpkeep, RivalTables.ProtectedIncome), "detail"));
                Tooltip(strip, true, false, () => Text(_tip, T("ui.hud.veil", State.Veil) + " · " +
                    T("ui.hud.lueurs", Player.Lueurs) + "\n" + T("ui.glossary"), "detail wrap"));
                _forecastHelp = _autoCamp == null && !_shooting && PlayerPrefs.GetInt(ForecastSeenKey) == 0;
            }
            else if (LowVeil)
            {
                var warning = Box(hud, "row hudChip");
                if (!_mobile) Icon(warning, "Veil");
                var alert = Text(warning, $"Voile bas · {State.Veil}", _mobile ? "gold center wrap" : "gold");
                if (_mobile) alert.style.width = 56;
            }
            if (preparing && State.Rival != null && State.Round < _session.Run.Engine.FinalRound)
            {
                var mapButton = Click(hud, "Carte", OpenMap, "hudButton mapToggle", quiet: true);
                mapButton.tooltip = "Carte du manoir : choisir la prochaine salle";
            }
            _expeditionHud = Box(hud, "row");
            RefreshExpedition();
            OathButton(hud);
            _menuButton = Click(hud, "", PreparationMenu, "menuToggle");
            Glyph(_menuButton, "menu", 3);
            _menuButton.tooltip = "Menu";
        }

        // Sous le titre du round : la ligne des ressources est pleine en 720p.
        private void HeroProgress(VisualElement parent)
        {
            var hero = Box(parent, "heroProgress");
            bool max = State.HeroXp == RunState.MaxHeroXp;
            _heroLevel = Text(hero, HeroLevelText(), "heroLevel");
            var track = Box(hero, "heroTrack");
            Box(track, "heroFill").style.width = Length.Percent(max ? 100 : 100f * (State.HeroXp % RunState.LevelCost) / RunState.LevelCost);
            Tooltip(hero, true, false, () => Text(_tip, $"{Heroes.Name(Player.Tree.Hero)} · niveau {State.HeroLevel} · {(State.HeroXp == RunState.MaxHeroXp ? "MAX" : $"{State.HeroXp % RunState.LevelCost}/{RunState.LevelCost} XP")}\nXP par combat · 1 normale, 2 en élite, 3 contre un boss.\n{NextLevel(Me)}", "detail wrap"));
        }

        private string NextLevel(int seat, bool levelHere = false)
        {
            var tree = State.Players[seat].Tree;
            string name = Heroes.Name(tree.Hero);
            if (State.HeroXp == RunState.MaxHeroXp) return $"{name} · niveau maximum";
            int missing = RunState.LevelCost - State.HeroXp % RunState.LevelCost;
            string ult = tree.Hero == 0 && tree.Choice4 == 0 ? ", Ultime +2" : "";
            int gain = RunEngine.HeroGrowth(Heroes.Id(tree.Hero), State.HeroLevel + 1)
                - RunEngine.HeroGrowth(Heroes.Id(tree.Hero), State.HeroLevel);
            string when = levelHere ? "après ce combat" : $"dans {missing} XP";
            return $"{name} · niveau {State.HeroLevel + 1} {when} · +{gain} % PV/ATQ{ult}";
        }

        private string HeroLevelText()
        {
            // XP détaillée dans l'info-bulle : la ligne du haut est pleine en 720p.
            string level = T(_mobile && State.Determination > 0 ? "ui.hero.short" :
                State.HeroXp == RunState.MaxHeroXp ? "ui.hero.max" : "ui.hero.level", State.HeroLevel);
            return State.Players.Length == 2 ? T("ui.team.seat", Me + 1, level) : level;
        }

        private Label _wallet, _upkeepLabel, _heroLevel;
        private VisualElement _upkeep;
        private VisualElement _banner, _allies, _shop, _enemies, _guide, _reserve;
        private int Bench => Player.Units.Count(x => x.OnBench);
        private int Deployed => Player.Units.Count(x => !x.OnBench && !x.Hero);
        private Step Current => Preparation.Guide(Bench, Deployed, _session.Selected?.OnBench == true, Capacity);

        private void Banner()
        {
            _banner.Clear();
            if (_heroLevel != null) _heroLevel.text = HeroLevelText();
            _banner.EnableInClassList("lessonPlate", _lesson != Lesson.Off && _banner.ClassListContains("roundPlate"));
            if (_mobile)
            {
                _forecast.style.display = (_lesson == Lesson.Off || _replay != null) && (_replay == null || _bossId < 0) ? DisplayStyle.Flex : DisplayStyle.None;
                _banner.EnableInClassList("combatLesson", _replay != null && _lesson != Lesson.Off);
            }
            if (_lesson != Lesson.Off) Bubble(_banner);
            else if (_banner.ClassListContains("roundPlate"))
            {
                var title = Box(_banner, "row");
                if (!_mobile) Text(title, "Round", "title");
                title.Add(HudControls.Number($"{State.Round}/{_session.Run.Engine.FinalRound}"));
                HeroProgress(title);
                if (State.Determination > 0)
                {
                    var flame = Box(title, "row");
                    EffectIconElement(flame, EffectKind.Burn, 16);
                    Text(flame, $"×{State.Determination / 8}", "gold");
                    flame.tooltip = $"Détermination du Rempart · +{State.Determination} % ATQ et PV max pour tous les alliés. +8 % par échec, maximum 24 %, jusqu’au prochain round.";
                }
                if (State.Phase == RunPhase.Preparation && State.Rival != null)
                {
                    var engine = _session.Run.Engine;
                    string here = VisitFlow.RoomName(VisitFlow.Current(engine, State));
                    string next = VisitFlow.Destination(engine, State);
                    if (next != null && _session.Run.Remote && !State.Rival.DoorAgreed) next = UiText.T("ui.route.pending");
                    Text(_banner, next == null ? here : UiText.T("ui.route.next", here, next), "routeLabel");
                    return;
                }
                if (_mobile) return;
                string room = CurrentScene == ManorScene.Salon ? (State.Attempt == 0 ? "Manoir des Haukke" : "Salon") :
                    CurrentScene == ManorScene.Bibliotheque ? "Bibliothèque" : "Crypte";
                Text(_banner, $"Acte {_session.Run.Engine.Plan[State.Round].Act} · {room}" +
                    (State.Attempt == 0 ? "" : $" · Essai {State.Attempt + 1}"), "roomLabel");
            }
        }

        private void UpdateHud()
        {
            RefreshExpedition();
            _wallet.text = Player.Lueurs.ToString();
            AnnounceOaths();
            if (_upkeep == null) return;
            int cost = RunEngine.UpkeepCost(State, Player);
            _upkeep.style.display = cost > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _upkeepLabel.text = "★★★ −" + cost;
        }

        private void Send(Command command)
        {
            ClearItem(false);
            NoteFusionSources(command);
            if (command.Kind == CommandKind.Ready) RememberStock();
            var result = _session.Run.Send(command);
            if (_report != null) LogCommand(command, result);
            if (result.Code == CommandError.Pending)
            {
                if (command.Kind == CommandKind.Ready) _session.Page.SetEnabled(false);
                return;
            }
            AfterSend(command, result);
        }

        /// <summary>Suite d'une commande du joueur local, appliquée tout de suite ou revenue de l'hôte (#106).</summary>
        private void AfterSend(Command command, CommandResult result)
        {
            if (_mapBeforePreparation && command.Kind == CommandKind.ChooseDoor)
            {
                if (result.Success) _audio.CommandSound(command.Kind);
                else _audio.Play(Sound.ShopDenied);
                return;
            }
            if (!result.Success)
            {
                if (command.Kind is CommandKind.MoveUnit or CommandKind.PlaceUnit)
                {
                    _session.Selected = null;
                    RefreshPreparation(false);
                }
                _audio.Play(Sound.ShopDenied);
                if (command.Kind == CommandKind.BuyUnit && command.Slot >= 0 && command.Slot < _offerCards.Length)
                {
                    HideTip();
                    ShopFeedback(_offerCards[command.Slot], result.Code == CommandError.ChestFull
                        ? result.Error : Preparation.Error(result.Code));
                    return;
                }
                _notice.text = result.Code is CommandError.ChestFull or CommandError.Item or CommandError.ItemSlot
                    or CommandError.Ally or CommandError.Relic ? result.Error : Preparation.Error(result.Code);
                return;
            }
            if (command.Kind == CommandKind.Ready && State.Round != command.Round)
            {
                if (!_session.Run.Remote) _session.Run.Seat = 0;
                EnterPreparation();
                return;
            }
            Vector2? purchase = command.Kind == CommandKind.BuyUnit && command.Slot >= 0 &&
                command.Slot < _offerCards.Length ? _offerCards[command.Slot]?.worldBound.center : null;
            int fusionStars = result.Fusions.Count > 0 ? result.Fusions.Max(f => f.Stars) : 0;
            _audio.CommandSound(command.Kind, fusionStars);
            if (command.Kind == CommandKind.ToggleLock)
                _audio.Play(Player.Locked[command.Slot] ? Sound.ShopLock : Sound.ShopUnlock);
            _readyConfirmation = default;
            _session.Selected = null;
            if (command.Kind == CommandKind.BuyUnit)
            {
                int id = result.Fusions.Count > 0 ? result.Fusions.Last().InstanceId : result.CreatedInstanceIds.First();
                _session.Selected = Player.Units.Find(x => x.InstanceId == id);
                _retry = false;
            }
            if (command.Kind == CommandKind.SellUnit && Current == Step.Buy) _retry = true;
            // Duo même écran : après « Prêt », l'écran passe à l'autre joueur ; le combat revient au joueur 1 (#106).
            bool handover = false;
            if (command.Kind == CommandKind.Ready && !_session.Run.Remote)
            {
                if (State.Phase == RunPhase.Combat) _session.Run.Seat = 0;
                else if (State.Players.Length == 2 && !State.Players[1 - Me].Ready)
                {
                    _session.Run.Seat = 1 - Me;
                    handover = true;
                }
            }
            if (_partnerGone)
            {
                CoverAbsentPartner();
                if (command.Round != State.Round) { EnterPreparation(); return; }
            }
            if (State.Phase == RunPhase.Combat) BeginReplay();
            else
            {
                if (command.Kind == CommandKind.MoveUnit && !command.ToBench)
                {
                    _dropId = command.UnitId;
                    _dropTime = Time.unscaledTime;
                }
                RefreshPreparation(command.Kind != CommandKind.EquipRelic && command.Kind != CommandKind.ChooseRelic);
                if (command.Kind == CommandKind.LevelUpOutpost)
                    _shop.Query<Button>(className: "marketAction").ToList().Last().Focus();
                if (command.Kind == CommandKind.BuyUnit && _session.Selected?.OnBench == true)
                    _unitCells.Find(x => x.unit == _session.Selected).cell?.Focus();
                if (command.Kind == CommandKind.ToggleLock)
                {
                    var card = _offerCards[command.Slot];
                    ShopFeedback(card, T(Player.Locked[command.Slot] ? "ui.shop.held" : "ui.shop.released"));
                    card.Q<Button>(className: _mobile ? "buySurface" : "padlock")?.Focus();
                }
                if (result.Fusions.Count > 0) PlayFusion(result.Fusions.Last());
                else if (purchase.HasValue && _session.Selected?.OnBench == true)
                    FlyPurchase(purchase.Value, _session.Selected.InstanceId);
                if (_session.Run.Remote && Player.Ready) _session.Page.SetEnabled(false);
                if (handover) _notice.text = T("ui.team.handover", Me + 1);
                if (command.Kind == CommandKind.ChooseLoot) PlaceLoot();
            }
        }

        private UnitData DataFor(string id) => (UnitData)_database.FindById(id);
        private static string Stars(int stars) => stars > 1 ? " " + T("ui.stars", stars) : "";
        private void Badge(VisualElement parent, UnitDefinition unit, CombatReplay.Piece piece = null,
            int instanceId = 0)
        {
            if (Portrait(parent, unit.Id, piece, instanceId)) return;
            Text(parent, Initials(unit.Name), "badge");
        }

        private ManorScene CurrentScene => ManorScenes.SceneFor(State.Round, _session.Run.Engine.FinalRound);

        private void EnterPreparation()
        {
            if (StartVisit(true)) return;
            var next = CurrentScene;
            if (_reduced || _shooting || next == _scene || next == ManorScene.Salon)
                PrepareAt(next);
            else
                StartCoroutine(ChangeRoom(next));
        }

        private System.Collections.IEnumerator ChangeRoom(ManorScene next)
        {
            int generation = _onlineScreenGeneration;
            var veil = Box(_decor.parent, "roomFade");
            _session.Page.SetEnabled(false);
            HideTip();
            try
            {
                float start = Time.unscaledTime;
                while (Time.unscaledTime - start < .6f)
                {
                    veil.style.opacity = (Time.unscaledTime - start) / .6f;
                    yield return null;
                }
                if (generation != _onlineScreenGeneration) yield break;
                veil.style.opacity = 1;
                Text(veil, next == ManorScene.Bibliotheque ? "La Bibliothèque" : "La Crypte", "roomTitle");
                PrepareAt(next, deferPrompt: true);
                yield return new WaitForSecondsRealtime(.8f);
                start = Time.unscaledTime;
                while (Time.unscaledTime - start < .6f)
                {
                    veil.style.opacity = 1 - (Time.unscaledTime - start) / .6f;
                    yield return null;
                }
            }
            finally
            {
                veil.RemoveFromHierarchy();
                if (generation == _onlineScreenGeneration) _session.Page.SetEnabled(true);
            }
            if (generation == _onlineScreenGeneration && _guide?.panel != null) FocusPreparation();
        }

        private void Prepare()
        {
            if (!StartVisit(false)) PrepareAt(CurrentScene);
        }

        private void PrepareAt(ManorScene scene, bool deferPrompt = false) => PreparationScreen.Show(this, scene, deferPrompt);

        private static class PreparationScreen
        {
            public static void Show(PrototypeGameController ui, ManorScene scene, bool deferPrompt)
            {
                ui._audio.Act = ui.CurrentAct;
                ui._audio.Theme(Sound.Preparation);
                ui.Header(true);
                ui.SelectDecor(scene);
                var main = Box(ui._session.Page, "row main");
                ui.Families(ui._session.Page);
                ui._reserve = Box(ui._session.Page, "stockPanel");
                ui._reserve.EnableInClassList("duoStock", ui.Columns > 5);
                var board = ui.Plateau(main, ui.Columns, preparation: true);
                ui._enemies = ui.Camp(board, "preview");
                ui._currentEnemies = ui._session.Run.Enemies.ToArray();
                ui._enemyTiles.Clear();
                foreach (int i in DepthOrder(ui.Columns))
                {
                    foreach (var rank in Ranks)
                    {
                        var enemy = ui.EnemyAt(rank, i);
                        var cell = ui.Tile(ui._enemies, true, rank, i, "watch");
                        ui._enemyTiles[(rank, i)] = cell;
                        if (enemy.Placement == null)
                        {
                            ui.EmptyTerrainTip(cell);
                            continue;
                        }
                        var unit = enemy.Placement.Definition;
                        ui.Badge(cell, unit, instanceId: -1 - 2 * i - (int)rank);
                        if (unit.Stars > 1)
                        {
                            var marks = Box(cell, "unitMarks");
                            marks.pickingMode = PickingMode.Ignore;
                            StarRow(marks, unit.Stars, 2);
                        }
                        ui.RivalDots(cell, enemy);
                        ui.Inspect(cell, unit, enemy: enemy, unitBubble: true,
                            onBubbleInspect: () => { if (ui._lesson == Lesson.Preview) ui.Observe(false); });
                    }
                }
                ui._allies = ui.Camp(board, "allies");
                ui.PrepareAim(board, ui._currentEnemies);
                ui._guide = Box(ui._session.Page, "readyGroup");
                ui._shop = Box(ui._session.Page, "row market");
                ui._saleTarget = Text(ui._session.Page, "", "saleOverlay");
                ui._saleTarget.pickingMode = PickingMode.Ignore;
                ui._rival = Box(ui._session.Page, "rivalDrawer");
                ui._drawerOpen = false;
                ui._rival.RegisterCallback<NavigationCancelEvent>(_ => ui.ShowRival(false));
                ui.RefreshPreparation(true);
                if (ui._session.Run.Remote && ui.Player.Ready)
                {
                    ui._session.Page.SetEnabled(false);
                    return;
                }
                if (!deferPrompt) ui.FocusPreparation();
            }
        }

        private void EmptyTerrainTip(VisualElement cell)
        {
            if (cell is RuneSlot tile && tile.Terrain != TerrainKind.None)
                Tooltip(cell, false, false, () => Text(_tip, "Effet actif tant que l’unité occupe la case.", "detail"));
        }

        private void FocusPreparation()
        {
            int offering = _session.Run.Remote ? (Player.RelicChoices.Length > 0 ? Me : -1)
                : Array.FindIndex(State.Players, p => p.RelicChoices.Length > 0);
            if (offering >= 0)
            {
                ShowVisit(Visit.Offering, offering);
                return;
            }
            int pending = Array.FindIndex(State.Players, p => p.Choices.Length > 0 && p.PactVote == 0);
            if (_session.Run.Remote) pending = Player.Choices.Length > 0 && Player.PactVote == 0 ? Me : -1;
            if (pending >= 0)
            {
                ShowPacts(pending);
                return;
            }
            FocusFirst();
            // La récompense de l'élite / Trésor s'ouvre d'elle-même une fois par round ; « Plus tard » la referme.
            if (Player.Loot.Count > 0 && _relicPromptRound != State.Round && !_shooting) ShowRelicChoice();
            // L'étal du Marchand s'ouvre d'elle-même une fois à l'entrée de la salle.
            else if (HasMerchantOffers && _merchantPromptRound != State.Round && !_shooting) ShowMerchant();
            // La carte s'ouvre d'elle-même une fois par round après une visite ou avant une bifurcation.
            else if (MapChoicePending && _mapPromptRound != State.Round && !_shooting)
            {
                _mapPromptRound = State.Round;
                OpenMap();
            }
        }

        private void RefreshPreparation(bool economy)
        {
            _cancelPlacement?.Invoke();
            _session.Selected = _session.Run.CurrentSelection(_session.Selected);
            ClearItem(false);
            HideTip();
            UpdateHud();
            _lesson = Preparation.Advance(_lesson, Current);
            bool guiding = _lesson != Lesson.Off;
            bool placing = _lesson == Lesson.Place;
            _allies.EnableInClassList("target", _lesson == Lesson.Ranks || placing);
            _allies.EnableInClassList("dim", guiding && !placing && _lesson != Lesson.Ranks);
            _enemies.EnableInClassList("dim", guiding && _lesson != Lesson.Preview);
            _shop.EnableInClassList("dim", guiding && (_lesson != Lesson.Buy || NoBudget));
            _guide.EnableInClassList("dim", guiding && !placing && _lesson != Lesson.Ready && !NoBudget);
            _enemies.EnableInClassList("target", _lesson == Lesson.Preview);
            _destinations.Clear();
            _moveTargets.Clear();
            _allyTiles.Clear();
            _unitCells.Clear();
            _allies.Clear();
            PruneUnitBubbles();
            foreach (int i in DepthOrder(Columns))
                foreach (var rank in Ranks) Slot(_allies, rank, i, false);
            var side = _guide;
            side.Clear();
            var active = NoBudget ? Step.Ready : Current;
            // Étapes en une ligne riche qui passe à la ligne entre les mots (l'étape en cours en or).
            string StepText(Step step)
            {
                string text = T(step == Step.Buy ? "ui.buy" : step == Step.Place ? "ui.place" : "ui.ready.button");
                return step == active ? "<color=#ffda83><b>" + text + "</b></color>" : text;
            }
            if (guiding && !_mobile)
                Text(side, string.Join(" › ", ((Step[])Enum.GetValues(typeof(Step))).Select(StepText)), "steps");
            if (State.Players.Length == 2)
            {
                var relay = Add(side, HudControls.ActionButton("", () => { _audio.Play(Sound.UiClick); Relay(Me); }), "relayOpen");
                if (_session.Run.Remote)
                {
                    bool agreement = State.Rival != null && !State.Rival.DoorAgreed;
                    string status = PartnerStatus(_partnerGone, agreement, State.Players[1 - Me].Ready, _mobile);
                    Text(relay, T("ui.online.relay"), "center");
                    Text(relay, status, "center wrap partnerStatus");
                }
                else
                {
                    int hero = Player.Tree.Hero;
                    var sprite = Resources.Load<Texture2D>($"PrototypeUnits/{Heroes.Id(hero)}_0")
                        ?? AnimationsFor(Heroes.Id(hero))?.animations.idle.Sample(0);
                    relay.AddToClassList("localRelay");
                    Add(relay, new Image { image = sprite, scaleMode = ScaleMode.ScaleToFit }, "seatPortrait");
                    Text(relay, T("ui.online.seat", Me + 1, Heroes.Name(hero)), "center wrap seatName");
                }
            }
            TeamLine(side);
            RefreshRival();
            _reserve.Clear();
            PruneUnitBubbles();
            var columns = Box(_reserve, "row stockColumns");
            var headings = _mobile ? Box(columns, "row stockTabs") : null;
            var units = Box(columns, "stockColumn");
            if (_session.Selected?.OnBench == true || placing) _benchFolded = false;
            var bench = StockPanel(units, headings, Bench, RunEngine.BenchSize, true);
            for (int i = 0; i < RunEngine.BenchSize; i++) Slot(bench, BoardRow.Front, i, true);
            RefreshSynergies();
            Forecast();
            Banner();
            Chest(Box(columns, "stockColumn"), headings);
            if (!Player.RelicPending && RunEngine.PendingAwakenings(Player).Count > 0)
            {
                var unit = RunEngine.PendingAwakenings(Player)[0];
                Click(_mobile ? _guide : _reserve, _mobile ? "Éveil" : T("ui.awakening.open", DataFor(unit.Id).DisplayName), () => ShowAwakening(unit), "pendingAwakening");
            }
            Drop(_shop, Sell);
            bool awakening = RunEngine.PendingAwakenings(Player).Count > 0;
            _notice = Text(side, _coverError != null ? "Ton allié absent ne peut pas se préparer. " + _coverError :
                Player.RelicPending ? T("error.relic_pending") : awakening ? T("error.awakening_pending") : "", "error prepNotice");
            if (_session.Run.Remote && State.Rival != null && !State.Rival.DoorAgreed &&
                State.Rival.DoorConfirmations == 3 && string.IsNullOrEmpty(_notice.text))
                _notice.text = $"Carte · Moi : salle {State.Rival.Votes[Me] + 1} · Allié : salle {State.Rival.Votes[1 - Me] + 1}";
            var ready = Click(side, "", PressReady, "primary readyButton", quiet: true);
            string caption = Player.Ready ? T(_session.Run.Remote ? "ui.online.mine" : "ui.ready.wait") :
                _session.Run.Remote && State.Rival != null && !State.Rival.DoorAgreed ? T("ui.ready.door") :
                VisitFlow.ActionLabel(_session.Run.Engine, State);
            Text(ready, caption, "readyCaption");
            if (_readyConfirmation.player == Player && _readyConfirmation.round == State.Round &&
                _readyConfirmation.warning == ReadyWarning() && string.IsNullOrEmpty(_notice.text))
                ShowReadyWarning(_readyConfirmation.warning);
            else _readyConfirmation = default;
            ready.SetEnabled(!Player.Ready && !Player.RelicPending && !awakening && (_lesson == Lesson.Off || _lesson == Lesson.Ready || NoBudget));
            if (!guiding && ready.enabledSelf && active == Step.Ready && !_reduced)
                ScheduleGuarded(ready, () => ready.style.opacity = .85f + .15f * Mathf.Cos(Time.unscaledTime * 5)).Every(50);
            if (economy) { _shop.Clear(); Shop(); }
            _shop.EnableInClassList("target", _lesson == Lesson.Buy && !NoBudget);
            CheckPreparationDiscovery();
        }

        // Colonnes du camp lues depuis le moteur (une largeur par joueur).
        private int Columns => RunEngine.ColumnsPerPlayer * State.Players.Length;

        private void Slot(VisualElement row, BoardRow rank, int column, bool bench)
        {
            int owner = _session.Run.SlotOwner(column, bench);
            var unit = State.Players[owner].Units.Find(u => u.OnBench == bench && u.Column == column && (bench || u.Row == rank));
            Command Placement(RunUnit source) => Command.Move(Me, State.Round, source.InstanceId, column, rank, bench);
            void Move(RunUnit source) => PreviewMove(Placement(source));
            var cell = bench ? Box(row, "cell action row") : Tile(row, false, rank, column, "spot");
            void Select(bool keyboard)
            {
                if (_held != null)
                {
                    if (unit == null) RejectItem("Choisis une unité.");
                    else Equip(_held, unit);
                    return;
                }
                if (_session.Selected != null && unit != _session.Selected && (_mobile || keyboard || unit == null)) { Move(_session.Selected); return; }

                _session.Selected = unit == _session.Selected ? null : unit;
                if (_session.Selected != null) _audio.Play(Sound.BoardPickup);
                if (!bench && unit != null) Observe(true);
                RefreshPreparation(false);
                if (keyboard)
                {
                    var next = bench ? _reserve.Q(className: "bench")[column] :
                        _allyTiles.First(t => t.Row == rank && t.Column == column).Cell;
                    next.Focus();
                }
            }
            cell.focusable = true;
            if (!bench)
            {
                if (unit == null) EmptyTerrainTip(cell);
                _allyTiles.Add(new AllyTile { Cell = cell, Row = rank, Column = column, Unit = unit });
            }
            if (!_session.Run.OwnsSlot(column, bench))
            {
                if (unit != null)
                {
                    var partner = _session.Run.Engine.PreparedDefinition(State, unit, owner);
                    Badge(cell, partner, instanceId: unit.InstanceId);
                    Rank(cell, unit);
                    Dots(cell, unit);
                    Inspect(cell, partner, unitBubble: true);
                }
                return;
            }
            cell.RegisterCallback<NavigationSubmitEvent>(_ => Select(true));
            Drag(cell, unit, () => Select(false));
            Drop(cell, Move);
            _moveTargets[cell] = Placement;
            if (unit == null)
            {
                if (bench) cell.AddToClassList("vacant");
                if (!bench && rank == BoardRow.Front && Current == Step.Place &&
                    column == Enumerable.Range(Me * RunEngine.ColumnsPerPlayer, RunEngine.ColumnsPerPlayer).FirstOrDefault(c =>
                        !Player.Units.Any(x => !x.OnBench && x.Row == rank && x.Column == c)))
                    cell.AddToClassList("target");
                else if (!bench && Deployed >= Capacity) Locked(cell);
                return;
            }
            _unitCells.Add((unit, cell));
            if (bench) cell.AddToClassList("occupied");
            if (unit == _session.Selected) cell.AddToClassList("selected");
            var def = _session.Run.Engine.PreparedDefinition(State, unit, owner);
            bool misplaced = !bench && unit.Row != Preferred(unit);
            Inspect(cell, def,
                bearer: unit, note: misplaced ? T("ui.role.penalty", RowName(unit.Row), Penalty) : null, unitBubble: true);
            Badge(cell, def, instanceId: unit.InstanceId);
            Rank(cell, unit);
            Dots(cell, unit, true);
            cell.RegisterCallback<PointerEnterEvent>(_ => PreviewItem(unit));
            cell.RegisterCallback<FocusEvent>(_ => PreviewItem(unit));
            cell.RegisterCallback<NavigationCancelEvent>(_ => ClearItem());
            if (bench) return;
            Misplaced(cell, unit);
            cell.RegisterCallback<PointerEnterEvent>(e =>
            {
                if (_held == null && e.pointerType == UnityEngine.UIElements.PointerType.mouse) Aim(unit, cell, rank, column);
            });
            cell.RegisterCallback<PointerLeaveEvent>(_ => StopAim());
        }

        private bool OnCredit(int cost) => cost > 0 && Player.Pacts.Contains(Pact.Credit) && Player.Debt == 0 &&
            string.IsNullOrEmpty(Player.FirstPurchase) && State.Round < _session.Run.Engine.FinalRound;

        private CommandError PurchaseError(string id, int cost) =>
            Preparation.Purchase(OnCredit(cost) ? cost : Player.Lueurs, cost, Bench,
                RunEngine.OwnedCopies(Player, id) + (Assisted(id) ? 1 : 0));

        private void ShopFeedback(VisualElement anchor, string message)
        {
            _shop.Q(className: "shopFeedback")?.RemoveFromHierarchy();
            var label = Text(_shop, message, "shopFeedback wrap center");
            label.pickingMode = PickingMode.Ignore;
            // Une relance ou un verrouillage reconstruit les cartes avant la mise en page.
            label.schedule.Execute(() =>
            {
                float center = _shop.WorldToLocal(anchor.worldBound.center).x;
                label.style.left = Mathf.Clamp(center - label.layout.width / 2, 0, _shop.layout.width - label.layout.width);
            });
            label.schedule.Execute(label.RemoveFromHierarchy).StartingIn(2800);
        }

        private static string OfferName(UnitData data) => data.Id == "eldrichter" ? "Eldrichter" : data.DisplayName;

        private void Shop()
        {
            RecordDiscoveries(Player.Offers.Concat(Player.Units.Select(u => u.Id)));
            _showOffer = _previewOffer = null;
            VisualElement lastPressed = null;
            var bar = Box(_shop, "marketActions");
            void ActionPrice(string symbol, string label, int price, Action action, CommandError error, string help)
            {
                string reason = error == CommandError.None ? null : Preparation.Refusal(error, price, Player.Lueurs);
                var button = Click(bar, "", () =>
                {
                    if (reason == null) action();
                    else { _audio.Play(Sound.ShopDenied); ShopFeedback(bar, reason); }
                }, "marketAction secondary", quiet: true);
                button.EnableInClassList("unavailable", reason != null);
                if (!_mobile || symbol == "dice") Glyph(button, symbol);
                if (_mobile && symbol == "rankUp") button.AddToClassList("compactRank");
                if (!_mobile || symbol != "dice") Text(button, label, _mobile ? "actionEffect" : "grow actionEffect");
                if (price >= 0)
                {
                    var amount = Box(button, "row actionPrice");
                    if (!_mobile || symbol != "dice") Icon(amount, "Light");
                    amount.Add(HudControls.Number(price.ToString()));
                }
                var show = Tooltip(button, false, false, () =>
                {
                    Text(_tip, help, "detail wrap");
                    if (reason != null) Text(_tip, reason, "gold wrap");
                });
                button.RegisterCallback<FocusEvent>(_ => { if (!_mobile && !_shooting && !_tipPinned && _purchase == null) show(); });
            }
            ActionPrice("dice", T("ui.shop.roll"), Player.RerollPrice, () => Send(Command.Reroll(Me, State.Round)),
                Preparation.Refresh(Player.RerollPrice == 0 ? 1 : Player.Lueurs, Player.Locked.All(x => x)), T("ui.shop.reroll", Player.RerollPrice));
            bool max = Player.Rank >= _session.Run.Engine.MaxRank;
            string effect = max ? T("ui.shop.rankMax") : RankGain > 0
                ? T("ui.shop.place", RankGain) : T("ui.shop.improve");
            ActionPrice("rankUp", effect, max ? -1 : Player.UpgradeCost,
                () => Send(Command.LevelUpOutpost(Me, State.Round)),
                Preparation.Upgrade(Player.Lueurs, Player.UpgradeCost, Player.Rank, _session.Run.Engine.MaxRank), LockText());
            var row = Box(_shop, "row marketCards");
            // Garder les 8 px libres au-dessus des cartes pour la levée de l’offre sélectionnée.
            if (_mobile) row.style.alignSelf = Align.FlexEnd;
            _offerCards = new VisualElement[Player.Offers.Length];
            for (int i = 0; i < Player.Offers.Length; i++)
            {
                int slot = i;
                string id = Player.Offers[i];
                var card = _offerCards[i] = Box(row, "card offer");
                if (string.IsNullOrEmpty(id)) { Text(card, T("ui.shop.soldout"), "muted"); continue; }
                var data = DataFor(id);
                int baseCost = _session.Run.Engine.GetCost(id);
                int cost = _session.Run.Engine.UnitPrice(State, Player, id);
                var def = data.ToDefinition();
                card.AddToClassList(baseCost switch { 1 => "common", 2 => "uncommon", 3 => "rare", 4 => "epic", _ => "legendary" });
                var error = PurchaseError(id, cost);
                string refusal = error == CommandError.None ? null : Preparation.Refusal(error, cost, Player.Lueurs);
                var (stars, marker, familyIcon, effectText) = OfferEffects(id, def, cost);
                string buyLabel = cost == 0 ? T("ui.shop.free") : T("ui.shop.buy", cost);
                bool deposit = Player.Pacts.Contains(Pact.Deposit);
                string lockHelp = T(deposit ? "ui.shop.deposit" : Player.Locked[slot] ? "ui.shop.release" : "ui.shop.keep");
                void Purchase()
                {
                    if (error == CommandError.None) Send(Command.Buy(Me, State.Round, slot, id));
                    else { ShopFeedback(card, refusal); _audio.Play(Sound.ShopDenied); }
                }
                void Preview()
                {
                    HideTip();
                    _raisedOffer = card;
                    card.AddToClassList("raisedOffer");
                    _purchase = Box(_session.Page, "purchase");
                    var details = Add(_purchase, new ScrollView(ScrollViewMode.Vertical), "purchaseDetails");
                    Text(details, data.DisplayName, "gold");
                    var range = UiText.AttackRange(def.Offensive.Targeting);
                    if (refusal != null) Text(details, refusal, "detail wrap refusal");
                    if (effectText.Length > 0) Text(details, effectText, "gold wrap");
                    Text(details, FusionDetail(id), "detail wrap");
                    Text(details, range.Label + $" · Portée {def.Range} · " + ElementName(data.Element) + " · " + T(data.RecommendedRow == BoardRow.Front ?
                        "ui.board.front" : "ui.board.back"), "detail");
                    if (deposit || Player.Locked[slot]) Text(details, T(deposit ? "ui.shop.deposit" : "ui.shop.held"), "detail wrap");
                    Text(details, T(_mobile ? "ui.shop.touchInspect" : "ui.shop.inspect"), "muted detail");
                    var actions = Box(_purchase, "row");
                    Click(actions, buyLabel, Purchase, "primary grow", quiet: true).SetEnabled(error == CommandError.None);
                    Click(actions, T(Player.Locked[slot] ? "ui.shop.unlock" : "ui.shop.lock"),
                        () => Send(Command.ToggleLock(Me, State.Round, slot)), "grow", quiet: true).SetEnabled(!Player.Pacts.Contains(Pact.Deposit));
                    actions.Query<Button>().ToList().FirstOrDefault(b => b.enabledSelf)?.Focus();
                    OnSizeChanged(_purchase, size =>
                    {
                        if (_raisedOffer != card) return;
                        var center = _session.Page.WorldToLocal(card.worldBound.center);
                        SetPosition(_purchase, Mathf.Clamp(center.x - size.x / 2, 0, _session.Page.layout.width - size.x),
                            Mathf.Max(0, _shop.layout.y - size.y - 10));
                    });
                }
                var buy = Click(card, "", Preview, "buySurface", quiet: !_mobile);
                var inspect = Inspect(buy, def, preview: id,
                    note: refusal,
                    purchase: Purchase, canBuy: error == CommandError.None);
                buy.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (_mobile || e.pointerType != UnityEngine.UIElements.PointerType.mouse || e.button != 0) return;
                    bool doubleClick = e.clickCount == 2 && lastPressed == buy;
                    lastPressed = buy;
                    if (!doubleClick) return;
                    HideTip();
                    Purchase();
                    e.StopPropagation();
                }, TrickleDown.TrickleDown);
                if (_shooting && _showOffer == null)
                {
                    _showOffer = () => PinDetails(inspect);
                    _previewOffer = Preview;
                }
                if (!_mobile)
                {
                    var name = Text(buy, OfferName(data), "ribbon");
                    if (baseCost >= 3)
                    {
                        // Garder les lettres à l’intérieur des embouts du ruban.
                        name.style.unitySliceScale = .8f;
                        name.style.paddingLeft = name.style.paddingRight = 10;
                    }
                    OnSizeChanged(name, _ =>
                    {
                        float width = name.MeasureTextSize(name.text, 0, VisualElement.MeasureMode.Undefined,
                            0, VisualElement.MeasureMode.Undefined).x;
                        if (width > name.contentRect.width)
                            name.style.fontSize = Mathf.Max(10, Mathf.Floor(name.resolvedStyle.fontSize *
                                (name.contentRect.width - 2) / width));
                    });
                }
                var body = Box(buy, "row offerBody");
                Portrait(body, id);
                var info = Box(body, "offerInfo");
                var price = Box(info, "row price");
                if (!_mobile) Icon(price, "Light");
                price.Add(HudControls.Number(cost.ToString()));
                if (_mobile && Player.Locked[i]) Glyph(info, PrototypeGlyphs.Lock);
                buy.EnableInClassList("expensive", error == CommandError.Funds);
                if (!_mobile)
                {
                    var padlock = Click(card, "", () => Send(Command.ToggleLock(Me, State.Round, slot)), "padlock", quiet: true);
                    Glyph(padlock, Player.Locked[i] ? PrototypeGlyphs.Lock : "unlock", 2);
                    padlock.RegisterCallback<PointerDownEvent>(_ => lastPressed = null, TrickleDown.TrickleDown);
                    padlock.SetEnabled(!deposit);
                    padlock.tooltip = lockHelp;
                    Tooltip(padlock, false, false, () => Text(_tip, lockHelp, "detail wrap"));
                }
                card.EnableInClassList("pinned", Player.Locked[i]);
                var diamonds = Box(card, "row diamonds");
                diamonds.pickingMode = PickingMode.Ignore;
                for (int d = 0; d < baseCost; d++) Box(diamonds, "diamond").pickingMode = PickingMode.Ignore;
                OfferFusion(card, id, stars, marker, familyIcon);
            }
        }
    }
}
