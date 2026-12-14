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
}
