using System;
namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Races du système D100 retenues par le GDD (§5.2). Les valeurs sont figées :
    /// elles peuvent être sérialisées, ne jamais renuméroter une entrée existante.
    /// La synergie « Peuple gobelin » regroupe Goblin et Hobgoblin (règle de synergie, pas de combat).
    /// </summary>
    public enum Race
    {
        None = 0,

        // Races du prototype (GDD §9.2).
        Human = 1,
        Dwarf = 2,
        Goblin = 3,
        Hobgoblin = 4,
        Wombrat = 5,
        Giant = 6,

        // Races en réserve (GDD §5.2), sans effet au prototype.
        Elf = 20,
        Gnome = 21,
        Spirit = 22,
        Lycanthrope = 23,
        Elemental = 24,
        Dragon = 25,
        Tiefling = 26,
        GoblinSpirit = 27
    }

    /// <summary>
    /// Familles qui mélangent les races (#103) : la liste d'identifiants fait foi pour le moteur, les données et l'affichage.
    /// </summary>
    public static class CombatFamilies
    {
        /// <summary>Atelier de Gromvir · Remontage.</summary>
        public static readonly string[] Atelier = { "herdoick", "peikko", "ipapip", "nalthevos", "porte", "canon", "virecric" };

        /// <summary>La Chope salée · Tournée.</summary>
        public static readonly string[] Chope = { "brok", "miguel", "tavernier", "ricksack", "taverniere", "mere-braisiere" };

        /// <summary>Reflets · Bis.</summary>
        public static readonly string[] Reflets = { "dorchadas", "dagslys", "miguel", "idole", "simplepaul", "faconneur", "yunnah", "enversiere", "ryujin", "gileon" };

        /// <summary>Gardiens du Labyrinthe · Détour.</summary>
        public static readonly string[] Labyrinthe = { "porte", "tronc", "harpie", "faconneur", "taverniere", "bibliothecaire", "canon", "maitre-brumes", "kelemis" };

        /// <summary>Ordre du Dernier Rempart · Relève.</summary>
        public static readonly string[] Ordre = { "haraald", "ricksack", "elena", "rayat", "toltaak", "simplepaul", "lysanne", "dalleva", "don-gabriel" };

        public static readonly string[] Prismatiques = { "idole", "dagslys", "ipapip", "faconneur" };
        public static readonly string[] Dormeur = { "simplepaul" };

        /// <summary>Relève : bouclier donné aux voisins du premier membre de l'Ordre frappé.</summary>
        public const int ReleveShield = 10;

        /// <summary>Remontage : mana donnée à l'allié placé devant un membre de l'Atelier.</summary>
        public const int RemontageMana = 25;

        /// <summary>Tournée : soin des voisins orthogonaux.</summary>
        public const int TourneeHeal = 9;

        // Les recrues homonymes conservent leurs listes du catalogue.
        public static string HeroClass(string id) => id switch
        {
            "auron" or "lysanne" => "ordre",
            "dagslys" or "dorchadas" => "reflets",
            "peikko" => "chope",
            "yunnah" => "reflets", // #171 : mage de l'eau
            _ => null
        };

        // Affiliations de famille uniquement. Les éléments des Ultimes restent inchangés.
        public static bool VoidMember(UnitDefinition u) => u.Element == Element.Void ||
            !u.Principal && (u.Id == "cultiste" || u.Id == "bibliothecaire");
        public static bool HaloMember(UnitDefinition u) => u.Element == Element.Celestial ||
            !u.Principal && (u.Id == "rayat" || u.Id == "elena");
        public static bool SpiritMember(UnitDefinition u) =>
            u.Race is Race.Spirit or Race.GoblinSpirit || u.Id == "idole";

        public static bool HeroHas(string family, UnitDefinition unit) =>
            family != null && (family == HeroClass(unit.Id) || family == unit.TalentFamily);

        public static bool Has(string[] family, UnitDefinition unit)
        {
            if (!unit.Principal) return Array.IndexOf(family, unit.Id) >= 0;
            return HeroHas(family == Atelier ? "atelier" : family == Chope ? "chope" :
                family == Reflets ? "reflets" : family == Labyrinthe ? "labyrinthe" :
                family == Ordre ? "ordre" : family == Prismatiques ? "prismatiques" : null, unit);
        }
    }
}
