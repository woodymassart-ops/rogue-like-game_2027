using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed class SafeAreaPanel : VisualElement
    {
        public static bool UseMobile(bool handheld, float dpi, int shortSide) =>
            handheld || (dpi >= 240 && shortSide / dpi <= 4.5f);

        public static void Configure(PanelSettings panel, bool? mobile = null)
        {
            bool compact = mobile ?? UseMobile(Application.isMobilePlatform, Screen.dpi,
                Mathf.Min(Screen.width, Screen.height));
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1;
            panel.scale = 1;
            panel.referenceResolution = compact ? new Vector2Int(780, 360) : new Vector2Int(1280, 720);
        }

        // Coordonnées logiques du panneau, origine en haut à gauche.
        public Rect BoardSafeRect { get; private set; }
        public event System.Action<Rect> BoardChanged;
        private Rect _lastArea;
        private Vector2 _lastSize;
        private readonly bool _mobile;

        public SafeAreaPanel(PanelSettings settings, bool? mobile = null)
        {
            Configure(settings, mobile);
            _mobile = settings.referenceResolution.y == 360;
            style.position = Position.Absolute;
            AddToClassList("night");
            EnableInClassList("compactHud", _mobile);
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            schedule.Execute(Refresh).Every(100);
        }

        public static Rect Board(Rect safe, bool mobile)
        {
            float left = mobile ? 184 : safe.width < 1180 ? 80 : 252;
            float top = mobile ? 48 : 80;
            float right = mobile ? (safe.width >= 676 ? 120 : 88) : 250;
            float bottom = mobile ? 88 : 134;
            return new Rect(safe.x + left, safe.y + top,
                Mathf.Max(0, safe.width - left - right), Mathf.Max(0, safe.height - top - bottom));
        }

        // Les cases solo couvrent x 138..502 et y 116..316 en pixels d’art.
        public static Vector2 StageOrigin(Rect board, float pixels, int zoom) =>
            new Vector2(Mathf.Round(board.center.x * pixels - 320 * zoom),
                Mathf.Floor(board.yMax * pixels - 316 * zoom)) / pixels;

        private void Refresh()
        {
            var size = new Vector2(Screen.width, Screen.height);
            var area = Screen.safeArea;
            if (size.x <= 0 || size.y <= 0 || (_lastArea == area && _lastSize == size)) return;
            _lastArea = area;
            _lastSize = size;
            if (area.width <= 0 || area.height <= 0) area = new Rect(Vector2.zero, size);
            float units = (_mobile ? 360f : 720f) / size.y;
            var safe = new Rect(area.x * units, (size.y - area.yMax) * units,
                area.width * units, area.height * units);
            style.left = safe.x;
            style.top = safe.y;
            style.width = safe.width;
            style.height = safe.height;
            BoardSafeRect = Board(safe, _mobile);
            BoardChanged?.Invoke(BoardSafeRect);
        }
    }
}
