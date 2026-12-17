using System;
using System.Linq;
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
            if (_shotFolder == null)
            {
                _options = LocalOptions.Load(PlayerPrefs.GetInt);
                for (int i = 0; i < _options.Volumes.Length; i++)
                    _options.Volumes[i] = Mathf.RoundToInt(100 * PrototypeAudio.Volume(i));
                _options.Reduced = PlayerPrefs.GetInt(ReducedKey, PlayerPrefs.GetInt("Manor.ReducedEffects")) != 0;
                if (!PlayerPrefs.HasKey(TutorialKey) && PlayerPrefs.HasKey("Manor.Peikko.Done"))
                    PlayerPrefs.SetInt(TutorialKey, PlayerPrefs.GetInt("Manor.Peikko.Done"));
            }
            ResolveDisplay(_options);
            if (_shotFolder == null && !Application.isMobilePlatform &&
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
            else _countdown.text = $"Retour automatique dans {seconds} s";
        }

        private static readonly string[] OptionTabs = { "Son", "Vidéo", "Jeu", "Accessibilité", "Données" };

        private void OpenOptions(bool title, int tab = 0, bool resetShot = false, Action tutorial = null)
        {
            var draft = _options.Copy();
            var sizes = MonitorSizes();
            void Exit()
            {
                Mix(_options);
                CloseRelic();
                if (title) Title();
                else PreparationMenu();
            }

            VisualElement Panel(Action back)
            {
                var panel = MenuPanel(back);
                panel.AddToClassList("optionsPanel");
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

            void Prompt(string question, string accept, Action yes, Action cancel, bool timer = false)
            {
                var panel = Panel(cancel);
                Text(panel, "Options", "title center");
                Text(panel, question, "wrap center optionQuestion");
                if (timer) _countdown = Text(panel, "Retour automatique dans 10 s", "gold center");
                var row = Box(panel, "row");
                var safe = Click(row, timer ? "Rétablir" : "Annuler", cancel, "choice grow");
                Click(row, accept, yes, "primary grow");
                panel.schedule.Execute(safe.Focus);
            }

            void ResetFinal() => Prompt("Dernière confirmation · Effacer toute la progression du Domaine ? Cette action est irréversible.",
                "Effacer le profil", () =>
                {
                    LocalOptions.ResetProfile(PlayerPrefs.DeleteKey);
                    PlayerPrefs.Save();
                    Show("Profil réinitialisé");
                }, () => Show());

            void Apply()
            {
                void Save()
                {
                    _rollback = null;
                    if (_options.Speed != draft.Speed && State?.Players.Length == 1 && _replay == null)
                        _speed = draft.Speed;
                    _options = draft.Copy();
                    _options.Save(PlayerPrefs.SetInt);
                    PlayerPrefs.Save();
                    ApplyLocal();
                    Show("Options enregistrées");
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
                    if (_countdown?.panel != null) Show("Affichage rétabli");
                };
                _deadline = Time.realtimeSinceStartup + 10;
                Screen.SetResolution(draft.Width, draft.Height, Modes[draft.Mode]);
                Prompt("Conserver ce mode d’affichage ?", "Conserver", Save, RestoreDisplay, true);
            }

            void Show(string status = "")
            {
                var panel = Panel(Exit);
                Mix(draft);
                panel.AddToClassList("optionsFull");
                var head = Box(panel, "row");
                Text(head, "Options", "title grow");
                Text(head, status, "gold");
                var tabs = Box(panel, "row optionTabs");
                Button active = null;
                for (int i = 0; i < OptionTabs.Length; i++)
                {
                    int target = i;
                    var button = Click(tabs, OptionTabs[i], () => { tab = target; Show(); }, "choice grow");
                    if (target == tab)
                    {
                        button.AddToClassList("activeTab");
                        active = button;
                    }
                }
                panel.schedule.Execute(active.Focus);
                var body = Add(panel, new ScrollView(), "optionsBody");
                body.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                body.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                body.RegisterCallback<FocusInEvent>(e =>
                {
                    if (e.target is VisualElement control && control != body && body.Contains(control))
                        body.ScrollTo(control);
                });

                Button Cycle(string label, string[] values, int index, Action<int> set)
                {
                    var row = Box(body, "row optionRow");
                    Text(row, label, "wrap grow");
                    Button button = null;
                    void Step(int delta)
                    {
                        index = (index + delta + values.Length) % values.Length;
                        set(index);
                        button.text = values[index];
                    }
                    button = Click(row, values[index], () => Step(1), "choice optionValue");
                    button.RegisterCallback<NavigationMoveEvent>(e =>
                    {
                        if (e.direction != NavigationMoveEvent.Direction.Left && e.direction != NavigationMoveEvent.Direction.Right) return;
                        Step(e.direction == NavigationMoveEvent.Direction.Left ? -1 : 1);
                        e.StopPropagation();
                    });
                    return button;
                }
                void Toggle(string label, bool value, Action<bool> set) =>
                    Cycle(label, new[] { "Non", "Oui" }, value ? 1 : 0, i => set(i == 1));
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
                        string[] labels = { "Général", "Musique", "Effets", "Ambiance et interface" };
                        for (int i = 0; i < labels.Length; i++)
                        {
                            int bus = i;
                            Slider(labels[i], 0, 100, draft.Volumes[i], v => draft.Volumes[bus] = v, bus);
                        }
                        Toggle("Couper le son en arrière-plan", draft.Mute, v => draft.Mute = v);
                        break;
                    case 1:
                        Cycle("Affichage", new[] { "Plein écran", "Fenêtré", "Fenêtré sans bordure" }, draft.Mode,
                            i => draft.Mode = i).SetEnabled(!Application.isMobilePlatform);
                        Cycle("Résolution", sizes.Select(s => $"{s.x} × {s.y}").ToArray(),
                            Math.Max(0, Array.IndexOf(sizes, new Vector2Int(draft.Width, draft.Height))),
                            i => { draft.Width = sizes[i].x; draft.Height = sizes[i].y; }).SetEnabled(!Application.isMobilePlatform);
                        Toggle("Synchronisation verticale", draft.VSync, v => draft.VSync = v);
                        Pick("Images par seconde", LocalOptions.Limits, draft.Limit, v => v < 0 ? "Illimité" : v.ToString(), v => draft.Limit = v);
                        Slider("Taille de l’interface", 90, 125, draft.Scale, v => draft.Scale = v);
                        Text(body, "La synchronisation verticale a priorité sur la limite d’images.", "detail wrap");
                        break;
                    case 2:
                        Pick("Vitesse des combats en solo", LocalOptions.Speeds, draft.Speed, v => "× " + v, v => draft.Speed = v);
                        Toggle("Confirmer avant de vendre", draft.Confirm, v => draft.Confirm = v);
                        Toggle("Afficher les dégâts chiffrés", draft.Numbers, v => draft.Numbers = v);
                        Toggle("Infobulles détaillées", draft.Details, v => draft.Details = v);
                        Toggle("Secousses d’écran", draft.Shake, v => draft.Shake = v);
                        // Variantes d’équilibrage (#155) : une ligne d’aide seulement, l’onglet doit tenir sans défilement en 720p.
                        Text(body, "Équilibrage (test) · prochaine partie · en ligne, l’hôte choisit", "detail wrap");
                        Pick("Fusion 3★", new[] { 0, 1, 2, 3 }, draft.StarsVariant,
                            v => new[] { "E0 · Classique", "E1 · Deux 2★", "E2 · Boutique", "E3 · Les deux" }[v],
                            v => draft.StarsVariant = v);
                        Pick("Après défaite", new[] { 0, 1, 2, 3 }, draft.RetryVariant,
                            v => new[] { "R0 · Classique", "R1 · Butin", "R2 · Détermination", "R3 · Tout + aperçu" }[v],
                            v => draft.RetryVariant = v);
                        Click(body, title ? "Relancer le tutoriel" : "Relancer le tutoriel à la prochaine partie solo", () =>
                        {
                            if (tutorial != null)
                            {
                                Mix(_options);
                                CloseRelic();
                                tutorial();
                                return;
                            }
                            PlayerPrefs.SetInt(TutorialKey, 0);
                            PlayerPrefs.Save();
                            Show("Tutoriel réactivé");
                        }, "choice");
                        Text(body, "Mode Découverte · Au Domaine, pour les 2 premières parties solo à Menace 0.", "detail wrap");
                        break;
                    case 3:
                        Toggle("Mouvements réduits", draft.Reduced, v => draft.Reduced = v);
                        Pick("Taille du texte", new[] { 100, 110, 125 }, draft.Font, v => v + " %", v => draft.Font = v);
                        Toggle("Contours des unités à contraste élevé", draft.Contrast, v => draft.Contrast = v);
                        Pick("Durée des infobulles", LocalOptions.Durations, draft.Duration,
                            v => v == 0 ? "Sans limite" : v + " s", v => draft.Duration = v);
                        break;
                    case 4:
                        Text(body, "Domaine Steinhart", "title");
                        Text(body, "Le profil contient les héros débloqués, les améliorations et la progression du Domaine.", "wrap");
                        Click(body, "Réinitialiser le profil du Domaine", () =>
                            Prompt("La perte de progression est irréversible. La sauvegarde de partie sera conservée.",
                                "Continuer", ResetFinal, () => Show()), "choice").SetEnabled(title);
                        Click(body, "Effacer la partie en cours", () =>
                            Prompt(title ? "Effacer définitivement la partie sauvegardée ? Le Domaine sera conservé." :
                                "Abandonner la partie et effacer sa sauvegarde ? Tu reviendras au titre. Cette action est irréversible.",
                                "Effacer la partie", () =>
                                {
                                    ForgetSave();
                                    if (title) Show("Partie effacée");
                                    else
                                    {
                                        Mix(_options);
                                        CloseRelic();
                                        CreateRun(ReferenceSeed);
                                        Title();
                                    }
                                }, () => Show()), "choice")
                            .SetEnabled(title ? PlayerPrefs.HasKey(SaveKey) : State.Players.Length == 1);
                        if (!title) Text(body, "Pour réinitialiser le Domaine, reviens au titre.", "gold wrap");
                        Text(body, "Version du jeu · " + Application.version, "detail");
                        break;
                }
                var footer = Box(panel, "row optionFooter");
                Click(footer, "Appliquer", Apply, "primary grow");
                Click(footer, "Par défaut", () =>
                {
                    draft = new LocalOptions { Mode = 2, Width = Screen.currentResolution.width, Height = Screen.currentResolution.height };
                    if (Application.isMobilePlatform)
                    {
                        draft.Mode = _options.Mode;
                        draft.Width = _options.Width;
                        draft.Height = _options.Height;
                    }
                    ResolveDisplay(draft);
                    Show("Valeurs par défaut · à appliquer");
                }, "choice grow");
                Click(footer, "Retour", Exit, "choice grow");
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
