using System;
using System.Collections.Generic;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using UnityEditor;
using UnityEngine;
using static RogueLikeGame.Gameplay.Combat.BoardRow;
using static RogueLikeGame.Gameplay.Combat.TargetRule;
using static RogueLikeGame.Gameplay.Combat.SkillTrigger;
using Tier = RogueLikeGame.Data.SynergyData.Tier;
using Effect = RogueLikeGame.Data.SkillEffectData;

namespace RogueLikeGame.EditorTools
{
    public static class PrototypeGenerator
    {
        private const string Root = "Assets/_Project/Data/Prototype";

        // Conserver l'objet existant et son GUID à chaque régénération.
        private static T PersistentAsset<T>(string id) where T : ScriptableObject
        {
            string path = $"{Root}/{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                    throw new InvalidOperationException($"Type d’asset incompatible : {path}");
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        [MenuItem("Rogue Like Game/Données/Générer les données du prototype")]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Prototype");

            var database = Populate(null);
            foreach (var entry in database.Entries) EditorUtility.SetDirty(entry);
            EditorUtility.SetDirty(database.Settings);
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
        }

        // L'appelant libère les objets créés, même si la validation échoue.
        public static GameDatabase GenerateInMemory(ICollection<ScriptableObject> created)
            => Populate(created ?? throw new ArgumentNullException(nameof(created)));

        private static GameDatabase Populate(ICollection<ScriptableObject> created)
        {
            T Asset<T>(string id) where T : ScriptableObject
            {
                if (created == null) return PersistentAsset<T>(id);
                var asset = ScriptableObject.CreateInstance<T>();
                created.Add(asset);
                return asset;
            }

            var settings = Asset<CombatSettingsData>("combat");
            settings.Configure(new CombatSettings(silenceStartTime: 300, silenceInterval: 20,
                silenceBaseDamage: 2, silenceDamageStep: 2, timeLimit: 500));

            var entries = new List<GameEntry>();
            T Entry<T>(string id) where T : GameEntry
            {
                var entry = Asset<T>(id);
                entries.Add(entry);
                return entry;
            }

            SkillData Skill(string id, string label, SkillTrigger trigger, TargetRule target,
                int cost, int denominator, string note, params Effect[] effects)
            {
                var skill = Entry<SkillData>(id);
                skill.Configure(id, label, trigger, target, effects, cost,
                    denominator == 0 ? 0 : 1, denominator, note);
                return skill;
            }

            SkillData Defense(string id, string label, int cost, Effect effect, string note = "",
                SkillTrigger trigger = SelfHealthAtOrBelow, TargetRule target = Self, int denominator = 2)
                => Skill(id + "-def", label, trigger, target, cost, denominator, note,
                    new[] { effect });

            SkillData Ult(string id, string label, TargetRule target, Effect effect, string note = "", Effect second = null)
                => Skill(id + "-ult", label, ManaFull, target, 0, 0, note,
                    second == null ? new[] { effect } : new[] { effect, second });

            UnitData Unit(string id, string label, BoardRow row, int hp, int attack, int armor, int speed,
                int mana = 0, string basic = "Attaque", SkillData defense = null, SkillData ult = null,
                int cost = 0, Race race = Race.None, Element element = Element.None,
                int start = 0, int steal = 0, string note = "", TargetRule? target = null,
                int manaPerHitTaken = -1, SkillData onDeath = null, Effect onHit = null, SkillData phaseTwo = null)
            {
                var effects = new List<Effect> { new Effect(EffectKind.Damage, percent: 100) };
                if (steal > 0) effects.Add(new Effect(EffectKind.ManaSteal, steal));
                if (onHit != null) effects.Add(onHit);
                var offensive = Skill(id + "-off", basic, EveryTurn,
                    target ?? (row == Front ? EnemyMelee : EnemyRanged), 0, 0, note, effects.ToArray());
                var unit = Entry<UnitData>(id);
                unit.Configure(id, label, race, element, cost, row, hp, attack, armor, speed,
                    mana, offensive, defense, ult, start, manaPerHitTaken: manaPerHitTaken, onDeath: onDeath, phaseTwo: phaseTwo);
                return unit;
            }

            Effect Damage(int n) => new Effect(EffectKind.Damage, n);
            Effect Heal(int n) => new Effect(EffectKind.Heal, n);
            Effect Shield(int n) => new Effect(EffectKind.Shield, n);

            var spawn = Unit("rejeton", "Rejeton des profondeurs", Front, 30, 5, 1, 5);
            Unit("objet-anime", "Objet animé", Front, 20, 4, 1, 4);
            Unit("brok", "Raider Brok", Front, 60, 6, 1, 5, 60, "Coup de hache",
                Defense("brok", "Mur de terre", 20, Shield(15), "Tous les voisins au lieu d’un seul.", target: SelfAndAdjacentAllies),
                Ult("brok", "Tourbillon enragé", EnemyFrontRow, Damage(8)), 2, Race.Dwarf, Element.Earth);
            var thierry = Unit("thierry", "Thierry", Front, 42, 5, 0, 6, 50, "Coup de lance",
                Defense("thierry", "Roulade", 15, new Effect(EffectKind.NegateNextHit)),
                Ult("thierry", "Charge de Razolnilas", EnemyColumn, Damage(12)), 1, Race.Wombrat, Element.Earth);
            Unit("ignaf", "Ignaf", Front, 96, 11, 2, 3, 70, "Poing de roche",
                Defense("ignaf", "Peau de roche", 20, new Effect(EffectKind.ArmorBuff, 4, durationTicks: 40)),
                Ult("ignaf", "Éboulement d’Onyxguard", EnemyFrontRow, Damage(8), second: new Effect(EffectKind.Stun, 20)), 3, Race.Giant, Element.Earth);
            Unit("haraald", "Haraald", Front, 55, 3, 2, 4, 50, "Coup de bouclier",
                Defense("haraald", "Provocation", 15, new Effect(EffectKind.Taunt, 40),
                    trigger: AdjacentAllyHealthAtOrBelow),
                Ult("haraald", "Rempart", AllyFrontRow, Shield(10)), 1, Race.Dwarf, Element.Earth);
            Unit("invite", "L’Invité", Front, 36, 4, 1, 4, 55, "Coup de couvert",
                Defense("invite", "Drap épais", 15, Shield(10)),
                Ult("invite", "Place réservée", EnemyMelee, Damage(13), second: new Effect(EffectKind.Taunt, 15, scope: EffectScope.Self)),
                1, Race.Spirit, Element.Void, note: "En boudant, attire les coups.");
            Unit("fee", "Fée", Back, 36, 5, 0, 6, 60, "Étincelle",
                Defense("fee", "Rosée", 15, Heal(12)),
                Ult("fee", "Floraison", AllyMostWounded, new Effect(EffectKind.Regeneration, 8, count: 3)), 2, Race.Spirit, Element.Nature,
                onDeath: Skill("fee-mort", "Dernière lueur", OnDeath, AllyAll, 0, 0, "Vexée, revient en luciole.", Heal(6)));
            var spider = Unit("araignee", "Petite araignée", Front, 8, 2, 0, 5);
            Unit("elise", "Elise", Back, 44, 7, 0, 5, 60, "Fil de soie",
                Defense("elise", "Mue", 15, Shield(14)),
                Ult("elise", "Cocon", EnemyRanged, new Effect(EffectKind.Poison, 5, count: 3), second: new Effect(EffectKind.Stun, 20)),
                3, Race.GoblinSpirit, Element.Poison,
                onDeath: Skill("elise-mort", "Éclosion", OnDeath, Self, 0, 0, "", new Effect(EffectKind.Summon, summonUnit: spider)));
            // #104 · lot D du roster JDR : Reflets et Ordre du Dernier Rempart.
            Unit("idole", "L’Idole", Back, 40, 5, 0, 5, 75, "Éclat de miroir",
                Defense("idole", "Reflet poli", 20, Shield(14)),
                Ult("idole", "Face à face", EnemyHighestAttack, new Effect(EffectKind.Charm, 40), "Le plus gros bras ennemi frappe son propre reflet."),
                3, Race.None, Element.Crystallization);
            // #188 · Épiques des JDR de Woody.
            Unit("nerath", "Nerath Pyrlos", Front, 78, 8, 1, 4, 80, "Entaille",
                Defense("nerath", "Absorption d’âme", 20, Heal(16)),
                Ult("nerath", "Lame du néant", EnemyLowestHealth, Damage(36)),
                4, Race.Human, Element.Void);
            Unit("ryujin", "Ryujin", Back, 48, 7, 0, 3, 85, "Éclair",
                Defense("ryujin", "Œil du cyclone", 15, Shield(12)),
                Ult("ryujin", "Grain de Port-Vaillant", EnemyColumn, Damage(20),
                    second: new Effect(EffectKind.Stun, 15)),
                4, Race.None, Element.Nature);
            Unit("eldrichter", "Eldrichter WaterBellow", Front, 84, 6, 3, 3, 80, "Marteau du roi",
                Defense("eldrichter", "Eau de roche", 20, Shield(16)),
                Ult("eldrichter", "Les portes de StoneGuard", AllyFrontRow, Shield(20)),
                4, Race.Dwarf, Element.Earth);
            Unit("primas", "Primas", Front, 74, 8, 1, 5, 75, "Estoc",
                Defense("primas", "Garde royale", 15, Shield(14)),
                Ult("primas", "La botte du Faucon", EnemyMelee, Damage(24),
                    second: new Effect(EffectKind.Damage, 14, scope: EffectScope.WhileShielded)),
                4, Race.Human, Element.Celestial);
            Unit("kelemis", "Kelemis", Front, 82, 9, 1, 4, 85, "Taille",
                Defense("kelemis", "Fer froid", 20, Shield(16)),
                Ult("kelemis", "Frappe divine", EnemyHighestAttack, Damage(32),
                    second: new Effect(EffectKind.ArmorBuff, -1, durationTicks: 60)),
                4, Race.None, Element.Destruction);
            Unit("gileon", "Gileon Aebald", Back, 46, 6, 0, 4, 85, "Éclat",
                Defense("gileon", "Facette", 15, Shield(12)),
                Ult("gileon", "Les heures de verre", EnemyFrontRow, Damage(16),
                    second: new Effect(EffectKind.Slow, 25, count: 2)),
                4, Race.Human, Element.Crystallization);
            Unit("dalleva", "Dalleva", Front, 96, 6, 3, 3, 90, "Maillet",
                Defense("dalleva", "Joint de plomb", 20, Shield(20)),
                Ult("dalleva", "La voûte tient", EnemyBehindShieldedFront,
                    new Effect(EffectKind.Shield, 14, scope: EffectScope.AlliedFront),
                    "Avant allié +14 bouclier. 24 dégâts en face de chaque avant déjà protégé.", Damage(24)),
                5, Race.Dwarf, Element.Earth);
            Unit("maitre-brumes", "Le Maître des brumes", Back, 60, 6, 1, 4, 80, "Souffle blanc",
                Defense("maitre-brumes", "Voile des cimes", 15, Shield(14)),
                Ult("maitre-brumes", "Mer de brume", EnemyAll, Damage(24),
                    "Tous les ennemis perdent 20 mana.", new Effect(EffectKind.ManaDrain, 20)),
                5, Race.Dragon, Element.Void);
            Unit("don-gabriel", "Don Gabriel", Front, 84, 9, 2, 5, 80, "Estoc",
                Defense("don-gabriel", "Parade", 15, Shield(16)),
                Ult("don-gabriel", "Charge céleste", EnemyFrontRow, Damage(32),
                    "Soigne sa ligne de 18 PV.", new Effect(EffectKind.Heal, 18, scope: EffectScope.AlliedColumn)),
                5, Race.Human, Element.Celestial);
            Unit("mechambre", "Mèchambre", Back, 52, 5, 0, 4, 80, "Mèche vive",
                Defense("mechambre", "Cire froide", 15, Shield(14)),
                Ult("mechambre", "Les lits défaits", AllyAll, new Effect(EffectKind.Heal, 10, scope: EffectScope.FallenAllies),
                    "+5 PV par allié distinct tombé, hors invocations (maximum deux)."),
                5, Race.Spirit, Element.Nature);
            Unit("mere-braisiere", "Mère Braisière", Front, 91, 7, 2, 4, 85, "Poêlon",
                Defense("mere-braisiere", "Couvercle", 20, Shield(18)),
                Ult("mere-braisiere", "La grande flambée", EnemyFrontOnly,
                    new Effect(EffectKind.Heal, 16, scope: EffectScope.SelfAndNeighbours),
                    "+6 dégâts par voisin effectivement soigné (maximum trois).", Damage(10)),
                5, Race.Giant, Element.Flame);
            Unit("virecric", "Virecric", Back, 55, 6, 1, 4, 90, "Battant",
                Defense("virecric", "Ressort de sûreté", 15, Shield(14)),
                Skill("virecric-ult", "À toute volée", ManaFull, AllyFrontRow, 0, 0, "",
                    new Effect(EffectKind.ManaGain, 30, scope: EffectScope.DirectFront),
                    new Effect(EffectKind.Shield, 18, scope: EffectScope.DirectFront),
                    new Effect(EffectKind.ManaGain, 10, scope: EffectScope.OtherFront)),
                5, Race.Gnome, Element.Gravity);
            Unit("sourdent", "Sourdent", Front, 82, 9, 1, 5, 85, "Morsure",
                Defense("sourdent", "Fourreau creux", 20, Shield(16)),
                Ult("sourdent", "Le dernier cran", EnemyHighestAttack,
                    new Effect(EffectKind.Damage, 24, scope: EffectScope.HalfMana),
                    "À mi-jauge ou moins, dégâts doublés et Mutisme pendant une action.",
                    new Effect(EffectKind.Mute, 1, count: 1, scope: EffectScope.HalfMana)),
                5, Race.Human, Element.Void);
            Unit("enversiere", "L’Enversière", Back, 46, 8, 0, 5, 80, "Flèche de verre",
                Defense("enversiere", "Tain d’argent", 15, Shield(12)),
                Ult("enversiere", "L’autre côté", EnemyRangedColumn, Damage(18),
                    "Si les deux rangs sont occupés, 28 dégâts à chacun.",
                    new Effect(EffectKind.Mark, 25, count: 2)),
                5, Race.None, Element.Crystallization);
            Unit("simplepaul", "Simple Paul", Back, 45, 4, 0, 3, 90, "Pichenette",
                Defense("simplepaul", "Sieste", 20, Shield(16)),
                Ult("simplepaul", "Réveil de l’Ancien", EnemyAll, Damage(52), "Lent à se réveiller, puis frappe tout le monde."),
                5, Race.Human, Element.Abyssal);
            Unit("elena", "Elena", Front, 62, 4, 2, 4, 60, "Rapport de mission",
                Defense("elena", "Bouclier de guilde", 15, Shield(14)),
                Ult("elena", "Ordre de mission", AllyFrontRow, Shield(15), "Tout l’avant allié se met à couvert."),
                2, Race.Human, Element.Earth);
            Unit("rayat", "Rayât", Back, 30, 5, 0, 6, 50, "Flèche de traque",
                Defense("rayat", "Raccourci", 10, Shield(8)),
                Ult("rayat", "Piste cachée", EnemyBackRowLowestHealth, Damage(12)), 1, Race.Human, Element.Nature,
                target: EnemyBackRowFirst);
            Unit("toltaak", "Toltaak", Front, 85, 9, 1, 4, 80, "Griffe dorée",
                Defense("toltaak", "Écailles d’or", 20, Shield(16)),
                Ult("toltaak", "Voix ennemie", EnemyColumn, Damage(20), "Frappe toute une ligne ennemie."),
                4, Race.Dragon, Element.Destruction);
            // #105 · Gardiens du Labyrinthe.
            Unit("porte", "Porte parlante", Front, 78, 3, 3, 3, 60, "Coup de battant",
                Defense("porte", "Double verrou", 15, Shield(16)),
                Ult("porte", "Quel courant d’air", Self, new Effect(EffectKind.Taunt, 30)),
                2, Race.None, Element.Crystallization);
            Unit("tronc", "Tronc vivant", Front, 58, 4, 2, 3, 50, "Coup de branche",
                Defense("tronc", "Écorce épaisse", 15, Shield(10)),
                Ult("tronc", "Racines nouées", EnemyMelee, new Effect(EffectKind.Stun, 20)),
                1, Race.None, Element.Nature);
            Unit("harpie", "Harpie", Back, 32, 5, 0, 6, 55, "Serre affûtée",
                Defense("harpie", "Duvet", 15, Shield(8)),
                Ult("harpie", "Fausse note", EnemyFrontRow, Damage(8)),
                1, Race.None, Element.Celestial);
            Unit("faconneur", "Façonneur ailé", Back, 44, 6, 0, 6, 60, "Trait de lumière",
                Defense("faconneur", "Ailes repliées", 15, Shield(14)),
                Ult("faconneur", "Modelage express", EnemyHighestAttack, new Effect(EffectKind.Stun, 35)),
                3, Race.None, Element.Gravity);
            Unit("taverniere", "Tavernière", Back, 46, 4, 1, 4, 65, "Coup de louche",
                Defense("taverniere", "Tablier doublé", 15, Shield(12)),
                Ult("taverniere", "Ragoût maison", AllyMostWounded, Heal(26)),
                2, Race.Human, Element.Flame);
            Unit("bibliothecaire", "Bibliothécaire", Back, 42, 6, 0, 6, 55, "Gros volume",
                Defense("bibliothecaire", "Reliure cuir", 15, Shield(12)),
                Ult("bibliothecaire", "Prêt prolongé", EnemyHighestMana, new Effect(EffectKind.ManaDrain, 40),
                    second: new Effect(EffectKind.Corruption, 4, count: 3)),
                3, Race.None, Element.Poison);
            Unit("canon", "Canon à éther", Back, 48, 7, 1, 3, 90, "Étincelle",
                Defense("canon", "Blindage", 15, Shield(14)),
                Ult("canon", "Rayon d’éther", EnemyColumn, Damage(34)),
                4, Race.None, Element.Destruction);
            // Seredon Steinhart, père d'Aurun (demande de Woody, 14/12) : chef de la garde rapprochée, lances de lumière.
            Unit("seredon", "Seredon", Front, 80, 6, 2, 4, 80, "Lance d’argent",
                Defense("seredon", "Garde du Faucon", 20, Shield(18)),
                Ult("seredon", "Phalange illuminée", AllyAll, Shield(12), "Des lances de lumière entourent l’équipe."),
                4, Race.Human, Element.Celestial);
            // #103 · lot C du roster JDR : l'Atelier de Gromvir et la Chope salée.
            Unit("herdoick", "Herdoick", Back, 42, 4, 1, 4, 60, "Clé de serrage",
                Defense("herdoick", "Plan de repli", 15, Shield(10)),
                Ult("herdoick", "Plan de bataille", AllyFrontRow, new Effect(EffectKind.Haste, 30, count: 3)),
                2, Race.Dwarf, Element.Gravity);
            Unit("peikko", "Peikko", Back, 38, 6, 0, 5, 70, "Boulon lancé",
                Defense("peikko", "Bricolage", 15, Shield(8)),
                Ult("peikko", "Tourelle instable", EnemySplash, Damage(16), "Marque la cible et ses voisins.", new Effect(EffectKind.Mark, 25, count: 2)),
                2, Race.Hobgoblin, Element.Destruction);
            Unit("ipapip", "Ipapip", Back, 36, 6, 0, 5, 80, "Éclat de givre",
                Defense("ipapip", "Bulle de temps", 20, Shield(12)),
                Ult("ipapip", "Temps gelé", EnemyRanged, new Effect(EffectKind.Freeze, 1, count: 3), "La cible passe son tour puis résiste au Gel."),
                3, Race.Gnome, Element.Crystallization);
            Unit("nalthevos", "Le Nalthevos", Front, 95, 7, 3, 3, 80, "Coup de piston",
                Defense("nalthevos", "Soupape", 20, Shield(20)),
                Ult("nalthevos", "Pleine vapeur", EnemyFrontRow, Damage(10), "Pousse l’avant ennemi d’une case.", new Effect(EffectKind.SwapRows)),
                3, Race.None, Element.Gravity);
            Unit("tavernier", "Tavernier", Front, 50, 4, 1, 4, 60, "Coup de louche",
                Defense("tavernier", "Tablier épais", 15, Shield(10)),
                Ult("tavernier", "Soupe brûlante", SelfAndAdjacentAllies, Heal(14),
                    second: new Effect(EffectKind.Burn, 3, scope: EffectScope.MeleeEnemy, count: 3)),
                1, Race.Human, Element.Flame);
            Unit("ricksack", "Ricksack", Back, 42, 5, 0, 6, 55, "Coup de canne",
                Defense("ricksack", "Garde du régent", 15, Shield(10)),
                Ult("ricksack", "À la vôtre !", AllyFrontRow, new Effect(EffectKind.AttackBuff, 3), "Pour tout le combat."),
                2, Race.Human, Element.Poison);
            // #102 · lot B du roster JDR : le culte de Gabou et ses kobolds.
            Unit("kobold", "Kobold mineur", Front, 32, 3, 1, 4, 50, "Coup de pioche",
                Defense("kobold", "Tête dure", 15, Shield(8)),
                Ult("kobold", "Coup de grisou", EnemyMelee, Damage(10)), 1, Race.Goblin, Element.Flame,
                onDeath: Skill("kobold-mort", "Trou de mine", OnDeath, EnemyMelee, 0, 0, "L’ennemi d’en face trébuche.",
                    new Effect(EffectKind.Stun, 25)));
            Unit("cultiste", "Frère repenti", Back, 34, 5, 0, 5, 60, "Dague émoussée",
                Defense("cultiste", "Robe rouge", 15, Shield(10)),
                Ult("cultiste", "Pénitence", EnemyLowestHealth, Damage(14)), 2, Race.Goblin, Element.Abyssal,
                onDeath: Skill("cultiste-mort", "Dernier don", OnDeath, AllyAll, 0, 0, "Double le don de mana gobelin.",
                    new Effect(EffectKind.ManaGain, 15)));
            Unit("nox", "Nox", Front, 50, 8, 0, 6, 50, "Dague du Néant",
                Defense("nox", "Voix intérieure", 20, new Effect(EffectKind.NegateNextHit), trigger: LethalHit, denominator: 0),
                Ult("nox", "Annihilation téléportée", EnemyLowestHealth, Damage(20)), 3, Race.Goblin, Element.Void, steal: 5);
            Unit("fab", "Fab", Front, 68, 7, 1, 4, 80, "Griffe solaire",
                Defense("fab", "Crinière d’or", 20, Shield(12)),
                Ult("fab", "Rugissement du lion", AllyFrontRow, Shield(10)), 3, Race.Lycanthrope, Element.Celestial);
            Unit("lysanne", "Sœur Lysanne", Back, 36, 4, 0, 5, 80, "Trait sacré",
                Defense("lysanne", "Dernier rempart", 15, Shield(10), "Ressuscite aussi le premier autre allié tombé à 25 % de ses PV, une fois par combat.",
                    AllyHealthAtOrBelow, AllyMostWounded),
                Ult("lysanne", "Sanctuaire", AllyAll, Shield(7)), 2, Race.Human, Element.Celestial);
            var tide = Unit("maree", "Esprit des marées", Front, 20, 4, 0, 4, race: Race.Spirit, element: Element.Abyssal);
            Unit("yunnah", "Yunnah", Back, 38, 5, 0, 6, 60, "Écume",
                Defense("yunnah", "Brume saline", 15, Shield(10)),
                Ult("yunnah", "Flux et reflux", EnemyRanged, new Effect(EffectKind.SwapRows),
                    "Attire ou repousse sa cible et appelle un esprit des marées.", new Effect(EffectKind.Summon, summonUnit: tide)),
                2, Race.Human, Element.Abyssal);
            Unit("dorchadas", "Dorchadas", Back, 35, 6, 0, 5, 60, "Trait d’ombre",
                Defense("dorchadas", "Silence", 20, new Effect(EffectKind.NegateNextUltimate), trigger: FirstEnemyUltimate, denominator: 0),
                Ult("dorchadas", "Voile noir", EnemyHighestMana, Damage(10),
                    second: new Effect(EffectKind.ManaDrain, int.MaxValue)), 2, Race.Human, Element.Void);
            Unit("crocs", "Crocs-de-Suie", Back, 34, 6, 0, 5, 55, "Bombe artisanale",
                Defense("crocs", "Fumigène", 15, new Effect(EffectKind.Stealth, 24)),
                Ult("crocs", "Grand pétard", EnemySplash, new Effect(EffectKind.Damage, 10, scope: EffectScope.PrimaryTarget),
                    second: new Effect(EffectKind.Damage, 5, scope: EffectScope.SecondaryTargets)),
                1, Race.Goblin, Element.Flame);
            Unit("brikk", "Brikk la Clé", Back, 46, 5, 0, 4, 60, "Clé à molette lancée",
                Defense("brikk", "Réparation", 20, Heal(15), "Sans restriction de voisinage.", AllyHealthAtOrBelow, AllyMostWounded),
                Ult("brikk", "Piège à ressort", EnemyMelee, Damage(8), second: new Effect(EffectKind.Stun, 30)),
                2, Race.Hobgoblin, Element.Gravity);
            Unit("dagslys", "Dagslys", Back, 35, 4, 0, 5, 60, "Rayon de lumière",
                Defense("dagslys", "Prière", 20, Heal(20), "Cible la plus blessée.", AllyHealthAtOrBelow, AllyMostWounded, 3),
                Ult("dagslys", "Aube", AllyAll, Heal(12)), 2, Race.Human, Element.Celestial);
            Unit("miguel", "Miguel Karolos", Back, 45, 5, 0, 5, 70, "Chanson moqueuse",
                Defense("miguel", "Esquive de comptoir", 10, new Effect(EffectKind.NegateNextHit), trigger: FirstHitReceived, denominator: 0),
                Ult("miguel", "Appel des profondeurs", AllyAll, new Effect(EffectKind.Summon, summonUnit: spawn),
                    second: Heal(8)),
                3, Race.Human, Element.Abyssal, start: 10);
            Unit("auron", "Aurun", Front, 70, 6, 1, 5, 60, "Épée d’argent",
                Defense("auron", "Garde du Faucon", 20, Shield(20)),
                Ult("auron", "Essence partagée", EnemyMelee, Damage(14),
                    second: new Effect(EffectKind.Heal, 10, scope: EffectScope.Self)),
                race: Race.Human, element: Element.Celestial);

            // Chefs du Rival et formations fixes, par acte.
            Unit("goule", "Goule", Front, 27, 4, 0, 4, basic: "Griffes",
                onHit: new Effect(EffectKind.Bleed, 2, count: 2));
            Unit("chandelier", "Chandelier hanté", Back, 23, 4, 0, 5, 40,
                ult: Ult("chandelier", "Cire brûlante", EnemyFrontRow, new Effect(EffectKind.Burn, 2, count: 2)));
            Unit("majordome", "Majordome spectral", Front, 36, 4, 1, 4, 40,
                ult: Ult("majordome", "À ton service", AllyMostWounded, Shield(10),
                    second: new Effect(EffectKind.Taunt, 18, scope: EffectScope.Self)));
            Unit("rats", "Nuée de rats", Front, 19, 3, 0, 7, basic: "Morsures");

            Unit("araignee-tombes", "Araignée des tombes", Front, 30, 4, 0, 5, basic: "Crochets",
                onHit: new Effect(EffectKind.Poison, 2, count: 3));
            Unit("pretre-corrompu", "Prêtre corrompu", Back, 30, 5, 0, 5, 40,
                ult: Ult("pretre-corrompu", "Dîme noire", EnemyHighestMana, new Effect(EffectKind.Corruption, 5, count: 3)));
            Unit("golem-os", "Golem d’ossements", Front, 78, 6, 3, 3, 50,
                ult: Ult("golem-os", "Éclats d’os", EnemyMelee, Damage(6),
                    second: new Effect(EffectKind.SoulLink, 1, count: 2)));
            Unit("feu-follet", "Feu follet", Back, 24, 3, 0, 5, 50,
                defense: Defense("feu-follet", "Esquive", 0, new Effect(EffectKind.NegateNextHit),
                    trigger: FirstHitReceived, denominator: 0),
                ult: Ult("feu-follet", "Lueur", AllyAll, new Effect(EffectKind.Regeneration, 3, count: 2)));

            Unit("chevalier-noir", "Chevalier noir", Front, 83, 8, 3, 3, 60,
                defense: Defense("chevalier-noir", "Garde noire", 0, new Effect(EffectKind.NegateNextUltimate),
                    trigger: FirstEnemyUltimate, denominator: 0),
                ult: Ult("chevalier-noir", "Charge", EnemyColumn, Damage(9),
                    second: new Effect(EffectKind.Mute, 1, count: 1)));
            Unit("sorciere-sang", "Sorcière de sang", Back, 33, 6, 0, 5, 50,
                ult: Ult("sorciere-sang", "Bain de sang", EnemyLowestHealth, Damage(9),
                    second: new Effect(EffectKind.Heal, 9, scope: EffectScope.Self)),
                onHit: new Effect(EffectKind.Bleed, 3, count: 2));
            Unit("gargouille", "Gargouille", Front, 85, 7, 3, 3,
                defense: Defense("gargouille", "Pétrification", 0, new Effect(EffectKind.NegateNextHit),
                    trigger: LethalHit, denominator: 0));
            Unit("heraut", "Héraut du duc", Back, 34, 5, 1, 5, 60,
                ult: Ult("heraut", "Fanfare", AllyAll, new Effect(EffectKind.AttackBuff, 2)), start: 30);

            Unit("chandelier-mere", "Chandelier-mère", Back, 300, 10, 2, 5, 60,
                ult: Ult("chandelier-mere", "Flammèches", EnemyFrontRow, new Effect(EffectKind.Burn, 4, count: 2)),
                start: 20, manaPerHitTaken: 2,
                phaseTwo: Ult("incendie", "Incendie", EnemyAll, new Effect(EffectKind.Burn, 7, count: 3)));

            var warrior = Unit("guerrier", "Squelette guerrier", Front, 30, 5, 1, 4);
            Unit("archer", "Squelette archer", Back, 24, 5, 0, 5);
            Unit("slime", "Slime", Front, 30, 4, 0, 4);
            Unit("petit-slime", "Petit slime", Front, 8, 3, 0, 4);
            Unit("spectre", "Spectre (Restant)", Front, 40, 6, 0, 5, 80, steal: 10,
                ult: Ult("spectre", "Plainte", EnemyFrontRow, Damage(5)));
            Unit("alchimiste", "Alchimiste de l’Église", Back, 30, 3, 0, 5, 40,
                ult: Ult("alchimiste", "Élixir noir", AllyAll, Heal(10), second: new Effect(EffectKind.AttackBuff, 3)));
            Unit("ysold", "Ysold la succube", Back, 140, 7, 1, 5, 60, "Baiser volé",
                Defense("ysold", "Voile de séduction", 20, Shield(25)),
                Ult("ysold", "Charme", EnemyHighestAttack, new Effect(EffectKind.Charm, 40)),
                start: 20, steal: 5, manaPerHitTaken: 2);
            Unit("varimas", "Varimas, duc des Haukke", Back, 300, 10, 2, 5, 80, "Main du joueur d’échecs",
                Defense("varimas", "Roque", 20, Shield(30), "Sans échange avec la Tour d’os."),
                Ult("varimas", "Échec et mat", EnemyLowestHealth, Damage(30), "Sans priorité aux unités isolées."),
                manaPerHitTaken: 2);
            Unit("tour", "Tour d’os", Front, 80, 6, 3, 3);
            Unit("pion", "Pion d’ébène", Front, 35, 5, 1, 4);
            Unit("fou", "Fou d’ébène", Back, 30, 6, 0, 5, target: EnemyBackRowFirst, note: "Sans priorité aux faibles PV.");

            Entry<SynergyData>("terre").Configure("terre", "Terre", Element.Earth, new[]
            {
                new Tier(2, "Avant Terre · 8 bouclier au départ."),
                new Tier(4, "Avant Terre · 18 au lieu de 8. Premier Ultime · 4 bouclier à l’arrière."),
                new Tier(6, "Premier Ultime · ralentit tous les ennemis de 30 % pour 2 actions.")
            });
            Entry<SynergyData>("neant").Configure("neant", "Néant", Element.Void, new[]
            {
                new Tier(2, "Priorité arrière et vol de 3 mana."),
                new Tier(4, "Vol de 6 mana. Premier Ultime · retire 25 mana à l’arrière adverse.")
            });
            Entry<SynergyData>("gobelins").Configure("gobelins", "Peuple gobelin", Element.None, new[]
            {
                new Tier(2, "Départ · 1 mana. Mort gobeline · 1 mana à tous."),
                new Tier(4, "Départ · 6. Mort · 8. Premier Ultime · 8 mana à l’avant."),
                new Tier(6, "Premier Ultime · hâte de 25 % pour 2 actions à tous."),
                new Tier(8, "Premier Ultime · 60 mana à tous.")
            }, Race.Goblin, Race.Hobgoblin, Race.GoblinSpirit);
            Entry<SynergyData>("esprits").Configure("esprits", "Esprits du manoir", Element.None, new[]
            {
                new Tier(2, "Le premier Esprit tombé revient à 1 PV et demi-attaque."),
                new Tier(4, "Premier Ultime · retire 8 mana à tous les ennemis. Chaque allié esquive un coup.")
            }, Race.Spirit, Race.GoblinSpirit);
            Entry<SynergyData>("celeste").Configure("celeste", "Céleste", Element.Celestial, new[]
            {
                new Tier(2, "Halo · 10 bouclier et 10 mana au départ."),
                new Tier(4, "Halo doublé. Premier Ultime · soigne l’avant de 5 PV."),
                new Tier(6, "Premier Ultime · chacun bloque le prochain Ultime reçu.")
            });
            Entry<SynergyData>("atelier").Configure("atelier", "Atelier de Gromvir", new[]
            {
                new Tier(2, "Remontage · 25 mana à l’allié devant chaque artisan."),
                new Tier(4, "Départ · 12 mana à l’arrière."),
                new Tier(6, "Départ · hâte de 40 % pour tous, 3 actions.")
            }, CombatFamilies.Atelier);
            Entry<SynergyData>("chope").Configure("chope", "La Chope salée", new[]
            {
                new Tier(2, "Premier coup de chaque membre · soigne les voisins de 9 PV."),
                new Tier(4, "Premier Ultime · soigne tous les alliés de 8 PV."),
                new Tier(6, "Premier Ultime · tous récupèrent 10 PV pendant 3 actions.")
            }, CombatFamilies.Chope);
            Entry<SynergyData>("reflets").Configure("reflets", "Reflets", new[]
            {
                new Tier(2, "Premier Ultime · un autre Reflet gagne une demi-jauge."),
                new Tier(4, "Premier Ultime · retire 10 mana à tous les ennemis."),
                new Tier(6, "Premier Ultime · 40 mana à tous les alliés.")
            }, CombatFamilies.Reflets);
            Entry<SynergyData>("ordre").Configure("ordre", "Ordre du Dernier Rempart", new[]
            {
                new Tier(2, "Relève · premier membre frappé, 10 bouclier aux voisins."),
                new Tier(4, "Relève · 10 bouclier à l’avant."),
                new Tier(6, "Relève · les alliés à l’arrière esquivent un coup."),
                new Tier(8, "Relève · chacun bloque le prochain Ultime reçu.")
            }, CombatFamilies.Ordre);
            Entry<SynergyData>("labyrinthe").Configure("labyrinthe", "Gardiens du Labyrinthe", new[]
            {
                new Tier(2, "Détour · premier coup fatal hors invocation, survit à 1 PV et change de case si possible."),
                new Tier(4, "Détour · ralentit l’avant adverse de 20 % pour 2 actions."),
                new Tier(6, "Détour · retire 30 mana à tous les ennemis."),
                new Tier(8, "Détour · étourdit tous les ennemis 30 instants.")
            }, CombatFamilies.Labyrinthe);
            Entry<SynergyData>("prismatiques").Configure("prismatiques", "Prismatiques", new[]
            {
                new Tier(2, "Départ · 7 mana par autre famille active (6 max) pour chaque Prisme."),
                new Tier(4, "Premier Ultime · 3 bouclier à tous par autre famille active (6 max).")
            }, CombatFamilies.Prismatiques);
            Entry<SynergyData>("claveau").Configure("claveau", "Claveau", new[]
            {
                new Tier(1, "Dalleva frappe en face de chaque avant déjà protégé lors de son Ultime.")
            }, new[] { "dalleva" });
            Entry<SynergyData>("pitons").Configure("pitons", "Les Pitons Chantants", new[]
            {
                new Tier(1, "La brume retire 20 mana à chaque ennemi lors de l’Ultime.")
            }, new[] { "maitre-brumes" });
            Entry<SynergyData>("pegase").Configure("pegase", "Pégase de lumière", new[]
            {
                new Tier(1, "La charge soigne les alliés de la ligne de Gabriel de 18 PV.")
            }, new[] { "don-gabriel" });
            Entry<SynergyData>("veille").Configure("veille", "Veillée", new[]
            {
                new Tier(1, "Chaque allié tombé hors invocation ajoute 5 PV au soin de Mèchambre (deux maximum).")
            }, new[] { "mechambre" });
            Entry<SynergyData>("flambee").Configure("flambee", "Flambée", new[]
            {
                new Tier(1, "Chaque voisin soigné ajoute 6 dégâts à la flambée (trois maximum).")
            }, new[] { "mere-braisiere" });
            Entry<SynergyData>("sonnerie").Configure("sonnerie", "Sonnerie", new[]
            {
                new Tier(1, "L’allié devant Virecric reçoit 30 mana et 18 de bouclier au lieu de 10 mana.")
            }, new[] { "virecric" });
            Entry<SynergyData>("cran").Configure("cran", "Dernier cran", new[]
            {
                new Tier(1, "À mi-jauge ou moins, Sourdent inflige 48 dégâts et impose Mutisme pour une action.")
            }, new[] { "sourdent" });
            Entry<SynergyData>("tain").Configure("tain", "Double reflet", new[]
            {
                new Tier(1, "L’Enversière inflige 28 dégâts à chaque ennemi d’une ligne qui en compte au moins deux.")
            }, new[] { "enversiere" });
            Entry<SynergyData>("dormeur").Configure("dormeur", "Le Dormeur", new[]
            {
                new Tier(1, "Départ · 4 bouclier à tous. Premier Réveil de Paul · soigne le groupe de 12 PV.")
            }, CombatFamilies.Dormeur);
            Entry<RelicData>("razolnilas").Configure("razolnilas", "Razolnilas", attack: 3, specialBearer: thierry, extraAttack: 2);
            Entry<RelicData>("sceau").Configure("sceau", "Sceau de contrôle", mana: 20);
            Entry<RelicData>("orbe").Configure("orbe", "Orbe abyssale", health: 20);
            Entry<RelicData>("broche").Configure("broche", "Broche du Faucon doré", starterOnly: true);

            PrototypeManor.AddLongEntries(warrior, Entry<UnitData>, Entry<SkillData>, Entry<ItemData>);
            var database = Asset<GameDatabase>("GameDatabase");
            database.Configure(settings, entries);
            var errors = database.Validate();
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));
            return database;
        }
    }
}
