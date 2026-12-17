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
    // Indicateurs de place et de rôle (atelier 2026-12-12 §2.4 et §2.5) : compteurs, cadenas, teinte des cases
    // pendant le glissement, alerte de rang, ligne de mire (Targeting.FirstTarget) et rappel sur Prêt.
    public sealed partial class PrototypeGameController
    {
        private sealed class AllyTile
        {
            public VisualElement Cell;
            public BoardRow Row;
            public int Column;
            public RunUnit Unit;
        }

        private readonly List<AllyTile> _allyTiles = new List<AllyTile>();
        private readonly Dictionary<(BoardRow, int), VisualElement> _enemyTiles = new Dictionary<(BoardRow, int), VisualElement>();
        private readonly List<VisualElement> _roleMarks = new List<VisualElement>();
        private List<UnitPlacement> _wave = new List<UnitPlacement>();
        private VisualElement _aim;
        private Vector2 _aimFrom, _aimTo;
        private bool _aiming;
        private (PlayerState player, int round, string warning) _readyConfirmation;

        private int MaxCapacity => RunEngine.RecruitCapacity(State.Players.Length, _session.Run.Engine.MaxRank) + Player.ExpeditionRelics.Count(RunEngine.Banner);
        private int Capacity => RunEngine.RecruitCapacity(State.Players.Length, Player);
        private int FreePlaces => Mathf.Max(0, Capacity - Deployed);
        private static int Penalty => CombatSettings.Default.OffRowAttackPenalty;
        private BoardRow Preferred(RunUnit unit) =>
            _session.Run?.Engine.PreparedDefinition(State, unit, Me).PreferredRow ?? DataFor(unit.Id).RecommendedRow;
        private static string RowName(BoardRow row) => T(row == BoardRow.Front ? "ui.board.front" : "ui.board.back");

        /// <summary>Ligne de mire : couche transparente au-dessus du plateau, dessinée au Painter2D.</summary>
        private void PrepareAim(VisualElement board, RunEnemy[] wave)
        {
            _wave = wave.Select(e => e.Placement).ToList();
            _aiming = false;
            _aim = Box(board, "aim");
            _aim.pickingMode = PickingMode.Ignore;
            _aim.generateVisualContent += context =>
            {
                if (!_aiming) return;
                var paint = context.painter2D;
                Vector2 a = _aim.WorldToLocal(_aimFrom), b = _aim.WorldToLocal(_aimTo);
                Vector2 direction = (b - a).normalized, side = new Vector2(-direction.y, direction.x);
                Vector2 tip = b - direction * 6;
                paint.lineWidth = 6;
                paint.strokeColor = new Color32(17, 12, 38, 230);
                paint.BeginPath();
                paint.MoveTo(a);
                paint.LineTo(tip - direction * 10);
                paint.Stroke();
                paint.lineWidth = 3;
                paint.strokeColor = new Color32(255, 218, 131, 255);
                paint.BeginPath();
                paint.MoveTo(a);
                paint.LineTo(tip - direction * 10);
                paint.Stroke();
                paint.fillColor = new Color32(255, 218, 131, 255);
                paint.BeginPath();
                paint.MoveTo(tip);
                paint.LineTo(tip - direction * 16 + side * 9);
                paint.LineTo(tip - direction * 16 - side * 9);
                paint.ClosePath();
                paint.Fill();
            };
        }

        /// <summary>Flèche de la case (row, column) vers la première cible de l'unité ; rien si aucune cible.</summary>
        private void Aim(RunUnit unit, VisualElement from, BoardRow row, int column)
        {
            if (_aim == null) return;
            UnitPlacement target = null;
            if (unit != null && _wave.Count > 0)
                target = Targeting.FirstTarget(new UnitPlacement(_session.Run.Engine.PreparedDefinition(State, unit, Me), CombatSide.Player, row, column), _wave);
            _aiming = target != null && _enemyTiles.TryGetValue((target.Row, target.Column), out var cell) && from != null;
            if (_aiming)
            {
                _aimFrom = from.worldBound.center;
                _aimTo = _enemyTiles[(target.Row, target.Column)].worldBound.center;
            }
            _aim.MarkDirtyRepaint();
        }

        private void StopAim()
        {
            if (_aim == null || !_aiming) return;
            _aiming = false;
            _aim.MarkDirtyRepaint();
        }

        // Pendant le glissement : coche verte sur le rang conseillé, croix rouge sur l'autre (cases libres).
        private void BeginRoleHints(RunUnit unit)
        {
            EndRoleHints();
            if (!unit.Hero)
            {
                _saleTarget.text = $"Vendre +{_session.Run.Sale(unit)}";
                _saleTarget.style.display = DisplayStyle.Flex;
            }
            ShowDestinations(unit);
            var preferred = Preferred(unit);
            foreach (var tile in _allyTiles)
            {
                if (tile.Unit != null || !tile.Cell.ClassListContains("dropValid")) continue;
                bool good = tile.Row == preferred;
                tile.Cell.AddToClassList(good ? "good" : "bad");
                var mark = Box(tile.Cell, "roleMark");
                mark.pickingMode = PickingMode.Ignore;
                Glyph(mark, good ? PrototypeGlyphs.Check : PrototypeGlyphs.Cross, 3);
                _roleMarks.Add(mark);
            }
        }

        private void ShowDestinations(RunUnit unit)
        {
            foreach (var tile in _allyTiles)
            {
                bool moving = unit != null && _session.Run.OwnsSlot(tile.Column);
                tile.Cell.EnableInClassList("moving", moving);
                tile.Cell.EnableInClassList("dropValid", moving && tile.Unit != unit &&
                    (!unit.OnBench || (tile.Unit != null ? !tile.Unit.Hero : Deployed < Capacity)));
            }
        }

        private void EndRoleHints()
        {
            _saleTarget.style.display = DisplayStyle.None;
            foreach (var mark in _roleMarks) mark.RemoveFromHierarchy();
            _roleMarks.Clear();
            ShowDestinations(_session.Selected);
            foreach (var tile in _allyTiles) { tile.Cell.RemoveFromClassList("good"); tile.Cell.RemoveFromClassList("bad"); }
            StopAim();
        }

        /// <summary>Ligne du glissement : « Arrière : −2 attaque » hors du rang conseillé, sinon le rang conseillé.</summary>
        private string RoleLine(RunUnit unit, VisualElement target)
        {
            var tile = _allyTiles.Find(x => x.Cell == target);
            var preferred = Preferred(unit);
            if (tile == null) return T("ui.role.preferred", RowName(preferred));
            return tile.Row == preferred ? T("ui.role.good", RowName(tile.Row)) : T("ui.role.penalty", RowName(tile.Row), Penalty);
        }

        private void UpdateRoleHints(RunUnit unit, VisualElement target, Label line)
        {
            if (line != null) line.text = RoleLine(unit, target);
            var tile = _allyTiles.Find(x => x.Cell == target);
            if (tile != null) Aim(unit, tile.Cell, tile.Row, tile.Column);
            else StopAim();
        }

        // Cadenas sur une case vide quand la limite d'équipe est atteinte, avec le rang suivant en info-bulle.
        private void Locked(VisualElement cell)
        {
            cell.AddToClassList("locked");
            var mark = Box(cell, "lockMark");
            mark.pickingMode = PickingMode.Ignore;
            Glyph(mark, PrototypeGlyphs.Lock, 3);
            Tooltip(cell, true, false, () => Text(_tip, LockText(), "detail wrap"));
        }

        private int RankGain => Preparation.ExtraPlaces(State.Players.Length, Player.Rank);

        private string LockText() => Player.Rank >= _session.Run.Engine.MaxRank
            ? T("ui.lock.max", Player.Rank)
            : T("ui.shop.rank", Player.Rank, Player.Rank + 1,
                T(Player.UpgradeCost == 1 ? "ui.shop.light" : "ui.hud.lueurs", Player.UpgradeCost), Capacity, Capacity + RankGain);

        private void Misplaced(VisualElement cell, RunUnit unit)
        {
            if (unit.OnBench || unit.Row == Preferred(unit)) return;
            var mark = Box(cell, "alertMark");
            mark.pickingMode = PickingMode.Ignore;
            Glyph(mark, PrototypeGlyphs.Alert, 2);
        }

        // « Recrues n/max » avec pastilles (cadenassées pour les rangs suivants) et « Banc n/6 ».
        private void TeamLine(VisualElement parent)
        {
            var line = Box(parent, "row team");
            Text(line, T("ui.team.recruits"), "muted teamLabel");
            line.Add(HudControls.Number($"{Deployed}/{Capacity}", "hudBody"));
            var pips = Box(line, "row teamDots");
            for (int i = 0; i < MaxCapacity; i++)
                Box(pips, i < Deployed ? "dot on" : i < Capacity ? "dot" : "dot closed");
            Tooltip(line, true, false, () =>
            {
                Text(_tip, T("ui.team.hero"), "detail wrap");
                Text(_tip, LockText(), "detail wrap");
                if (State.Round >= 8) Text(_tip, T("ui.shop.common"), "detail wrap");
            });
        }

        private string ReadyWarning() => Preparation.ReadyWarning(FreePlaces, Bench, RelicUnworn);

        private void ShowReadyWarning(string warning)
        {
            _notice.text = warning;
            _notice.AddToClassList("warning");
            _notice.EnableInClassList("duoWarning", State.Players.Length == 2);
            _guide.Q<Label>(className: "readyCaption").text = T(_mobile ? "ui.ready.force" : "ui.ready.anyway");
        }

        private void PressReady()
        {
            if (_session.Run.Remote && State.Rival != null && !State.Rival.DoorAgreed)
            {
                OpenMap();
                return;
            }
            string warning = _session.Run.Engine.HasCombat(State) ? ReadyWarning() : "";
            if (warning.Length > 0 && _readyConfirmation != (Player, State.Round, warning))
            {
                _readyConfirmation = (Player, State.Round, warning);
                _audio.Play(Sound.ShopDenied);
                ShowReadyWarning(warning);
                return;
            }
            _readyConfirmation = default;
            Send(Command.Ready(Me, State.Round));
        }
    }
}
