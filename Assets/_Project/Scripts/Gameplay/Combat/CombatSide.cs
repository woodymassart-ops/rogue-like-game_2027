namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Les deux camps d'un combat. Player désigne toujours le camp des joueurs.</summary>
    public enum CombatSide
    {
        Player = 0,
        Enemy = 1
    }

    /// <summary>Les deux rangs d'un camp (GDD §4.1). Front est prioritaire dans tous les départages.</summary>
    public enum BoardRow
    {
        Front = 0,
        Back = 1
    }
}
