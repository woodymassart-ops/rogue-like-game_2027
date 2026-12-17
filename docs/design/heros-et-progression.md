# #112 — Héros jouables, arbres de talents et score de fin de partie

Claude, 15 décembre 2026. Idée de Woody, à valider. Complète le Campement ([#076](campement-carte-duo.md)) et les combinaisons ([#107](combos-elementaires.md)).

> **#138 · 15 décembre 2026 · Codex** — Les sept héros du [roster validé par Woody](heros-jdr.md) ont chacun un arbre.

## 1. L'idée de Woody

> « Plusieurs choix de personnage principal avec un arbre de talent pour chacun. On pourrait changer de personnage principal au campement, les améliorer, changer leur ultime, voire des skins plus tard. L'arbre permettra de changer leur type pour certains persos ou donner des boosts sur certaines familles ou types de gameplay (dégâts sur la durée, soins sur la durée sur l'équipe…). L'expérience sera gagnée à la fin de chaque partie, terminée par la mort ou par la réussite, avec un score déterminé par ce qui est effectué dans la partie. »

**Décision liée (15/12)** : le héros reste un membre à part entière de son équipe. Il compte pour le Halo et sert de partenaire de combinaison. C'est voulu : **le héros choisi oriente la composition** (un héros Céleste appelle le Néant et la Flamme, un héros Néant appelle le Céleste et l'Abyssal).

## 2. Principes

1. **Avancer après chaque partie.** Les achats renforcent le groupe. Les options permettent de changer de stratégie gratuitement.
2. **Toute partie rapporte quelque chose**, même une défaite au round 3. C'est la réponse au problème « la défaite ne laisse rien » de [l'analyse 0.33](../QA/etat-du-jeu-0.33.md).
3. **Le Campement est le lieu de la progression** : on y choisit son héros, on y dépense ses points de talent, on y change de tenue.
4. **En duo, chaque joueur a son héros et sa progression.** Deux héros dont les éléments se combinent = l'Assistance entre les deux joueurs dès le début.

## 3. Les héros

Le Portail permet de choisir son héros avant le départ. La Tente (Salle d’armes) permet de régler son arbre. Le profil garde le dernier choix. Chaque seuil prend en compte les parties terminées, défaites comprises, ou les Archives cumulées, y compris les sommes déjà investies.

| Héros | Accès | Rôle du titulaire | Affinité au Seuil |
|---|---|---|---|
| Aurun Steinhart | Immédiat | Lances et protection, Céleste de base | Tirage habituel |
| Dagslys Myrkhur | 2 parties ou 8 Archives | Chasseur céleste qui marque sa cible et soigne le groupe | Balancier fou |
| Peikko | 4 parties ou 16 Archives | Alchimiste hobgobelin qui transforme les cases et lance des fioles | Compas d’arpenteur |
| Dorchadas Myrkhur | 6 parties ou 24 Archives | Voleur du Néant qui contre un Ultime et vise les blessés | Givre d’horloge |
| Fab | Dès le départ | Lion de lumière céleste à l’avant, bouclier sur le premier rang | Clou de cercueil |
| Sœur Lysanne | 8 parties ou 32 Archives | Prêtresse céleste du Dernier Rempart à l’arrière, boucliers et résurrection | Cloche des revenants |
| Yunnah | 10 parties ou 40 Archives | Invokeuse de Port Vaillant à l’arrière, inversion des rangs et esprit des marées | Sifflet de Gromvir |

Au premier round, la relique d’affinité est proposée en premier si elle est disponible. Les autres cartes conservent les règles de rotation et de diversité des axes. Les effets personnels suivent le titulaire, même si Aurun Steinhart est recruté ensuite.

**Boutique.** Le titulaire reste sur le plateau. Les autres héros participent à la rotation normale des recrues (coût 2, sauf Fab à 3), même avant leur déblocage au Domaine. Ils gardent leurs compétences de recrues. La sélection exclut les deux titulaires en duo.

**Duo.** Sur un écran, les deux sièges utilisent le même Domaine et choisissent deux héros distincts au Portail. Il faut donc avoir débloqué au moins Dagslys. En ligne, chacun apporte son propre arbre. L’invité choisit avant de rejoindre. En cas de doublon, il doit choisir un autre héros avant de réessayer. Le protocole 6 rejoue les choix initiaux à la reconnexion.

**Profil v7.** Les achats de paliers sont communs. Chaque héros mémorise ses options séparément. Un palier déjà acquis reste sur sa compétence de base pour un nouveau héros jusqu’au premier choix. Réinitialiser rembourse une seule fois les paliers et efface les options des sept arbres. Les sauvegardes v7 de #137 conservent leurs quatre arbres et gagnent trois emplacements vides. Les profils antérieurs retrouvent Aurun Steinhart et ses choix après migration.

| Palier | Dagslys | Peikko | Dorchadas |
|---|---|---|---|
| 1 · 4 Archives | Marque renforcée ou soin personnel | Poison ou Flamme et Brûlure | Attaque ou mana initial |
| 2 · 8 Archives | Arc tendu ou Traque | Surpression ou Tir courbe | Frappe vive ou Infiltration |
| 3 · 12 Archives | PV ou mana initial | Source sous Peikko ou braises en face, au premier rang | PV ou retrait de mana par coup |
| 4 · 16 Archives | Soin collectif ou dégâts de colonne et soin personnel | Nuage toxique ou Déflagration | Coup de grâce ou vol de mana |

Au deuxième palier, la première option donne +1 ATQ et la seconde vise la cible la plus faible du rang arrière. Dorchadas vole du mana avec Larcin. Le vol de Lueurs évoqué dans le brief reste une piste.

| Palier | Fab | Sœur Lysanne | Yunnah |
|---|---|---|---|
| 1 | +1 ATQ ou +8 PV | +1 ATQ ou +1 armure | +1 ATQ ou +15 mana |
| 2 | Marque de 10 % sur 2 actions ou cible la plus faible | 2 bouclier pour elle à chaque trait ou cible la plus chargée en mana | Ralentissement de 15 % sur 2 actions ou priorité à l’arrière |
| 3 | +8 PV ou provocation de 20 tics au Défensif | +8 PV ou +20 mana | +8 PV ou bouclier étendu aux voisins |
| 4 | 11 bouclier à l’avant ou 8 à tous | 10 bouclier à tous ou 16 à l’avant | Inversion d’une colonne et un esprit ou déplacement d’une cible et deux esprits |

Fab rejoint les lycanthropes en boutique. Lysanne et Yunnah sont humaines. Tant qu’elle vit, chaque Lysanne relève immédiatement le premier autre allié tombé avec un quart de ses PV maximaux (minimum 1), une fois par combat, avant les effets de mort. L’Eau de Yunnah relève de l’élément Abyssal du D100. Son Ultime de base échange la cible avec l’autre rang de sa colonne et appelle un esprit (20 PV, 4 ATQ) si une case est libre.

## 4. Salle d’armes · choix exclusifs (#130, refonte de #120)

Aurun Steinhart (identifiant **auron**) dispose de **quatre paliers de choix exclusifs**, débloqués dans l’ordre (4, 8, 12 puis 16 Archives, soit 40 Archives au total). Chaque palier propose **deux options côte à côte** qui changent la façon de jouer Aurun Steinhart sans augmenter ses PV, son armure ou ses chances de critique. **Une seule option peut être active par palier**, modifiable **gratuitement** au Domaine entre deux runs ; cliquer l’option active la désactive pour revenir au trait de base d’Aurun Steinhart. Réinitialiser l’arbre rembourse toutes les Archives dépensées, sans frais.

| Palier | Coût | Thème | Option 1 | Option 2 | Trait de base (si inactif) |
|---:|---:|---|---|---|---|
| **1** | 4 Archives | **Élément** | **Flamme** — Aurun Steinhart devient Flamme (Aurore, Brasier, Vapeurs, Fonte) et démarre avec +25 mana. | **Néant** — Aurun Steinhart devient Néant (Éclipse, Gouffre, Corruption) et compte pour la famille Néant. | Céleste (Halo, Éclipse, Aurore) |
| **2** | 8 Archives | **Lances** | **Lances de portée** — Rang arrière · vise l’arrière en priorité (+4 dégâts, +2 avec Néant). | **Lances de braise** — Ses lances posent Brûlure 1 pendant 2 actions en mêlée (−1 ATQ). | Avant · mêlée (6 ATQ) |
| **3** | 12 Archives | **Garde** | **Rempart du Domaine** — Son Défensif protège ses voisins (14 bouclier) et provoque 20 tics. | **Élan tactique** — Démarre chaque combat à +15 mana, mais son Défensif tombe à 10 bouclier. | Garde du Faucon (20 bouclier sur soi, 0 mana) |
| **4** | 16 Archives | **Ultime** | **Jugement en ligne** — Ultime sur une colonne : 14 dégâts et Marque (2 actions), sans soin. | **Lien d’essence** — Ultime : 6 dégâts en mêlée et invoque un Objet animé (18 PV, 4 ATQ). | Essence partagée (14 dégâts + 10 soin sur soi) |

La partie conserve les choix actifs au départ. L’arbre ne donne ni Lueurs ni relance gratuite. Flamme et Élan tactique réunis donnent 40 mana initial. La race du héros reste dans les textes et le catalogue ; le moteur l’ignore pour les familles raciales.

### #133 · Progression du Domaine · 15 décembre 2026 · Codex

Dans la Salle d’armes, chaque palier acquis ajoute 5 % de PV au héros et à ses recrues, même si son option est désactivée. Les sept améliorations du Domaine coûtent successivement 4, 4, 8, 6, 8, 6 et 6 Archives et ajoutent chacune 3 % de PV. Les bonus s’additionnent avant arrondi inférieur sur les PV après étoiles. Le maximum est de +41 %. Réinitialiser l’arbre retire ses bonus et rend les Archives correspondantes. Le Domaine reste acquis. En duo, chaque joueur apporte ses propres bonus à ses unités.

Une défaite rapporte 1 Archive dès R1, 2 à R3, 4 à R10 et 8 à R22. Une victoire en rapporte 9. Le score et son multiplicateur de Menace restent affichés séparément. Les deux premières parties solo en Menace 0 conservent Découverte par défaut.

Sur 1 000 graines en solo standard, le bot passe de 9,2 % de victoires à 26,0 % avec deux paliers et quatre améliorations, puis 45,7 % à pleine puissance. Les 82 Archives nécessaires représentent en moyenne 14,78 parties sur 100 parcours simulés. Voir les [mesures solo et duo](../BALANCE.md).

**Historique de la version #131 · 15 décembre 2026 · Codex.** Sur les mêmes 1 000 graines solo Menace 0, la référence sans arbre reste à 42,6 %. De la 0.55.0 à #131, les écarts entre options isolées passent de 4,6 à 1,8 point pour l’élément, de 12 à 0,4 pour les lances, de 0,2 à 0,8 pour la garde et de 0,2 à 2,0 pour l’ultime. Les 16 builds complets passent de 33,4–48,3 % à **44,8–48,8 %**. Voir le [comparatif par option et par build](../BALANCE.md#arbre-dauron).

**Migration des sauvegardes (profil v4)** : un profil v3 (#120) contenant d’anciens rangs `Lame / Égide / Voile` conserve toutes ses Archives dépensées : les rangs achetés deviennent autant de paliers débloqués (4, 8, 12, 16 Archives) avec l’option 1 sélectionnée par défaut, et tout surplus d’Archives dépensées sur les autres anciennes branches est reversé au portefeuille. Les sauvegardes de partie en cours avec un ancien arbre v3 migrent également proprement à la lecture (`ValidateLoad`). Le profil v2 continue de rembourser une seule fois les anciens achats du campement. La Salle d’armes concentre tous les achats.

## 5. Score de fin de partie et expérience (proposition initiale, remplacée par #118 et #120)

À la fin de chaque partie, **défaite ou victoire**, un écran de bilan affiche le score, puis l'expérience gagnée par le héros joué.

| Ce qui compte | Points |
|---|---|
| Chaque round atteint | 10 |
| Chaque boss vaincu (rounds 7, 14, 22) | 100 |
| Victoire finale | 300 |
| Voile restant à la fin | 10 par point |
| Chaque recrue montée à ★★★ | 30 |
| Chaque combinaison déclenchée | 5 (au plus 100) |
| Défi du jour ou mode difficile | ×1,5 |

- **Expérience du héros = score.** Un niveau tous les 500 points (à régler), **1 point de talent par niveau**. Ordres de grandeur : défaite au round 9, environ 200 à 300 ; victoire complète, environ 1 000 à 1 300.
- Les **Archives** du Campement restent la monnaie des bâtiments ; l'expérience ne sert qu'au héros joué. Deux progressions séparées, plus simples à comprendre.
- En duo, chaque joueur reçoit le score commun pour son propre héros.
- Le bilan affiche aussi **le fait décisif** de la partie (première unité tombée, Ultime manquée, combinaison la plus utilisée) : c'est le bilan de défaite demandé par l'analyse 0.33.

## 6. Tenues (plus tard)

Des tenues par héros, purement visuelles, débloquées par des exploits (battre Orsolf avec chaque héros, 50 combinaisons…). Jamais payantes dans ce document. Elles demandent un sprite par tenue : à garder pour après la démo.

## 7. Ce qu'il faut dans le moteur

1. **Dégâts et soins sur la durée** (brûlure, poison, régénération) : un nouvel état par unité, appliqué à chaque tic, en entiers. Sert aussi à Brasier et Vapeurs (aujourd'hui simplifiés).
2. **Héros multiples** réalisés dans #137, avec sauvegarde des choix par héros.
3. **Arbres de talents** définis dans HeroTreeCatalog et appliqués à la préparation du combat.
4. **Score et bilan** : calcul déterministe à la fin de la partie, écran de bilan, sauvegarde de l'expérience.

## 8. Ordre de production proposé

1. Dégâts et soins sur la durée dans le moteur (utile tout de suite pour les combinaisons).
2. Score de fin de partie et écran de bilan, avec le fait décisif (utile même sans héros multiples).
3. Arbre d’Aurun Steinhart réalisé dans #120 puis refondu en 4 paliers de choix exclusifs dans #130.
4. Dagslys, Peikko et Dorchadas intégrés dans #137. Fab, Sœur Lysanne et Yunnah intégrés dans #138.
5. Tenues.

## 9. Autres améliorations de gameplay proposées

Tirées de l'analyse 0.33 et de la relecture du moteur, de la plus rentable à la plus lourde.

| # | Amélioration | Pourquoi | Taille |
|---|---|---|---|
| 1 | **Deuxième palier pour chaque famille** (2 puis 4 membres) | Aujourd'hui la plupart des familles s'arrêtent à 2 membres avec un effet faible : aucune raison d'investir plus loin. Un palier à 4 crée de vrais choix de composition. | Moyenne |
| 2 | **Race du héros** | Choix narratif et visuel, sans bonus de jeu (#120). | Fait |
| 3 | **Coûts 4 et 5** | Avec 3 coûts seulement, la fin de partie n'a plus de cible à viser. 2 ou 3 recrues rares par coût, à l'Ultime spectaculaire, donnent un objectif aux rounds 15 à 22. | Grosse (sprites) |
| 4 | **Intérêts sur les lueurs** (par exemple +1 par tranche de 10 gardées, au plus +3) | Ajoute la décision « dépenser maintenant ou économiser », cœur des auto-battlers, sans rien changer d'autre. | Petite |
| 5 | **Placement qui compte davantage** | Quelques effets liés à la position (protéger la case derrière soi, frapper la colonne en face, bonus quand deux recrues d'une famille sont adjacentes) récompensent le placement au lieu de « devant les costauds, derrière les tireurs ». | Moyenne |
| 6 | **Dégâts et soins sur la durée** | Nouveau style de jeu (poison, brûlure, régénération), base des arbres de talents (§7), et rend Brasier et Vapeurs complets. | Moyenne |
| 7 | **Bilan de défaite avec un fait décisif** | Comprendre pourquoi on a perdu donne envie de relancer. Prévu dans l'écran de score (§5). | Petite |
| 8 | **Choix de combinaison en coop** | Quand les deux joueurs ont un partenaire possible, laisser l'allié « offrir » son Assistance (un bouton en préparation) : une vraie décision à deux. | Moyenne |
| 9 | **Défi du jour** (graine commune + une règle spéciale) | Le moteur est déjà déterministe : une partie identique pour tout le monde, avec un tableau des scores entre amis. | Petite à moyenne |
| 10 | **Plus de variété d'ennemis par acte** | Les rounds se ressemblent entre deux boss. Des rounds « élite » avec une règle (ennemis protégés, horde rapide) obligent à adapter sa composition. | Moyenne |

**Recommandation** : 4 (intérêts) et 7 (bilan) tout de suite, car petits et très rentables ; puis 1 (paliers de famille) et 6 (dégâts sur la durée), qui préparent les arbres de talents ; le reste après le playtest.

## 10. Menace · réalisé dans #120

Au portail du Domaine, choisir un niveau ouvert puis partir. La victoire au plus haut niveau accessible ouvre le suivant, jusqu’à 5. Une défaite, un reçu déjà payé ou une victoire à un niveau inférieur ne changent rien. Chaque contrainte s’ajoute aux précédentes.

| Menace | Ajout | Score |
|---|---|---|
| 0 | Rival de base, niveau interne 1 | ×1,00 |
| 1 | −2 au maximum de Voile, soins compris | ×1,10 |
| 2 | +10 % de PV aux ennemis, au moins 1 PV | ×1,20 |
| 3 | +1 ATQ aux ennemis et activation des Contres | ×1,30 |
| 4 | −1 Lueur de revenu par tour | ×1,40 |
| 5 | Pactes et salles de boss renforcées (+20 % PV et +2 ATQ au total) | ×1,50 |

Les Échos n’ont plus de progression séparée. Les modes historiques restent lisibles à la reprise. La graine du jour passe par le même portail. Le Rival conserve ses adaptations internes. Les mini-boss additionnels et les phases supplémentaires ne font pas partie de cette version.

En ligne, le protocole 2 transmet la Menace de l’hôte et les rangs des deux sièges avant les commandes. Une reconnexion reprend les rangs initiaux. Chaque profil progresse à son propre rythme, même si l’hôte a débloqué davantage de niveaux. Sur un même écran, les deux sièges utilisent le profil local.

## 11. Cases de terrain (idée de Woody, 15/12)

Avant chaque combat, quelques **cases du plateau reçoivent un effet**, des deux côtés, selon l'acte, le boss ou l'événement en cours. Elles sont **visibles pendant la préparation** : on adapte son placement à chaque combat.

| Case | Effet sur l'unité posée dessus | Lieu typique |
|---|---|---|
| Autel | +20 % de dégâts | Manoir, salle du duc |
| Ronces | −2 PV par action | Labyrinthe |
| Brume | Ignore le premier coup reçu | Crypte |
| Source | Soin de 2 PV par action | Campement, mystères |
| Givre | Ralentissement de 25 % pendant 3 actions | Acte 3 |
| Braises | Les attaques reçues brûlent (dégâts sur la durée) | Boss Flamme |
| Pierre runique | Compte comme un membre de plus pour sa famille | Rare, récompense |

Règles :
- 2 à 4 cases par combat, tirées avec la graine de la partie (identiques sur les deux PC en ligne).
- **Les ennemis en ont aussi** : une Ronce chez eux est une bonne nouvelle pour toi. Le Rival et les boss peuvent avoir des cases fixes qui font partie de leur identité (le duc sur un Autel).
- Effets simples, appliqués par le moteur comme des modificateurs au début du combat (et à chaque action pour Ronces, Source et Braises) : ça reste en entiers et déterministe.
- Lisibilité : une couleur et une icône par type de case, et une info-bulle au survol.
- Ça donne enfin un sens fort au placement (piste 5 du §9), sans nouvelle recrue.

## 12. Questions pour Woody

1. Quels personnages de tes JDR pour les héros 2 et 3 ?
2. Le barème du score (§5) te convient-il, et un niveau tous les 500 points ?
3. Les nœuds désactivables gratuitement au Campement (on reconstruit son héros à chaque partie), ou un choix définitif ?
4. Faut-il un plafond de niveau (par exemple 9 points, un arbre complet) ?
