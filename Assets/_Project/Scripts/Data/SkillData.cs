using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/SkillData")]
    public sealed class SkillData : GameEntry
    {
        [field: SerializeField] public SkillTrigger Trigger { get; private set; }
        [field: SerializeField] public TargetRule Targeting { get; private set; }
        [field: SerializeField] public int ManaCost { get; private set; }
        [field: SerializeField] public int ThresholdNumerator { get; private set; }
        [field: SerializeField] public int ThresholdDenominator { get; private set; }
        [field: SerializeField] public string Limitations { get; private set; }

        [SerializeField] private List<SkillEffectData> _effects = new List<SkillEffectData>();
        public IReadOnlyList<SkillEffectData> Effects => _effects;
        [field: SerializeField] public bool IsDescriptionOnly { get; private set; }

        [SerializeField] private int _interval;

        public void Configure(string id, string displayName, SkillTrigger trigger, TargetRule targeting,
            IEnumerable<SkillEffectData> effects, int manaCost = 0, int thresholdNumerator = 0, int thresholdDenominator = 0,
            string limitations = "", bool descriptionOnly = false, int interval = 0)
        {
            Identify(id, displayName);
            Trigger = trigger;
            _interval = interval;
            Targeting = targeting;
            _effects = new List<SkillEffectData>(effects);
            ManaCost = manaCost;
            ThresholdNumerator = thresholdNumerator;
            ThresholdDenominator = thresholdDenominator;
            Limitations = limitations;
            IsDescriptionOnly = descriptionOnly;
        }

        protected override void CheckFields(List<string> errors, HashSet<GameEntry> path)
        {
            if (!Defined(Trigger) || !Defined(Targeting)) errors.Add($"{Id} : déclencheur ou cible inconnus.");
            bool health = Trigger == SkillTrigger.SelfHealthAtOrBelow || Trigger == SkillTrigger.AllyHealthAtOrBelow
                || Trigger == SkillTrigger.AdjacentAllyHealthAtOrBelow;
            if (health ? ThresholdNumerator <= 0 || ThresholdNumerator > ThresholdDenominator
                       : ThresholdNumerator != 0 || ThresholdDenominator != 0)
                errors.Add($"{Id} : seuil de PV incompatible avec le déclencheur.");
            if (ManaCost < 0 || (ManaCost != 0 && (Trigger == SkillTrigger.EveryTurn || Trigger == SkillTrigger.ManaFull)))
                errors.Add($"{Id} : coût de mana invalide (réactions uniquement).");
            if (_effects.Count == 0 && !IsDescriptionOnly) errors.Add($"{Id} : aucun effet.");
            if (IsDescriptionOnly && (_effects.Count != 0 || string.IsNullOrWhiteSpace(Limitations)))
                errors.Add($"{Id} : une compétence descriptive exige une règle écrite et aucun effet moteur.");
            foreach (var effect in _effects)
                if (effect == null) errors.Add($"{Id} : effet absent.");
                else effect.Check(Id, errors, path);
        }

        // Une règle entièrement hors moteur reste consultable, sans consommer d’action ni de mana.
        public SkillDefinition ToDefinition()
        {
            RequireValid();
            if (IsDescriptionOnly) return null;
            return new SkillDefinition(DisplayName, Trigger, Targeting,
                _effects.ConvertAll(effect => effect.ToDefinition()), ManaCost, ThresholdNumerator, ThresholdDenominator, _interval);
        }
    }
}
