using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Data
{
    /// <summary>
    /// Éveils du roster de la 0.7 (#042, atelier 2026-12-12 §1.3) : deux Éveils (★★) et une Ultime transcendée (★★★)
    /// par recrue. Ce ne sont que des données : AwakeningDefinition les interprète (leviers paramétriques).
    /// Les compétences encore descriptives reçoivent une version moteur par l'Éveil qui les modifie (GrantedSkill).
    /// Chiffres : intention, à revoir par le balance-designer (BALANCE §4.4).
    /// </summary>
    public static class PrototypeAwakenings
    {
        public sealed class Set
        {
            public Set(AwakeningDefinition first, AwakeningDefinition second, AwakeningDefinition transcendence)
            {
                Awakenings = new[] { first, second };
                Transcendence = transcendence;
            }

            public IReadOnlyList<AwakeningDefinition> Awakenings { get; }
            public AwakeningDefinition Transcendence { get; }
        }

        private static readonly SkillEffect[] None = new SkillEffect[0];

        private static AwakeningDefinition Make(string id, string name, string description, SkillSlot slot,
            TargetRule? targeting = null, int extraTargets = 0, int extraCharges = 0, int durationBonus = 0,
            SkillEffect[] effects = null, int startingMana = 0, SkillDefinition granted = null) =>
            new AwakeningDefinition(id, name, description, slot, targeting, extraTargets, extraCharges, durationBonus,
                effects ?? None, startingMana, granted);

        private static SkillDefinition Reaction(string name, SkillTrigger trigger, int manaCost, params SkillEffect[] effects)
        {
            bool threshold = trigger == SkillTrigger.SelfHealthAtOrBelow || trigger == SkillTrigger.AllyHealthAtOrBelow;
            return new SkillDefinition(name, trigger, TargetRule.Self, effects, manaCost,
                threshold ? 1 : 0, threshold ? 2 : 0);
        }

        // TODO narrative — noms et descriptions provisoires (aucun nom de Warcraft, Final Fantasy ou Tolkien).
        private static readonly Dictionary<string, Set> Sets = new Dictionary<string, Set>
        {
            ["brok"] = new Set(
                Make("brok.1", "Hache folle", "Coup de hache : frappe aussi un voisin de la cible.",
                    SkillSlot.Offensive, extraTargets: 1),
                Make("brok.2", "Tête de mule", "Mur de terre : se déclenche une 2e fois, au coup reçu suivant.",
                    SkillSlot.Defensive, extraCharges: 1),
                Make("brok.3", "Cyclone", "Tourbillon enragé : frappe les deux rangs ennemis.",
                    SkillSlot.Ultimate, TargetRule.EnemyAll)),

            ["thierry"] = new Set(
                Make("thierry.1", "Le téméraire", "Coup de lance : vise l'ennemi le plus affaibli.",
                    SkillSlot.Offensive, TargetRule.EnemyLowestHealth),
                Make("thierry.2", "Le paresseux", "+20 mana au départ. Roulade : sous la moitié de ses PV, esquive le coup suivant.",
                    SkillSlot.Defensive, startingMana: 20,
                    granted: Reaction("Roulade", SkillTrigger.SelfHealthAtOrBelow, 15, SkillEffect.NegateNextHit())),
                Make("thierry.3", "Percée", "Charge de Razolnilas : traverse deux colonnes.",
                    SkillSlot.Ultimate, TargetRule.EnemyTwoColumns)),

            ["ignaf"] = new Set(
                Make("ignaf.1", "Poing sonnant", "Poing de roche : étourdit la cible 10 tics.",
                    SkillSlot.Offensive, effects: new[] { SkillEffect.Stun(10) }),
                Make("ignaf.2", "Granit", "Peau de roche : sous la moitié de ses PV, +6 armure pendant 90 tics.",
                    SkillSlot.Defensive, durationBonus: 30,
                    granted: Reaction("Peau de roche", SkillTrigger.SelfHealthAtOrBelow, 20, SkillEffect.ArmorBuff(6, 60))),
                Make("ignaf.3", "Séisme", "Éboulement : l'étourdissement dure 20 tics de plus.",
                    SkillSlot.Ultimate, durationBonus: 20)),

            ["haraald"] = new Set(
                Make("haraald.1", "Bouclier vivant", "Provocation : quand un allié tombe sous la moitié de ses PV, provoque 100 tics.",
                    SkillSlot.Defensive, durationBonus: 40,
                    granted: Reaction("Provocation", SkillTrigger.AllyHealthAtOrBelow, 10, SkillEffect.Taunt(60))),
                Make("haraald.2", "Forge de campagne", "Provocation (60 tics) : donne aussi 12 de bouclier à ses voisins.",
                    SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 12, EffectScope.AdjacentAllies) },
                    granted: Reaction("Provocation", SkillTrigger.AllyHealthAtOrBelow, 10, SkillEffect.Taunt(60))),
                Make("haraald.3", "Citadelle", "Rempart : protège aussi le rang arrière.",
                    SkillSlot.Ultimate, TargetRule.AllyAll)),

            ["nox"] = new Set(
                Make("nox.1", "Traque", "Dague du Néant : vise d'abord le rang arrière.",
                    SkillSlot.Offensive, TargetRule.EnemyBackRowFirst),
                Make("nox.2", "Voix intérieure", "+10 mana au départ. Esquive le premier coup qui l'aurait tué.",
                    SkillSlot.Defensive, startingMana: 10,
                    granted: Reaction("Voix intérieure", SkillTrigger.LethalHit, 0, SkillEffect.NegateNextHit())),
                Make("nox.3", "Lame muette", "Annihilation : vide aussi le mana de la cible.",
                    SkillSlot.Ultimate, effects: new[] { SkillEffect.ManaDrain(int.MaxValue) })),

            ["dorchadas"] = new Set(
                Make("dorchadas.1", "Ombre portée", "Trait d'ombre : vise l'ennemi au mana le plus haut.",
                    SkillSlot.Offensive, TargetRule.EnemyHighestMana),
                Make("dorchadas.2", "Silence fraternel", "Silence : contre la première Ultime qui le vise, protège aussi ses voisins.",
                    SkillSlot.Defensive, effects: new[] { SkillEffect.NegateNextUltimate(EffectScope.AdjacentAllies) },
                    granted: Reaction("Silence", SkillTrigger.FirstEnemyUltimate, 10, SkillEffect.NegateNextUltimate())),
                Make("dorchadas.3", "Éclipse", "Voile noir : vide le mana de toute une colonne.",
                    SkillSlot.Ultimate, TargetRule.EnemyColumn)),

            ["crocs"] = new Set(
                Make("crocs.1", "Mèche courte", "Bombe artisanale : éclabousse aussi un voisin.",
                    SkillSlot.Offensive, extraTargets: 1),
                Make("crocs.2", "Planque", "+15 mana au départ. Fumigène : se cache 30 tics dès le premier coup reçu.",
                    SkillSlot.Defensive, startingMana: 15,
                    granted: Reaction("Fumigène", SkillTrigger.FirstDamageTaken, 15, SkillEffect.Stealth(30))),
                Make("crocs.3", "Feu d'artifice", "Grand pétard : étourdit la zone 12 tics.",
                    SkillSlot.Ultimate, effects: new[] { SkillEffect.Stun(12) })),

            ["brikk"] = new Set(
                Make("brikk.1", "Ricochet", "Clé à molette : rebondit sur un voisin.",
                    SkillSlot.Offensive, extraTargets: 1),
                Make("brikk.2", "Rivets", "Réparation : ajoute 12 de bouclier.",
                    SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 12) }),
                Make("brikk.3", "Étau", "Piège à ressort : étourdit l'ennemi en face 30 tics et le blesse.",
                    SkillSlot.Ultimate, granted: new SkillDefinition("Piège à ressort", SkillTrigger.ManaFull,
                        TargetRule.EnemyMelee, new[] { SkillEffect.Damage(0, 12), SkillEffect.Stun(30) }))),

            ["dagslys"] = new Set(
                Make("dagslys.1", "Clarté", "Rayon de lumière : vise l'ennemi à la plus forte attaque.",
                    SkillSlot.Offensive, TargetRule.EnemyHighestAttack),
                Make("dagslys.2", "Litanie", "Prière : soigne aussi ses voisins de 10 PV.",
                    SkillSlot.Defensive, effects: new[] { SkillEffect.Heal(0, 10, EffectScope.AdjacentAllies) }),
                Make("dagslys.3", "Aurore", "Aube : donne aussi 16 de bouclier à tous les alliés.",
                    SkillSlot.Ultimate, effects: new[] { SkillEffect.Shield(0, 16) })),

            ["miguel"] = new Set(
                Make("miguel.1", "Huées", "Chanson moqueuse : la cible perd 2 d'attaque pendant 40 tics.",
                    SkillSlot.Offensive, effects: new[] { SkillEffect.AttackBuff(-2, 40) }),
                Make("miguel.2", "Tournée générale", "Esquive de comptoir : esquive le premier coup, puis un autre plus tard.",
                    SkillSlot.Defensive, extraCharges: 1,
                    granted: Reaction("Esquive de comptoir", SkillTrigger.FirstHitReceived, 10, SkillEffect.NegateNextHit())),
                Make("miguel.3", "Marée haute", "Appel des profondeurs : les alliés gagnent aussi 3 d'armure pendant 60 tics.",
                    SkillSlot.Ultimate, effects: new[] { SkillEffect.ArmorBuff(3, 60) })),
        };

        /// <summary>Les Éveils de l'unité, ou null si elle n'en a pas (héros, ennemis, invocations).</summary>
        public static Set For(string unitId) => unitId != null && Sets.TryGetValue(unitId, out var set) ? set : null;

        /// <summary>Identifiants des unités qui ont des Éveils, dans l'ordre alphabétique.</summary>
        public static IEnumerable<string> UnitIds
        {
            get
            {
                var ids = new List<string>(Sets.Keys);
                ids.Sort(System.StringComparer.Ordinal);
                return ids;
            }
        }
    }
}
