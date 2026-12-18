using static RogueLikeGame.UI.UiText;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private CombatReplay _replay;
        private VisualElement _field;
        private VisualElement _speeds;
        private int _speed = 1;
        private Button _onlineSpeed, _onlineSkip;

        private void RefreshPlayback()
        {
            if (_peer == null || _replay == null || _onlineSpeed == null) return;
            _speed = _peer.PlaybackSpeed;
            _onlineSpeed.text = T(_mobile ? "ui.combat.compact_pair" : "ui.combat.speed_pair",
                _peer.MySpeed, _peer.AllySpeed, _speed);
            _onlineSkip.text = T(_peer.WantsSkip ? "ui.combat.wait" :
                _peer.AllyWantsSkip ? "ui.combat.accept" : "ui.combat.ask");
            if (_peer.SkipAgreed) FinishReplay();
        }

        private void BuildPlaybackControls()
        {
            if (_peer?.Partner == true)
            {
                _onlineSpeed = Click(_speeds, "", () =>
                    SetPlaybackSpeed(_peer.MySpeed == 4 ? 1 : _peer.MySpeed * 2), "battleSkip");
                _onlineSpeed.style.width = _mobile ? 128 : 220;
                _onlineSpeed.tooltip = T("ui.combat.pair_hint");
                _onlineSkip = Click(_speeds, "", _peer.ToggleSkip, "battleSkip");
                _onlineSkip.style.width = _mobile ? 178 : 252;
                if (_peer.MySpeed != _options.Speed) _peer.ChooseSpeed(_options.Speed);
                RefreshPlayback();
                return;
            }
            _speed = _options.Speed;
            foreach (int speed in LocalOptions.Speeds)
            {
                var button = Click(_speeds, "", () =>
                {
                    _audio.Play(Sound.UiClick, pitch: speed == 1 ? .94f : speed == 2 ? 1.06f : 1.19f);
                    SetPlaybackSpeed(speed);
                }, "segment", quiet: true);
                button.Add(HudControls.Number(T("ui.combat.speed_button", speed)));
                button.userData = speed;
                button.EnableInClassList("current", speed == _speed);
            }
            Click(_speeds, T("ui.combat.skip"), FinishReplay, "battleSkip");
        }
        private void SetPlaybackSpeed(int speed)
        {
            _options.Speed = speed;
            if (!_shooting)
            {
                PlayerPrefs.SetInt(LocalOptions.Prefix + nameof(LocalOptions.Speed), speed);
                PlayerPrefs.Save();
            }
            if (_peer?.Partner == true)
            {
                _peer.ChooseSpeed(speed);
                return;
            }
            _speed = speed;
            foreach (var segment in _speeds.Query<Button>(className: "segment").ToList())
                segment.EnableInClassList("current", (int)segment.userData == speed);
        }

        private float _remaining;
        private VisualElement _timeline, _actorHud;
        private System.Action _animate;
        private float _age, _elapsed;
        private float _freeze;
        private bool _ultimateStopped;
        private float _portraitTime;
        private float _shakeForce;
        private float _nextFlash;
        private bool _flash;
        private int _nextTurn;
        private bool _expandedTurns;
        private int TurnCount => _mobile ? (_expandedTurns ? 4 : 2) : (_expandedTurns ? 6 : 3);
        private Label _threat;
        private float _threatUntil;
        private string _recentUltimate;

        private int CurrentAct => _session.Run.Engine.Plan[System.Math.Max(1, State.Round)].Act;

        private void BeginReplay(int cursor = 0)
        {
            // Les fenêtres survivent à ClearPage et suspendent UpdateReplay.
            CloseRelic();
            if (_mapOverlay != null) CloseMap();
            _session.Page.SetEnabled(true);
            _session.Selected = null;
            CombatScreen.Show(this, cursor);
        }

        private static class CombatScreen
        {
            public static void Show(PrototypeGameController ui, int cursor)
            {
                ui._audio.Act = ui.CurrentAct;
                var theme = PrototypeAudio.CombatTheme(ui.State.Round, ui._session.Run.Engine.FinalRound);
                ui._audio.Theme(theme);
                ui.Header();
                ui._actorHud = Box(ui._session.Page, "actorHud actorPlate");
                ui._timeline = Box(ui._forecast, "row combatTurns");
                ui._nextTurn = -1;
                ui._recentUltimate = null;
                ui._threat = Text(ui._session.Page, "", "combatThreat center");
                ui._threat.style.position = Position.Absolute;
                ui._threat.style.top = ui._mobile ? 56 : 80;
                ui._threat.style.width = ui._mobile ? 254 : 460;
                ui._threat.style.left = Length.Percent(50);
                ui._threat.style.marginLeft = ui._mobile ? -127 : -230;
                ui._threat.style.height = ui._mobile ? 46 : 36;
                ui._threat.style.fontSize = ui._mobile ? 15 : 18;
                ui._threat.style.whiteSpace = WhiteSpace.Normal;
                ui._threat.style.backgroundColor = (Color)new Color32(44, 21, 37, 248);
                ui._threat.style.color = (Color)new Color32(255, 216, 131, 255);
                ui._threat.pickingMode = PickingMode.Ignore;
                ui._freeze = ui._shakeForce = 0;
                ui._field = Box(ui._session.Page, "grow field");
                ui._field.style.marginTop = ui._mobile ? 74 : 94;
                ui._slots.Clear();
                // Largeur du combat donnée par le simulateur (événement CombatStarted), sinon par le moteur de run.
                var start = ui._session.Run.Combat.Events.FirstOrDefault(e => e.Type == CombatEventType.CombatStarted);
                int columns = start.Type == CombatEventType.CombatStarted && start.Value > 0 ? start.Value : ui.Columns;
                var board = ui.Plateau(ui._field, columns);
                foreach (var side in new[] { CombatSide.Enemy, CombatSide.Player })
                {
                    bool enemy = side == CombatSide.Enemy;
                    var camp = ui.Camp(board, "arena");
                    if (enemy) ui._enemyCamp = camp;
                    else ui._allyCamp = camp;
                    foreach (int i in DepthOrder(columns))
                        foreach (var rank in Ranks)
                        {
                            var cell = ui.Tile(camp, enemy, rank, i, "duel");
                            ui.BindInspection(cell, () => ui.OpenUnitBubbleFor(cell));
                            ui._slots.Add(new CombatSlot(cell, side, rank, i));
                        }
                }
                ui.PrepareStrikes(board);
                ui._log = ui.Click(ui._session.Page, "", ui.LastCombat, "battleLog");
                ui._speeds = Box(ui._session.Page, "row battleSpeeds");
                ui.RecordDiscoveries(ui._session.Run.Combat.Units.Select(u => u.Definition.Id));
                var room = VisitFlow.Current(ui._session.Run.Engine, ui.State);
                var combat = ui._session.Run.Combat;
                ui._replay = new CombatReplay(combat, room is RoomKind.MiniBoss or RoomKind.FinalBoss,
                    ui.State.Players.Select(player => RunEngine.CombatHero(player, combat)?.Id ?? -1).ToArray());
                ui.BuildHoldControls();
                ui.BuildPlaybackControls();
                ui.CloseCutIn();
                if (ui._peer?.ResumeAction > 1)
                {
                    while (ui._replay.NextAction < ui._peer.ResumeAction && ui._replay.Step()) { }
                }
                else if (cursor == 0) ui.AdvanceReplay();
                else while (ui._replay.Cursor < cursor && ui._replay.Step()) { }
                ui.DrawFrame();
                ui.BeginStrike();
                ui.CheckCombatDiscovery();
                ui._remaining = 2.5f;
                ui._lesson = Preparation.CombatLesson(ui._lesson);
                if (ui._lesson == Lesson.Timeline)
                {
                    ui._timeline.parent.AddToClassList("target");
                    ui._stage.AddToClassList("dim");
                }
                ui.Banner();
                ui.FocusFirst();
            }
        }

        private bool AdvanceReplay()
        {
            int from = _replay.Cursor;
            if (!_replay.Step()) return false;
            _audio.Replay(_session.Run.Combat, from, _replay, _speed);
            return true;
        }

        private int _startupFrames;

        private void Update()
        {
            _watchdog?.Frame();
            CheckDisplayTimeout();
            if (_startupFrames < 10 && ++_startupFrames == 10) StartShots();
            _resizeScreen?.Invoke();
            _audio.Update();
            PumpOnline();
            TickDecor();
            if (_replay != null && !_shooting && _relicOverlay == null) UpdateReplay();
            else if (_replay == null) _portraitTime = Time.unscaledTime;
            for (int i = 0; i < _portraitTicks.Count; i++) _portraitTicks[i]();
            UpdateUnitBubble();
        }

        private void UpdateReplay()
        {
            if (_peer?.Synchronizing == true || _peer?.Waiting == true) return;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys?.uKey.wasPressedThisFrame == true) RequestHold(_session.Run.Remote ? Me : 0);
            if (keys?.oKey.wasPressedThisFrame == true && _duo && !_session.Run.Remote) RequestHold(1);
            if (_peer?.Synchronizing == true) return;
            float dt = Time.unscaledDeltaTime;
            float paused = _reduced ? 0 : Mathf.Min(dt, _freeze);
            _freeze = _reduced ? 0 : _freeze - paused;
            dt -= paused;
            _portraitTime += dt * _speed;
            _elapsed += dt;
            if (dt <= 0) return;
            float step = dt * _speed;
            if (_reduced && _strike?.Clip == null && _strike?.Slot == SkillSlot.Ultimate && _strikeAge < UltEnd)
                step += Mathf.Min(step * .8f, UltEnd - _strikeAge);
            _remaining -= step;
            _age += step;
            _strikeAge += step;
            if (_remaining <= 0)
            {
                if (!AdvanceReplay()) { FinishReplay(); return; }
                NextFrame();
            }
            UpdateStrike();
            float force = _options.Shake && !_reduced
                ? Mathf.Pow(Mathf.Max(0, 1 - _elapsed * 4), 2) * _shakeForce : 0;
            _stage.style.translate = new Translate(Mathf.Round(force * Mathf.Sin(_elapsed * 91)),
                Mathf.Round(force * Mathf.Sin(_elapsed * 127)), 0);
            _animate?.Invoke();
        }

        /// <summary>Après une étape : durée de l'étape, arrêt sur image, secousse, flash, dessin et nouvelle action.</summary>
        private void NextFrame()
        {
            bool impact = _replay.Pieces.Any(p => p.Hit || p.Impact != null || p.ShieldDelta != 0);
            bool ultimate = _replay.Caster >= 0 && _replay.CastSlot == SkillSlot.Ultimate;
            _remaining = PresentationMath.StepSeconds(_replay.Casting, impact, ultimate);
            if (ultimate && _replay.Casting) _remaining = UltImpactTime;
            if (_replay.Level == 4) _remaining = Mathf.Max(_remaining, 1.35f, .65f * _speed);
            else if (_replay.Announcement != null) _remaining = Mathf.Max(_remaining, .75f);
            foreach (var piece in _replay.Pieces)
                if (piece.Dying && AnimationsFor(piece.Unit.Id)?.animations.death is Motion death)
                    _remaining = Mathf.Max(_remaining, death.Duration + .2f);
            _age = _elapsed = 0;
            if (_replay.Casting) _ultimateStopped = false;
            bool ultimateImpact = ultimate && !_replay.Casting && !_ultimateStopped && impact;
            _ultimateStopped |= ultimateImpact;
            _freeze = PresentationMath.HitStop(_reduced, ultimateImpact, _replay.Pieces.Any(p => p.Critical),
                _replay.Pieces.Any(p => p.Dying), _speed);
            _shakeForce = ultimateImpact ? 7 : 0;
            foreach (var piece in _replay.Pieces)
                _shakeForce = Mathf.Max(_shakeForce, PresentationMath.ImpactForce(piece.DamageTaken,
                    piece.Maximum, piece.Critical, piece.Dying));
            if (_replay.Level == 1 && !ultimateImpact) _shakeForce = 0;
            _flash = !_reduced && Time.unscaledTime >= _nextFlash && _replay.Pieces.Any(p => p.Hit && p.ShieldDelta >= 0);
            if (_flash) _nextFlash = Time.unscaledTime + .34f;
            DrawFrame();
            BeginStrike();
            CheckCombatDiscovery();
            if (_replay.Announcement != null) Announce(_replay.Announcement);
        }

        private VisualElement _forecast;
        private Button _orderToggle;

        private void SetupOrder(bool preparing)
        {
            _expandedTurns = false;
            _forecast = Box(_session.Page, "row forecast");
            _forecast.EnableInClassList("planning", preparing);
            _orderToggle = Click(_forecast, preparing ? OrderCaption() : "+ Ordre", ToggleOrder, "orderToggle");
        }

        private string OrderCaption() => _options.ShowOrder ? "− Ordre" : "+ Ordre";

        private void ToggleOrder()
        {
            if (!_forecast.ClassListContains("planning"))
            {
                _expandedTurns = !_expandedTurns;
                _orderToggle.text = _expandedTurns ? "− Ordre" : "+ Ordre";
                _nextTurn = -1;
                Timeline();
                return;
            }
            _options.ShowOrder = !_options.ShowOrder;
            _orderToggle.text = OrderCaption();
            if (!_shooting)
            {
                PlayerPrefs.SetInt(LocalOptions.Prefix + nameof(LocalOptions.ShowOrder), _options.ShowOrder ? 1 : 0);
                PlayerPrefs.Save();
            }
            Forecast();
        }

        private const string ForecastSeenKey = "Manor.Forecast.Seen";
        private bool _forecastHelp;

        private VisualElement TurnTile(VisualElement row, UnitDefinition unit, CombatSide side)
        {
            var tile = Box(row, side == CombatSide.Enemy ? "turn enemy" : "turn");
            Badge(tile, unit);
            if (_mobile) return tile;
            var marks = Box(tile, "turnMarks");
            marks.pickingMode = PickingMode.Ignore;
            const int scale = 1;
            if (unit.Stars > 1) StarRow(marks, unit.Stars, scale);
            if (unit.Awakening != null) Glyph(marks, PrototypeGlyphs.Awakening, scale);
            return tile;
        }

        private RunEnemy[] _currentEnemies = System.Array.Empty<RunEnemy>();

        private RunEnemy EnemyAt(BoardRow row, int column) =>
            _currentEnemies.FirstOrDefault(e => e.Placement.Row == row && e.Placement.Column == column);

        private void RivalDots(VisualElement parent, RunEnemy enemy)
        {
            if (enemy.Ghost && parent.Q<Image>(className: "sprite") is Image sprite)
                sprite.tintColor = new Color(.65f, .86f, 1f, .68f);
            if (enemy.Items == null || parent.ClassListContains("rivalUnit") ||
                _mobile && parent.ClassListContains("turn")) return;
            foreach (string id in enemy.Items)
            {
                var item = _session.Run.Engine.ItemById(id);
                if (parent is RuneSlot slot && slot.RestIcons != null)
                    ItemArt(slot.RestIcons, item, _duo ? 14 : 18);
                var socket = Box(parent, "socket dot" + item.Slot);
                int size = parent.ClassListContains("turn") ? 14 : 18;
                ItemSource(socket, new ItemInstance { Id = id }, size, false);
            }
        }

        private VisualElement _rival, _rivalBody;
        private Button _rivalButton;
        private bool _drawerOpen;
        private string _rivalCaption;

        private void ShowRival(bool open)
        {
            if (_rivalBody == null) return;
            _drawerOpen = open;
            _rivalBody.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            _rivalButton.text = (_mobile ? "Rival" : _rivalCaption) + (open ? " ▲" : " ▼");
        }

        private void RefreshRival()
        {
            _rival.Clear();
            _rivalBody = null;
            if (State.Rival == null || _lesson != Lesson.Off) return;
            var team = State.Rival.Teams.Single(t => t.Round == State.Round);
            var round = _session.Run.Engine.Plan[State.Round];
            var ghosts = team.Cells.Where(c => c.Ghost).ToList();
            _rivalCaption = "Rival · " + (ghosts.Count > 0 ? "Revenant" :
                T(round.Hand ? "door.boss" : "door.plan." + team.Plan));
            _rivalButton = Click(_rival, "", () => ShowRival(!_drawerOpen), "rivalToggle");
            _rivalBody = _mobile ? Add(_rival, new ScrollView(), "rivalBody") : Box(_rival, "rivalBody");
            if (_mobile) Text(_rivalBody, _rivalCaption, "gold");
            if (State.Attempt > 0 && State.RetryVariant == 3)
            {
                Text(_rivalBody, "Adversaires · colonnes du plateau", "gold");
                foreach (var rank in Ranks)
                {
                    var cells = _currentEnemies.Where(e => e.Placement.Row == rank)
                        .OrderBy(e => e.Placement.Column)
                        .Select(e => $"{e.Placement.Column + 1} · {e.Placement.Definition.Name}");
                    Text(_rivalBody, (rank == BoardRow.Front ? "Avant  " : "Arrière  ") +
                        string.Join("   ", cells), "detail wrap");
                }
            }
            foreach (var ghost in ghosts)
            {
                var line = Box(_rivalBody, "row");
                Text(line, T("revenant.name", DataFor(ghost.Id).DisplayName), "muted");
                StarRow(line, ghost.Stars);
            }
            var pressure = State.Rival;
            Text(_rivalBody, pressure.Interest == 0 ? T("ui.route.interest", 0) :
                T("ui.route.duke", pressure.Interest, 2 * pressure.Interest), "detail");
            if (!string.IsNullOrEmpty(pressure.LastCombatCauses)) Text(_rivalBody, pressure.LastCombatCauses, "detail");
            if (pressure.Causes.Length > 0) Text(_rivalBody, pressure.Causes, "detail");
            foreach (string line in RivalLines(team)) Text(_rivalBody, line, "detail");
            RivalPreview(_rivalBody);
            ShowRival(_drawerOpen);
        }

        private void RivalPreview(VisualElement side)
        {
            if (State.Round >= _session.Run.Engine.FinalRound) return;
            int next = State.Round + 1;
            var panel = Box(side, "rivalPreview");
            Click(panel, T("ui.route.map", next), OpenMap, "choice", quiet: true);
            var row = Box(panel, "row doors");
            var rival = State.Rival;
            var line = _session.Run.Engine.Plan[next];
            var choices = rival.Teams.Where(t => t.Round == next).Concat(rival.OtherTeams);
            foreach (var team in choices)
            {
                int index = team.Door;
                var plate = Add(row, new Button(() => MapScreen.Show(this, index)), "grow door");
                bool chosen = (!_session.Run.Remote || rival.DoorAgreed) && rival.SelectedDoor == index;
                plate.EnableInClassList("chosen", chosen);
                var room = _session.Run.Engine.Map(State)[next].Doors[index];
                bool announced = room == RoomKind.Mystery && _session.Run.Engine.FollowUp(State,next) != 0;
                string destination = room == RoomKind.Mystery && _session.Run.Engine.PreviewTavern(State, _session.Run.Engine.Map(State)[next])
                    ? T("ui.route.tavern") : RoomName(room);
                if (announced) destination += " ?!";
                Text(plate, chosen ? T("ui.route.mark", destination) : destination, "doorName");
                Text(plate, T(line.Hand ? "door.boss" : "door.plan." + team.Plan), "doorPlan");
                var strip = Box(plate, "row rivalStrip");
                var enemies = _session.Run.Engine.PreviewRival(State, next, door: index).ToArray();
                int across = enemies.Length <= 5 ? enemies.Length : (enemies.Length + 1) / 2;
                strip.style.maxWidth = across * 32;
                strip.style.width = Length.Percent(100);
                strip.style.alignSelf = Align.Center;
                foreach (var enemy in enemies)
                {
                    var unit = enemy.Placement.Definition;
                    var tile = Box(strip, "rivalUnit");
                    tile.style.width = Length.Percent(99f / across);
                    tile.style.maxWidth = 32;
                    Badge(tile, unit);
                    if (unit.Stars > 1) StarRow(Box(tile, "row doorStars"), unit.Stars, 1);
                    if (enemy.Ghost)
                    {
                        tile.AddToClassList("revenant");
                        RivalDots(tile, enemy);
                    }
                    Inspect(tile, unit, enemy: enemy);
                }
                bool bold = _session.Run.Engine.Map(State).Audacious(next, index, rival.Level);
                Text(plate, bold ? "+1 cran · +2 si gagné" :
                    rival.DoorCount == 1 ? T("door.fixed") : "Sans surcoût", "doorReward");
            }
        }

        private void Forecast(Command move = null)
        {
            if (State.Phase != RunPhase.Preparation) return;
            var counters = State.Counters;
            int count = counters.Length > 0 ? (_mobile ? 3 : 4) : 6;
            while (_forecast.childCount > 1) _forecast.RemoveAt(_forecast.childCount - 1);
            bool closed = !_options.ShowOrder && counters.Length == 0;
            _forecast.EnableInClassList("orderClosed", closed);
            if (_mobile)
            {
                // Bouton à côté du round, frise dépliée sous les ressources.
                _forecast.style.left = closed ? 228 : StyleKeyword.Null;
                _forecast.style.top = closed ? 0 : 44;
            }
            if (closed) return;
            var turns = _options.ShowOrder ? _session.Run.Forecast(count, move) : null;
            bool ghost = move != null && turns != null && turns.Count > 0;
            if (turns != null && move != null && !ghost) turns = _session.Run.Forecast(count, null);
            string hint = ghost && _held != null ? "Aperçu de l’équipement" : T(ghost ? "ui.forecast.ghost" : "ui.forecast.help");
            if (!ghost && (State.Round == 2 || State.Round == 3)) hint = T("ui.fusion.onboarding", State.PairStars ? 2 : 3);
            if (_options.ShowOrder && _forecastHelp && !_shooting) PlayerPrefs.SetInt(ForecastSeenKey, 1);
            if (_options.ShowOrder && !_mobile && (ghost || _forecastHelp && State.Attempt == 0 || State.Round == 2 || State.Round == 3))
                Text(_forecast, hint, "hint");
            var row = Box(_forecast, ghost ? "row projected" : "row");
            if (ghost && _held != null)
            {
                var guide = Box(row, "tempoGuide");
                guide.pickingMode = PickingMode.Ignore;
                guide.style.position = Position.Absolute;
                guide.style.left = guide.style.right = guide.style.top = 0;
                guide.style.height = 2;
                guide.generateVisualContent += context =>
                {
                    var pen = context.painter2D;
                    pen.strokeColor = new Color32(255, 218, 131, 255);
                    pen.lineWidth = 2;
                    pen.BeginPath();
                    for (int x = 0; x < Mathf.Min(guide.contentRect.width, 552); x += 10)
                    {
                        pen.MoveTo(new Vector2(x, 1));
                        pen.LineTo(new Vector2(x + 6, 1));
                    }
                    pen.Stroke();
                };
            }
            if (counters.Length > 0)
            {
                var label = counters.Length == 1 ? ManorRules.Describe(counters[0]).Split('·')[0].Trim() : $"{counters.Length} lots";
                if (_mobile) label = label.Replace("Brise-bouclier", "Brise-\nbouclier")
                    .Replace("Étouffe-mana", "Étouffe-\nmana").Replace("Pare-feu Terre", "Pare-feu\nTerre")
                    .Replace("Pare-feu Néant", "Pare-feu\nNéant");
                var warning = Click(row, label, () => ShowCounters(counters, State.Round, State.ReservedFamily != 0), "counterAlert");
                warning.style.width = _mobile ? 88 : 124;
                warning.style.height = _mobile ? 48 : 68;
                warning.style.whiteSpace = WhiteSpace.Normal;
                warning.tooltip = string.Join("\n", counters.Select(ManorRules.Describe));
            }
            if (turns == null) return;
            int distance = 0;
            foreach (var turn in turns)
            {
                var p = turn.placement;
                var tile = TurnTile(row, p.Definition, p.Side);
                tile.EnableInClassList("firstTurn", distance == 0);
                TurnDelay(tile, ++distance);
                if (p.Side == CombatSide.Player) Dots(tile, Bearer(p.Row, p.Column), projected: ghost);
                else RivalDots(tile, EnemyAt(p.Row, p.Column));
                if (ghost) continue;
                var cell = p.Side == CombatSide.Enemy ? _enemyTiles[(p.Row, p.Column)] :
                    _allyTiles.First(x => x.Row == p.Row && x.Column == p.Column).Cell;
                tile.RegisterCallback<PointerEnterEvent>(_ => cell.AddToClassList("forecastLit"));
                tile.RegisterCallback<PointerLeaveEvent>(_ => cell.RemoveFromClassList("forecastLit"));
                tile.RegisterCallback<DetachFromPanelEvent>(_ => cell.RemoveFromClassList("forecastLit"));
            }
            row.Q(className: "tempoGuide")?.BringToFront();
        }

        private void TurnDelay(VisualElement tile, int distance)
        {
            var delay = Box(tile, "row delay");
            delay.Add(HudControls.Number(distance.ToString(), _mobile ? "hudValue" : "hudBody"));
        }

        private void Timeline()
        {
            var combat = _session.Run.Combat;
            int next = _replay.Cursor;
            while (next < combat.Events.Count && combat.Events[next].Type != CombatEventType.TurnStarted) next++;
            if (_nextTurn == next) return;
            _nextTurn = next;
            _timeline.Clear();
            foreach (var (actor, distance, slot) in Preparation.Queue(combat.Events, next, TurnCount))
            {
                var info = combat.Units[actor];
                var tile = TurnTile(_timeline, info.Definition, info.Side);
                tile.userData = actor;
                tile.style.width = _mobile ? 46 : _expandedTurns ? 55 : 64;
                tile.style.translate = new Translate(0, 0, 0);
                var enemy = info.Side == CombatSide.Enemy && !info.IsSummon ? EnemyAt(info.StartRow, info.StartColumn) : default;
                Inspect(tile, info.Definition, bearer: Bearer(info), enemy: enemy);
                tile.EnableInClassList("firstTurn", distance == 1);
                tile.EnableInClassList("ultimate", slot == SkillSlot.Ultimate);
                string mark = slot switch
                {
                    SkillSlot.Ultimate => _mobile ? "Ult." : "Ultime",
                    SkillSlot.Periodic => "Sp.",
                    null => "—",
                    _ => distance.ToString()
                };
                var label = Text(tile, mark, "turnMark");
                label.style.left = 0;
                label.style.top = StyleKeyword.Auto;
                label.style.bottom = 0;
                label.style.width = Length.Percent(100);
                label.style.fontSize = _mobile || _expandedTurns ? 14 : 16;
            }
        }

        private void ShowThreat()
        {
            var combat = _session.Run.Combat;
            var risk = _replay.Pieces.FirstOrDefault(p => p.Side == CombatSide.Player && p.Unit.Principal &&
                !p.Dead && p.Health * 4L <= p.Maximum);
            if (_replay.Casting && _replay.CastSlot == SkillSlot.Ultimate &&
                combat.Units[_replay.Caster].Side == CombatSide.Enemy)
            {
                _recentUltimate = combat.Units[_replay.Caster].Definition.Name + " · Ultime lancée";
                _threatUntil = Time.unscaledTime + 1.2f;
            }

            // Un tour peut commencer par des dégâts périodiques avant l'annonce de la compétence.
            string warning = null;
            for (int i = _replay.Cursor; i < _nextTurn; i++)
            {
                var e = combat.Events[i];
                if (e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate && e.Actor == _replay.Actor &&
                    combat.Units[e.Actor].Side == CombatSide.Enemy)
                    warning = combat.Units[e.Actor].Definition.Name + " · Ultime imminente !";
            }
            if (warning == null)
            {
                foreach (var (actor, _, slot) in CombatReplay.Upcoming(combat.Events, _nextTurn, 3))
                {
                    var info = combat.Units[actor];
                    if (slot != SkillSlot.Ultimate || info.Side != CombatSide.Enemy) continue;
                    warning ??= info.Definition.Name + " · Ultime imminente !";
                    if (!info.IsSummon && EnemyAt(info.StartRow, info.StartColumn) is { Placement: not null, Weight: 0 })
                    {
                        warning = info.Definition.Name + " · Ultime imminente !";
                        break;
                    }
                }
            }
            if (risk != null) warning = risk.Unit.Name + " · PV critiques !";
            if (warning == null && Time.unscaledTime < _threatUntil) warning = _recentUltimate;
            _threat.text = warning ?? "";
            _threat.style.display = warning == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (_ultimateNotice?.panel != null) PositionUltimateNotice();
        }

        private readonly System.Collections.Generic.List<CombatSlot> _slots = new System.Collections.Generic.List<CombatSlot>();
        private Button _log;

        private sealed class CombatSlot
        {
            public readonly RuneSlot Cell;
            public readonly CombatSide Side;
            public readonly BoardRow Row;
            public readonly int Column;
            private (CombatReplay.Piece, int, int, int, int, bool, string, int) _last;
            private bool _animated;

            public CombatSlot(RuneSlot cell, CombatSide side, BoardRow row, int column)
            {
                Cell = cell;
                Side = side;
                Row = row;
                Column = column;
            }

            public bool Changed(CombatReplay.Piece piece, string status)
            {
                var state = (piece, piece?.Health ?? 0, piece?.Maximum ?? 0, piece?.Mana ?? 0,
                    piece?.Shield ?? 0, piece?.Dead == true, status, piece?.Revision ?? 0);
                bool animated = piece != null && (piece.Acting || piece.Hit || piece.Dying ||
                    piece.Impact != null || piece.ShieldDelta != 0);
                bool changed = animated || _animated || !_last.Equals(state);
                _animated = animated;
                _last = state;
                return changed;
            }
        }

        private readonly Button[] _holdButtons = new Button[2];
        private readonly bool[] _imminent = new bool[2];

        private void BuildHoldControls()
        {
            _actorHud.style.flexDirection = FlexDirection.Row;
            for (int i = 0; i < State.Players.Length; i++)
            {
                int seat = i;
                var hero = RunEngine.CombatHero(State.Players[i], _session.Run.Combat);
                _holdButtons[i] = null;
                _imminent[i] = false;
                if (hero == null || _session.Run.Remote && seat != Me) continue;
                var button = Click(_actorHud, "", () => RequestHold(seat), "holdHero unitHeading", quiet: true);
                button.tooltip = "Retenir la prochaine Ultime pour une attaque ordinaire. Une fois par combat. Appuie à nouveau pour annuler avant l’attaque.";
                bool pair = _duo && !_session.Run.Remote;
                bool stacked = pair && _mobile;
                int width = stacked ? 18 : _mobile ? 22 : pair ? 28 : 40;
                button.style.flexGrow = 1;
                button.style.flexBasis = 0;
                button.style.minWidth = button.style.minHeight = 0;
                button.style.height = 54;
                button.style.marginLeft = button.style.marginRight = button.style.marginTop = button.style.marginBottom = 0;
                button.style.paddingTop = button.style.paddingBottom = button.style.paddingRight = 0;
                button.style.paddingLeft = stacked ? 0 : width + 3;
                button.style.fontSize = pair || _mobile ? 14 : 16;
                button.style.whiteSpace = WhiteSpace.NoWrap;
                if (Portrait(button, hero.Definition.Id))
                {
                    var portrait = button.Q(className: "portrait");
                    portrait.pickingMode = PickingMode.Ignore;
                    portrait.style.position = Position.Absolute;
                    portrait.style.left = stacked ? 6 : 2;
                    portrait.style.top = 5;
                    portrait.style.width = width;
                    portrait.style.height = stacked ? 20 : 40;
                }
                _holdButtons[i] = button;
            }
        }

        private void RequestHold(int seat)
        {
            if (_replay == null || _holdButtons[seat]?.enabledSelf != true || _peer?.Synchronizing == true) return;
            var order = Command.Hold(seat, State, _replay.NextAction);
            order.CancelHold = State.Players[seat].HoldFrom > 0;
            if (_session.Run.Send(order).Success) RefreshHold(order);
        }

        private void RefreshHold(Command order)
        {
            _replay.ReplaceFuture(_session.Run.Combat);
            _nextTurn = -1;
            Timeline();
            ShowThreat();
            UpdateHoldControls();
            _audio.Play(order.CancelHold ? Sound.UiClick : Sound.RunReady, pitch: 1.12f);
        }

        private void UpdateHoldControls()
        {
            for (int seat = 0; seat < State.Players.Length; seat++)
            {
                var button = _holdButtons[seat];
                if (button == null) continue;
                var player = State.Players[seat];
                int id = RunEngine.CombatHero(player, _session.Run.Combat).Id;
                var piece = _replay.Pieces.FirstOrDefault(p => p.Id == id);
                bool spent = piece?.Reserved == true || piece?.Released == true;
                bool active = player.HoldFrom > 0;
                bool imminent = !active && !spent && CombatReplay.Upcoming(_session.Run.Combat.Events, _nextTurn, 3)
                    .Any(t => t.actor == id && t.slot == SkillSlot.Ultimate);
                if (imminent && !_imminent[seat]) _audio.WarnUltimate();
                _imminent[seat] = imminent;
                bool compact = _duo && !_session.Run.Remote;
                string key = _mobile ? "" : seat == 0 || !compact ? " [U]" : " [O]";
                string title = compact ? $"J{seat + 1}" + (imminent ? " !" : "") : imminent ? "Ultime imminente" : "Ultime";
                string action = piece?.Dead == true ? "K.O." : piece?.Released == true ? "Libérée !" :
                    piece?.Reserved == true ? "Réserve" : active ? "Annuler" : compact ? "Retenir" : "Retenir 1/1";
                if (active && !spent && !compact) title = "Programmée";
                button.text = title + key + "\n" + action;
                button.SetEnabled(!spent && piece != null && !piece.Dead && piece.CurrentUltimate != null &&
                    _replay.NextAction <= _session.Run.Combat.ActionCount);
                button.EnableInClassList("primary", imminent || active && !spent || _replay.ReleaseThisStep && id == _replay.Caster);
            }
        }

        private bool LowVeil => State.Veil * 4 <= _session.Run.Engine.VeilLimit(State.Threat);

        private void DrawFrame()
        {
            _audio.Danger = _replay.Cursor < _session.Run.Combat.Events.Count &&
                (LowVeil ||
                 _replay.Pieces.Any(p => p.Side == CombatSide.Enemy && p.InPhaseTwo && !p.Dead));
            _animate = null;
            Timeline();
            ShowThreat();
            UpdateHoldControls();
            bool highlight = _replay.Casting &&
                _replay.CastSlot is SkillSlot.Ultimate or SkillSlot.Periodic;
            foreach (var slot in _slots)
            {
                var p = _replay.Pieces.Where(x => x.Side == slot.Side && x.Row == slot.Row && x.Column == slot.Column)
                    .OrderBy(x => x.Dead).FirstOrDefault();
                var cell = slot.Cell;
                cell.focusable = p != null && !p.Dead;
                cell.EnableInClassList("acting", p != null && p.Id == _replay.Actor);
                cell.EnableInClassList("castSource", highlight && p?.Id == _replay.Caster);
                cell.EnableInClassList("castTarget", highlight && p != null && _replay.CastTargets.Contains(p.Id));
                string status = p?.Status(_replay.Time);
                if (!slot.Changed(p, status)) continue;
                cell.Clear();
                if (p == null) continue;
                if (p.Dead && !p.Dying) continue;
                var content = Box(cell, "fighterContent onboard");
                _bodies[p.Id] = content;
                var info = _session.Run.Combat.Units[p.Id];
                var bearer = Bearer(info);
                var enemy = info.Side == CombatSide.Enemy && !info.IsSummon ? EnemyAt(info.StartRow, info.StartColumn) : default;
                Inspect(content, p.Unit, piece: p, bearer: bearer, enemy: enemy, unitBubble: true);
                DrawGauges(content, cell, p);
                Badge(content, p.Unit, p, bearer?.InstanceId ?? ~p.Id);
                if (enemy.Ghost) RivalDots(content, enemy);
                if (p.Unit.Stars > 1 || p.Unit.Awakening != null)
                {
                    var marks = Box(content, "unitMarks");
                    marks.pickingMode = PickingMode.Ignore;
                    if (p.Unit.Stars > 1) StarRow(marks, p.Unit.Stars, 2);
                    if (p.Unit.Awakening != null) Glyph(marks, PrototypeGlyphs.Awakening, 2, "glyph awake");
                }
                Dots(content, bearer);
                Impact(content, p, cell.LocalFeet);
            }
            _log.text = _replay.ReleaseThisStep ? "Ultime libérée · " + _session.Run.Combat.Units[_replay.Caster].Definition.Name :
                _replay.Headline;
        }

        private void DrawGauges(VisualElement content, RuneSlot cell, CombatReplay.Piece p)
        {
            var overhead = Box(content, "overhead");
            var effects = Box(content, "flankEffects");
            effects.style.position = Position.Absolute;
            effects.style.translate = new Translate(Length.Percent(p.Side == CombatSide.Enemy ? 0 : -100), Length.Percent(-50));
            effects.style.backgroundColor = (Color)new Color32(16, 13, 28, 230);
            overhead.userData = p;
            if (p.Dying) overhead.style.display = effects.style.display = DisplayStyle.None;
            overhead.style.right = StyleKeyword.Auto;
            overhead.style.width = 56;
            int depth = p.Column % 5;
            float stagger = _duo && !_mobile ? 0 : (depth % 2 == 0 ? 14 : -14) * (p.Side == CombatSide.Enemy ? -1 : 1);
            overhead.style.left = cell.LocalFeet.x - 28 + stagger;
            overhead.style.translate = new Translate(0, Length.Percent(-100));
            overhead.style.backgroundColor = (Color)new Color32(16, 13, 28, 245);
            var life = Box(overhead, "track pip");
            life.style.width = 56;
            life.style.height = _mobile ? 15 : 11;
            Fill(life, p.Health, p.Maximum, "health");
            if (p.Health * 4L <= p.Maximum)
            {
                life.Q(className: "health").style.backgroundColor = (Color)new Color32(255, 99, 86, 255);
                var danger = CombatLabel(overhead, "!", "criticalHp");
                danger.style.position = Position.Absolute;
                danger.style.left = 21;
                danger.style.top = -6;
            }
            if (p.Shield > 0)
            {
                var ward = Box(effects, "row shieldChip");
                Icon(ward, "Shield");
                if (ward.Q<Image>() is Image icon) icon.style.width = icon.style.height = 16;
                CombatLabel(ward, p.Shield.ToString(), "shieldCount").style.fontSize = 12;
            }
            if (p.Unit.MaxMana > 0)
            {
                var mana = Box(overhead, "track pip thin");
                mana.style.width = 48;
                mana.style.height = 7;
                Fill(mana, p.Mana, p.Unit.MaxMana, "mana");
                if (p.Mana >= p.Unit.MaxMana && p.CurrentUltimate != null)
                {
                    bool blocked = p.UltimateBlock(_replay.Time) != null;
                    CombatLabel(effects, blocked ? "Bloquée" : "Mana plein", blocked ? "manaBlocked" : "manaFull");
                }
            }
            DrawEffects(effects, p);
            effects.pickingMode = PickingMode.Ignore;
            foreach (var item in effects.Query<VisualElement>().ToList()) item.pickingMode = PickingMode.Ignore;
            foreach (var item in overhead.Query<VisualElement>().ToList()) item.pickingMode = PickingMode.Ignore;
            overhead.pickingMode = PickingMode.Position;
        }

        private static Color EffectColor(EffectKind kind) => kind switch
        {
            EffectKind.Poison => new Color32(135, 235, 88, 255),
            EffectKind.Burn => new Color32(255, 154, 54, 255),
            EffectKind.Corruption => new Color32(201, 140, 255, 255),
            EffectKind.Regeneration => new Color32(148, 245, 158, 255),
            EffectKind.Bleed => new Color32(255, 87, 90, 255),
            EffectKind.Haste => new Color32(255, 230, 78, 255),
            EffectKind.Mark => new Color32(255, 108, 108, 255),
            EffectKind.SoulLink => new Color32(219, 156, 255, 255),
            EffectKind.Mute => new Color32(168, 168, 255, 255),
            EffectKind.Freeze => new Color32(132, 232, 255, 255),
            EffectKind.FrostWard => new Color32(196, 224, 245, 255),
            _ => new Color32(96, 182, 255, 255)
        };

        private static string EffectFallbackGlyph(EffectKind kind) => kind switch
        {
            EffectKind.Haste => "▲",
            EffectKind.Slow => "▼",
            EffectKind.Mark => "!",
            EffectKind.SoulLink => "=",
            EffectKind.Mute => "M",
            EffectKind.Freeze => "G",
            EffectKind.FrostWard => "I",
            EffectKind.Regeneration => "+",
            _ => CombatReplay.EffectName(kind).Substring(0, 1)
        };

        private static VisualElement EffectIconElement(VisualElement parent, EffectKind kind, int size)
        {
            var art = PrototypeGlyphs.EffectIcon(kind);
            if (art != null)
            {
                var image = Add(parent, new Image { image = art, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "effectIcon");
                image.style.width = image.style.height = size;
                image.style.flexShrink = 0;
                if (kind == EffectKind.FrostWard) image.tintColor = new Color(.72f, .88f, 1f, .78f);
                return image;
            }
            var fallback = Text(parent, EffectFallbackGlyph(kind), "count");
            fallback.style.width = size;
            fallback.style.height = size;
            fallback.style.fontSize = Mathf.Max(11, size - 4);
            fallback.style.marginLeft = fallback.style.marginRight = fallback.style.marginTop = fallback.style.marginBottom = 0;
            fallback.style.paddingLeft = fallback.style.paddingRight = fallback.style.paddingTop = fallback.style.paddingBottom = 0;
            fallback.style.color = EffectColor(kind);
            return fallback;
        }

        private static Label CombatLabel(VisualElement parent, string value, string classes)
        {
            var label = Text(parent, value, classes + " center");
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0;
            label.style.fontSize = 14;
            label.style.height = 16;
            return label;
        }

        private static readonly string[] ControlStatuses = { "ui.status.stunned", "ui.status.charm" };
        private static readonly EffectKind[] EffectPriority =
        {
            EffectKind.Freeze, EffectKind.Mute, EffectKind.Burn, EffectKind.Poison, EffectKind.Bleed,
            EffectKind.Corruption, EffectKind.Mark, EffectKind.Slow, EffectKind.SoulLink,
            EffectKind.Regeneration, EffectKind.Haste, EffectKind.FrostWard
        };

        private void DrawEffects(VisualElement effects, CombatReplay.Piece piece)
        {
            effects.style.alignItems = piece.Side == CombatSide.Enemy ? Align.FlexStart : Align.FlexEnd;
            int visible = 0;
            int total = piece.Until.Count(s => s.Value > _replay.Time);
            foreach (var key in ControlStatuses)
                if (piece.Active(key, _replay.Time))
                {
                    CombatLabel(effects, T(key), "controlStatus");
                    visible++;
                }
            VisualElement lastChip = null;
            foreach (var kind in EffectPriority)
            {
                int count = piece.Counters[(int)kind];
                if (count <= 0) continue;
                total++;
                if (visible >= 2) continue;
                var chip = lastChip = Box(effects, "row effectChip");
                chip.style.height = 16;
                chip.style.justifyContent = Justify.FlexStart;
                EffectIconElement(chip, kind, 16);
                var badge = CombatLabel(chip, CombatReplay.Counter(kind, count, true), "effectCount");
                badge.style.fontSize = 12;
                visible++;
            }
            if (total > visible)
            {
                CombatLabel(lastChip ?? effects, "+" + (total - visible), "moreEffects").style.fontSize = 12;
            }
        }

        private void ShowAssistant(VisualElement cell, Vector2 anchor, string id)
        {
            var sprite = Frames(id)[0];
            if (sprite == null) return;
            var texture = sprite.texture;
            float scale = Mathf.Min(BoardScale / (float)_pixels, 72f / Mathf.Max(texture.width, texture.height));
            float width = texture.width * scale;
            var copy = new Image { image = texture, pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
            copy.style.position = Position.Absolute;
            copy.style.width = width;
            copy.style.height = texture.height * scale;
            if (FacingLeft.Contains(id)) copy.style.scale = new Scale(new Vector3(-1, 1, 1));
            cell.Add(copy);
            _animate += () =>
            {
                float t = Mathf.Clamp01(_age / UltImpactTime);
                float hop = _reduced ? 0 : Mathf.Sin(t * Mathf.PI);
                copy.style.left = anchor.x + 32 - width / 2 + 12 * hop;
                copy.style.top = anchor.y - (texture.height - Feet(texture)) * scale - 14 * hop;
                copy.style.opacity = Mathf.Clamp01((1 - t) * 4);
            };
        }

        private void Impact(VisualElement cell, CombatReplay.Piece p, Vector2 anchor)
        {
            var idle = Frames(p.Unit.Id)[0];
            int height = idle == null ? 64 : Head(idle.texture) - Feet(idle.texture);
            void Pop(string value, string kind, int offset, bool awakening = false)
            {
                bool critical = kind == "damage" && p.Critical;
                var number = Text(cell, value, "impact " + kind);
                if (critical) number.AddToClassList("critical");
                else if (kind == "damage" && p.Heavy) number.AddToClassList("heavyHit");
                else if (kind == "heal" && p.Heavy) number.style.fontSize = 34;
                if (awakening)
                {
                    number.style.fontSize = 17;
                    number.style.left = number.style.right = -80;
                }
                if (offset == 0 && p.Tick.HasValue) number.style.color = EffectColor(p.Tick.Value);
                number.pickingMode = PickingMode.Ignore;
                _animate += () =>
                {
                    float t = Mathf.Clamp01(_age / .4f);
                    float feet = anchor.y;
                    float top = feet - height * BoardScale / _pixels - 40;
                    number.style.top = offset + top - (critical ? 10 : 0) - (_reduced ? 0 : 18 * Mathf.Sin(t * 2.4f));
                    if (critical && !_reduced)
                    {
                        float scale = 1 + .18f * Mathf.Pow(Mathf.Max(0, 1 - 3 * t), 2);
                        number.style.scale = new Scale(new Vector3(scale, scale, 1));
                    }
                    number.style.opacity = Mathf.Clamp01((1 - t) * 3);
                };
            }
            if (_replay.Assistant != null && p.Id == _replay.Caster)
            {
                ShowAssistant(cell, anchor, _replay.Assistant.Unit.Id);
                // L’annonce alliée nomme déjà la combinaison au-dessus de la mêlée.
                if (p.Side == CombatSide.Enemy) Pop(_replay.ComboName, "ward", -12);
            }
            if (_replay.AwakeningName != null && p.Id == _replay.Caster)
                Pop(_replay.AwakeningName, "ward", _replay.Assistant == null ? -12 : -40, awakening: true);
            if (p.Impact != null && (!p.Hit || _options.Numbers))
                Pop(p.Impact + (p.Critical ? " !" : ""), p.Hit ? "damage" : "heal", 0);
            if (p.ShieldDelta != 0) Pop(p.ShieldDelta < 0 ? $"Bloc −{-p.ShieldDelta}" : $"+{p.ShieldDelta}", "ward", 28);
            if (!p.Hit || _reduced || !p.Heavy && !p.Dying) return;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3 + .3f;
                var spark = Box(cell, "spark");
                spark.pickingMode = PickingMode.Ignore;
                _animate += () =>
                {
                    float t = Mathf.Clamp01(_age * 4);
                    float radius = 14 + (p.Heavy ? 51 : 34) * t * (2 - t);
                    spark.style.left = anchor.x + Mathf.Round(radius * Mathf.Cos(angle));
                    spark.style.top = anchor.y - 28 * BoardScale / _pixels + Mathf.Round(radius * Mathf.Sin(angle) + 10 * t * t);
                    spark.style.opacity = 1 - t;
                };
            }
        }

        private static void Gauge(VisualElement parent, int amount, int maximum, string kind, string label = null)
        {
            var frame = Box(parent, kind == "mana" ? "gauge manaFrame" : "gauge");
            Fill(Box(frame, "gaugeWell"), amount, maximum, kind);
            if (label != null) Text(frame, label, "gaugeValue center");
        }

        private static void Fill(VisualElement track, int amount, int maximum, string kind)
        {
            var fill = Box(track, "fill " + kind);
            fill.style.width = Length.Percent(maximum > 0 ? Mathf.Clamp01((float)amount / maximum) * 100 : 0);
        }

        private void FinishReplay()
        {
            if (_replay == null) return;
            _replay = null;
            int round = State.Round;
            int previousXp = State.HeroXp;
            RememberStock();
            var result = _session.Run.Finish();
            if (result.Success) SaveOnline();
            _audio.Result(_session.Run.Combat.Outcome, _session.Run.VeilLost, _session.Run.Income, State.Phase);
            CloseCutIn();
            _strike = null;
            _animate = null;
            ClearPage();
            var panel = KitWindow(_session.Page, "summary");
            if (!result.Success) { Text(panel, Preparation.Error(result.Code), "error"); return; }
            EndScreen.Show(this, panel, round, _session.Run.Combat.Outcome, previousXp);
            OathButton(Box(_session.Page, "row resources"));
            AnnounceOaths();
            panel.schedule.Execute(() =>
            {
                if (_mobile && panel.ClassListContains("ending")) panel.Q<Button>(className: "scoreToggle")?.Focus();
                else panel.Q<Button>(className: "primary")?.Focus();
            });
        }

        private void RevealTitle(Label label, bool won)
        {
            Color ink = won ? new Color32(255, 215, 124, 255) : new Color32(255, 150, 131, 255);
            label.style.color = ink;
            if (won && !_mobile)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var star = Glyph(label, PrototypeGlyphs.Star, 3, "glyph flyer");
                    star.style.top = Length.Percent(50);
                    star.style.marginTop = -11;
                    if (side < 0) star.style.left = Length.Percent(10);
                    else star.style.right = Length.Percent(10);
                    AnimateUi(star, .4f, t =>
                    {
                        star.style.opacity = Mathf.Clamp01(3 * t);
                        star.style.translate = new Translate(-side * 32 * (1 - t) * (1 - t), 0, 0);
                    }, .25f);
                }
            }
            AnimateUi(label, .52f, t =>
            {
                float remaining = (1 - t) * (1 - t);
                label.style.opacity = Mathf.Clamp01(t * 2.2f);
                label.style.translate = new Translate(0, (won ? 22 : -16) * remaining, 0);
                float scale = 1 + (won ? -.22f : .16f) * remaining;
                label.style.scale = new Scale(new Vector3(scale, scale, 1));
            });
        }

        private void RewardCounter(Label label, int amount, int beats, float delay, System.Func<int, string> format, System.Func<bool> skip = null)
        {
            if (amount <= 0 || beats <= 0 || _reduced || _shooting) return;
            int last = -1;
            float duration = .09f * beats;
            AnimateUi(label, duration, t =>
            {
                int value = PresentationMath.CountReward(amount, beats, t * duration);
                if (value != last) label.text = format(value);
                last = value;
            }, delay, skip);
        }

        private void CombatReport(VisualElement panel)
        {
            panel.AddToClassList("roundReport");
            var combat = _session.Run.Combat;
            var rows = combat.Units.Where(u => u.Side == CombatSide.Player)
                .Select(u => (u.Definition, stats: CombatReplay.Totals(combat.Events, u.Id))).ToArray();
            int peak = rows.Select(r => Mathf.Max(r.stats.dealt, r.stats.healed, r.stats.taken)).DefaultIfEmpty().Max();
            var header = Box(panel, "row recap");
            Text(header, T("ui.result.team"), "reportName gold");
            foreach (string title in new[] { T("ui.result.damage"), T("ui.result.heal"), T("ui.result.taken") })
                Text(header, title, "reportStat center wrap");
            var list = Add(panel, new ScrollView(), "reportList");
            list.focusable = true;
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.contentViewport.RegisterCallback<GeometryChangedEvent>(e =>
                header.style.paddingRight = Mathf.Max(0, list.contentRect.width - e.newRect.width));
            list.style.height = 32 * Mathf.Min(rows.Length, _mobile ? 3 : 6);
            foreach (var (unit, stats) in rows)
            {
                var row = Box(list, "row reportRow");
                var identity = Box(row, "row reportName");
                if (!_mobile) Portrait(identity, unit.Id);
                Text(identity, unit.Name, "grow wrap");
                void Bar(int amount, Color color)
                {
                    var track = Box(row, "reportStat");
                    var fill = Box(track, "reportFill");
                    fill.style.width = Length.Percent(100f * amount / Mathf.Max(1, peak));
                    fill.style.backgroundColor = color;
                    Text(track, amount.ToString(), "center");
                }
                Bar(stats.dealt, new Color32(155, 61, 43, 255));
                Bar(stats.healed, new Color32(35, 108, 76, 255));
                Bar(stats.taken, new Color32(61, 83, 147, 255));
            }
            Click(panel, T("ui.combat.journal"), LastCombat, "discreet reportJournal");
        }

        private void ExpeditionReport(VisualElement panel, int? unlocked)
        {
            var story = State.History;
            var columns = Box(panel, "row");
            columns.name = "expeditionReport";
            columns.style.alignItems = Align.Stretch;
            columns.style.marginTop = 10;
            columns.style.marginBottom = 8;
            VisualElement Column(int percent)
            {
                var column = Box(columns, "copy");
                column.style.width = Length.Percent(percent);
                column.style.paddingLeft = column.style.paddingRight = 12;
                column.style.paddingTop = column.style.paddingBottom = 8;
                column.style.backgroundColor = (Color)new Color32(23, 16, 40, 185);
                return column;
            }
            var left = Column(48);
            int limit = _session.Run.Engine.VeilLimit(State.Threat);
            var rounds = story.Rounds;
            int first = rounds[0].Round;
            Text(left, $"Voile · {State.Veil}/{limit}     R{first} → R{State.Round}", "gold wrap");
            var graph = Box(left, "veilChart");
            graph.style.height = 65;
            graph.generateVisualContent += ctx =>
            {
                var pen = ctx.painter2D;
                float width = graph.contentRect.width - 10;
                Vector2 Point(int i) => new Vector2(5 + i * width / Mathf.Max(1, rounds.Count - 1),
                    59 - 53f * rounds[i].Veil / limit);
                pen.lineWidth = 1;
                pen.strokeColor = new Color32(107, 90, 128, 255);
                pen.BeginPath();
                pen.MoveTo(new Vector2(5, 59));
                pen.LineTo(new Vector2(width + 5, 59));
                pen.Stroke();
                pen.strokeColor = new Color32(135, 232, 239, 255);
                pen.lineWidth = 3;
                pen.BeginPath();
                pen.MoveTo(Point(0));
                for (int i = 1; i < rounds.Count; i++) pen.LineTo(Point(i));
                pen.Stroke();
                for (int i = 0; i < rounds.Count; i++)
                {
                    pen.fillColor = rounds[i].Loss > 0 ? new Color32(255, 143, 111, 255) : pen.strokeColor;
                    pen.BeginPath();
                    pen.Arc(Point(i), rounds[i].Loss > 0 ? 4 : 2, 0, 360);
                    pen.Fill();
                }
            };
            var ticks = Box(left, "row");
            ticks.style.justifyContent = Justify.SpaceBetween;
            int intervals = Mathf.Min(4, rounds.Count - 1);
            for (int i = 0; i <= intervals; i++)
            {
                int index = Mathf.RoundToInt((rounds.Count - 1f) * i / Mathf.Max(1, intervals));
                Text(ticks, $"R{rounds[index].Round}", "muted");
            }
            Text(left, "Rencontres les plus difficiles", "gold wrap");
            foreach (var r in story.Hardest)
            {
                string retry = r.Attempt == 0 ? "" : $" · essai {r.Attempt + 1}";
                string cost = r.Loss > 0 ? $"−{r.Loss} Voile" :
                    r.Fallen > 0 ? $"{r.Fallen} au tapis" : $"{r.Actions} actions";
                Text(left, $"R{r.Round}{retry} · {VisitFlow.RoomName(r.Room)} · {cost}", "wrap");
            }
            var right = Column(52);
            right.style.justifyContent = Justify.SpaceAround;
            var mvp = story.Mvp;
            string seat = State.Players.Length == 2 && mvp != null ? $"J{mvp.Seat + 1} · " : "";
            Text(right, mvp == null ? "MVP · Aucun dégât" : $"MVP · {seat}{mvp.Name} · {mvp.Damage} dégâts", "gold wrap");
            var best = story.Best;
            Text(right, best == null ? "Aucune combinaison" :
                $"Meilleure combinaison · {T("ui.combo." + best.Kind)} ×{best.Uses} dont {best.Wins} en victoire", "wrap");
            Text(right, story.ReversalRound == 0 ? "Aucun retournement" :
                $"Retournement R{story.ReversalRound} · {story.Allies} contre {story.Enemies}", "wrap");
            Text(right, $"Ultimes retenues · {story.Held}", "wrap");
            string next = State.Threat == 5 ? "Maximum atteint" :
                unlocked == null ? "Profil indisponible" :
                $"M{State.Threat + 1} " + (unlocked > State.Threat ? "disponible" : "verrouillée");
            Text(right, $"Menace {State.Threat} · {next}", "gold wrap");
        }

        private static class EndScreen
        {
            public static void Show(PrototypeGameController ui, VisualElement panel, int round, CombatOutcome result, int previousXp)
            {
                string outcome = result switch
                {
                    CombatOutcome.Victory => "victory", CombatOutcome.Draw => "draw", _ => "defeat"
                };
                if (ui.State.Phase is RunPhase.Won or RunPhase.Lost)
                {
                    bool won = ui.State.Phase == RunPhase.Won;
                    panel.AddToClassList("ending");
                    if (!ui._mobile) panel.style.width = 1040;
                    bool demo = ui._session.Run.Engine.FinalRound == 14;
                    var title = Text(panel, won && demo ? T("ui.end.demo") :
                        T(won ? "ui.victory.title" : "ui.defeat.title"), "title endTitle");
                    ui.RevealTitle(title, won);
                    int survivors = ui._session.Run.Combat.Units.Count(u =>
                        u.Side == CombatSide.Enemy && !u.IsSummon && u.IsAlive);
                    string fact = won ? $"Voile restant {ui.State.Veil}" :
                        $"Ennemis debout {survivors}   ·   Voile perdu {ui._session.Run.VeilLost}";
                    Text(panel, T("ui.end.fact", round, fact), "muted center wrap");
                    ui.CampReward(panel);
                    ShowLevel();
                    if (demo && won) Text(panel, T("ui.end.steam"), "muted center wrap");
                    var tools = Box(panel, "row endTools");
                    ui.Click(tools, T("ui.combat.journal"), ui.LastCombat, "discreet reportJournal");
                    Button copy = null;
                    copy = ui.Click(tools, T("ui.end.copy"), () =>
                    {
                        GUIUtility.systemCopyBuffer = $"Dernier Rempart {Application.version} · " +
                            $"{(demo ? "démo" : "complet")} · {ui.State.Players.Length}J · " +
                            $"graine {ui.State.Seed} · {ui.State.Variant}";
                        copy.text = T("ui.end.copied");
                    }, "discreet");
                    var options = SoloRun.EndActions(ui.State.Phase, ui._session.Run.Remote, PlayerPrefs.HasKey(SaveKey));
                    if (options.lobby && ui._peer?.Partner != true) ui.CloseOnline();
                    var actions = Box(panel, "row endActions");
                    ui.Click(actions, T("ui.end.domain"), () =>
                    {
                        if (ui._session.Run.Remote) ui.CloseOnline();
                        ui.CreateRun(ReferenceSeed);
                        ui.Camp();
                    }, "primary");
                    if (options.lobby)
                        ui.Click(actions, "Retour au salon", () =>
                        {
                            ui.CloseOnline();
                            ui.CreateRun(ReferenceSeed);
                            ui.OnlineMenu();
                        }, "choice");
                    if (options.retry)
                        ui.Click(actions, T("ui.end.retry"), () =>
                        {
                            void Retry() => ui.Restart(ui.State.Seed);
                            if (options.confirmRetry) ui.ConfirmMenu("Remplacer la partie sauvegardée ?", "Réessayer", Retry, ui.Title);
                            else Retry();
                        }, "choice");
                    ui.Click(actions, T("ui.end.title_screen"), () => { ui.CreateRun(ReferenceSeed); ui.Title(); }, "choice");
                    return;
                }
                void ShowLevel()
                {
                    if (!ui._session.Run.LevelUp) return;
                    string Delta(int seat)
                    {
                        var engine = ui._session.Run.Engine;
                        var p = ui.State.Players[seat];
                        var old = engine.PreviousHeroDefinition(ui.State, seat);
                        var current = engine.PreparedDefinition(ui.State, p.Units.First(u => u.Hero), seat);
                        return $"{Heroes.Name(p.Tree.Hero)} +{current.MaxHealth - old.MaxHealth} PV +{current.Attack - old.Attack} ATQ";
                    }
                    var gainsByHero = Enumerable.Range(0, ui.State.Players.Length).Select(Delta);
                    var ribbon = Text(panel, $"Niv. {ui.State.HeroLevel} · {string.Join(" · ", gainsByHero)}", "levelRibbon gold center wrap");
                    ui.AnimateUi(ribbon, .28f, t =>
                    {
                        ribbon.style.opacity = t;
                        ribbon.style.translate = new Translate(0, (1 - t) * 9, 0);
                    }, .56f);
                    if (!ui._shooting && ui.State.Phase == RunPhase.Preparation)
                    {
                        ui._audio.Schedule(Sound.BoardRankUp, .62f, 1.12f, -5f);
                        ui._audio.Schedule(Sound.UltReady, .76f, 1.33f, -6f);
                    }
                }
                Text(panel, T("ui.result.round", round, T("ui.result." + outcome)), "title");
                if (!string.IsNullOrEmpty(ui.State.Rival?.ReturnId))
                    Text(panel, T(ui.State.Rival.BenchFull ? "revenant.full" : "revenant.back",
                        ui.DataFor(ui.State.Rival.ReturnId).DisplayName), "gold");
                bool skipped = false;
                var encounter = ui.State.History.Rounds.Last();
                if (encounter.Room == RoomKind.Combat && !ui._session.Run.LevelUp &&
                    !ui.Player.RelicPending && !ui._shooting && !ui._reduced &&
                    (ui._session.Run.Income > 0 || ui.State.HeroXp > previousXp))
                {
                    const string key = "Seen.RoundReward";
                    if (PlayerPrefs.HasKey(key))
                    {
                        var hint = Text(panel, "Toucher pour terminer le décompte", "muted center");
                        panel.RegisterCallback<PointerDownEvent>(_ =>
                        {
                            skipped = true;
                            ui._audio.CancelScheduled(Sound.RunGlimmer);
                            hint.style.visibility = Visibility.Hidden;
                        });
                        hint.schedule.Execute(() => hint.style.visibility = Visibility.Hidden).StartingIn(1950);
                    }
                    else panel.schedule.Execute(() => PlayerPrefs.SetInt(key, 1)).StartingIn(1950);
                }
                var gains = Box(panel, "row gains");
                Icon(gains, "Veil");
                int loss = ui._session.Run.VeilLost;
                string veil = loss < 0 ? T("ui.result.veil", -loss) :
                    loss == 0 ? T("ui.result.intact") : T("ui.result.veil_lost", loss);
                Text(gains, veil, loss > 0 ? "red gainText" : "gold gainText");
                int income = ui._session.Run.Income;
                bool deferred = ui.State.Events.Pending != 0;
                if (!deferred || income != 0)
                {
                    Icon(gains, "Light");
                    string Income(int n) => n < 0 ? T("ui.result.net", n) : T("ui.result.lueurs_gained", n);
                    var lights = Text(gains, Income(income), "gold gainText");
                    ui.RewardCounter(lights, income, Mathf.Min(8, income), 1.2f, Income, () => skipped);
                }
                int xp = ui.State.HeroXp;
                if (xp > previousXp)
                {
                    var progress = Box(gains, "heroProgress");
                    Text(progress, T("ui.result.xp", xp - previousXp), "heroLevel");
                    var fill = Box(Box(progress, "heroTrack"), "heroFill");
                    ui.AnimateUi(fill, .62f, t =>
                    {
                        float value = Mathf.Lerp(previousXp, xp, t);
                        float part = value >= RunState.MaxHeroXp ? 1 : value % RunState.LevelCost / RunState.LevelCost;
                        fill.style.width = Length.Percent(100 * part);
                    }, skip: () => skipped);
                }
                if (deferred)
                {
                    int bonus = ui.State.Events.Loot + ui.State.Events.Bonus;
                    Text(panel, bonus > 0 ? T("ui.result.deferred", bonus) : T("ui.result.later"), "center wrap");
                }
                ShowLevel();
                ui.CombatReport(panel);
                ui._lesson = Preparation.ResultLesson(ui._lesson);
                if (ui._lesson == Lesson.Result) ui.Bubble(panel);
                if (ui.State.Phase == RunPhase.Preparation)
                {
                    Text(panel, string.IsNullOrEmpty(ui.State.DefeatCause)
                        ? T("ui.result.flavor." + outcome) : ui.State.DefeatCause, "detail");
                    if (result != CombatOutcome.Victory)
                        Text(panel, ui._session.Run.DefeatNextStep(), "gold center wrap");
                    var line = ui._session.Run.Engine.Plan[round];
                    if (line.Halt && result == CombatOutcome.Victory)
                        Text(panel, $"Grande halte · Prime de {line.Bonus} lueurs incluse · Relique au choix", "hint");
                    else if (ui.Player.RelicPending) Text(panel, T("ui.relic.reward"), "hint");
                    ui.Click(panel, T("ui.result.next", ui.State.Round), () =>
                    {
                        if (ui._lesson == Lesson.Result) ui.CompleteTutorial();
                        ui.EnterPreparation();
                    }, "primary");
                }
            }
        }
    }
}
