using static RogueLikeGame.UI.UiText;
using RogueLikeGame.Gameplay.Combat;
using System.Linq;
using UnityEngine;
using PointerType = UnityEngine.UIElements.PointerType;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private const string ReducedKey = LocalOptions.ReducedKey;
        private bool _reduced;
        private VisualElement _tip, _previewPanel;
        private ScrollView _pinnedPanel;
        private VisualElement _owner;
        private float _pixels = 1;
        private PanelSettings _panel;
        private System.Action _restorePanel;
        private bool _mobile;
        private VisualElement _purchase, _raisedOffer;
        private VisualElement _longPress;
        private System.Action _resizeScreen;

        private sealed class LayoutGuard
        {
            private int _frame = -1, _passes;

            public bool Allow(VisualElement element)
            {
                if (_frame != Time.frameCount)
                {
                    _frame = Time.frameCount;
                    _passes = 0;
                }
                if (++_passes == 4)
                    Debug.LogWarning($"Ajustement interrompu après trois passes dans la trame {_frame} : {element}");
                return _passes <= 3;
            }
        }

        // Arrondir en pixels physiques, même lorsque le panneau est à 150 %.
        private bool PixelChanged(StyleLength current, float target, out float value)
        {
            float pixels = target * _pixels;
            value = Mathf.Round(pixels) / _pixels;
            if (float.IsNaN(pixels) || float.IsInfinity(pixels)) return false;
            return current.keyword != StyleKeyword.Undefined || current.value.unit != LengthUnit.Pixel ||
                Mathf.Abs(current.value.value * _pixels - pixels) > .5f && current.value.value != value;
        }

        private void SetPosition(VisualElement element, float x, float y)
        {
            var style = element.style;
            if (PixelChanged(style.left, x, out float left)) style.left = left;
            if (PixelChanged(style.top, y, out float top)) style.top = top;
        }

        private void SetSize(VisualElement element, float x, float y)
        {
            var style = element.style;
            if (PixelChanged(style.width, x, out float width)) style.width = width;
            if (PixelChanged(style.height, y, out float height)) style.height = height;
        }

        private void SetBase(VisualElement element, float x, float y)
        {
            var style = element.style;
            if (PixelChanged(style.left, x, out float left)) style.left = left;
            if (PixelChanged(style.bottom, y, out float bottom)) style.bottom = bottom;
        }

        private void SetBottom(VisualElement element, float x)
        {
            var style = element.style;
            if (PixelChanged(style.bottom, x, out float bottom)) style.bottom = bottom;
        }

        private void SetBounds(VisualElement element, float x, float y, float width, float height)
        {
            SetPosition(element, x, y);
            SetSize(element, width, height);
        }

        private static IVisualElementScheduledItem ScheduleGuarded(VisualElement element, System.Action action)
        {
            var guard = new LayoutGuard();
            return element.schedule.Execute(() =>
            {
                if (guard.Allow(element)) action();
            });
        }

        private void SetupPage(VisualElement root)
        {
            LoadOptions(root);
            _panel = GetComponent<UIDocument>().panelSettings;
            var scaleBefore = _panel.scale;
            var resolution = _panel.referenceResolution;
            var mode = _panel.scaleMode;
            var matchMode = _panel.screenMatchMode;
            float match = _panel.match;
            _restorePanel = () =>
            {
                _panel.scale = scaleBefore;
                _panel.referenceResolution = resolution;
                _panel.scaleMode = mode;
                _panel.screenMatchMode = matchMode;
                _panel.match = match;
            };
            _mobile = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mobileHud") >= 0 ||
                SafeAreaPanel.UseMobile(Application.isMobilePlatform, Screen.dpi, Mathf.Min(Screen.width, Screen.height));
            if (_mobile) SafeAreaPanel.Configure(_panel, true);
            root.EnableInClassList("compactHud", _mobile);
            _decor = Box(root, "decor");
            _decor.pickingMode = PickingMode.Ignore;
            var viewport = Box(root, "viewport canvas");
            _session.Page = Box(viewport, "page");
            _tip = _mobile ? Add(root, new ScrollView(), "tip") : Box(root, "tip");
            if (!_mobile)
            {
                _tip.pickingMode = PickingMode.Ignore;
                _tip.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (!_tipPinned && _previewPanel.ClassListContains("recruitTip")) HideTip();
                });
            }
            OnSizeChanged(_tip, PositionTip);
            _previewPanel = _tip;
            _pinnedPanel = Add(root, new ScrollView(), "tip");
            _pinnedPanel.style.display = DisplayStyle.None;
            ScrollOnFocus(_pinnedPanel);
            OnSizeChanged(_pinnedPanel, PositionTip);
            SetupUnitBubble(root);
            _definition = Text(root, "", "detail wrap glossaryTip");
            _definition.pickingMode = PickingMode.Ignore;
            _definition.style.display = DisplayStyle.None;
            root.RegisterCallback<PointerOverEvent>(e =>
            {
                if (!_mobile && e.pointerType == PointerType.mouse) ExplainTerm(e.target as VisualElement);
            }, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerOutEvent>(e =>
            {
                if (e.pointerType == PointerType.mouse && !_mobile) ExplainTerm(null);
            }, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_mobile || e.pointerType != PointerType.mouse) ExplainTerm(e.target as VisualElement);
            }, TrickleDown.TrickleDown);
            HideTip();
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                _longPress = null;
                if (e.button == 1)
                {
                    HideTip(keepBubble: true);
                    if (HandleUnitRightClick(e.position)) e.StopPropagation();
                    return;
                }
                if (UnitBubbleOpen && _unitBubble.worldBound.Contains(e.position)) return;
                if ((_mobile || _tipPinned) && _owner != null && _tip.worldBound.Contains(e.position)) return;
                if (_purchase != null && _purchase.worldBound.Contains(e.position)) return;
                HideTip();
                if (_drawerOpen && _rival?.panel != null && !_rival.worldBound.Contains(e.position) &&
                    _rivalBody?.worldBound.Contains(e.position) != true)
                    ShowRival(false);
            }, TrickleDown.TrickleDown);
            // Les boutons UI Toolkit déclenchent leur Clickable dès le relâchement.
            root.RegisterCallback<PointerUpEvent>(e =>
            {
                if (_longPress?.panel == null || _longPress is RuneSlot || _longPress.ClassListContains("cell")) return;
                if (!e.isPrimary) return;
                if (e.target is VisualElement target) target.ReleasePointer(e.pointerId);
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            root.RegisterCallback<ClickEvent>(e =>
            {
                if (_longPress != null) e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            // Après un clic sur le fond, Échap cible la racine du panneau, hors du UIDocument.
            var panelRoot = root.panel.visualTree;
            void Cancel(NavigationCancelEvent e)
            {
                if (UnitBubbleOpen || _tipPinned || _purchase != null)
                {
                    var focus = _activeBubble?.Source ?? _owner ?? _raisedOffer?.Q<Button>(className: "buySurface");
                    if (focus?.parent is RuneSlot slot) focus = slot;
                    HideTip();
                    focus?.Focus();
                    _longPress = null;
                    e.StopPropagation();
                    return;
                }
                HideTip();
                _longPress = null;
                if (_mapOverlay != null)
                {
                    e.StopPropagation();
                    CloseMap();
                    return;
                }
                if (_menuBack != null)
                {
                    e.StopPropagation();
                    _menuBack();
                    return;
                }
                if (_relicOverlay != null || _fusionOverlay != null || _menuButton?.panel == null || !_session.Page.enabledInHierarchy) return;
                e.StopPropagation();
                PreparationMenu();
            }
            panelRoot.RegisterCallback<NavigationCancelEvent>(Cancel, TrickleDown.TrickleDown);
            root.RegisterCallback<DetachFromPanelEvent>(_ =>
                panelRoot.UnregisterCallback<NavigationCancelEvent>(Cancel, TrickleDown.TrickleDown));
            Rect previous = default;
            Vector2 size = default;
            int lastScale = 0;
            var guard = new LayoutGuard();
            void Resize()
            {
                var safe = Screen.safeArea;
                var screen = new Vector2(Screen.width, Screen.height);
                if (safe.width <= 0 || safe.height <= 0) safe = new Rect(Vector2.zero, screen);
                if (screen.x <= 0 || screen.y <= 0 || (previous == safe && size == screen && lastScale == _options.Scale)) return;
                if (!guard.Allow(viewport)) return;
                lastScale = _options.Scale;
                if (_mobile)
                {
                    previous = safe;
                    size = screen;
                    _pixels = screen.y / 360;
                    var bounds = new Rect(safe.xMin / _pixels, (screen.y - safe.yMax) / _pixels,
                        safe.width / _pixels, safe.height / _pixels);
                    SetBounds(viewport, bounds.x, bounds.y, bounds.width, bounds.height);
                    _session.Page.EnableInClassList("wideMobile", bounds.width >= 676);
                    _session.Page.style.width = bounds.width;
                    _session.Page.style.height = bounds.height;
                    BoardSafeRect = SafeAreaPanel.Board(new Rect(Vector2.zero, bounds.size), true);
                    PlaceDecor(screen);
                    FrameBoard();
                    HideTip();
                    return;
                }
                // PanelSettings en mode Expand, référence 1280 × 720.
                float fit = Mathf.Min(screen.x / 1280, screen.y / 720);
                float available = Mathf.Min(safe.width / 1280, safe.height / 720);
                previous = safe;
                size = screen;
                _pixels = available < 1 ? available : Mathf.Floor(available * 2) / 2;
                // La page du plateau est fixe (1256 × 704). Respecter la zone sûre.
                _pixels = Mathf.Min(_pixels * _options.Scale / 100f, available * 1280 / 1256);
                float scale = _pixels / fit;
                if (!Mathf.Approximately(_panel.scale, scale)) _panel.scale = scale;
                BoardSafeRect = SafeAreaPanel.Board(new Rect(0, 0, safe.width / _pixels, safe.height / _pixels), false);
                PlaceDecor(screen);
                FrameBoard();
                viewport.EnableInClassList("safeClip", safe != new Rect(Vector2.zero, screen));
                SetBounds(viewport, safe.xMin / _pixels, (screen.y - safe.yMax) / _pixels,
                    safe.width / _pixels, safe.height / _pixels);
                HideTip();
            }
            root.RegisterCallback<PointerMoveEvent>(e =>
                _look = Mathf.Clamp((e.position.x - root.contentRect.center.x) / 640, -1, 1), TrickleDown.TrickleDown);
            Resize();
            _resizeScreen = Resize;
        }

        private void OnSizeChanged(VisualElement element, System.Action<Vector2> resize)
        {
            var guard = new LayoutGuard();
            Vector2? last = null;
            element.RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (e.oldRect.size == e.newRect.size) return;
                if (last.HasValue)
                {
                    Vector2 delta = (last.Value - e.newRect.size) * _pixels;
                    if (Mathf.Abs(delta.x) <= .5f && Mathf.Abs(delta.y) <= .5f) return;
                }
                if (!guard.Allow(element))
                {
                    _watchdog?.RepeatedResize(element, e);
                    return;
                }
                last = e.newRect.size;
                resize(e.newRect.size);
            });
        }

        private void OnDestroy()
        {
            RestoreDisplay();
            if (_muted) AudioListener.pause = false;
            CloseOnline();
            if (_panel != null) _restorePanel?.Invoke();
            foreach (var asset in _temporaryData) Destroy(asset);
            foreach (var frame in _animationFrames) Destroy(frame);
            foreach (var mask in _masks.Values) Destroy(mask);
            foreach (var pose in _raised.Values) Destroy(pose);
        }

        private Label _definition;
        private static readonly string[] Terms = { "Éveil", "Assistance", "Famille", "Combinaison", "Relique", "Pacte", "Contre", "Terrain", "Rival", "Menace", "Ultime", "Mana" };

        // Couche indépendante pour garder la fiche épinglée et son défilement.
        private void ExplainTerm(VisualElement source)
        {
            _definition.style.display = DisplayStyle.None;
            if (source == null) return;
            for (var node = source; node != null; node = node.parent)
                if (node.userData is ChipHelp help)
                {
                    ShowDefinition(node, help.Text);
                    return;
                }
            string label = (source as TextElement)?.text;
            for (var node = source; node != null && string.IsNullOrEmpty(label); node = node.parent)
            {
                if (node.ClassListContains("manaFrame")) label = "Mana";
                else if (node.ClassListContains("rivalToggle")) label = "Rival";
            }
            if (string.IsNullOrEmpty(label)) return;
            var matches = Terms.Where(term => System.Text.RegularExpressions.Regex.IsMatch(
                label, @"\b" + term + @"s?\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                .Select(term => term + " · " + T("glossary." + term));
            string message = string.Join("\n", matches);
            if (message.Length == 0) return;
            ShowDefinition(source, message);
        }

        private sealed class ChipHelp
        {
            public readonly string Text;
            public ChipHelp(string text) => Text = text;
        }

        private void ShowDefinition(VisualElement source, string message)
        {
            _definition.text = message;
            var root = _definition.parent;
            var center = root.WorldToLocal(source.worldBound.center);
            float width = Mathf.Min(340, root.contentRect.width - 24);
            _definition.style.width = width;
            _definition.style.left = Mathf.Clamp(center.x - width / 2, 12, root.contentRect.width - width - 12);
            bool above = center.y > root.contentRect.height / 2;
            _definition.style.bottom = above ? new StyleLength(root.contentRect.height - center.y + 24) : StyleKeyword.Auto;
            _definition.style.top = above ? StyleKeyword.Auto : new StyleLength(center.y + 24);
            _definition.style.display = DisplayStyle.Flex;
            _definition.BringToFront();
        }

        private void ClearPage()
        {
            _cancelPlacement?.Invoke();
            _decor.style.display = StyleKeyword.Null;
            _mysteryReply = null;
            _visitReply = null;
            _refreshVisit = null;
            HideTip();
            ExplainTerm(null);
            _unitBubbles.Clear();
            ClearDiscoveryBanner();
            _stage = _foregroundLayer = _floors = _highlights = null;
            if (_foreground.parent != _decor) _decor.Add(_foreground);
            _foreground.style.opacity = 1;
            _session.Page.RemoveFromClassList("salon");
            _session.Page.Clear();
            _session.Page.RemoveFromClassList("home");
            _session.Page.style.scale = StyleKeyword.Null;
            _session.Page.RemoveFromClassList("clearing");
        }

        // Premier bouton utile : jamais « Recommencer », qui efface la partie.
        private void FocusFirst() => _session.Page.schedule.Execute(() =>
            _session.Page.Query<Button>().Where(b => !b.ClassListContains("restart") && b.enabledInHierarchy &&
                b.GetFirstAncestorOfType<Scroller>() == null).First()?.Focus());

        private void Title()
        {
            CloseOnline();
            ResetDiscoveryQueue();
            TitleScreen.Show(this);
        }

        private static class TitleScreen
        {
            public static void Show(PrototypeGameController ui, bool? savedPreview = null, string focus = null)
            {
                ui._audio.Theme(Sound.Titre);
                Boot("Title / construction du menu");
                ui.ClearPage();
                ui.SelectDecor(ManorScene.Salon);
                ui._session.Page.AddToClassList("home");
                var menu = ui.KitWindow(ui._session.Page, "menu titleMenu");
                if (!ui._mobile)
                {
                    float zoom = Mathf.Clamp(ui._options.Scale / 100f * 704 / 720, 1, 1.09f);
                    ui._session.Page.style.scale = new Scale(new Vector3(zoom, zoom, 1));
                }
                Text(menu, ExpeditionRounds == 14 ? T("ui.title.demo") : T("ui.title.tagline"), "crest");
                Text(menu, T("ui.title.game"), "logo");
                bool saved = savedPreview ?? PlayerPrefs.HasKey(SaveKey);
                if (saved)
                {
                    var resume = ui.Click(menu, T("ui.title.resume"), ui.ContinueRun, "primary");
                    resume.name = "continueRun";
                }
                void StartGame(bool tutorial, bool daily = false, int players = 1)
                {
                    void Play()
                    {
                        if (saved) ForgetSave();
                        if (daily)
                        {
                            ui.CreateRun(ui._portalSeed, forceDiscovery: false);
                            ui._lesson = Lesson.Off;
                        }
                        else
                        {
                            // Le tutoriel garde sa graine fixe ; chaque nouvelle partie tire la sienne.
                            ui.CreateRun(tutorial ? ReferenceSeed : ui._portalSeed, players);
                            if (tutorial) ui._lesson = Lesson.Buy;
                        }
                        ui.Prepare();
                    }
                    void Launch()
                    {
                        if (saved) ui.ConfirmMenu(T("ui.title.replace"), T("ui.title.new"), Play, ui.TitleBack);
                        else Play();
                    }
                    if (tutorial) Launch();
                    else ui.Camp(open: Gameplay.Run.CampPlace.Gate, depart: Launch, duo: players == 2,
                        seed: daily ? Gameplay.Run.RunTicket.DailySeed(System.DateTimeOffset.UtcNow) : (ulong?)null);
                }
                ui.Click(menu, T("ui.title.play"), () => StartGame(false), saved ? "choice" : "primary").name = "solo";
                ui.Click(menu, T("ui.title.local"), () => StartGame(false, false, 2), "choice");
#if !MANOR_DEMO
                var online = Box(menu, "row");
                ui.Click(online, T("ui.title.online"), ui.OnlineMenu, "choice grow");
                ui.Click(online, T("ui.title.rejoin"), () => ui.OnlineMenu(true), "choice grow");
#endif
                var departures = Box(menu, "row titleGroup");
                ui.Click(departures, T("ui.title.domain"), () => ui.Camp(), "choice grow");
                ui.Click(departures, T("ui.title.daily"), () => StartGame(false, true), "choice grow");
                Text(menu, T("ui.title.dailyHint"), "detail center wrap");
                var services = Box(menu, "row titleGroup");
                bool done = PlayerPrefs.GetInt(TutorialKey) != 0;
                ui.Click(services, T(done ? "ui.replay" : "ui.title.tutorial"), () => StartGame(true), "discreet grow").name = "tutorial";
                ui.Click(services, T("ui.title.options"), () => ui.OpenOptions(true, tutorial: () => StartGame(true)), "discreet grow").name = "options";
                if (!Application.isMobilePlatform)
                    ui.Click(services, T("ui.title.quit"), () => Application.Quit(), "discreet grow");
                var initial = focus == null ? null : menu.Q<Button>(focus);
                menu.schedule.Execute((initial ?? menu.Q<Button>(className: "primary")).Focus);
            }
        }

        private Button _menuButton;

        private static ulong FreshSeed()
        {
            var bytes = System.Guid.NewGuid().ToByteArray();
            ulong seed = System.BitConverter.ToUInt64(bytes, 0);
            return seed == 0 ? 1UL : seed;
        }

#if MANOR_DEMO
        private const string ProfilePrefix = "Manor.Demo.";
        private static readonly int ExpeditionRounds = 14;
#else
        private const string ProfilePrefix = "Manor.";
        private static readonly int ExpeditionRounds = 22;
#endif
        private const string SaveKey = ProfilePrefix + "SoloRun";
        private System.Action _menuBack;

        private static void ForgetSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        private void TitleBack()
        {
            CloseRelic();
            _session.Page.Q<Button>("continueRun")?.Focus();
        }

        private void ContinueRun()
        {
            if (!_session.Run.TryLoad(PlayerPrefs.GetString(SaveKey), out int cursor,
                (hero, partner) => Data.PrototypeManor.CreateEngine(_database, ExpeditionRounds,
                    new Gameplay.Run.RivalSettings(id => DataFor(id).ToDefinition()), hero, partner)))
            {
                var panel = MenuPanel(TitleBack);
                Text(panel, "Sauvegarde incompatible ou illisible.", "detail center");
                var back = Click(panel, "Retour", TitleBack, "choice");
                panel.schedule.Execute(back.Focus);
                return;
            }
            _announcedOaths.Clear();
            if (State.Oaths != null)
                foreach (var oath in State.Oaths)
                    if (oath.Open) _announcedOaths.Add(oath.Id);
            _lesson = _session.Run.SavedLesson;
            _speed = _options.Speed;
            if (_session.Run.Combat != null)
            {
                SelectDecor(CurrentScene);
                BeginReplay(cursor);
            }
            else Prepare();
        }

        private VisualElement MenuPanel(System.Action back, bool options = false)
        {
            OpenModal(options ? "prepMenu optionsPanel" : "prepMenu");
            _menuBack = back;
            return RelicModal;
        }

        private void MenuCancel(VisualElement panel, System.Action back = null)
        {
            var cancel = Click(panel, "Annuler", back ?? PreparationMenu, "choice");
            panel.schedule.Execute(cancel.Focus);
        }

        private void ConfirmMenu(string message, string label, System.Action accept, System.Action back = null)
        {
            var panel = MenuPanel(back ?? PreparationMenu);
            Text(panel, message, "detail center wrap");
            MenuCancel(panel, back);
            Click(panel, label, () => { CloseRelic(); accept(); }, "choice");
        }

        private void SaveAndLeave(bool quit)
        {
            if (_session.Run.Remote) { CloseOnline(); if (quit) Application.Quit(); else Title(); return; }
            try
            {
                PlayerPrefs.SetString(SaveKey, _session.Run.Save(_replay?.Cursor ?? 0, _lesson));
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                var panel = MenuPanel(PreparationMenu);
                Text(panel, "Impossible de sauvegarder la partie.", "error");
                MenuCancel(panel);
                return;
            }
            if (quit) Application.Quit();
            else { CreateRun(ReferenceSeed); Title(); }
        }

        private void PreparationMenu()
        {
            void Resume() { CloseRelic(); _menuButton.Focus(); }
            var menu = MenuPanel(Resume);
            var resume = Click(menu, "Reprendre la partie", Resume, "primary");
            menu.schedule.Execute(resume.Focus);
            Click(menu, T("ui.title.options"), () => OpenOptions(false), "choice").name = "options";
            var info = _mobile ? Box(menu, "row") : menu;
            string infoStyle = _mobile ? "choice grow" : "choice";
            Click(info, "Cette expédition", RosterSheet, infoStyle);
            Click(info, "État de la partie", () =>
            {
                var options = MenuPanel(PreparationMenu);
                Text(options, "Fiche · clic droit, appui long ou I sur une unité. Fermer avec Échap ou en touchant ailleurs.", "detail center wrap");
                Text(options, $"Manche {State.Round} · {Player.Lueurs} lueurs", "gold center");
                if (_replay == null && _session.Run.Engine.PreviewLoot(State, Me)?.Count > 0)
                    Text(options, _session.Run.Engine.Plan[State.Round].Loot == RogueLikeGame.Gameplay.Run.LootKind.Relic
                        ? "Butin · Relique au choix" : "Butin · Objet au choix", "detail center");
                foreach (var pact in Player.Pacts)
                {
                    var rule = Gameplay.Run.ManorRules.Card(pact);
                    Text(options, rule.title + " · " + rule.price + " " + rule.gain, "detail wrap center");
                }
                if (Player.Debt > 0) Text(options, $"Dette · {Player.Debt} lueurs", "gold center");

                var row = Box(options, "row");
                if (_session.Run.Combat != null) Click(row, "Journal", LastCombat);
                var back = Click(row, "Retour", PreparationMenu);
                options.schedule.Execute(back.Focus);
            }, infoStyle);
            Click(menu, "Copier le billet", () => GUIUtility.systemCopyBuffer = State.Ticket.ToString(), "choice");
            SeedControls(menu);
            Click(menu, "Retour au menu principal", () => ConfirmMenu(
                "La partie est sauvegardée, tu pourras la reprendre", "Retour au menu principal",
                () => SaveAndLeave(false)), "choice");
            if (!_mobile && !Application.isMobilePlatform)
                Click(menu, "Quitter le jeu", () => ConfirmMenu("Sauvegarder et quitter le jeu ?",
                    "Quitter le jeu", () => SaveAndLeave(true)), "choice");
        }

        private void LastCombat()
        {
            OpenModal("combatHistory");
            var menu = RelicModal;
            Text(menu, _replay == null ? "Dernier combat" : "Journal", "title");
            var history = Add(menu, new ScrollView(), "historyLines");
            foreach (var group in _session.Run.Combat.Units.Where(x => !x.IsSummon).GroupBy(x => x.Side))
            {
                var speaker = group.OrderByDescending(x => x.Definition.MaxHealth).First().Definition;
                Text(history, speaker.Name + " " + Story(speaker.Id, "line"), "historyLine");
            }
            if (_replay == null)
            {
                int silence = _session.Run.Combat.SilencePercent();
                if (silence > 0) Text(history, $"Silence · {silence} % des dégâts subis", "historyLine");
            }
            foreach (var kind in _session.Run.Combat.Terrain.Select(cell => cell.Kind).Distinct())
                Text(history, TerrainStyle(kind).help, "historyLine");
            var replay = new CombatReplay(_session.Run.Combat);
            while ((_replay == null || replay.Cursor < _replay.Cursor) && replay.Step())
                if (!string.IsNullOrEmpty(replay.Message))
                {
                    string entry = T("ui.combat.tick", replay.Time) + " · " + replay.JournalMessage;
                    if (replay.StepEffect is EffectKind effectKind)
                    {
                        var line = Box(history, "row historyLine");
                        var icon = EffectIconElement(line, effectKind, 18);
                        icon.style.marginRight = 6;
                        Text(line, entry, "detail grow wrap");
                    }
                    else Text(history, entry, "historyLine");
                }
            void Back()
            {
                var journal = _session.Page.Q<Button>(className: "reportJournal");
                if (_replay == null && journal == null) PreparationMenu();
                else { CloseRelic(); (journal ?? _log).Focus(); }
            }
            var back = Click(menu, "Retour", Back, "choice");
            menu.schedule.Execute(back.Focus);
            _relicOverlay.RegisterCallback<NavigationCancelEvent>(_ => Back());
        }



        private static void Icon(VisualElement parent, string key)
        {
            var art = key == "Poison" ? PrototypeGlyphs.EffectIcon(EffectKind.Poison) :
                Resources.Load<Texture2D>("Manor/" + (key switch
                {
                    "Gravity" => "Down", "Crystallization" => "Rare", "Destruction" => "Sword", _ => key
                }));
            if (art != null) Add(parent, new Image { image = art, pickingMode = PickingMode.Ignore }, "icon");
        }

        private void PositionTip(Vector2 size)
        {
            if (_owner == null || size.x <= 0 || size.y <= 0) return;
            Rect rect = _owner.worldBound;
            Rect safe = Screen.safeArea;
            float top = (Screen.height - safe.yMax) / _pixels;
            float bottom = (Screen.height - safe.yMin) / _pixels;
            float y = rect.yMin - top >= size.y ? rect.yMin - size.y : rect.yMax;
            float left = safe.xMin / _pixels;
            float right = Mathf.Max(left, safe.xMax / _pixels - size.x);
            if (_tipPinned)
            {
                if (_owner.ClassListContains("buySurface"))
                {
                    SetPosition(_tip, Mathf.Clamp(rect.center.x - size.x / 2, left, right), Mathf.Max(top, rect.yMin - size.y - 6));
                    return;
                }
                float x = rect.center.x < (safe.center.x / _pixels) ? rect.xMax + 8 : rect.xMin - size.x - 8;
                SetPosition(_tip, Mathf.Clamp(x, left, right),
                    Mathf.Clamp(rect.center.y - size.y / 2, top, Mathf.Max(top, bottom - size.y)));
                return;
            }
            if (_owner.ClassListContains("railBadge"))
            {
                var bounds = Rect.MinMaxRect(left, top, safe.xMax / _pixels, _shop.worldBound.yMin - 8);
                var placed = HudControls.Place(bounds, rect, size);
                SetPosition(_tip, placed.x, placed.y);
                return;
            }
            SetPosition(_tip, Mathf.Clamp(rect.center.x - size.x / 2, left, right),
                    Mathf.Clamp(y, top, Mathf.Max(top, bottom - size.y)));
        }

        private void HideTip(bool keepBubble = false)
        {
            _raisedOffer?.RemoveFromClassList("raisedOffer");
            _purchase?.RemoveFromHierarchy();
            _purchase = _raisedOffer = null;
            _owner = null;
            _tipPinned = false;
            _tip.style.display = DisplayStyle.None;
            if (_definition != null) _definition.style.display = DisplayStyle.None;
            _tip = _previewPanel;
            if (!keepBubble) HideUnitBubble();
        }

        /// <summary>Ce que fait une compétence, chiffres compris : « 14 dégâts à l’ennemi le plus faible. »</summary>
        private string SkillText(UnitDefinition unit, SkillDefinition skill)
        {
            if (skill == null) return "";
            var parts = new System.Collections.Generic.List<string>();
            int lastTarget = -1;
            foreach (var effect in skill.Effects)
            {
                int amount = unit.Attack * effect.Percent / 100 + effect.Flat;
                string signed(int value) => (value >= 0 ? "+" : "") + value;
                string part = effect.Kind switch
                {
                    EffectKind.Poison => $"poison ×{effect.Flat} ({effect.Count} actions)",
                    EffectKind.Burn => $"brûlure {amount} × {effect.Count}",
                    EffectKind.Corruption => $"corruption {amount} × {effect.Count}",
                    EffectKind.Regeneration => $"régénération +{amount} × {effect.Count}",
                    EffectKind.Bleed => $"saignement {amount} × {effect.Count} attaques",
                    EffectKind.Haste => $"+{amount} % VIT ({effect.Count} actions)",
                    EffectKind.Mark => $"+{effect.Flat} % dégâts reçus ({effect.Count} actions)",
                    EffectKind.SoulLink => $"lien d’âme 50/50 ({effect.Count} actions)",
                    EffectKind.Mute => $"mutisme ({effect.Count} actions)",
                    EffectKind.Freeze => "gel pendant 1 tour",
                    EffectKind.FrostWard => "protection contre le gel",
                    EffectKind.SwapWithCaster => "échange sa place avec la cible",
                    EffectKind.Slow => $"−{Mathf.Min(amount, 50)} % VIT ({effect.Count} actions)",
                    EffectKind.Damage => amount + " dégâts",
                    EffectKind.Heal => "soigne " + amount + " PV",
                    EffectKind.Shield => "bouclier de " + amount,
                    EffectKind.Stun => "étourdit " + effect.Flat + " instants",
                    EffectKind.ManaGain => "+" + effect.Flat + " mana",
                    EffectKind.ManaDrain => effect.Flat == int.MaxValue ? "vide la jauge de mana" : "retire " + effect.Flat + " mana",
                    EffectKind.ManaSteal => "vole " + effect.Flat + " mana",
                    EffectKind.SwapRows => "repousse l’avant ou attire l’arrière d’une case",
                    EffectKind.Summon => "invoque " + (effect.Count > 1 ? effect.Count + " × " : "") + (effect.SummonUnit?.Name ?? "un allié"),
                    EffectKind.AttackBuff => signed(effect.StatAmount) + " Attaque" + (effect.Flat > 0 ? " (" + effect.Flat + " instants)" : ""),
                    EffectKind.ArmorBuff => signed(effect.StatAmount) + " Armure" + (effect.Flat > 0 ? " (" + effect.Flat + " instants)" : ""),
                    EffectKind.Taunt => $"attire les coups pendant {effect.Flat} instants",
                    EffectKind.Stealth => $"se cache pendant {effect.Flat} instants",
                    EffectKind.Charm => $"charme pendant {effect.Flat} instants",
                    EffectKind.NegateNextHit => "annule le prochain coup",
                    EffectKind.NegateNextUltimate => "annule la prochaine Ultime",
                    _ => ""
                };
                if (part.Length == 0) continue;
                if (effect.Scope == EffectScope.Self && skill.Targeting != TargetRule.Self)
                {
                    if (effect.Kind != EffectKind.Summon) part += " sur soi";
                }
                else if (effect.Scope == EffectScope.SelfAndNeighbours) part += " sur soi et ses six voisins";
                else if (effect.Scope == EffectScope.FallenAllies) part += " à tous (+5 par allié tombé, hors invocations, deux maximum)";
                else if (effect.Scope == EffectScope.DirectFront) part += " à l’allié juste devant";
                else if (effect.Scope == EffectScope.OtherFront) part += " au reste du rang avant allié";
                else if (effect.Scope == EffectScope.WhileShielded) part += " si le lanceur a encore un bouclier";
                else if (effect.Scope == EffectScope.HalfMana)
                    part = effect.Kind == EffectKind.Damage ? part + " au plus fort ennemi (×2 à mi-jauge ou moins)" : "Mutisme 1 action si les dégâts sont doublés";
                else if (skill.Targeting == TargetRule.EnemyRangedColumn && effect.Kind == EffectKind.Damage)
                    part += " sur cible isolée, 28 par ennemi dès deux ennemis alignés";
                else if (skill.Targeting == TargetRule.EnemyFrontOnly && effect.Kind == EffectKind.Damage)
                    part += " à l’avant ennemi (+6 par voisin soigné, trois maximum)";
                else if (effect.Scope == EffectScope.AlliedFront) part += " au rang avant allié";
                else if (effect.Scope == EffectScope.AlliedColumn) part += " aux alliés de sa ligne";
                else if (effect.Scope == EffectScope.AdjacentAllies) part += " aux alliés voisins";
                else if (effect.Scope == EffectScope.MeleeEnemy) part += " sur l’ennemi à portée de mêlée";
                else if (effect.Scope == EffectScope.PrimaryTarget) part += " à la cible principale";
                else if (effect.Scope == EffectScope.SecondaryTargets) part += " aux voisins";
                else lastTarget = parts.Count;
                parts.Add(part);
            }
            string target = skill.Targeting switch
            {
                TargetRule.Self => "sur soi",
                TargetRule.EnemyMelee => "à l’ennemi le plus proche",
                TargetRule.EnemyRanged => "à l’ennemi le plus proche",
                TargetRule.EnemyBackRowFirst => "au rang arrière ennemi",
                TargetRule.EnemyLowestHealth => "à l’ennemi le plus faible",
                TargetRule.EnemyFrontRow => "à tout le rang avant ennemi",
                TargetRule.EnemyRangedColumn => "sur la ligne de la cible à distance",
                TargetRule.EnemyColumn => "à une ligne ennemie",
                TargetRule.EnemySplash => "à la cible et ses voisins",
                TargetRule.EnemyBehindShieldedFront => "au premier ennemi en face de chaque avant déjà protégé",
                TargetRule.EnemyAll => "à tous les ennemis",
                TargetRule.AllyMostWounded or TargetRule.AllyMostHealthLost => "à l’allié le plus blessé",
                TargetRule.AllyAll => "à toute l’équipe",
                TargetRule.AllyFrontRow => "au rang avant allié",
                TargetRule.SelfAndAdjacentAllies => "à soi et ses voisins",
                TargetRule.EnemyHighestMana => "à l’ennemi le plus chargé en mana",
                TargetRule.EnemyIsolated => "à l’ennemi isolé",
                TargetRule.EnemyHighestAttack => "à l’ennemi le plus fort",
                TargetRule.AdjacentAllyMostHealthLost => "au voisin le plus blessé",
                TargetRule.EnemyBackRowLowestHealth => "à l’ennemi arrière le plus faible",
                _ => ""
            };
            if (lastTarget >= 0 && target.Length > 0) parts[lastTarget] += " " + target;
            string text = parts.Count == 0 ? "" : char.ToUpper(parts[0][0]) + string.Join(", ", parts).Substring(1)
                + (skill.ExtraTargets > 0 ? " (+" + skill.ExtraTargets + " cible)" : "") + ".";
            return text;
        }

        private void RecruitAffinities(VisualElement parent, UnitDefinition unit, RogueLikeGame.Gameplay.Run.RunUnit bearer = null,
            VisualElement advanced = null)
        {
            Element borrowed = Element.None;
            if (bearer != null && _session.Run != null)
            {
                int owner = System.Array.FindIndex(State.Players, p => p.Units.Contains(bearer));
                if (owner >= 0) borrowed = _session.Run.Engine.BorrowedElement(State, bearer, owner);
            }
            var lines = _session.Run == null ? null : SynergyView.Lines(Synergies, DeployedDefinitions(), RuneMembers());
            var section = Box(parent, "unitSection");
            var families = Box(section, "row unitTags");
            foreach (var family in Synergies.Where(s => SynergyView.Belongs(s, unit) ||
                         borrowed != Element.None && s.Element == borrowed))
            {
                var progress = lines?.Find(l => l.Data == family) ??
                    new SynergyLine(family, System.Array.Empty<UnitDefinition>());
                var chip = FamilyChip(families, family, progress, unit.TalentFamily == family.Id);
                chip.userData = new ChipHelp(T("glossary.Famille") + " " + T("ui.synergy.distinct"));
            }

            if (advanced == null) return;
            var combos = Box(advanced, "row unitTags");
            var seen = new System.Collections.Generic.HashSet<UltimateCombo>();
            foreach (var element in new[] { unit.Element, borrowed })
            foreach (var pair in UltimateCombos.Compatible(element))
            {
                if (!seen.Add(pair.Combo)) continue;
                var chip = Box(combos, "row unitChip comboChip");
                Icon(chip, element.ToString());
                Icon(chip, pair.Element.ToString());
                Text(chip, T("ui.combo." + pair.Combo), "detail");
                chip.userData = new ChipHelp(ElementName(element) + " + " + ElementName(pair.Element) +
                    " · " + ComboEffect(pair.Combo));
            }
        }

        private VisualElement FamilyChip(VisualElement parent, RogueLikeGame.Data.SynergyData family, SynergyLine line = null,
            bool talent = false)
        {
            var chip = Box(parent, "row unitChip familyChip");
            Icon(chip, FamilyIcon(family));
            string name = FamilyName(family);
            if (talent) name += " · talent";
            Text(chip, name + (line == null ? "" : $" {line.Count}/{line.Goal}"), "detail");
            if (line?.Active == true) chip.AddToClassList("familyActive");
            return chip;
        }

        private static string FamilyName(RogueLikeGame.Data.SynergyData family) => family.Id switch
            {
                "gobelins" => "Gobelins", "esprits" => "Esprits", "atelier" => "Atelier",
                "chope" => "Chope", "ordre" => "Ordre", "labyrinthe" => "Labyrinthe",
                _ => UiText.Name("synergy." + family.Id + ".name", family.DisplayName)
            };

        private static string ComboEffect(UltimateCombo combo) => combo switch
        {
            UltimateCombo.Brasier => "Brûle et empoisonne la cible pendant 3 actions.",
            UltimateCombo.Vapeurs => "Brûle la cible et ses voisins pendant 3 actions.",
            UltimateCombo.Eboulement => "Étourdit la cible pendant 20 instants.",
            UltimateCombo.Eclipse => "Vole 8 mana à la cible.",
            UltimateCombo.Gouffre => "Dissipe tout le bouclier de la cible.",
            UltimateCombo.Eclats => "Inflige 30 % des dégâts à un voisin.",
            UltimateCombo.Fonte => "Retire 2 points d’armure à la cible.",
            UltimateCombo.Racines => "Ralentit la cible et ses voisins de 30 % pendant 2 actions.",
            UltimateCombo.Aurore => "Rend la moitié des dégâts en PV à l’allié le plus blessé.",
            UltimateCombo.Corruption => "Corrompt la cible pour 3 dégâts par action pendant 3 actions.",
            _ => ""
        };

        private System.Action Inspect(VisualElement source, UnitDefinition unit,
            CombatReplay.Piece piece = null, string note = null, string preview = null, RogueLikeGame.Gameplay.Run.RunUnit bearer = null,
            RogueLikeGame.Gameplay.Run.RunEnemy enemy = default, bool unitBubble = false, System.Action onBubbleInspect = null,
            System.Action purchase = null, bool canBuy = false)
        {
            var openDetails = Tooltip(source, false, false, () =>
            {
                if (!_mobile) _tip.AddToClassList("recruitTip");
                if (_tipPinned)
                {
                    float available = Screen.safeArea.height / _pixels - 16;
                    if (purchase != null)
                        available = Mathf.Min(available, source.worldBound.yMin - (Screen.height - Screen.safeArea.yMax) / _pixels - 12);
                    _tip.style.maxHeight = Mathf.Max(260, available);
                    if (_mobile) _tip.style.height = Mathf.Clamp(available, 260, 540);
                }
                var heading = Box(_tip, "row unitHeading");
                Portrait(heading, unit.Id);
                Text(heading, enemy.Ghost ? T("revenant.name", unit.Name) : unit.Name, "gold wrap grow unitName");
                if (unit.Stars > 1) StarRow(heading, unit.Stars, 2, "tipStars");
                var data = _database?.FindById(unit.Id) as RogueLikeGame.Data.UnitData;
                if (_tipPinned)
                {
                    if (purchase != null)
                    {
                        int price = _session.Run.Engine.UnitPrice(State, Player, preview);
                        var buyButton = Click(heading, price == 0 ? T("ui.shop.free") : T("ui.shop.buy", price),
                            purchase, "primary unitBuy", quiet: true);
                        buyButton.SetEnabled(canBuy);
                    }
                    var close = Click(heading, "", () => { HideTip(); source.Focus(); }, "unitClose");
                    Glyph(close, PrototypeGlyphs.Cross);
                    close.tooltip = T("ui.unit.close");
                }

                var tags = Box(_tip, "row unitTags");
                void Tag(string label, string glyph = null, string icon = null, int rarity = 0)
                {
                    var tag = Box(tags, "row unitChip");
                    if (glyph != null) Glyph(tag, glyph);
                    if (icon != null) Icon(tag, icon);
                    Text(tag, label, "detail" + (rarity > 0 ? " rarity" + rarity : ""));
                }
                Tag(UiText.Name("race." + unit.Race, unit.Race.ToString()), "sceau");
                if (unit.Element != Element.None && (_replay != null || enemy.Placement != null ||
                    !Synergies.Any(s => s.Element == unit.Element && SynergyView.Belongs(s, unit))))
                    Tag(ElementName(unit.Element), icon: unit.Element.ToString());
                if (data != null && data.Cost > 0) Tag("◆ " + UiText.Name("ui.shop.rarity." + data.Cost, new string('◆', data.Cost)), rarity: data.Cost);
                var range = UiText.AttackRange(unit.Offensive.Targeting);
                Tag($"{range.Label} · Portée {unit.Range}", range.Glyph);
                var row = unit.PreferredRow ?? data?.RecommendedRow;
                if (row.HasValue)
                {
                    bool front = row == BoardRow.Front;
                    Tag(T(front ? "ui.board.front" : "ui.board.back"), icon: front ? "Shield" : "Night");
                }
                if (note != null) Text(_tip, note, "red detail wrap refusal");
                if (preview != null)
                {
                    int price = _session.Run.Engine.UnitPrice(State, Player, preview);
                    string effects = OfferEffects(preview, unit, price).detail;
                    if (effects.Length > 0) Text(_tip, effects, "gold detail wrap");
                    Text(_tip, FusionDetail(preview), "detail wrap reserveDetail");
                }
                var advanced = new VisualElement();
                if (_replay == null && enemy.Placement == null) RecruitAffinities(_tip, unit, bearer, advanced);
                var stats = Box(_tip, "row unitSection unitStats");
                void Stat(string icon, string label, int value)
                {
                    var stat = Box(stats, "row");
                    if (icon == "cadran") Glyph(stat, icon);
                    else Icon(stat, icon);
                    Text(stat, label + " <b>" + value + "</b>", "detail").enableRichText = true;
                }
                Stat("Heart", "PV", unit.MaxHealth);
                Stat("Sword", "ATQ", unit.Attack);
                Stat("Shield", "ARM", unit.Armor);
                Stat("Mana", "Mana", unit.MaxMana);
                Stat("cadran", "VIT", unit.Speed);
                if (piece != null)
                {
                    var gauges = Box(_tip, "row gauges");
                    Gauge(gauges, piece.Health, piece.Maximum, "health");
                    if (unit.MaxMana > 0) Gauge(gauges, piece.Mana, unit.MaxMana, "mana");
                }

                var skills = Box(_tip, "unitSection");
                void Ability(string title, string glyph, SkillDefinition skill)
                {
                    var line = Box(skills, "row");
                    Glyph(line, glyph);
                    Text(line, T(title), "detail skillType");
                    Text(line, skill?.Name ?? T("ui.none"), "gold grow wrap skillName");
                    if (!_options.Details || skill == null) return;
                    foreach (var kind in skill.Effects.Select(e => e.Kind).Distinct())
                    {
                        if (kind >= EffectKind.Poison && kind <= EffectKind.FrostWard)
                            EffectIconElement(line, kind, 16);
                        else if (kind is EffectKind.Damage or EffectKind.AttackBuff) Icon(line, "Sword");
                        else if (kind == EffectKind.Heal) Icon(line, "Heart");
                        else if (kind is EffectKind.Shield or EffectKind.ArmorBuff) Icon(line, "Shield");
                        else if (kind is EffectKind.ManaGain or EffectKind.ManaDrain or EffectKind.ManaSteal) Icon(line, "Mana");
                    }
                    string description = SkillText(unit, skill);
                    if (description.Length == 0) return;
                    var label = Text(skills, System.Text.RegularExpressions.Regex.Replace(description,
                        @"[+−-]?\d+(?: %)?", "<color=#ffda83><b>$0</b></color>"), "detail wrap skillDescription");
                    label.enableRichText = true;
                    if (_database?.FindById(unit.Id + "-ult") is RogueLikeGame.Data.SkillData info &&
                        info.DisplayName == skill.Name && !string.IsNullOrWhiteSpace(info.Limitations))
                    {
                        label.pickingMode = PickingMode.Position;
                        label.userData = new ChipHelp(info.Limitations);
                    }
                }
                Ability("ui.offense", range.Glyph, unit.Offensive);
                Ability("ui.combat.turn_special", PrototypeGlyphs.Awakening, unit.Periodic ?? unit.Defensive ?? unit.OnDeath);
                Ability("ui.combat.turn_ult", PrototypeGlyphs.Star, piece?.CurrentUltimate ?? unit.Ultimate);
                if (unit.PhaseTwo != null && piece?.InPhaseTwo != true)
                    Text(_tip, $"À {unit.PhaseThreshold} % de PV · {unit.PhaseTwo.Name}", "detail wrap");
                if (unit.Awakening != null)
                    Text(advanced, T("ui.awakening.line", unit.Awakening.Name, unit.Awakening.Description), "detail wrap awakeningLine");
                else if (_session.Run != null && (preview != null || bearer != null))
                {
                    var options = _session.Run.Engine.AwakeningOptions(preview ?? bearer.Id);
                    if (options.Count == 2)
                        Text(advanced, T("ui.awakening.preview", options[0].Name, options[1].Name), "detail wrap awakeningLine");
                }
                if (advanced.Q(className: "comboChip") != null || advanced.Q(className: "awakeningLine") != null)
                {
                    var more = new Foldout { text = T("ui.unit.more"), value = false };
                    Add(_tip, more, "unitMore");
                    more.Add(advanced);
                }
                if (piece != null)
                {
                    Text(_tip, T("ui.combat.hp_line", piece.Health, piece.Maximum, piece.Mana, piece.Shield), "detail");
                    for (var kind = EffectKind.Poison; kind <= EffectKind.FrostWard; kind++)
                    {
                        int count = piece.Counters[(int)kind];
                        if (count == 0) continue;
                        var line = Box(_tip, "row effectTipRow");
                        var icon = EffectIconElement(line, kind, 18);
                        icon.style.marginRight = 6;
                        var label = Text(line, $"{CombatReplay.EffectName(kind)} · {CombatReplay.Counter(kind, count)}", "detail grow wrap");
                        label.style.color = EffectColor(kind);
                    }
                    string status = piece.DetailStatus(_replay.Time);
                    if (!string.IsNullOrEmpty(status)) Text(_tip, status, "detail");
                }
                if (bearer != null)
                {
                    if (_replay == null && Player.Units.Contains(bearer))
                    {
                        var actions = Box(_tip, "row");
                        foreach (var item in bearer.Items)
                            Click(actions, SlotName(Definition(item).Slot), () => PickItem(item));
                        if (!bearer.Hero) Click(actions, "Vendre", () => Sell(bearer));
                    }
                    Equipment(_tip, bearer);
                }
                if (enemy.Items != null)
                    foreach (string id in enemy.Items)
                    {
                        var item = _session.Run.Engine.ItemById(id);
                        var line = Box(_tip, "row");
                        ItemArt(line, item, 18);
                        Text(line, T("rival.item", item.Name, item.Description), "detail grow");
                    }
            }, manual: true);
            if (unitBubble)
                RegisterUnitBubble(source, unit, piece, enemy, openDetails, onBubbleInspect, bearer);
            if (piece == null)
                BindInspection(source, () =>
                {
                    if (unitBubble) OpenUnitBubbleFor(source);
                    else PinDetails(openDetails);
                });
            return openDetails;
        }

        private static void TerrainTipHeader(VisualElement parent, TerrainKind kind)
        {
            var (glyph, color, help) = TerrainStyle(kind);
            var row = Box(parent, "row terrainTipRow");
            var art = PrototypeGlyphs.TerrainIcon(kind);
            if (art != null)
            {
                var icon = Add(row, new Image { image = art, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "terrainTipIcon");
                icon.style.width = icon.style.height = 28;
                icon.style.flexShrink = 0;
                icon.style.marginRight = 8;
            }
            else
            {
                var fallback = Glyph(row, glyph, 2);
                fallback.style.marginRight = 8;
                fallback.style.backgroundColor = color;
            }
            Text(row, help, "gold wrap detail grow");
        }

        private System.Action Tooltip(VisualElement source, bool tap, bool selected, System.Action fill, bool manual = false)
        {
            void Show()
            {
                if (!UnitBubbleOpen && !_tipPinned && !_shooting && _held == null && source.panel != null) Open();
            }
            void Open()
            {
                if (_mobile && _purchase != null) HideTip();
                _owner = source;
                if (_mobile) _tip.style.height = StyleKeyword.Null;
                _tip.RemoveFromClassList("recruitTip");
                _tip.EnableInClassList("shortTip", source.ClassListContains("marketAction") || source.ClassListContains("padlock"));
                _tip.EnableInClassList("cellTip", source is RuneSlot);
                _tip.EnableInClassList("familyTip", source.ClassListContains("railBadge"));
                _tip.Clear();
                if (source is RuneSlot tile && tile.Terrain != TerrainKind.None)
                {
                    TerrainTipHeader(_tip, tile.Terrain);
                    if (tile.TerrainReason != null) Text(_tip, tile.TerrainReason, "wrap detail");
                }
                fill();
                _tipTimer?.Pause();
                if (_options.Duration > 0)
                    _tipTimer = _tip.schedule.Execute(() =>
                    {
                        if (_owner == source && !_tipPinned && _purchase == null && !_mobile) HideTip();
                    }).StartingIn(_options.Duration * 1000);
                if (_tip is ScrollView scroll) scroll.scrollOffset = Vector2.zero;
                else
                {
                    bool interactive = _tip.ClassListContains("recruitTip");
                    _tip.pickingMode = interactive ? PickingMode.Position : PickingMode.Ignore;
                    if (!interactive)
                        foreach (var item in _tip.Query<VisualElement>().ToList()) item.pickingMode = PickingMode.Ignore;
                }
                _tip.style.display = DisplayStyle.Flex;
                _tip.BringToFront();
                PositionTip(_tip.layout.size);
            }
            void Leave() { if (_owner == source && !_tipPinned) HideTip(keepBubble: UnitBubbleOpen); }
            if (manual) return Open;
            if (_mobile)
            {
                IVisualElementScheduledItem hold = null;
                Vector2 start = default;
                void Cancel() { hold?.Pause(); hold = null; }
                source.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (!e.isPrimary || e.button != 0) return;
                    Cancel();
                    start = e.position;
                    hold = source.schedule.Execute(() =>
                    {
                        if (_held != null || source.panel == null) return;
                        _longPress = source;
                        Show();
                    }).StartingIn(450);
                }, TrickleDown.TrickleDown);
                source.RegisterCallback<PointerMoveEvent>(e =>
                {
                    if (((Vector2)e.position - start).sqrMagnitude >= 64) Cancel();
                }, TrickleDown.TrickleDown);
                source.RegisterCallback<PointerUpEvent>(_ => Cancel(), TrickleDown.TrickleDown);
                source.RegisterCallback<PointerCancelEvent>(_ => Cancel());
                source.RegisterCallback<PointerLeaveEvent>(_ => Cancel());
                source.RegisterCallback<DetachFromPanelEvent>(_ => Cancel());
            }
            source.RegisterCallback<PointerEnterEvent>(e => { if (!_mobile && e.pointerType == PointerType.mouse) Show(); });
            source.RegisterCallback<PointerLeaveEvent>(e => { if (!_mobile && e.pointerType == PointerType.mouse) Leave(); });
            source.RegisterCallback<DetachFromPanelEvent>(_ => Leave());
            if (tap)
            {
                source.focusable = true;
                source.RegisterCallback<ClickEvent>(_ => Show());
                source.RegisterCallback<NavigationSubmitEvent>(_ =>
                {
                    HideUnitBubble();
                    HideTip();
                    Show();
                });
            }
            if (selected && !_mobile)
                source.schedule.Execute(Show);
            if (!_mobile) source.RegisterCallback<BlurEvent>(_ => Leave());
            return Open;
        }
    }
}
