using System;
using System.Linq;
using static RogueLikeGame.UI.UiText;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private LocalOptions _options = new LocalOptions();
        private IVisualElementScheduledItem _tipTimer;
        private bool _muted;
        private Action _rollback;
        private float _deadline;
        private Label _countdown;
        private VisualElement _optionsRoot;
        private static readonly FullScreenMode[] Modes =
            { FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow };

        private static Vector2Int CurrentSize => new Vector2Int(Screen.width, Screen.height);
        private static Vector2Int[] MonitorSizes() => Screen.resolutions
            .Select(r => new Vector2Int(r.width, r.height))
            .Where(s => s.x > 0 && s.y > 0)
            .Append(CurrentSize).Distinct().OrderBy(s => s.x).ThenBy(s => s.y).ToArray();

        private static void ResolveDisplay(LocalOptions o)
        {
            if (o.Mode < 0)
            {
                o.Mode = Array.IndexOf(Modes, Screen.fullScreenMode);
                if (o.Mode < 0) o.Mode = 2;
            }
            if (!MonitorSizes().Contains(new Vector2Int(o.Width, o.Height)))
            {
                o.Width = Screen.width;
                o.Height = Screen.height;
            }
        }

        private void LoadOptions(VisualElement root)
        {
            _optionsRoot = root;
            if (_shotFolder == null && _autoCamp == null)
            {
                _options = LocalOptions.Load(PlayerPrefs.GetInt);
                for (int i = 0; i < _options.Volumes.Length; i++)
                    _options.Volumes[i] = Mathf.RoundToInt(100 * PrototypeAudio.Volume(i));
                _options.Reduced = PlayerPrefs.GetInt(ReducedKey, PlayerPrefs.GetInt("Manor.ReducedEffects")) != 0;
                if (!PlayerPrefs.HasKey(TutorialKey) && PlayerPrefs.HasKey("Manor.Peikko.Done"))
                    PlayerPrefs.SetInt(TutorialKey, PlayerPrefs.GetInt("Manor.Peikko.Done"));
            }
            ResolveDisplay(_options);
            if (_shotFolder == null && _autoCamp == null && !Application.isMobilePlatform &&
                (CurrentSize != new Vector2Int(_options.Width, _options.Height) || Screen.fullScreenMode != Modes[_options.Mode]))
                Screen.SetResolution(_options.Width, _options.Height, Modes[_options.Mode]);
            ApplyLocal();
        }

        private void MuteOnBlur(bool focused)
        {
            bool mute = _options.Mute && !focused;
            if (_muted != mute) AudioListener.pause = _muted = mute;
        }

        private void Mix(LocalOptions o)
        {
            for (int i = 0; i < o.Volumes.Length; i++) _audio.Apply(i, o.Volumes[i] / 100f);
        }

        private void ApplyLocal()
        {
            _reduced = _options.Reduced;
            Mix(_options);
            MuteOnBlur(Application.isFocused);
            if (_shotFolder == null)
            {
                QualitySettings.vSyncCount = _options.VSync ? 1 : 0;
                Application.targetFrameRate = _options.Limit;
            }

            _optionsRoot.EnableInClassList("largeText", _options.Font >= 110);
            _optionsRoot.EnableInClassList("largestText", _options.Font >= 120);
            _resizeScreen?.Invoke();
        }

        private void RestoreDisplay()
        {
            var restore = _rollback;
            _rollback = null;
            restore?.Invoke();
        }

        private void CheckDisplayTimeout()
        {
            if (_rollback == null) return;
            int seconds = Mathf.CeilToInt(_deadline - Time.realtimeSinceStartup);
            if (_countdown.panel == null || seconds <= 0) RestoreDisplay();
            else _countdown.text = T("ui.options.timer", seconds);
        }

        private static readonly string[] OptionTabs = { "audio", "video", "game", "access", "data" };

        private void OpenOptions(bool title, int tab = 0, bool resetShot = false, Action tutorial = null, bool expanded = false)
        {
            var draft = _options.Copy();
            var sizes = MonitorSizes();
            float offset = 0;
            string originName = null;
            void DiscardOr(Action leave)
            {
                if (draft.SameSettings(_options)) leave();
                else Prompt(T("ui.options.discard"), T("ui.options.leave"), leave, () => Show());
            }
            void Exit() => DiscardOr(() =>
            {
                Mix(_options);
                CloseRelic();
                if (title) TitleScreen.Show(this, focus: "options");
                else
                {
                    PreparationMenu();
                    var origin = RelicModal.Q<Button>("options");
                    origin.schedule.Execute(origin.Focus);
                }
            });

            VisualElement Panel(Action back)
            {
                var panel = MenuPanel(back, options: true);
                if (!_mobile)
                {
                    // Compléter le zoom au-delà de la taille que permet le plateau fixe.
                    float zoom = Mathf.Max(1f, _options.Scale / 100f * 1256 / 1280);
                    panel.EnableInClassList("zoomOptions", zoom > 1.07f);
                    panel.style.scale = new Scale(new Vector3(zoom, zoom, 1));
                    panel.style.maxHeight = Length.Percent(96 / zoom);
                    panel.style.maxWidth = Length.Percent(95 / zoom);
                }
                return panel;
            }

            void Prompt(string question, string accept, Action yes, Action cancel, bool timer = false, bool destructive = false)
            {
                if (RelicModal is VisualElement current && current.ClassListContains("optionsFull"))
                    originName = (current.panel?.focusController.focusedElement as Button)?.name;
                var panel = Panel(cancel);
                Text(panel, T("ui.options.title"), "title center");
                Text(panel, question, "wrap center optionQuestion");
                if (timer) _countdown = Text(panel, T("ui.options.timer", 10), "gold center");
                var row = Box(panel, "row");
                var safe = Click(row, timer ? T("ui.options.returnVideo") : T("ui.options.cancel"), cancel, "choice grow");
                Click(row, accept, yes, destructive ? "destructive grow" : "primary grow");
                panel.schedule.Execute(safe.Focus);
            }

            void ResetFinal() => Prompt(T("ui.options.resetFinal"),
                T("ui.options.eraseProfile"), () =>
                {
                    LocalOptions.ResetProfile(PlayerPrefs.DeleteKey);
                    PlayerPrefs.Save();
                    Show(T("ui.options.profileReset"));
                }, () => Show(), destructive: true);

            void Apply()
            {
                originName = "apply";
                void Save()
                {
                    _rollback = null;
                    if (_options.Speed != draft.Speed && _replay != null) SetPlaybackSpeed(draft.Speed);
                    _options = draft.Copy();
                    _options.Save(PlayerPrefs.SetInt);
                    PlayerPrefs.Save();
                    ApplyLocal();
                    Show(T("ui.options.applied"));
                }
                if (draft.Mode == _options.Mode && draft.Width == _options.Width && draft.Height == _options.Height)
                {
                    Save();
                    return;
                }
                var previous = CurrentSize;
                var mode = Screen.fullScreenMode;
                _rollback = () =>
                {
                    Screen.SetResolution(previous.x, previous.y, mode);
                    draft.Mode = _options.Mode;
                    draft.Width = _options.Width;
                    draft.Height = _options.Height;
                    if (_countdown?.panel != null) Show(T("ui.options.videoRestored"));
                };
                _deadline = Time.realtimeSinceStartup + 10;
                Screen.SetResolution(draft.Width, draft.Height, Modes[draft.Mode]);
                Prompt(T("ui.options.keepQuestion"), T("ui.options.keep"), Save, RestoreDisplay, true);
            }

            void Show(string status = "")
            {
                var panel = Panel(Exit);
                Mix(draft);
                panel.AddToClassList("optionsFull");
                var head = Box(panel, "row");
                Text(head, T("ui.options.title"), "title grow");
                var feedback = Text(head, status, "gold wrap");
                if (status.Length > 0) feedback.schedule.Execute(() => feedback.text = "").StartingIn(3500);
                var tabs = Box(panel, "row optionTabs");
                Button active = null;
                for (int i = 0; i < OptionTabs.Length; i++)
                {
                    int target = i;
                    var button = Click(tabs, T("ui.options." + OptionTabs[i]), () =>
                    {
                        if (tab == target) return;
                        offset = 0;
                        tab = target;
                        Show();
                    }, "choice grow");
                    if (target == tab)
                    {
                        button.AddToClassList("activeTab");
                        active = button;
                    }
                }
                var returnTo = originName;
                originName = null;
                var body = Add(panel, new ScrollView(), "optionsBody");
                ScrollOnFocus(body);
                float restoreOffset = offset;
                body.schedule.Execute(() => body.scrollOffset = new Vector2(0, restoreOffset));
                body.verticalScroller.valueChanged += y => offset = y;
                VisualElement section = body;

                Button Cycle(string label, string[] values, int index, Action<int> set, bool binary = false)
                {
                    var row = Box(section, "row optionRow");
                    Text(row, label, "wrap grow");
                    Button button = null;
                    VisualElement check = null;
                    void Refresh()
                    {
                        button.text = binary ? values[index] : T("ui.options.cycle", values[index]);
                        if (!binary) return;
                        button.EnableInClassList("checkedValue", index == 1);
                        check.style.visibility = index == 1 ? Visibility.Visible : Visibility.Hidden;
                    }
                    void Step(int delta)
                    {
                        index = (index + delta + values.Length) % values.Length;
                        set(index);
                        Refresh();
                    }
                    button = Click(row, "", () => Step(1), "choice optionValue");
                    button.enableRichText = false;
                    if (binary)
                    {
                        var box = Box(button, "optionCheck");
                        box.pickingMode = PickingMode.Ignore;
                        check = Glyph(box, PrototypeGlyphs.Check, 2);
                    }
                    Refresh();
                    button.RegisterCallback<NavigationMoveEvent>(e =>
                    {
                        if (e.direction != NavigationMoveEvent.Direction.Left && e.direction != NavigationMoveEvent.Direction.Right) return;
                        Step(e.direction == NavigationMoveEvent.Direction.Left ? -1 : 1);
                        e.StopPropagation();
                    });
                    return button;
                }
                void Toggle(string label, bool value, Action<bool> set) =>
                    Cycle(label, new[] { T("ui.options.no"), T("ui.options.yes") }, value ? 1 : 0, i => set(i == 1), true);
                void Pick(string label, int[] choices, int value, Func<int, string> format, Action<int> set) =>
                    Cycle(label, choices.Select(format).ToArray(), Math.Max(0, Array.IndexOf(choices, value)), i => set(choices[i]));
                void Slider(string label, int min, int max, int value, Action<int> set, int bus = -1)
                {
                    var row = Box(body, "row optionRow");
                    Text(row, label, "wrap grow");
                    var slider = Add(row, new SliderInt(min, max) { value = value }, "optionSlider");
                    var percent = Text(row, value + " %", "gold percent");
                    bool dirty = false;
                    slider.RegisterValueChangedCallback(e =>
                    {
                        set(e.newValue);
                        percent.text = e.newValue + " %";
                        if (bus < 0) return;
                        _audio.Apply(bus, e.newValue / 100f);
                        dirty = true;
                    });
                    void Preview()
                    {
                        if (!dirty) return;
                        dirty = false;
                        _audio.Play(bus == 2 ? Sound.CmbHitHeavy : bus == 1 ? Sound.Victory : Sound.UiClick);
                    }
                    slider.RegisterCallback<PointerUpEvent>(_ => Preview(), TrickleDown.TrickleDown);
                    slider.RegisterCallback<PointerCaptureOutEvent>(_ => Preview(), TrickleDown.TrickleDown);
                    slider.RegisterCallback<NavigationMoveEvent>(e =>
                    {
                        if (e.direction != NavigationMoveEvent.Direction.Left && e.direction != NavigationMoveEvent.Direction.Right) return;
                        slider.value += e.direction == NavigationMoveEvent.Direction.Left ? -1 : 1;
                        e.StopImmediatePropagation();
                    }, TrickleDown.TrickleDown);
                    slider.RegisterCallback<KeyUpEvent>(_ => Preview());
                    slider.RegisterCallback<FocusOutEvent>(_ => Preview());
                }

                switch (tab)
                {
                    case 0:
                        string[] labels = { T("ui.options.master"), T("ui.options.music"), T("ui.options.effects"), T("ui.options.ambient") };
                        for (int i = 0; i < labels.Length; i++)
                        {
                            int bus = i;
                            Slider(labels[i], 0, 100, draft.Volumes[i], v => draft.Volumes[bus] = v, bus);
                        }
                        Toggle(T("ui.options.mute"), draft.Mute, v => draft.Mute = v);
                        break;
                    case 1:
                        Cycle(T("ui.options.display"), new[] { T("ui.options.full"), T("ui.options.window"), T("ui.options.borderless") }, draft.Mode,
                            i => draft.Mode = i).SetEnabled(!Application.isMobilePlatform);
                        Cycle(T("ui.options.resolution"), sizes.Select(s => $"{s.x} × {s.y}").ToArray(),
                            Math.Max(0, Array.IndexOf(sizes, new Vector2Int(draft.Width, draft.Height))),
                            i => { draft.Width = sizes[i].x; draft.Height = sizes[i].y; }).SetEnabled(!Application.isMobilePlatform);
                        Toggle(T("ui.options.sync"), draft.VSync, v => draft.VSync = v);
                        Pick(T("ui.options.fps"), LocalOptions.Limits, draft.Limit, v => v < 0 ? T("ui.options.unlimited") : v.ToString(), v => draft.Limit = v);
                        if (!_mobile) Slider(T("ui.options.scale"), 90, 125, draft.Scale, v => draft.Scale = v);
                        Text(body, T(_mobile ? "ui.options.compactHint" : "ui.options.scaleHint"), "detail wrap");
                        Text(body, T("ui.options.syncHint"), "detail wrap");
                        break;
                    case 2:
                        Pick(T("ui.options.speed"), LocalOptions.Speeds, draft.Speed, v => "× " + v, v => draft.Speed = v);
                        Toggle(T("ui.options.confirm"), draft.Confirm, v => draft.Confirm = v);
                        Toggle(T("ui.options.numbers"), draft.Numbers, v => draft.Numbers = v);
                        Toggle(T("ui.options.details"), draft.Details, v => draft.Details = v);
                        Toggle(T("ui.options.shake"), draft.Shake, v => draft.Shake = v);
                        Button variants = null;
                        VisualElement advanced = null;
                        void UpdateVariants()
                        {
                            variants.text = T(expanded ? "ui.options.less" : "ui.options.more", T("ui.options.variants"));
                            variants.EnableInClassList("expanded", expanded);
                            advanced.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
                        }
                        variants = Click(body, "", () => { expanded = !expanded; UpdateVariants(); }, "choice variants");
                        advanced = Box(body, "advancedOptions");
                        UpdateVariants();
                        section = advanced;
                        Text(advanced, T("ui.options.variantsHint"), "detail wrap");
                        Pick(T("ui.options.fusion"), new[] { 0, 1, 2, 3 }, draft.StarsVariant,
                            v => new[] { T("ui.options.e0"), T("ui.options.e1"), T("ui.options.e2"), T("ui.options.e3") }[v],
                            v => draft.StarsVariant = v);
                        Pick(T("ui.options.retry"), new[] { 0, 1, 2, 3 }, draft.RetryVariant,
                            v => new[] { T("ui.options.r0"), T("ui.options.r1"), T("ui.options.r2"), T("ui.options.r3") }[v],
                            v => draft.RetryVariant = v);
                        section = body;
                        var tutorialButton = Click(body, title ? T("ui.options.tutorial") : T("ui.options.tutorialLater"), () =>
                        {
                            if (tutorial != null)
                            {
                                DiscardOr(() => { Mix(_options); CloseRelic(); tutorial(); });
                                return;
                            }
                            PlayerPrefs.SetInt(TutorialKey, 0);
                            PlayerPrefs.Save();
                            originName = "tutorial";
                            Show(T("ui.options.tutorialOn"));
                        }, "choice");
                        tutorialButton.name = "tutorial";
                        Text(body, T("ui.options.discovery"), "detail wrap");
                        break;
                    case 3:
                        Toggle(T("ui.options.reduced"), draft.Reduced, v => draft.Reduced = v);
                        Label sample = null;
                        void PreviewFont(int size)
                        {
                            draft.Font = size;
                            sample.style.fontSize = size >= 120 ? 20 : size >= 110 ? 18 : 16;
                        }
                        Pick(T("ui.options.font"), new[] { 100, 110, 125 }, draft.Font, v => v + " %", PreviewFont);
                        sample = Text(body, T("ui.options.sample"), "detail wrap fontSample");
                        PreviewFont(draft.Font);
                        Toggle("Afficher les PV en chiffres sur les barres", draft.HealthNumbers, v => draft.HealthNumbers = v);
                        Toggle(T("ui.options.contrast"), draft.Contrast, v => draft.Contrast = v);
                        Pick(T("ui.options.duration"), LocalOptions.Durations, draft.Duration,
                            v => v == 0 ? T("ui.options.forever") : v + " s", v => draft.Duration = v);
                        break;
                    case 4:
                        Text(body, T("ui.title.domain"), "title");
                        Text(body, T("ui.options.profileHint"), "wrap");
                        var resetProfile = Click(body, T("ui.options.profileButton"), () =>
                            Prompt(T("ui.options.profileQuestion"),
                                T("ui.options.next"), ResetFinal, () => Show()), "destructive");
                        resetProfile.name = "resetProfile";
                        resetProfile.SetEnabled(title);
                        var deleteRun = Click(body, T("ui.options.eraseButton"), () =>
                            Prompt(title ? T("ui.options.eraseQuestion") :
                                T("ui.options.abandonQuestion"),
                                T("ui.options.erase"), () =>
                                {
                                    ForgetSave();
                                    if (title) Show(T("ui.options.erased"));
                                    else
                                    {
                                        Mix(_options);
                                        CloseRelic();
                                        CreateRun(ReferenceSeed);
                                        Title();
                                    }
                                }, () => Show(), destructive: true), "destructive");
                        deleteRun.name = "deleteRun";
                        bool canDelete = title ? PlayerPrefs.HasKey(SaveKey) : State.Players.Length == 1;
                        deleteRun.SetEnabled(canDelete);
                        if (!canDelete) Text(body, T(title ? "ui.options.noSave" : "ui.options.soloOnly"), "detail wrap");
                        if (!title) Text(body, T("ui.options.profileUnavailable"), "gold wrap");
                        Text(body, T("ui.options.version") + Application.version, "detail");
                        break;
                }
                var footer = Box(panel, "row optionFooter");
                Click(footer, T("ui.options.apply"), Apply, "primary grow").name = "apply";
                Click(footer, T("ui.options.defaultButton"), () => Prompt(T("ui.options.defaults"), T("ui.options.restore"), () =>
                {
                    draft = new LocalOptions { Mode = 2, Width = Screen.currentResolution.width, Height = Screen.currentResolution.height };
                    if (_mobile) draft.Scale = _options.Scale;
                    if (Application.isMobilePlatform)
                    {
                        draft.Mode = _options.Mode;
                        draft.Width = _options.Width;
                        draft.Height = _options.Height;
                    }
                    ResolveDisplay(draft);
                    Show(T("ui.options.restored"));
                }, () => Show()), "choice grow").name = "defaults";
                Click(footer, T("ui.options.back"), Exit, "discreet grow").name = "back";
                var targetButton = string.IsNullOrEmpty(returnTo) ? null : panel.Q<Button>(returnTo);
                panel.schedule.Execute((targetButton != null && targetButton.enabledInHierarchy ? targetButton : active).Focus);
                // Une transition réseau peut fermer le panneau sans passer par Retour.
                panel.RegisterCallback<DetachFromPanelEvent>(e =>
                {
                    if (e.target == panel) Mix(_options);
                });
            }
            if (resetShot) ResetFinal();
            else Show();
        }
    }
}
