using System.Collections.Generic;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/ItemData")]
    public class ItemData : GameEntry
    {
        [SerializeField] private ItemSlot _slot;
        [SerializeField] private ItemRarity _rarity;
        [SerializeField] private ItemEffects _effects;
        [SerializeField] private string _description;

        public void Configure(ItemDefinition item)
        {
            Identify(item.Id, item.Name);
            _slot = item.Slot;
            _rarity = item.Rarity;
            _effects = item.Effects;
            _description = item.Description;
        }

        public virtual ItemDefinition ToDefinition()
        {
            RequireValid();
            return new ItemDefinition(Id, DisplayName, _description, _slot, _effects, _rarity);
        }

        protected override void CheckFields(List<string> errors, HashSet<GameEntry> path)
        {
            if (!Defined(_slot) || !Defined(_rarity) || !_effects.Valid || string.IsNullOrWhiteSpace(_description))
                errors.Add($"{Id} : emplacement, rareté, effet ou description invalide.");
        }
    }
}
