namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Les dix éléments du système D100 (GDD §4.5). Ils déterminent les synergies et les combinaisons d'Ultimes.
    /// le moteur de combat n'applique aucune table de forces et de faiblesses.
    /// Valeurs figées pour la sérialisation.
    /// </summary>
    public enum Element
    {
        None = 0,
        Earth = 1,
        Void = 2,
        Abyssal = 3,
        Celestial = 4,
        Crystallization = 5,
        Destruction = 6,
        Gravity = 7,
        Poison = 8,
        Nature = 9,
        Flame = 10
    }
}
