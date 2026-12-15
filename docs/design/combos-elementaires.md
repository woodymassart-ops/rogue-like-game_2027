# Attaques élémentaires et combinaisons (#107)

## 1. Règle jouée · #119 · 15 décembre 2026 · Codex

Une combinaison se déclenche sur un **Ultime allié** qui vise au moins un ennemi vivant sans protection contre cet Ultime. Une attaque ordinaire ne pose aucune marque. Le lanceur et le partenaire doivent être distincts et hors invocation. Un allié mort ou charmé ne peut pas assister. Les ennemis ne combinent pas.

Le partenaire compatible de l’autre joueur garde la priorité. À propriétaire égal, les recrues passent avant Aurun, puis le premier partenaire dans l’ordre de parcours du plateau l’emporte. Une seule assistance par Ultime, **+50 %** de dégâts en solo comme en duo.

**Éclipse avec Aurun** est disponible une fois par combat pour toute l’équipe, qu’il lance ou assiste. Ensuite la recherche continue avec les autres partenaires. Deux recrues peuvent toujours répéter Éclipse. Le Halo et le vol de 8 mana sont inchangés.

**Exemples en boutique** — Crocs-de-Suie peut lancer Grand pétard avec Ricksack pour Brasier ou avec la Porte parlante pour Fonte. Un partenaire de soutien suffit. Un Ultime de soin seul ne déclenche rien. Voir [l’inventaire et les fréquences](../BALANCE.md#119--répartition-des-éléments).

## 2. Les 10 combinaisons

| Éléments | Combinaison | Effet ajouté (en plus du bonus de dégâts) |
|---|---|---|
| Flamme + Poison | **Brasier** | Brûlure de 2 et 1 dose de Poison pendant 3 actions |
| Flamme + Abyssal | **Vapeurs** | Brûlure de 2 pendant 3 actions sur la cible et ses voisins orthogonaux |
| Terre + Gravité | **Éboulement** | la cible est étourdie 20 tics (0.33.1) |
| Néant + Céleste | **Éclipse** | vole 8 mana à la cible et les rend au lanceur (0.36.1, baissé par Woody après la simulation) |
| Néant + Abyssal | **Gouffre** | la cible perd son bouclier |
| Cristallisation + Destruction | **Éclats** | 30 % des dégâts rebondissent sur une cible voisine |
| Cristallisation + Flamme | **Fonte** | −2 armure jusqu'à la fin du combat |
| Nature + Terre | **Racines** | Ralentissement de 30 % pendant 2 actions sur la cible et ses voisins orthogonaux |
| Céleste + Flamme | **Aurore** | soigne l'allié le plus blessé de la moitié des dégâts |
| Néant + Poison | **Corruption** | 3 dégâts par action pendant 3 actions, puis le lanceur récupère en mana les PV perdus par cet effet |

### Règles jouées depuis #115

Le tableau suit le §2 du [design des effets durables](effets-durables-et-bestiaire.md). La décision de Woody en fin de page remplace la proposition initiale de marques. Seule une Ultime alliée qui vise un adversaire sans protection peut déclencher une assistance. Priorité au partenaire de l’autre joueur. Les dégâts directs de l’Ultime gagnent 50 %. Les puissances des effets ajoutés restent fixes. La zone part du premier adversaire non protégé, même si le coup initial le tue.

**Ordre de résolution.** À l’ouverture du tour du porteur, avant sa compétence, on applique Poison, Brûlure, Corruptions dans l’ordre de pose puis Régénération. La mort interrompt la séquence. La Brûlure divise par deux les soins, arrondis vers le bas, y compris la dernière Régénération simultanée. Chaque soin qui restaure des PV retire une dose de Poison. On décrémente ensuite les durées et on règle les Corruptions expirées. Le Saignement se déclenche juste avant les impacts, une fois par compétence qui attaque, même en zone. Il compte des attaques et ignore les actions de soutien.

**Calcul.** Chaque dose vaut un dégât. Poison et Saignement cumulent respectivement 10 et 5 doses maximum, avec une durée commune rafraîchie sans la raccourcir. Seul le Poison ignore l’armure. Les autres dégâts subissent l’armure une fois par effet (minimum 1), puis tous passent par le bouclier. Aucun critique ni gain de mana de coup reçu. La Brûlure et la Régénération les plus fortes restent, à puissance égale la durée la plus longue reste.

**Corruption.** Une seule par lanceur et par cible. Une nouvelle pose conserve les PV déjà prélevés. La fin de durée, la mort de la cible ou la purification au lancement de sa compétence éveillée rendent ces PV en mana au lanceur vivant, dans la limite de sa jauge. Le bouclier et les dégâts excédentaires ne rapportent rien.

**Vitesse.** Accélération et Ralentissement changent de 30 % la vitesse du temps d’attente restant puis des intervalles suivants, sans modifier les tics d’étourdissement. Plancher de 50 % de la VIT de base. La plus forte variation du même signe reste, deux effets opposés s’annulent. L’action qui termine l’effet reprend ensuite son délai normal.

## 3. Lisibilité envisagée
- Un symbole identifie l’élément de chaque recrue.
- Au déclenchement, le **nom de la combinaison** s'affiche en grand une fois, avec un flash coloré et un son.
- Dans la frise, une **icône de chaîne** relie les deux attaquants.
- Une page « Combinaisons » est ajoutée au codex, avec celles déjà découvertes.
- À la boutique, une info-bulle signale qu'une recrue « combine avec » telle autre de ton plateau ou de celui de ton allié.

## 4. Règles techniques

La table symétrique `UltimateCombos.Pair` et la sélection du partenaire sont en C# pur. Le compteur d’Éclipse avec Aurun appartient au combat. Le rapport #119 suit les graines 1 à 1 000 en solo, avec une cible de 35 à 45 % de victoires.

## 5. Historique des questions du 14 décembre
1. Bonus de **+50 %**, et **+75 %** entre les deux joueurs ?
2. La liste des 10 combinaisons ?
3. Les ennemis peuvent-ils combiner contre nous ?

## Réponse de Woody (14/12, soir)

> « Quand un perso lance son ultime, si un autre joueur a un autre perso qui a une combinaison, ça donne un buff. Et ça pourrait rajouter une anim spéciale : le perso de l'affinité vient assister. »

Conséquences pour #107, à confirmer avec Woody avant de coder :
- **Déclencheur : l'Ultime**, et non chaque attaque. La combinaison se joue entre les recrues des deux joueurs (en solo, entre deux recrues de l'équipe).
- **Effet** : un buff (bonus de dégâts de l'Ultime, plus l'effet de la combinaison du tableau ci-dessus).
- **Mise en scène « Assistance »** : la recrue de l'élément compatible apparaît à côté du lanceur et joue un petit geste d'appui pendant l'Ultime.
- Restent ouverts : la valeur du buff (+50 % proposé), et si les ennemis peuvent aussi combiner.

**Décision de Woody (14/12, nuit)** : bonus de **+50 %** sur l'Ultime ; **les ennemis ne combinent pas**.
