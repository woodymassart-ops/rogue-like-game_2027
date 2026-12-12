using System;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Règles chiffrées du combat (immuables). Les valeurs par défaut sont celles de docs/BALANCE.md
    /// (§1.3 frise, §1.4 mana, §7 Silence), qui fait foi.
    /// </summary>
    public sealed class CombatSettings
    {
        public static readonly CombatSettings Default = new CombatSettings();

        public CombatSettings(
            int columns = 5,
            int referenceSpeed = 1,
            int basicActionCost = 120,
            int ultimateActionCost = 180,
            int manaPerBasicAttack = 10,
            int manaPerHitTaken = 5,
            int critDamagePercent = 150,
            int silenceStartTime = 300,
            int silenceInterval = 20,
            int silenceBaseDamage = 2,
            int silenceDamageStep = 2,
            int timeLimit = 500,
            int maxActions = 10000,
            bool defensiveWaitsForMana = false,
            int offRowAttackPenalty = 2, int minimumDelay = 1)
        {
            if (columns <= 0)
                throw new ArgumentOutOfRangeException(nameof(columns));
            if (referenceSpeed <= 0)
                throw new ArgumentOutOfRangeException(nameof(referenceSpeed));
            if (basicActionCost <= 0)
                throw new ArgumentOutOfRangeException(nameof(basicActionCost));
            if (ultimateActionCost <= 0)
                throw new ArgumentOutOfRangeException(nameof(ultimateActionCost));
            if (manaPerBasicAttack < 0)
                throw new ArgumentOutOfRangeException(nameof(manaPerBasicAttack));
            if (manaPerHitTaken < 0)
                throw new ArgumentOutOfRangeException(nameof(manaPerHitTaken));
            if (critDamagePercent < 100)
                throw new ArgumentOutOfRangeException(nameof(critDamagePercent), "A critical hit cannot deal less than a normal hit.");
            if (silenceStartTime < 0)
                throw new ArgumentOutOfRangeException(nameof(silenceStartTime));
            if (silenceInterval <= 0)
                throw new ArgumentOutOfRangeException(nameof(silenceInterval));
            if (silenceBaseDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(silenceBaseDamage));
            if (silenceDamageStep < 0)
                throw new ArgumentOutOfRangeException(nameof(silenceDamageStep));
            if (timeLimit <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeLimit));
            if (maxActions <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxActions));
            if (offRowAttackPenalty < 0)
                throw new ArgumentOutOfRangeException(nameof(offRowAttackPenalty));

            if (minimumDelay < 1) throw new ArgumentOutOfRangeException(nameof(minimumDelay));
            MinimumDelay = minimumDelay;
            Columns = columns;
            ReferenceSpeed = referenceSpeed;
            BasicActionCost = basicActionCost;
            UltimateActionCost = ultimateActionCost;
            ManaPerBasicAttack = manaPerBasicAttack;
            ManaPerHitTaken = manaPerHitTaken;
            CritDamagePercent = critDamagePercent;
            SilenceStartTime = silenceStartTime;
            SilenceInterval = silenceInterval;
            SilenceBaseDamage = silenceBaseDamage;
            SilenceDamageStep = silenceDamageStep;
            TimeLimit = timeLimit;
            MaxActions = maxActions;
            DefensiveWaitsForMana = defensiveWaitsForMana;
            OffRowAttackPenalty = offRowAttackPenalty;
        }

        /// <summary>Colonnes par rang et par camp (GDD §9.1 : 4 en solo).</summary>
        public int Columns { get; }
        public int MinimumDelay { get; }

        /// <summary>
        /// Facteur de vitesse : délai = coût × ReferenceSpeed / Speed (division entière, minimum 1 tic).
        /// Avec 1 (défaut), le coût est directement « 120 / V » de BALANCE §1.3.
        /// </summary>
        public int ReferenceSpeed { get; }

        /// <summary>Coût d'un Offensif, avant division par la vitesse (BALANCE : 120 → délai D = 120 / V).</summary>
        public int BasicActionCost { get; }

        /// <summary>Coût d'un Ultime (BALANCE : 180 → 180 / V = D + D / 2 pour les vitesses 3 à 6).</summary>
        public int UltimateActionCost { get; }

        /// <summary>Mana gagné après chaque Offensif, sauf valeur propre à l'unité.</summary>
        public int ManaPerBasicAttack { get; }

        /// <summary>Mana gagné par une unité qui survit à un coup d'une unité (pas du Silence), sauf valeur propre.</summary>
        public int ManaPerHitTaken { get; }

        /// <summary>Dégâts d'un coup critique, en pourcentage entier des dégâts avant armure.</summary>
        public int CritDamagePercent { get; }

        /// <summary>Instant (tics) de la première vague du Silence.</summary>
        public int SilenceStartTime { get; }

        /// <summary>Tics entre deux vagues du Silence.</summary>
        public int SilenceInterval { get; }

        /// <summary>Dégâts de la première vague, infligés à tous les combattants.</summary>
        public int SilenceBaseDamage { get; }

        /// <summary>Hausse des dégâts à chaque vague : vague n = base + pas × (n - 1).</summary>
        public int SilenceDamageStep { get; }

        /// <summary>
        /// Limite absolue en tics : si le prochain instant (action ou vague) est ≥ TimeLimit avec des unités
        /// des deux côtés, le combat est nul. Une action exactement à TimeLimit n'a pas lieu.
        /// </summary>
        public int TimeLimit { get; }

        /// <summary>Garde-fou contre une boucle infinie (nombre d'actions) ; s'il est atteint : nul, TimeLimit.</summary>
        public int MaxActions { get; }

        /// <summary>
        /// false (BALANCE §1.4) : un Défensif dont la condition se produit sans assez de mana est raté pour le combat.
        /// true (repli à tester) : il reste en attente jusqu'à avoir le mana.
        /// </summary>
        public bool DefensiveWaitsForMana { get; }

        /// <summary>
        /// Malus d'attaque des Offensifs d'une unité hors de son rang conseillé (BALANCE §1.5 : 2), attaque minimum 1.
        /// Sans effet sur les unités sans UnitDefinition.PreferredRow.
        /// </summary>
        public int OffRowAttackPenalty { get; }
    }
}
