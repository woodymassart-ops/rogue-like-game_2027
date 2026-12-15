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
| Flamme + Nature | **Brasier** | brûlure, 2 dégâts par tic pendant 3 tics |
| Flamme + Poison | **Vapeurs** | la brûlure touche aussi les voisins de la cible |
| Terre + Gravité | **Éboulement** | la cible est étourdie 20 tics (0.33.1) |
| Néant + Céleste | **Éclipse** | vole 8 mana à la cible et les rend au lanceur (0.36.1, baissé par Woody après la simulation) |
| Néant + Abyssal | **Gouffre** | la cible perd son bouclier |
| Cristallisation + Destruction | **Éclats** | 30 % des dégâts rebondissent sur une cible voisine |
| Cristallisation + Flamme | **Fonte** | −2 armure jusqu'à la fin du combat |
| Nature + Terre | **Racines** | la cible ne peut plus changer de cible |
| Céleste + Flamme | **Aurore** | soigne l'allié le plus blessé de la moitié des dégâts |
| Poison + Abyssal | **Corruption** | les soins sur la cible sont réduits de moitié |

Deux attaques du même élément ne déclenchent pas de combinaison. On renouvelle simplement la marque.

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
