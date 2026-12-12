using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/RelicData")]
    public sealed class RelicData : ItemData
    {
        [field: SerializeField] public int AttackBonus { get; private set; }
        [field: SerializeField] public int HealthBonus { get; private set; }
        [field: SerializeField] public int StartingManaBonus { get; private set; }
        [field: SerializeField] public UnitData SpecialBearer { get; private set; }
        [field: SerializeField] public int ExtraAttack { get; private set; }
        [field: SerializeField] public bool StarterOnly { get; private set; }

        public void Configure(string id, string displayName, int attack = 0, int health = 0, int mana = 0,
            UnitData specialBearer = null, int extraAttack = 0, bool starterOnly = false)
        {
            Identify(id, displayName);
            AttackBonus = attack;
            HealthBonus = health;
            StartingManaBonus = mana;
            SpecialBearer = specialBearer;
            ExtraAttack = extraAttack;
            StarterOnly = starterOnly;
        }

        // Conserve les champs sérialisés des assets du générateur v2.
        public override ItemDefinition ToDefinition()
        {
            RequireValid();
            var template = ManorItems.Find(Id);
            var effects = template?.Effects ?? default;
            effects.Attack = AttackBonus;
            effects.ExtraAttack = ExtraAttack;
            effects.SpecialBearer = SpecialBearer?.Id;
            effects.Health = HealthBonus;
            effects.Mana = StartingManaBonus;
            return new ItemDefinition(Id, DisplayName, template?.Description ?? DisplayName,
                template?.Slot ?? ItemSlot.Adornment, effects, StarterOnly ? ItemRarity.Starter : ItemRarity.Relic);
        }

        protected override void CheckFields(List<string> errors, HashSet<GameEntry> path)
        {
            if (AttackBonus < 0 || HealthBonus < 0 || StartingManaBonus < 0 || ExtraAttack < 0)
                errors.Add($"{Id} : bonus négatif.");
            if (ExtraAttack > 0 && SpecialBearer == null) errors.Add($"{Id} : porteur spécial absent.");
        }
    }
}
