using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _platesLayer, _bossHud;
        private Label _plateHint;
        private int _bossId, _previewId;
        private float _previewUntil;
        private static readonly Color32 PlateGold = new(255, 229, 152, 255);
        private static readonly Color32 PlateDark = new(18, 13, 31, 240);

        private static VisualElement Strip(VisualElement parent, float x, float y, float w, float h,
            Color color, string tag = null)
        {
            var strip = new VisualElement { pickingMode = PickingMode.Ignore };
            parent.Add(strip);
            if (tag != null) strip.AddToClassList(tag);
            strip.style.position = Position.Absolute;
            strip.style.left = x;
            strip.style.top = y;
            strip.style.width = w;
            strip.style.height = h;
            strip.style.backgroundColor = color;
            return strip;
        }

        private static Label PlateText(VisualElement parent, string value, float x, float y, float w, float h,
            int size = 12, string tag = "plateText")
        {
            var label = CombatLabel(parent, value, tag);
            label.pickingMode = PickingMode.Ignore;
            label.style.position = Position.Absolute;
            label.style.left = x;
            label.style.top = y;
            label.style.width = w;
            label.style.height = h;
            label.style.fontSize = size;
            label.style.color = Color.white;
            label.style.unityTextOutlineWidth = 0;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.overflow = Overflow.Visible;
            return label;
        }

        private void CreatePlates(VisualElement board)
        {
            _previewId = -1;
            _platesLayer = Camp(board, "plates");
            _platesLayer.BringToFront();
            _platesLayer.style.transformOrigin = new TransformOrigin(0, 0);
            _platesLayer.generateVisualContent += ctx =>
            {
                foreach (var actor in _living)
                {
                    float gap = actor.Head.y - actor.Plate.yMax;
                    if (!actor.Boss && gap > 6 && Mathf.Abs(actor.Head.x - actor.Plate.center.x) <= actor.Plate.width / 2)
                        Segment(ctx.painter2D, actor.Head, actor.Head - Vector2.up * Mathf.Min(24, gap), 1, PlateGold);
                }
            };
            int width = _mobile ? 256 : 416;
            _bossHud = Strip(_session.Page, 0, _mobile ? 44 : 68, width, _mobile ? 38 : 52, Color.clear);
            _bossHud.style.left = Length.Percent(50);
            _bossHud.style.marginLeft = -width / 2;
            _plateHint = PlateText(_session.Page, "", 0, 0, 300, 24, _mobile ? 13 : 16);
            _plateHint.style.backgroundColor = (Color)new Color32(18, 13, 31, 255);
            _plateHint.style.color = (Color)PlateGold;
            _plateHint.style.display = DisplayStyle.None;
        }

        private void SelectBoss(bool guardian)
        {
            _bossId = _session.Run.Combat.Units.Where(u => !u.IsSummon && u.Side == CombatSide.Enemy &&
                    (guardian || u.Definition.PhaseTwo != null))
                .OrderByDescending(u => u.Definition.PhaseTwo != null).ThenByDescending(u => u.Definition.MaxHealth)
                .FirstOrDefault()?.Id ?? -1;
            if (_bossId >= 0) _forecast.style.display = DisplayStyle.None;
        }

        private void BindPlateHover(VisualElement source, System.Action show)
        {
            source.RegisterCallback<PointerEnterEvent>(e =>
            {
                if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) show();
            });
            source.RegisterCallback<PointerLeaveEvent>(e =>
            {
                if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) _previewId = -1;
            });
        }

        private void PreviewPlate(RuneSlot cell)
        {
            var actor = _slots.FirstOrDefault(s => s.Cell == cell)?.Actor;
            if (actor == null || actor.Piece.Dead) return;
            _previewId = actor.Piece.Id;
            _previewUntil = _mobile ? Time.unscaledTime + 2.5f : float.PositiveInfinity;
        }

        private static string PlateHealth(CombatReplay.Piece p) =>
            $"{p.Health}/{p.Maximum}" + (p.Shield > 0 ? $" (+{p.Shield})" : "");

        private void DrawPlate(CombatActor actor)
        {
            var p = actor.Piece;
            var info = _session.Run.Combat.Units[p.Id];
            bool boss = actor.Boss = p.Id == _bossId;
            bool mini = actor.Mini = info.IsSummon && (p.Unit.Id is "rat" or "rats" or "araignee" or "petit-slime" or "objet-anime" ||
                p.Unit.Id.StartsWith("tourelle-"));
            bool enemy = p.Side == CombatSide.Enemy;
            while (info.IsSummon && info.SummonerId >= 0) info = _session.Run.Combat.Units[info.SummonerId];
            bool second = _duo && info.StartColumn >= Gameplay.Run.RunEngine.ColumnsPerPlayer;
            Color32 camp = enemy ? new(255, 77, 109, 255) : second ? new(255, 140, 66, 255) : new(61, 220, 220, 255);
            int w = boss ? _mobile ? 256 : 416 : mini ? 40 : _mobile && _duo ? 46 : _mobile ? 50 : 74;
            int h = boss ? _mobile ? 38 : 52 : mini ? 8 : _mobile && _duo ? 17 : _mobile ? 21 : 19;
            if (actor.Gauge == null)
            {
                var root = actor.Gauge = Strip(boss ? _bossHud : _platesLayer, 0, 0, w, h, Color.clear,
                    boss ? "bossPlate" : "overhead");
                root.userData = p;
                root.pickingMode = PickingMode.Position;
                BindPlateHover(root, () => PreviewPlate(actor.Root));
                BindInspection(root, () => OpenUnitBubbleForActor(p.Id), () => PreviewPlate(actor.Root));
            }
            var plate = actor.Gauge;
            plate.Clear();
            actor.Trail = null;
            actor.ShowHp = _options.HealthNumbers;
            actor.Control?.RemoveFromHierarchy();
            actor.Control = null;
            if (p.Dead) { plate.style.display = DisplayStyle.None; return; }
            int row = DrawChips(plate, p, boss, h);
            bool frozen = p.Counters[(int)EffectKind.Freeze] > 0;
            bool stunned = p.Active("ui.status.stunned", _replay.Time);
            if (p.UltimateBlock(_replay.Time) != null)
            {
                string symbol = frozen ? "*" : stunned ? "!" : p.Active("ui.status.charm", _replay.Time) ? "♥" : "×";
                actor.Control = PlateText(actor.Content, symbol, 0, 0, 16, 16, 15);
                actor.Control.style.color = frozen ? Color.cyan : (Color)PlateGold;
                actor.Control.style.backgroundColor = (Color)PlateDark;
            }
            plate.style.height = h + row;
            actor.Plate.size = new Vector2(mini && row > 0 ? 68 : w, h + row);
            plate.style.width = actor.Plate.width;
            int x = boss ? h : mini ? 1 : 19;
            int y = boss ? _mobile ? 16 : 21 : 1;
            int width = w - x - (boss ? 5 : 1);
            bool blocked = p.UltimateBlock(_replay.Time) != null;
            bool ready = p.Unit.MaxMana > 0 && p.Mana >= p.Unit.MaxMana && !blocked;
            var frame = Strip(plate, (actor.Plate.width - w) / 2, row, w, h, boss ? new Color32(200, 152, 86, 255) : camp);
            Strip(frame, 1, 1, w - 2, h - 2, PlateDark);
            if (boss)
            {
                var face = new Image { sprite = Frames(p.Unit.Id)[0], pickingMode = PickingMode.Ignore };
                Strip(frame, 2, 2, h - 4, h - 4, PlateDark).Add(face);
                face.style.width = face.style.height = h - 4;
                PlateText(frame, p.Unit.Name, x, 1, width - (_mobile ? 84 : 130), y - 1, _mobile ? 12 : 16)
                    .style.unityTextAlign = TextAnchor.MiddleLeft;
                PlateText(frame, PlateHealth(p), w - (_mobile ? 88 : 134), 1, _mobile ? 84 : 130, y - 1, _mobile ? 12 : 16)
                    .style.unityTextAlign = TextAnchor.MiddleRight;
                var skill = p.CurrentUltimate ?? p.Unit.Periodic;
                if (skill != null) PlateText(frame, skill.Name, x, h - 15, width, 14).style.color = (Color)PlateGold;
            }
            else if (!mini)
            {
                bool hero = _replay.IsHero(p.Id);
                var metal = hero || p.Unit.Stars >= 3 ? PlateGold : p.Unit.Stars == 2 ?
                    new Color32(208, 221, 240, 255) : new Color32(222, 152, 91, 255);
                var badge = Strip(frame, 1, 1, 18, h - 2, Color.Lerp(PlateDark, metal, .16f));
                badge.generateVisualContent += ctx =>
                {
                    var pen = ctx.painter2D;
                    if (hero && h < 19) return;
                    if (enemy) Triangle(pen, new(5, 1), new(1, 7), new(9, 7), camp);
                    else if (!second) Disc(pen, new(5, 4), 3, camp);
                    else Diamond(pen, 5, 4, camp);
                    if (hero || p.Unit.Awakening != null)
                    {
                        if (!hero) Diamond(pen, 13, 4, PlateGold);
                        else for (int i = 0; i < 3; i++)
                            Triangle(pen, new(9 + i * 4, 1), new(10, 7), new(16, 7), PlateGold);
                    }
                    if (!hero)
                        for (int i = 0; i < p.Unit.Stars; i++)
                        {
                            float cx = 9 + (i - (p.Unit.Stars - 1) * .5f) * 6;
                            pen.fillColor = metal;
                            pen.BeginPath();
                            for (int j = 0; j < 10; j++)
                            {
                                float angle = j * Mathf.PI / 5;
                                var point = new Vector2(cx, h - 7) + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * (j % 2 == 0 ? 3.6f : 1.7f);
                                if (j == 0) pen.MoveTo(point); else pen.LineTo(point);
                            }
                            pen.ClosePath();
                            pen.Fill();
                        }
                };
                if (hero)
                {
                    var level = PlateText(badge, "N" + State.HeroLevel, -1, h - 15, 20, 15, 14);
                    level.style.color = (Color)PlateGold;
                    level.style.unityTextOutlineWidth = 1;
                    level.style.unityTextOutlineColor = (Color)Ink;
                }
            }
            int hpHeight = boss ? _mobile ? 7 : 10 : mini ? 4 : h - 10;
            bool critical = p.Health * 4L <= p.Maximum;
            var hp = Strip(frame, x, y, width, hpHeight, new Color32(57, 25, 45, 255), "hpTrack");
            if (critical)
            {
                hp.AddToClassList("criticalHp");
                Strip(frame, 0, 0, w, 1, new Color32(255, 99, 86, 255));
            }
            float capacity = Mathf.Max(p.Maximum, (float)p.Health + p.Shield);
            var (life, ward, step) = PresentationMath.HealthTrack(p.Health, p.Maximum, p.Shield, width);
            Strip(hp, 0, 0, life, hpHeight, enemy ? new Color32(216, 53, 82, 255) : new Color32(58, 187, 105, 255));
            Strip(hp, 0, 0, life, 1, new Color(1, 1, 1, .48f));
            if (!_reduced && actor.Hud.hp > p.Health)
            {
                actor.TrailStart = Time.unscaledTime;
                actor.TrailWidth = Mathf.Min(width - life, width * (actor.Hud.hp - p.Health) / capacity);
            }
            if (!_reduced && actor.TrailWidth > 0)
                actor.Trail = Strip(hp, life, 0, actor.TrailWidth, hpHeight, new Color32(255, 196, 177, 255));
            if (p.Shield > 0)
            {
                var shield = Strip(hp, life, 0, ward, hpHeight, PlateGold, "shieldFill");
                if (capacity > p.Maximum) Strip(shield, 0, 0, 1, hpHeight, Color.white);
            }

            for (int mark = step; mark < capacity; mark += step)
                Strip(hp, Mathf.Round(width * mark / capacity), 0, 1, hpHeight,
                    new Color(.09f, .04f, .16f, mark % (4 * step) == 0 ? .85f : .45f));
            if (boss)
            {
                float phase = width * (p.Unit.PhaseThreshold > 0 ? p.Unit.PhaseThreshold : 50) / 100f;
                Strip(hp, phase - 1, 0, 2, hpHeight, PlateGold, "phaseNotch").generateVisualContent +=
                    ctx => Triangle(ctx.painter2D, new(-4, 0), new(6, 0), new(1, 6), PlateGold);
            }
            else if (!mini && _options.HealthNumbers)
            {
                var value = PlateText(hp, p.Health.ToString(), 0, -2, width, hpHeight + 4, 12, "hpValue");
                value.style.backgroundColor = new Color(0, 0, 0, .32f);
            }
            if (!mini && p.Unit.MaxMana > 0)
            {
                int mh = boss ? 3 : 5;
                var mana = Strip(frame, x, y + hpHeight, width, mh, ready ? PlateGold : new Color32(18, 28, 62, 255), "manaTrack");
                mana.AddToClassList("thin");
                if (ready || blocked) mana.AddToClassList(blocked ? "manaBlocked" : "manaFull");
                Strip(mana, 0, ready ? 1 : 0, width * Mathf.Clamp01((float)p.Mana / p.Unit.MaxMana), mh - (ready ? 2 : 0),
                    blocked ? new Color32(168, 84, 220, 255) : new Color32(88, 184, 255, 255));
                if (blocked) Strip(mana, width / 2 - 1, 0, 3, mh, new Color32(236, 167, 255, 255));
            }
            bool stopped = stunned || frozen;
            var track = Strip(frame, x, h - 3, width, 2, stopped ? Color.gray : (Color)Ink);
            actor.Charge = Strip(track, 0, 0, 0, 2, stopped ? Color.gray : new Color32(255, 207, 100, 255), "chargeFill");
        }

        private static void Diamond(Painter2D pen, float x, float y, Color32 color)
        {
            Triangle(pen, new(x, y - 4), new(x - 4, y), new(x + 4, y), color);
            Triangle(pen, new(x, y + 4), new(x - 4, y), new(x + 4, y), color);
        }

        private int DrawChips(VisualElement plate, CombatReplay.Piece p, bool boss, int h)
        {
            int total = 0, limit = boss ? 6 : 3;
            int y = boss ? h : 0;
            void Chip(string text, EffectKind? kind = null)
            {
                if (++total > limit) return;
                if (boss && total == 1) Strip(plate, h - 3, h, limit * 20 + 26, 19, PlateDark);
                var chip = Strip(plate, (boss ? h : 0) + (total - 1) * (boss ? 20 : 16), y, boss ? 18 : 14, boss ? 18 : 14, PlateDark, "effectChip");
                if (kind.HasValue) EffectIconElement(chip, kind.Value, boss ? 18 : 14);
                PlateText(chip, text, 0, 1, 15, 14, 12, "effectCount").style.unityTextAlign = TextAnchor.LowerRight;
            }
            if (p.Active("ui.status.stunned", _replay.Time)) Chip("!");
            if (p.Active("ui.status.charm", _replay.Time)) Chip("♥");
            foreach (var kind in EffectPriority)
                if (p.Counters[(int)kind] > 0) Chip(p.Counters[(int)kind].ToString(), kind);
            if (p.Active("ui.status.taunt", _replay.Time)) Chip("T");
            if (p.Active("ui.status.hidden", _replay.Time) || p.Active("ui.hidden_turn", _replay.Time)) Chip("F");
            if (p.Active("ui.status.dodge", _replay.Time)) Chip("E");
            if (p.Active("ui.status.ultshield", _replay.Time)) Chip("U");
            if (total > limit)
                PlateText(plate, "+" + (total - limit), (boss ? h : 0) + limit * (boss ? 20 : 16), y, 20, 14, 12, "moreEffects")
                    .style.backgroundColor = (Color)PlateDark;
            if (boss) _bossHud.style.height = h + (total == 0 ? 0 : 19);
            return total == 0 || boss ? 0 : 15;
        }

        private readonly System.Collections.Generic.List<CombatActor> _orderedPlates = new();

        private void PlacePlates()
        {
            // Les sprites sont en coordonnées du plateau. Les plaques gardent la taille du HUD.
            float scale = _stage.style.scale.value.value.x;
            _platesLayer.style.scale = new Scale(new Vector3(1 / scale, 1 / scale, 1));
            Vector2 origin = _session.Page.WorldToLocal(_stage.LocalToWorld(Vector2.zero));
            float pageWidth = _session.Page.layout.width;
            if (float.IsNaN(pageWidth)) return;
            var controls = _actorHud.layout;
            var bossArea = _bossHud.layout;
            bossArea.height = _bossHud.style.height.value.value;
            CombatActor preview = null;
            _orderedPlates.Clear();
            _orderedPlates.AddRange(_living);
            _orderedPlates.Sort((a, b) =>
            {
                int order = a.Bounds.yMin.CompareTo(b.Bounds.yMin);
                return order != 0 ? order : a.Piece.Id.CompareTo(b.Piece.Id);
            });
            for (int i = 0; i < _orderedPlates.Count; i++)
            {
                var a = _orderedPlates[i];
                if (a.Trail != null)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime - a.TrailStart) / .28f);
                    a.Trail.style.width = a.TrailWidth * (1 - t);
                    if (t >= 1) { a.TrailWidth = 0; a.Trail = null; }
                }
                if (a.Piece.Id == _previewId && Time.unscaledTime < _previewUntil && !UnitBubbleOpen) preview = a;
                if (a.Control != null) SetPosition(a.Control, a.Root.LocalFeet.x + a.Shape.xMax - 8,
                    a.Root.LocalFeet.y + a.Shape.yMin + 4);
                if (a.Boss) continue;
                a.Head = new Vector2(a.Bounds.center.x, a.Bounds.yMin) * scale;
                if (!_continuous)
                {
                    var shift = a.Content.style.translate.value;
                    a.Head += new Vector2(shift.x.value, shift.y.value) * scale;
                }
                var rect = a.Plate;
                float left = Mathf.Round(a.Head.x - rect.width / 2);
                float top = Mathf.Round(a.Head.y - rect.height - 3);
                float best = float.MaxValue;
                // Réserver la place des têtes voisines avant de poser la première plaque.
                float bias = 0;
                for (int j = i + 1; j < _orderedPlates.Count; j++)
                {
                    var b = _orderedPlates[j];
                    if (b.Boss) continue;
                    float dx = (b.Bounds.center.x - a.Bounds.center.x) * scale;
                    float dy = (b.Bounds.yMin - a.Bounds.yMin) * scale;
                    if (dy > b.Plate.height + 1 || Mathf.Abs(dx) >= rect.width) continue;
                    // En face à face, les deux plaques partagent le déplacement.
                    bias = -Mathf.Sign(dx) * Mathf.Min(29, Mathf.Ceil((rect.width + 2 - Mathf.Abs(dx)) / 2));
                    break;
                }
                // Chercher la position libre la plus proche, puis élargir latéralement en mêlée.
                for (int dx = 0; dx <= 30 && dx <= Mathf.Abs(bias) + best; dx += 3)
                for (int side = -1; side <= 1; side += 2)
                for (int dy = 0; dy <= 20; dy++)
                    TryPosition(dx * side, -dy);

                void TryPosition(int dx, int dy)
                {
                    if (dx * dx + (dy - 3) * (dy - 3) > 31 * 31) return;
                    float cost = Mathf.Abs(dx - bias) + Mathf.Abs(dy);
                    if (cost >= best) return;
                    var candidate = new Rect(left + dx, top + dy, rect.width, rect.height);
                    var screen = new Rect(candidate.position + origin, candidate.size);
                    if (screen.xMin < 1 || screen.xMax > pageWidth - 1 || screen.yMin < (_mobile ? 43 : 65) ||
                        screen.Overlaps(controls) || _bossId >= 0 && screen.Overlaps(bossArea)) return;
                    var margin = new Rect(candidate.x - 1, candidate.y - 1, rect.width + 2, rect.height + 2);
                    for (int j = 0; j < i; j++)
                        if (!_orderedPlates[j].Boss && _orderedPlates[j].Plate.Overlaps(margin)) return;
                    foreach (var b in _living)
                        if (b != a && candidate.Overlaps(new Rect(b.Bounds.position * scale, b.Bounds.size * scale)))
                            cost += 55;
                    if (cost < best) { best = cost; rect = candidate; }
                }

                // Si toute la rangée est occupée, utiliser la marge basse sans dépasser la tête de plus de 1 px.
                if (best == float.MaxValue)
                {
                    for (int dx = 0; dx <= 30 && dx <= Mathf.Abs(bias) + best; dx += 3)
                    for (int side = -1; side <= 1; side += 2)
                    for (int dy = 1; dy <= 4; dy++)
                        TryPosition(dx * side, dy);
                }
                if (best == float.MaxValue) rect.position = new Vector2(left, top);
                a.Plate = rect;
                SetPosition(a.Gauge, rect.x, rect.y);
                if (a.Root.ClassListContains("castSource") || a.Root.ClassListContains("castTarget"))
                    a.Gauge.BringToFront();
            }
            _platesLayer.MarkDirtyRepaint();
            _plateHint.style.display = preview == null ? DisplayStyle.None : DisplayStyle.Flex;
            _forecast.style.visibility = preview == null ? Visibility.Visible : Visibility.Hidden;
            if (preview == null) return;
            preview.Gauge.BringToFront();
            _plateHint.BringToFront();
            var p = preview.Piece;
            _plateHint.text = $"{p.Unit.Name} · {PlateHealth(p)}" + (p.Unit.MaxMana > 0 ? $" · {p.Mana}/{p.Unit.MaxMana} mana" : "");
            float width = Mathf.Min(pageWidth - 4, _plateHint.MeasureTextSize(_plateHint.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x + 18);
            _plateHint.style.width = width;
            var anchor = preview.Boss ? new Vector2(pageWidth / 2, _mobile ? 126 : 164) :
                origin + new Vector2(preview.Plate.center.x, preview.Plate.y);
            float x = Mathf.Clamp(anchor.x - width / 2, 2, pageWidth - width - 2);
            if (anchor.y - 26 < controls.yMax && x < controls.xMax) x = Mathf.Min(pageWidth - width - 2, controls.xMax + 2);
            SetPosition(_plateHint, x, anchor.y - 26);
        }
    }
}
