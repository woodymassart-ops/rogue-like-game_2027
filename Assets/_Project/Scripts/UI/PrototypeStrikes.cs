using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    // Voir les attaques (#045) : l'attaquant s'illumine et prend son élan, un trait montre la cible, les projectiles
    // voyagent, l'impact flashe ; une Ultime ouvre un cut-in puis souffle sur les cases touchées. Tout est lu dans
    // CombatReplay (Caster, CastTargets) : aucune règle n'est recalculée ici.
    public sealed partial class PrototypeGameController
    {
        private sealed class Strike
        {
            public int Caster;
            public string UnitId;
            public Motion Clip;
            public SkillSlot Slot;
            public StrikeKind Kind;
            public CombatSide Side;
            public Element Element;
            public int[] Targets;
        }

        private VisualElement _fx, _allyCamp, _enemyCamp, _cutIn, _lunging;
        private readonly Dictionary<int, VisualElement> _bodies = new Dictionary<int, VisualElement>();
        private Strike _strike;
        private float _strikeAge;
        private float UltRelease => _strike?.Clip?.events?.burst is > 0 and < 750
            ? _strike.Clip.events.burst / 1000f : .45f;
        private const float UltImpactTime = .75f, UltEnd = .95f;
        private float UltReturn => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(UltImpactTime, UltEnd, _strikeAge));
        private float UltCharge => Mathf.SmoothStep(0, 1, _strikeAge / .25f);
        private float UltJump => Mathf.SmoothStep(0, 1, (_strikeAge - .25f) / .2f);
        private float UltHit => Mathf.SmoothStep(0, 1, (_strikeAge - UltRelease) / .18f);
        // Le projectile existant parcourt la plage 0,25 → Wind. Le souffle garde sa durée.
        private float EffectAge => _strike?.Slot != SkillSlot.Ultimate ? AttackEffectAge() :
            _strikeAge < UltRelease ? .25f * _strikeAge / UltRelease :
            _strikeAge < UltImpactTime ? Mathf.Lerp(.25f, PresentationMath.Wind, (_strikeAge - UltRelease) / (UltImpactTime - UltRelease)) :
            PresentationMath.Wind + (_strikeAge - UltImpactTime);

        private float AttackEffectAge()
        {
            float release = (_strike?.Clip?.events?.release ?? 0) / 1000f;
            if (release <= 0 || _strikeAge >= PresentationMath.Wind) return _strikeAge;
            return _strikeAge < release ? .25f * _strikeAge / release :
                Mathf.Lerp(.25f, PresentationMath.Wind, Mathf.InverseLerp(release, PresentationMath.Wind, _strikeAge));
        }

        // La traînée de soin figure aussi dans CastTargets. Seul le rang adverse guide la charge.
        private bool ChargePath(out Vector2 start, out Vector2 end)
        {
            start = end = default;
            bool found = false;
            foreach (int target in _strike.Targets)
            {
                var slot = SlotOf(target);
                if (slot == null || slot.Side == _strike.Side) continue;
                if (!found) start = Chest(target);
                end = Chest(target);
                found = true;
            }
            return found;
        }

        private Vector2 UltimateOffset()
        {
            if (_strike.UnitId == "don-gabriel" && !_reduced && ChargePath(out var start, out var end))
            {
                var point = Vector2.Lerp(start, end, Mathf.InverseLerp(UltRelease, UltImpactTime, _strikeAge));
                // Longer le bord intérieur du quinconce, y compris devant une case en retrait.
                if (!_duo) point.x = _strike.Side == CombatSide.Enemy ? Mathf.Max(start.x, end.x) : Mathf.Min(start.x, end.x);
                return (point + Vector2.right * (_strike.Side == CombatSide.Enemy ? 104 : -104)
                    - Chest(_strike.Caster)) * UltJump * (1 - UltReturn);
            }
            if (_strike.Clip != null || _strike.UnitId is "dalleva" or "mere-braisiere") return Vector2.zero;
            float k = BoardScale / _pixels * (_reduced ? .3f : 1);
            float direction = _strike.Side == CombatSide.Enemy ? -1 : 1;
            if (_strike.Kind == StrikeKind.Support) return Vector2.zero;
            if (_strike.Kind != StrikeKind.Melee)
                return Vector2.left * (direction * k * (3 * UltJump + 6 * UltHit) * (1 - UltReturn));
            Vector2 path = Vector2.zero;
            if (_strike.Targets.Length > 0)
                path = Chest(_strike.Targets[0]) - Chest(_strike.Caster);
            path = path.normalized * Mathf.Max(0, path.magnitude - 76 / _pixels);
            return (path * (UltHit * (_reduced ? .25f : 1)) -
                Vector2.right * (direction * 3 * k * (UltCharge - UltHit))) * (1 - UltReturn);
        }

        // Couleur des sorts et des zones par élément du lanceur.
        private static Color32 ElementColor(Element element) => element switch
        {
            Element.Earth => new Color32(232, 170, 92, 255),
            Element.Void => new Color32(184, 128, 255, 255),
            Element.Celestial => new Color32(255, 230, 140, 255),
            Element.Abyssal => new Color32(120, 200, 255, 255),
            Element.Flame => new Color32(255, 138, 74, 255),
            Element.Nature => new Color32(126, 224, 138, 255),
            _ => new Color32(232, 222, 255, 255)
        };

        private static readonly Color32 Ink = new Color32(17, 12, 38, 230);
        private static readonly Color32 AllyAim = new Color32(255, 218, 131, 255);
        private static readonly Color32 FoeAim = new Color32(255, 107, 120, 255);

        /// <summary>Couche transparente au-dessus du plateau de combat : traits, projectiles, zones.</summary>
        private void PrepareStrikes(VisualElement board)
        {
            _bodies.Clear();
            _strike = null;
            _lunging = null;
            _strikeAge = 0;
            _fx = Box(board, "aim fx");
            _fx.pickingMode = PickingMode.Ignore;
            _fx.generateVisualContent += PaintStrike;
        }

        private CombatSlot SlotOf(int id)
        {
            var piece = _replay?.Pieces.FirstOrDefault(p => p.Id == id);
            return piece == null ? null : _slots.Find(s => s.Side == piece.Side && s.Row == piece.Row && s.Column == piece.Column);
        }

        // Milieu du corps : la silhouette se tient au centre de la case et déborde vers le haut.
        private Vector2 Chest(int id)
        {
            var slot = SlotOf(id);
            if (slot == null || _fx == null) return Vector2.zero;
            return Chest(slot.Cell);
        }

        // La couche FX et les camps partagent la même origine sur le plateau.
        private Vector2 Chest(RuneSlot cell) => cell.BoardFeet - Vector2.up * (28 * BoardScale / _pixels);

        private Rect TileRect(int id)
        {
            var cell = SlotOf(id)?.Cell;
            return cell == null ? default : new Rect(cell.BoardFeet - cell.LocalFeet, cell.LocalFeet * 2);
        }

        /// <summary>Après chaque étape : une nouvelle action commence l'élan (et le cut-in d'une Ultime).</summary>
        private void BeginStrike()
        {
            if (_replay.Casting)
            {
                var caster = _session.Run.Combat.Units[_replay.Caster];
                var clips = AnimationsFor(caster.Definition.Id)?.animations;
                var clip = _replay.CastSlot == SkillSlot.Ultimate ? clips?.ultimate :
                    _replay.CastSlot == SkillSlot.Offensive ? clips?.attack : null;
                _strike = new Strike
                {
                    UnitId = caster.Definition.Id, Caster = _replay.Caster, Slot = _replay.CastSlot, Side = caster.Side,
                    Element = caster.Definition.Element, Clip = clip,
                    Kind = StrikeStyle.Of(caster.Definition, _replay.CastSlot, clip != null),
                    Targets = _replay.CastTargets.ToArray()
                };
                _strikeAge = 0;
                // Le camp qui agit passe devant, pour que la ruée ne passe pas sous les silhouettes d'en face.
                (caster.Side == CombatSide.Enemy ? _enemyCamp : _allyCamp)?.BringToFront();
                _highlights.BringToFront();
                if (_foreground.parent == _stage) _foreground.BringToFront();
                _fx?.BringToFront();
                CloseCutIn();
                if (_strike.Slot == SkillSlot.Ultimate)
                {
                    _ultimateNotice?.RemoveFromHierarchy();
                    _ultimateNotice = null;
                    if (caster.Side == CombatSide.Player) Announce(_replay.CastUltimate?.Name ?? T("ui.combat.turn_ult"), _replay.AssistanceText);
                    if (PresentationMath.CutInSeconds(_speed, _reduced) > 0) OpenCutIn(caster.Definition);
                }
            }
            else if (_replay.Caster < 0 && _strike != null)
            {
                _strike = null;
                _allyCamp?.BringToFront();
                _highlights.BringToFront();
                if (_foreground.parent == _stage) _foreground.BringToFront();
                _fx?.BringToFront();
            }
        }

        /// <summary>À chaque trame : ruée de l'attaquant (translation de son contenu) et repeinte de la couche d'effets.</summary>
        private void UpdateStrike()
        {
            VisualElement body = null;
            Vector2 offset = Vector2.zero;
            if (_cutIn != null)
            {
                if (_reduced || _strikeAge >= UltRelease) CloseCutIn();
                else DrawCutIn(_strikeAge / UltRelease);
            }
            if (_strike?.Slot == SkillSlot.Ultimate)
            {
                if (_bodies.TryGetValue(_strike.Caster, out body)) offset = UltimateOffset();
            }
            else if (_strike != null && _strike.Clip == null && _strike.Targets.Length > 0 && _bodies.TryGetValue(_strike.Caster, out body) &&
                _strike.Kind != StrikeKind.Support)
            {
                Vector2 from = Chest(_strike.Caster), to = Chest(_strike.Targets[0]);
                Vector2 path = to - from;
                bool melee = _strike.Kind == StrikeKind.Melee;
                float phase = PresentationMath.Lunge(_strikeAge, melee);
                if (melee && phase > 0)
                {
                    path.x -= Mathf.Sign(path.x) * 76 / _pixels;
                    offset = path * (2 * phase);
                }
                else if (phase < 0)
                    offset.x = Mathf.Sign(path.x) * phase / (melee ? .08f : .05f) * 3 * BoardScale / _pixels;
                else offset.x = Mathf.Clamp(path.x, -200, 200) * phase;
                if (_reduced) offset *= .25f;
            }
            if (_lunging != null && _lunging != body) _lunging.style.translate = new Translate(0, 0, 0);
            _lunging = body;
            if (body != null) body.style.translate = new Translate(Mathf.Round(offset.x), Mathf.Round(offset.y), 0);
            _fx?.MarkDirtyRepaint();
        }

        private void PaintStrike(MeshGenerationContext context)
        {
            if (_strike == null) return;
            var paint = context.painter2D;
            float t = EffectAge;
            Vector2 from = Chest(_strike.Caster);
            bool friendly = _strike.Kind == StrikeKind.Support;
            var color = friendly ? new Color32(140, 255, 170, 255) : ElementColor(_strike.Element);
            if (_strike.Slot == SkillSlot.Ultimate)
            {
                if (!_reduced && _strikeAge < UltRelease)
                {
                    // Voile limité au plateau, avec une ouverture autour du lanceur.
                    Rect r = _fx.contentRect;
                    paint.fillColor = new Color(.03f, .02f, .09f, .25f * UltCharge * (1 - UltJump));
                    paint.BeginPath();
                    paint.MoveTo(r.min);
                    paint.LineTo(new Vector2(r.xMax, r.yMin));
                    paint.LineTo(r.max);
                    paint.LineTo(new Vector2(r.xMin, r.yMax));
                    paint.ClosePath();
                    float radius = 39 * BoardScale / _pixels;
                    paint.MoveTo(from + Vector2.right * radius);
                    paint.Arc(from, radius, Angle.Degrees(0), Angle.Degrees(360));
                    paint.ClosePath();
                    paint.Fill(FillRule.OddEven);
                }
                float glow = UltHit * (1 - UltReturn);
                if (_strike.UnitId == "maitre-brumes")
                {
                    color = new Color32(194, 235, 255, 255);
                    // Nappes superposées, y compris devant les cases vides.
                    var cap = paint.lineCap;
                    paint.lineCap = LineCap.Round;
                    foreach (var slot in _slots)
                    {
                        if (slot.Side == _strike.Side) continue;
                        var center = Chest(slot.Cell);
                        var span = slot.Cell.LocalFeet;
                        for (int i = 0; i < 9; i++)
                        {
                            float drift = Mathf.Sin(i * 5 + slot.Column + (_reduced ? 0 : 4 * UltHit));
                            var p = center + new Vector2(drift * span.x * .4f, (i - 4) * span.y * .24f);
                            var width = Vector2.right * span.x * (.9f + .3f * drift);
                            Segment(paint, p - width, p + width, span.y * .62f, Fade(color, .07f * glow));
                        }
                    }
                    paint.lineCap = cap;
                }
                if (_strike.UnitId == "don-gabriel" && ChargePath(out var start, out var end))
                {
                    Segment(paint, start, end, 12, Fade(color, .5f * glow));
                    foreach (int target in _strike.Targets)
                        if (target != _strike.Caster && SlotOf(target)?.Side == _strike.Side)
                            Segment(paint, from, Chest(target), 7, Fade(color, glow));
                }
                if (_strike.UnitId is "mechambre" or "virecric" or "mere-braisiere")
                    color = PaintSecondLegends(paint, from, glow);
                if (_strike.UnitId is "nerath" or "ryujin" or "eldrichter" or "primas" or "kelemis" or "gileon")
                    color = PaintEpics(paint, glow);
                bool lastLegend = _strike.UnitId is "sourdent" or "enversiere";
                if (lastLegend && _strike.Targets.Length > 0) PaintLastLegends(paint, glow);
                foreach (int target in _strike.Targets) Zone(paint, TileRect(target), color, t);
                if (lastLegend) return;
                float unit = BoardScale / _pixels;
                if (!_reduced && _strikeAge < UltRelease)
                    for (int i = 0; i < 7; i++)
                    {
                        float u = Mathf.Clamp01((_strikeAge - i * .024f) / .30f);
                        float x = (i % 2 == 0 ? 1 : -1) * (12 + i * 2) * (1 - u);
                        Disc(paint, from + new Vector2(x, 26 - 34 * u) * unit, unit * .85f,
                            Fade(ElementColor(_strike.Element), 4 * u * (1 - u)));
                    }
                if (_strike.Clip == null) from += UltimateOffset() + Vector2.down * (6 * unit * UltJump * (1 - UltReturn) * (_reduced ? .3f : 1));
                if (friendly && _strikeAge >= UltRelease && _strikeAge < UltEnd)
                {
                    float wave = (_strikeAge - UltRelease) / .5f;
                    paint.strokeColor = Fade(color, 1 - wave);
                    paint.lineWidth = 2 * unit * (1 - wave);
                    paint.BeginPath();
                    paint.Arc(from, (6 + 45 * wave) * unit, Angle.Degrees(0), Angle.Degrees(360));
                    paint.Stroke();
                }
            }
            if (_strike.Slot == SkillSlot.Ultimate && _strike.UnitId is "don-gabriel" or "maitre-brumes" or "dalleva" or "mechambre" or "virecric" or "mere-braisiere") return;
            float aim = PresentationMath.AimAlpha(t);
            float flight = PresentationMath.Flight(t);
            foreach (int target in _strike.Targets)
            {
                if (target == _strike.Caster) continue;
                Vector2 to = Chest(target);
                if (aim > 0 && !friendly)
                    AimLine(paint, from, to, _strike.Side == CombatSide.Enemy ? FoeAim : AllyAim, aim);
                if (flight >= 0 && _strike.Kind != StrikeKind.Melee)
                    Projectile(paint, _strike.Kind, from, to, flight, color);
            }
        }

        private Color32 PaintEpics(Painter2D paint, float glow)
        {
            bool blade = _strike.UnitId == "nerath";
            bool storm = _strike.UnitId == "ryujin";
            var tint = _strike.UnitId switch
            {
                "primas" => new Color32(255, 201, 60, 255),
                "kelemis" => new Color32(255, 120, 74, 255),
                "gileon" => new Color32(150, 155, 255, 255),
                "nerath" => new Color32(201, 88, 255, 255),
                _ => new Color32(74, 212, 255, 255)
            };
            float scale = BoardScale / _pixels;
            foreach (int target in _strike.Targets)
            {
                var center = Chest(target);
                void Line(int x, int y, int dx, int dy)
                {
                    var a = center + new Vector2(x, y) * scale;
                    var b = center + new Vector2(dx, dy) * scale;
                    Segment(paint, a, b, 5 * scale, Fade(tint, glow));
                    Segment(paint, a, b, 2 * scale, Fade(Color.white, glow));
                }
                if (_strike.UnitId == "primas")
                {
                    Line(-26, 6, 24, -6);
                    Line(8, -15, 24, -6);
                }
                else if (_strike.UnitId == "kelemis")
                {
                    Line(0, -40, 0, 12);
                    Line(-14, -14, 14, -14);
                }
                else if (_strike.UnitId == "gileon")
                {
                    Line(-12, -18, 12, 18);
                    Line(12, -18, -12, 18);
                    Line(-12, -18, 12, -18);
                    Line(-12, 18, 12, 18);
                }
                else if (blade) Line(-18, 19, 18, -22);
                else if (storm)
                {
                    Line(6, -40, -7, -15);
                    Line(-7, -15, 5, -17);
                    Line(5, -17, -4, 4);
                }
                else
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Line(0, -21, sign * 16, -3);
                        Line(sign * 16, -3, 0, 21);
                    }
            }
            return tint;
        }

        private void PaintLastLegends(Painter2D paint, float glow)
        {
            if (glow <= 0) return;
            float scale = BoardScale / _pixels;
            float close = _reduced ? 1 : Mathf.InverseLerp(UltRelease, UltImpactTime, _strikeAge);
            int target = _strike.Targets[0];
            var center = Chest(target);
            if (_strike.UnitId == "sourdent")
            {
                var cell = SlotOf(target)?.Cell;
                var gauge = cell?.Q(className: "thin") ?? cell?.Q(className: "overhead");
                if (gauge != null && gauge.worldBound.width > 0) center = _fx.WorldToLocal(gauge.worldBound.center);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var jaw = center + Vector2.up * (sign * (4 + 16 * (1 - close)) * scale);
                    var edge = Vector2.right * (19 * scale);
                    Segment(paint, jaw - edge, jaw + edge, 7 * scale, Fade(new Color32(17, 7, 24, 255), glow));
                    for (int tooth = -1; tooth <= 1; tooth++)
                    {
                        var root = jaw + edge * (.72f * tooth + sign * .15f);
                        Segment(paint, root, root - Vector2.up * (sign * 6 * scale), 3 * scale,
                            Fade(new Color32(255, 232, 183, 255), glow));
                    }
                }
                return;
            }

            var end = Chest(_strike.Targets[_strike.Targets.Length - 1]);
            var axis = end == center ? Vector2.up : (end - center).normalized;
            var across = new Vector2(-axis.y, axis.x);
            var first = center - axis * (22 * scale);
            var last = end + axis * (22 * scale);
            var ice = Fade(new Color32(127, 224, 255, 255), glow);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var offset = across * (sign * 18 * (1 - close) * scale);
                var edge = (center + end) / 2 + offset + across * (sign * 20 * scale);
                Segment(paint, first + offset, edge, 4 * scale, ice);
                Segment(paint, edge, last + offset, 4 * scale, ice);
            }
            if (close > .65f) Segment(paint, first, last, 2 * scale, Fade(Color.white, glow));
        }

        private Color32 PaintSecondLegends(Painter2D paint, Vector2 from, float glow)
        {
            float scale = BoardScale / _pixels;
            float travel = _reduced ? 1 : Mathf.InverseLerp(UltRelease, UltImpactTime, _strikeAge);
            if (_strike.UnitId == "virecric")
            {
                var copper = new Color32(255, 164, 87, 255);
                var source = SlotOf(_strike.Caster);
                var bell = Vector2.Lerp(from, source.Cell.BoardFeet, travel);
                Segment(paint, from, bell, 4 * scale, Fade(copper, glow));
                Disc(paint, bell, 6 * scale, Fade(copper, glow));
                foreach (int id in _strike.Targets)
                {
                    var front = SlotOf(id);
                    if (source.Row != BoardRow.Back || front?.Row != BoardRow.Front || front.Column != source.Column) continue;
                    paint.strokeColor = Fade(copper, glow);
                    paint.lineWidth = 4 * scale;
                    paint.BeginPath();
                    paint.MoveTo(bell);
                    paint.QuadraticCurveTo((bell + Chest(id)) / 2 + Vector2.down * (55 * scale), Chest(id));
                    paint.Stroke();
                }
                return copper;
            }
            if (_strike.UnitId == "mechambre")
            {
                var wax = new Color32(184, 255, 103, 255);
                int flames = 0;
                foreach (var piece in _replay.Pieces)
                {
                    if (!piece.Dead || piece.Side != _strike.Side || _session.Run.Combat.Units[piece.Id].IsSummon) continue;
                    var tip = from + new Vector2((flames == 0 ? -1 : 1) * (12 + 18 * travel), -32 + 16 * travel) * scale;
                    Segment(paint, from, tip, 6 * scale, Fade(wax, glow));
                    Disc(paint, tip, 5 * scale, Fade(wax, glow));
                    foreach (int id in _strike.Targets)
                        Segment(paint, TileRect(piece.Id).center, Chest(id), 2 * scale, Fade(wax, glow * .32f));
                    if (++flames == 2) break;
                }
                return wax;
            }
            var fire = ElementColor(Element.Flame);
            foreach (int id in _strike.Targets)
                if (id != _strike.Caster && SlotOf(id)?.Side == _strike.Side)
                    Disc(paint, Vector2.Lerp(Chest(id), from, Mathf.Min(1, travel * 2)), 5 * scale, Fade(fire, glow));
            if (travel > .5f && ChargePath(out var start, out var end))
            {
                var edge = Vector2.Lerp(start, end, travel * 2 - 1);
                Segment(paint, start, edge, 13 * scale, Fade(fire, .45f * glow));
                int tongues = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, edge) / (7 * scale)));
                for (int i = 0; i <= tongues; i++)
                {
                    var ember = Vector2.Lerp(start, edge, (float)i / tongues);
                    var width = Vector2.right * (6 * scale);
                    var tip = ember + new Vector2(i % 2 == 0 ? 6 : -4, -12 - i % 3 * 5) * scale;
                    Triangle(paint, ember - width, ember + width, tip, Fade(fire, .8f * glow));
                    Disc(paint, ember, 3 * scale, Fade(new Color32(255, 233, 128, 255), glow));
                }
            }
            return fire;
        }

        private static Color32 Fade(Color32 color, float alpha) =>
            new Color32(color.r, color.g, color.b, (byte)Mathf.Clamp(color.a * alpha, 0, 255));

        private static void Segment(Painter2D paint, Vector2 a, Vector2 b, float width, Color32 color)
        {
            paint.lineWidth = width;
            paint.strokeColor = color;
            paint.BeginPath();
            paint.MoveTo(a);
            paint.LineTo(b);
            paint.Stroke();
        }

        private static void Triangle(Painter2D paint, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            paint.fillColor = color;
            paint.BeginPath();
            paint.MoveTo(a);
            paint.LineTo(b);
            paint.LineTo(c);
            paint.ClosePath();
            paint.Fill();
        }

        private static void Disc(Painter2D paint, Vector2 center, float radius, Color32 color)
        {
            paint.fillColor = color;
            paint.BeginPath();
            paint.Arc(center, radius, Angle.Degrees(0), Angle.Degrees(360));
            paint.ClosePath();
            paint.Fill();
        }

        // Trait pointillé et pointe de flèche, du lanceur vers la cible.
        private static void AimLine(Painter2D paint, Vector2 a, Vector2 b, Color32 color, float alpha)
        {
            Vector2 path = b - a;
            float length = path.magnitude;
            const int maxDashes = 1024;
            if (float.IsNaN(length) || length > 52 + 14 * maxDashes)
            {
                Debug.LogError($"Trait de visée hors limites ({length} px)");
                return;
            }
            if (length < 30) return;
            Vector2 dir = path / length, side = new Vector2(-dir.y, dir.x);
            Vector2 tip = b - dir * 14;
            for (int d = 18; d < length - 34; d += 14)
            {
                Vector2 p = a + dir * d, q = a + dir * Mathf.Min(d + 8, length - 34);
                Segment(paint, p, q, 7, Fade(Ink, alpha));
                Segment(paint, p, q, 4, Fade(color, alpha));
            }
            Triangle(paint, tip + dir * 2, tip - dir * 17 + side * 10, tip - dir * 17 - side * 10, Fade(Ink, alpha));
            Triangle(paint, tip, tip - dir * 14 + side * 7, tip - dir * 14 - side * 7, Fade(color, alpha));
        }

        private static void Projectile(Painter2D paint, StrikeKind kind, Vector2 a, Vector2 b, float u, Color32 color)
        {
            Vector2 path = b - a;
            Vector2 p = Vector2.Lerp(a, b, u);
            Vector2 dir = path.sqrMagnitude > 1 ? path.normalized : Vector2.up;
            if (kind == StrikeKind.Bomb)
            {
                // Lob : arc au-dessus de la ligne droite.
                float lift = (16 + path.magnitude * .12f) * 4 * u * (1 - u);
                p.y -= lift;
                Vector2 next = Vector2.Lerp(a, b, Mathf.Min(1, u + .05f));
                next.y -= (16 + path.magnitude * .12f) * 4 * (u + .05f) * (1 - u - .05f);
                dir = (next - p).sqrMagnitude > .01f ? (next - p).normalized : dir;
            }
            Vector2 side = new Vector2(-dir.y, dir.x);
            // Halo clair sous chaque projectile : il se détache sur les silhouettes sombres.
            Disc(paint, p, 17, Fade(new Color32(255, 244, 214, 255), .22f));
            Disc(paint, p, 11, Fade(new Color32(255, 244, 214, 255), .3f));
            switch (kind)
            {
                case StrikeKind.Spear:
                    Segment(paint, p - dir * 42, p + dir * 2, 7, Ink);
                    Segment(paint, p - dir * 42, p, 4, new Color32(222, 230, 242, 255));
                    Triangle(paint, p + dir * 12, p - dir * 2 + side * 7, p - dir * 2 - side * 7, Ink);
                    Triangle(paint, p + dir * 9, p + side * 4.5f, p - side * 4.5f, new Color32(240, 246, 255, 255));
                    break;
                case StrikeKind.Arrow:
                    Segment(paint, p - dir * 22, p, 5, Ink);
                    Segment(paint, p - dir * 22, p, 2, new Color32(214, 170, 112, 255));
                    Triangle(paint, p + dir * 8, p - dir * 2 + side * 5, p - dir * 2 - side * 5, new Color32(206, 210, 222, 255));
                    Segment(paint, p - dir * 22, p - dir * 28 + side * 5, 2, new Color32(250, 246, 236, 255));
                    Segment(paint, p - dir * 22, p - dir * 28 - side * 5, 2, new Color32(250, 246, 236, 255));
                    break;
                case StrikeKind.Bomb:
                    float r = 8 * (1 + .45f * Mathf.Sin(u * Mathf.PI));
                    Disc(paint, p, r + 2.5f, new Color32(255, 236, 190, 255));
                    Disc(paint, p, r + 1, Ink);
                    Disc(paint, p, r, new Color32(64, 52, 88, 255));
                    Disc(paint, p + new Vector2(-2, -2), 2, new Color32(140, 128, 170, 255));
                    Disc(paint, p + new Vector2(5, -8), Mathf.Repeat(Time.unscaledTime * 12, 2) < 1 ? 3.5f : 2.5f, new Color32(255, 220, 110, 255));
                    break;
                default:
                    // Sort ou soutien : orbe lumineuse et traînée.
                    for (int i = 3; i >= 1; i--)
                        Disc(paint, p - dir * (9 * i), 6 - i, Fade(color, .55f - .12f * i));
                    Disc(paint, p, 11, Fade(color, .35f));
                    Disc(paint, p, 7, Ink);
                    Disc(paint, p, 6, color);
                    Disc(paint, p, 2.5f, new Color32(255, 255, 255, 255));
                    break;
            }
        }

        // Zone d'une Ultime : cases ciblées soulignées pendant l'élan, puis souffle qui s'étend à l'impact.
        private void Zone(Painter2D paint, Rect rect, Color32 color, float t)
        {
            if (rect.width <= 0) return;
            void Frame(Rect r, float width, Color32 c)
            {
                paint.lineWidth = width;
                paint.strokeColor = c;
                paint.BeginPath();
                paint.MoveTo(new Vector2(r.xMin, r.yMin));
                paint.LineTo(new Vector2(r.xMax, r.yMin));
                paint.LineTo(new Vector2(r.xMax, r.yMax));
                paint.LineTo(new Vector2(r.xMin, r.yMax));
                paint.ClosePath();
                paint.Stroke();
            }
            void Fill(Rect r, Color32 c)
            {
                paint.fillColor = c;
                paint.BeginPath();
                paint.MoveTo(new Vector2(r.xMin, r.yMin));
                paint.LineTo(new Vector2(r.xMax, r.yMin));
                paint.LineTo(new Vector2(r.xMax, r.yMax));
                paint.LineTo(new Vector2(r.xMin, r.yMax));
                paint.ClosePath();
                paint.Fill();
            }
            float blast = PresentationMath.Blast(t);
            if (t < PresentationMath.Wind)
            {
                float pulse = _reduced ? .6f : .45f + .35f * Mathf.Sin(t * 22);
                Fill(rect, Fade(color, .2f * pulse));
                Frame(rect, 3, Fade(color, pulse));
            }
            else if (blast >= 0)
            {
                float grow = 18 * Mathf.Sqrt(blast);
                Fill(rect, Fade(color, .5f * (1 - blast)));
                Frame(new Rect(rect.x - grow, rect.y - grow * .5f, rect.width + grow * 2, rect.height + grow), 4, Fade(color, 1 - blast));
                Frame(rect, 2, Fade(new Color32(255, 255, 255, 255), 1 - blast));
            }
        }

        // --- Cut-in d'Ultime : bandeau avec le portrait et le nom de l'Ultime ---

        private VisualElement _ultimateNotice;

        private void PositionUltimateNotice()
        {
            _ultimateNotice.style.top = _threat?.style.display.value == DisplayStyle.Flex
                ? (_mobile ? 104 : 118) : (_mobile ? 76 : 102);
        }

        // Reste lisible après le cut-in, y compris à vitesse x4 ou sans animations.
        private void Announce(string title, string assistance = null)
        {
            _ultimateNotice?.RemoveFromHierarchy();
            var notice = _ultimateNotice = Box(_session.Page, "ultimateNotice");
            PositionUltimateNotice();
            notice.pickingMode = PickingMode.Ignore;
            Text(notice, title, "gold cutUnit wrap").pickingMode = PickingMode.Ignore;
            if (assistance != null)
                Text(notice, assistance, "wrap").pickingMode = PickingMode.Ignore;
            float start = Time.unscaledTime;
            ScheduleGuarded(notice, () =>
            {
                float age = Time.unscaledTime - start;
                if (!_reduced) notice.style.opacity = Mathf.Clamp01((1.6f - age) / .2f);
                if (age >= 1.6f)
                {
                    notice.RemoveFromHierarchy();
                    if (_ultimateNotice == notice) _ultimateNotice = null;
                }
            }).Every(32);
        }

        private void OpenCutIn(UnitDefinition unit)
        {
            CloseCutIn();
            bool enemy = _strike?.Side == CombatSide.Enemy;
            if (_ultimateNotice != null) _ultimateNotice.style.visibility = Visibility.Hidden;
            _cutIn = Box(_session.Page, "cutIn");
            _cutIn.pickingMode = PickingMode.Ignore;
            var band = Box(_cutIn, enemy ? "row cutBand foe" : "row cutBand");
            band.style.top = 0;
            band.pickingMode = PickingMode.Ignore;
            var art = Box(band, "cutArt");
            var sprite = StrikePose(unit.Id, true) ?? Frames(unit.Id)[3];
            if (sprite != null)
            {
                var image = Add(art, new Image { image = sprite.texture, scaleMode = ScaleMode.StretchToFill,
                    pickingMode = PickingMode.Ignore }, "cutSprite");
                const int k = 2;
                image.style.width = sprite.texture.width * k / _pixels;
                image.style.height = sprite.texture.height * k / _pixels;
                if (enemy != FacingLeft.Contains(unit.Id.Replace("-elite", "")))
                    image.style.scale = new Scale(new Vector3(-1, 1, 1));
            }
            var words = Box(band, "cutWords");
            Text(words, T("ui.combat.cutin"), "muted cutTag");
            Text(words, _replay.CastUltimate?.Name ?? "", "title cutName");
            Text(words, _replay.Assistant == null ? unit.Name : _replay.AssistanceText, "gold cutUnit wrap");
            DrawCutIn(0);
        }

        /// <summary>Progression 0 → 1 : le bandeau glisse, tient, puis s'efface.</summary>
        private void DrawCutIn(float progress)
        {
            if (_cutIn == null) return;
            var band = _cutIn.Q(className: "cutBand");
            float enter = Mathf.Clamp01(progress / .2f);
            float leave = Mathf.Clamp01((progress - .8f) / .2f);
            float slide = (1 - enter) * (1 - enter);
            bool enemy = band.ClassListContains("foe");
            band.style.translate = new Translate(Mathf.Round((enemy ? 1 : -1) * 1256 * slide), 0, 0);
            band.style.opacity = 1 - leave;
        }

        private void CloseCutIn()
        {
            if (_cutIn != null && _ultimateNotice != null) _ultimateNotice.style.visibility = Visibility.Visible;
            _cutIn?.RemoveFromHierarchy();
            _cutIn = null;
        }

        // --- Poses dessinées optionnelles : Resources/PrototypeUnits/{id}_attack et {id}_ultimate ---

        private readonly Dictionary<string, Sprite> _strikePoses = new Dictionary<string, Sprite>();

        /// <summary>Pose d'attaque (ou d'Ultime, à défaut d'attaque) si le fichier existe, sinon null.</summary>
        private Sprite StrikePose(string id, bool ultimate)
        {
            Sprite Load(string suffix)
            {
                string key = id + "_" + suffix;
                if (_strikePoses.TryGetValue(key, out var sprite)) return sprite;
                sprite = Resources.Load<Sprite>("PrototypeUnits/" + key) ??
                    (id.EndsWith("-elite") ? Resources.Load<Sprite>("PrototypeUnits/" + id.Replace("-elite", "") + "_" + suffix) : null);
                _strikePoses.Add(key, sprite);
                return sprite;
            }
            return ultimate ? Load("ultimate") ?? Load("attack") : Load("attack");
        }
    }
}
