using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Data
{
    /// <summary>Une seule impulsion par recrue, au premier offensif du combat.</summary>
    public static class PrototypeAwakenings
    {
        public sealed class Set
        {
            public Set(AwakeningDefinition first, AwakeningDefinition second)
            {
                Awakenings = new[] { first, second };
            }

            public IReadOnlyList<AwakeningDefinition> Awakenings { get; }
        }

        public static string Flavor(string id) => Lines.TryGetValue(id, out var line) ? line : "";
        private static readonly Dictionary<string, string> Lines = new()
        {
            ["brok.1"] = "La pierre rend le coup.",
            ["brok.2"] = "Les morts font bloc.",
            ["thierry.1"] = "La cloche choisit son mort.",
            ["thierry.2"] = "La mort trébuche.",
            ["nox.1"] = "Le rideau frémit à peine.",
            ["nox.2"] = "Le tombeau attendra.",
            ["fab.1"] = "Le prédateur achève et reprend son souffle.",
            ["fab.2"] = "Sa crinière flamboie quand le combat dure.",
            ["lysanne.1"] = "La flamme blanche calme les ardeurs.",
            ["lysanne.2"] = "Tant que brûle la lampe, la garde veille.",
            ["yunnah.1"] = "La vague tire les chevilles vers le large.",
            ["yunnah.2"] = "L’embrun efface sa silhouette du quai.",
            ["dorchadas.1"] = "Le verre épie les vivants.",
            ["dorchadas.2"] = "Même l’écho se tait.",
            ["crocs.1"] = "Le cristal pleut sur le bal.",
            ["crocs.2"] = "Il ne reste que la fumée.",
            ["invite.1"] = "L’argenterie change de main.",
            ["invite.2"] = "Personne ne touche à sa place.",
            ["fee.1"] = "Ses ailes sèment une poussière douce.",
            ["fee.2"] = "Les feuilles boivent avant l’aube.",
            ["elise.1"] = "La soie colle avant même la morsure.",
            ["elise.2"] = "Elle laisse son enveloppe vide entre vos doigts.",
            ["idole.1"] = "Qui s’écarte du groupe ne voit plus que soi.",
            ["idole.2"] = "Le coup ricoche sur le verre poli.",
            ["primas.1"] = "Le faucon étend ses ailes.",
            ["primas.2"] = "La pointe devance le salut.",
            ["kelemis.1"] = "Une fissure court sur le métal.",
            ["kelemis.2"] = "Le fer chante dans le froid.",
            ["gileon.1"] = "La dernière minute s’étire.",
            ["gileon.2"] = "Le cristal rend un peu d’été.",
            ["nerath.1"] = "La plaie se souvient du fer.",
            ["nerath.2"] = "Une voix lui prête son souffle.",
            ["ryujin.1"] = "Le vent tombe du mauvais côté.",
            ["ryujin.2"] = "Les voiles se gonflent au port.",
            ["eldrichter.1"] = "Le roi ferme la dernière porte.",
            ["eldrichter.2"] = "La source coule encore sous la pierre.",
            ["sourdent.1"] = "La pince mord la jauge.",
            ["sourdent.2"] = "Le fourreau se referme.",
            ["enversiere.1"] = "Le verre entaille la peau.",
            ["enversiere.2"] = "Le reflet prend de l’avance.",
            ["mechambre.1"] = "La veilleuse brûle encore.",
            ["mechambre.2"] = "Sous la cire, les cœurs battent.",
            ["mere-braisiere.1"] = "Attention, le manche est chaud !",
            ["mere-braisiere.2"] = "Du rab pour toute la tablée !",
            ["virecric.1"] = "Le ressort fait un tour de plus.",
            ["virecric.2"] = "Le cuivre résonne dans les cuirasses.",
            ["dalleva.1"] = "La clef de voûte est en place.",
            ["dalleva.2"] = "Du mortier jusque sur les épaules.",
            ["don-gabriel.1"] = "Les sabots battent la mesure.",
            ["don-gabriel.2"] = "Une plume se pose sur la plaie.",
            ["maitre-brumes.1"] = "Le sentier disparaît.",
            ["maitre-brumes.2"] = "Le chant des Pitons reprend.",
            ["simplepaul.1"] = "Il ronfle de plus en plus fort.",
            ["simplepaul.2"] = "Pas moyen de le réveiller avant l’heure.",
            ["elena.1"] = "Chaque pas suit le manuel de la guilde.",
            ["elena.2"] = "Épaule contre épaule, la ligne ne plie pas.",
            ["rayat.1"] = "Une seule encoche pour deux silhouettes.",
            ["rayat.2"] = "La proie laisse sa trace dans la neige.",
            ["porte.1"] = "Elle n’aime pas qu’on entre sans frapper.",
            ["porte.2"] = "Trois tours de clé, et le pêne grince.",
            ["tronc.1"] = "Les bottes s’enfoncent dans l’humus.",
            ["tronc.2"] = "L’aubier se referme sur l’entaille.",
            ["harpie.1"] = "Un cri aigu, puis le trait rouge.",
            ["harpie.2"] = "Elle prend de la hauteur avant l’orage.",
            ["faconneur.1"] = "Il rabote l’élan de chaque adversaire.",
            ["faconneur.2"] = "Ses ailes brassent l’air de l’atelier.",
            ["taverniere.1"] = "Un pichet bien plein remet d’aplomb.",
            ["taverniere.2"] = "Elle ne laisse jamais un convive faiblir.",
            ["bibliothecaire.1"] = "Les marges noircissent sous les doigts.",
            ["bibliothecaire.2"] = "On ne crie pas devant les archives.",
            ["canon.1"] = "Le faisceau prépare la brèche avant la salve.",
            ["canon.2"] = "Le recul ne fait pas trembler l’affût.",
            ["toltaak.1"] = "L’or fond partout où sa patte se pose.",
            ["toltaak.2"] = "Aucune lame commune ne raye le trésor.",
            ["seredon.1"] = "Le père d’Aurun ne laisse aucun flanc ouvert.",
            ["seredon.2"] = "Un bouclier levé ne s’abaisse jamais.",
            ["herdoick.1"] = "Chaque rouage tourne à la seconde près.",
            ["herdoick.2"] = "L’établi ne connaît pas les temps morts.",
            ["peikko.1"] = "Il repère la plus grosse cible du tas.",
            ["peikko.2"] = "Ça fume, donc ça fonctionne.",
            ["ipapip.1"] = "Les aiguilles ralentissent à vue d’œil.",
            ["ipapip.2"] = "L’instant se fige juste avant l’impact.",
            ["nalthevos.1"] = "La vapeur fend le meilleur acier.",
            ["nalthevos.2"] = "Les rivets tiennent sous la pression.",
            ["tavernier.1"] = "Le bouillon éclabousse le premier venu.",
            ["tavernier.2"] = "Toujours une assiette chaude au comptoir.",
            ["ricksack.1"] = "Une goutte dans le verre, un sourire poli.",
            ["ricksack.2"] = "Il lève sa coupe et les lames s’aiguisent.",
            ["kobold.1"] = "Il sape la pierre sous vos pieds.",
            ["kobold.2"] = "Une étincelle suffit dans le tunnel.",
            ["cultiste.1"] = "Le remords ronge plus vite que le fer.",
            ["cultiste.2"] = "Chaque coup reçu nourrit la prière.",
            ["brikk.1"] = "Deux crânes, un seul tintement.",
            ["brikk.2"] = "La fissure se referme.",
            ["ignaf.1"] = "La pierre se fend sous ses poings.",
            ["ignaf.2"] = "La montagne ne recule jamais.",
            ["haraald.1"] = "Les écus se rejoignent.",
            ["haraald.2"] = "Le couloir résonne encore.",
            ["dagslys.1"] = "Les ombres cèdent au matin.",
            ["dagslys.2"] = "Le verre concentre le soleil.",
            ["miguel.1"] = "Le refrain porte les lames.",
            ["miguel.2"] = "Une dernière note pour le duc.",
            ["auron.1"] = "L’argent jaillit du fourreau.",
            ["auron.2"] = "Les armures répondent à son appel.",
        };

        private const EffectScope Allies = EffectScope.OpeningAllies, Enemies = EffectScope.OpeningEnemies;
        private static SkillEffect Bleed(int n) => SkillEffect.Lasting(EffectKind.Bleed, n, 2, Enemies);
        private static SkillEffect Poison(int n) => SkillEffect.Lasting(EffectKind.Poison, n, 3, Enemies);
        private static SkillEffect Burn(int n) => SkillEffect.Lasting(EffectKind.Burn, n, 2, Enemies);
        private static SkillEffect Corruption(int n) => SkillEffect.Lasting(EffectKind.Corruption, n, 3, Enemies);
        private static SkillEffect Regeneration(int n) => SkillEffect.Lasting(EffectKind.Regeneration, n, 3, Allies);
        private static SkillEffect Mark(int n) => SkillEffect.Lasting(EffectKind.Mark, n, 3, Enemies);
        private static SkillEffect Slow(int n) => SkillEffect.Lasting(EffectKind.Slow, n, 3, Enemies);
        private static SkillEffect Haste(int n) => SkillEffect.Lasting(EffectKind.Haste, n, 3, Allies);
        private static SkillEffect Attack(int n) => SkillEffect.AttackBuff(n, 160, Allies);
        private static SkillEffect Armor(int n) => SkillEffect.ArmorBuff(n, 160, Allies);
        private static SkillEffect Damage(int n) => SkillEffect.Damage(0, n, Enemies);
        private static SkillEffect Shield(int n) => SkillEffect.Shield(0, n, Allies);
        private static SkillEffect Stun(int n) => SkillEffect.Stun(n, Enemies);
        private static SkillEffect ManaGain(int n) => SkillEffect.ManaGain(n, Allies);
        private static SkillEffect ManaDrain(int n) => SkillEffect.ManaDrain(n, Enemies);

        private static string Describe(SkillEffect e)
        {
            int n = e.Flat;
            string effect = e.Kind switch
            {
                EffectKind.Bleed => $"Saignement ({n} × 2)",
                EffectKind.Poison => $"Poison ({n} × 3)",
                EffectKind.Burn => $"Brûlure ({n} × 2)",
                EffectKind.Corruption => $"Corruption ({n} × 3)",
                EffectKind.Regeneration => $"Régénération ({n} PV × 3)",
                EffectKind.Mark => $"Marque (+{n} % de dégâts subis, 3 actions)",
                EffectKind.Slow => $"Ralentissement ({n} %, 3 actions)",
                EffectKind.Haste => $"Hâte (+{n} %, 3 actions)",
                EffectKind.AttackBuff => $"+{e.StatAmount} ATQ pendant {n} instants",
                EffectKind.ArmorBuff => $"+{e.StatAmount} armure pendant {n} instants",
                EffectKind.Damage => $"{n} dégâts",
                EffectKind.Shield => $"{n} bouclier",
                EffectKind.Stun => $"Étourdissement pendant {n} instants",
                EffectKind.ManaGain => $"+{n} mana",
                EffectKind.ManaDrain => $"−{n} mana",
                _ => throw new System.ArgumentException(nameof(e))
            };
            return (e.Scope == Allies ? "Toute ton équipe · " : "Tous les ennemis · ") + effect;
        }

        private static Set Pair(string id, string first, SkillEffect a, string second, SkillEffect b) =>
            new Set(new AwakeningDefinition(id + ".1", first, Describe(a), SkillSlot.Offensive, extraEffects: new[] { a }),
                new AwakeningDefinition(id + ".2", second, Describe(b), SkillSlot.Offensive, extraEffects: new[] { b }));

        private static readonly Dictionary<string, Set> Sets = new()
        {
            ["brok"] = Pair("brok", "Haches en éventail", Bleed(5), "Cri de pillage", Haste(15)),
            ["thierry"] = Pair("thierry", "Ruée gobeline", Haste(15), "Bourse éventrée", Damage(8)),
            ["ignaf"] = Pair("ignaf", "Séisme", Stun(15), "Mur de basalte", Shield(10)),
            ["haraald"] = Pair("haraald", "Phalange", Shield(7), "Choc des écus", Slow(15)),
            ["invite"] = Pair("invite", "Banquet volé", ManaDrain(10), "Toast funeste", Poison(2)),
            ["fee"] = Pair("fee", "Pluie de pollen", Regeneration(3), "Essaim lumineux", Mark(15)),
            ["elise"] = Pair("elise", "Cocon collectif", Slow(12), "Venin de la reine", Poison(1)),
            ["idole"] = Pair("idole", "Miroirs solaires", Burn(2), "Prisme d’abondance", ManaGain(8)),
            ["primas"] = Pair("primas", "Ailes d’or", Shield(9), "Pointe vive", Haste(18)),
            ["kelemis"] = Pair("kelemis", "Fêlure", Mark(20), "Acier trempé", Attack(2)),
            ["gileon"] = Pair("gileon", "Heure suspendue", Slow(20), "Solstice", ManaGain(10)),
            ["nerath"] = Pair("nerath", "Plaie noire", Bleed(4), "Souffle emprunté", Regeneration(3)),
            ["ryujin"] = Pair("ryujin", "Vent debout", Slow(25), "Vent arrière", Haste(20)),
            ["eldrichter"] = Pair("eldrichter", "Herse", Armor(1), "Source royale", ManaGain(12)),
            ["sourdent"] = Pair("sourdent", "Dent creuse", ManaDrain(12), "Garde d’os", Shield(10)),
            ["enversiere"] = Pair("enversiere", "Éclats de verre", Bleed(5), "Reflet vif", Haste(18)),
            ["mechambre"] = Pair("mechambre", "Veilleuse", Regeneration(3), "Cocon de cire", Shield(8)),
            ["mere-braisiere"] = Pair("mere-braisiere", "Feu vif", Burn(5), "Deuxième service", Regeneration(3)),
            ["virecric"] = Pair("virecric", "Double tour", Haste(18), "Timbre de cuivre", Armor(1)),
            ["dalleva"] = Pair("dalleva", "Clef de voûte", Shield(8), "Mortier", Armor(1)),
            ["don-gabriel"] = Pair("don-gabriel", "Grand galop", Haste(15), "Plume dorée", Regeneration(3)),
            ["maitre-brumes"] = Pair("maitre-brumes", "Brouillard", Slow(15), "Chant des Pitons", ManaGain(8)),
            ["simplepaul"] = Pair("simplepaul", "Sommeil contagieux", Stun(13), "Réveil général", ManaGain(8)),
            ["elena"] = Pair("elena", "Ordre de marche", Haste(15), "Ligne de défense", Armor(1)),
            ["rayat"] = Pair("rayat", "Volée de chasse", Damage(10), "Piste de sang", Mark(15)),
            ["toltaak"] = Pair("toltaak", "Fournaise du trésor", Burn(5), "Écailles d’or", Armor(1)),
            ["porte"] = Pair("porte", "Verrou du manoir", Stun(10), "Barricade", Shield(6)),
            ["tronc"] = Pair("tronc", "Racines nouées", Slow(15), "Sève du printemps", Regeneration(2)),
            ["harpie"] = Pair("harpie", "Tempête de plumes", Bleed(4), "Vent porteur", Haste(18)),
            ["faconneur"] = Pair("faconneur", "Taille des cristaux", Damage(10), "Facettes protectrices", Shield(6)),
            ["taverniere"] = Pair("taverniere", "Tournée générale", ManaGain(8), "Soupe du soir", Regeneration(2)),
            ["bibliothecaire"] = Pair("bibliothecaire", "Index interdit", Mark(23), "Silence en salle", Slow(10)),
            ["canon"] = Pair("canon", "Barrage d’éther", Damage(13), "Surcharge des circuits", ManaGain(8)),
            ["seredon"] = Pair("seredon", "Rempart du Faucon", Shield(8), "Lances de l’Ordre", Attack(1)),
            ["herdoick"] = Pair("herdoick", "Horloge affolée", Haste(15), "Ressorts brisés", Slow(15)),
            ["peikko"] = Pair("peikko", "Nuage de gaz", Poison(2), "Grenade incendiaire", Burn(3)),
            ["ipapip"] = Pair("ipapip", "Blizzard", Stun(9), "Armure de givre", Shield(4)),
            ["nalthevos"] = Pair("nalthevos", "Vapeur sous pression", Burn(5), "Blindage des machines", Shield(10)),
            ["tavernier"] = Pair("tavernier", "Bouillon brûlant", Burn(3), "Festin du front", Regeneration(2)),
            ["ricksack"] = Pair("ricksack", "Cuvée empoisonnée", Poison(2), "Dernière tournée", ManaGain(8)),
            ["kobold"] = Pair("kobold", "Éboulement", Damage(9), "Faille souterraine", Mark(30)),
            ["cultiste"] = Pair("cultiste", "Litanie impure", Corruption(1), "Pénitence collective", Regeneration(2)),
            ["nox"] = Pair("nox", "Lames de minuit", Bleed(5), "Pillage du Néant", Haste(22)),
            ["fab"] = Pair("fab", "Griffes du soleil", Burn(3), "Halo du gardien", Shield(7)),
            ["lysanne"] = Pair("lysanne", "Cantique de vie", Regeneration(3), "Bénédiction des armes", Attack(1)),
            ["yunnah"] = Pair("yunnah", "Marée haute", Slow(12), "Courant favorable", Haste(15)),
            ["dorchadas"] = Pair("dorchadas", "Éclipse", ManaDrain(10), "Ombres dévorantes", Poison(1)),
            ["crocs"] = Pair("crocs", "Feu du lustre", Burn(2), "Fumée noire", Slow(15)),
            ["brikk"] = Pair("brikk", "Piège du serrurier", Stun(8), "Réparation générale", Shield(4)),
            ["dagslys"] = Pair("dagslys", "Aube radieuse", Regeneration(4), "Vitrail embrasé", Burn(3)),
            ["miguel"] = Pair("miguel", "Marche triomphale", Attack(1), "Requiem", Corruption(1)),
            ["auron"] = Pair("auron", "Épées d’argent", Damage(13), "Lien des armures", Armor(1)),
        };

        public static Set For(string unitId) => unitId != null && Sets.TryGetValue(unitId, out var set) ? set : null;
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
