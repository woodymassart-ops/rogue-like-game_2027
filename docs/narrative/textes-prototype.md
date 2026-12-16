# Textes du prototype — Manoir des Haukke

## Portail et rencontres (#148)

- **Portail** — Auron et Fab sont disponibles dès le départ.
- **Boutique** — Commune, Peu commune, Rare, Épique, Légendaire. Dès l’acte II, deux communes identiques de même niveau fusionnent.
- **La Taverne des passages** — La tavernière referme son registre. « Une seule offre, avant que la cloche sonne. »
- **Recrutement** — Recruter {0} {1}★ sur le banc · −{2} lueurs
- **Sceau d’ascension** — {0} passe de 1★ à 2★ · −{1} lueurs
- **Bannière de l’aube / Bannière de la nuit** — Relique rare · +1 place d’équipe. Une bannière par acte pour le groupe.
- **Simple Paul** — Simple Paul, un Ancien légendaire. Il dort longtemps… puis son réveil frappe tous les ennemis.

## Glossaire de la fiche et du HUD (#146)

| Clé | Définition |
|---|---|
| `glossary.Éveil` | L’Éveil donne un nouveau pouvoir à une unité améliorée. |
| `glossary.Assistance` | Un allié renforce l’action de son partenaire. |
| `glossary.Famille` | Réunissez des unités du même groupe pour obtenir un bonus. |
| `glossary.Combinaison` | Certaines unités gagnent un bonus quand elles jouent ensemble. |
| `glossary.Relique` | Une relique donne un bonus pendant l’expédition. |
| `glossary.Pacte` | Un pacte vous donne un avantage en échange d’une contrainte. |
| `glossary.Contre` | Un contre est une règle ennemie qui gêne une stratégie précise. |
| `glossary.Terrain` | Une case marquée agit sur l’unité qui s’y trouve au début du combat. |
| `glossary.Rival` | Cet adversaire adapte son équipe à vos combats précédents. |
| `glossary.Menace` | La Menace fixe la difficulté de l’expédition. |
| `glossary.Ultime` | L’unité lance cette capacité quand sa réserve de mana est pleine. |
| `glossary.Mana` | Cette énergie sert à lancer l’Ultime. |

Tenu par le `narrative-designer`. Proposition de textes en français pour le prototype (GDD §9). **Rien n’est branché dans le code** : l’`ui-developer` ou Codex les passeront dans une table de localisation. L’univers et les noms viennent des JDR de Woody (`docs/sources/JDR-WOODY.md`). Aucun nom, lieu ni contenu de Warcraft, de Final Fantasy ou de Tolkien.

**Ton** : doux-amer, chaleureux, drôle par touches (Peikko, Thierry). L’effet de règle d’abord, l’ambiance ensuite, jamais l’inverse.
**Conventions** : `{0}`, `{1}` = valeurs injectées (jamais de nombre écrit en dur) ; `\n` = retour à la ligne ; les apostrophes sont typographiques (’), comme dans le code actuel.
**Vocabulaire fixe** : *lueurs* (monnaie), *Voile* (vie commune), *avant-poste* (boutique et préparation), *banc*, *rang avant / rang arrière*, *Prêt*, *frise* (ordre d’action), *Ultime*, *mana*.

Légende de la colonne « État » : **actuel** = texte déjà affiché par le prototype, reformulé ; **nouveau** = n’existe pas encore dans le prototype.

---

## 1. Interface

### 1.1 Écran titre (nouveau)
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.title.game` | Rogue Like Game | Titre provisoire, à remplacer quand Woody aura choisi le nom |
| `ui.title.tagline` | Le Silence revient. Tenons le Voile. | Sous-titre |
| `ui.title.play` | Entrer dans le Manoir | Bouton principal (lance une run) |
| `ui.title.seed` | Graine | Champ de la graine (actuel : « Graine ») |
| `ui.title.options` | Options | Bouton |
| `ui.title.quit` | Quitter | Bouton PC seulement |

### 1.2 Barre supérieure
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.hud.world` | MANOIR DES HAUKKE | Nom du monde-épreuve (actuel) |
| `ui.hud.seed` | Graine {0} | Actuel : « Graine 17 » |
| `ui.hud.round` | Round {0} | Numéro du round |
| `ui.hud.veil` | Voile {0} | Vie commune restante |
| `ui.hud.lueurs` | {0} lueurs | Bourse du joueur |
| `ui.hud.outpost` | Avant-poste {0} | Rang de l’avant-poste (limite d’unités sur le plateau) |
| `ui.hud.restart` | Recommencer | Bouton (actuel) |
| `ui.hud.seed_invalid` | Graine invalide. Entrez un nombre entier positif. | Champ graine (actuel : « Graine invalide. Saisissez un entier positif ou nul. ») |

### 1.3 Boutique (l’étal de l’avant-poste)
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.shop.title` | ÉTAL | Titre de zone (actuel : « BOUTIQUE ») |
| `ui.shop.reroll` | Relancer (1) | Bouton ; le coût est un paramètre : `Relancer ({0})` |
| `ui.shop.upgrade` | Agrandir l’avant-poste ({0}) | Bouton (actuel : « Monter de rang ({0}) ») |
| `ui.shop.upgrade_max` | Avant-poste au maximum | Bouton grisé au rang 5 |
| `ui.shop.buy` | Acheter ({0}) | Bouton de la fiche après sélection de la carte |
| `ui.shop.lock` | Verrouiller | Garde l’offre au prochain tirage |
| `ui.shop.unlock` | Déverrouiller | Libère l’offre |
| `ui.shop.soldout` | Épuisé | Carte vide |
| `ui.shop.rarity.1` | Commune | Coût 1 |
| `ui.shop.rarity.2` | Peu commune | Coût 2 |
| `ui.shop.rarity.3` | Rare | Coût 3 |
| `ui.shop.tags` | {0} · {1} | Ligne « Peuple · Élément » (ex. « Nain · Terre ») |

### 1.4 Banc, plateau, sélection, vente
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.bench.title` | BANC | Réserve de 6 places (actuel) |
| `ui.board.enemy` | ENNEMIS | Étiquette du camp adverse |
| `ui.board.ally` | VOTRE ÉQUIPE | Étiquette de votre camp |
| `ui.board.divider` | ENNEMIS / VOTRE ÉQUIPE | Séparateur du plateau (actuel) |
| `ui.board.front` | Avant | Rang avant (actuel) |
| `ui.board.back` | Arrière | Rang arrière (actuel) |
| `ui.board.empty_cell` | + | Case libre (actuel) |
| `ui.board.hint` | Touchez une unité, puis sa destination pour la déplacer ou l’échanger. | Aide sous le plateau (actuel : « Cliquez sur une unité puis sur sa destination… ») |
| `ui.board.stats` | {0} PV · {1} ATQ | Carte ennemie (actuel) |
| `ui.board.stats_full` | {0} PV   {1} ATQ   {2} ARM   {3} VIT | Fiche de l’unité sélectionnée (actuel) |
| `ui.sell.button` | Vendre (+{0}) | Bouton de vente avec le gain (actuel) |
| `ui.sell.cancel` | Annuler | Désélectionner (actuel) |
| `ui.fusion.stars` | ★ | Marque d’une unité fusionnée (×2 = ★★) |
| `ui.relic.choose` | Choisissez une relique | Après l’élite (actuel) |
| `ui.relic.bearer_free` | Libre | Relique sans porteur (actuel) |
| `ui.relic.equip` | Équiper la sélection | Bouton (actuel) |

### 1.5 Synergies (panneau latéral)

#### #151 · Familles

| Clé | Texte |
|---|---|
| ui.synergy.empty | Pose une unité pour voir ses familles |
| ui.synergy.distinct | Sur le plateau, chaque nom compte une fois. Les pierres ajoutent des voix. |
| ui.synergy.colors | Autres familles actives · {0}/6 |
| synergy.prismatiques.name | Prismatiques |
| synergy.dormeur.name | Le Dormeur |

Les [choix et les transcendances](../design/lot-b-profondeur.md) reprennent les textes des recrues du lot B.

| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.synergy.title` | SYNERGIES ACTIVES | Titre (actuel) |
| `ui.synergy.none` | Aucune | Aucune synergie (actuel) |
| `ui.synergy.entry` | {0} {1} | Nom puis effectif (ex. « Terre 2 ») |
| `ui.synergy.next` | Prochain palier à {0} | Info-bulle de progression |

### 1.6 Prêt
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.ready.button` | Prêt | Lance le combat (actuel) |
| `ui.ready.waiting` | En attente de {0}… | Coop plus tard : un joueur est Prêt, pas l’autre |

### 1.7 Combat

Un **temps** est une unité de la frise de combat. Les durées gardent la valeur du moteur. La vitesse de lecture peut varier, donc aucune conversion en secondes. Les effets comptés en actions gardent leur unité.
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.combat.speed` | Vitesse ×{0} | Étiquette (actuel) |
| `ui.combat.speed_button` | ×{0} | Boutons ×1, ×2, ×4 |
| `ui.combat.skip` | Passer | Saute le rejeu (actuel) |
| `ui.combat.timeline` | FRISE | Titre de la frise d’initiative (actuel : « INITIATIVE ») |
| `ui.combat.tick` | Temps {0} | Horloge du combat |
| `ui.combat.turn_ult` | Ultime | Marque sur la frise (actuel) |
| `ui.combat.turn_special` | Spécial | Marque sur la frise (actuel) |
| `ui.combat.turn_time` | t {0} | Marque sur la frise : temps de l’action (actuel) |
| `ui.combat.ko` | {0} · K.O. | Unité tombée (actuel) |
| `ui.combat.hp_line` | PV {0}/{1}   Mana {2}   Bouclier {3} | Ligne de statut (actuel) |
| `ui.combat.log.skill` | {0} · {1} | « Nom · compétence » (actuel) |
| `ui.combat.log.damage` | {0}  −{1} PV | Dégâts (actuel) |
| `ui.combat.log.shield_absorb` | −{0} bouclier | Ajouté si un bouclier absorbe (actuel) |
| `ui.combat.log.heal` | {0}  +{1} PV | Soin (actuel) |
| `ui.combat.log.no_mana` | {0} · pas assez de mana | Actuel : « mana insuffisant » |
| `ui.combat.log.negated` | {0} · effet annulé | Actuel |
| `ui.combat.log.silence` | Le Silence avance · vague {0} | Dégâts croissants quand le combat s’éternise (actuel : « Silence · vague {0} ») |
| `ui.combat.last_breath` | Dernier souffle | Nom par défaut d’un effet à la mort (actuel) |
| `ui.status.stunned` | Étourdi | État (actuel) |
| `ui.status.taunt` | Provocation | État (actuel) |
| `ui.status.charm` | Charmé | État (actuel) |
| `ui.status.hidden` | Caché | État (actuel) |
| `ui.status.hidden_until` | Caché jusqu’au tour {0} | État (actuel : « Caché jusqu’au tour ») |
| `ui.status.dodge` | Esquive | Annule le prochain coup (actuel) |
| `ui.status.ultshield` | Anti-ultime | Annule la prochaine Ultime (actuel) |
| `ui.status.attack` | ATQ {0} | Modificateur d’attaque (actuel) |
| `ui.status.armor` | ARM {0} | Modificateur d’armure (actuel) |
| `ui.stat.hp` | PV | Points de vie |
| `ui.stat.attack` | ATQ | Attaque |
| `ui.stat.armor` | ARM | Armure |
| `ui.stat.speed` | VIT | Vitesse |
| `ui.stat.mana` | Mana | Jauge d’Ultime |
| `ui.stat.shield` | Bouclier | Absorbe les dégâts |

### 1.8 Résultat du round
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.result.round` | Round {0}  /  {1} | En-tête (actuel) |
| `ui.result.victory` | Victoire | Actuel |
| `ui.result.draw` | Défaite atténuée | Limite de durée atteinte (actuel) |
| `ui.result.defeat` | Défaite | Actuel |
| `ui.result.veil_lost` | Voile perdu  {0} | Actuel |
| `ui.result.lueurs_gained` | Lueurs gagnées  +{0} | Actuel |
| `ui.result.next` | Préparer le round {0} | Bouton (actuel) |
| `ui.result.flavor.victory` | Les lueurs des vaincus s’élèvent. Ramassez-les avant qu’elles se dispersent. | Phrase facultative sous le résultat |
| `ui.result.flavor.draw` | Le Silence a gagné du terrain, mais personne n’est tombé. | Idem |
| `ui.result.flavor.defeat` | Le Voile s’amincit. Il tient encore. | Idem |

### 1.9 Victoire et défaite de run
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.victory.title` | Manoir conquis | Actuel |
| `ui.victory.body` | Le duc a renversé son roi. Le Labyrinthe s’ouvre sur la suite. | Phrase d’ambiance (nouveau) |
| `ui.victory.veil` | Voile restant  {0} | Actuel |
| `ui.defeat.title` | Le Voile est tombé | Actuel |
| `ui.defeat.body` | Le Silence entre dans le Manoir. Les lueurs vous attendent, pour un autre essai. | Phrase d’ambiance (nouveau) |
| `ui.defeat.veil` | Voile restant  {0} | Actuel (0 en défaite, à masquer si on préfère) |
| `ui.end.retry` | Réessayer | Bouton (remplace « Recommencer » en fin de run) |
| `ui.end.title_screen` | Retour au titre | Bouton |

### 1.10 Messages d’erreur
Phrases courtes, à l’indicatif, qui disent quoi faire. Les messages techniques du moteur (version, catalogue, résultat incomplet…) ne sont jamais montrés au joueur : afficher `error.generic`.

| Clé | Texte FR | Contexte (erreur du moteur) |
|---|---|---|
| `error.funds` | Pas assez de lueurs. | `Funds` : achat, relance, agrandissement |
| `error.bench_full` | Banc plein. Vendez ou placez une unité. | `BenchFull` |
| `error.bench_full_ally` | Le banc de votre allié est plein. | `BenchFull` lors d’un relais (coop plus tard) |
| `error.board_full` | Plateau complet. Agrandissez l’avant-poste. | `Capacity` : limite du plateau |
| `error.cell_invalid` | Cette case n’existe pas. | `Board` : case hors plateau |
| `error.bench_invalid` | Cette place du banc n’existe pas. | `Bench` |
| `error.hero_stays` | Aurun reste sur le plateau. | `Bench` : le héros ne va pas au banc |
| `error.cell_occupied` | Case occupée. Les deux unités échangent leur place. | Information : le déplacement devient un échange (pas une erreur bloquante) |
| `error.offer_gone` | Cette offre n’est plus disponible. | `Offer` |
| `error.offer_changed` | L’étal a changé. Regardez à nouveau. | `OfferChanged` |
| `error.all_locked` | Toutes les offres sont verrouillées. | `AllLocked` : relance impossible |
| `error.rank_max` | L’avant-poste est déjà au maximum. | `MaxRank` |
| `error.sell_impossible` | Cette unité ne peut pas être vendue. | `Sale` (ex. le héros) |
| `error.relic_pending` | Choisissez d’abord une relique. | `PendingRelic` |
| `error.relic_unavailable` | Cette relique n’est pas disponible. | `Relic` |
| `error.empty_board` | Placez au moins une unité sur le plateau. | `EmptyBoard` : Prêt refusé |
| `error.phase_closed` | La préparation est terminée. | `Phase` |
| `error.round_stale` | Ce round est déjà passé. | `Round` |
| `error.already_ready` | Vous êtes déjà prêt. | `AlreadyReady` |
| `error.amount_invalid` | Montant invalide. | `Amount` : don de lueurs |
| `error.ally_unavailable` | Votre allié n’est pas disponible. | `Ally` |
| `error.save_incompatible` | Cette sauvegarde vient d’une autre version du jeu. | `Version` ou `Catalog` |
| `error.generic` | Action impossible pour le moment. | Toute autre erreur |

### 1.11 Option « Effets réduits » (nouveau)
| Clé | Texte FR | Contexte |
|---|---|---|
| `ui.options.title` | Options | Titre de l’écran |
| `ui.options.reduced_fx` | Effets réduits | Libellé de la case à cocher |
| `ui.options.reduced_fx.desc` | Moins de secousses, d’éclairs et de particules. Les combats restent identiques. | Aide sous la case |
| `ui.options.reduced_fx.on` | Activé | État |
| `ui.options.reduced_fx.off` | Désactivé | État |
| `ui.options.back` | Retour | Bouton |

---

## 2. Unités, ennemis et boss

Réplique d’entrée : 10 mots au plus, prononcée à l’apparition. Description de carte : 25 mots au plus, qui dit le personnage puis l’effet. Les effets suivent l’état **réel** du prototype (`PrototypeGenerator.cs`). Les bonus qui ne sont pas encore implémentés (soin d’Essence partagée, bonus de l’Aube avec Dorchadas, supplément du Grand pétard) ne sont pas promis dans les descriptions.

### 2.1 Unités recrutables (boutique)
| Clé | Réplique d’entrée | Description de carte |
|---|---|---|
| `unit.brok` — Raider Brok · Nain · Terre · avant | « Derrière moi ! Ou devant, ça marche aussi. » | Nain bon vivant et naïf. Sa hache tient le front, son Mur de terre protège ses voisins. Tourbillon enragé balaie tout le rang avant. |
| `unit.thierry` — Thierry · Wombrat · Terre · avant | « Cinq minutes de sieste, et j’arrive ! » | Wombrat jovial et paresseux, mais téméraire. Il roule hors des coups, puis charge d’une lance qui traverse toute une colonne. |
| `unit.ignaf` — Ignaf Silarrosse · Géant · Terre · avant | « Je suis né sous une montagne. Elle me manque. » | Géant d’Onyxguard, lent et énorme. Sa peau de roche encaisse presque tout, et son éboulement étourdit tout le rang avant ennemi. |
| `unit.haraald` — Haraald Féfroi · Nain · Terre · avant | « Frappez-moi, c’est plus simple pour tout le monde. » | Nain solide et loyal. Il attire les coups quand un voisin faiblit, puis dresse un Rempart de boucliers sur tout le rang avant. |
| `unit.nox` — Nox · Gobelin · Néant · avant | « Chut. Il y a quelqu’un d’autre dans ma tête. » | Gobelin assassin des bas-fonds, hanté par une voix. Sa dague vole du mana ; son Annihilation téléportée frappe l’ennemi le plus faible. |
| `unit.dorchadas` — Dorchadas · Humain · Néant · arrière | « (Il ne dit rien. Il regarde.) » | Frère silencieux de Dagslys, maître de l’ombre. Il annule la première ultime qui le vise ; son Voile noir blesse et vide le mana. |
| `unit.fab` — Fab · Lycanthrope · Céleste · avant | « Que la lumière rugisse ! » | Guerrier lion du Dernier Rempart, crinière d’or et lame solaire. Il encaisse en première ligne ; son Rugissement du lion protège toute la ligne avant. |
| `unit.lysanne` — Sœur Lysanne · Humaine · Céleste · arrière | « Personne ne tombe tant que je veille. » | Prêtresse de l’Ordre du Dernier Rempart. Ses boucliers soutiennent les blessés, et elle relève une fois par combat le premier allié tombé. |
| `unit.yunnah` — Yunnah · Humaine · Abyssal · arrière | « La marée répond à qui sait l’écouter. » | Invokeuse des marées de Port Vaillant. Son Flux et reflux attire ou repousse une cible et appelle un esprit des marées. |
| `unit.maree` — Esprit des marées · Esprit · Abyssal · avant | « (Le ressac murmure.) » | Esprit des marées appelé par Yunnah, fait d’écume et de ressac. |
| `unit.crocs` — Crocs-de-Suie · Gobelin · Néant · arrière (nom provisoire) | « Grand pétard, petit budget ! » | Gobelin artificier et ses bombes maison. Il se cache dans la fumée quand ça chauffe, puis fait sauter une case et ses voisines. |
| `unit.brikk` — Brikk la Clé · Hobgobelin · Terre · arrière (nom provisoire) | « Ça grince ? Je règle ça. » | Hobgobelin bricoleur, clé à molette en main. Il répare l’allié le plus blessé et pose un piège à ressort qui étourdit. |
| `unit.dagslys` — Dagslys · Humain · Céleste · arrière | « La lumière est avec nous ! Allez, courage ! » | Frère bavard et lumineux de Dorchadas. Il soigne l’allié le plus blessé, et son Aube soigne toute l’équipe. |
| `unit.miguel` — Miguel Karolos · Humain · Abyssal · arrière | « Une chanson ? Elle ne sera pas gratuite. » | Barde joueur et un peu filou. Il esquive le premier coup, puis appelle un rejeton des profondeurs et soigne toute l’équipe. |

### 2.2 Héros et invocations (non achetables)
| Clé | Réplique d’entrée | Description |
|---|---|---|
| `unit.auron` — Aurun Steinhart · héros · Humain · Céleste · avant | « Jouons cette partie jusqu’au bout. » | Noble de Drakeron, joueur d’échecs. Ses lances d’argent fondent sur l’ennemi ; sa Garde du Faucon le protège, son Essence partagée blesse au contact. |
| `unit.rejeton` — Rejeton des profondeurs (invoqué par Miguel) | « Bloub. » | Petite créature abyssale invoquée par Miguel. Elle ne coûte rien, ne sait rien, et se bat quand même. |
| `unit.objet-anime` — Objet animé (à confirmer par le game-designer) | « (Il grince, puis salue.) » | Un objet que l’essence d’Aurun a réveillé. Il ne comprend pas tout, mais il tape fidèlement. |

### 2.3 Ennemis du Manoir
| Clé | Réplique d’entrée | Description (info-bulle de l’aperçu ennemi) |
|---|---|---|
| `enemy.guerrier` — Squelette guerrier | « Cliquetis résolu. » | Un soldat d’os et de rancune. Il tient le front dans un grand bruit de vaisselle. |
| `enemy.archer` — Squelette archer | « Clac. Clac. Clac. » | Il tire de l’arrière avec une précision que la vie ne lui a jamais donnée. |
| `enemy.slime` — Slime | « Bloup. » | Une gelée affamée. Elle encaisse, avance, et se divise en tombant. |
| `enemy.petit-slime` — Petit slime | « Bloup ? » | Ce qui reste d’un slime, en plus rancunier. |
| `enemy.spectre` — Spectre (Restant) | « Je devais… dire quelque chose… » | Un Restant : un mort que le regret retient ici. Il vole du mana et pousse une Plainte sur le rang avant. |
| `enemy.alchimiste` — Alchimiste de l’Église | « Pour le Silence ! Et un peu pour la science. » | Il soigne ses alliés d’un Élixir noir et s’étonne toujours que ça sente le brûlé. |
| `enemy.tour` — Tour d’os | « … » | Un rempart d’os, lent et très blindé. Il ne bouge pas : c’est à vous de venir. |
| `enemy.pion` — Pion d’ébène | « Une case à la fois. » | Soldat de la partie du duc. Il avance sans poser de question. |
| `enemy.fou` — Fou d’ébène | « Toujours en diagonale. » | Il vise l’arrière en priorité. Le duc l’a placé là exprès. |

### 2.4 Élite et boss
| Clé | Réplique d’entrée | Description |
|---|---|---|
| `enemy.ysold` — Ysold la succube · élite (round 6) | « Vous avez l’air fatigué, mon chou. Restez. » | Succube du Manoir. Son Baiser vole du mana, son Voile de séduction la protège, et son Charme retourne votre unité la plus forte. |
| `enemy.varimas` — Varimas, duc des Haukke · gardien (round 7) | « Votre tour. Faites-moi plaisir, jouez mal. » | Incube et joueur d’échecs. Son Roque le protège ; son Échec et mat achève l’unité la plus faible. Ses pièces l’entourent. |

---

## 3. Synergies et reliques

Valeurs en paramètres : les paliers sont ceux de `PrototypeGenerator.cs` (Terre 2/4, Néant 2/3, Peuple gobelin 2/3) ; les nombres sont injectés depuis les données.

### 3.1 Synergies
| Clé | Nom | Description courte | Ambiance (facultative) |
|---|---|---|---|
| `synergy.terre.name` | Terre | — | — |
| `synergy.terre.tier1` | | Terre au rang avant : {0} de bouclier au départ. (palier 2) | |
| `synergy.terre.tier2` | | Terre au rang avant : {0} de bouclier au départ. (palier 4) | |
| `synergy.terre.flavor` | | | « Ce qui est lourd ne tombe pas. Ça s’assoit. » |
| `synergy.neant.name` | Néant | — | — |
| `synergy.neant.tier1` | | Le Néant frappe l’arrière en priorité et vole {0} mana. (palier 2) | |
| `synergy.neant.tier2` | | Le Néant frappe l’arrière en priorité, vole {0} mana et gagne +{1} attaque. (palier 3) | |
| `synergy.neant.flavor` | | | « Il ne détruit rien. Il retire. » |
| `synergy.gobelins.name` | Peuple gobelin | — | — |
| `synergy.gobelins.tier1` | | Gobelins : {0} mana au départ. Chaque gobelin tombé donne {1} mana à tout le camp. (palier 2) | |
| `synergy.gobelins.tier2` | | Gobelins : {0} mana au départ. Chaque gobelin tombé donne {1} mana à tout le camp. (palier 3) | |
| `synergy.gobelins.flavor` | | | « Un gobelin qui tombe, c’est une idée de plus pour les autres. » |
| `synergy.gobelins.note` | | Compte les gobelins et les hobgobelins. | |

### 3.2 Reliques
| Clé | Nom | Description courte | Ambiance |
|---|---|---|---|
| `relic.razolnilas` | Razolnilas | Lance naine. +{0} attaque ; +{1} de plus si le porteur est Thierry. | « Elle est plus vieille que Thierry. Elle le supporte. » |
| `relic.sceau` | Sceau de contrôle | +{0} mana au départ du combat. | « Les nains l’ont gravé pour commander les machines. Ça marche sur les gens aussi. » |
| `relic.orbe` | Orbe abyssale | +{0} PV. | « Elle murmure. Ne répondez pas. » |
| `relic.broche` | Broche du Faucon doré | Relique de départ d’Aurun (effet à confirmer par le game-designer). | « Un faucon doré, un peu rayé. Comme la famille. » |

---

## 4. Mini-tutoriel du premier round

**Qui parle : Peikko**, le hobgobelin bricoleur des JDR de Woody, apprenti du génie Gromvir.
*Pourquoi lui* :
1. Il est **bricoleur** : il parle de l’avant-poste comme d’une machine qui a des boutons, ce qui colle à un menu.
2. Il est **drôle et bavard** sans être lourd : il rend le tutoriel court et chaleureux (ton demandé).
3. Il est **le second héros** du duo de référence (GDD) : il accompagne Aurun dès l’écran, et prépare sa future présence jouable.
4. Il est déjà dans le monde de Woody : pas de guide ajouté.
Alternative drôle si Woody préfère : **Thierry**, plus paresseux et plus décalé, mais il est aussi recrutable en boutique, donc moins neutre.

Règle : une bulle à la fois, elle disparaît quand le joueur fait l’action demandée (jamais de bouton « Suivant »). Round 1 : Aurun seul, face à 3 squelettes guerriers au rang avant. Chaque bulle fait 2 phrases courtes au plus. Un bouton « Passer le tutoriel » reste toujours visible.

| # | Clé | Déclencheur (action du joueur) | Texte FR |
|---|---|---|---|
| 1 | `tuto.01.buy` | Début du round 1, l’étal est surligné | Salut, chef ! Choisis une carte de l’étal, puis appuie sur Acheter. |
| 2 | `tuto.02.place` | Une unité est sur le banc, la case avant est surlignée | Elle dort sur le banc. Touche-la, puis touche une case du rang avant. |
| 3 | `tuto.03.ranks` | L’unité est placée sur le plateau | L’avant encaisse les coups, l’arrière frappe à l’abri. Les tireurs et les soigneurs, derrière ! |
| 4 | `tuto.04.preview` | L’unité est placée (suite), le camp ennemi est surligné | En haut, ce sont les squelettes qui t’attendent : trois guerriers, au front. Rien d’affolant. |
| 5 | `tuto.05.ready` | Au moins une unité achetée et placée, le bouton Prêt clignote | Quand tu es prêt, appuie sur « Prêt ». Les lueurs non dépensées, garde-les pour la suite. |
| 6 | `tuto.06.timeline` | Début du combat, la frise est surlignée | Voilà la frise : elle dit qui agit ensuite. Quand une unité brille, son Ultime arrive. |
| 7 | `tuto.07.result` | Écran de résultat du round 1 | Bien joué ! Les lueurs des vaincus sont à toi. Et le Voile, c’est notre vie à tous : on le garde entier. |

Si le joueur n’a plus de lueurs ou vend son achat, la bulle 1 ou 2 revient avec `tuto.retry` : « Pas grave, on reprend. Achète une unité et pose-la devant. »

---

## 5. Textes d’ambiance (trois)

Écrits pour un écran fixe de 3 à 5 secondes (ou une bulle de narration), lisibles à voix basse.

**`ambiance.manoir.entree` — Entrée dans le Manoir des Haukke**
> La porte se referme sans bruit. Les bougies s’allument une à une, comme si quelqu’un vous attendait depuis longtemps. Quelque part, on déplace une pièce sur un échiquier.

**`ambiance.ysold.apparition` — Apparition d’Ysold (round 6)**
> Le parfum arrive avant elle, puis le rire. Ysold descend l’escalier à son rythme : elle n’est pas pressée, elle a tout le temps du Manoir. Vos compagnons hésitent à la regarder dans les yeux.

**`ambiance.varimas.apparition` — Apparition de Varimas (round 7)**
> Le duc n’a pas levé les yeux de la partie. Il ne dit qu’une chose : « Vous êtes en retard. J’ai déjà joué pour vous. » Au fond de la salle, les pièces d’ébène se redressent.

---

## 6. Éveils et Ultimes transcendées

Les clés .1 et .2 désignent les choix à deux étoiles, .3 l’Ultime à trois étoiles. Valeurs du catalogue français de `PrototypeAwakenings` au 12 décembre 2026.

| Clé | Nom | Ambiance | Effet |
|---|---|---|---|
| `brok.1` | Fer du caveau | La pierre rend le coup. | La hache frappe aussi 1 voisin de la cible. |
| `brok.2` | Mur des défunts | Les morts font bloc. | Mur de terre gagne 1 charge de plus. |
| `brok.3` | Valse des os | Les dalles tremblent. | Le tourbillon frappe les deux rangs ennemis. |
| `thierry.1` | Pointe du glas | La cloche choisit son mort. | La lance vise l’ennemi qui a le moins de PV. |
| `thierry.2` | Pas du spectre | La mort trébuche. | +20 mana au départ. À mi-vie ou moins, esquive le prochain coup (15 mana). |
| `thierry.3` | Brèche du chœur | Les bancs volent en éclats. | La charge traverse deux colonnes ennemies. |
| `ignaf.1` | Glas de pierre | Le poing sonne les vêpres. | Le poing étourdit sa cible pendant 10 instants. |
| `ignaf.2` | Peau de gisant | Le marbre prend vie. | À mi-vie ou moins, +6 en armure pendant 90 instants (20 mana). |
| `ignaf.3` | Chute de la nef | La voûte cède enfin. | L’étourdissement d’Éboulement dure 20 instants de plus. |
| `haraald.1` | Vœu de garde | Nul ne tombe seul. | Un allié à mi-vie ou moins déclenche Provocation pour 100 instants (10 mana). |
| `haraald.2` | Fer des grilles | La herse se referme. | Allié à mi-vie ou moins : provoque 60 instants et donne 12 de bouclier aux voisins (10 mana). |
| `haraald.3` | Enceinte sacrée | Les portes tiennent bon. | Rempart protège les deux rangs alliés. |
| `nox.1` | Dague de velours | Le rideau frémit à peine. | La dague vise en priorité le rang arrière. |
| `nox.2` | Sursis | Le tombeau attendra. | +10 mana au départ. Esquive le premier coup mortel. |
| `nox.3` | Soif du caveau | La lame boit la lumière. | Annihilation vide aussi le mana de la cible. |
| `dorchadas.1` | Œil du vitrail | Le verre épie les vivants. | Trait d’ombre vise l’ennemi qui a le plus de mana. |
| `dorchadas.2` | Chœur muet | Même l’écho se tait. | Contre la première Ultime qui le vise. Ses voisins bloquent aussi une Ultime (10 mana). |
| `dorchadas.3` | Nuit sans lune | Les cierges s’éteignent. | Voile noir vide le mana d’une colonne ennemie. |
| `crocs.1` | Éclat de lustre | Le cristal pleut sur le bal. | La bombe touche aussi 1 voisin de la cible. |
| `crocs.2` | Suie de minuit | Il ne reste que la fumée. | +15 mana au départ. Aux premiers dégâts reçus, se cache 30 instants (15 mana). |
| `crocs.3` | Bal des braises | Le bal finit en cendres. | Grand pétard étourdit les ennemis de la zone pendant 12 instants. |
| `brikk.1` | Clé du caveau | Deux crânes, un seul tintement. | La clé frappe aussi 1 voisin de la cible. |
| `brikk.2` | Sceau de fonte | La fissure se referme. | Réparation ajoute 12 de bouclier. |
| `brikk.3` | Mors de fer | Le parquet a des dents. | Le piège inflige 12 dégâts à un ennemi au contact et l’étourdit 30 instants. |
| `dagslys.1` | Feu du vitrail | La lumière rend justice. | Le rayon vise l’ennemi qui a le plus d’ATQ. |
| `dagslys.2` | Psaume des veilles | Une voix répond au froid. | Prière rend aussi 10 PV aux voisins. |
| `dagslys.3` | Aube de nacre | La crypte voit le jour. | Aube donne aussi 16 de bouclier à tous les alliés. |
| `miguel.1` | Marche funèbre | Le duc déteste ce refrain. | La chanson réduit l’ATQ de la cible de 2 pendant 40 instants. |
| `miguel.2` | Rappel du bal | Le barde salue deux fois. | Esquive de comptoir gagne 1 charge de plus (10 mana par esquive). |
| `miguel.3` | Orgue des abysses | La mer chante sous la nef. | Appel des profondeurs donne aussi +3 en armure à tous les alliés pendant 60 instants. |

## 7. Points de vigilance
- **Éther** : ce terme du lore est celui de Woody (JDR et GDD). Un terme voisin existe dans d’autres jeux. Le joueur ne voit que « lueurs » dans ces textes ; à reconsidérer avant toute communication publique.
- **Noms provisoires** : Crocs-de-Suie et Brikk la Clé sont des noms provisoires du GDD (à valider par Woody).
- **Nouveau** : écran titre, options, phrases d’ambiance de fin de run, tutoriel et dialogues ne sont pas dans le prototype ; ils demandent une tâche UI et une table de localisation.
- **Longueur** : ces textes visent 30 % de marge pour la traduction anglaise.
