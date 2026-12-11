using System;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Règles chiffrées du combat (immuables). Les valeurs par défaut sont provisoires :
    /// les chiffres définitifs reviennent au balance-designer (docs/BALANCE.md).
    /// </summary>
    public sealed class CombatSettings
    {
        public static readonly CombatSettings Default = new CombatSettings();

        public CombatSettings(
            int columns = 4,
            int referenceSpeed = 100,
            int basicActionCost = 100,
            int ultimateActionCost = 150,
            int manaPerBasicAttack = 10,
            int manaPerHitTaken = 5,
            int critDamagePercent = 150,
            int silenceAfterActions = 100,
            int silenceBaseDamage = 5,
            int silenceDamageStep = 5,
            int maxActions = 300)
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
            if (silenceAfterActions < 0)
                throw new ArgumentOutOfRangeException(nameof(silenceAfterActions));
            if (silenceBaseDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(silenceBaseDamage));
            if (silenceDamageStep < 0)
                throw new ArgumentOutOfRangeException(nameof(silenceDamageStep));
            if (maxActions <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxActions));

            Columns = columns;
            ReferenceSpeed = referenceSpeed;
            BasicActionCost = basicActionCost;
            UltimateActionCost = ultimateActionCost;
            ManaPerBasicAttack = manaPerBasicAttack;
            ManaPerHitTaken = manaPerHitTaken;
            CritDamagePercent = critDamagePercent;
            SilenceAfterActions = silenceAfterActions;
            SilenceBaseDamage = silenceBaseDamage;
            SilenceDamageStep = silenceDamageStep;
            MaxActions = maxActions;
        }

        /// <summary>Colonnes par rang et par camp (GDD §9.1 : 4 en solo).</summary>
        public int Columns { get; }

        /// <summary>Vitesse pour laquelle le délai d'une action est égal à son coût.</summary>
        public int ReferenceSpeed { get; }

        /// <summary>Coût en temps d'un Offensif ou d'un tour passé (étourdi).</summary>
        public int BasicActionCost { get; }

        /// <summary>Coût en temps d'un Ultime (GDD §4.3 : plus long qu'une attaque).</summary>
        public int UltimateActionCost { get; }

        /// <summary>Mana gagné par le lanceur après chaque Offensif.</summary>
        public int ManaPerBasicAttack { get; }

        /// <summary>Mana gagné par une unité qui survit à un coup d'une unité (pas du Silence).</summary>
        public int ManaPerHitTaken { get; }

        /// <summary>Dégâts d'un coup critique, en pourcentage entier des dégâts avant armure.</summary>
        public int CritDamagePercent { get; }

        /// <summary>Nombre d'actions avant que le Silence tombe ; il frappe dès l'action suivante.</summary>
        public int SilenceAfterActions { get; }

        /// <summary>Dégâts du premier coup du Silence, infligés à tous les combattants.</summary>
        public int SilenceBaseDamage { get; }

        /// <summary>Hausse des dégâts du Silence à chaque action suivante.</summary>
        public int SilenceDamageStep { get; }

        /// <summary>Limite absolue : si les deux camps tiennent encore après cette action, le combat est nul.</summary>
        public int MaxActions { get; }
    }
}
