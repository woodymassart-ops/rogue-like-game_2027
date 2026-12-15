using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.UI
{
    public readonly struct DiscoveryBanner
    {
        public DiscoveryTopic Topic { get; }
        public string Tag { get; }
        public string Title { get; }
        public string Body { get; }

        public DiscoveryBanner(DiscoveryTopic topic, string tag, string title, string body)
        {
            Topic = topic;
            Tag = tag;
            Title = title;
            Body = body;
        }
    }

    /// <summary>
    /// Bandeaux « Nouveau » (#125) : un court rappel en français la première fois que chaque système
    /// apparaît, mémorisé dans <see cref="CampProfile"/> pour ne plus revenir.
    /// </summary>
    public static class DiscoveryBanners
    {
        public const string TagLabel = "Nouveau";

        public static DiscoveryBanner Describe(DiscoveryTopic topic) => topic switch
        {
            DiscoveryTopic.ElementCombo => new DiscoveryBanner(
                topic,
                TagLabel,
                "Combinaison d’éléments",
                "Deux éléments compatibles sur le plateau déclenchent une Assistance lors d’un Ultime allié (+50 % et effet bonus)."),
            DiscoveryTopic.Terrain => new DiscoveryBanner(
                topic,
                TagLabel,
                "Case de terrain",
                "Les cases marquées au sol donnent leur effet à l’unité qui commence dessus ; l’effet la suit tout le combat."),
            DiscoveryTopic.LastingEffect => new DiscoveryBanner(
                topic,
                TagLabel,
                "Effet sur la durée",
                "Les icônes sous la barre de vie (Brûlure, Poison, Régénération…) agissent à chaque action tant que le compteur tient."),
            DiscoveryTopic.Ultimate => new DiscoveryBanner(
                topic,
                TagLabel,
                "Ultime",
                "Quand la jauge bleue de mana est pleine, l’unité lance son Ultime au tour suivant à la place de son attaque."),
            _ => throw new ArgumentOutOfRangeException(nameof(topic), topic, "Sujet de découverte inconnu.")
        };

        /// <summary>Consomme un sujet sur le profil ; retourne vrai et le bandeau uniquement à la première apparition.</summary>
        public static bool TryConsume(CampProfile profile, DiscoveryTopic topic, out DiscoveryBanner banner)
        {
            if (profile != null && profile.MarkSeen(topic))
            {
                banner = Describe(topic);
                return true;
            }
            banner = default;
            return false;
        }

        public static bool HasElementCombo(IEnumerable<UnitDefinition> deployed)
        {
            if (deployed == null) return false;
            var list = deployed.Where(u => u != null && u.Element != Element.None).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                    if (UltimateCombos.Pair(list[i].Element, list[j].Element) != UltimateCombo.None)
                        return true;
            return false;
        }

        public static IEnumerable<DiscoveryTopic> PreparationTopics(
            IReadOnlyList<TerrainCell> terrain, IEnumerable<UnitDefinition> deployed)
        {
            if (terrain != null && terrain.Count > 0) yield return DiscoveryTopic.Terrain;
            if (HasElementCombo(deployed)) yield return DiscoveryTopic.ElementCombo;
        }

        public static IEnumerable<DiscoveryTopic> CombatTopics(CombatReplay replay)
        {
            if (replay == null) yield break;
            if (replay.Casting && replay.CastSlot == SkillSlot.Ultimate)
                yield return DiscoveryTopic.Ultimate;
            if (replay.Assistant != null)
                yield return DiscoveryTopic.ElementCombo;
            if (replay.StepEffect.HasValue)
                yield return DiscoveryTopic.LastingEffect;
        }
    }
}
