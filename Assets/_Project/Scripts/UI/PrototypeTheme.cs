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

        private void SetupPage(VisualElement root)
        {
            _reduced = PlayerPrefs.GetInt(ReducedKey) != 0;
            _panel = GetComponent<UIDocument>().panelSettings;
            _originalScale = _panel.scale;
            var scroll = Add(root, new ScrollView(ScrollViewMode.VerticalAndHorizontal), "viewport");
            scroll.contentContainer.AddToClassList("canvas");
            _page = Box(scroll.contentContainer, "page");
            _tip = Box(root, "tip");
            _tip.pickingMode = PickingMode.Ignore;
            HideTip();
            root.RegisterCallback<PointerDownEvent>(_ => HideTip(), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationCancelEvent>(_ => HideTip());
            Rect previous = default;
            Vector2 size = default;
            void Resize()
            {
                var safe = Screen.safeArea;
                var screen = new Vector2(Screen.width, Screen.height);
                if (screen.x <= 0 || screen.y <= 0 || (previous == safe && size == screen)) return;
                previous = safe;
                size = screen;
                // PanelSettings en mode Expand, référence 1280 × 720.
                float fit = Mathf.Min(screen.x / 1280, screen.y / 720);
                _pixels = Mathf.Max(1, Mathf.Min(safe.width / 1280, safe.height / 720));
                _panel.scale = _pixels / fit;
                scroll.style.left = safe.xMin / _pixels;
                scroll.style.top = (screen.y - safe.yMax) / _pixels;
                scroll.style.width = safe.width / _pixels;
                scroll.style.height = safe.height / _pixels;
                scroll.contentContainer.style.minWidth = safe.width / _pixels;
                scroll.contentContainer.style.minHeight = safe.height / _pixels;
                HideTip();
            }
            Resize();
            root.schedule.Execute(Resize).Every(200);
        }

        private void OnDestroy()
        {
            if (_panel != null) _panel.scale = _originalScale;
            foreach (var mask in _masks.Values) Destroy(mask);
        }

        private void ClearPage()
        {
            HideTip();
            _page.Clear();
            _page.RemoveFromClassList("home");
        }

        private void FocusFirst() => _page.schedule.Execute(() => _page.Q<Button>()?.Focus());

        private void Title()
        {
            ClearPage();
            _page.AddToClassList("home");
            var menu = Box(_page, "menu");
            Text(menu, "MAISON  STEINHART", "crest");
            Text(menu, "Rogue Like Game", "logo");
            Click(menu, "Jouer", Prepare, "primary");
            string Caption() => "Effets réduits   ·   " + (_reduced ? "Oui" : "Non");
            var toggle = Add(menu, new Button { text = Caption() }, "action choice");
            toggle.clicked += () =>
            {
                _reduced = !_reduced;
                PlayerPrefs.SetInt(ReducedKey, _reduced ? 1 : 0);
                toggle.text = Caption();
            };
            Click(menu, "Quitter", () => Application.Quit(), "choice");
            FocusFirst();
        }

        private static void Icon(VisualElement parent, string key)
        {
            var art = Resources.Load<Texture2D>("Manor/" + key);
            if (art != null) Add(parent, new Image { image = art, pickingMode = PickingMode.Ignore }, "icon");
        }

        private static void Tier(VisualElement parent, string icon, string label, int value, int top)
        {
            var line = Box(parent, "row tier");
            Icon(line, icon);
            Text(line, label, "small grow");
            foreach (int tier in new[] { 2, top })
                Text(line, (value >= tier ? "✓ " : "· ") + tier, value >= tier ? "level gold" : "level muted");
        }

        private void HideTip()
        {
            _owner = null;
            _tip.style.display = DisplayStyle.None;
        }

        private void Inspect(VisualElement source, UnitDefinition unit, bool tap = true, bool selected = false)
        {
            void Show()
            {
                _owner = source;
                _tip.Clear();
                Text(_tip, unit.Name + "   /   " + ElementName(unit.Element), "gold");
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
                Text(stats, "VIT " + unit.Speed);
                Text(_tip, "Attaque  ·  " + unit.Offensive.Name, "detail");
                var special = unit.Periodic ?? unit.Defensive ?? unit.OnDeath;
                if (special != null) Text(_tip, "Spécial  ·  " + special.Name, "detail");
                Text(_tip, "Ultime  ·  " + (unit.Ultimate?.Name ?? "Aucun"), "detail");
                foreach (var item in _tip.Query<VisualElement>().ToList()) item.pickingMode = PickingMode.Ignore;
                var rect = source.worldBound;
                var safe = Screen.safeArea;
                float top = (Screen.height - safe.yMax) / _pixels;
                _tip.style.left = Mathf.Clamp(rect.center.x - 190, safe.xMin / _pixels, safe.xMax / _pixels - 380);
                _tip.style.top = rect.yMin - top >= 164 ? rect.yMin - 164 : rect.yMax;
                _tip.style.display = DisplayStyle.Flex;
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
        }
    }
}
