# Brief art : plateau et fond du Manoir des Haukke

Auteur : `art-director`. Créé le 2026-12-12. Statut : **proposition, en attente du choix de Woody** (section 2.1). Une fois le choix fait, le noter dans `docs/DECISIONS.md`.

Cadre : DA « NecroDancer / Celeste » (DECISIONS du 2026-12-12) : pixel art à grille nette, palette limitée, sprites d'environ 64 px affichés ×2, contour sombre `#1b1028`. Inspiration TFT pour la **lisibilité du plateau seulement** (cases claires, camps distincts, lumière qui guide l'œil), sans copier de visuels, de formes ni de palettes d'un jeu existant.

Note : `docs/ART.md` décrit encore les directions A/B/C et un canevas 32×32. Il est dépassé par les décisions du 2026-12-12. Sa section « Guide de style retenu » doit reprendre la grille de la section 0 ci-dessous.

---

## 0. Grille de référence (à fixer avant tout)

Les sprites font 64 px et s'affichent à ×2 en 1280×720. Le pixel du jeu est donc **1 pixel logique = 2 pixels écran à 720p, 3 à 1080p, 4 à 1440p**. Toute image de décor doit partager ce pixel.

| Élément | Valeur |
|---|---|
| Résolution logique (zone 16:9 sûre) | **640×360** |
| Toile des calques de fond | **864×360** (la zone sûre est centrée : 112 px de décor de chaque côté, pour les téléphones 20:9 = 800×360 et les écrans 21:9 ; marge de dérive de la parallaxe ±16 px) |
| Échelle 1280×720 / 1920×1080 / 2560×1440 | ×2 / ×3 / ×4 (toujours entière) |
| Contour | `#1b1028`, 1 px logique, sur tout ce qui est jouable ou touchable (unités, props du plateau, bords de dalles). Le fond lointain n'a **pas** de contour (voir 3.1) mais utilise `#1b1028` comme ombre la plus profonde |
| Lumière | Lune par les vitraux depuis le **haut gauche** (froide, bleue) + bougies (chaudes, locales). Même direction que les sprites |
| Filtre Unity | Point, sans mipmaps, sans compression |

### Palette du décor (29 teintes, à verrouiller dans `docs/sources/art/decor-manoir/palette-decor.hex`)

Le décor est volontairement **moins saturé** que les personnages : ce sont eux qui doivent ressortir. Seules les flammes et la lune ont des teintes vives.

| Rôle | Codes |
|---|---|
| Ombres profondes | `#1b1028` `#2a1a3d` `#3a2a52` `#4d3a6b` |
| Violet moyen (murs, ombres douces) | `#62508a` `#7e6aa6` |
| Rouge vin (tentures, ennemis) | `#4a1f3a` `#6b2c4a` `#8c3a5c` |
| Bois | `#3b2430` `#5a3a3c` `#7d5440` `#a47a52` |
| Or (filets, bordures) | `#7a5a2a` `#b88a2e` `#e6b84a` `#ffe08a` |
| Bleu nuit et lune | `#1e2f5e` `#2f4a8a` `#4d73b8` `#8fb4e8` `#cfe4ff` |
| Bougie | `#ff9a3c` `#ffd36b` `#fff1b8` |
| Ivoire / marbre | `#e9dcc3` `#b9a98f` `#8a7d78` |
| Teinte camp allié (marbre acier) | `#3d6f8f` |

Les codes de camp de l'interface (`ART.md` : joueur 1 cyan `#3DDCDC`, joueur 2 orange `#FF8C42`, ennemi rouge `#FF4D6D`) restent réservés aux **socles, surbrillances et bordures d'interface**. Aucune dalle ne les utilise.

Procédure : extraire 24 à 32 couleurs de `planche-roster-pixel.png` (outil `palette_tool.py` de generate2dsprite), vérifier que `#1b1028` y figure, puis fusionner avec la table ci-dessus. Le fichier `.hex` obtenu est passé en `--palette` à **toutes** les finitions du décor.

---

## 1. Diagnostic : pourquoi ça fait « UI de debug »

Constats faits sur `capture-combat-0.6.0.png` et `capture-preparation-0.5.0.png`.

**Les cases**
- 16 rectangles identiques, remplis d'un aplat (bordeaux en haut, bleu en bas) avec un liseré de 1 px. Rien ne dit que c'est un sol : on lit un tableau de widgets.
- Aucun relief : pas d'épaisseur, pas d'ombre, pas de joint. Les unités ne « posent » pas les pieds, elles flottent dans une boîte.
- Les cases sont **larges et basses** (environ 305×125 px en combat, 180×92 en préparation) : le sprite de 64 px occupe le tiers de la case, le reste est vide.
- La séparation des camps repose **uniquement sur la couleur** (rouge contre bleu) : mauvais pour le daltonisme, et la frontière entre les deux camps n'existe pas (les deux blocs se touchent).
- Avant et arrière ne se distinguent que par l'étiquette de texte. En combat, même cette étiquette disparaît.
- Les cases rognent les sprites (« les cases rognent les débordements ») : une tête qui dépasse est coupée, ce qui supprime toute profondeur.
- Les cases changent de taille entre préparation et combat : le plateau n'a pas d'identité spatiale stable.

**Les panneaux**
- Aplats bleu nuit avec un filet clair et des coins qui n'existent pas : même traitement pour le titre, le bandeau, la boutique, le journal. Aucune hiérarchie de matière (bois, or, verre).
- Les barres de PV, mana et bouclier sont dans des encarts noirs collés à droite du sprite : ils masquent la case voisine et ajoutent du bruit.
- Les cadres 9-slice de 24 px sont trop petits pour porter un décor (pas de coins ornés).

**Le fond**
- Une bande violette presque unie avec un silhouette de toit et quelques fenêtres orangées en bas à gauche : visible seulement dans les marges, **entièrement recouverte** par les panneaux. On ne voit jamais « le salon ».
- Une seule couche, sans profondeur, sans source de lumière : rien n'éclaire le plateau, donc rien ne le met en valeur.
- Les décors 320×180 d'origine (`Manor/`) étaient dessinés pour un pixel ×4, alors que les sprites sont à ×2 : **deux tailles de pixel** coexistent.

**Ce qui fonctionne et qu'on garde** : les sprites (contour, couleurs d'identité), la palette générale violet nuit et or, les polices lisibles, la frise d'ordre de tour.

---

## 2. Direction du plateau

### 2.1 Trois options (choix de Woody)

| Option | Idée | Pour | Contre |
|---|---|---|---|
| **A. L'estrade-échiquier (recommandée)** | Une estrade de marbre au milieu du salon, 4×4 dalles en damier discret, bordée d'un cadre de bois et d'or, avec candélabres aux angles | Le thème « Varimas joue aux échecs » devient **le sol même** ; cases nettes ; frontière évidente (ruban central) ; facile à découper et à aligner avec l'UI | Un peu « jeu de plateau » : assumé |
| B. Dallage et tapis | Le sol du salon lui-même, le plateau étant un grand tapis à motifs losangés | Plus naturel, immersion | Cases suggérées par un motif : lisibilité moins franche, pire sur téléphone |
| C. Diorama sur table | Le plateau est un échiquier posé sur une grande table, vue de dessus à 45° | Très « TFT » (arène isolée) | Vue plus haute que celle des sprites (de face) : incohérence de perspective |

La suite décrit l'option A. Si Woody choisit B ou C, seuls les prompts de tuiles (4.2) et du cadre (4.3) changent.

### 2.2 Vue, grille et géométrie

- **Vue** : trois quarts frontale (caméra basse, environ 30° d'élévation), **sans rotation isométrique** : les cases restent des rectangles en écran, ce qui garde la zone cliquable UI Toolkit exactement alignée sur l'image. L'effet de profondeur vient des tuiles écrasées, de leur épaisseur et de la lumière.
- **Grille** : 4 colonnes × 4 rangs, comme le GDD. De haut en bas : rang ennemi arrière (R0), rang ennemi avant (R1), **frontière**, rang allié avant (R2), rang allié arrière (R3).
- **Cote logique** (pixels de la plate 640×360) :

| Élément | Taille | Position (coin haut gauche) |
|---|---|---|
| Image du plateau (cadre compris) | 416×216 | x 16, y 64 |
| Dalle (zone cliquable) | **96×44** | colonne c : x = 32 + 96·c |
| R0 / R1 | – | y = 72 / 116 |
| Frontière | 384×20 | x 32, y 160 |
| R2 / R3 | – | y = 180 / 224 |
| Tranche avant de l'estrade (épaisseur) | 416×12 | y 268 |

En pixels écran : ×2 donne des dalles de 192×88 (comme aujourd'hui, 182×92 en préparation), ×3 des dalles de 288×132. Le plateau garde la **même position en préparation et en combat** ; seul ce qui l'entoure change (section 5).

- Un sprite de 64 px posé dans une dalle de 44 px de haut déborde de 20 px vers le haut sur le rang du dessus. C'est voulu : les pieds sont ancrés au tiers bas de la dalle, la tête recouvre la dalle d'arrière, les rangs se dessinent de l'arrière vers l'avant (R0 d'abord). Ne jamais rogner les sprites.

### 2.3 Rester lisible (règles non négociables)

1. **Dalles mates et calmes** : luminosité entre 30 % et 45 %, écart clair/sombre d'une même dalle d'au plus 12 % de luminosité, aucune texture contrastée. Les unités saturées avec un contour `#1b1028` ressortent. Test : gris à 25 % de taille, toutes les unités doivent rester reconnaissables.
2. **Cases nettes** : joint sombre de 1 px (`#1b1028` à 60 % ou `#2a1a3d`) entre les dalles, liseré clair de 1 px sur l'arête haute et gauche, face avant de 3 px plus sombre. Le damier clair/sombre est discret : ce n'est **pas** un damier noir et blanc.
3. **Camps par teinte et par matière, jamais par la teinte seule** :
   - côté **allié** : marbre bleu acier, veines ivoire, filets d'or ;
   - côté **ennemi** : marbre rouge vin, filets plus sombres, quelques fissures ;
   - le camp est aussi dit par la **frontière** et par un **socle coloré** sous chaque unité (géré par l'interface, `ART.md` section 0).
4. **Rang avant et arrière distincts sans couleur** :
   - avant : dalle plus claire de +6 %, **glyphe de pion** gravé dans le coin bas gauche (14×14), filet d'or le long de la frontière ;
   - arrière : dalle plus sombre de −6 %, **glyphe de fou** gravé, marche en retrait de 4 px vers le cadre.
   Les deux glyphes sont en deux tons (surface + ombre), jamais en couleur d'accent. Cela reprend aussi le jeu d'échecs de Varimas.
5. **Frontière décorative** de 20 px de haut entre R1 et R2 : ruban de bordure en damier ivoire et nuit (carrés de 5 px) encadré de deux filets d'or, avec aux deux extrémités un **embout** (pièce d'échecs dorée de 16 px) et une bougie plus haut à gauche et à droite, **hors** de la grille. Cette bande reste plate, sans objet haut au milieu : les têtes des unités du rang allié avant la recouvrent.
6. **États de case** (survol, sélection, dépôt valide/invalide, cible, portée) : **ne pas les peindre dans le plateau**. Ce sont des superpositions de 96×44 gérées par l'interface (liseré de 1 px en `#3DDCDC`, `#FF8C42`, `#FF4D6D`, pulsation de 2 frames), produites par le générateur d'interface existant (`docs/sources/art/make-ui.ps1`). Zéro génération d'image pour cela.
7. **Pas d'élément lumineux ou saturé dans la grille.** Les flammes et lueurs sont à l'extérieur du cadre. Leur lumière douce (alpha ≤ 25 %) peut déborder sur le bord des dalles, jamais sur le centre.
8. **Boss** : un boss de 120×120 (Varimas) occupe 2 colonnes sur le rang arrière ennemi ; la zone du fond derrière R0 (y 22 à 110, x 32 à 416) reste donc calme et sombre.

### 2.4 Composition du plateau

Les modèles d'image dessinent mal une grille exacte. On **ne génère donc pas le plateau d'un bloc** : on génère des tuiles, un cadre et des props, puis un script assemble une image de 416×216 sur la grille ci-dessus et écrit `plateau-grille.json` (coordonnées des 16 cases, de la frontière et des points d'ancrage des pieds). Ce JSON est la source de vérité de l'alignement pour l'UI.

---

## 3. Direction du fond

### 3.1 Le salon du Manoir des Haukke

Vue : la même caméra basse que le plateau. On voit le **mur du fond** du salon dans le tiers haut (y 0 à 80 de la toile), puis le **sol** (parquet et grand tapis) tout le reste. L'estrade est posée sur ce sol.

Ambiance : salon de réception ancien, nuit, une lune bleue par de hauts vitraux, des bougies chaudes qui allument des îlots d'or. Les motifs d'échecs rappellent Varimas (frise de damiers, statues de pièces, tapisserie de cavalier) sans en faire un décor de jeu d'échecs. Familial : tableaux d'ancêtres, bibliothèques, horloge comtoise.

Règle de profondeur par le style : **fond lointain sans contour** (formes plates avec 3 à 4 tons, ombres profondes en `#1b1028`), **mi-plan et avant-plan avec contour**, props du plateau avec contour le plus net. Les sprites sont ainsi toujours les éléments les mieux détourés de l'écran.

### 3.2 Calques (toile 864×360, zone sûre centrale 640×360)

| Ordre (fond vers avant) | Calque | Contenu | Alpha | Parallaxe (facteur de la dérive caméra) |
|---|---|---|---|---|
| 0 | `fond-salon` | Mur, 3 vitraux avec la lune, tentures, parquet, grand tapis sous l'estrade, ombres et reflets doux | opaque | 0 |
| 1 | `salon-milieu` | Colonnes, bibliothèques, horloge, cadres, rideaux, statues de pièces d'échecs sur piédestal | oui | 0,04 |
| 2 | *plateau* | Cadre, dalles, frontière, props du plateau (hors parallaxe, c'est le plan de jeu) | oui | 1 |
| 3 | *unités, effets de combat* | Sprites triés par Y | oui | 1 |
| 4 | `salon-avant` | Bords sombres : rideau haut gauche, bras de lustre et chaînes, coin de table à échiquier en bas à droite, balustre en bas à gauche. Le centre reste vide | oui | −0,06 |
| 5 | `rayons-lune` | Trois rayons de lune obliques, bleu pâle semi-transparent | oui (alpha ≤ 35 %) | 0,08 |
| 6 | *poussières, flammes* | Particules de poussière de 2×2 px, flammes animées (props) | oui | – |
| 7 | *interface* | UI Toolkit, par-dessus tout | – | – |

La parallaxe est une **dérive lente** (±8 px, cycle de 10 à 14 s) plus un léger décalage au survol, en pas de pixels entiers ; ce n'est pas un défilement de plateforme. En combat le mouvement est réduit de moitié pour ne pas gêner la lecture.

### 3.3 Fond de préparation et fond de combat

Un **seul** jeu de calques, deux **profils de lumière** appliqués par Unity (pas de seconde génération au départ) :

| | Préparation | Combat |
|---|---|---|
| Lumière générale | chaude, +10 % (bougies allumées, calme) | −20 %, teinte bleu nuit ; rayons de lune à 100 % |
| Lueur côté ennemi | aucune | lueur rouge vin douce sur R0 et R1 (alpha 15 %) |
| Flammes | stables | vacillantes plus vite, projettent de petites ombres |
| Vignettage | léger | plus marqué (bords sombres, centre dégagé) |
| Parallaxe | 100 % | 50 % |

Option, seulement si ce traitement ne suffit pas à Woody : une **variante combat** du calque 0 (lune plus haute, tentures sombres, sol plus rouge côté ennemi), obtenue par modification de l'image maîtresse et contrôlée avec `edit_locality_check.py` pour vérifier que seules les zones prévues ont changé (lot 5).

---

## 4. Plan de production avec Agent Sprite Forge

Skills : `generate2dmap` (tuiles, props, plaques, parallaxe) et `generate2dmedia` (appel d'image). Chaque image passe par `route_media.py` ; on déclare la route utilisée (API, Codex local, etc.) et on garde `job.json` + prompt à côté du fichier source. **Aucune ne doit contenir de texte, de personnages ni de lettres.**

### 4.0 Préparation (avant toute génération)

1. Capacité : `py -3 .claude/skills/generate2dmedia/scripts/forge_doctor.py --host-tools none --save .forge/decor/doctor.json`. Si `encoding.stdout` échoue, définir `PYTHONUTF8=1`. Sur cette machine, `python` n'est pas dans le PATH : utiliser `py -3`, comme pour les essais de sprites.
2. Verrouiller `palette-decor.hex` (section 0).
3. Image de référence de style : `docs/sources/art/forge-essai/planche-roster-pixel.png`, jointe avec cette consigne : « match the colour mood, dark outline weight and level of finish; do NOT reproduce any character ».
4. Estimer le coût de chaque lot avec `route_media.py ... --dry-run` et le présenter à Woody avant de lancer plus de 6 images.
5. Dossiers : sources et prompts dans `docs/sources/art/decor-manoir/` ; sorties brutes dans `.forge/decor/` (ignoré par git) ; livrables dans `Assets/_Project/Art/Decor/Manoir/`.

### 4.1 Liste exacte des images

Taille finale en pixels logiques. « hibit » = fond peint plat sans ligne puis `hibit_plate.py` ; « pixel » = finition pixel avec contour.

| Lot | Fichier final | Taille finale | Source générée | Finition | Remarques |
|---|---|---|---|---|---|
| 1 | `tuile-allie-claire`, `tuile-allie-sombre` | 96×44 chacune | 1 feuille 2×2, 1024×1024 | hibit par tuile (écrasement vertical puis `--size 96x44`) | marbre bleu acier |
| 1 | `tuile-ennemie-claire`, `tuile-ennemie-sombre` | 96×44 | 1 feuille 2×2 | idem | marbre rouge vin |
| 1 | `glyphe-pion`, `glyphe-fou` | 14×14 | 1 feuille 1×2 sur fond uni | pixel | gravés, 2 tons |
| 1 | `frontiere-ruban` | 384×20 | 1 bande 1536×1024 (zone utile 1536×80, rognée) | hibit | doit être répétable en x |
| 1 | `frontiere-embout-g`, `-d` | 16×20 | feuille de props | pixel | miroir l'un de l'autre |
| 1 | `estrade-moulure-haut` | 416×16 | feuille de props | pixel | répétable en x |
| 1 | `estrade-flanc` | 16×196 | feuille de props | pixel | répétable en y, miroir pour l'autre côté |
| 1 | `estrade-tranche-avant` | 416×12 | feuille de props | pixel | frise de pions sculptés |
| 1 | `plateau-manoir` + `plateau-grille.json` | **416×216** | assemblage par script | contrôle de couleur | voir 2.4 |
| 2 | `candelabre-haut` (×2 variantes) | 24×56 | feuille de props | pixel | aux 4 angles de l'estrade |
| 2 | `flamme-bougie` | 8×12, 4 frames | planche d'animation | pixel | superposée aux bougies |
| 2 | `bougie-sol`, `bougie-table` | 8×14 | feuille de props | pixel | |
| 2 | `lustre` | 112×88 | feuille de props | pixel | pour `salon-avant`, 4 flammes |
| 2 | `piece-roi`, `-dame`, `-cavalier`, `-fou`, `-tour`, `-pion` × ivoire / nuit | 24×40 | 2 feuilles 3×2 | pixel | 12 sprites, décor du calque 1 et des coins |
| 2 | `horloge-comtoise`, `bibliotheque`, `cadre-portrait` (×3), `fauteuil`, `table-echiquier` | 40×96, 96×112, 32×40, 48×48, 80×56 | feuilles de props | pixel | pièces pour les calques 1 et 4 |
| 3 | `fond-salon` | **864×360** | 1 peinture 1536×1024 | hibit, 28 couleurs, `--palette` partagée | opaque, calque 0 |
| 3 | `salon-milieu` | 864×360 | 1 peinture sur fond vert `#00ff00` | pixel avec détourage | alpha |
| 3 | `salon-avant` | 864×360 | 1 peinture sur fond vert `#00ff00` | pixel avec détourage | alpha, centre vide |
| 3 | `rayons-lune` | 864×360 | 1 peinture sur noir | hibit, 6 couleurs, luminance vers alpha ≤ 35 % | pas de mode additif possible dans UI Toolkit (section 5) |
| 4 | `panneau-bois-or` (9-slice), `bandeau-titre` | 48×48 + 384×24 | feuille de props | pixel | optionnel : remplace les panneaux plats (section 6) |
| 5 | `fond-salon-combat` | 864×360 | variante de la peinture du calque 0 | hibit | seulement si le profil de lumière ne suffit pas |

Total : environ 6 appels pour le lot 1, 4 pour le lot 2, 4 pour le lot 3, plus les reprises (comptez 2 prises par image jusqu'à approbation). L'ordre est **lot 1, lot 3 calque 0, lot 2, reste du lot 3, lot 4, lot 5**.

### 4.2 Prompts prêts à l'emploi

Bloc de style commun (ajouté en tête de **chaque** prompt) :

```
STYLE LOCK: dark gothic-cosy manor salon at night, painted in flat colour shapes with a restrained palette. Muted violet, wine red, aged wood, antique gold, ivory, moon blue. The look must sit next to bright saturated chunky pixel-art characters without competing with them: decor is darker and less saturated than characters. Key light: cold moonlight from the upper left. Local warm candlelight (orange-yellow) only near candles. Shadows are deep violet #1b1028, never pure black. No text, no letters, no logos, no signature, no characters, no creatures, no UI.
PALETTE GUIDE: #1b1028 #2a1a3d #3a2a52 #4d3a6b #62508a #7e6aa6 #4a1f3a #6b2c4a #8c3a5c #3b2430 #5a3a3c #7d5440 #a47a52 #7a5a2a #b88a2e #e6b84a #ffe08a #1e2f5e #2f4a8a #4d73b8 #8fb4e8 #cfe4ff #ff9a3c #ffd36b #fff1b8 #e9dcc3 #b9a98f #8a7d78 #3d6f8f
```

Les prompts sont écrits en anglais (meilleur résultat des modèles d'image). Pour les lots « hibit » : **ne jamais écrire « pixel art »**, peindre plat et sans ligne (règle de `generate2dmap`). Pour les lots « pixel » : demander un contour sombre épais, il sera ramené à 1 px.

**P1 — Dalles de l'estrade, camp allié (`--size 1024x1024`)**
```
[STYLE LOCK] ROLE: floor tile texture for a game board, ally side. SUBJECT: a flat 2x2 patch of four square polished marble floor tiles seen perfectly straight from above, alternating a slightly lighter and slightly darker tone like a very subtle chessboard. Blue-steel marble (#3d6f8f family, light tile about 42 percent luminance, dark tile about 32 percent), thin ivory veins, thin antique gold inlay line along the tile joints. Thin dark grout line (#2a1a3d) between tiles. VIEW: orthographic top-down, no perspective, no bevel, no shadow, tiles fill the entire image edge to edge. MATERIAL: matte, low contrast, no bright speculars, no cracks. EXCLUDE: objects, text, glints, strong highlights, black and white chess squares.
```

**P2 — Dalles, camp ennemi** : identique à P1 en remplaçant la matière par « wine-red marble (#6b2c4a and #4a1f3a family), darker veins, a few fine hairline cracks, thin dark bronze inlay along the joints ».

**P3 — Glyphes de rang (`--size 1024x1024`, fond uni `#00ff00` à détourer)**
```
[STYLE LOCK] ROLE: two engraved floor emblems. SUBJECT: left, a chess PAWN silhouette emblem; right, a chess BISHOP silhouette emblem; each inside its own half of the image, centred, simple bold shapes, carved into stone seen from straight above: lighter top-left edge, darker bottom-right edge, two tones only plus a thick dark #1b1028 outline. BACKGROUND: flat pure green #00ff00, no shadow on it. EXCLUDE: text, colours other than gold-beige stone tones.
```

**P4 — Ruban de frontière (`--size 1536x1024`, zone utile : bande centrale)**
```
[STYLE LOCK] ROLE: decorative border strip that separates the two sides of a game board. SUBJECT: one long horizontal ribbon inlaid in the floor, centred vertically and spanning the whole image width edge to edge: a two-row chequered band of ivory (#e9dcc3) and night-violet (#2a1a3d) small squares, framed above and below by a thin antique-gold line (#b88a2e, highlight #ffe08a). VIEW: seen from a low three-quarter angle, flat on the floor, perfectly horizontal, repeatable left to right without a visible seam. Plain very dark violet #1b1028 above and below the band. EXCLUDE: any object on the band, shadows, text, perspective convergence.
```

**P5 — Kit de l'estrade (feuille de props, `--size 1536x1024`, fond `#00ff00`, grille 2×3)**
```
[STYLE LOCK] ROLE: modular edge pieces for a raised marble game platform in a gothic manor salon. SUBJECT, a clean 2 columns x 3 rows layout with generous empty space between items: (1) horizontal back moulding of carved dark wood with a thin gold line; (2) vertical side frame piece of the same wood with gold studs; (3) front face (thickness) of the platform: dark stone with a carved frieze of repeated chess pawns; (4) left end cap of the ribbon: a small golden chess rook; (5) right end cap: its exact mirror; (6) a tall brass floor candelabra with three lit candles, flames drawn as small simple teardrop shapes. VIEW: low three-quarter frontal, as a chessboard platform seen from the player's side. LINE: thick dark outline #1b1028 around every piece, flat shading with 3 tones per material, soft highlight on the upper-left edges. BACKGROUND: flat pure green #00ff00, nothing else. EXCLUDE: text, people, cast shadows on the background, cropped items.
```

**P6 — Props de salon (feuille 3×3, fond `#00ff00`)** : même bloc que P5 en remplaçant le SUBJECT par : « (1) grandfather clock; (2) bookshelf module filled with old books; (3) three small gilded portrait frames with a dark oil painting of an unidentified stern aristocrat; (4) high-backed velvet armchair in wine red; (5) low table with an inlaid chessboard and a few chess pieces; (6) hanging chandelier with four lit candles and a short chain; (7) small floor candle and table candle holder, lit; (8) tall arched stained-glass window frame, empty; (9) heavy curtain with a gold tassel ». Ajouter « no green anywhere on the items ».

**P7 — Pièces d'échecs décoratives (deux feuilles 3×2, fond `#00ff00`)** : « six chess pieces, king queen knight bishop rook pawn, as chunky stylised marble statues on small square plinths, sheet A all ivory marble (#e9dcc3, shadow #b9a98f), sheet B all night-violet marble (#4d3a6b, shadow #2a1a3d), gold crown details; thick dark outline #1b1028; low three-quarter frontal view. » (Les pièces ressemblent au roster d'unités Varimas : ne pas leur donner de visage, aucune ressemblance exigée.)

**P8 — Fond du salon, calque 0 (`--size 1536x1024`, `hibit`)**
```
[STYLE LOCK] ROLE: opaque background plate for a turn-based auto-battler, back wall and floor of a grand manor salon, painted flat and lineless (no outlines, no texture noise). COMPOSITION: wide scene; the important content lives in the central horizontal band. Upper 22 percent: the back wall with three tall arched stained-glass windows (violet, deep blue, a little wine red), cold blue moonlight and a large pale moon visible through the middle window; heavy wine-red velvet curtains at the far left and right edges; dark carved wood panelling below the windows; a frieze of small chequered squares. Lower 78 percent: a dark polished parquet floor in aged wood, with a large dark wine-and-violet rug with a gold border laid in the centre, left empty and quiet (a game board will stand there). Light: moon shafts from the upper left landing on the floor as soft pale blue patches; a few warm gold pools of candlelight near the corners. The centre of the floor (a rectangle covering the middle 55 percent of the width and the lower 60 percent of the height) is dark, low-contrast and EMPTY. EXCLUDE: furniture in the centre, any character, any board, text, strong highlights in the centre, green.
```

**P9 — Calque mi-plan (`salon-milieu`, `--size 1536x1024`, fond `#00ff00`, `pixel`)**
```
[STYLE LOCK] ROLE: transparent mid-ground layer for the same salon, drawn on pure green #00ff00. SUBJECT: only the LEFT 22 percent and the RIGHT 22 percent of the image hold objects (the middle 56 percent stays pure green): on each side, one stone column, a tall bookshelf, a grandfather clock on the left, a framed portrait on the right, a marble chess-piece statue on a plinth near the floor; thin silhouette shapes with a dark outline #1b1028, 3 tones of shading, light from the upper left. All objects end on a common floor line at about 70 percent of the image height. EXCLUDE: text, green on the objects, objects in the middle, characters.
```

**P10 — Calque avant-plan (`salon-avant`, mêmes réglages)** : « foreground vignette layer on pure green #00ff00: heavy wine-red curtain draped at the top-left corner, two brass chandelier arms with chains and lit candles hanging at the top edge, a corner of a dark wooden table with an inlaid chessboard at the bottom-right, a carved baluster at the bottom-left; all very dark (near #2a1a3d with #1b1028 outline), thick shapes hugging the image borders, the middle 60 percent of the image pure green. »

**P11 — Rayons de lune (`rayons-lune`, `--size 1536x1024`, fond noir, `hibit`)** : « three soft diagonal shafts of pale moonlight (#cfe4ff to #4d73b8) falling from the upper left to the lower right across a pure black background, each shaft crossed by the faint shadow of a window mullion, dust motes barely visible; no other element ». Convertir la luminance en alpha, plafonner à 35 %.

**P12 — Flamme animée (`generate2dsprite`, planche FX 4 frames de 8×12)** : « small candle flame, teardrop shape, orange #ff9a3c outer, yellow #ffd36b middle, cream #fff1b8 core, 4 frames of gentle flicker, bold dark outline, transparent background ».

### 4.3 Traitement et validation par lot

| Lot | Commandes principales | Validation |
|---|---|---|
| Tuiles | écraser verticalement la peinture (facteur 0,458, Pillow, Lanczos) puis `hibit_plate.py plate --input <tuile> --size 96x44 --palette palette-decor.hex --output-dir <nouveau>` | répétition 3×3 sans coutures visibles, `asset_report.py --expect-size 96x44 --max-colors 12` |
| Props (feuilles) | `extract_prop_pack.py --input <feuille> --rows R --cols C --labels ... --background-mode chroma_key --anchor-mode feet --output-dir <nouveau>` puis réduction pixel (`pixel_reduce.py` ou `pixel_look.py` de generate2dsprite, `--palette palette-decor.hex`, contour `#1b1028`) | aucun halo vert, couleurs ⊂ palette, contour fermé |
| Plateau | script d'assemblage (Pillow) : place les 16 dalles, ajoute le relief (liseré clair haut et gauche, face avant de 3 px), colle la frontière, les glyphes, le cadre, écrit `plateau-grille.json` | recouvrement par grille vérifié en image de contrôle (`compose_layered_preview.py`), coordonnées conformes au tableau 2.2 |
| Calque 0 | `hibit_plate.py plate --input <peinture> --size 864x360 --colors 28 --palette palette-decor.hex --focus 0.5,0.55 --output-dir <nouveau>` | `asset_report.py --expect-size 864x360 --max-colors 32` |
| Calques 1, 2, 5 | clé chroma verte, `--alpha-hygiene both`, réduction pixel à la palette | `asset_report.py --require-alpha`, voir plus bas |
| Parallaxe | `validate_parallax.py --spec parallax-plan.json --report qa.json` | couverture du canevas aux quatre coins de la dérive, un seul calque opaque |

Tous les contrôles se lisent sur **une capture réelle** (plateau + 8 unités + interface) à 1280×720 et 1920×1080, jamais sur le fichier seul. Statut maximal annoncé pour un décor sans test sur appareil : « à revoir visuellement ».

### 4.4 Critères d'acceptation visuelle

1. Les 16 cases se distinguent à 1 mètre de l'écran, y compris en niveaux de gris.
2. Un squelette (ivoire) reste lisible sur une dalle de chaque camp.
3. Avant et arrière se reconnaissent sans lire de texte ; le camp se lit sans la couleur (matière, frontière).
4. Le centre du plateau est la zone la plus calme de l'écran ; les points les plus lumineux sont les flammes, la lune et les unités.
5. Un seul pixel logique partout (aucun « mixel »), toutes les couleurs dans `palette-decor.hex` (± quantification).
6. Aucun texte lisible, aucune ressemblance avec un décor de jeu existant.

Retours à Woody : montrer d'abord **une seule capture de montage** (calque 0 + plateau + 8 unités) avant de produire les props.

---

## 5. Contraintes d'intégration UI Toolkit

L'interface actuelle (#030) est en UI Toolkit avec une référence de 1280×720 ; les unités sont des éléments d'interface à l'intérieur des cases. Cela impose deux étapes.

### 5.1 Étape immédiate, sans changer l'architecture

Ordre de superposition, du fond vers l'avant, dans un conteneur plein écran (`position: absolute; width/height 100%`) :

1. Couleur de fond `#1b1028` (marges si ratio imprévu).
2. `fond-salon` (calque 0), `-unity-background-scale-mode: scale-and-crop`, filtre Point, ancré au centre.
3. `salon-milieu`, 4. `rayons-lune` : mêmes réglages, déplacés par `translate` en pas de **pixel logique entier**.
5. **Plateau** : un seul élément `plateau-manoir` positionné en absolu, taille exacte 416×216 logiques (832×432 à la référence 1280×720), à (32, 128) en référence 720p. **Il ne bouge pas avec la parallaxe.**
6. **Grille de cases** : 16 éléments transparents de 96×44 logiques (192×88 en référence 720p) aux coordonnées de `plateau-grille.json`. Ils portent les clics, les états de superposition et les unités.
7. **Unités** : enfants des cases avec `overflow: visible`, pieds ancrés au tiers bas (le moteur actuel mesure le premier alpha ≥ 32 depuis le bas, conserver). L'ordre dans l'arbre doit aller de R0 à R3 pour que l'arrière soit dessiné d'abord ; retirer le rognage actuel des cases.
8. Barres de PV, mana, bouclier, icônes d'état : **petits éléments au-dessus de la tête** (24×3 px logiques), plus d'encarts noirs sur le côté.
9. `salon-avant` (calque 4), `lueurs` : pour qu'ils ne cachent pas les clics, `picking-mode: ignore`.
10. Panneaux, boutons, frise, journal.

**UI Toolkit n'a pas de mode de fusion additif.** Les lueurs et rayons sont donc livrés en RGBA semi-transparent (alpha plafonné) et non en additif. Les lumières dynamiques (flammes qui éclairent) ne seront possibles qu'à l'étape B.

### 5.2 Échelle

- `PanelSettings` : référence 1280×720, `Scale With Screen Size`, correspondance sur la hauteur. À 1920×1080, le facteur d'interface est 1,5 : 1 pixel logique = 3 pixels écran (entier), à 2560×1440 : 4. **Tous les PNG de décor en filtre Point, sans mipmaps, sans compression**, et des dimensions logiques multiples du pixel.
- Autres hauteurs (768, 900, 1200 : échelle logique non entière) : afficher le décor et le plateau à l'échelle entière inférieure et combler le reste avec le calque 0 étendu et le cadre sombre (jamais d'étirement fractionnaire). Le `technical-artist` implémente la règle (conteneur de décor dimensionné en multiples de 640×360).
- Zone sûre (téléphones avec encoche) : l'interface interactive reste dans les 640×360 centraux ; les 112 px de chaque côté ne portent que du décor.

### 5.3 Où va l'interface

Coordonnées en pixels logiques 640×360 (×2 à 1280×720, ×3 à 1920×1080).

| Zone | Rectangle | Préparation | Combat |
|---|---|---|---|
| Bandeau haut | x 0–640, y 0–22 | titre, round, Voile, lueurs, graine | idem, plus fin et semi-transparent : on doit voir les vitraux |
| **Plateau** | x 16–432, y 64–280 | **fixe** | **fixe** |
| Colonne droite | x 440–632, y 28–276 | achat/banc, synergies, vente, bouton Prêt | frise d'ordre de tour (verticale), journal court |
| Bande basse | x 8–632, y 284–356 | boutique (4 cartes) + Relancer/Agrandir | vitesse ×1/×2/×4 et Passer, journal d'une ligne |
| Étiquettes de rang | à gauche du cadre, x 0–16 | « Avant/Arrière » en petit, ou retirées (les glyphes les remplacent) | retirées |

Règles :
- **Cibles tactiles d'au moins 44 px écran** (`ART.md`) : sur téléphone, la bande basse et la colonne droite défilent comme prévu aujourd'hui.
- Le plateau est le plus grand objet de l'écran et reste **identique** entre les deux phases : le joueur retrouve ses repères et les transitions n'ont qu'à changer la lumière.
- L'interface ne recouvre jamais les rangs ennemis R0 et R1 en combat (la zone x 32–416, y 22–116).
- La zone de vente est un bord de la colonne droite, pas une case.
- Les panneaux passent en bois et or avec un coin orné de 8 px et un fond semi-transparent (alpha 85 %), le décor devant rester visible entre les panneaux (lot 4, optionnel).

### 5.4 Étape B (recommandée ensuite) : décor en monde 2D

Passer le décor, le plateau et les unités en objets 2D de scène (URP 2D, Pixel Perfect Camera 640×360, rendu vers une texture mise à l'échelle entière) et garder UI Toolkit uniquement pour l'interface. Gains : parallaxe en pas entiers sans effort, tri par Y des unités, `Light2D` pour les bougies et la lune (lumière dynamique, ombres), mode additif pour les rayons, meilleure performance mobile. À décider avec le `technical-artist` après validation visuelle de l'étape A.

---

## 6. Livrables et suites

- Ce brief ; le choix de Woody (option A, B ou C) à noter dans `docs/DECISIONS.md`.
- Suites à créer dans `TASKS.md` :
  1. `art-director` : verrouiller `palette-decor.hex`, mettre à jour `docs/ART.md` (grille 640×360, contour, pixel ×2) ;
  2. `art-director` / exécutant Forge : lots 1 à 3 (images de test d'abord) ;
  3. Codex ou `technical-artist` : script d'assemblage du plateau et `plateau-grille.json`, contrôle de palette ;
  4. `ui-developer` : superposition de 5.1, retrait du rognage, barres de vie au-dessus de la tête ;
  5. `technical-artist` : profils de lumière préparation / combat, dérive de parallaxe, règle d'échelle non entière, étude de l'étape B.
- Droits : tout fichier généré est consigné avec sa route, son modèle et son coût dans le manifeste d'actifs (déclaration IA pour Steam).
