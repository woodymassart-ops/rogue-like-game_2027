using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Data
{
    /// <summary>
    /// Éveils du roster de la 0.7 (#042, atelier 2026-12-12 §1.3) : deux Éveils (★★) et une Ultime transcendée (★★★)
    /// par recrue. Ce ne sont que des données : AwakeningDefinition les interprète (leviers paramétriques).
    /// Une compétence complète (GrantedSkill) remplace la compétence de base avant les bonus de l’Éveil.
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

        private static AwakeningDefinition Make(string id, SkillSlot slot,
            TargetRule? targeting = null, int extraTargets = 0, int extraCharges = 0, int durationBonus = 0,
            SkillEffect[] effects = null, int startingMana = 0, SkillDefinition granted = null)
        {
            var text = French[id];
            var reaction = granted?.Effects[0];
            string description = id switch
            {
                "brok.1" => string.Format(text.effect, extraTargets),
                "ignaf.1" => string.Format(text.effect, effects[0].Flat),

                "haraald.2" => string.Format(text.effect, reaction.Flat, effects[0].Flat, granted.ManaCost),
                "dorchadas.2" => string.Format(text.effect, granted.ManaCost),
                "crocs.1" => string.Format(text.effect, extraTargets),
                "crocs.2" => string.Format(text.effect, startingMana, reaction.Flat, granted.ManaCost),
                "crocs.3" => string.Format(text.effect, effects[0].Flat),
                "brikk.1" => string.Format(text.effect, extraTargets),
                "brikk.3" => string.Format(text.effect, reaction.Flat, granted.Effects[1].Flat),
                "dagslys.2" => string.Format(text.effect, effects[0].Flat),
                "dagslys.3" => string.Format(text.effect, effects[0].Flat),
                "miguel.1" => string.Format(text.effect, -effects[0].StatAmount, effects[0].Flat),
                _ => text.effect
            };
            return new AwakeningDefinition(id, text.name, description, slot, targeting, extraTargets, extraCharges, durationBonus,
                effects ?? None, startingMana, granted);
        }

        private static SkillDefinition Reaction(string name, SkillTrigger trigger, int manaCost, params SkillEffect[] effects)
        {
            bool threshold = trigger == SkillTrigger.SelfHealthAtOrBelow || trigger == SkillTrigger.AllyHealthAtOrBelow;
            return new SkillDefinition(name, trigger, TargetRule.Self, effects, manaCost,
                threshold ? 1 : 0, threshold ? 2 : 0);
        }

        // Catalogue partagé avec l’UI (Data ne dépend pas de UiText). Clé stable par Éveil.
        public static string Flavor(string id) => French.TryGetValue(id, out var text) ? text.flavor : "";

        private static readonly Dictionary<string, (string name, string flavor, string effect)> French = new()
        {
            ["brok.1"] = ("Fer du caveau", "La pierre rend le coup.", "La hache frappe aussi {0} voisin de la cible."),
            ["brok.2"] = ("Mur des défunts", "Les morts font bloc.", "Défensif · les voisins gagnent 4 bouclier."),
            ["brok.3"] = ("Valse des os", "Les dalles tremblent.", "Le tourbillon frappe les deux rangs ennemis."),
            ["thierry.1"] = ("Pointe du glas", "La cloche choisit son mort.", "La lance vise l’ennemi qui a le moins de PV."),
            ["thierry.2"] = ("Pas du spectre", "La mort trébuche.", "À mi-vie, esquive et donne 6 mana aux voisins."),
            ["thierry.3"] = ("Brèche du chœur", "Les bancs volent en éclats.", "La charge traverse deux colonnes ennemies."),
            ["ignaf.1"] = ("Glas de pierre", "Le poing sonne les vêpres.", "Le poing étourdit sa cible pendant {0} instants."),
            ["ignaf.2"] = ("Peau de gisant", "Le marbre prend vie.", "À mi-vie, attire les coups 25 instants et gagne 6 armure pour 90 instants."),
            ["ignaf.3"] = ("Chute de la nef", "La voûte cède enfin.", "Éboulement retire aussi 15 mana au premier rang."),
            ["haraald.1"] = ("Vœu de garde", "Nul ne tombe seul.", "À mi-vie d’un allié, provoque 100 instants et se régénère (4 PV × 2)."),
            ["haraald.2"] = ("Fer des grilles", "La herse se referme.", "Allié à mi-vie ou moins : provoque {0} instants et donne {1} de bouclier aux voisins ({2} mana)."),
            ["haraald.3"] = ("Enceinte sacrée", "Les portes tiennent bon.", "Rempart protège les deux rangs alliés."),
            ["nox.1"] = ("Dague de velours", "Le rideau frémit à peine.", "La dague vise en priorité le rang arrière."),
            ["nox.2"] = ("Sursis", "Le tombeau attendra.", "Esquive le coup mortel et se cache 20 instants."),
            ["nox.3"] = ("Soif du caveau", "La lame boit la lumière.", "Annihilation vide aussi le mana de la cible."),
            ["fab.1"] = ("Instinct du lion", "Le moindre souffle.", "Vise l’ennemi le plus faible."),
            ["fab.2"] = ("Toison solaire", "La garde tient.", "Défensif · les voisins gagnent 4 bouclier."),
            ["fab.3"] = ("Fierté du lion", "La puissance se propage.", "Le cri protège tous les alliés."),
            ["lysanne.1"] = ("Dernier office", "Le moindre souffle.", "Vise l’ennemi le plus faible."),
            ["lysanne.2"] = ("Veillée du Rempart", "La garde tient.", "Défensif · les voisins gagnent 6 mana."),
            ["lysanne.3"] = ("Chœur du Rempart", "La puissance se propage.", "Sanctuaire régénère 3 PV pendant 2 actions."),
            ["yunnah.1"] = ("Courant de fond", "Le moindre souffle.", "Vise l’ennemi le plus faible."),
            ["yunnah.2"] = ("Brume épaisse", "La garde tient.", "Défensif · les voisins gagnent 4 bouclier."),
            ["yunnah.3"] = ("Grande marée", "La puissance se propage.", "Inverse les rangs de la colonne visée."),
            ["dorchadas.1"] = ("Œil du vitrail", "Le verre épie les vivants.", "Trait d’ombre vise l’ennemi qui a le plus de mana."),
            ["dorchadas.2"] = ("Chœur muet", "Même l’écho se tait.", "Contre la première Ultime qui le vise. Ses voisins bloquent aussi une Ultime ({0} mana)."),
            ["dorchadas.3"] = ("Nuit sans lune", "Les cierges s’éteignent.", "Voile noir vide le mana d’une colonne ennemie."),
            ["crocs.1"] = ("Éclat de lustre", "Le cristal pleut sur le bal.", "La bombe touche aussi {0} voisin de la cible."),
            ["crocs.2"] = ("Suie de minuit", "Il ne reste que la fumée.", "+{0} mana au départ. Aux premiers dégâts reçus, se cache {1} instants ({2} mana)."),
            ["crocs.3"] = ("Bal des braises", "Le bal finit en cendres.", "Grand pétard étourdit les ennemis de la zone pendant {0} instants."),
            ["invite.1"] = ("Carton froissé", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["invite.2"] = ("Porte close", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["invite.3"] = ("Banquet froid", "Tout le monde est invité.", "L’Ultime touche tous les ennemis."),
            ["fee.1"] = ("Poudre d’aile", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["fee.2"] = ("Rosée du soir", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["fee.3"] = ("Clairière vive", "Tout le monde est invité.", "L’Ultime touche tous les alliés."),
            ["elise.1"] = ("Fil tendu", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["elise.2"] = ("Double nœud", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["elise.3"] = ("Toile royale", "Tout le monde est invité.", "L’Ultime touche tous les ennemis."),
            ["idole.1"] = ("Double reflet", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["idole.2"] = ("Miroir épais", "Encore un tour.", "Défensif · les voisins gagnent 6 mana."),
            ["idole.3"] = ("Galerie des glaces", "Tout le monde y a droit.", "L’Ultime touche tous les ennemis."),
            ["simplepaul.1"] = ("Double pichenette", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["simplepaul.2"] = ("Longue sieste", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["simplepaul.3"] = ("Réveil total", "Tout le monde y a droit.", "Le Réveil étourdit aussi tous les ennemis 15 instants."),
            ["elena.1"] = ("Double rapport", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["elena.2"] = ("Guilde soudée", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["elena.3"] = ("Mobilisation", "Tout le monde y a droit.", "L’Ultime touche tous les alliés."),
            ["rayat.1"] = ("Double flèche", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["rayat.2"] = ("Raccourci sûr", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["rayat.3"] = ("Battue", "Tout le monde y a droit.", "L’Ultime touche tous les ennemis."),
            ["porte.1"] = ("Deux battants", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["porte.2"] = ("Barre de fer", "Ça peut encore servir.", "Défensif · les voisins gagnent 4 bouclier."),
            ["porte.3"] = ("Dernier mot", "Vous avez essayé de pousser ?", "En provoquant, protège les voisins (14 bouclier)."),
            ["tronc.1"] = ("Fourche basse", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["tronc.2"] = ("Double écorce", "Ça peut encore servir.", "Défensif · les voisins gagnent 4 bouclier."),
            ["tronc.3"] = ("Racines profondes", "Je vous attends de pied ferme.", "Après le choc, ralentit de 30 % pour 2 actions."),
            ["harpie.1"] = ("Deux serres", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["harpie.2"] = ("Plumes de rechange", "Ça peut encore servir.", "Défensif · les voisins gagnent 4 bouclier."),
            ["harpie.3"] = ("Chœur des pitons", "Et maintenant, le contre-ut !", "L’Ultime touche tous les ennemis."),
            ["faconneur.1"] = ("Ciseau bifide", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["faconneur.2"] = ("Ailes de secours", "Ça peut encore servir.", "Défensif · les voisins gagnent 6 mana."),
            ["faconneur.3"] = ("Pose longue", "Ne bougez plus. Parfait.", "Le Modelage vole 15 mana à sa cible."),
            ["taverniere.1"] = ("Louche double", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["taverniere.2"] = ("Tablier du dimanche", "Ça peut encore servir.", "Défensif · les voisins gagnent 4 bouclier."),
            ["taverniere.3"] = ("Marmite familiale", "Pour toi, c’est la maison qui régale.", "Soigne tous les alliés."),
            ["bibliothecaire.1"] = ("Renvoi de page", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["bibliothecaire.2"] = ("Reliure renforcée", "Ça peut encore servir.", "Défensif · les voisins gagnent 6 mana."),
            ["bibliothecaire.3"] = ("Inventaire général", "Votre Ultime est en retard.", "L’Ultime touche tous les ennemis."),
            ["canon.1"] = ("Arc secondaire", "Et pour le voisin !", "Frappe aussi un voisin de la cible."),
            ["canon.2"] = ("Plaque de réserve", "Ça peut encore servir.", "Défensif · les voisins gagnent 6 mana."),
            ["canon.3"] = ("Barrage d’éther", "Chargement en cours… encore.", "L’Ultime touche tous les ennemis."),
            ["toltaak.1"] = ("Double griffe", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["toltaak.2"] = ("Écailles d’or pur", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["toltaak.3"] = ("Souffle doré", "Tout le monde y a droit.", "L’Ultime touche tous les ennemis."),
            ["seredon.1"] = ("Double lance", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["seredon.2"] = ("Garde royale", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["seredon.3"] = ("Château de lances", "Personne ne passe.", "La phalange donne aussi 15 mana à chacun."),
            ["herdoick.1"] = ("Double plan", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["herdoick.2"] = ("Atelier rangé", "Encore un tour.", "Défensif · les voisins gagnent 6 mana."),
            ["herdoick.3"] = ("Plan général", "Tout le monde y a droit.", "L’Ultime touche tous les alliés."),
            ["peikko.1"] = ("Double boulon", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["peikko.2"] = ("Tôle renforcée", "Encore un tour.", "Défensif · les voisins gagnent 6 mana."),
            ["peikko.3"] = ("Tourelle géante", "Tout le monde y a droit.", "L’Ultime touche tous les ennemis."),
            ["ipapip.1"] = ("Double éclat", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["ipapip.2"] = ("Bulle épaisse", "Encore un tour.", "Défensif · les voisins gagnent 6 mana."),
            ["ipapip.3"] = ("Hiver éternel", "Tout le monde y a droit.", "L’Ultime touche tous les ennemis."),
            ["nalthevos.1"] = ("Double piston", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["nalthevos.2"] = ("Chaudière blindée", "Encore un tour.", "Défensif · les voisins gagnent 6 mana."),
            ["nalthevos.3"] = ("Surpression", "Tout le monde y a droit.", "L’Ultime touche tous les ennemis."),
            ["tavernier.1"] = ("Double louche", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["tavernier.2"] = ("Tablier doublé", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["tavernier.3"] = ("Tournée générale", "Tout le monde y a droit.", "L’Ultime touche tous les alliés."),
            ["ricksack.1"] = ("Double canne", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["ricksack.2"] = ("Garde renforcée", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["ricksack.3"] = ("Toast royal", "Tout le monde y a droit.", "L’Ultime touche tous les alliés."),
            ["kobold.1"] = ("Pioche double", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["kobold.2"] = ("Casque de mine", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["kobold.3"] = ("Coup de grisou général", "Toute la galerie y passe.", "L’Ultime touche tous les ennemis."),
            ["cultiste.1"] = ("Double dague", "Une place de plus.", "Frappe aussi un voisin de la cible."),
            ["cultiste.2"] = ("Robe doublée", "Encore un tour.", "Défensif · les voisins gagnent 4 bouclier."),
            ["cultiste.3"] = ("Grande pénitence", "Le passé se paie.", "L’Ultime touche tous les ennemis."),
            ["brikk.1"] = ("Clé du caveau", "Deux crânes, un seul tintement.", "La clé frappe aussi {0} voisin de la cible."),
            ["brikk.2"] = ("Sceau de fonte", "La fissure se referme.", "Réparation donne 8 bouclier aux voisins."),
            ["brikk.3"] = ("Mors de fer", "Le parquet a des dents.", "Le piège frappe une colonne · {0} dégâts et étourdissement de {1} instants."),
            ["dagslys.1"] = ("Feu du vitrail", "La lumière rend justice.", "Le rayon vise l’ennemi qui a le plus d’ATQ."),
            ["dagslys.2"] = ("Psaume des veilles", "Une voix répond au froid.", "Prière rend aussi {0} PV aux voisins."),
            ["dagslys.3"] = ("Aube de nacre", "La crypte voit le jour.", "Aube donne aussi {0} de bouclier à tous les alliés."),
            ["miguel.1"] = ("Marche funèbre", "Le duc déteste ce refrain.", "La chanson réduit l’ATQ de la cible de {0} pendant {1} instants."),
            ["miguel.2"] = ("Rappel du bal", "Le barde salue deux fois.", "Esquive le premier coup et soigne les voisins de 8 PV."),
            ["miguel.3"] = ("Orgue des abysses", "La mer chante sous la nef.", "Après l’appel, chaque allié esquive un coup."),
        };

        private static readonly Dictionary<string, Set> Sets = new Dictionary<string, Set>
        {
            ["brok"] = new Set(
                Make("brok.1", SkillSlot.Offensive, extraTargets: 1),
                Make("brok.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("brok.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),

            ["thierry"] = new Set(
                Make("thierry.1", SkillSlot.Offensive, TargetRule.EnemyLowestHealth),
                Make("thierry.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) },
                    granted: Reaction("Roulade", SkillTrigger.SelfHealthAtOrBelow, 15, SkillEffect.NegateNextHit())),
                Make("thierry.3", SkillSlot.Ultimate, TargetRule.EnemyTwoColumns)),

            ["ignaf"] = new Set(
                Make("ignaf.1", SkillSlot.Offensive, effects: new[] { SkillEffect.Stun(10) }),
                Make("ignaf.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Taunt(25, EffectScope.Self) },
                    granted: Reaction("Peau de roche", SkillTrigger.SelfHealthAtOrBelow, 20, SkillEffect.ArmorBuff(6, 90))),
                Make("ignaf.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.ManaDrain(15) })),

            ["haraald"] = new Set(
                Make("haraald.1", SkillSlot.Defensive, effects: new[] { SkillEffect.Lasting(EffectKind.Regeneration, 4, 2, EffectScope.Self) }, durationBonus: 40,
                    granted: Reaction("Provocation", SkillTrigger.AllyHealthAtOrBelow, 10, SkillEffect.Taunt(60))),
                Make("haraald.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 12, EffectScope.AdjacentAllies) },
                    granted: Reaction("Provocation", SkillTrigger.AllyHealthAtOrBelow, 10, SkillEffect.Taunt(60))),
                Make("haraald.3", SkillSlot.Ultimate, TargetRule.AllyAll)),

            ["nox"] = new Set(
                Make("nox.1", SkillSlot.Offensive, TargetRule.EnemyBackRowFirst),
                Make("nox.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Stealth(20) },
                    granted: Reaction("Voix intérieure", SkillTrigger.LethalHit, 0, SkillEffect.NegateNextHit())),
                Make("nox.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.ManaDrain(int.MaxValue) })),

            ["fab"] = new Set(
                Make("fab.1", SkillSlot.Offensive, TargetRule.EnemyLowestHealth),
                Make("fab.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("fab.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["lysanne"] = new Set(
                Make("lysanne.1", SkillSlot.Offensive, TargetRule.EnemyLowestHealth),
                Make("lysanne.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("lysanne.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.Lasting(EffectKind.Regeneration, 3, 2) })),
            ["yunnah"] = new Set(
                Make("yunnah.1", SkillSlot.Offensive, TargetRule.EnemyLowestHealth),
                Make("yunnah.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("yunnah.3", SkillSlot.Ultimate, TargetRule.EnemyColumn)),
            ["dorchadas"] = new Set(
                Make("dorchadas.1", SkillSlot.Offensive, TargetRule.EnemyHighestMana),
                Make("dorchadas.2", SkillSlot.Defensive, effects: new[] { SkillEffect.NegateNextUltimate(EffectScope.AdjacentAllies) },
                    granted: Reaction("Silence", SkillTrigger.FirstEnemyUltimate, 10, SkillEffect.NegateNextUltimate())),
                Make("dorchadas.3", SkillSlot.Ultimate, TargetRule.EnemyColumn)),

            ["crocs"] = new Set(
                Make("crocs.1", SkillSlot.Offensive, extraTargets: 1),
                Make("crocs.2", SkillSlot.Defensive, startingMana: 15,
                    granted: Reaction("Fumigène", SkillTrigger.FirstDamageTaken, 15, SkillEffect.Stealth(30))),
                Make("crocs.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.Stun(12) })),

            ["invite"] = new Set(
                Make("invite.1", SkillSlot.Offensive, extraTargets: 1),
                Make("invite.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("invite.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["fee"] = new Set(
                Make("fee.1", SkillSlot.Offensive, extraTargets: 1),
                Make("fee.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("fee.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["elise"] = new Set(
                Make("elise.1", SkillSlot.Offensive, extraTargets: 1),
                Make("elise.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("elise.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["idole"] = new Set(
                Make("idole.1", SkillSlot.Offensive, extraTargets: 1),
                Make("idole.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("idole.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["simplepaul"] = new Set(
                Make("simplepaul.1", SkillSlot.Offensive, extraTargets: 1),
                Make("simplepaul.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("simplepaul.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.Stun(15) })),
            ["elena"] = new Set(
                Make("elena.1", SkillSlot.Offensive, extraTargets: 1),
                Make("elena.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("elena.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["rayat"] = new Set(
                Make("rayat.1", SkillSlot.Offensive, extraTargets: 1),
                Make("rayat.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("rayat.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["porte"] = new Set(
                Make("porte.1", SkillSlot.Offensive, extraTargets: 1),
                Make("porte.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("porte.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.Shield(0, 14, EffectScope.AdjacentAllies) })),
            ["tronc"] = new Set(
                Make("tronc.1", SkillSlot.Offensive, extraTargets: 1),
                Make("tronc.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("tronc.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.Lasting(EffectKind.Slow, 30, 2) })),
            ["harpie"] = new Set(
                Make("harpie.1", SkillSlot.Offensive, extraTargets: 1),
                Make("harpie.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("harpie.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["faconneur"] = new Set(
                Make("faconneur.1", SkillSlot.Offensive, extraTargets: 1),
                Make("faconneur.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("faconneur.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.ManaSteal(15) })),
            ["taverniere"] = new Set(
                Make("taverniere.1", SkillSlot.Offensive, extraTargets: 1),
                Make("taverniere.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("taverniere.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["bibliothecaire"] = new Set(
                Make("bibliothecaire.1", SkillSlot.Offensive, extraTargets: 1),
                Make("bibliothecaire.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("bibliothecaire.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["canon"] = new Set(
                Make("canon.1", SkillSlot.Offensive, extraTargets: 1),
                Make("canon.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("canon.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["toltaak"] = new Set(
                Make("toltaak.1", SkillSlot.Offensive, extraTargets: 1),
                Make("toltaak.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("toltaak.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["seredon"] = new Set(
                Make("seredon.1", SkillSlot.Offensive, extraTargets: 1),
                Make("seredon.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("seredon.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.ManaGain(15) })),
            ["herdoick"] = new Set(
                Make("herdoick.1", SkillSlot.Offensive, extraTargets: 1),
                Make("herdoick.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("herdoick.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["peikko"] = new Set(
                Make("peikko.1", SkillSlot.Offensive, extraTargets: 1),
                Make("peikko.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("peikko.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["ipapip"] = new Set(
                Make("ipapip.1", SkillSlot.Offensive, extraTargets: 1),
                Make("ipapip.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("ipapip.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["nalthevos"] = new Set(
                Make("nalthevos.1", SkillSlot.Offensive, extraTargets: 1),
                Make("nalthevos.2", SkillSlot.Defensive, effects: new[] { SkillEffect.ManaGain(6, EffectScope.AdjacentAllies) }),
                Make("nalthevos.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["tavernier"] = new Set(
                Make("tavernier.1", SkillSlot.Offensive, extraTargets: 1),
                Make("tavernier.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("tavernier.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["ricksack"] = new Set(
                Make("ricksack.1", SkillSlot.Offensive, extraTargets: 1),
                Make("ricksack.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("ricksack.3", SkillSlot.Ultimate, TargetRule.AllyAll)),
            ["kobold"] = new Set(
                Make("kobold.1", SkillSlot.Offensive, extraTargets: 1),
                Make("kobold.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("kobold.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["cultiste"] = new Set(
                Make("cultiste.1", SkillSlot.Offensive, extraTargets: 1),
                Make("cultiste.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 4, EffectScope.AdjacentAllies) }),
                Make("cultiste.3", SkillSlot.Ultimate, TargetRule.EnemyAll)),
            ["brikk"] = new Set(
                Make("brikk.1", SkillSlot.Offensive, extraTargets: 1),
                Make("brikk.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Shield(0, 8, EffectScope.AdjacentAllies) }),
                Make("brikk.3", SkillSlot.Ultimate, granted: new SkillDefinition("Piège à ressort", SkillTrigger.ManaFull,
                        TargetRule.EnemyColumn, new[] { SkillEffect.Damage(0, 36), SkillEffect.Stun(50) }))),

            ["dagslys"] = new Set(
                Make("dagslys.1", SkillSlot.Offensive, TargetRule.EnemyHighestAttack),
                Make("dagslys.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Heal(0, 10, EffectScope.AdjacentAllies) }),
                Make("dagslys.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.Shield(0, 16) })),

            ["miguel"] = new Set(
                Make("miguel.1", SkillSlot.Offensive, effects: new[] { SkillEffect.AttackBuff(-2, 40) }),
                Make("miguel.2", SkillSlot.Defensive, effects: new[] { SkillEffect.Heal(0, 8, EffectScope.AdjacentAllies) },
                    granted: Reaction("Esquive de comptoir", SkillTrigger.FirstHitReceived, 10, SkillEffect.NegateNextHit())),
                Make("miguel.3", SkillSlot.Ultimate, effects: new[] { SkillEffect.NegateNextHit() })),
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
