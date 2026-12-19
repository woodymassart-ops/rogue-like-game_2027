using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private sealed class UnitBubbleEntry
        {
            public VisualElement Source;
            public UnitDefinition Unit;
            public int ActorId;
            public bool IsEnemy;
            public RunEnemy Enemy;
            public RunUnit Bearer;
            public Action OpenFullDetails;
            public Action OnInspect;
        }

        private readonly List<UnitBubbleEntry> _unitBubbles = new List<UnitBubbleEntry>();
        private VisualElement _unitBubble;
        private UnitBubbleEntry _activeBubble;
        private bool _tipPinned;
        private (int hp, int max, int shield, int mana, int rev, string status) _bubbleSnapshot;
        private TerrainKind _bubbleTerrain;

        private TerrainKind CombatTerrain(HexCoord hex)
        {
            for (int i = 0; i < _terrain.Count; i++)
                if (_terrain[i].Hex is HexCoord cell && cell.Distance(hex) == 0) return _terrain[i].Kind;
            return TerrainKind.None;
        }

        private bool UnitBubbleOpen => _activeBubble != null && _unitBubble != null &&
            _unitBubble.style.display != DisplayStyle.None;

        private void SetupUnitBubble(VisualElement root)
        {
            _unitBubble = Box(root, "unitBubble");
            _unitBubble.style.display = DisplayStyle.None;
            OnSizeChanged(_unitBubble, PositionUnitBubble);
        }

        private void RegisterUnitBubble(VisualElement source, UnitDefinition unit, CombatReplay.Piece piece,
            RunEnemy enemy, Action openFullDetails, Action onInspect, RunUnit bearer)
        {
            if (source == null || unit == null) return;
            int actorId = piece?.Id ?? -1;
            bool isEnemy = piece != null
                ? piece.Side == CombatSide.Enemy
                : enemy.Placement != null || source.ClassListContains("foe");
            _unitBubbles.RemoveAll(e => e.Source == source || (actorId >= 0 && e.ActorId == actorId));
            var entry = new UnitBubbleEntry
            {
                Source = source,
                Unit = unit,
                ActorId = actorId,
                IsEnemy = isEnemy,
                Enemy = enemy,
                Bearer = bearer,
                OpenFullDetails = openFullDetails,
                OnInspect = onInspect
            };
            _unitBubbles.Add(entry);
            if (_activeBubble != null && actorId >= 0 && _activeBubble.ActorId == actorId)
                _activeBubble = entry;
        }

        private void PruneUnitBubbles()
        {
            _unitBubbles.RemoveAll(e => e.Source == null || (e.ActorId < 0 && e.Source.panel == null));
        }

        private void HideUnitBubble()
        {
            _activeBubble = null;
            if (_unitBubble != null) _unitBubble.style.display = DisplayStyle.None;
        }

        // Le contenu animé est renouvelé à chaque impact. Écouter la case stable.
        private void BindInspection(VisualElement source, Action inspect, Action tap = null)
        {
            source.focusable = true;
            IVisualElementScheduledItem hold = null;
            Vector2 start = default;
            void Cancel() { hold?.Pause(); hold = null; }
            source.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.I || _held != null) return;
                inspect();
                if (UnitBubbleOpen) _unitBubble.Q<Button>(className: "unitBubbleDetails")?.Focus();
                else if (_tipPinned) _tip.Q<Button>(className: "unitClose")?.Focus();
                e.StopPropagation();
            });
            source.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!e.isPrimary || _held != null) return;
                Cancel();
                if (e.button == 1) { inspect(); e.StopPropagation(); return; }
                if (e.button != 0 || e.pointerType != UnityEngine.UIElements.PointerType.touch) return;
                start = e.position;
                hold = source.schedule.Execute(() =>
                {
                    if (_held != null || source.panel == null) return;
                    hold = null;
                    inspect();
                    if (UnitBubbleOpen || _tipPinned) _longPress = source;
                }).StartingIn(450);
            }, TrickleDown.TrickleDown);
            source.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (((Vector2)e.position - start).sqrMagnitude >= 64) Cancel();
            }, TrickleDown.TrickleDown);
            source.RegisterCallback<PointerUpEvent>(e =>
            {
                if (hold != null && e.isPrimary && ((Vector2)e.position - start).sqrMagnitude < 64) tap?.Invoke();
                Cancel();
            }, TrickleDown.TrickleDown);
            source.RegisterCallback<PointerCancelEvent>(_ => Cancel());
            source.RegisterCallback<PointerLeaveEvent>(_ => Cancel());
            source.RegisterCallback<DetachFromPanelEvent>(_ => Cancel());
        }

        private bool CanOpenUnitBubble() =>
            _held == null && _session.Page != null && _session.Page.enabledInHierarchy &&
            _relicOverlay == null && _mapOverlay == null && _fusionOverlay == null && _awakeningOverlay == null;

        private bool HandleUnitRightClick(Vector2 position)
        {
            if (!CanOpenUnitBubble())
            {
                HideUnitBubble();
                return false;
            }
            if (_replay != null)
                foreach (var actor in _living)
                    if (actor.Gauge.worldBound.Contains(position)) return OpenUnitBubbleForActor(actor.Piece.Id);
            PruneUnitBubbles();
            for (int i = _unitBubbles.Count - 1; i >= 0; i--)
            {
                var entry = _unitBubbles[i];
                var anchor = ResolveBubbleAnchor(entry);
                if (anchor == null || anchor.panel == null) continue;
                if (!HitUnitBubbleEntry(entry, anchor, position)) continue;
                OpenUnitBubble(entry);
                return true;
            }
            HideUnitBubble();
            return false;
        }

        private VisualElement ResolveBubbleAnchor(UnitBubbleEntry entry)
        {
            if (entry == null) return null;
            if (entry.ActorId >= 0)
            {
                if (_replay == null) return null;
                var piece = _replay.Pieces.FirstOrDefault(p => p.Id == entry.ActorId);
                if (piece == null || piece.Dead) return null;
                return _bodies.TryGetValue(entry.ActorId, out var body) && body?.panel != null ? body : null;
            }
            return entry.Source?.panel != null ? entry.Source : null;
        }

        private bool HitUnitBubbleEntry(UnitBubbleEntry entry, VisualElement anchor, Vector2 worldPoint)
        {
            var slot = anchor as RuneSlot ?? anchor.parent as RuneSlot;
            if (slot != null)
            {
                if (entry.ActorId >= 0) return slot.ContainsPoint(slot.WorldToLocal(worldPoint));
                if (slot.ContainsPoint(slot.WorldToLocal(worldPoint))) return true;
                var idle = Frames(entry.Unit.Id)[0];
                float scale = BodyScale(entry.Unit.Id) * BoardScale / _pixels;
                float height = idle != null ? (Head(idle.texture) - Feet(idle.texture)) * scale : 64f * Logical;
                float width = idle != null ? Mathf.Clamp(idle.texture.width * scale * .72f, 44f, 112f) : 64f;
                Vector2 topLeft = anchor.LocalToWorld(new Vector2(slot.LocalFeet.x - width * .5f, slot.LocalFeet.y - height));
                Vector2 bottomRight = anchor.LocalToWorld(new Vector2(slot.LocalFeet.x + width * .5f, slot.LocalFeet.y + 12f));
                var body = Rect.MinMaxRect(Mathf.Min(topLeft.x, bottomRight.x), Mathf.Min(topLeft.y, bottomRight.y),
                    Mathf.Max(topLeft.x, bottomRight.x), Mathf.Max(topLeft.y, bottomRight.y));
                return body.Contains(worldPoint);
            }
            return anchor.worldBound.Contains(worldPoint);
        }

        private bool OpenUnitBubbleFor(VisualElement source)
        {
            PruneUnitBubbles();
            var entry = _unitBubbles.FindLast(e => e.Source == source || (e.ActorId >= 0 && ResolveBubbleAnchor(e)?.parent == source));
            if (entry == null) return false;
            OpenUnitBubble(entry);
            return true;
        }

        private bool OpenUnitBubbleForActor(int actorId)
        {
            PruneUnitBubbles();
            var entry = _unitBubbles.FindLast(e => e.ActorId == actorId);
            if (entry == null) return false;
            OpenUnitBubble(entry);
            return true;
        }

        private void OpenUnitBubble(UnitBubbleEntry entry)
        {
            if (entry == null || _unitBubble == null) return;
            entry.OnInspect?.Invoke();
            HideTip(keepBubble: true);
            _activeBubble = entry;
            RebuildUnitBubbleContent();
            _unitBubble.style.display = DisplayStyle.Flex;
            _unitBubble.BringToFront();
            PositionUnitBubble(_unitBubble.layout.size);
        }

        private string OneSentenceAbility(UnitDefinition unit, SkillDefinition skill)
        {
            if (skill == null) return "";
            string body = PresentationMath.FirstSentence(SkillText(unit, skill));
            if (string.IsNullOrEmpty(body))
                return string.IsNullOrEmpty(skill.Name) ? "" : skill.Name;
            return string.IsNullOrEmpty(skill.Name) ? body : $"{skill.Name} · {body}";
        }

        private void RebuildUnitBubbleContent()
        {
            if (_activeBubble == null || _unitBubble == null) return;
            var unit = _activeBubble.Unit;
            var piece = _activeBubble.ActorId >= 0 && _replay != null
                ? _replay.Pieces.FirstOrDefault(p => p.Id == _activeBubble.ActorId) : null;
            string status = piece != null && _replay != null ? piece.DetailStatus(_replay.Time) : "";
            _bubbleSnapshot = piece != null
                ? (piece.Health, piece.Maximum, piece.Shield, piece.Mana, piece.Revision, status)
                : (unit.MaxHealth, unit.MaxHealth, 0, 0, -1, "");

            _unitBubble.Clear();
            _unitBubble.EnableInClassList("foe", _activeBubble.IsEnemy);

            // En-tête : nom (+ étoiles) à gauche, PV / ATQ à droite.
            var head = Box(_unitBubble, "row unitBubbleHead");
            var titleRow = Box(head, "row grow");
            if (unit.Element != Element.None) Icon(titleRow, unit.Element.ToString());
            string displayName = _activeBubble.Enemy.Ghost
                ? T("revenant.name", unit.Name) : unit.Name;
            Text(titleRow, displayName, "unitBubbleName");
            if (unit.Stars > 1) StarRow(titleRow, unit.Stars, 1, "tipStars");

            var stats = Box(head, "row unitBubbleStats");
            Icon(stats, "Heart");
            string hpText = piece != null
                ? (piece.Shield > 0 ? $"{piece.Health}/{piece.Maximum}+{piece.Shield}" : $"{piece.Health}/{piece.Maximum}")
                : unit.MaxHealth.ToString();
            Text(stats, hpText, "unitBubbleStat");
            Icon(stats, "Sword");
            Text(stats, unit.Attack.ToString(), "unitBubbleStat");
            Text(_unitBubble, $"Portée · {unit.Range} hexagone{(unit.Range == 1 ? "" : "s")}", "unitBubbleStat");

            if (_database != null && _replay == null && !_activeBubble.IsEnemy)
                RecruitAffinities(_unitBubble, unit, _activeBubble.Bearer);

            // Capacité en une phrase.
            var skill = piece?.CurrentUltimate ?? unit.Ultimate ?? unit.Periodic ?? unit.Defensive ?? unit.OnDeath ?? unit.Offensive;
            string ability = OneSentenceAbility(unit, skill);
            if (!string.IsNullOrEmpty(ability)) Text(_unitBubble, ability, "unitBubbleSkill");

            // Effets actifs avec les nouvelles icônes (et case de terrain occupée le cas échéant).
            VisualElement effectsRow = null;
            VisualElement EnsureEffectsRow() => effectsRow ?? (effectsRow = Box(_unitBubble, "row unitBubbleEffects"));
            if (piece != null)
            {
                for (var kind = EffectKind.Poison; kind <= EffectKind.FrostWard; kind++)
                {
                    int count = piece.Counters[(int)kind];
                    if (count == 0) continue;
                    var chip = Box(EnsureEffectsRow(), "unitBubbleEffectChip");
                    EffectIconElement(chip, kind, 16);
                    var label = Text(chip, $"{CombatReplay.EffectName(kind)} · {CombatReplay.Counter(kind, count)}", "unitBubbleEffectText");
                    label.style.color = EffectColor(kind);
                }
                if (!string.IsNullOrEmpty(status))
                {
                    var chip = Box(EnsureEffectsRow(), "unitBubbleEffectChip");
                    var label = Text(chip, status, "unitBubbleEffectText");
                    label.style.color = (Color)new Color32(255, 218, 131, 255);
                }
            }
            var anchor = ResolveBubbleAnchor(_activeBubble);
            var slot = anchor as RuneSlot ?? anchor?.parent as RuneSlot;
            _bubbleTerrain = piece != null ? CombatTerrain(piece.Hex) : slot?.Terrain ?? TerrainKind.None;
            if (_bubbleTerrain != TerrainKind.None)
            {
                var (_, color, help) = TerrainStyle(_bubbleTerrain);
                var chip = Box(EnsureEffectsRow(), "unitBubbleEffectChip");
                var art = PrototypeGlyphs.TerrainIcon(_bubbleTerrain);
                if (art != null)
                {
                    var icon = Add(chip, new Image { image = art, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "effectIcon");
                    icon.style.width = icon.style.height = 16;
                    icon.style.flexShrink = 0;
                }
                var label = Text(chip, help.Split('·')[0].Trim(), "unitBubbleEffectText");
                label.style.color = color;
                if (slot?.TerrainReason != null) Text(_unitBubble, slot.TerrainReason, "wrap detail");
            }

            // Accès au panneau complet actuel.
            var footer = Box(_unitBubble, "row unitBubbleFooter");
            Click(footer, "Détails", OpenActiveBubbleDetails, "unitBubbleDetails");
        }

        private void OpenActiveBubbleDetails()
        {
            var entry = _activeBubble;
            HideUnitBubble();
            if (entry?.OpenFullDetails == null) return;
            PinDetails(entry.OpenFullDetails);
            _tip.Q<Button>(className: "unitClose")?.Focus();
        }

        private void PinDetails(Action open)
        {
            HideTip();
            _tipPinned = true;
            _tip = _pinnedPanel;
            open();
            // Le panneau prend sa taille définitive en fin de trame.
            var anchor = _owner;
            anchor.schedule.Execute(() =>
            {
                if (_tipPinned && _owner == anchor) PositionTip(_tip.layout.size);
            });
        }

        private void UpdateUnitBubble()
        {
            if (!UnitBubbleOpen) return;
            if (_activeBubble.ActorId >= 0)
            {
                if (_replay == null) { HideUnitBubble(); return; }
                var piece = _replay.Pieces.FirstOrDefault(p => p.Id == _activeBubble.ActorId);
                if (piece == null || piece.Dead) { HideUnitBubble(); return; }
                var next = (piece.Health, piece.Maximum, piece.Shield, piece.Mana, piece.Revision, piece.DetailStatus(_replay.Time));
                if (!next.Equals(_bubbleSnapshot) || _bubbleTerrain != CombatTerrain(piece.Hex)) RebuildUnitBubbleContent();
            }
            var anchor = ResolveBubbleAnchor(_activeBubble);
            if (anchor == null || anchor.panel == null) { HideUnitBubble(); return; }
            PositionUnitBubble(_unitBubble.layout.size);
        }

        private void PositionUnitBubble(Vector2 size)
        {
            if (!UnitBubbleOpen || size.x <= 0 || size.y <= 0) return;
            var anchor = ResolveBubbleAnchor(_activeBubble);
            if (anchor == null || anchor.panel == null) return;

            float centerX, headTopY, feetBottomY;
            var slot = anchor as RuneSlot ?? anchor.parent as RuneSlot;
            if (slot != null)
            {
                var idle = Frames(_activeBubble.Unit.Id)[0];
                float spriteHeight = idle != null
                    ? (Head(idle.texture) - Feet(idle.texture)) * BodyScale(_activeBubble.Unit.Id) * BoardScale / _pixels
                    : 64f * Logical;
                Vector2 feetWorld = anchor.LocalToWorld(slot.LocalFeet);
                Vector2 headWorld = anchor.LocalToWorld(new Vector2(slot.LocalFeet.x, slot.LocalFeet.y - spriteHeight));
                centerX = headWorld.x;
                headTopY = headWorld.y;
                var overhead = SlotOf(_activeBubble.ActorId)?.Actor?.Gauge;
                if (overhead != null && overhead.worldBound.height > 0)
                    headTopY = Mathf.Min(headTopY, overhead.worldBound.yMin);
                feetBottomY = Mathf.Max(feetWorld.y + 8f, slot.worldBound.yMax);
            }
            else
            {
                Rect rect = anchor.worldBound;
                centerX = rect.center.x;
                headTopY = rect.yMin;
                feetBottomY = rect.yMax;
            }

            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            float safeMinX = safe.xMin / _pixels + 6f;
            float safeMaxX = safe.xMax / _pixels - 6f;
            float safeMinY = (Screen.height - safe.yMax) / _pixels + 6f;
            float safeMaxY = (Screen.height - safe.yMin) / _pixels - 6f;

            var (x, y, below) = PresentationMath.PlaceUnitBubble(
                centerX, headTopY, feetBottomY, size.x, size.y,
                safeMinX, safeMinY, safeMaxX, safeMaxY, 8f);
            _unitBubble.EnableInClassList("below", below);
            SetPosition(_unitBubble, x, y);
        }
    }
}
