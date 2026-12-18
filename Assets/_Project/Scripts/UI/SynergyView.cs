using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.UI
{
    /// <summary>Une famille sur la colonne des synergies : unités distinctes posées, paliers atteints.</summary>
    public sealed class SynergyLine
    {
        public SynergyData Data { get; }
        public int Count { get; }
        /// <summary>Nombre de paliers atteints (0 = entamée seulement).</summary>
        public int Reached { get; }
        public IReadOnlyList<UnitDefinition> Members { get; }
        // Une boussole peut doubler le bonus d’une seule pierre.
        public int StonePoints => Count - Members.Count;
        public string Contribution => UiText.T("ui.synergy.source",
            UiText.T(Members.Count == 1 ? "ui.synergy.single" : "ui.synergy.units", Members.Count),
            UiText.T(StonePoints == 1 ? "ui.synergy.stone" : "ui.synergy.stones", StonePoints));
        public bool Active => Reached > 0;
        public bool Maxed => Reached == Data.Tiers.Count;
        /// <summary>Palier visé : le prochain, ou le dernier quand tout est atteint.</summary>
        public int Goal => Data.Tiers[Maxed ? Data.Tiers.Count - 1 : Reached].Count;

        public SynergyLine(SynergyData data, IReadOnlyList<UnitDefinition> members, int extra = 0)
        {
            Data = data;
            Members = members;
            Count = members.Count + (data.Id == "dormeur" ? 0 : extra);
            Reached = data.Tiers.Count(t => Count >= t.Count);
        }
    }

    /// <summary>
    /// Lecture des synergies pour l'affichage, à partir des données (SynergyData) : une unité compte une fois par
    /// identifiant, sur le plateau seulement, comme dans RunCombat.SynergyTiers.
    /// </summary>
    public static class SynergyView
    {
        public static bool Belongs(SynergyData synergy, UnitDefinition unit) =>
            synergy.Id == "neant" ? CombatFamilies.VoidMember(unit) :
            synergy.Id == "celeste" ? CombatFamilies.HaloMember(unit) :
            synergy.Id == "esprits" ? CombatFamilies.SpiritMember(unit) :
            synergy.Units.Count > 0 ? (unit.Principal ? CombatFamilies.HeroHas(synergy.Id, unit) : synergy.Units.Contains(unit.Id)) :
            synergy.Races.Count > 0 ? synergy.Races.Contains(unit.Race) : synergy.Element != Element.None && unit.Element == synergy.Element;

        private static List<UnitDefinition> Distinct(IEnumerable<UnitDefinition> units) =>
            units.GroupBy(u => u.Id).Select(g => g.First()).ToList();

        /// <summary>Familles entamées (au moins une unité), les actives d'abord, puis par nombre d'unités.</summary>
        public static List<SynergyLine> Lines(IEnumerable<SynergyData> synergies, IEnumerable<UnitDefinition> deployed,
            IEnumerable<UnitDefinition> runeMembers = null)
        {
            var units = Distinct(deployed);
            return synergies.Select((s, i) => (line: new SynergyLine(s, units.Where(u => Belongs(s, u)).ToList(),
                runeMembers?.Count(u => Belongs(s, u)) ?? 0), i))
                .Where(x => x.line.Count > 0)
                .OrderByDescending(x => x.line.Reached).ThenByDescending(x => x.line.Count).ThenBy(x => x.i)
                .Select(x => x.line).ToList();
        }

        /// <summary>Poser cette unité ferait-il progresser la famille (nouvel identifiant, palier final non atteint) ?</summary>
        public static bool Progresses(SynergyData synergy, IEnumerable<UnitDefinition> deployed, UnitDefinition candidate)
        {
            if (!Belongs(synergy, candidate)) return false;
            var units = Distinct(deployed);
            if (units.Any(u => u.Id == candidate.Id)) return false;
            int top = synergy.Tiers.Count == 0 ? 0 : synergy.Tiers[synergy.Tiers.Count - 1].Count;
            return units.Count(u => Belongs(synergy, u)) < top;
        }
    }
}
