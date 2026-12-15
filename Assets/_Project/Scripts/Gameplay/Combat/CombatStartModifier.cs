using System;
using RogueLikeGame.Gameplay.Run;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Bonus de départ d'une unité placée, calculé par la couche run (synergies, reliques, passif d'Aurun) : le moteur
    /// ne calcule aucune synergie. Il vise la case de départ (camp, rang, colonne), qui doit être occupée. Plusieurs
    /// modificateurs sur la même case se cumulent. Ils sont appliqués au tic 0, après le placement, par case
    /// (camp, rang, colonne) puis dans l'ordre de la liste.
    /// </summary>
    public sealed class CombatStartModifier
    {
        public CombatStartModifier(CombatSide side, BoardRow row, int column,
            int shield = 0, int mana = 0, int attack = 0, int armor = 0, int maxHealth = 0,
            SkillDefinition onDeath = null, TargetRule? offensiveTargeting = null,
            IEnumerable<SkillEffect> offensiveExtraEffects = null,
            IEnumerable<(int instanceId, ItemEffects effects)> equipment = null, bool capStartingMana = false,
            Element bonusElement = Element.None)
        {
            if (side != CombatSide.Player && side != CombatSide.Enemy)
                throw new ArgumentOutOfRangeException(nameof(side));
            if (row != BoardRow.Front && row != BoardRow.Back)
                throw new ArgumentOutOfRangeException(nameof(row));
            if (shield < 0)
                throw new ArgumentOutOfRangeException(nameof(shield), "A starting shield cannot be negative.");
            if (mana < 0)
                throw new ArgumentOutOfRangeException(nameof(mana), "Starting mana cannot be negative.");
            if (maxHealth < 0)
                throw new ArgumentOutOfRangeException(nameof(maxHealth), "A max health bonus cannot be negative.");
            if (onDeath != null && onDeath.Trigger != SkillTrigger.OnDeath)
                throw new ArgumentException("The death skill must use the OnDeath trigger.", nameof(onDeath));

            var extras = new List<SkillEffect>();
            if (offensiveExtraEffects != null)
            {
                foreach (SkillEffect effect in offensiveExtraEffects)
                {
                    if (effect == null)
                        throw new ArgumentException("An extra effect cannot be null.", nameof(offensiveExtraEffects));
                    extras.Add(effect);
                }
            }

            CapStartingMana = capStartingMana;
            BonusElement = bonusElement;
            var sources = new List<(int, ItemEffects)>();
            if (equipment != null)
                sources.AddRange(equipment);
            Sources = sources.AsReadOnly();
            Side = side;
            Row = row;
            Column = column;
            Shield = shield;
            Mana = mana;
            Attack = attack;
            Armor = armor;
            MaxHealth = maxHealth;
            OnDeath = onDeath;
            OffensiveTargeting = offensiveTargeting;
            OffensiveExtraEffects = new ReadOnlyCollection<SkillEffect>(extras);
        }

        public IReadOnlyList<(int instanceId, ItemEffects effects)> Sources { get; }
        public bool CapStartingMana { get; }
        public Element BonusElement { get; }
        public CombatSide Side { get; }
        public BoardRow Row { get; }
        public int Column { get; }

        /// <summary>Bouclier de départ (cumulable avec les autres boucliers, dure tout le combat).</summary>
        public int Shield { get; }

        /// <summary>Mana de départ ajouté à UnitDefinition.StartingMana (plafonné à la jauge).</summary>
        public int Mana { get; }

        /// <summary>Attaque ajoutée pour tout le combat (signée ; minimum 1 sous malus).</summary>
        public int Attack { get; }

        /// <summary>Armure ajoutée pour tout le combat (signée ; minimum 0).</summary>
        public int Armor { get; }

        /// <summary>PV max ajoutés (l'unité commence à ses nouveaux PV max).</summary>
        public int MaxHealth { get; }

        /// <summary>Compétence à la mort ajoutée à celle de la définition (ex. Peuple gobelin : mana à tous les alliés).</summary>
        public SkillDefinition OnDeath { get; }

        /// <summary>Remplace le ciblage de l'Offensif (ex. Néant : EnemyBackRowFirst) ; le dernier modificateur de la case l'emporte.</summary>
        public TargetRule? OffensiveTargeting { get; }

        /// <summary>Effets ajoutés à la fin de l'Offensif (ex. Néant : ManaSteal(3)).</summary>
        public IReadOnlyList<SkillEffect> OffensiveExtraEffects { get; }
    }
}
