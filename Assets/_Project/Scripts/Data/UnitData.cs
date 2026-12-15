using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [CreateAssetMenu(menuName = "Rogue Like Game/UnitData")]
    public sealed class UnitData : GameEntry
    {
        [field: SerializeField] public Race Race { get; private set; }
        [field: SerializeField] public Element Element { get; private set; }
        [field: SerializeField] public int Cost { get; private set; }
        [field: SerializeField] public BoardRow RecommendedRow { get; private set; }
        [field: SerializeField] public int MaxHealth { get; private set; }
        [field: SerializeField] public int Attack { get; private set; }
        [field: SerializeField] public int Armor { get; private set; }
        [field: SerializeField] public int Speed { get; private set; }
        [field: SerializeField] public int MaxMana { get; private set; }
        [field: SerializeField] public int StartingMana { get; private set; }
        // Unity ne sérialise pas int? ; -1 conserve la valeur globale du combat.
        [field: SerializeField] public int ManaPerAttack { get; private set; } = -1;
        [field: SerializeField] public int ManaPerHitTaken { get; private set; } = -1;
        [field: SerializeField] public int CritChancePercent { get; private set; }
        [field: SerializeField] public SkillData Offensive { get; private set; }
        [field: SerializeField] public SkillData Defensive { get; private set; }
        [field: SerializeField] public SkillData Ultimate { get; private set; }

        [field: SerializeField] public SkillData Periodic { get; private set; }
        [field: SerializeField] public SkillData OnDeath { get; private set; }

        [field: SerializeField] public SkillData PhaseTwo { get; private set; }
        [field: SerializeField] public int PhaseThreshold { get; private set; } = 50;

        // Le coût est aussi le niveau de rareté. Zéro désigne une unité hors boutique.
        public void Configure(string id, string displayName, Race race, Element element, int cost,
            BoardRow row, int health, int attack, int armor, int speed, int maxMana, SkillData offensive,
            SkillData defensive = null, SkillData ultimate = null, int startingMana = 0, int critChancePercent = 0,
            int manaPerAttack = -1, int manaPerHitTaken = -1, SkillData periodic = null, SkillData onDeath = null,
            SkillData phaseTwo = null, int phaseThreshold = 50)
        {
            Identify(id, displayName);
            Race = race;
            Element = element;
            Cost = cost;
            RecommendedRow = row;
            MaxHealth = health;
            Attack = attack;
            Armor = armor;
            Speed = speed;
            MaxMana = maxMana;
            StartingMana = startingMana;
            ManaPerAttack = manaPerAttack;
            ManaPerHitTaken = manaPerHitTaken;
            CritChancePercent = critChancePercent;
            Offensive = offensive;
            Defensive = defensive;
            Ultimate = ultimate;
            Periodic = periodic;
            OnDeath = onDeath;
            PhaseTwo = phaseTwo;
            PhaseThreshold = phaseThreshold;
        }

        protected override void CheckFields(List<string> errors, HashSet<GameEntry> path)
        {
            if (!Defined(Race) || !Defined(Element) || !Defined(RecommendedRow))
                errors.Add($"{Id} : race, élément ou rang inconnu.");
            if (Cost < 0 || Cost > 5) errors.Add($"{Id} : coût hors de 0 à 5.");
            if (MaxHealth <= 0) errors.Add($"{Id} : PV non positifs.");
            if (Speed <= 0) errors.Add($"{Id} : vitesse non positive.");
            if (Attack < 0 || Armor < 0) errors.Add($"{Id} : attaque ou armure négative.");
            if (ManaPerAttack < -1 || ManaPerHitTaken < -1) errors.Add($"{Id} : gain de mana invalide.");
            if (StartingMana < 0 || StartingMana > MaxMana) errors.Add($"{Id} : mana initial ou maximal invalide.");
            if (CritChancePercent < 0 || CritChancePercent > 100) errors.Add($"{Id} : critique hors de 0 à 100 %.");
            if (Offensive == null || Offensive.Trigger != SkillTrigger.EveryTurn || Offensive.IsDescriptionOnly)
                errors.Add($"{Id} : offensif absent ou incompatible.");
            if (Cost > 0 && (Defensive == null || Ultimate == null))
                errors.Add($"{Id} : une recrue doit avoir trois compétences.");
            if (Defensive != null && (Defensive.ManaCost > MaxMana ||
                Defensive.Trigger == SkillTrigger.EveryTurn || Defensive.Trigger == SkillTrigger.ManaFull))
                errors.Add($"{Id} : défensif incompatible ou trop coûteux.");
            if (Ultimate != null && (Ultimate.Trigger != SkillTrigger.ManaFull || MaxMana <= 0))
                errors.Add($"{Id} : ultime incompatible ou sans jauge.");
            if (PhaseTwo != null && (Ultimate == null || PhaseTwo.Trigger != SkillTrigger.ManaFull ||
                PhaseTwo.IsDescriptionOnly || PhaseThreshold < 1 || PhaseThreshold >= 100))
                errors.Add($"{Id} : seconde phase incompatible ou seuil hors de 1 à 99 %.");
            foreach (var skill in new[] { Offensive, Defensive, Ultimate, Periodic, OnDeath, PhaseTwo })
                if (skill != null) skill.Check(errors, path);
        }

        public UnitDefinition ToDefinition() => ToDefinition(false);

        public UnitDefinition ToDefinition(bool principal)
        {
            RequireValid();
            return new UnitDefinition(Id, DisplayName, Race, Element, MaxHealth, Attack, Speed,
                Armor, MaxMana, StartingMana, CritChancePercent, Offensive.ToDefinition(),
                Defensive == null ? null : Defensive.ToDefinition(), Ultimate == null ? null : Ultimate.ToDefinition(),
                ManaPerAttack == -1 ? null : ManaPerAttack, ManaPerHitTaken == -1 ? null : ManaPerHitTaken,
                periodic: Periodic == null ? null : Periodic.ToDefinition(),
                onDeath: OnDeath == null ? null : OnDeath.ToDefinition(),
                phaseTwo: PhaseTwo == null ? null : PhaseTwo.ToDefinition(), phaseThreshold: PhaseThreshold, principal: principal);
        }
    }
}
