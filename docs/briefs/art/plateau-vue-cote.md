# Brief art : plateau en vue de côté

Auteur : `art-director`. Créé le 2026-12-13. Statut : **proposition, en attente du choix de Woody** (à noter dans `docs/DECISIONS.md`).
Maquettes et script : `docs/sources/art/plateau-cote/` (`maquette-cote-preparation.png`, `maquette-cote-combat.png`, `maquette-cote-duo.png`, `build_maquette.py`). On garde le pixel art hi-bit, la palette du Manoir et le contour `#1b1028` ; seule la caméra change.

## Grille (toile logique 640×360, ×2 en 720p)
- Camps face à face : alliés à gauche (regardent à droite), ennemis à droite (retournés si besoin). Frontière centrale : damier ivoire/ébène de 6 px, filets or, gemmes aux extrémités.
- Chaque camp : 2 colonnes (rang avant au centre, rang arrière au bord) × 5 cases empilées de haut en bas.
- Case : dalle en trapèze (le bord du haut rentre de 6 px par côté, perspective légère) de **86×32 px**, tranche de 5 px, pas vertical **44 px**, écart entre colonnes 4 px, demi-vide de 14 px de chaque côté de la frontière.
- Quinconce : les rangées impaires (2 et 4) se décalent de **7 px vers le centre**, symétrique des deux côtés.
- Plateau : 372 px logiques de large (744 px écran) sur environ 250 de haut, posé sur une estrade violette bordée d'or qui masque le tapis du décor actuel.
- Marbre : alliés acier `#43789a` / `#3a6a8c`, ennemis vin `#8c3a5c` / `#7e3454`, arête claire en haut à gauche, veines de 4 à 8 px. Aucun cyan ni rouge vif sur les dalles : ils restent sur les socles (ovale sous les pieds : cyan `#3DDCDC` J1, orange `#FF8C42` J2, rouge `#FF4D6D` ennemis).

## Échelle des sprites
- Sprites de 60 à 70 px, **jamais redessinés** : préparation à ×2 (pixel d'écran = 2 px logiques, entier), combat à **×2,5** (toile de 512×288), pas vertical 42. Les têtes dépassent de la rangée du dessus d'environ 20 px : le tri de profondeur se fait par ordonnée des pieds.
- Point à trancher : ×2,5 n'est pas entier. Alternative entière : combat à ×2 comme la préparation (plateau un peu plus petit). Je recommande ×2,5 sur le plateau seul, avec filtre point.
- Barres de vie (26×3) et de mana au-dessus de la tête, dans la toile du monde.

## Interface (1280×720, grille de 8 px)
- Haut : titre à gauche, **frise prévisionnelle au centre** (6 cartes de 116 px), round/Voile/lueurs à droite. Hauteur totale 52 px.
- **Gauche, près des alliés** : Banc (3×2) puis Malle (3×2), puis graine et « Recommencer ». Ce sont des sources de glisser-déposer : elles touchent le camp allié.
- **Droite** : « Équipe n/max », Synergies (4 lignes : icône, nom, n/max, bonus), zone de vente, gros bouton Prêt.
- Bas : étal de 5 cartes (96 px de haut) ; Relancer et Agrandir sur la rangée d'en-tête de l'étal.
- Colonnes latérales de 222 px : le plateau garde 744 px au centre. La zone sûre 16:9 est respectée ; sur 20:9 les colonnes se collent aux bords.
- Combat : on masque colonnes et étal. Restent la frise (cartes de 104 px, unité active cerclée d'or), le journal et Vitesse/Passer en bas, 2 icônes de synergies actives à gauche. L'allié qui se rue traverse la frontière avec 3 images fantômes cyan, traînée et poussière ; la case cible est cerclée d'or ; le projectile traverse la frontière en ligne droite avec traînée, éclat au point de tir et chiffre de dégâts.

## Duo en coop (2×10)
- Les 10 cases d'un rang ne tiennent pas en pile (vérifié : `maquette-cote-duo.png` a d'abord été testée en 10 rangées, illisible). Solution retenue : **chaque rang devient un double fil en zigzag**. Voie J1 comme en solo ; voie J2 décalée de 46 px vers l'extérieur et de 19 px vers le bas. 10 cases par rang, 4 fils par camp.
- Dalles réduites à 62×24 px, pas 38 px ; plateau de 984 px de large. Les colonnes Banc/Malle/Synergies se replient en rails de 62 px. Cyan/orange sur les socles et légende J1/J2 sous l'estrade.
- Inconvénient : les unités de J2 du rang avant sont un cran plus loin du centre que celles de J1. Cosmétique uniquement : les règles ne changent pas.

## À produire
1. `plateau-cote-estrade.png` (+ variante duo) : estrade, dalles allié/ennemi (2 variantes de marbre chacune), tranche, frontière, en pixel logique, fond transparent, sans contour de sprites. Remplace `plateau-manoir.png` (vue de dessus).
2. `fond-salon-cote.png` : même salon, **sol vu de côté, sans tapis**, plus haut sur l'écran (ligne d'horizon vers y=70), 864×360, mêmes teintes. Le tapis du fond actuel dépasse de l'estrade en duo.
3. Tuiles d'effets : traînée de ruée, poussière, éclats d'impact, projectiles (arc, magie, lance) en 3 à 4 images, côté droit.
4. Icônes de synergie 16×16 (aujourd'hui pastilles de couleur) et jalons « Avant / Arrière » pour le glisser-déposer.
