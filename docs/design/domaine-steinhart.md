# #113 — Le Domaine Steinhart (remplace le Campement)

Claude, 15 décembre 2026. Demande de Woody : « que ce soit le domaine Steinhart avec tous des bâtiments, qu'on voie vraiment le perso se balader en 2D avec une fausse 3D entre chaque élément ». Vue choisie par Woody : **vue de dessus 3/4** (concepts dans `docs/sources/art/domaine/`).

## 1. L'expérience

Entre deux parties, le joueur revient chez lui : le Domaine Steinhart, une cour fortifiée vue de dessus en 3/4, au crépuscule. Aurun s'y promène librement (clavier, manette ou clic pour se déplacer). Quand il s'approche d'une porte, le nom du bâtiment s'affiche ; on entre d'un clic ou d'une touche, et le panneau du bâtiment s'ouvre par-dessus le domaine.

## 2. Les bâtiments (première version)

| Bâtiment | Place sur la carte | Rôle | Aujourd'hui |
|---|---|---|---|
| **Portail du domaine** | en bas, au centre | Partir en partie | Porte du Campement |
| **Manoir Steinhart** | en haut, au centre | Choix du héros, plus tard tenues | « Bientôt » |
| **Chapelle** | en haut à gauche | Ultimes alternatives | Chapelle |
| **Salle d'armes** | à gauche | Arbre de talents du héros | Tente du maître |
| **Atelier de Gromvir** (forge) | en bas à gauche | Outils de départ | Atelier |
| **Bibliothèque** | en haut à droite | Archives, souvenirs, scores | Feu de camp (déblocages) |
| **Taverne** | à droite | Jouer en duo, local ou en ligne | « Bientôt » |

Les restaurations de bâtiments (Archives) changeront plus tard leur apparence ; la première version garde un seul état par bâtiment.

## 3. Règles de la vue

- La carte est une seule image peinte (`Art/Decor/Domaine/Resources/Domaine/domaine.png`, 1536×1024), affichée en entier, mise à l'échelle de l'écran.
- Aurun ne marche que sur les allées pavées : un petit réseau de chemins (points reliés), avec une largeur de passage.
- Profondeur : Aurun rapetisse légèrement quand il monte vers le manoir (de 100 % en bas à 85 % en haut), ce qui donne la fausse 3D.
- Version 1 : le sprite actuel d'Aurun, retourné selon la direction, avec un balancement de marche. Les animations de marche dans 4 directions viendront ensuite (sprites dédiés).

## 4. Suite

1. Animations de marche d'Aurun (4 directions).
2. Restaurations visibles des bâtiments.
3. Manoir (choix du héros) et Taverne (duo), une fois les héros et la fusion des progressions décidés ([vision 0.36](../QA/vision-0.36.md)).
4. Petite vie du domaine : PNJ (recrues débloquées qui se promènent), fontaine et forge animées, sons d'ambiance.
