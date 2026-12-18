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
        public IReadOnlyList<TerrainCell> Terrain { get; }
        public Run.ExpeditionRelic[][] Relics { get; set; } = Array.Empty<Run.ExpeditionRelic[]>();
        public bool BossRound { get; set; }
        internal Dictionary<(BoardRow, int), UnitDefinition> FamilyExtras;
        public TerrainCell? Center { get; internal set; }
        internal readonly Dictionary<(BoardRow, int), int> Holds = new Dictionary<(BoardRow, int), int>();
        internal Run.Pact[][] Pacts = Array.Empty<Run.Pact[]>();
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
            : this(placements, random, settings, null)
        {
        }

        /// <summary>Avec des modificateurs de départ (voir CombatStartModifier) ; null = aucun.</summary>
        public CombatSetup(IEnumerable<UnitPlacement> placements, ulong seed, CombatSettings settings,
            IEnumerable<CombatStartModifier> startModifiers, IEnumerable<TerrainCell> terrain = null)
            : this(placements, new Pcg32(seed, 0), settings, startModifiers, terrain)
        {
        }

        /// <summary>Avec des modificateurs de départ (voir CombatStartModifier) ; null = aucun.</summary>
        public CombatSetup(IEnumerable<UnitPlacement> placements, Pcg32 random, CombatSettings settings,
            IEnumerable<CombatStartModifier> startModifiers, IEnumerable<TerrainCell> terrain = null, TerrainCell? center = null)
        {
            if (placements == null)
                throw new ArgumentNullException(nameof(placements));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            Settings = settings ?? CombatSettings.Default;
            if (center.HasValue && (!(center.Value.Hex is HexCoord h) || h.X < 2 ||
                h.X >= (Settings.Columns == 10 ? 6 : 4) || (uint)h.R >= (Settings.Columns == 10 ? 6 : 5) ||
                center.Value.Kind <= TerrainKind.None || center.Value.Kind > TerrainKind.Rune))
                throw new ArgumentException("Terrain central invalide.", nameof(center));
            Center = center;
            RandomState = random.GetState();
            var cells = new List<TerrainCell>();
            if (terrain != null)
                foreach (var cell in terrain)
                {
                    if ((uint)cell.Column >= Settings.Columns || (uint)cell.Side > 1 || (uint)cell.Row > 1 ||
                        cell.Kind <= TerrainKind.None || cell.Kind > TerrainKind.Rune ||
                        cells.Exists(t => t.Side == cell.Side && t.Row == cell.Row && t.Column == cell.Column))
                        throw new ArgumentException("Case de terrain invalide ou en double.", nameof(terrain));
                    cells.Add(cell);
                }
            Terrain = cells.AsReadOnly();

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

            var modifiers = new List<CombatStartModifier>();
            if (startModifiers != null)
            {
                foreach (CombatStartModifier modifier in startModifiers)
                {
                    if (modifier == null)
                        throw new ArgumentException("A start modifier cannot be null.", nameof(startModifiers));
                    if (modifier.Column < 0 || modifier.Column >= Settings.Columns
                        || !occupied[(int)modifier.Side, (int)modifier.Row, modifier.Column])
                        throw new ArgumentException(
                            $"No unit on the cell {modifier.Side} {modifier.Row} {modifier.Column} for a start modifier.",
                            nameof(startModifiers));
                    modifiers.Add(modifier);
                }
            }

            StartModifiers = new ReadOnlyCollection<CombatStartModifier>(modifiers);
        }

        public IReadOnlyList<UnitPlacement> Placements { get; }

        /// <summary>Bonus de départ calculés par la couche run (vide par défaut).</summary>
        public IReadOnlyList<CombatStartModifier> StartModifiers { get; }
        public CombatSettings Settings { get; }

        /// <summary>Copie de l'état du générateur fourni (le générateur d'origine n'est pas conservé).</summary>
        public RngState RandomState { get; }
    }
}
