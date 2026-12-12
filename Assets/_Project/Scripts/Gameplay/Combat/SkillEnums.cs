namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Emplacement d'une compétence sur une unité (GDD §4.4).</summary>
    public enum SkillSlot
    {
        Offensive = 0,
        Defensive = 1,
        Ultimate = 2
    }

    /// <summary>Ce qui déclenche une compétence.</summary>
    public enum SkillTrigger
    {
        /// <summary>À chaque tour de l'unité (obligatoire pour l'Offensif).</summary>
        EveryTurn = 0,

        /// <summary>Au tour de l'unité, quand sa jauge de mana est pleine (obligatoire pour l'Ultime).</summary>
        ManaFull = 1,

        /// <summary>
        /// Défensif : PV de l'unité ≤ fraction de ses PV max, testé sans division :
        /// PV × ThresholdDenominator ≤ PVmax × ThresholdNumerator (« moitié » = 1/2, BALANCE §1.2).
        /// </summary>
        SelfHealthAtOrBelow = 2,

        /// <summary>Défensif : l'unité a reçu au moins un coup d'une unité (absorbé par un bouclier compris ; pas le Silence).</summary>
        FirstDamageTaken = 3,

        /// <summary>Défensif : un allié vivant (l'unité comprise) a ses PV ≤ fraction de ses PV max (même test).</summary>
        AllyHealthAtOrBelow = 4
    }

    /// <summary>
    /// Règles de ciblage fixes, sans hasard (GDD §4.2). La colonne c d'un camp fait face à la colonne c
    /// de l'autre. « Le plus proche » = plus petit écart de colonne avec le lanceur, puis colonne la plus
    /// à gauche (indice le plus petit), puis rang avant.
    /// </summary>
    public enum TargetRule
    {
        /// <summary>Le lanceur lui-même.</summary>
        Self = 0,

        /// <summary>Corps à corps : l'ennemi du rang avant le plus proche ; si le rang avant est vide, le rang arrière.</summary>
        EnemyMelee = 1,

        /// <summary>À distance : l'ennemi le plus proche, tous rangs confondus (colonne en face d'abord, rang avant d'abord).</summary>
        EnemyRanged = 2,

        /// <summary>Assassin : l'ennemi du rang arrière le plus proche ; si le rang arrière est vide, le rang avant.</summary>
        EnemyBackRowFirst = 3,

        /// <summary>L'ennemi qui a le moins de PV actuels, tous rangs (départage : colonne la plus à gauche, puis rang avant).</summary>
        EnemyLowestHealth = 4,

        /// <summary>Tout le rang avant ennemi ; s'il est vide, tout le rang arrière.</summary>
        EnemyFrontRow = 5,

        /// <summary>Les deux rangs de la colonne de la cible « à distance ».</summary>
        EnemyColumn = 6,

        /// <summary>La cible « à distance » et ses voisines orthogonales (même rang ±1 colonne, autre rang même colonne).</summary>
        EnemySplash = 7,

        /// <summary>Tous les ennemis.</summary>
        EnemyAll = 8,

        /// <summary>L'allié (lanceur compris) au plus faible pourcentage de PV (départage : le plus proche).</summary>
        AllyMostWounded = 9,

        /// <summary>Tous les alliés, lanceur compris.</summary>
        AllyAll = 10,

        /// <summary>Tout le rang avant allié (peut être vide).</summary>
        AllyFrontRow = 11,

        /// <summary>Le lanceur et ses voisins de rang (colonnes ±1, même rang).</summary>
        SelfAndAdjacentAllies = 12
    }

    /// <summary>Le petit ensemble d'effets dont sont faites toutes les compétences.</summary>
    public enum EffectKind
    {
        /// <summary>Dégâts = Attaque × Percent / 100 + Flat, réduits par l'armure, absorbés d'abord par le bouclier.</summary>
        Damage = 0,

        /// <summary>Soin = Attaque × Percent / 100 + Flat, plafonné aux PV max.</summary>
        Heal = 1,

        /// <summary>Bouclier = Attaque × Percent / 100 + Flat, cumulable, dure tout le combat.</summary>
        Shield = 2,

        /// <summary>Étourdit : ajoute Flat tics à l'instant de la prochaine action de la cible (cumulable, BALANCE §1.3).</summary>
        Stun = 3,

        /// <summary>Donne Flat points de mana (plafonné à la jauge).</summary>
        ManaGain = 4,

        /// <summary>Retire Flat points de mana (plancher à 0).</summary>
        ManaDrain = 5,

        /// <summary>Fait passer la cible dans l'autre rang de sa colonne (échange avec l'occupant s'il y en a un).</summary>
        SwapRows = 6,

        /// <summary>Invoque SummonUnit sur une case libre du camp du lanceur.</summary>
        Summon = 7,

        /// <summary>Vol de mana : la cible perd min(Flat, son mana), le lanceur gagne autant (plafonné à sa jauge, BALANCE §1.4).</summary>
        ManaSteal = 8
    }

    /// <summary>À qui s'applique un effet d'une compétence.</summary>
    public enum EffectScope
    {
        /// <summary>Aux cibles choisies par le ciblage de la compétence.</summary>
        Targets = 0,

        /// <summary>Au lanceur, quel que soit le ciblage.</summary>
        Self = 1
    }
}
