using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    /// <summary>Lectures sans effet pour l'interface : copies, fusions à venir, Éveils proposés et choisis.</summary>
    public sealed partial class RunEngine
    {
        /// <summary>Les deux Éveils proposés à la fusion ★★★ de cette unité (vide si aucun, héros compris).</summary>
        public IReadOnlyList<AwakeningDefinition> AwakeningOptions(string unitId) =>
            unitId != null && _catalog.TryGetValue(unitId, out var entry)
                ? entry.Awakenings : Array.Empty<AwakeningDefinition>();

        /// <summary>L'Ultime transcendée de cette unité (appliquée à ★★★), ou null.</summary>
        public AwakeningDefinition Transcendence(string unitId) =>
            unitId != null && _catalog.TryGetValue(unitId, out var entry) ? entry.Transcendence : null;

        /// <summary>L'Éveil choisi par cette unité, ou null (★, héros, ou choix en attente).</summary>
        public AwakeningDefinition ChosenAwakening(RunUnit unit)
        {
            if (unit == null || unit.Hero || unit.Stars != 3 || unit.Awakening <= 0) return null;
            var options = AwakeningOptions(unit.Id);
            return unit.Awakening <= options.Count ? options[unit.Awakening - 1] : null;
        }

        /// <summary>Copies de cette unité au rang d'étoiles donné, banc et plateau compris (pastilles des cartes).</summary>
        public static int OwnedCopies(PlayerState player, string unitId, int stars = 1) =>
            player?.Units.Count(x => !x.Hero && x.Id == unitId && x.Stars == stars) ?? 0;

        /// <summary>
        /// Étoiles obtenues si le joueur achète maintenant cette unité : 0 sans fusion, 2 pour une ★★, 3 si la ★★ créée
        /// complète une ★★★ (une partenaire en fusion assistée, deux sinon).
        /// </summary>
        public static int FusionStarsOnBuy(PlayerState player, string unitId, bool assisted = false, bool pairStars = false)
        {
            if (player == null || string.IsNullOrEmpty(unitId) || OwnedCopies(player, unitId, 1) < (assisted ? 1 : 2)) return 0;
            return OwnedCopies(player, unitId, 2) >= PartnersNeeded(2, assisted, pairStars) ? 3 : 2;
        }

        /// <summary>Les unités dont l'Éveil reste à choisir, par ordre d'arrivée (Prêt refusé tant qu'il y en a).</summary>
        public static IReadOnlyList<RunUnit> PendingAwakenings(PlayerState player) =>
            player == null ? Array.Empty<RunUnit>()
                : player.Units.Where(x => x.PendingAwakening).OrderBy(x => x.InstanceId).ToList();

        /// <summary>
        /// Définition de combat d'une unité du joueur playerId (étoiles, Éveil choisi, Ultime transcendée), pour les
        /// fiches et la frise : c'est exactement celle que BuildCombatSetup place sur le plateau.
        /// </summary>
        public UnitDefinition DefinitionOf(RunUnit unit, int playerId)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (unit.Hero) return _heroes[playerId];
            var entry = _catalog[unit.Id];
            return AtStars(entry.Definition, unit.Stars, ChosenAwakening(unit), entry.Transcendence);
        }
    }
}
