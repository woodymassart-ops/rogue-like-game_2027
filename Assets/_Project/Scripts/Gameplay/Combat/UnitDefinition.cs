using System;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Définition immuable d'une unité pour le combat (statistiques entières et trois compétences).
    /// Les données de jeu (ScriptableObjects de RogueLikeGame.Data) seront converties vers ce type.
    /// </summary>
    public sealed class UnitDefinition
    {
        public UnitDefinition(string id, string name, Race race, Element element,
            int maxHealth, int attack, int speed,
            int armor = 0, int maxMana = 0, int startingMana = 0, int critChancePercent = 0,
            SkillDefinition offensive = null, SkillDefinition defensive = null, SkillDefinition ultimate = null,
            int? manaPerAttack = null, int? manaPerHitTaken = null,
            BoardRow? preferredRow = null, SkillDefinition periodic = null, SkillDefinition onDeath = null,
            int stars = 1, AwakeningDefinition awakening = null,
            SkillDefinition phaseTwo = null, int phaseThreshold = 50, bool principal = false, string talentFamily = null, int? range = null)
        {
            Principal = principal;
            TalentFamily = talentFamily;
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("A unit needs an id.", nameof(id));
            if (maxHealth <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxHealth), "Max health must be positive.");
            if (attack < 0)
                throw new ArgumentOutOfRangeException(nameof(attack), "Attack cannot be negative.");
            if (speed <= 0)
                throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be positive.");
            if (armor < 0)
                throw new ArgumentOutOfRangeException(nameof(armor), "Armor cannot be negative.");
            if (maxMana < 0)
                throw new ArgumentOutOfRangeException(nameof(maxMana), "Max mana cannot be negative.");
            if (startingMana < 0 || startingMana > maxMana)
                throw new ArgumentOutOfRangeException(nameof(startingMana), "Starting mana must be in [0, maxMana].");
            if (critChancePercent < 0 || critChancePercent > 100)
                throw new ArgumentOutOfRangeException(nameof(critChancePercent), "Crit chance must be in [0, 100].");

            offensive = offensive ?? SkillDefinition.BasicMeleeAttack;
            if (offensive.Trigger != SkillTrigger.EveryTurn)
                throw new ArgumentException("The offensive skill must use the EveryTurn trigger.", nameof(offensive));
            if (defensive != null && !defensive.IsReaction)
                throw new ArgumentException("The defensive skill must use a reaction trigger.", nameof(defensive));
            if (ultimate != null && ultimate.Trigger != SkillTrigger.ManaFull)
                throw new ArgumentException("The ultimate skill must use the ManaFull trigger.", nameof(ultimate));
            if (ultimate != null && maxMana == 0)
                throw new ArgumentException("A unit with an ultimate needs a mana gauge.", nameof(ultimate));
            if (defensive != null && defensive.ManaCost > maxMana)
                throw new ArgumentException("The defensive costs more mana than the gauge can hold.", nameof(defensive));
            if (manaPerAttack < 0)
                throw new ArgumentOutOfRangeException(nameof(manaPerAttack), "Mana per attack cannot be negative.");
            if (manaPerHitTaken < 0)
                throw new ArgumentOutOfRangeException(nameof(manaPerHitTaken), "Mana per hit taken cannot be negative.");
            if (preferredRow.HasValue && preferredRow.Value != BoardRow.Front && preferredRow.Value != BoardRow.Back)
                throw new ArgumentOutOfRangeException(nameof(preferredRow));
            if (periodic != null && periodic.Trigger != SkillTrigger.EveryNthAction)
                throw new ArgumentException("The periodic skill must use the EveryNthAction trigger.", nameof(periodic));
            if (stars < 1 || stars > 3)
                throw new ArgumentOutOfRangeException(nameof(stars), "Stars must be in [1, 3].");
            if (onDeath != null && onDeath.Trigger != SkillTrigger.OnDeath)
                throw new ArgumentException("The death skill must use the OnDeath trigger.", nameof(onDeath));

            if (phaseTwo != null && (ultimate == null || phaseTwo.Trigger != SkillTrigger.ManaFull ||
                phaseThreshold < 1 || phaseThreshold >= 100))
                throw new ArgumentException("Invalid second phase.", nameof(phaseTwo));
            PhaseTwo = phaseTwo;
            PhaseThreshold = phaseThreshold;
            Id = id;
            Name = string.IsNullOrEmpty(name) ? id : name;
            Race = race;
            Element = element;
            MaxHealth = maxHealth;
            Attack = attack;
            Speed = speed;
            Armor = armor;
            MaxMana = maxMana;
            StartingMana = startingMana;
            CritChancePercent = critChancePercent;
            Offensive = offensive;
            if (range <= 0) throw new ArgumentOutOfRangeException(nameof(range));
            _range = range;
            Defensive = defensive;
            Ultimate = ultimate;
            ManaPerAttack = manaPerAttack;
            ManaPerHitTaken = manaPerHitTaken;
            PreferredRow = preferredRow;
            Periodic = periodic;
            OnDeath = onDeath;
            Stars = stars;
            Awakening = awakening;
        }

        /// <summary>Famille du palier 3, reconstruite depuis l’arbre à chaque préparation.</summary>
        public string TalentFamily { get; }
        public bool Principal { get; }
        /// <summary>Identifiant stable (clé de données), distinct du nom affiché.</summary>
        public string Id { get; }

        /// <summary>Étoiles de fusion (1 à 3), pour l'affichage (socle, frise) ; les statistiques sont déjà multipliées.</summary>
        public int Stars { get; }

        /// <summary>Éveil choisi (★★ ou ★★★), déjà appliqué aux compétences ; null sinon. Pour l'affichage.</summary>
        public AwakeningDefinition Awakening { get; }
        public string Name { get; }
        public Race Race { get; }
        public Element Element { get; }
        public int MaxHealth { get; }
        public int Attack { get; }

        /// <summary>
        /// Vitesse V : délai d'une action = coût × ReferenceSpeed / V, en division entière. Avec les réglages
        /// par défaut (BALANCE §1.3) : Offensif 120 / V (V = 3, 4, 5, 6 → 40, 30, 24, 20), Ultime 180 / V.
        /// </summary>
        public int Speed { get; }

        private readonly int? _range;

        /// <summary>Portée de l'Offensif en hexagones. Les sorts ont leur propre ciblage.</summary>
        public int Range => _range ?? (PreferredRow != BoardRow.Back &&
            (PreferredRow == BoardRow.Front || Id == "orsolf-ombre" ||
             Offensive.Targeting is TargetRule.EnemyMelee or TargetRule.EnemyFrontRow)
            ? (Id is "auron" or "thierry" ? 2 : 1)
            : (Id is "archer" or "rayat" or "canon" ? 4 : 3));

        /// <summary>Réduction fixe de chaque coup reçu d'une unité (un coup inflige toujours au moins 1).</summary>
        public int Armor { get; }

        /// <summary>Taille de la jauge ; l'Ultime part quand elle est pleine. 0 = pas de jauge.</summary>
        public int MaxMana { get; }
        public int StartingMana { get; }

        /// <summary>
        /// Chance de coup critique en pourcentage entier, tirée sur le sous-flux « combat/crit ».
        /// 0 au prototype (BALANCE §1.1 : aucun hasard en combat) ; aucun tirage n'a lieu quand elle vaut 0.
        /// </summary>
        public int CritChancePercent { get; }

        public SkillDefinition Offensive { get; }
        public SkillDefinition Defensive { get; }
        public SkillDefinition Ultimate { get; }
        public SkillDefinition PhaseTwo { get; }
        public int PhaseThreshold { get; }

        /// <summary>Mana gagné après chaque Offensif ; null = CombatSettings.ManaPerBasicAttack.</summary>
        public int? ManaPerAttack { get; }

        /// <summary>Mana gagné par coup reçu d'une unité ; null = CombatSettings.ManaPerHitTaken (élites et gardiens : 2).</summary>
        public int? ManaPerHitTaken { get; }

        /// <summary>
        /// Rang conseillé (BALANCE §1.5) ; null = aucun. Hors de ce rang (rang actuel, après échanges éventuels),
        /// les Offensifs perdent CombatSettings.OffRowAttackPenalty d'attaque (minimum 1) ; les autres compétences non.
        /// </summary>
        public BoardRow? PreferredRow { get; }

        /// <summary>Action périodique (déclencheur EveryNthAction), par exemple le Coup du roi ; null = aucune.</summary>
        public SkillDefinition Periodic { get; }

        /// <summary>Compétence lancée à la mort (déclencheur OnDeath), par exemple la division des slimes ; null = aucune.</summary>
        public SkillDefinition OnDeath { get; }

        /// <summary>Copie avec d'autres compétences principales et un autre mana de départ.</summary>
        internal UnitDefinition With(SkillDefinition offensive, SkillDefinition defensive, SkillDefinition ultimate,
            int startingMana)
        {
            return new UnitDefinition(Id, Name, Race, Element, MaxHealth, Attack, Speed, Armor, MaxMana, startingMana,
                CritChancePercent, offensive, defensive, ultimate, ManaPerAttack, ManaPerHitTaken, PreferredRow,
                Periodic, OnDeath, Stars, Awakening, PhaseTwo, PhaseThreshold, Principal, TalentFamily, _range);
        }

        /// <summary>Copie marquée pour l'affichage avec ses étoiles et son Éveil.</summary>
        internal UnitDefinition WithRank(int stars, AwakeningDefinition awakening)
        {
            return new UnitDefinition(Id, Name, Race, Element, MaxHealth, Attack, Speed, Armor, MaxMana, StartingMana,
                CritChancePercent, Offensive, Defensive, Ultimate, ManaPerAttack, ManaPerHitTaken, PreferredRow,
                Periodic, OnDeath, stars, awakening, PhaseTwo, PhaseThreshold, Principal, TalentFamily, _range);
        }
    }
}
