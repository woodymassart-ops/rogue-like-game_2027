using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/SynergyData")]
    public sealed class SynergyData : GameEntry
    {
        [field: SerializeField] public Element Element { get; private set; }

        [Serializable]
        public sealed class Tier
        {
            [field: SerializeField] public int Count { get; private set; }
            [field: SerializeField] public string Description { get; private set; }

            public Tier(int count, string description)
            {
                Count = count;
                Description = description;
            }
        }

        [SerializeField] private Race[] _races = Array.Empty<Race>();
        [SerializeField] private Tier[] _tiers = Array.Empty<Tier>();
        [SerializeField] private string[] _units = Array.Empty<string>();
        public IReadOnlyList<Race> Races => _races;

        /// <summary>Famille définie par identifiants d'unités (CombatFamilies), quand elle mélange les races.</summary>
        public IReadOnlyList<string> Units => _units;
        public bool IsPersonal => _tiers.Length == 1 && _tiers[0].Count == 1;
        public IReadOnlyList<Tier> Tiers => _tiers;

        public void Configure(string id, string displayName, Element element, Tier[] tiers, params Race[] races)
        {
            Identify(id, displayName);
            Element = element;
            _tiers = tiers;
            _races = races;
            _units = Array.Empty<string>();
        }

        public void Configure(string id, string displayName, Tier[] tiers, string[] units)
        {
            Configure(id, displayName, Element.None, tiers);
            _units = units;
        }

        protected override void CheckFields(List<string> errors, HashSet<GameEntry> path)
        {
            if (!Defined(Element) || (Element == Element.None) != (_races.Length > 0 || _units.Length > 0) ||
                Array.Exists(_races, race => !Defined(race) || race == Race.None))
                errors.Add($"{Id} : choisir un élément ou un groupe de races.");
            if (_tiers.Length == 0) errors.Add($"{Id} : aucun palier.");
            int previous = 0;
            foreach (var tier in _tiers)
            {
                if (tier == null || tier.Count <= previous || string.IsNullOrWhiteSpace(tier.Description))
                    errors.Add($"{Id} : paliers non croissants ou effet absent.");
                else previous = tier.Count;
            }
        }
    }
}
