namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>Emplacement d'une compétence sur une unité (GDD §4.4).</summary>
    public enum SkillSlot
    {
        Offensive = 0,
        Defensive = 1,
        Ultimate = 2,

        /// <summary>Action périodique (UnitDefinition.Periodic), à la place de l'Offensif toutes les N actions.</summary>
        Periodic = 3,

        /// <summary>Compétence à la mort (UnitDefinition.OnDeath ou CombatStartModifier.OnDeath).</summary>
        OnDeath = 4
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
        AllyHealthAtOrBelow = 4,

        /// <summary>
        /// Défensif : un allié vivant orthogonalement adjacent (même rang ±1 colonne, ou autre rang même colonne ;
        /// l'unité elle-même exclue, invocations comprises) a ses PV ≤ fraction de ses PV max (même test).
        /// </summary>
        AdjacentAllyHealthAtOrBelow = 5,

        /// <summary>
        /// Défensif immédiat : testé pendant le coup qui mettrait l'unité à 0 PV (dégâts après armure ≥ bouclier + PV),
        /// avant que ce coup ne s'applique. Pour annuler le coup, la compétence contient SkillEffect.NegateNextHit.
        /// </summary>
        LethalHit = 6,

        /// <summary>
        /// Défensif immédiat : testé au premier coup d'une unité qui vise l'unité, avant qu'il ne s'applique
        /// (pour l'annuler : SkillEffect.NegateNextHit).
        /// </summary>
        FirstHitReceived = 7,

        /// <summary>
        /// Défensif immédiat : testé quand une Ultime du camp adverse compte l'unité parmi ses cibles, avant ses effets
        /// (pour les annuler sur l'unité : SkillEffect.NegateNextUltimate).
        /// </summary>
        FirstEnemyUltimate = 8,

        /// <summary>
        /// Action périodique (UnitDefinition.Periodic) : aux actions N, 2N, 3N… de l'unité (Ultimes comprises), à la place
        /// de l'Offensif. Si l'Ultime est prête, elle passe d'abord et l'action périodique attend l'action suivante.
        /// N = SkillDefinition.ActionInterval.
        /// </summary>
        EveryNthAction = 9,

        /// <summary>Compétence lancée à la mort de l'unité (le lanceur est l'unité morte, déjà retirée du plateau).</summary>
        OnDeath = 10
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
        SelfAndAdjacentAllies = 12,

        /// <summary>
        /// L'ennemi qui a le plus de mana (départage : colonne la plus à gauche, puis rang avant) ; si aucun n'a de mana,
        /// la cible « à distance ».
        /// </summary>
        EnemyHighestMana = 13,

        /// <summary>
        /// L'ennemi isolé (aucun allié vivant orthogonalement adjacent) qui a le moins de PV ; s'il n'y en a aucun,
        /// l'ennemi qui a le moins de PV (départages de EnemyLowestHealth).
        /// </summary>
        EnemyIsolated = 14,

        /// <summary>L'ennemi à la plus forte attaque actuelle (modificateurs compris ; départage : gauche, puis avant).</summary>
        EnemyHighestAttack = 15,

        /// <summary>L'allié (lanceur compris) qui a perdu le plus de PV (PVmax − PV ; départage : le plus proche).</summary>
        AllyMostHealthLost = 16,

        /// <summary>
        /// Le voisin de rang du lanceur (colonnes ±1) qui a perdu le plus de PV (départage : colonne la plus à gauche) ;
        /// à défaut, l'allié de l'autre rang dans sa colonne. Le lanceur est exclu (ajouter un effet de portée Self).
        /// </summary>
        AdjacentAllyMostHealthLost = 17,

        /// <summary>L'ennemi du rang arrière qui a le moins de PV ; si le rang arrière est vide, EnemyLowestHealth.</summary>
        EnemyBackRowLowestHealth = 18,

        /// <summary>L'allié (lanceur exclu) dont la définition a l'identifiant SkillDefinition.TargetUnitId, le plus proche.</summary>
        AllyWithUnitId = 19,

        /// <summary>
        /// Les deux rangs de la colonne de la cible « à distance » et de la colonne ennemie occupée la plus proche
        /// de celle-ci (départage : la plus à gauche).
        /// </summary>
        EnemyTwoColumns = 20,
        EnemyBehindShieldedFront = 21,
        EnemyFrontOnly = 22,
        EnemyRangedColumn = 23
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
        ManaSteal = 8,

        /// <summary>
        /// Modifie l'attaque de StatAmount (signé) pendant Flat tics (0 = jusqu'à la fin du combat). Cumulable, sauf
        /// StrongestOnly : seul le plus fort bonus et le plus fort malus de ce type comptent. Attaque minimum 1 sous malus.
        /// </summary>
        AttackBuff = 9,

        /// <summary>Modifie l'armure de StatAmount (signé) pendant Flat tics (0 = permanent) ; mêmes règles, armure minimum 0.</summary>
        ArmorBuff = 10,

        /// <summary>Provocation pendant Flat tics : les compétences ennemies à cible unique visent l'unité.</summary>
        Taunt = 11,

        /// <summary>
        /// Cache pendant Flat tics, ou jusqu'à la prochaine action de l'unité si Flat = 0 : les compétences ennemies à cible
        /// unique en choisissent une autre s'il en existe une ; les zones la touchent.
        /// </summary>
        Stealth = 12,

        /// <summary>
        /// Charme pendant Flat tics : l'unité ne peut plus être ciblée, ses Offensifs visent son propre camp (ciblage
        /// inversé), elle ne lance ni Défensif, ni Ultime, ni action périodique, et ne compte pour aucun camp en fin de combat.
        /// </summary>
        Charm = 13,

        /// <summary>Annule les Flat prochains coups d'unités reçus (pas de dégâts, pas de mana, pas de « coup reçu »).</summary>
        NegateNextHit = 14,

        /// <summary>Annule sur l'unité les effets de la prochaine Ultime adverse qui la cible.</summary>
        NegateNextUltimate = 15,

        /// <summary>Le lanceur échange sa case avec la première cible du même camp (Roque).</summary>
        SwapWithCaster = 16,

        Poison = 17,
        Burn = 18,
        Corruption = 19,
        Regeneration = 20,
        Bleed = 21,
        Haste = 22,
        Slow = 23,
        Mark = 24,
        SoulLink = 25,
        Mute = 26,
        Freeze = 27,
        FrostWard = 28
    }

    /// <summary>À qui s'applique un effet d'une compétence.</summary>
    public enum EffectScope
    {
        /// <summary>Aux cibles choisies par le ciblage de la compétence.</summary>
        Targets = 0,

        /// <summary>Au lanceur, quel que soit le ciblage.</summary>
        Self = 1,

        /// <summary>À la cible principale seulement (la première de la liste ; pour EnemySplash, la cible « à distance »).</summary>
        PrimaryTarget = 2,

        /// <summary>Aux cibles autres que la principale (voisines d'une zone).</summary>
        SecondaryTargets = 3,

        /// <summary>
        /// Aux alliés vivants et non charmés orthogonalement adjacents au lanceur (même rang ±1 colonne, autre rang même
        /// colonne), lanceur exclu, quel que soit le ciblage (Éveil « bouclier au voisin »).
        /// </summary>
        AdjacentAllies = 4,

        /// <summary>Cible ennemie de mêlée indépendante du ciblage allié de la compétence.</summary>
        MeleeEnemy = 5,
        OpeningAllies = 6,
        OpeningEnemies = 7,
        AlliedFront = 8,
        AlliedColumn = 9,
        SelfAndNeighbours = 10,
        FallenAllies = 11,
        DirectFront = 12,
        OtherFront = 13,
        HalfMana = 14,
        WhileShielded = 15
    }

    /// <summary>Caractéristique modifiée par un événement StatChanged.</summary>
    public enum UnitStat
    {
        Attack = 0,
        Armor = 1,
        MaxHealth = 2
    }

    /// <summary>Statut posé (StatusApplied) ou consommé (EffectNegated).</summary>
    public enum CombatStatus
    {
        Taunt = 0,
        Stealth = 1,
        Charm = 2,
        HitNegation = 3,
        UltimateWard = 4
    }

    /// <summary>Où une invocation apparaît.</summary>
    public enum SummonPlacement
    {
        /// <summary>Case libre la plus proche de la colonne du lanceur, dans son rang puis dans l'autre (comportement d'origine).</summary>
        NearCaster = 0,

        /// <summary>Case libre la plus à gauche du rang avant, sinon la plus à gauche du rang arrière.</summary>
        LeftmostFrontRow = 1
    }
}
