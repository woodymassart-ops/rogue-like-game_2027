using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Entrées complètes et validées d'un combat : placement des deux camps, règles et source d'aléatoire.
    /// Mêmes entrées ⇒ même combat, octet pour octet.
    /// </summary>
    public sealed class CombatSetup
    {
        /// <summary>Crée la source d'aléatoire avec new Pcg32(seed, 0).</summary>
        public CombatSetup(IEnumerable<UnitPlacement> placements, ulong seed, CombatSettings settings = null)
            : this(placements, new Pcg32(seed, 0), settings)
        {
        }

        /// <summary>
        /// La source n'est jamais tirée : le moteur n'en dérive que des sous-flux (Fork("combat/...")),
        /// indépendants de sa position. Côté run, passer par exemple runRng.Fork("combat/round-3").
        /// </summary>
        public CombatSetup(IEnumerable<UnitPlacement> placements, Pcg32 random, CombatSettings settings = null)
        {
            if (placements == null)
                throw new ArgumentNullException(nameof(placements));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            Settings = settings ?? CombatSettings.Default;
            RandomState = random.GetState();

            var copy = new List<UnitPlacement>(placements);
            var occupied = new bool[2, 2, Settings.Columns];
            int playerCount = 0;
            int enemyCount = 0;
            foreach (UnitPlacement placement in copy)
            {
                if (placement == null)
                    throw new ArgumentException("A placement cannot be null.", nameof(placements));
                if (placement.Column < 0 || placement.Column >= Settings.Columns)
                    throw new ArgumentException($"Column {placement.Column} is outside [0, {Settings.Columns}).", nameof(placements));

                int side = (int)placement.Side;
                int row = (int)placement.Row;
                if (occupied[side, row, placement.Column])
                    throw new ArgumentException(
                        $"Two units share the cell {placement.Side} {placement.Row} {placement.Column}.", nameof(placements));
                occupied[side, row, placement.Column] = true;

                if (placement.Side == CombatSide.Player)
                    playerCount++;
                else
                    enemyCount++;
            }

            if (playerCount == 0 || enemyCount == 0)
                throw new ArgumentException("Each side needs at least one unit.", nameof(placements));

            Placements = new ReadOnlyCollection<UnitPlacement>(copy);
        }

        public IReadOnlyList<UnitPlacement> Placements { get; }
        public CombatSettings Settings { get; }

        /// <summary>Copie de l'état du générateur fourni (le générateur d'origine n'est pas conservé).</summary>
        public RngState RandomState { get; }
    }
}
