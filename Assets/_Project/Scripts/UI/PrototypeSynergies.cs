using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    // Rail des synergies à gauche du plateau : familles entamées triées par activité, compteur,
    // paliers en pastilles, info-bulle et unités illuminées au survol, animation et son quand un palier s'allume.
    // Les paliers et leurs effets viennent des SynergyData ; le comptage suit RunCombat.SynergyTiers.
    public sealed partial class PrototypeGameController
    {
        private VisualElement _synergyList;
        private readonly Dictionary<string, int> _synergyReached = new Dictionary<string, int>();
        private bool _synergyPrimed;

        private IEnumerable<SynergyData> Synergies => _database.Entries.OfType<SynergyData>();

        private List<UnitDefinition> DeployedDefinitions()
        {
            var list = new List<UnitDefinition>();
            for (int owner = 0; owner < State.Players.Length; owner++)
            {
                foreach (var u in State.Players[owner].Units)
                {
                    if (u.OnBench) continue;
                    var def = _session.Run.Engine.PreparedDefinition(State, u, owner);
                    list.Add(def);
                    var borrowed = _session.Run.Engine.BorrowedElement(State, u, owner);
                    if (borrowed != Element.None && borrowed != def.Element)
                        list.Add(new UnitDefinition(def.Id + "#cam-" + (int)borrowed, def.Name, Race.None, borrowed,
                            def.MaxHealth, def.Attack, def.Speed, def.Armor, def.MaxMana, def.StartingMana,
                            def.CritChancePercent, def.Offensive, def.Defensive, def.Ultimate));
                }
            }
            return list;
        }

        private List<UnitDefinition> RuneMembers()
        {
            var cells = _session.Run.Engine.TerrainFor(State);
            var list = new List<UnitDefinition>();
            for (int owner = 0; owner < State.Players.Length; owner++)
            {
                int mult = State.Players[owner].ExpeditionRelics.Contains(ExpeditionRelic.SurveyorCompass) ? 2 : 1;
                foreach (var u in State.Players[owner].Units)
                {
                    if (u.OnBench || !cells.Any(t => t.Side == CombatSide.Player && t.Kind == TerrainKind.Rune &&
                        t.Row == u.Row && t.Column == u.Column)) continue;
                    var def = _session.Run.Engine.PreparedDefinition(State, u, owner);
                    var borrowed = _session.Run.Engine.BorrowedElement(State, u, owner);
                    for (int k = 0; k < mult; k++)
                    {
                        list.Add(def);
                        if (borrowed != Element.None && borrowed != def.Element)
                            list.Add(new UnitDefinition(def.Id + "#cam-" + (int)borrowed, def.Name, Race.None, borrowed,
                                def.MaxHealth, def.Attack, def.Speed, def.Armor, def.MaxMana, def.StartingMana,
                                def.CritChancePercent, def.Offensive, def.Defensive, def.Ultimate));
                    }
                }
            }
            return list;
        }

        private List<string> TeamChanges(Command command)
        {
            var changes = new List<string>();
            if (State.Players.Length != 2 || !_session.Run.Engine.PreviewTeam(State, command, out var before, out var after))
                return changes;
            var oldLines = SynergyView.Lines(Synergies, before.Deployed, before.RuneMembers);
            var newLines = SynergyView.Lines(Synergies, after.Deployed, after.RuneMembers);
            foreach (var family in Synergies)
            {
                int previous = oldLines.Find(l => l.Data == family)?.Reached ?? 0;
                int next = newLines.Find(l => l.Data == family)?.Reached ?? 0;
                if (previous == next) continue;
                int Tier(int n) => n == 0 ? 0 : family.Tiers[n - 1].Count;
                changes.Add($"{family.DisplayName}  {Tier(previous)} → {Tier(next)}  ·  " +
                    (next == 0 ? "Bonus perdu" : family.Tiers[next - 1].Description));
            }

            string Member(int id)
            {
                int owner = System.Array.FindIndex(State.Players, p => p.Units.Any(u => u.InstanceId == id));
                var unit = State.Players[owner].Units.Find(u => u.InstanceId == id);
                string name = DataFor(unit.Id).DisplayName;
                return owner == Me ? name : name + " (allié)";
            }
            void Compare(RunEngine.TeamPreview from, RunEngine.TeamPreview to, string label)
            {
                foreach (var link in from.Coverage.Except(to.Coverage))
                {
                    string effect = link.effect switch
                    {
                        EffectKind.Haste => $"+{link.flat} % VIT",
                        EffectKind.Regeneration => $"+{link.flat} PV par action",
                        EffectKind.Heal => $"soin {link.flat} PV",
                        EffectKind.Shield => $"bouclier {link.flat}",
                        EffectKind.NegateNextUltimate => "protection ultime",
                        _ => "zone"
                    };
                    string verb = link.effect switch
                    {
                        EffectKind.Haste => "accélère",
                        EffectKind.Heal or EffectKind.Regeneration => "soigne",
                        EffectKind.Shield or EffectKind.NegateNextUltimate => "protège",
                        _ => "couvre"
                    };
                    changes.Add($"{label} {Member(link.source)} {verb} {Member(link.target)} : {effect}" +
                        (link.conditional ? " si ciblé" : ""));
                }
            }
            Compare(before, after, "Perdu ·");
            Compare(after, before, "Gain ·");
            return changes;
        }

        private void ShowChanges(VisualElement modal, List<string> changes)
        {
            VisualElement list = changes.Count <= 4 ? Box(modal, "teamChanges shortList") :
                Add(modal, new ScrollView(ScrollViewMode.Vertical), "teamChanges");
            foreach (string change in changes) Text(list, change, "detail");
        }

        public static string FamilyIcon(SynergyData synergy) => synergy.Id switch
        {
            "atelier" => "Sword",
            "chope" => "Rest",
            "gobelins" => "PlanTreasure",
            "esprits" => "Night",
            "labyrinthe" => "PlanMystery",
            "ordre" => "Shield",
            "reflets" => "Mana",
            "prismatiques" => "Light",
            "dormeur" => "Veil",
            "veille" => "Nature",
            "flambee" => "Flame",
            "cran" => "PlanCombat",
            "tain" => "Rare",
            "sonnerie" => "PlanRest",
            "claveau" => "PlanVigil",
            "pitons" => "Abyssal",
            "pegase" => "Heart",
            _ => synergy.Element.ToString()
        };

        private void Families(VisualElement main)
        {
            var rail = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Auto };
            _synergyList = Add(main, rail, "rail");
            ScrollOnFocus(rail);
        }

        private void RefreshSynergies()
        {
            if (_synergyList == null) return;
            _synergyList.Clear();
            _familyRows.Clear();
            _familyTips.Clear();
            var lines = SynergyView.Lines(Synergies, DeployedDefinitions(), RuneMembers());
            foreach (var line in lines) Family(line);
            // Palier qui s'allume : petite animation et son (pas au premier affichage d'une partie).
            foreach (var synergy in Synergies)
            {
                var line = lines.Find(l => l.Data == synergy);
                int reached = line?.Reached ?? 0;
                _synergyReached.TryGetValue(synergy.Id, out int before);
                _synergyReached[synergy.Id] = reached;
                if (_synergyPrimed && reached > before && line != null) Celebrate(line);
            }
            _synergyPrimed = true;
        }

        private readonly Dictionary<SynergyData, VisualElement> _familyRows = new Dictionary<SynergyData, VisualElement>();
        private readonly Dictionary<SynergyData, System.Action> _familyTips = new Dictionary<SynergyData, System.Action>();

        private void Family(SynergyLine line)
        {
            var row = Add(_synergyList, HudControls.Synergy("", line.Count, line.Goal, line.Reached, null, line.Data.Tiers.Count), "railBadge");
            row.clicked += () => _audio.Play(Sound.UiClick);
            row.EnableInClassList("nearTier", !line.Maxed && line.Goal == line.Count + 1);
            _familyRows[line.Data] = row;
            row.ElementAt(0).RemoveFromHierarchy();
            Icon(row, FamilyIcon(line.Data));
            row.Q<Image>()?.SendToBack();
            if (line.Members.Any(m => m.Principal))
            {
                var star = Glyph(row, PrototypeGlyphs.Star, 1);
                star.style.position = Position.Absolute;
                star.style.top = star.style.right = 2;
            }
            foreach (var item in row.Query<VisualElement>().ToList()) item.pickingMode = PickingMode.Ignore;
            row.pickingMode = PickingMode.Position;
            _familyTips[line.Data] = Tooltip(row, true, false, () => FamilyTip(line));
            void Light(bool on) => LightFamily(line.Data, on);
            row.RegisterCallback<PointerEnterEvent>(_ => Light(true));
            row.RegisterCallback<PointerLeaveEvent>(_ => Light(false));
            row.RegisterCallback<FocusInEvent>(_ => Light(true));
            row.RegisterCallback<FocusOutEvent>(_ => Light(false));
        }

        private void FamilyTip(SynergyLine line)
        {
            var heading = Box(_tip, "row");
            Icon(heading, FamilyIcon(line.Data));
            Text(heading, UiText.Name("synergy." + line.Data.Id + ".name", line.Data.DisplayName) + $"  {line.Count}/{line.Goal}", "gold grow wrap");
            if (line.Data.Id == "prismatiques")
            {
                int colors = SynergyView.Lines(Synergies, DeployedDefinitions(), RuneMembers())
                    .Count(x => x.Active && x.Data != line.Data);
                Text(_tip, T("ui.synergy.colors", System.Math.Min(6, colors)), "detail");
            }
            if (line.StonePoints > 0) Text(_tip, line.Contribution, "detail wrap");
            // Effet courant et prochain objectif avant le rappel des autres paliers.
            foreach (int i in Enumerable.Range(0, line.Data.Tiers.Count)
                .OrderBy(i => i == line.Reached - 1 ? 0 : i == line.Reached ? 1 : 2))
            {
                var tier = line.Data.Tiers[i];
                string description = T("ui.synergy.tier", tier.Count, tier.Description);
                if (i == line.Reached - 1) Text(_tip, T("ui.synergy.active", description), "detail wrap tierOn");
                else if (i == line.Reached) Text(_tip, T("ui.synergy.target", description), "detail wrap gold");
                else Text(_tip, description, i < line.Reached ? "detail wrap tierOn" : "detail wrap muted");
            }
            if (line.Data.Races.Count > 0)
                Text(_tip, T("ui.synergy.races", string.Join(", ", line.Data.Races.Select(r => UiText.Name("race." + r, r.ToString())))), "detail");
            Text(_tip, T("ui.synergy.members", string.Join(", ", line.Members.Select(m =>
                !m.Principal ? m.Name : m.Name + (m.TalentFamily == line.Data.Id ? " ★ talent" : " ★ héros")))), "detail");
            var waiting = Player.Units.Where(u => u.OnBench).Select(u => _session.Run.Engine.PreparedDefinition(State, u, Me))
                .Where(d => SynergyView.Progresses(line.Data, line.Members, d)).Select(d => d.Name).Distinct().ToList();
            if (waiting.Count > 0) Text(_tip, T("ui.synergy.bench", string.Join(", ", waiting)), "detail muted");
            Text(_tip, T("ui.synergy.distinct"), "detail muted");
        }

        /// <summary>Illumine les unités de la famille, au plateau comme au banc.</summary>
        private void LightFamily(SynergyData synergy, bool on)
        {
            foreach (var (unit, cell) in _unitCells)
                cell.EnableInClassList("family", on && SynergyView.Belongs(synergy, _session.Run.Engine.PreparedDefinition(State, unit, Me)));
            foreach (var tile in _allyTiles.Where(t => t.Unit != null && !_session.Run.OwnsSlot(t.Column)))
                tile.Cell.EnableInClassList("family", on && SynergyView.Belongs(synergy, _session.Run.Engine.PreparedDefinition(State, tile.Unit, _session.Run.SlotOwner(tile.Column))));
        }

        private void Celebrate(SynergyLine line)
        {
            _audio.Play(Sound.FamilyTier);
            if (!_familyRows.TryGetValue(line.Data, out var row)) return;
            row.AddToClassList("pulse");
            if (_reduced)
            {
                row.schedule.Execute(() => row.RemoveFromClassList("pulse")).StartingIn(600);
                return;
            }
            float start = Time.unscaledTime;
            ScheduleGuarded(row, () =>
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / .5f);
                // Pop avec dépassement, puis retour exact à l'échelle 1.
                float s = t >= 1 ? 1 : 1 + .1f * Mathf.Sin(t * Mathf.PI);
                var scale = new Scale(new Vector3(s, s, 1));
                if (!row.style.scale.value.Equals(scale)) row.style.scale = scale;
                if (t >= 1) row.RemoveFromClassList("pulse");
            }).Every(16).Until(() => Time.unscaledTime - start > .52f);
        }

        // Une promesse conditionnelle : c’est la pose, et non l’achat, qui active un palier.
        private IEnumerable<(SynergyData family, int threshold)> DeploymentBonuses(UnitDefinition unit)
        {
            var deployed = DeployedDefinitions();
            var runes = RuneMembers();
            foreach (var family in Synergies.Where(s => SynergyView.Progresses(s, deployed, unit)))
            {
                int count = deployed.Where(u => SynergyView.Belongs(family, u)).Select(u => u.Id).Distinct().Count();
                if (!family.IsPersonal) count += runes.Count(u => SynergyView.Belongs(family, u));
                if (family.Tiers.Any(t => t.Count == count + 1))
                    yield return (family, count + 1);
            }
        }
    }
}
