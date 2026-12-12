using System;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.PrototypeText;

namespace RogueLikeGame.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class PrototypeGameController : MonoBehaviour
    {
        [SerializeField] private GameDatabase _database;
        [SerializeField] private StyleSheet _styles;
        private SoloRun _run;
        private VisualElement _page;
        private RunUnit _selected;
        private Label _notice;
        private string _seed;
        public RunState State => _run?.State;
        private PlayerState Player => _run.Player;

        public void Configure(GameDatabase database, StyleSheet styles)
        {
            _database = database;
            _styles = styles;
        }

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(_styles);
            root.AddToClassList("night");
            SetupPage(root);
            CreateRun(17);
            Title();
        }

        private void Restart(ulong seed)
        {
            CreateRun(seed);
            Prepare();
        }

        private void CreateRun(ulong seed)
        {
            _seed = seed.ToString();
            _selected = null;
            _replay = null;
            _run = new SoloRun(PrototypeManor.CreateEngine(_database), seed,
                round => PrototypeManor.Enemies(_database, round));
        }

        private static T Add<T>(VisualElement parent, T child, string classes) where T : VisualElement
        {
            foreach (string name in classes.Split(' ')) child.AddToClassList(name);
            parent.Add(child);
            return child;
        }

        private static VisualElement Box(VisualElement parent, string classes) =>
            Add(parent, new VisualElement(), classes);
        private static Label Text(VisualElement parent, string text, string classes = "copy") =>
            Add(parent, new Label(text), classes);
        private static Button Click(VisualElement parent, string text, Action action, string classes = "grow") =>
            Add(parent, new Button(action) { text = text }, "action " + classes);

        private void SeedControls(VisualElement parent)
        {
            var row = Box(parent, "row controls");
            Text(row, "Graine", "muted");
            var input = Add(row, new TextField { value = _seed, maxLength = 20 }, "seed");
            input.RegisterValueChangedCallback(e => _seed = e.newValue);
            Click(row, "Recommencer", () =>
            {
                if (ulong.TryParse(input.value, out ulong value)) Restart(value);
                else _notice.text = "Graine invalide. Saisissez un entier positif ou nul.";
            });
        }

        private void Header()
        {
            ClearPage();
            var line = Box(_page, "row header");
            Text(line, "MANOIR DES HAUKKE", "title");
            Text(line, $"    Graine {State.Seed}", "small grow");
            Text(line, $"Round  {State.Round}       Rang  {Player.Rank}      ", "gold");
            Icon(line, "Veil");
            Text(line, $" Voile  {State.Veil}      ", "copy");
            Icon(line, "Light");
            Text(line, $" {Player.Lueurs} lueurs", "gold");
        }

        private void Send(Command command)
        {
            var result = _run.Send(command);
            if (!result.Success) { _notice.text = result.Error; return; }
            _selected = null;
            if (State.Phase == RunPhase.Combat) BeginReplay();
            else Prepare();
        }

        private UnitData DataFor(string id) => (UnitData)_database.FindById(id);
        private static string Stars(int stars) => stars > 1 ? "  " + new string('★', stars) : "";
        private void Badge(VisualElement parent, UnitDefinition unit, CombatReplay.Piece piece = null)
        {
            if (!Portrait(parent, unit.Id, piece))
                Text(parent, Initials(unit.Name), "badge");
        }

        private void Prepare()
        {
            Header();
            var main = Box(_page, "row main");
            var board = Box(main, "board");
            var wave = PrototypeManor.Wave(State.Round).ToArray();
            var tall = wave.Where(x => Frames(x.id)[0]?.rect.height > 64)
                .Select(x => (BoardRow?)x.row).FirstOrDefault();
            if (tall.HasValue) board.AddToClassList("compact");
            foreach (var rank in new[] { BoardRow.Back, BoardRow.Front })
            {
                var row = Rank(board, rank, true);
                if (rank == tall) row.AddToClassList("tall");
                for (int i = 0; i < 4; i++)
                {
                    var enemy = wave.FirstOrDefault(x => x.column == i && x.row == rank);
                    var cell = Box(row, "cell row enemy");
                    if (enemy.id == null) continue;
                    var unit = RunEngine.AtStars(DataFor(enemy.id).ToDefinition(), enemy.stars);
                    Badge(cell, unit);
                    Inspect(cell, unit);
                    Text(cell, $"{unit.Name}\n{unit.MaxHealth} PV · {unit.Attack} ATQ{Stars(enemy.stars)}", "small grow");
                }
            }
            if (!tall.HasValue) Text(board, "ENNEMIS     /     VOTRE ÉQUIPE", "divider");
            foreach (var rank in new[] { BoardRow.Front, BoardRow.Back })
            {
                var row = Rank(board, rank, false);
                for (int i = 0; i < 4; i++) Slot(row, rank, i, false);
            }
            if (!tall.HasValue) Text(board, "BANC", "muted");
            var bench = Box(board, "row bench");
            if (tall.HasValue) Text(bench, "Banc", "axis muted");
            for (int i = 0; i < RunEngine.BenchSize; i++) Slot(bench, BoardRow.Front, i, true);

            var side = Box(main, "sidebar grow");
            SeedControls(side);
            var (earth, abyss, goblins) = RunEngine.SynergyTiers(Player.Units.Where(u => !u.OnBench)
                .Select(u => DataFor(u.Id).ToDefinition()));
            Text(side, "SYNERGIES   /   PALIERS", "muted");
            Tier(side, "Earth", "Terre", earth, 4);
            Tier(side, "Void", "Néant", abyss, 3);
            Tier(side, "Rarity", "Peuple gobelin", goblins, 3);
            if (Player.RelicPending)
            {
                Text(side, "Choisissez une relique", "gold");
                foreach (Relic relic in Enum.GetValues(typeof(Relic)))
                    Click(side, RelicName(relic), () => Send(Command.ChooseRelic(0, State.Round, relic)), "choice");
            }
            else
            {
                if (_selected == null)
                    Text(side, "Cliquez sur une unité puis sur sa destination pour la déplacer ou échanger deux places.", "hint");
                else
                {
                    var def = RunEngine.AtStars(DataFor(_selected.Id).ToDefinition(), _selected.Stars);
                    Text(side, $"{def.Name}  ·  {ElementName(def.Element)}\n{def.MaxHealth} PV   {def.Attack} ATQ   {def.Armor} ARM   {def.Speed} VIT", "hint");
                    var actions = Box(side, "row controls");
                    Click(actions, $"Vendre (+{_run.Sale(_selected)})", () => Send(Command.Sell(0, State.Round, _selected.InstanceId)));
                    Click(actions, "Annuler", () => { _selected = null; Prepare(); });
                }
                if (Player.Relics.Count > 0)
                {
                    var bearer = Player.Units.Find(u => u.InstanceId == Player.RelicBearerId);
                    Text(side, RelicName(Player.Relics[0]) + " · " + (bearer == null ? "Libre" : DataFor(bearer.Id).DisplayName), "small");
                    if (_selected != null)
                        Click(side, "Équiper la sélection", () => Send(Command.EquipRelic(0, State.Round, _selected.InstanceId)), "choice");
                }
            }
            Box(side, "grow");
            _notice = Text(side, "", "error");
            Click(side, "Prêt", () => Send(Command.Ready(0, State.Round)), "primary");
            Shop();
            FocusFirst();
        }

        private string RelicName(Relic relic) => _database.FindById(relic switch
        {
            Relic.ControlSeal => "sceau", Relic.AbyssalOrb => "orbe", _ => "razolnilas"
        }).DisplayName;

        private static VisualElement Rank(VisualElement board, BoardRow rank, bool enemy)
        {
            var row = Box(board, "row rank");
            Text(row, rank == BoardRow.Front ? "Avant" : "Arrière", enemy ? "axis red" : "axis muted");
            return row;
        }

        private void Slot(VisualElement row, BoardRow rank, int column, bool bench)
        {
            var unit = Player.Units.Find(u => u.OnBench == bench && u.Column == column && (bench || u.Row == rank));
            var cell = Click(row, unit == null ? "+" : "", () =>
            {
                if (_selected != null && unit != _selected)
                    Send(Command.Move(0, State.Round, _selected.InstanceId, column, rank, bench));
                else
                {
                    _selected = unit == _selected ? null : unit;
                    Prepare();
                }
            }, "cell row");
            if (unit == null) return;
            var data = DataFor(unit.Id);
            if (unit == _selected) cell.AddToClassList("selected");
            var def = RunEngine.AtStars(data.ToDefinition(), unit.Stars);
            Inspect(cell, def, false, unit == _selected);
            Badge(cell, def);
            if (!bench) Text(cell, data.DisplayName + Stars(unit.Stars), "small grow");
            else Text(cell, Initials(data.DisplayName) + Stars(unit.Stars), "small grow");
        }

        private void Shop()
        {
            var bar = Box(_page, "row controls");
            Text(bar, "BOUTIQUE", "gold grow");
            Click(bar, "Relancer", () => Send(Command.Reroll(0, State.Round)), "refresh");
            Click(bar, $"Monter de rang ({Player.UpgradeCost})", () => Send(Command.LevelUpOutpost(0, State.Round)), "upgrade");
            var row = Box(_page, "row offers");
            for (int i = 0; i < Player.Offers.Length; i++)
            {
                int slot = i;
                string id = Player.Offers[i];
                var card = Box(row, "card grow");
                if (string.IsNullOrEmpty(id)) { Text(card, "Épuisé", "muted"); continue; }
                var data = DataFor(id);
                card.AddToClassList(data.Cost == 1 ? "common" : data.Cost == 2 ? "uncommon" : "rare");
                var heading = Box(card, "row heading");
                Inspect(heading, data.ToDefinition());
                Portrait(heading, id);
                var details = Box(heading, "grow");
                Text(details, data.DisplayName, "name");
                var tags = Offer(data.Race, data.Element, data.Cost).Split('\n');
                var element = Box(details, "row");
                Icon(element, data.Element.ToString());
                Text(element, tags[0], "tag");
                var price = Box(details, "row");
                Icon(price, "Rarity");
                Text(price, tags[1], "tag grow");
                Icon(price, "Light");
                Text(price, data.Cost.ToString(), "gold");
                var buttons = Box(card, "row controls");
                Click(buttons, "Acheter", () => Send(Command.Buy(0, State.Round, slot, id)));
                Click(buttons, Player.Locked[i] ? "Libérer" : "Garder",
                    () => Send(Command.ToggleLock(0, State.Round, slot)), Player.Locked[i] ? "grow selected" : "grow");
            }
        }
    }
}
