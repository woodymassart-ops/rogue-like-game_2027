using static RogueLikeGame.UI.UiText;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using PointerType = UnityEngine.UIElements.PointerType;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private const string ReducedKey = "Manor.ReducedEffects";
        private bool _reduced;
        private VisualElement _tip;
        private VisualElement _owner;
        private float _pixels = 1;
        private PanelSettings _panel;
        private float _originalScale;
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

        private static void SetBounds(VisualElement element, float x, float y, float width, float height)
        {
            var style = element.style;
            if (style.left != new StyleLength(x)) style.left = x;
            if (style.top != new StyleLength(y)) style.top = y;
            if (style.width != new StyleLength(width)) style.width = width;
            if (style.height != new StyleLength(height)) style.height = height;
        }

        private void SetupPage(VisualElement root)
        {
            _reduced = PlayerPrefs.GetInt(ReducedKey) != 0;
            _panel = GetComponent<UIDocument>().panelSettings;
            _originalScale = _panel.scale;
            _decor = Box(root, "decor");
            _decor.pickingMode = PickingMode.Ignore;
            var viewport = Box(root, "viewport canvas");
            _page = Box(viewport, "page");
            _tip = Box(root, "tip");
            _tip.pickingMode = PickingMode.Ignore;
            OnSizeChanged(_tip, PositionTip);
            HideTip();
            root.RegisterCallback<PointerDownEvent>(_ => HideTip(), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationCancelEvent>(_ => HideTip());
            Rect previous = default;
            Vector2 size = default;
            var guard = new LayoutGuard();
            void Resize()
            {
                var safe = Screen.safeArea;
                var screen = new Vector2(Screen.width, Screen.height);
                if (safe.width <= 0 || safe.height <= 0) safe = new Rect(Vector2.zero, screen);
                if (screen.x <= 0 || screen.y <= 0 || (previous == safe && size == screen)) return;
                if (!guard.Allow(viewport)) return;
                // PanelSettings en mode Expand, référence 1280 × 720.
                float fit = Mathf.Min(screen.x / 1280, screen.y / 720);
                float available = Mathf.Min(safe.width / 1280, safe.height / 720);
                previous = safe;
                size = screen;
                _pixels = available < 1 ? available : Mathf.Floor(available * 2) / 2;
                float scale = _pixels / fit;
                if (!Mathf.Approximately(_panel.scale, scale)) _panel.scale = scale;
                PlaceDecor(screen);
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

        private static void OnSizeChanged(VisualElement element, System.Action<Vector2> resize)
        {
            var guard = new LayoutGuard();
            Vector2? last = null;
            element.RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (e.oldRect.size == e.newRect.size) return;
                if (last == e.newRect.size || !guard.Allow(element)) return;
                last = e.newRect.size;
                resize(e.newRect.size);
            });
        }

        private void OnDestroy()
        {
            if (_panel != null) _panel.scale = _originalScale;
            foreach (var mask in _masks.Values) Destroy(mask);
        }

        private void ClearPage()
        {
            HideTip();
            _stage = _runeFloor = _highlights = null;
            if (_foreground.parent != _decor) _decor.Add(_foreground);
            _foreground.style.opacity = 1;
            _page.RemoveFromClassList("salon");
            _page.Clear();
            _page.RemoveFromClassList("home");
        }

        // Premier bouton utile : jamais « Recommencer », qui efface la partie.
        private void FocusFirst() => _page.schedule.Execute(() =>
            _page.Query<Button>().Where(b => !b.ClassListContains("restart") && b.enabledInHierarchy).First()?.Focus());

        private void Title()
        {
            _audio.Theme(Sound.Titre);
            Boot("Title / construction du menu");
            ClearPage();
            _page.AddToClassList("home");
            var menu = KitWindow(_page, "menu");
            Text(menu, T("ui.title.tagline"), "crest");
            Text(menu, T("ui.title.game"), "logo");
            Click(menu, T("ui.title.play"), Prepare, "primary");
            Click(menu, T("ui.replay"), () =>
            {
                _lesson = Lesson.Buy;
                Prepare();
            }, "choice");
            string Caption() => T("ui.options.reduced_fx") + " · " + T(_reduced ? "ui.options.reduced_fx.on" : "ui.options.reduced_fx.off");
            Button toggle = null;
            toggle = Click(menu, Caption(), () =>
            {
                _reduced = !_reduced;
                PlayerPrefs.SetInt(ReducedKey, _reduced ? 1 : 0);
                toggle.text = Caption();
            }, "choice");
            string[] labels = { "Général", "Musique", "Effets", "Interface" };
            for (int i = 0; i < labels.Length; i++)
            {
                int bus = i;
                var row = Box(menu, "row volume");
                Text(row, labels[i], "copy");
                var slider = Add(row, new SliderInt(0, 20)
                    { value = Mathf.RoundToInt(PrototypeAudio.Volume(bus) * 20) }, "grow");
                slider.RegisterValueChangedCallback(e =>
                {
                    float volume = e.newValue / 20f;
                    PlayerPrefs.SetFloat(PrototypeAudio.Parameters[bus], volume);
                    _audio.Apply(bus, volume);
                });
            }
            if (!Application.isMobilePlatform) Click(menu, T("ui.title.quit"), () => Application.Quit(), "choice");
            FocusFirst();
        }

        private static void Icon(VisualElement parent, string key)
        {
            var art = Resources.Load<Texture2D>("Manor/" + key);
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
            // Synergies : la bulle descend sur l'étal, à droite de la colonne, pour laisser voir le plateau illuminé.
            if (_owner.ClassListContains("family"))
            {
                _tip.style.left = Mathf.Max(safe.xMin / _pixels, rect.xMin);
                _tip.style.top = Mathf.Max(top, bottom - size.y - 4);
                return;
            }
            _tip.style.left = Mathf.Clamp(rect.center.x - size.x / 2, safe.xMin / _pixels, safe.xMax / _pixels - size.x);
            _tip.style.top = Mathf.Clamp(y, top, bottom - size.y);
        }

        private void HideTip()
        {
            _owner = null;
            _tip.style.display = DisplayStyle.None;
        }

        /// <param name="note">Ligne d'alerte (rang déconseillé) ajoutée en tête.</param>
        /// <param name="preview">Identifiant d'une offre de l'étal : la fiche annonce les Éveils possibles à ★★.</param>
        private System.Action Inspect(VisualElement source, UnitDefinition unit, bool tap = true, bool selected = false,
            CombatReplay.Piece piece = null, string note = null, string preview = null, RogueLikeGame.Gameplay.Run.RunUnit bearer = null)
        {
            return Tooltip(source, tap, selected, () =>
            {
                var heading = Box(_tip, "row");
                Icon(heading, unit.Element.ToString());
                Text(heading, unit.Name + " / " + ElementName(unit.Element), "gold");
                if (unit.Stars > 1) StarRow(heading, unit.Stars, 2, "tipStars");
                if (note != null) Text(_tip, note, "red detail");
                if (unit.Awakening != null)
                    Text(_tip, T("ui.awakening.line", unit.Awakening.Name, unit.Awakening.Description), "detail awakeningLine");
                if (preview != null && _run != null)
                {
                    var options = _run.Engine.AwakeningOptions(preview);
                    if (options.Count == 2)
                        Text(_tip, T("ui.awakening.preview", options[0].Name, options[1].Name), "detail awakeningLine");
                }
                var gauges = Box(_tip, "row gauges");
                Gauge(gauges, piece?.Health ?? unit.MaxHealth, piece?.Maximum ?? unit.MaxHealth, "health");
                if (unit.MaxMana > 0) Gauge(gauges, piece?.Mana ?? unit.StartingMana, unit.MaxMana, "mana");
                var stats = Box(_tip, "row");
                void Stat(string icon, int value)
                {
                    Icon(stats, icon);
                    Text(stats, value + "   ");
                }
                Stat("Heart", unit.MaxHealth);
                Stat("Sword", unit.Attack);
                Stat("Shield", unit.Armor);
                Stat("Mana", unit.MaxMana);
                Text(stats, T("ui.stat.speed") + " " + unit.Speed);
                Text(_tip, T("ui.offense") + "  ·  " + unit.Offensive.Name, "detail");
                var special = unit.Periodic ?? unit.Defensive ?? unit.OnDeath;
                if (special != null) Text(_tip, T("ui.combat.turn_special") + "  ·  " + special.Name, "detail");
                Text(_tip, T("ui.combat.turn_ult") + "  ·  " + (unit.Ultimate?.Name ?? T("ui.none")), "detail");
                if (piece != null)
                {
                    Text(_tip, T("ui.combat.hp_line", piece.Health, piece.Maximum, piece.Mana, piece.Shield), "detail");
                    Text(_tip, piece.Status(_replay.Time), "detail");
                }
                if (bearer != null) Equipment(_tip, bearer);
                Text(_tip, Story(unit.Id, "bio"), "detail");
            });
        }

        private System.Action Tooltip(VisualElement source, bool tap, bool selected, System.Action fill)
        {
            void Show()
            {
                if (!_shooting && _held == null) Open();
            }
            void Open()
            {
                _owner = source;
                _tip.Clear();
                fill();
                foreach (var item in _tip.Query<VisualElement>().ToList()) item.pickingMode = PickingMode.Ignore;
                _tip.style.display = DisplayStyle.Flex;
                PositionTip(_tip.layout.size);
            }
            void Leave() { if (_owner == source) HideTip(); }
            source.RegisterCallback<PointerEnterEvent>(e => { if (e.pointerType == PointerType.mouse) Show(); });
            source.RegisterCallback<PointerLeaveEvent>(e => { if (e.pointerType == PointerType.mouse) Leave(); });
            source.RegisterCallback<DetachFromPanelEvent>(_ => Leave());
            if (tap)
            {
                source.focusable = true;
                source.RegisterCallback<ClickEvent>(_ => Show());
                source.RegisterCallback<NavigationSubmitEvent>(_ => Show());
            }
            if (selected) source.schedule.Execute(Show);
            source.RegisterCallback<BlurEvent>(_ => Leave());
            return Open;
        }
    }
}
