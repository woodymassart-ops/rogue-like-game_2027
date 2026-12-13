using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _stage, _decor, _foreground, _runeFloor, _highlights, _thread, _moon;
        private Image _wall, _far;
        private float _look, _angle, _stageStart;
        private int _zoom = 2;
        private int BoardScale => _zoom;
        private const float Logical = 2;
        private bool _duo, _preparingSalon;

        private static Texture2D Salon(string name) => Resources.Load<Texture2D>("Manor/Salon/" + name);

        private static Image Layer(VisualElement parent, string name, int x, int y, int w, int h)
        {
            var image = new Image { image = Salon(name), pickingMode = PickingMode.Ignore,
                scaleMode = ScaleMode.StretchToFill };
            parent.Add(image);
            image.style.position = Position.Absolute;
            image.style.left = Logical * x;
            image.style.top = Logical * y;
            image.style.width = Logical * w;
            image.style.height = Logical * h;
            return image;
        }

        private static readonly Vector2Int[] Candles = {
            new(224,33), new(241,33), new(396,33), new(413,33),
            new(47,176), new(30,189), new(64,189), new(15,198), new(78,198),
            new(586,275), new(568,288), new(605,290)
        };
        private readonly Image[] _flames = new Image[12], _halos = new Image[12], _dust = new Image[24];

        private void PlaceDecor(Vector2 screen)
        {
            _zoom = Mathf.Max(2, Mathf.FloorToInt(_pixels * Logical + .001f));
            float scale = _zoom / (Logical * _pixels);
            SetBounds(_decor, (screen.x / _pixels - 1280) / 2, (screen.y / _pixels - 720) / 2, 1280, 720);
            var target = new Scale(new Vector3(scale, scale, 1));
            if (!_decor.style.scale.value.Equals(target)) _decor.style.scale = target;
            if (_wall != null) return;
            // Prolonger les deux bords peints sur les formats larges.
            foreach (bool right in new[] { false, true })
            {
                int x = right ? 640 : -320;
                var edge = Layer(_decor, "mur", x, 0, 320, 360);
                edge.sourceRect = new Rect(right ? 647 : 0, 0, 1, 360);
                var curtain = Layer(_decor, "premier-plan", x, 0, 320, 360);
                curtain.sourceRect = new Rect(right ? 663 : 0, 0, 1, 360);
            }
            Layer(_decor, "fond-nuit", -8, -8, 656, 376);
            _far = Layer(_decor, "loin", 220, 0, 200, 140);
            _wall = Layer(_decor, "mur", -4, 0, 648, 360);
            Layer(_decor, "sol", 0, 117, 640, 243);
            _moon = Box(_decor, "moonBeams");
            _moon.pickingMode = PickingMode.Ignore;
            _moon.generateVisualContent += PaintMoon;
            _thread = Box(_decor, "goldThread");
            _thread.pickingMode = PickingMode.Ignore;
            _foreground = Layer(_decor, "premier-plan", -12, 0, 664, 360);
            for (int i = 0; i < Candles.Length; i++)
            {
                var parent = i < 4 ? _wall : _foreground;
                int x = Candles[i].x + (i < 4 ? 4 : 12), y = Candles[i].y;
                _halos[i] = Layer(parent, "ambiance/halo-flamme", x - 16, y - 11, 32, 32);
                _flames[i] = Layer(parent, "ambiance/flamme-4x", x - 4, y - 1, 8, 12);
            }
            for (int i = 0; i < _dust.Length; i++)
            {
                int grain = i % 3;
                _dust[i] = Layer(_foreground, "ambiance/poussiere-3", 12, 0, 2, 2);
                _dust[i].sourceRect = new Rect(grain == 2 ? 5 : grain * 2, 0, 2, 2);
            }
            TickSalon();
        }

        private static void PaintMoon(MeshGenerationContext context)
        {
            var pen = context.painter2D;
            pen.fillColor = new Color32(143, 180, 232, 255);
            void Beam(params Vector2[] points)
            {
                pen.BeginPath();
                pen.MoveTo(points[0] * Logical);
                for (int i = 1; i < points.Length; i++) pen.LineTo(points[i] * Logical);
                pen.ClosePath();
                pen.Fill();
            }
            Beam(new(0,125), new(90,150), new(215,215), new(190,300), new(60,260), new(0,200));
            Beam(new(640,125), new(560,150), new(470,205), new(500,270), new(620,240), new(640,200));
        }

        private void TickSalon()
        {
            float t = Time.unscaledTime;
            if (_reduced) _angle = 0;
            else if (_cutInLeft <= 0) _angle = _look;
            _far.style.translate = new Translate(2 * Mathf.Round(_angle), 0);
            _wall.style.translate = new Translate(2 * Mathf.Round(2 * _angle), 0);
            _foreground.style.translate = new Translate(-2 * Mathf.Round(6 * _angle), 0);
            bool playing = _runeFloor != null;
            bool combat = playing && !_preparingSalon;
            _moon.style.opacity = _reduced ? 0 : .03f * (1 + Mathf.Sin(t * 6.283f / 7));
            float pulse = .4f + .15f * Mathf.Sin(Mathf.PI * t);
            if (combat && _strike != null && _cutInLeft <= 0 && _strike.Kind != StrikeKind.Support)
                pulse += .45f * Mathf.Clamp01(1 - Mathf.Abs(_strikeAge - .38f) / .12f);
            _thread.style.opacity = combat && !_reduced ? pulse : 0;
            for (int i = 0; i < Candles.Length; i++)
            {
                int frame = (i * 3 + Mathf.FloorToInt(t * (i % 4 == 0 ? 6 : 8))) % 4;
                _flames[i].sourceRect = new Rect(8 * frame, 0, 8, 12);
                _flames[i].style.opacity = _reduced ? 0 : 1;
                _halos[i].style.opacity = _reduced ? 0 : .7f + .15f * Mathf.Sin(t * 6.283f / (.9f + i % 6 * .1f) + i * 2.4f);
            }
            for (int i = 0; i < _dust.Length; i++)
            {
                var grain = _dust[i];
                if (_reduced) { grain.style.opacity = 0; continue; }
                float period = 4 + i % 7 * .5f;
                float age = Mathf.Repeat(t + i * 1.73f, period);
                float x = (i % 2 == 0 ? 15 : 425) + i * 83 % 206 + 3 * Mathf.Sin(t + i);
                float y = 181 + i * 71 % (i % 2 == 0 ? 118 : 97) - age * (4 + i % 5);
                grain.style.translate = new Translate(2 * Mathf.Round(x), 2 * Mathf.Round(y));
                grain.style.opacity = (.3f + i % 4 * .1f) * Mathf.Clamp01(Mathf.Min(age, period - age));
            }
            if (!playing) return;
            _runeFloor.style.opacity = combat ? (_reduced ? 0 : Mathf.Clamp01(1 - (t - _stageStart) * 5)) : 1;
            bool overlap = false;
            for (int i = 0; i < _runeFloor.childCount; i++)
            {
                var mark = _runeFloor[i];
                var slot = (RuneSlot)mark.userData;
                if (slot.panel == null)
                {
                    slot.Light.RemoveFromHierarchy();
                    _runeFloor.RemoveAt(i--);
                    continue;
                }
                slot.Refresh(_preparingSalon);
                if (slot.Edge && slot.PortraitBox?.panel != null) overlap = true;
            }
            _foreground.style.opacity = overlap ? .65f : 1;
        }

        private static System.Collections.Generic.IEnumerable<int> DepthOrder(int columns)
        {
            for (int i = 0; i < 5; i++)
                for (int c = i; c < columns; c += 5) yield return c;
        }

        // positions.json, abscisses alliées. Le camp adverse est son miroir autour de x = 320.
        private static readonly int[] FrontX = { 264, 269, 260, 265, 256 };
        private static readonly int[] BackX = { 188, 190, 179, 182, 170 };

        private VisualElement Plateau(VisualElement parent, int columns, bool preparation = false)
        {
            _duo = columns > 5;
            _preparingSalon = preparation;
            parent.EnableInClassList("duo", _duo);
            _page.AddToClassList("salon");
            // Le bandeau, la frise et les panneaux passent devant la scène.
            parent.pickingMode = PickingMode.Ignore;
            if (preparation)
            {
                var space = Box(parent, "stageSpace");
                space.pickingMode = PickingMode.Ignore;
                space.style.width = _duo ? 984 : 792;
            }
            var board = _stage = Box(_page, "plateau");
            board.SendToBack();
            board.pickingMode = PickingMode.Ignore;
            _stageStart = Time.unscaledTime;
            _runeFloor = Camp(board, "marks");
            _highlights = Camp(board, "lights");
            board.Add(_foreground);
            if (_duo && preparation) Text(board, "<color=#3ddcdc>◆ J1</color>    <color=#ff8c42>◆ J2</color>", "laneKey");
            return board;
        }

        private VisualElement Camp(VisualElement plateau, string classes)
        {
            var camp = Box(plateau, "camp " + classes);
            camp.pickingMode = PickingMode.Ignore;
            camp.style.width = camp.style.height = Length.Percent(100);
            if (_highlights != null && _highlights.parent == plateau)
            {
                _highlights.BringToFront();
                _foreground.BringToFront();
            }
            return camp;
        }

        private sealed class RuneSlot : VisualElement
        {
            public Image Light;
            public Texture2D Hover, Valid, Target;
            public bool Edge;
            public Vector2 BoardFeet, LocalFeet;
            public VisualElement PortraitBox;
#if UNITY_ASSERTIONS
            public Image UnitImage;
            public bool Moving;
#endif
            private bool _hover;

            public RuneSlot()
            {
                RegisterCallback<PointerEnterEvent>(_ => _hover = true);
                RegisterCallback<PointerLeaveEvent>(_ => _hover = false);
            }

            public override bool ContainsPoint(Vector2 localPoint)
            {
                var r = contentRect;
                return r.width > 0 && r.height > 0 && ((localPoint - r.center) / r.size).sqrMagnitude <= .25f;
            }

            public void Refresh(bool preparation)
            {
                Texture2D art = null;
                if (ClassListContains("acting") || ClassListContains("forecastLit") ||
                    ClassListContains("target") || ClassListContains("selected") || ClassListContains("kin") ||
                    ClassListContains("family") || ClassListContains("fused") || parent.ClassListContains("target") ||
                    panel.focusController.focusedElement == this) art = Target;
                if (preparation && (ClassListContains("dropValid") || ClassListContains("itemValid"))) art = Valid;
                if (preparation && (_hover || ClassListContains("hoverDrop") || ClassListContains("itemOver"))) art = Hover;
                if (Light.image != art)
                {
                    Light.image = art;
                    Light.style.display = art == null ? DisplayStyle.None : DisplayStyle.Flex;
                }
            }
        }

        private static bool HitSlot(VisualElement cell, Vector2 point) => cell is RuneSlot
            ? cell.ContainsPoint(cell.WorldToLocal(point)) : cell.worldBound.Contains(point);

        private Vector2Int CaseFeet(bool enemy, BoardRow row, int column)
        {
            int depth = column % 5, lane = column / 5;
            bool front = row == BoardRow.Front;
            int x = (front ? FrontX : BackX)[depth], y = 136 + 40 * depth;
            if (_duo)
            {
                x = (front ? 278 : 166) - 48 * lane - 2 * depth;
                y = 132 + 34 * depth + 17 * lane;
            }
            return new Vector2Int(enemy ? 640 - x : x, y);
        }

        private RuneSlot Tile(VisualElement camp, bool enemy, BoardRow row, int column, string classes)
        {
            var tile = Add(camp, new RuneSlot(), "tile onboard " + (enemy ? "foe " : "") + classes);
            var point = CaseFeet(enemy, row, column);
            int x = point.x, y = point.y;
            bool front = row == BoardRow.Front;
            tile.Edge = Mathf.Min(x, 640 - x) < 145;
            tile.EnableInClassList("secondLane", column >= 5);
            tile.BoardFeet = (Vector2)point * Logical;
            tile.LocalFeet = _duo ? new Vector2(46, 34) : new Vector2(64, 40);
            tile.style.left = tile.BoardFeet.x - tile.LocalFeet.x;
            tile.style.top = tile.BoardFeet.y - tile.LocalFeet.y;
            tile.style.width = 2 * tile.LocalFeet.x;
            tile.style.height = 2 * tile.LocalFeet.y;
            string prefix = "runes/rune-" + (enemy ? "enemy-" : "ally-") + (front ? "avant-" : "arriere-");
            int width = _duo ? 42 : 60;
            var mark = Layer(_runeFloor, prefix + "repos", x - width / 2, y - 10, width, 20);
            mark.userData = tile;
#if UNITY_ASSERTIONS
            var expected = new Vector2(x, y) * Logical;
            ScheduleGuarded(tile, () =>
            {
                if (tile.panel == null || tile.layout.width <= 0) return;
                Vector2 center = BoardPoint(mark);
                Debug.Assert(Vector2.Distance(center, expected) <= 1 &&
                    Vector2.Distance(BoardPoint(tile), expected) <= 1, $"Rune {enemy}/{row}/{column} hors case");
                if (!_preparingSalon && _fx?.panel != null)
                {
                    Vector2 aim = camp.parent.WorldToLocal(_fx.LocalToWorld(Chest(tile) + Vector2.up * (28 * BoardScale / _pixels)));
                    Debug.Assert(Vector2.Distance(aim, center) <= 1, $"Cible combat {enemy}/{row}/{column} hors rune");
                }
                var sprite = tile.UnitImage;
                if (sprite?.panel == null || sprite.layout.width <= 0 || tile.Moving ||
                    (sprite.parent.parent == _lunging && _lunging.style.translate.value != new Translate(0, 0, 0)) || !(sprite.image is Texture2D texture)) return;
                var rect = sprite.contentRect;
                var feet = new Vector2(rect.center.x, rect.yMax - rect.height * Feet(texture) / texture.height);
                Vector2 rendered = camp.parent.WorldToLocal(sprite.LocalToWorld(feet));
                Debug.Assert(Vector2.Distance(rendered, center) <= 1,
                    $"Pieds {enemy}/{row}/{column} en {rendered}, rune en {center}");
            }).Every(250);
            Vector2 BoardPoint(VisualElement element) =>
                camp.parent.WorldToLocal(element.LocalToWorld(element.contentRect.center));
#endif
            tile.Light = Layer(_highlights, prefix + "survol", x - width / 2, y - 10, width, 20);
            tile.Hover = (Texture2D)tile.Light.image;
            tile.Valid = Salon(prefix + "valide");
            tile.Target = Salon(prefix + "cible");
            tile.Light.style.display = DisplayStyle.None;
            tile.Light.image = null;
            return tile;
        }

        private static readonly BoardRow[] Ranks = { BoardRow.Back, BoardRow.Front };
    }
}
