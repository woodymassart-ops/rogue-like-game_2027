# #112 — Héros jouables, arbres de talents et score de fin de partie

Claude, 15 décembre 2026. Idée de Woody, à valider. Complète le Campement ([#076](campement-carte-duo.md)) et les combinaisons ([#107](combos-elementaires.md)).

## 1. L'idée de Woody

> « Plusieurs choix de personnage principal avec un arbre de talent pour chacun. On pourrait changer de personnage principal au campement, les améliorer, changer leur ultime, voire des skins plus tard. L'arbre permettra de changer leur type pour certains persos ou donner des boosts sur certaines familles ou types de gameplay (dégâts sur la durée, soins sur la durée sur l'équipe…). L'expérience sera gagnée à la fin de chaque partie, terminée par la mort ou par la réussite, avec un score déterminé par ce qui est effectué dans la partie. »

**Décision liée (15/12)** : le héros reste un membre à part entière de son équipe. Il compte pour le Halo et sert de partenaire de combinaison. C'est voulu : **le héros choisi oriente la composition** (un héros Céleste appelle le Néant et la Flamme, un héros Néant appelle le Céleste et l'Abyssal).

## 2. Principes

1. **Ouvrir des choix plutôt que rendre plus fort.** L'arbre change la façon de jouer : élément, famille favorite, Ultime alternative, style de dégâts. Les bonus bruts (PV, attaque) restent rares et petits. Sinon le jeu devient facile après 20 parties et l'équilibrage casse.
2. **Toute partie rapporte quelque chose**, même une défaite au round 3. C'est la réponse au problème « la défaite ne laisse rien » de [l'analyse 0.33](../QA/etat-du-jeu-0.33.md).
3. **Le Campement est le lieu de la progression** : on y choisit son héros, on y dépense ses points de talent, on y change de tenue.
4. **En duo, chaque joueur a son héros et sa progression.** Deux héros dont les éléments se combinent = l'Assistance entre les deux joueurs dès le début.

## 3. Les héros

Premier lot proposé : **3 héros**, chacun avec un élément, un rôle et une Ultime de base. Noms et personnages à choisir par Woody dans ses JDR.

| Héros | Élément de base | Rôle | Ultime de base | Combine avec |
|---|---|---|---|---|
| **Aurun Steinhart** (existant) | Céleste | Tir arrière, lances | (actuelle) | Néant, Flamme |
| Héros 2 (à choisir, par exemple un personnage Terre) | Terre | Garde avant | Bouclier de colonne | Gravité, Nature |
| Héros 3 (à choisir, par exemple un personnage Poison ou Néant) | Poison | Dégâts sur la durée | Nuage toxique | Flamme, Abyssal |

Le héros reste **toujours posé** sur le plateau, comme Aurun aujourd'hui. Les autres héros se débloquent au Campement (par exemple au premier boss vaincu, puis avec des Archives).

## 4. L'arbre de talents

Un arbre par héros, **9 nœuds** sur 3 branches de 3, plus un nœud final. On achète les nœuds avec des **points de talent** (§5). Un nœud acheté peut être **désactivé gratuitement au Campement** : on construit son héros avant chaque partie.

Les trois branches d'Aurun, en exemple :

| Branche | Nœud 1 | Nœud 2 | Nœud 3 |
|---|---|---|---|
| **Lumière** (soutien) | Le Halo compte Aurun double | Soins sur la durée : l'Ultime laisse un soin de 2 PV par tic pendant 5 tics à l'équipe | Ultime alternative « Aube » : bouclier à toute l'équipe |
| **Éclipse** (changement de type) | Aurun devient **Néant** pour la partie (ses combinaisons changent) | +25 % au bonus d'Assistance quand Aurun assiste | Ultime alternative « Lance d'ombre » : vol de mana |
| **Lances** (dégâts) | +1 lance (une cible de plus) | Dégâts sur la durée : les lances laissent une brûlure | Ultime chargée 20 % plus vite |
| **Nœud final** (3 nœuds d'une même branche requis) | Effet signature de la branche, à définir | | |

Règles :
- On ne peut équiper qu'**une seule Ultime alternative** à la fois.
- Un nœud de changement d'élément remplace l'élément du héros **pour toute la partie** (affiché sur sa fiche).
- **Bonus de famille** : certains nœuds de héros futurs donnent « la famille X compte un membre de plus » (palier plus facile), pas de bonus brut.

## 5. Score de fin de partie et expérience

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
2. **Héros multiples** : choix du héros au début de la partie (aujourd'hui Aurun est fixe), sauvegarde de la progression par héros.
3. **Arbre de talents** : données (ScriptableObject par héros), application des nœuds au début de la partie, sans rien changer pendant le combat.
4. **Score et bilan** : calcul déterministe à la fin de la partie, écran de bilan, sauvegarde de l'expérience.

## 8. Ordre de production proposé

1. Dégâts et soins sur la durée dans le moteur (utile tout de suite pour les combinaisons).
2. Score de fin de partie et écran de bilan, avec le fait décisif (utile même sans héros multiples).
3. Arbre de talents d'Aurun seul (9 nœuds).
4. Héros 2 et 3 (sprites, Ultimes, arbres), puis le choix du héros au Campement.
5. Tenues.

## 9. Autres améliorations de gameplay proposées

Tirées de l'analyse 0.33 et de la relecture du moteur, de la plus rentable à la plus lourde.

| # | Amélioration | Pourquoi | Taille |
|---|---|---|---|
| 1 | **Deuxième palier pour chaque famille** (2 puis 4 membres) | Aujourd'hui la plupart des familles s'arrêtent à 2 membres avec un effet faible : aucune raison d'investir plus loin. Un palier à 4 crée de vrais choix de composition. | Moyenne |
| 2 | **Faire parler la race** | La race est affichée mais ne fait presque rien. Une petite règle par race (les Elfes esquivent, les Dragons résistent au feu…) ou la fusionner avec les familles : un axe muet embrouille le joueur. | Moyenne |
| 3 | **Coûts 4 et 5** | Avec 3 coûts seulement, la fin de partie n'a plus de cible à viser. 2 ou 3 recrues rares par coût, à l'Ultime spectaculaire, donnent un objectif aux rounds 15 à 22. | Grosse (sprites) |
| 4 | **Intérêts sur les lueurs** (par exemple +1 par tranche de 10 gardées, au plus +3) | Ajoute la décision « dépenser maintenant ou économiser », cœur des auto-battlers, sans rien changer d'autre. | Petite |
| 5 | **Placement qui compte davantage** | Quelques effets liés à la position (protéger la case derrière soi, frapper la colonne en face, bonus quand deux recrues d'une famille sont adjacentes) récompensent le placement au lieu de « devant les costauds, derrière les tireurs ». | Moyenne |
| 6 | **Dégâts et soins sur la durée** | Nouveau style de jeu (poison, brûlure, régénération), base des arbres de talents (§7), et rend Brasier et Vapeurs complets. | Moyenne |
| 7 | **Bilan de défaite avec un fait décisif** | Comprendre pourquoi on a perdu donne envie de relancer. Prévu dans l'écran de score (§5). | Petite |
| 8 | **Choix de combinaison en coop** | Quand les deux joueurs ont un partenaire possible, laisser l'allié « offrir » son Assistance (un bouton en préparation) : une vraie décision à deux. | Moyenne |
| 9 | **Défi du jour** (graine commune + une règle spéciale) | Le moteur est déjà déterministe : une partie identique pour tout le monde, avec un tableau des scores entre amis. | Petite à moyenne |
| 10 | **Plus de variété d'ennemis par acte** | Les rounds se ressemblent entre deux boss. Des rounds « élite » avec une règle (ennemis protégés, horde rapide) obligent à adapter sa composition. | Moyenne |

**Recommandation** : 4 (intérêts) et 7 (bilan) tout de suite, car petits et très rentables ; puis 1 (paliers de famille) et 6 (dégâts sur la durée), qui préparent les arbres de talents ; le reste après le playtest.

## 10. Niveaux de difficulté (idée de Woody, 15/12)

Des **niveaux de Menace** qui s'ajoutent un par un, débloqués en gagnant au niveau précédent (comme les niveaux d'ascension des roguelites). Chaque niveau garde les précédents et ajoute une règle :

| Menace | Règle ajoutée |
|---|---|
| 1 | Ennemis +10 % PV et dégâts |
| 2 | Voile total −2 |
| 3 | Un mini-boss au round 4, 11 et 18 (élite avec une règle spéciale) |
| 4 | 1 lueur de moins par round |
| 5 | Boss renforcés : une compétence de plus et une deuxième phase |
| 6 | Ennemis +25 % PV et dégâts (au lieu de 10 %) |
| 7 | Cases de terrain plus fréquentes et plus dures (§11) |
| 8 | La boutique propose une offre de moins |

- Le score (§5) est multiplié selon la Menace (×1,1 par niveau) : la difficulté rapporte plus d'expérience.
- En duo, la Menace est celle de l'hôte, choisie au Campement.
- Tout se règle dans les données de la partie, sans toucher au moteur de combat (sauf les mini-boss et les deuxièmes phases).

## 11. Cases de terrain (idée de Woody, 15/12)

Avant chaque combat, quelques **cases du plateau reçoivent un effet**, des deux côtés, selon l'acte, le boss ou l'événement en cours. Elles sont **visibles pendant la préparation** : on adapte son placement à chaque combat.

| Case | Effet sur l'unité posée dessus | Lieu typique |
|---|---|---|
| Autel | +20 % de dégâts | Manoir, salle du duc |
| Ronces | −2 PV par action | Labyrinthe |
| Brume | 30 % d'esquive, mais −1 portée | Crypte |
| Source | Soin de 2 PV par action | Campement, mystères |
| Givre | Mana gagné −50 % | Acte 3 |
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
