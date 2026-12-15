# #114 — Carte à embranchements (remplace les deux portes)

Claude, 15 décembre 2026. Demande de Woody : « nos choix à deux portes devraient être moins linéaires, un multi-embranchement qui arrive au même endroit à la fin », dans l'esprit des cartes de roguelites à chemins.

## 1. Aujourd'hui

`ManorMap.cs` : 3 actes de 7 colonnes plus le boss final. Aux colonnes 2 à 5, deux portes au choix ; les autres colonnes sont fixes (combat, élite, mini-boss). Le choix d'une colonne n'engage à rien pour la suivante : on ne trace pas de chemin.

## 2. Ce qui change

Chaque acte devient un **graphe** de salles qu'on traverse de bas en haut :

- **Départ commun** (colonne 1, un combat) et **arrivée commune** : le mini-boss de l'acte (le duc et la Veille à l'acte 3, puis le boss final).
- Entre les deux, **5 colonnes de 2 à 4 salles**. Chaque salle est reliée à 1 à 3 salles de la colonne suivante, uniquement vers ses voisines (pas de croisement de lignes, pour rester lisible).
- **Le choix engage** : depuis une salle, on ne peut aller que vers celles qui lui sont reliées. On voit toute la carte de l'acte dès le départ et on planifie son chemin (« je passe par le marchand avant l'élite »).
- **Types de salles** : ceux qui existent déjà (combat, élite, mystère, repos, marchand, trésor). Règles de génération :
  - au moins un chemin sans élite et un chemin avec 2 élites par acte (risque contre récompense) ;
  - jamais deux repos ou deux marchands de suite sur un même chemin ;
  - une salle de repos ou un marchand garanti dans la colonne juste avant le mini-boss ;
  - au plus un trésor par acte.
- Le nombre de **rounds ne change pas** (22) : une salle = un round, l'équilibrage des combats reste valable.

## 3. En duo

- Les deux joueurs avancent **ensemble** sur la même carte (le plateau est commun).
- Le choix de la salle suivante se fait **par vote**, comme les portes aujourd'hui ; en cas de désaccord, la règle actuelle s'applique (tirage avec la graine). L'allié absent suit le vote de l'hôte (#109).
- Le Rival garde sa place : sa pression s'affiche sur les salles où il peut apparaître.

## 4. Écran

- La carte de l'acte en plein écran (sur le parchemin actuel) : salles en icônes, lignes entre elles, chemin parcouru en doré, salles accessibles qui pulsent.
- Survol ou appui long : nom de la salle et ce qu'elle rapporte.
- En 1280×720 et sur mobile : la carte défile verticalement si besoin.

## 5. Technique

- Génération déterministe (`Pcg32`, flux « map22 » existant), identique sur les deux PC.
- `Validate` vérifie : tout est relié du départ à l'arrivée, aucune salle isolée, pas de lignes croisées, règles du §2.
- La partie mémorise la salle actuelle (sauvegarde et reprise en ligne).
- Les cases de terrain (#115) pourront dépendre du type de salle.
