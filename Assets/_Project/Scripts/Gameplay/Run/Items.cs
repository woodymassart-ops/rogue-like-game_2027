using System;
using System.Collections.Generic;
using System.Linq;

namespace RogueLikeGame.Gameplay.Run
{
    public enum ItemSlot { Weapon, Adornment }
    public enum ItemRarity { Common, Relic, Starter, CommonEngine, RareEngine }
    public enum TiePriority { Normal, AgainstEnemies, Always }

    public enum ItemRule
    {
        None = 0,
        AlambicDart = 1,
        ReboundBell = 2,
        AegisHammer = 3,
        CastlingBoot = 4,
        LiveEmber = 5,
        OverdriveGear = 6,
        EchoPrism = 7,
        GoldenScale = 8,
        InkSiphon = 9,
        ChameleonSeal = 10
    }

    [Serializable]
    public struct ItemEffects
    {
        public int Attack, Health, Armor, Mana, OffensiveMana, FirstAdvance, Recovery, LowHealthMana;
        public string SpecialBearer;
        public int ExtraAttack;
        public bool NormalUltimate, HalfStun;
        public TiePriority Priority;
        public ItemRule Rule;

        public bool Valid => Attack >= 0 && Health >= 0 && Armor >= 0 && Mana >= 0 &&
            OffensiveMana >= 0 && FirstAdvance >= 0 && Recovery >= 0 && LowHealthMana >= 0 &&
            ExtraAttack >= 0 && (ExtraAttack == 0 || !string.IsNullOrWhiteSpace(SpecialBearer)) &&
            Enum.IsDefined(typeof(TiePriority), Priority) && Enum.IsDefined(typeof(ItemRule), Rule);
    }

    public sealed class ItemDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public ItemSlot Slot { get; }
        public ItemRarity Rarity { get; }
        public ItemEffects Effects { get; }

        public ItemDefinition(string id, string name, string description, ItemSlot slot, ItemEffects effects,
            ItemRarity rarity = ItemRarity.Common)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(description) || !Enum.IsDefined(typeof(ItemSlot), slot) ||
                !Enum.IsDefined(typeof(ItemRarity), rarity) || !effects.Valid)
                throw new ArgumentException("Objet invalide : " + id);
            Id = id;
            Name = name;
            Description = description;
            Slot = slot;
            Rarity = rarity;
            Effects = effects;
        }
    }

    [Serializable]
    public sealed class ItemInstance
    {
        public int InstanceId;
        public string Id;
        public ItemDefinition Definition => ManorItems.Find(Id);
    }

    // Ordre stable des trois premières entrées pour les commandes et sauvegardes v2.
    public static class ManorItems
    {
        public static IReadOnlyList<ItemDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            new ItemDefinition("razolnilas", "Razolnilas", "+3 Atq (+5 pour Thierry).", ItemSlot.Weapon,
                new ItemEffects { Attack = 3, SpecialBearer = "thierry", ExtraAttack = 2 }, ItemRarity.Relic),
            new ItemDefinition("sceau", "Sceau de contrôle", "+20 mana au départ. Devance les ennemis à égalité.",
                ItemSlot.Adornment, new ItemEffects { Mana = 20, Priority = TiePriority.AgainstEnemies }, ItemRarity.Relic),
            new ItemDefinition("orbe", "Orbe abyssale", "+20 PV. Sous la moitié des PV, +10 mana une fois.",
                ItemSlot.Adornment, new ItemEffects { Health = 20, LowHealthMana = 10 }, ItemRarity.Relic),
            new ItemDefinition("pion_duc", "Pion du duc", "Gagne les égalités. Premier tour avancé de 4 instants.",
                ItemSlot.Weapon, new ItemEffects { FirstAdvance = 4, Priority = TiePriority.Always }, ItemRarity.Relic),
            new ItemDefinition("lame", "Lame de chandelle", "+2 Atq et +5 mana par Offensif.",
                ItemSlot.Weapon, new ItemEffects { Attack = 2, OffensiveMana = 5 }),
            new ItemDefinition("eperon", "Éperon d’argent", "Attente réduite de 3 instants après chaque Offensif.",
                ItemSlot.Weapon, new ItemEffects { Recovery = 3 }),
            new ItemDefinition("encensoir", "Encensoir des veilles", "+30 mana au départ, jusqu’au maximum moins 10.",
                ItemSlot.Weapon, new ItemEffects { Mana = 30 }),
            new ItemDefinition("sablier", "Sablier du Veilleur", "Premier tour avancé de 12 instants, au plus la moitié du délai.",
                ItemSlot.Weapon, new ItemEffects { FirstAdvance = 12 }),
            new ItemDefinition("cotte", "Cotte de chapelle", "+25 PV et +1 armure.",
                ItemSlot.Adornment, new ItemEffects { Health = 25, Armor = 1 }),
            new ItemDefinition("mantille", "Mantille de veillée", "+10 PV. Étourdissements réduits de moitié.",
                ItemSlot.Adornment, new ItemEffects { Health = 10, HalfStun = true }),
            new ItemDefinition("cadran", "Cadran de minuit", "L’Ultime conserve le délai normal.",
                ItemSlot.Adornment, new ItemEffects { NormalUltimate = true }),
            new ItemDefinition("broche", "Broche du Faucon doré", "Aucun bonus propre.",
                ItemSlot.Adornment, default, ItemRarity.Starter),
            new ItemDefinition("plume", "Plume de l’Archiviste", "+3 Atq, +5 mana et délai réduit de 2 instants après chaque Offensif.",
                ItemSlot.Weapon, new ItemEffects { Attack = 3, OffensiveMana = 5, Recovery = 2 }, ItemRarity.Relic),
            new ItemDefinition("linceul", "Linceul des Haukke", "+35 PV, +2 armure. Étourdissements réduits de moitié.",
                ItemSlot.Adornment, new ItemEffects { Health = 35, Armor = 2, HalfStun = true }, ItemRarity.Relic),
            new ItemDefinition("dard", "Dard d’alambic", "Chaque Offensif pose 2 doses de Poison (3 actions). À 5 doses ou plus, applique Marque (+25 %, 2 actions).",
                ItemSlot.Weapon, new ItemEffects { Rule = ItemRule.AlambicDart }, ItemRarity.CommonEngine),
            new ItemDefinition("clochette", "Clochette de rebond", "À chaque mort d’un allié ou d’une invocation alliée, +15 mana et +2 Atq (max. 8).",
                ItemSlot.Adornment, new ItemEffects { Rule = ItemRule.ReboundBell }, ItemRarity.CommonEngine),
            new ItemDefinition("marteau_egide", "Marteau d’égide", "L’Offensif ajoute 50 % du bouclier actuel (max. +30). Les soins excédentaires deviennent du bouclier (max. +40).",
                ItemSlot.Weapon, new ItemEffects { Rule = ItemRule.AegisHammer }, ItemRarity.CommonEngine),
            new ItemDefinition("botte_roque", "Botte de roque", "Chaque déplacement en combat réapplique le terrain d’arrivée et donne +15 mana et +3 Atq (max. 5).",
                ItemSlot.Adornment, new ItemEffects { Rule = ItemRule.CastlingBoot }, ItemRarity.CommonEngine),
            new ItemDefinition("cendre_vive", "Cendre vive", "La Brûlure posée se cumule (jusqu’à 5 charges, max. 15) et ignore la moitié de l’armure.",
                ItemSlot.Adornment, new ItemEffects { Rule = ItemRule.LiveEmber }, ItemRarity.RareEngine),
            new ItemDefinition("rouage", "Rouage de survitesse", "Après l’Ultime, Hâte +30 % (2 actions) et avance de 4 instants le voisin de colonne.",
                ItemSlot.Weapon, new ItemEffects { Rule = ItemRule.OverdriveGear }, ItemRarity.RareEngine),
            new ItemDefinition("prisme_echo", "Prisme d’écho", "En assistant une Combinaison d’Ultime, +20 mana et duplique l’effet secondaire sur 1 voisin orthogonal.",
                ItemSlot.Adornment, new ItemEffects { Rule = ItemRule.EchoPrism }, ItemRarity.RareEngine),
            new ItemDefinition("balance_doree", "Balance dorée", "Au départ, +1 Atq et +3 PV par tranche de 6 lueurs (max. +8/+24). +1 lueur par ennemi achevé (max. +2).",
                ItemSlot.Adornment, new ItemEffects { Rule = ItemRule.GoldenScale }, ItemRarity.RareEngine),
            new ItemDefinition("siphon_encre", "Siphon d’encre", "50 % du mana volé ou drainé devient des dégâts directs (max. 30) et du bouclier sur le porteur.",
                ItemSlot.Weapon, new ItemEffects { Rule = ItemRule.InkSiphon }, ItemRarity.RareEngine),
            new ItemDefinition("cachet_cameleon", "Cachet de cire caméléon", "Compte aussi comme l’élément du voisin de colonne (sinon du héros) pour synergies et Combinaisons.",
                ItemSlot.Adornment, new ItemEffects { Rule = ItemRule.ChameleonSeal }, ItemRarity.RareEngine)
        });

        // Ordre de déblocage progressif des 10 objets moteurs (2 dès le début, puis runs/Archives et Menace).
        public static readonly string[] EngineIds =
        {
            "dard", "marteau_egide",
            "clochette", "botte_roque",
            "cendre_vive", "rouage",
            "prisme_echo", "balance_doree",
            "siphon_encre", "cachet_cameleon"
        };

        public static bool IsEngine(ItemRarity rarity) => rarity is ItemRarity.CommonEngine or ItemRarity.RareEngine;
        public static ItemDefinition Find(string id) => All.FirstOrDefault(x => x.Id == id);
    }
}
