using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/CombatSettingsData")]
    public sealed class CombatSettingsData : GameEntry
    {
        [field: SerializeField] public int Columns { get; private set; }
        [field: SerializeField] public int ReferenceSpeed { get; private set; }
        [field: SerializeField] public int BasicActionCost { get; private set; }
        [field: SerializeField] public int UltimateActionCost { get; private set; }
        [field: SerializeField] public int ManaPerBasicAttack { get; private set; }
        [field: SerializeField] public int ManaPerHitTaken { get; private set; }
        [field: SerializeField] public int CritDamagePercent { get; private set; }
        [field: SerializeField] public int SilenceStartTime { get; private set; }
        [field: SerializeField] public int SilenceInterval { get; private set; }
        [field: SerializeField] public int SilenceBaseDamage { get; private set; }
        [field: SerializeField] public int SilenceDamageStep { get; private set; }
        [field: SerializeField] public int TimeLimit { get; private set; }
        [field: SerializeField] public int MaxActions { get; private set; }
        [field: SerializeField] public bool DefensiveWaitsForMana { get; private set; }

        public void Configure(CombatSettings settings)
        {
            Identify("combat", "Combat");
            Columns = settings.Columns;
            ReferenceSpeed = settings.ReferenceSpeed;
            BasicActionCost = settings.BasicActionCost;
            UltimateActionCost = settings.UltimateActionCost;
            ManaPerBasicAttack = settings.ManaPerBasicAttack;
            ManaPerHitTaken = settings.ManaPerHitTaken;
            CritDamagePercent = settings.CritDamagePercent;
            SilenceStartTime = settings.SilenceStartTime;
            SilenceInterval = settings.SilenceInterval;
            SilenceBaseDamage = settings.SilenceBaseDamage;
            SilenceDamageStep = settings.SilenceDamageStep;
            TimeLimit = settings.TimeLimit;
            MaxActions = settings.MaxActions;
            DefensiveWaitsForMana = settings.DefensiveWaitsForMana;
        }

        protected override void CheckFields(List<string> errors, HashSet<GameEntry> path)
        {
            if (Columns <= 0 || ReferenceSpeed <= 0 || BasicActionCost <= 0 || UltimateActionCost <= 0)
                errors.Add($"{Id} : colonnes, vitesse et coûts doivent être positifs.");
            if (ManaPerBasicAttack < 0 || ManaPerHitTaken < 0) errors.Add($"{Id} : gain de mana négatif.");
            if (CritDamagePercent < 100) errors.Add($"{Id} : dégâts critiques inférieurs à 100 %.");
            if (SilenceStartTime < 0 || SilenceInterval <= 0 || TimeLimit <= 0 ||
                 SilenceBaseDamage < 0 || SilenceDamageStep < 0 || MaxActions <= 0)
                errors.Add($"{Id} : paramètres du Silence ou limite d’actions invalides.");
        }

        public CombatSettings ToDefinition()
        {
            RequireValid();
            return new CombatSettings(Columns, ReferenceSpeed, BasicActionCost, UltimateActionCost,
                ManaPerBasicAttack, ManaPerHitTaken, CritDamagePercent, SilenceStartTime, SilenceInterval,
                SilenceBaseDamage, SilenceDamageStep, TimeLimit, MaxActions, DefensiveWaitsForMana);
        }
    }
}
