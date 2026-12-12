using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    // Colonne des synergies à gauche du plateau (#045, à la TFT) : familles entamées triées par activité, compteur,
    // paliers en pastilles, info-bulle et unités illuminées au survol, animation et son quand un palier s'allume.
    // Les paliers et leurs effets viennent des SynergyData ; le comptage suit RunCombat.SynergyTiers.
    public sealed partial class PrototypeGameController
    {
        private VisualElement _synergyList;
        private readonly Dictionary<string, int> _synergyReached = new Dictionary<string, int>();
        private bool _synergyPrimed;

        private IEnumerable<SynergyData> Synergies => _database.Entries.OfType<SynergyData>();

        private List<UnitDefinition> DeployedDefinitions() =>
            Player.Units.Where(u => !u.OnBench).Select(u => _run.Engine.DefinitionOf(u, 0)).ToList();

        private static string FamilyIcon(SynergyData synergy) =>
            synergy.Races.Count > 0 ? "Rarity" : synergy.Element.ToString();

        /// <summary>Colonne de gauche : titre, familles, puis la graine et « Recommencer » en bas.</summary>
        private void Families(VisualElement main)
        {
            var column = Box(main, "families");
            Text(column, T("ui.synergy.title"), "muted familiesTitle");
            _synergyList = Box(column, "familyList");
            var seed = Box(column, "familySeed");
            SeedControls(seed);
        }

        private void RefreshSynergies()
        {
            if (_synergyList == null) return;
            _synergyList.Clear();
            _familyRows.Clear();
            _familyTips.Clear();
            var lines = SynergyView.Lines(Synergies, DeployedDefinitions());
            if (lines.Count == 0) Text(_synergyList, T("ui.synergy.empty"), "muted familyEmpty");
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
            var row = Box(_synergyList, line.Active ? "family active" : "family");
            _familyRows[line.Data] = row;
            var top = Box(row, "row familyTop");
            var crest = Box(top, "familyCrest");
            Icon(crest, FamilyIcon(line.Data));
            Text(top, $"{line.Count}/{line.Goal}", line.Active ? "gold familyCount" : "copy familyCount");
            var pips = Box(top, "row familyPips");
            for (int i = 0; i < line.Data.Tiers.Count; i++)
                Text(pips, line.Data.Tiers[i].Count.ToString(), i < line.Reached ? "familyPip lit" : "familyPip");
            Text(row, UiText.Name("synergy." + line.Data.Id + ".name", line.Data.DisplayName), "familyName");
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
            Text(heading, UiText.Name("synergy." + line.Data.Id + ".name", line.Data.DisplayName) + $"  {line.Count}/{line.Goal}", "gold");
            for (int i = 0; i < line.Data.Tiers.Count; i++)
            {
                var tier = line.Data.Tiers[i];
                Text(_tip, T("ui.synergy.tier", tier.Count, tier.Description), i < line.Reached ? "detail tierOn" : "detail tierOff");
            }
            if (line.Data.Races.Count > 0)
                Text(_tip, T("ui.synergy.races", string.Join(", ", line.Data.Races.Select(r => UiText.Name("race." + r, r.ToString())))), "detail");
            Text(_tip, T("ui.synergy.members", string.Join(", ", line.Members.Select(m => m.Name))), "detail");
            var waiting = Player.Units.Where(u => u.OnBench).Select(u => _run.Engine.DefinitionOf(u, 0))
                .Where(d => SynergyView.Progresses(line.Data, line.Members, d)).Select(d => d.Name).Distinct().ToList();
            if (waiting.Count > 0) Text(_tip, T("ui.synergy.bench", string.Join(", ", waiting)), "detail muted");
            Text(_tip, T("ui.synergy.distinct"), "detail muted");
        }

        /// <summary>Illumine les unités de la famille, au plateau comme au banc.</summary>
        private void LightFamily(SynergyData synergy, bool on)
        {
            foreach (var (unit, cell) in _unitCells)
                cell.EnableInClassList("family", on && SynergyView.Belongs(synergy, _run.Engine.DefinitionOf(unit, 0)));
        }

        private void Celebrate(SynergyLine line)
        {
            _audio.Play(Sound.UltReady);
            if (!_familyRows.TryGetValue(line.Data, out var row)) return;
            row.AddToClassList("pulse");
            if (_reduced)
            {
                row.schedule.Execute(() => row.RemoveFromClassList("pulse")).StartingIn(600);
                return;
            }
            float start = Time.unscaledTime;
            row.schedule.Execute(timer =>
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / .5f);
                // Pop avec dépassement, puis retour exact à l'échelle 1.
                float s = t >= 1 ? 1 : 1 + .1f * Mathf.Sin(t * Mathf.PI);
                row.style.scale = new Scale(new Vector3(s, s, 1));
                if (t >= 1) row.RemoveFromClassList("pulse");
            }).Every(16).Until(() => Time.unscaledTime - start > .52f);
        }

        /// <summary>Icônes de famille d'une carte de l'étal ; mises en évidence si l'unité ferait progresser la famille.</summary>
        private void FamilyBadges(VisualElement parent, UnitDefinition unit)
        {
            var deployed = DeployedDefinitions();
            bool any = false;
            foreach (var synergy in Synergies.Where(s => SynergyView.Belongs(s, unit)))
            {
                any = true;
                bool boost = SynergyView.Progresses(synergy, deployed, unit);
                var badge = Box(parent, boost ? "row familyBadge boost" : "row familyBadge");
                badge.pickingMode = PickingMode.Ignore;
                Icon(badge, FamilyIcon(synergy));
                if (boost) Text(badge, "+1", "boostText");
            }
            if (!any) Icon(parent, unit.Element.ToString());
        }
    }
}
