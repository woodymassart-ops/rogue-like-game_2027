using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    // Fusion visible (atelier 2026-12-12 §1.4) : pastilles et cadre doré à l'étal, copies illuminées au survol,
    // animation de fusion passable d'un clic, puis fenêtre de choix d'Éveil. L'interface lit le moteur et envoie
    // ChooseAwakening ; aucune règle n'est recalculée ici.
    public sealed partial class PrototypeGameController
    {
        private readonly List<(RunUnit unit, VisualElement cell)> _unitCells = new List<(RunUnit, VisualElement)>();
        private readonly List<Vector2> _fusionSources = new List<Vector2>();
        private VisualElement[] _offerCards = new VisualElement[0];
        private VisualElement _fusionOverlay;
        private bool _holdFusionShot;

        /// <summary>Icône dessinée : unit unités d'interface par pixel du motif (×2 en 720p, ×3 en 1080p).</summary>
        private static Image Glyph(VisualElement parent, string name, int unit = 2, string classes = "glyph")
        {
            var size = PrototypeGlyphs.Size(name);
            var image = Add(parent, new Image { image = PrototypeGlyphs.Get(name), pickingMode = PickingMode.Ignore,
                scaleMode = ScaleMode.StretchToFill }, classes);
            image.style.width = size.x * unit;
            image.style.height = size.y * unit;
            return image;
        }

        private static VisualElement StarRow(VisualElement parent, int stars, int unit = 2, string classes = "starRow")
        {
            var row = Box(parent, "row " + classes);
            row.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < stars; i++) Glyph(row, PrototypeGlyphs.Star, unit);
            return row;
        }

        // Étoiles et Éveil d’une unité posée (plateau ou banc) ; le socle est posé par la case.
        private void Rank(VisualElement cell, RunUnit unit)
        {
            var mark = Box(cell, "unitMarks");
            mark.pickingMode = PickingMode.Ignore;
            if (unit.Stars > 1) StarRow(mark, unit.Stars, 2);
            if (_session.Run.Engine.ChosenAwakening(unit) != null) Glyph(mark, PrototypeGlyphs.Awakening, 2, "glyph awake");
            if (unit.PendingAwakening) mark.AddToClassList("pending");
        }

        private static string SocleClass(int stars) => "socle s" + Mathf.Clamp(stars, 1, 3);

        // La réserve exclut déjà toutes les offres, y compris les cartes verrouillées.
        private bool Assisted(string id) => _session.Run.Engine.PairFusion(State, id);

        private int AllyCopies(string id) => State.Players.Length == 2
            ? State.Players[1 - Me].Units.Count(x => !x.Hero && x.Id == id && x.Stars < 3) : 0;

        private int Remaining(string id) => State.Reserve.FirstOrDefault(x => x.Id == id)?.Remaining ?? 0;

        private string FusionDetail(string id)
        {
            int need = Assisted(id) ? 2 : 3;
            string pair = Assisted(id) ? " · " + T("ui.shop.pair") : "";
            string ally = AllyCopies(id) > 0 ? " · " + T("ui.shop.relay", AllyCopies(id)) : "";
            return $"1★ {RunEngine.OwnedCopies(Player, id)}/{need} · 2★ {RunEngine.OwnedCopies(Player, id, 2)}/{(State.PairStars ? 2 : need)}" +
                " · " + T("ui.shop.reserve", Remaining(id)) + pair + ally;
        }

        // La carte ne montre qu’une conséquence. Le détail reste exhaustif, y compris à crédit.
        private (int stars, string marker, string icon, string detail) OfferEffects(string id, UnitDefinition unit, int cost)
        {
            var effects = new List<string>();
            bool assisted = Assisted(id);
            int stars = RunEngine.FusionStarsOnBuy(Player, id, assisted, State.PairStars);
            int copies = RunEngine.OwnedCopies(Player, id);
            int doubles = RunEngine.OwnedCopies(Player, id, 2);
            string marker = null, icon = null;
            if (stars > 0)
            {
                marker = T(_mobile ? "ui.shop.fusionShort" : "ui.shop.fusion", stars);
                effects.Add(T("ui.shop.fusion", stars));
            }
            else if (copies > 0) marker = $"{copies}/{(assisted ? 2 : 3)}";
            else if (doubles > 0) marker = $"2★ {doubles}/{(assisted || State.PairStars ? 2 : 3)}";
            if (OnCredit(cost))
            {
                effects.Add(T("ui.shop.credit"));
                marker ??= T("ui.shop.credit");
            }
            foreach (var (family, threshold) in DeploymentBonuses(unit))
            {
                effects.Add(T("ui.shop.deploy", FamilyName(family), threshold));
                if (marker != null) continue;
                marker = T("ui.shop.tier", threshold);
                icon = FamilyIcon(family);
            }
            if (marker == null && AllyCopies(id) > 0) marker = T(_mobile ? "ui.shop.partner" : "ui.shop.ally");
            return (stars, marker, icon, string.Join(" · ", effects));
        }

        private void OfferFusion(VisualElement card, string id, int stars, string marker, string icon)
        {
            if (marker != null)
            {
                var footer = Box(card, "row offerEffect");
                footer.pickingMode = PickingMode.Ignore;
                if (icon != null) Icon(footer, icon);
                var counter = Text(footer, marker, "fusionCount center");
                counter.pickingMode = PickingMode.Ignore;
                counter.EnableInClassList("assisted", stars > 0);
            }
            if (stars > 0)
            {
                card.AddToClassList("fusion");
                if (!_reduced)
                    ScheduleGuarded(card, () => card.EnableInClassList("glow", Mathf.Repeat(Time.unscaledTime, 1) < .5f)).Every(100);
            }
            void Light(bool on)
            {
                foreach (var (unit, cell) in _unitCells)
                    if (!unit.Hero && unit.Id == id) cell.EnableInClassList("kin", on);
            }
            card.RegisterCallback<PointerEnterEvent>(_ => Light(true));
            card.RegisterCallback<PointerLeaveEvent>(_ => Light(false));
            card.RegisterCallback<FocusInEvent>(_ => Light(true));
            card.RegisterCallback<FocusOutEvent>(_ => Light(false));
        }

        // Avant l'achat : points de départ des étoiles qui volent vers le survivant (copies et carte).
        private void FlyPurchase(Vector2 source, int id)
        {
            if (_reduced || _shooting) return;
            var target = _unitCells.Find(x => x.unit.InstanceId == id).cell;
            if (target == null) return;
            var page = _session.Page;
            var star = Glyph(page, PrototypeGlyphs.Star, 3, "glyph flyer");
            AnimateUi(star, .34f, t =>
            {
                if (t >= 1) { star.RemoveFromHierarchy(); return; }
                if (target.panel == null || !(target.worldBound.width > 0)) { star.style.opacity = 0; return; }
                var point = page.WorldToLocal(Vector2.Lerp(source, target.worldBound.center, t * (2 - t)));
                SetPosition(star, point.x - 10, point.y - 10 - 42 * Mathf.Sin(Mathf.PI * t));
                star.style.opacity = Mathf.Clamp01((1 - t) * 5);
            });
        }

        private void NoteFusionSources(Command command)
        {
            _fusionSources.Clear();
            if (command.Kind != CommandKind.BuyUnit || RunEngine.FusionStarsOnBuy(Player, command.ExpectedUnitId, Assisted(command.ExpectedUnitId), State.PairStars) == 0) return;
            foreach (var (unit, cell) in _unitCells)
                if (!unit.Hero && unit.Id == command.ExpectedUnitId && unit.Stars == 1) _fusionSources.Add(cell.worldBound.center);
            if (command.Slot >= 0 && command.Slot < _offerCards.Length && _offerCards[command.Slot] != null)
                _fusionSources.Add(_offerCards[command.Slot].worldBound.center);
        }

        /// <summary>Animation courte (moins d'une seconde), passable d'un clic, puis choix d'Éveil si besoin.</summary>
        private void PlayFusion(Fusion fusion)
        {
            var unit = Player.Units.Find(x => x.InstanceId == fusion.InstanceId);
            if (unit == null) return;
            CloseFusion();
            var overlay = _fusionOverlay = Box(_session.Page.parent, "fusionVeil");
            var banner = Box(overlay, "row fusionBanner");
            Text(banner, T(fusion.Stars >= 3 ? "ui.fusion.transcends" : "ui.fusion.awakens", DataFor(unit.Id).DisplayName), "title");
            StarRow(banner, fusion.Stars, 3);
            var target = _unitCells.Find(x => x.unit.InstanceId == unit.InstanceId).cell;
            // Lu à chaque trame : la case du survivant vient d'être recréée et n'a pas encore de mise en page.
            Vector2 Goal() => target != null && target.worldBound.width > 0 ? target.worldBound.center : _session.Page.worldBound.center;
            var flyers = new List<(VisualElement star, Vector2 from)>();
            if (!_reduced)
                foreach (var source in _fusionSources)
                    flyers.Add((Glyph(overlay, PrototypeGlyphs.Star, 3, "glyph flyer"), source));
            var burst = new List<(VisualElement star, float angle)>();
            if (!_reduced)
            {
                int count = fusion.Stars >= 3 ? 12 : 8;
                for (int i = 0; i < count; i++)
                    burst.Add((Glyph(overlay, PrototypeGlyphs.Star, 2, "glyph flyer"), i * 2 * Mathf.PI / count));
            }
            target?.AddToClassList("fused");
            float start = Time.unscaledTime, length = _reduced ? .5f : .9f;
            void Finish()
            {
                if (_fusionOverlay != overlay) return;
                CloseFusion();
                target?.RemoveFromClassList("fused");
                OpenPendingAwakening();
            }
            var guard = new LayoutGuard();
            void Tick()
            {
                if (!guard.Allow(overlay)) return;
                float t = _holdFusionShot ? .59f : (Time.unscaledTime - start) / length;
                if (t >= 1) { Finish(); return; }
                var local = overlay.WorldToLocal(Goal());
                float fly = Mathf.Clamp01(t / .45f);
                foreach (var (star, from) in flyers)
                {
                    var a = overlay.WorldToLocal(from);
                    var p = Vector2.Lerp(a, local, fly * fly * (3 - 2 * fly));
                    SetPosition(star, Mathf.Round(p.x - 13), Mathf.Round(p.y - 13 - 40 * Mathf.Sin(fly * Mathf.PI)));
                    star.style.opacity = fly < 1 ? 1 : 0;
                }
                float pop = Mathf.Clamp01((t - .45f) / .4f);
                foreach (var (star, angle) in burst)
                {
                    float radius = (fusion.Stars >= 3 ? 94 : 70) * pop * (2 - pop);
                    SetPosition(star, Mathf.Round(local.x - 9 + radius * Mathf.Cos(angle)), Mathf.Round(local.y - 9 + radius * Mathf.Sin(angle)));
                    star.style.opacity = pop <= 0 ? 0 : 1 - pop;
                }
                banner.style.opacity = _reduced ? 1 : Mathf.Clamp01(t * 4);
                if (!_reduced)
                    banner.style.translate = new Translate(0, -8 * Mathf.Sin(pop * Mathf.PI), 0);
            }
            Tick();
            overlay.schedule.Execute(Tick).Every(16);
            overlay.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); Finish(); });
        }

        private void CloseFusion()
        {
            _holdFusionShot = false;
            _fusionOverlay?.RemoveFromHierarchy();
            _fusionOverlay = null;
        }

        private void OpenPendingAwakening()
        {
            var pending = RunEngine.PendingAwakenings(Player);
            if (pending.Count > 0) ShowAwakening(pending[0]);
        }

        private VisualElement _awakeningOverlay;

        /// <summary>Fenêtre à deux grandes cartes ; « Plus tard » la ferme et Prêt reste bloqué.</summary>
        private void ShowAwakening(RunUnit unit)
        {
            CloseAwakening();
            var options = _session.Run.Engine.AwakeningOptions(unit.Id);
            if (unit.Stars != 3 || options.Count < 2) return;
            HideTip();
            var overlay = _awakeningOverlay = Box(_session.Page.parent, "veil awakeningVeil");
            _session.Page.SetEnabled(false);
            var modal = KitWindow(overlay, "awakening");
            var heading = Box(modal, "row awakeningTitle");
            Text(heading, T("ui.awakening.title", DataFor(unit.Id).DisplayName), "title");
            StarRow(heading, unit.Stars, 3);
            Text(modal, T("ui.awakening.hint"), "muted wrap center");
            var row = Box(modal, "row awakeningCards");
            for (int i = 0; i < 2; i++)
            {
                int slot = i;
                var option = options[i];
                var card = Add(row, new Button(() =>
                {
                    CloseAwakening();
                    Send(Command.ChooseAwakening(Me, State.Round, unit.InstanceId, slot));
                }), "action awakeningCard");
                card.name = "awakeningChoice" + slot;
                if (unit.Awakening == i + 1) card.AddToClassList("selected");
                var art = Box(card, "awakeningArt");
                Glyph(art, PrototypeGlyphs.Awakening, 6);
                Text(card, option.Name, "gold name");
                Text(card, T(SlotKey(option.Slot)), "muted slot");
                Text(card, option.Description, "detail wrap");
                Text(card, PrototypeAwakenings.Flavor(option.Id), "muted detail wrap");
            }
            var later = Click(modal, T("ui.awakening.later"), CloseAwakening, "choice later");
            modal.schedule.Execute(() => row.Q<Button>()?.Focus());
            overlay.RegisterCallback<NavigationCancelEvent>(_ => later.Focus());
        }

        private void CloseAwakening()
        {
            if (_awakeningOverlay == null) return;
            _awakeningOverlay.RemoveFromHierarchy();
            _awakeningOverlay = null;
            _session.Page.SetEnabled(true);
        }

        private static string SlotKey(SkillSlot slot) => slot switch
        {
            SkillSlot.Offensive => "ui.awakening.slot.offensive",
            SkillSlot.Defensive => "ui.awakening.slot.defensive",
            _ => "ui.awakening.slot.ultimate"
        };
    }
}
