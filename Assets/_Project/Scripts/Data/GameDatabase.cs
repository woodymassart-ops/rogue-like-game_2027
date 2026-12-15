using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/GameDatabase")]
    public sealed class GameDatabase : ScriptableObject
    {
        [field: SerializeField] public CombatSettingsData Settings { get; private set; }

        [SerializeField] private List<GameEntry> _entries = new List<GameEntry>();
        public IReadOnlyList<GameEntry> Entries => _entries;

        public void Configure(CombatSettingsData settings, IEnumerable<GameEntry> entries)
        {
            Settings = settings;
            _entries = new List<GameEntry>(entries);
        }

        public GameEntry FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            if (Settings != null && Settings.Id == id) return Settings;
            return _entries.Find(entry => entry != null && entry.Id == id);
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var registered = new HashSet<GameEntry>(_entries);
            void CheckReference(GameEntry owner, GameEntry reference)
            {
                if (reference != null && !registered.Contains(reference))
                    errors.Add($"{owner.Id} : référence hors base ({reference.Id}).");
            }

            if (Settings == null) errors.Add("Réglages de combat absents.");
            else
            {
                errors.AddRange(Settings.Validate());
                ids.Add(Settings.Id);
            }
            foreach (var entry in _entries)
            {
                if (entry == null)
                {
                    errors.Add("Entrée absente dans la base.");
                    continue;
                }
                if (!ids.Add(entry.Id)) errors.Add($"Identifiant en double : {entry.Id}.");
                errors.AddRange(entry.Validate());
                if (entry is UnitData unit)
                {
                    CheckReference(unit, unit.Offensive);
                    CheckReference(unit, unit.Defensive);
                    CheckReference(unit, unit.Ultimate);
                    CheckReference(unit, unit.PhaseTwo);
                    CheckReference(unit, unit.Periodic);
                    CheckReference(unit, unit.OnDeath);
                }
                if (entry is SkillData skill)
                    foreach (var effect in skill.Effects)
                        CheckReference(skill, effect?.SummonUnit);
                if (entry is RelicData relic) CheckReference(relic, relic.SpecialBearer);
            }
            return errors;
        }
    }
}
