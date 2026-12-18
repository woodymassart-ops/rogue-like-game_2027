using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _stage, _foregroundLayer, _decor, _foreground, _floors, _highlights, _terrainIcons, _thread, _moon;
        private Image _wall, _far;
        private float _look, _angle;
        private int _zoom = 2;
        private int BoardScale => _mobile ? _zoom * 2 : _zoom;
        public Rect BoardSafeRect { get; private set; }

        private void FrameBoard()
        {
            if (_stage == null) return;
            if (!_mobile)
            {
                _stage.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                _stage.style.scale = new Scale(new Vector3(PresentationMath.DesktopBoardScale, PresentationMath.DesktopBoardScale, 1));
                if (_foregroundLayer != null) _foregroundLayer.style.scale = _decor.style.scale;
                return;
            }
            // Le plateau a sa propre origine. Les runes, les cibles et les effets suivent la même transformation.
            var area = _preparingBoard ? BoardSafeRect :
                Rect.MinMaxRect(0, 76, _session.Page.style.width.value.value, _session.Page.style.height.value.value - 48);
            var origin = SafeAreaPanel.StageOrigin(area, _pixels, _zoom);
            float scale = _zoom / (Logical * _pixels);
            _stage.style.transformOrigin = new TransformOrigin(0, 0);
            _stage.style.scale = new Scale(new Vector3(scale, scale, 1));
            SetPosition(_stage, origin.x, origin.y);
        }
        private const float Logical = 2;
        private bool _duo, _preparingBoard;

        private ManorScene _scene;
        private Texture2D DecorTexture(string name) => Resources.Load<Texture2D>($"Manor/{_scene}/{name}");

        private Image Layer(VisualElement parent, string name, int x, int y, int w, int h)
        {
            var image = new Image { image = DecorTexture(name), pickingMode = PickingMode.Ignore,
                scaleMode = ScaleMode.StretchToFill };
            parent.Add(image);
            image.style.position = Position.Absolute;
            image.style.left = Logical * x;
            image.style.top = Logical * y;
            image.style.width = Logical * w;
            image.style.height = Logical * h;
            return image;
        }

        private static readonly Vector2Int[] SalonCandles = {
            new(224,33), new(241,33), new(396,33), new(413,33),
            new(47,176), new(30,189), new(64,189), new(15,198), new(78,198),
            new(586,275), new(568,288), new(605,290)
        };
        // variant.json : les teintes des runes, flammes, halos et grains sont déjà dans les PNG.
        private Image[] _flames, _halos, _dust, _mist;
        private float _pulseBase, _pulseAmplitude;

        private void SelectDecor(ManorScene scene)
        {
            if (_scene == scene) return;
            _scene = scene;
            _decor.Clear();
            BuildDecor();
        }

        private void PlaceDecor(Vector2 screen)
        {
            _zoom = Mathf.Max(2, Mathf.FloorToInt(_pixels * (_mobile ? 1 : Logical) + .001f));
            float scale = _zoom / (Logical * _pixels);
            SetBounds(_decor, (screen.x / _pixels - 1280) / 2, (screen.y / _pixels - 720) / 2, 1280, 720);
            var target = new Scale(new Vector3(scale, scale, 1));
            if (!_decor.style.scale.value.Equals(target)) _decor.style.scale = target;
            if (!_mobile && _foregroundLayer != null && !_foregroundLayer.style.scale.value.Equals(target))
                _foregroundLayer.style.scale = target;
            if (_wall == null) BuildDecor();
        }

        private void BuildDecor()
        {
            bool crypt = _scene == ManorScene.Crypte;
            bool library = _scene == ManorScene.Bibliotheque;
            Vector2Int[] candles = _scene switch
            {
                ManorScene.Bibliotheque => new Vector2Int[] { new(251,53), new(260,53), new(379,53), new(389,53), new(57,128), new(46,137), new(71,141), new(35,151), new(567,232), new(553,245), new(581,246) },
                ManorScene.Crypte => new Vector2Int[] { new(234,34), new(405,34), new(47,195), new(34,199), new(60,199), new(576,277), new(587,279), new(597,280) },
                _ => SalonCandles
            };
            int wallCount = crypt ? 2 : 4;
            _flames = new Image[candles.Length];
            _halos = new Image[candles.Length + (library ? 2 : 0)];
            _dust = new Image[library ? 36 : crypt ? 20 : 24];
            _mist = System.Array.Empty<Image>();
            _pulseBase = crypt ? .50f : .40f;
            _pulseAmplitude = crypt ? .22f : library ? .24f : .15f;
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
            if (crypt)
            {
                _thread.style.backgroundColor = (Color)new Color32(143, 224, 184, 255);
                Vector2Int[] spots = { new(30,122), new(170,126), new(390,126), new(520,122) };
                _mist = new Image[spots.Length];
                for (int i = 0; i < spots.Length; i++)
                    _mist[i] = Layer(_decor, "ambiance/brume", spots[i].x, spots[i].y, 96, 24);
            }
            _foreground = Layer(_decor, "premier-plan", -12, 0, 664, 360);
            for (int i = 0; i < _flames.Length; i++)
            {
                var parent = i < wallCount ? _wall : _foreground;
                int x = candles[i].x + (i < wallCount ? 4 : 12), y = candles[i].y;
                _halos[i] = Layer(parent, "ambiance/halo-flamme", x - 16, y - 11, 32, 32);
                _flames[i] = Layer(parent, "ambiance/flamme-4x", x - 4, y - 1, 8, 12);
            }
            if (library)
            {
                _halos[candles.Length] = Layer(_wall, "ambiance/halo-flamme", 185 + 4 - 16, 24 - 16, 32, 32);
                _halos[candles.Length + 1] = Layer(_wall, "ambiance/halo-flamme", 452 + 4 - 16, 24 - 16, 32, 32);
            }
            for (int i = 0; i < _dust.Length; i++)
            {
                int grain = i % 3;
                _dust[i] = Layer(_foreground, "ambiance/poussiere-3", 12, 0, 2, 2);
                _dust[i].sourceRect = new Rect(grain == 2 ? 5 : grain * 2, 0, 2, 2);
            }
            TickDecor();
        }

        private void PaintMoon(MeshGenerationContext context)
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
            if (_scene == ManorScene.Bibliotheque)
            {
                pen.fillColor = new Color32(255, 211, 107, 255);
                Beam(new(0,125), new(100,135), new(185,200), new(160,235), new(60,200), new(0,170));
                Beam(new(640,125), new(545,135), new(450,175), new(480,200), new(600,185), new(640,170));
                return;
            }
            if (_scene == ManorScene.Crypte)
            {
                pen.fillColor = new Color32(154, 180, 196, 255);
                Beam(new(0,135), new(90,140), new(180,185), new(150,215), new(50,190), new(0,175));
                Beam(new(640,135), new(550,140), new(460,185), new(490,215), new(600,190), new(640,175));
                return;
            }
            Beam(new(0,125), new(90,150), new(215,215), new(190,300), new(60,260), new(0,200));
            Beam(new(640,125), new(560,150), new(470,205), new(500,270), new(620,240), new(640,200));
        }

        private void TickDecor()
        {
            float t = Time.unscaledTime;
            if (_reduced) _angle = 0;
            else _angle = _look;
            _far.style.translate = new Translate(2 * Mathf.Round(_angle), 0);
            _wall.style.translate = new Translate(2 * Mathf.Round(2 * _angle), 0);
            _foreground.style.translate = new Translate(-2 * Mathf.Round(6 * _angle), 0);
            bool playing = _highlights != null;
            bool combat = playing && !_preparingBoard;
            _moon.style.opacity = _reduced ? 0 : .03f * (1 + Mathf.Sin(t * 6.283f / 7));
            float pulse = _pulseBase + _pulseAmplitude * Mathf.Sin(Mathf.PI * t);
            if (combat && _strike != null && _strike.Kind != StrikeKind.Support)
                pulse += .45f * Mathf.Clamp01(1 - Mathf.Abs(EffectAge - .38f) / .12f);
            _thread.style.opacity = combat && !_reduced ? pulse : 0;
            for (int i = 0; i < _flames.Length; i++)
            {
                int frame = (i * 3 + Mathf.FloorToInt(t * (i % 4 == 0 ? 6 : 8))) % 4;
                _flames[i].sourceRect = new Rect(8 * frame, 0, 8, 12);
                _flames[i].style.opacity = _reduced ? 0 : 1;
            }
            for (int i = 0; i < _mist.Length; i++)
            {
                _mist[i].style.opacity = _reduced ? 0 : 1;
                _mist[i].style.translate = new Translate(2 * Mathf.Round(10 * Mathf.Sin(.35f * t + i)), 0);
            }
            for (int i = 0; i < _halos.Length; i++)
            {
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
                if (_scene != ManorScene.Salon)
                {
                    bool crypt = _scene == ManorScene.Crypte;
                    float top = crypt ? 130 : 125;
                    float bottom = !crypt && i % 2 == 1 ? 230 : 250;
                    x = (i % 2 == 0 ? 10 : 440) + i * 83 % 190 + 3 * Mathf.Sin(t + i);
                    float speed = (4 + i % 5) * (crypt ? .5f : 1);
                    y = Mathf.Lerp(top + period * speed, bottom, i * 71 % 101 / 100f) - age * speed;
                }
                grain.style.translate = new Translate(2 * Mathf.Round(x), 2 * Mathf.Round(y));
                grain.style.opacity = (.3f + i % 4 * .1f) * Mathf.Clamp01(Mathf.Min(age, period - age));
            }
            if (!playing) return;
            bool overlap = false;
            for (int i = 0; i < _highlights.childCount; i++)
            {
                var mark = _highlights[i];
                var slot = (RuneSlot)mark.userData;
                if (slot.panel == null)
                {
                    _highlights.RemoveAt(i--);
                    continue;
                }
                slot.Refresh(_preparingBoard);
                if (slot.Edge && slot.PortraitBox?.panel != null) overlap = true;
            }
            _foreground.style.opacity = overlap ? .65f : 1;
        }

        private static System.Collections.Generic.IEnumerable<int> DepthOrder(int columns)
        {
            for (int i = 0; i < 5; i++)
                for (int c = i; c < columns; c += 5) yield return c;
        }

        private VisualElement Plateau(VisualElement parent, int columns, bool preparation = false)
        {
            _duo = columns > 5;
            _preparingBoard = preparation;
            parent.EnableInClassList("duo", _duo);
            _session.Page.AddToClassList("salon");
            // Le bandeau, la frise et les panneaux passent devant la scène.
            parent.pickingMode = PickingMode.Ignore;
            if (preparation && !_mobile)
            {
                var space = Box(parent, "stageSpace");
                space.pickingMode = PickingMode.Ignore;
                space.style.width = _duo ? 984 : 792;
            }
            var board = _stage = Box(_session.Page, "plateau");
            FrameBoard();
            board.SendToBack();
            board.pickingMode = PickingMode.Ignore;
            _floors = Camp(board, "floors"); // sols de terrain : toujours sous les unités, jamais ramenés devant
            if (!preparation)
                _floors.generateVisualContent += context => DrawArena(context.painter2D);
            _highlights = Camp(board, "lights");
            _terrainIcons = Camp(board, "terrainIcons");
            _terrain = preparation ? _session.Run.Engine.TerrainFor(State) : _session.Run.Combat.Terrain;
            foreach (var cell in _terrain) DrawTerrain(cell);
            if (!preparation) board.Insert(0, _foreground);
            else if (_mobile) board.Add(_foreground);
            else
            {
                _foregroundLayer = Box(_session.Page, "plateau");
                _foregroundLayer.pickingMode = PickingMode.Ignore;
                _foregroundLayer.PlaceInFront(board);
                _foregroundLayer.style.scale = _decor.style.scale;
                _foregroundLayer.Add(_foreground);
            }
            return board;
        }

        private VisualElement Camp(VisualElement plateau, string classes)
        {
            var camp = Box(plateau, "camp " + classes);
            camp.pickingMode = PickingMode.Ignore;
            camp.style.width = camp.style.height = Length.Percent(100);
            if (_highlights != null && _highlights.parent == plateau)
            {
                if (_terrainIcons?.parent == plateau) _terrainIcons.BringToFront();
                if (_preparingBoard && _foreground.parent == plateau) _foreground.BringToFront();
            }
            return camp;
        }

        private System.Collections.Generic.IReadOnlyList<TerrainCell> _terrain;

        private static (string glyph, Color color, string help) TerrainStyle(TerrainKind kind) => kind switch
        {
            TerrainKind.Altar => ("lame", new Color32(255, 195, 66, 255), "Autel · +20 % de dégâts directs avant armure."),
            TerrainKind.Thorns => ("eperon", new Color32(241, 85, 111, 255), "Ronces · −2 PV par action, même sous bouclier."),
            TerrainKind.Mist => ("mantille", new Color32(207, 204, 255, 255), "Brume · Ignore le premier coup reçu."),
            TerrainKind.Spring => ("orbe", new Color32(75, 235, 155, 255), "Source · Régénération de 2 PV par action."),
            TerrainKind.Frost => ("sablier", new Color32(88, 209, 255, 255), "Givre · Ralentissement de 25 % pendant 3 actions."),
            TerrainKind.Embers => ("encensoir", new Color32(255, 121, 51, 255), "Braises · Chaque coup reçu pose Brûlure (1 PV sur chacune des 2 prochaines actions)."),
            _ => ("sceau", new Color32(220, 121, 255, 255), "Pierre runique · +1 membre dans chaque famille de l’occupant.")
        };

        private void DrawTerrain(TerrainCell cell)
        {
            bool enemy = cell.Side == CombatSide.Enemy;
            var feet = CaseFeet(enemy, cell.Row, cell.Column);
            if (!_preparingBoard)
            {
                var spawn = _session.Run.Combat.Events.FirstOrDefault(e => e.Type == CombatEventType.UnitPlaced &&
                    e.Side == cell.Side && e.Row == cell.Row && e.Column == cell.Column);
                if (spawn.Type == CombatEventType.UnitPlaced)
                    feet = Vector2Int.RoundToInt(HexFeet(spawn.Hex) / Logical);
                else if (_duo) return; // Une adresse vide de préparation n'a pas d'hexagone réservé.
                else
                {
                    int x = cell.Row == BoardRow.Front ? 1 : 0;
                    feet = Vector2Int.RoundToInt(HexFeet(HexCoord.At(enemy ? 5 - x : x, cell.Column)) / Logical);
                }
            }
            var (glyph, color, _) = TerrainStyle(cell.Kind);
            int half = _duo ? 42 : 60;
            var band = Box(_floors, "terrainBand");
            band.pickingMode = PickingMode.Ignore;
            SetBounds(band, feet.x * Logical - half, feet.y * Logical - 20, 2 * half, 40);
            band.style.position = Position.Absolute;
            var floor = PrototypeGlyphs.TerrainFloor(cell.Kind);
            if (floor != null)
            {
                // Le sol dessiné remplace l'ovale coloré ; même rectangle, un peu plus haut pour garder ses proportions.
                SetBounds(band, feet.x * Logical - half, feet.y * Logical - half * .38f, 2 * half, half * .76f);
                band.style.backgroundColor = Color.clear;
                band.style.borderTopWidth = band.style.borderBottomWidth =
                    band.style.borderLeftWidth = band.style.borderRightWidth = 0;
                var ground = Add(band, new Image { image = floor, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore }, "terrainFloor");
                ground.style.position = Position.Absolute;
                ground.style.left = ground.style.top = ground.style.right = ground.style.bottom = 0;
            }
            else
            {
                band.style.backgroundColor = new Color(color.r, color.g, color.b, .48f);
                band.style.borderTopColor = band.style.borderBottomColor =
                    band.style.borderLeftColor = band.style.borderRightColor = color;
            }
            var marker = Box(_terrainIcons, "terrainFoot");
            marker.pickingMode = PickingMode.Ignore;
            marker.style.position = Position.Absolute;
            SetBounds(marker, feet.x * Logical + (enemy ? half - 22 : -half), feet.y * Logical, 22, 22);
            band.userData = cell;
            marker.userData = band;
            var art = PrototypeGlyphs.TerrainIcon(cell.Kind);
            if (art != null)
            {
                var icon = Add(marker, new Image { image = art, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "terrainIcon");
                icon.style.position = Position.Absolute;
                icon.style.left = icon.style.top = 0;
                icon.style.width = icon.style.height = 22;
                icon.style.backgroundColor = new Color(.08f, .07f, .14f, .86f);
                icon.style.borderTopColor = icon.style.borderBottomColor =
                    icon.style.borderLeftColor = icon.style.borderRightColor = color;
                icon.style.borderTopWidth = icon.style.borderBottomWidth =
                    icon.style.borderLeftWidth = icon.style.borderRightWidth = 1;
                icon.style.borderTopLeftRadius = icon.style.borderTopRightRadius =
                    icon.style.borderBottomLeftRadius = icon.style.borderBottomRightRadius = 4;
            }
            else
            {
                var icon = Glyph(marker, glyph, 2);
                icon.style.position = Position.Absolute;
                icon.style.left = icon.style.top = 0;
                icon.style.width = icon.style.height = 22;
                icon.style.backgroundColor = color;
            }
        }

        private static string TerrainReason(string name, TerrainKind kind) => kind switch
        {
            TerrainKind.Altar => $"{name} occupe l’Autel pour infliger 20 % de dégâts directs en plus avant armure.",
            TerrainKind.Mist => $"{name} se cache dans la Brume pour éviter le premier coup.",
            TerrainKind.Spring => $"{name} occupe la Source pour récupérer 2 PV par action.",
            TerrainKind.Rune => $"{name} occupe la Pierre runique pour compter double dans ses familles.",
            _ => null
        };

        private sealed class RuneSlot : VisualElement
        {
            public TerrainKind Terrain;
            public string TerrainReason;
            public Image Light;
            public Texture2D Hover, Valid;
            public bool Edge;
            public Rect CombatZone;
            public Vector2 BoardFeet, LocalFeet, Offset;
            public VisualElement PortraitBox, TerrainBand, RestIcons;
#if UNITY_ASSERTIONS
            public Image UnitImage;
            public Vector2? FrameAnchor;
            public bool Moving;
#endif
            private bool _hover;

            public bool HighlightUnit => _hover || panel?.focusController.focusedElement == this ||
                ClassListContains("selected") || ClassListContains("forecastLit") || ClassListContains("acting") ||
                ClassListContains("kin") || ClassListContains("family") || ClassListContains("fused") ||
                ClassListContains("target");

            public RuneSlot()
            {
                RegisterCallback<PointerEnterEvent>(_ => _hover = true);
                RegisterCallback<PointerLeaveEvent>(_ => _hover = false);
            }

            public override bool ContainsPoint(Vector2 localPoint)
            {
                if (CombatZone.width > 0) return focusable && CombatZone.Contains(localPoint);
                var r = contentRect;
                return r.width > 0 && r.height > 0 && ((localPoint - r.center) / r.size).sqrMagnitude <= .25f;
            }

            public void Refresh(bool preparation)
            {
                if (TerrainBand != null)
                {
                    // Un sol dessiné reste visible sous l'ennemi ; il s'éclaire au survol.
                    float rest = TerrainBand.Q(className: "terrainFloor") != null ? .8f : 0;
                    float opacity = _hover || panel.focusController.focusedElement == this ? 1 : rest;
                    if (TerrainBand.style.opacity.value != opacity) TerrainBand.style.opacity = opacity;
                }
                if (!preparation) return;
                bool over = ClassListContains("hoverDrop") || ClassListContains("itemOver");
                bool valid = ClassListContains("dropValid") || ClassListContains("itemValid");
                var art = over ? Hover : valid ? Valid : null;
                Color tint = over && !valid ? new Color32(255, 92, 108, 255) : Color.white;
                if (Light.tintColor != tint) Light.tintColor = tint;
                if (Light.image != art)
                {
                    Light.image = art;
                    Light.style.display = art == null ? DisplayStyle.None : DisplayStyle.Flex;
                }
            }
        }

        private static bool HitSlot(VisualElement cell, Vector2 point) => cell is RuneSlot
            ? cell.ContainsPoint(cell.WorldToLocal(point)) : cell.worldBound.Contains(point);

        private float HexWidth => _duo ? 132 : 168;
        private float HexPitch => (_mobile ? 296f : 400f) / (_duo ? 5 : 4);

        private Vector2 HexFeet(HexCoord h) => new Vector2(
            640 + (h.X + (h.R % 2 == 0 ? -.25f : .25f) - (_duo ? 3.5f : 2.5f)) * HexWidth,
            (_mobile ? 322 : 232) + h.R * HexPitch);

        private void DrawArena(Painter2D pen)
        {
            int width = _duo ? 8 : 6;
            for (int line = 0; line < (_duo ? 6 : 5); line++)
            for (int x = 0; x < width; x++)
            {
                var c = HexFeet(HexCoord.At(x, line));
                float w = HexWidth * .48f, h = HexPitch * .63f;
                bool neutral = x >= 2 && x < width - 2;
                Color ink = neutral ? new Color(1, .84f, .52f, .36f) :
                    x < 2 ? new Color(.45f, .85f, 1, .2f) : new Color(1, .56f, .4f, .2f);
                pen.lineWidth = 2;
                pen.strokeColor = ink;
                ink.a *= .22f;
                pen.fillColor = ink;
                pen.BeginPath();
                pen.MoveTo(c + new Vector2(0, -h));
                pen.LineTo(c + new Vector2(w, -h / 2));
                pen.LineTo(c + new Vector2(w, h / 2));
                pen.LineTo(c + new Vector2(0, h));
                pen.LineTo(c + new Vector2(-w, h / 2));
                pen.LineTo(c + new Vector2(-w, -h / 2));
                pen.ClosePath();
                pen.Fill();
                pen.Stroke();
            }
        }

        private int CombatPitch => _mobile ? 38 : 54;

        private Vector2Int CaseFeet(bool enemy, BoardRow row, int column)
        {
            int depth = column % 5, lane = column / 5;
            bool front = row == BoardRow.Front;
            if (!_preparingBoard)
            {
                // En quinconce, les jauges passent entre les silhouettes du rang précédent.
                int combatX = _duo ? (front ? 288 : 136) - 76 * lane : (front ? 242 : enemy ? 151 : 116) + (depth % 2 == 0 ? 22 : -22);
                if (_duo && _mobile) combatX += depth % 2 == 0 ? 10 : -22;
                int combatY = (_mobile ? 161 - depth : 116 - 2 * depth) + CombatPitch * depth;
                return new Vector2Int(enemy ? 640 - combatX : combatX, combatY);
            }
            int x, y;
            // Même quinconce pour les deux camps, indépendant de la rotation et des déplacements.
            if (!_duo)
            {
                x = (front ? 260 : _mobile ? 187 : 170) + (depth % 2 == 0 ? 18 : -18);
                y = _mobile ? 136 + 40 * depth : 104 + 50 * depth;
                if (_mobile && !enemy && front) x += 5;
                if (enemy && _currentEnemies.Any(e => e.Placement.Definition.Id == "chandelier-mere"))
                {
                    int offset = _mobile && !front ? 14 : 19;
                    x = (front ? 260 : _mobile ? 193 : 192) + (depth % 2 == 0 ? offset : -offset);
                    y = _mobile ? 144 + 36 * depth : 114 + 45 * depth;
                }
            }
            else
            {
                // Les huit files mobiles tiennent entre la réserve et les commandes.
                x = _mobile ? (front ? 297 : 205) - 46 * lane : (front ? 278 : 166) - 48 * lane - 2 * depth;
                y = 132 + 34 * depth + 17 * lane;
            }
            return new Vector2Int(enemy ? 640 - x : x, y);
        }

        private RuneSlot Tile(VisualElement camp, bool enemy, BoardRow row, int column, string classes)
        {
            var tile = Add(camp, new RuneSlot(), "tile onboard " + (enemy ? "foe " : "") + classes);
            foreach (var cell in _terrain)
                if ((cell.Side == CombatSide.Enemy) == enemy && cell.Row == row && cell.Column == column)
                {
                    tile.Terrain = cell.Kind;
                    if (enemy && classes == "watch" && EnemyAt(row, column).Placement is UnitPlacement p)
                        tile.TerrainReason = TerrainReason(p.Definition.Name, cell.Kind);
                }
            var point = CaseFeet(enemy, row, column);
            int x = point.x, y = point.y;
            bool front = row == BoardRow.Front;
            tile.Edge = Mathf.Min(x, 640 - x) < 145;
            tile.BoardFeet = (Vector2)point * Logical;
            tile.LocalFeet = _duo ? new Vector2(46, 34) : new Vector2(64, 40);
            if (!_preparingBoard)
            {
                float half = _duo ? 36 : 68;
                float height = CombatPitch * Logical;
                tile.CombatZone = new Rect(tile.LocalFeet.x - (enemy ? half : half + 76),
                    tile.LocalFeet.y - height + 8, 2 * half + 76, height);
            }
            tile.style.left = tile.BoardFeet.x - tile.LocalFeet.x;
            tile.style.top = tile.BoardFeet.y - tile.LocalFeet.y;
            tile.style.width = 2 * tile.LocalFeet.x;
            tile.style.height = 2 * tile.LocalFeet.y;
            if (enemy && classes == "watch")
            {
                // Couloir extérieur à la silhouette, entre les deux files en duo.
                bool right = _duo ? column >= 5 : row == BoardRow.Back;
                int gap = _duo ? 56 : 84; // unités à 90 % minimum (16/12) : le couloir s'élargit avec elles
                int size = _duo ? 14 : 18;
                var icons = tile.RestIcons = Box(tile, "enemyRestIcons");
                icons.pickingMode = PickingMode.Ignore;
                icons.style.left = tile.LocalFeet.x + (right ? gap : -gap - size);
                icons.style.width = size;
                if (tile.Terrain != TerrainKind.None)
                {
                    tile.focusable = true;
                    foreach (var layer in _floors.Children())
                        if (layer.userData is TerrainCell terrain && terrain.Side == CombatSide.Enemy &&
                            terrain.Row == row && terrain.Column == column)
                        {
                            tile.TerrainBand = layer;
                            layer.style.opacity = layer.Q(className: "terrainFloor") != null ? .8f : 0;
                            var marker = _terrainIcons.Children().First(m => m.userData == layer);
                            marker.style.display = DisplayStyle.None;
                            var icon = Add(icons, new Image { image = marker.Q<Image>()?.image,
                                pickingMode = PickingMode.Ignore }, "enemyTerrainIcon");
                            icon.style.width = icon.style.height = size;
                            icon.style.borderTopColor = icon.style.borderBottomColor =
                                icon.style.borderLeftColor = icon.style.borderRightColor = TerrainStyle(tile.Terrain).color;
                            break;
                        }
                }
            }
            string prefix = "runes/rune-" + (enemy ? "enemy-" : "ally-") + (front ? "avant-" : "arriere-");
            int width = _duo ? 42 : 60;
#if UNITY_ASSERTIONS
            ScheduleGuarded(tile, () =>
            {
                if (tile.panel == null || !(tile.layout.width > 0)) return;
                Vector2 center = camp.parent.WorldToLocal(tile.LocalToWorld(tile.contentRect.center));
                Debug.Assert(Vector2.Distance(center, tile.BoardFeet + tile.Offset) <= 1, $"Case {enemy}/{row}/{column} décalée");
                if (!_preparingBoard && _fx?.panel != null)
                {
                    Vector2 aim = camp.parent.WorldToLocal(_fx.LocalToWorld(Chest(tile) + tile.Offset + Vector2.up * (28 * BoardScale / _pixels)));
                    Debug.Assert(Vector2.Distance(aim, center) <= 1, $"Cible combat {enemy}/{row}/{column} hors case");
                }
                var sprite = tile.UnitImage;
                if (sprite?.panel == null || sprite.layout.width <= 0 || tile.Moving ||
                    tile.Offset != Vector2.zero || !(sprite.image is Texture2D texture)) return;
                var rect = sprite.contentRect;
                var feet = tile.FrameAnchor ?? new Vector2(rect.center.x, rect.yMax - rect.height * Feet(texture) / texture.height);
                Vector2 rendered = camp.parent.WorldToLocal(sprite.LocalToWorld(feet));
                Debug.Assert(Vector2.Distance(rendered, center) <= 1,
                    $"Pieds {enemy}/{row}/{column} en {rendered}, case en {center}");
            }).Every(250);
#endif
            tile.Light = Layer(_highlights, prefix + "survol", x - width / 2, y - 10, width, 20);
            tile.Hover = (Texture2D)tile.Light.image;
            tile.Valid = DecorTexture(prefix + "valide");
            tile.Light.userData = tile;
            tile.Light.style.display = DisplayStyle.None;
            tile.Light.image = null;
            return tile;
        }

        private static readonly BoardRow[] Ranks = { BoardRow.Back, BoardRow.Front };
    }
}
