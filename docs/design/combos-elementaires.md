# Attaques élémentaires et combinaisons (#107)

Claude, 14 décembre 2026. Idée de Woody, à valider.

## 1. Le principe
- **Chaque recrue attaque avec son élément**, celui indiqué dans le [roster JDR](roster-jdr.md) : Terre, Néant, Abyssal, Céleste, Cristallisation, Destruction, Gravité, Poison, Nature ou Flamme.
- Une attaque laisse une **marque d'élément** sur sa cible jusqu'à la fin de la prochaine action alliée.
- Quand un **autre allié** frappe une cible marquée avec un élément **compatible**, il déclenche une **combinaison**. L'attaque fait **+50 % de dégâts** et un petit effet s'ajoute. La marque est consommée.
- **En duo**, une combinaison entre les recrues **des deux joueurs** fait **+75 %**. Cela rend l'effet du partenaire visible, priorité de l'analyse 0.23.
- Les **ennemis** ont eux aussi un élément. Les Esitnaéens frappent avec le Néant, et leurs combinaisons contre nous servent d'avertissement.

Le principe est repris de jeux à réactions élémentaires. Nos noms et nos règles sont originaux.

## 2. Les 10 combinaisons proposées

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

## 3. Lisibilité
- Un petit **symbole d'élément** apparaît sur la cible marquée.
- Au déclenchement, le **nom de la combinaison** s'affiche en grand une fois, avec un flash coloré et un son.
- Dans la frise, une **icône de chaîne** relie les deux attaquants.
- Une page « Combinaisons » est ajoutée au codex, avec celles déjà découvertes.
- À la boutique, une info-bulle signale qu'une recrue « combine avec » telle autre de ton plateau ou de celui de ton allié.

## 4. Règles techniques
- Le calcul reste en C# pur et déterministe. La marque fait partie de l'état du combat et compte dans l'empreinte.
- Les combinaisons sont décrites dans une table de données, ce qui permet d'en ajouter sans toucher au moteur.
- L'équilibrage se fait sur 1 000 graines appariées. Le bot adaptatif doit rester entre 55 et 65 %, en solo comme en duo. On cherche aussi plus de diversité, et pas une combinaison unique qui domine les autres.

## 5. À valider par Woody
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
