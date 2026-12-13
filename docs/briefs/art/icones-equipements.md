# Brief art : icônes d'équipements (phase 1)

Auteur : `art-director`. Créé le 2026-12-12. Statut : **proposition, prête à produire** après relecture de Woody (section 6).
Sources : `docs/design/equipements.md` (§3 liste des objets, §4 interface), `docs/DECISIONS.md` (entrée « Équipements » du 2026-12-12 : 2 emplacements typés Arme et Parure, reliques fusionnées avec les objets, phase 1 = objets complets), `docs/briefs/art/plateau-manoir.md` (grille et palette du décor), `.forge/review-075.png` et `docs/sources/art/forge-essai/planche-roster-pixel.png` (style de référence des unités), skills `generate2dsprite` et `create-game-assets`.

Lot : **14 icônes d'objets** (10 objets complets §3.1 + 4 reliques §3.2), **2 icônes d'emplacement** (Arme, Parure), **3 cadres de rareté**. Hors lot : les 4 Fragments et le Cachet de suie (phases 2 et 3), la Broche du Faucon doré (objet de départ d'Aurun, à briefer séparément).

Note : `docs/ART.md` n'a pas encore son « Guide de style retenu » rempli ; ce brief reprend les règles de `plateau-manoir.md` (contour `#1b1028`, lumière haut gauche, pixel unique pour tout le jeu). Les sections 1.1 à 1.4 sont à recopier dans ce guide à la validation.

---

## 1. Spécification

### 1.1 Style

Pixel art **hi-bit** dans la famille des sprites du roster : formes **trapues et exagérées** (chibi : l'élément qui dit l'objet est agrandi), gros contour sombre, aplats avec **3 tons par matière** et un seul point d'éclat, couleurs saturées avec **une couleur dominante par objet**, ambiance **gothique du Manoir des Haukke** (bougies, cendre, vitraux, métal froid, un peu de fantaisie). Pas de dégradé, pas de dithering, pas d'anti-crénelage, pas d'ombre portée, pas de halo.

### 1.2 Tailles (une seule grille de pixel pour tout le jeu)

Les tailles ci-dessous sont en **pixels de l'interface de référence 1280×720** (UI Toolkit). Les sprites d'unités font 64 px d'art affichés **×2** : le pixel du jeu vaut donc 2 px d'interface. Les icônes respectent ce pixel (pas de « mixels »), à l'échelle **entière** seulement.

| Usage | Fichier final | Affichage | Taille à l'écran | Remarque |
|---|---|---|---|---|
| **Malle**, info-bulle, fiche d'unité, écran de butin | icône **28×28** dans un cadre **32×32** | **×2** | **64 px** (icône 56) | Même densité de pixel que les unités |
| **Pastille** sur le plateau, le banc et la frise | icône **16×16** dans un cadre **20×20** | **×1** | **20 px** (icône 16) | Dans la fourchette 16 à 20 px ; densité plus fine, comme les icônes d'interface de 10×10 existantes |

- **Taille de production (source)** : une planche **carrée 1:1** (le moteur d'image renvoie environ 1254×1254), 4×4 cases de **≈ 313 px**. Après `process`, chaque case est normalisée à **256×256**, l'icône en occupe 86 %. Chaque pixel d'art final vaut donc environ **9 px source** (28) ou **15 px source** (16).
- **Une seule source, deux finitions** : les deux tailles sortent de la **même image source** par deux passes de finition (pas de réduction 28 vers 16, qui donnerait des pixels flous). Chaque icône doit donc être conçue pour tenir à **16 px**.
- Aucun texte, chiffre ou lettre dans les icônes. Les barres, compteurs et le mot « Relique » restent de l'interface.
- Si Woody veut d'autres tailles à l'écran : tout se multiplie par un entier ; les fichiers ne changent pas.

### 1.3 Contour, fond, silhouette

| Règle | Valeur |
|---|---|
| Contour | **`#1b1028`**, 1 px d'art, extérieur, **identique aux sprites d'unités** (aucun autre noir) ; contours intérieurs seulement pour séparer deux matières voisines de valeur proche |
| Fond | **Transparent** (alpha binaire 0 ou 255, aucun pixel semi-transparent, RVB à zéro sous l'alpha 0). Le fond de la planche brute est un magenta uni, jamais livré |
| Marge | Au moins **1 px transparent** autour du contour dans l'icône (cadre exclu) ; le motif ne touche jamais le bord du fichier |
| Lumière | Haut gauche, froide (lune) ; un seul pixel d'éclat par matière brillante ; flammes et braises sont leur propre source |
| Silhouette | Chaque objet se reconnaît **en noir uni à 16 px** et **en niveaux de gris**. Deux objets voisins ne partagent ni la forme ni la couleur dominante (tableau §2.3) |
| Couleur | **Une couleur dominante** (60 % des pixels visibles) + **un motif distinctif** (accent de 1 à 2 couleurs). La couleur ne porte jamais seule l'identité (daltonisme) : la forme prime |

### 1.4 Palette

- **Palette partagée « items »** : **48 couleurs au plus**, dont le contour `#1b1028`, **7 couleurs au plus par icône** (contour compris). Fichier verrouillé après la première planche validée : `docs/sources/art/items/palette-items.hex`.
- Les familles ci-dessous sont **indicatives** (3 tons : ombre, base, lumière). Elles sont tirées du décor (`plateau-manoir.md`) et resserrées autour de la couleur dominante de chaque objet ; la palette définitive est apprise sur la planche (`palette_tool.py build`, contour réservé) puis verrouillée.

| Famille | Ombre / base / lumière | Objets |
|---|---|---|
| Brun cuir | `#4a2d2a` / `#7d5440` / `#c08a5a` | Fer de veneur |
| Ivoire | `#8a7d78` / `#e9dcc3` / `#fff6e0` | Lame de chandelle |
| Argent | `#6b6a86` / `#b9bdd6` / `#f0f3ff` | Éperon d'argent |
| Vert-de-gris | `#1f5a5a` / `#2f9a8a` / `#8fe0c8` | Encensoir des veilles |
| Sable | `#8a5a1e` / `#e6b84a` / `#ffe08a` | Sablier du Veilleur |
| Acier bleu-gris | `#3a4a6b` / `#6f86a8` / `#c5d6ea` | Cotte de chapelle |
| Rouge vin | `#4a1f3a` / `#8c3a5c` / `#d9627f` | Targe hérissée |
| Cendre | `#4d4650` / `#8a8490` / `#c9c3cc` | Reliquaire de cendre |
| Lilas | `#62508a` / `#b388eb` / `#e5d4ff` | Mantille de veillée |
| Bleu nuit | `#14204a` / `#2f4a8a` / `#8fb4e8` | Cadran de minuit |
| Jade | `#1f5a3a` / `#3aa56a` / `#9be8b0` | *Razolnilas* |
| Violet profond | `#2a1a3d` / `#4d3a6b` / `#8a6ad0` | Pion du duc |
| Ambre | `#8a3a14` / `#e0701e` / `#ffb04a` | Sceau de contrôle |
| Abysse | `#0f1a3a` / `#2a78a8` / `#5fe0e8` | Orbe abyssale |
| Accents partagés | flamme `#ff9a3c` `#ffd36b` `#fff1b8` ; or `#7a5a2a` `#b88a2e` `#e6b84a` ; éclat `#fff1b8` ; rouge `#c2451e` | tous |

Attention au **fond magenta** : lilas, rouge vin et violet restent **bleutés** (lilas vers le bleu, vin sombre et peu saturé), jamais rose vif ; sinon la découpe mange l'icône. En cas de doute, produire la planche concernée sur fond vert (`--key green`).

### 1.5 Cadres de rareté (3) et emplacements (2)

Les cadres sont des **gabarits géométriques exacts** : on les fabrique par script (précédent : `docs/sources/art/make-ui.ps1`), pas par image générée. Chaque cadre porte un fond opaque `#2a1a3d` (l'icône se pose dessus) et un anneau de **2 px** qui ne recouvre jamais la zone de l'icône.

| Rareté | Couleurs de l'anneau (ombre / base / lumière) | **Forme** (lisible sans couleur) | Usage |
|---|---|---|---|
| **Commun** | `#7d7a8c` / `#b8b8b8` / `#e6e6ee` | Anneau simple, coins carrés | Objets communs (et Fragments en phase 2) |
| **Rare** | `#2f6fa8` / `#4ea8de` / `#bfe6ff` | Coins **coupés** (octogone) + une encoche au milieu de chaque côté | Objets standard |
| **Relique** | `#b88a2e` / `#ffc43d` / `#fff1b8` | Coins coupés + **4 pointes dorées** aux coins et un **losange** en haut | Reliques (une par run) |

Couleurs de rareté : `docs/ART.md` §0 (gris, bleu, or). Le violet « épique » n'est pas utilisé en phase 1.

Fichiers : 3 cadres × 2 tailles (32 et 20) = 6 PNG.

**Icônes d'emplacement** (glyphes neutres, 3 tons crème-gris `#8a7d78` / `#b9a98f` / `#e9dcc3`, teintés ou affaiblis par l'interface, la forme faisant foi) :

| Emplacement | Ce que montre le glyphe | Silhouette |
|---|---|---|
| **Arme** | Une épée droite, pointe en haut, garde large | Longue et verticale, croix |
| **Parure** | Un pendentif : médaillon rond suspendu à une courte chaîne | Disque avec boucle |

L'état « vide » (pointillé) et la surbrillance de glisser-déposer sont faits par l'interface (`ui-developer`), pas par de nouveaux fichiers.

---

## 2. Les 16 icônes, une par une

Les numéros du §2 sont ceux des objets du design ; dans les prompts du §3, les cases se numérotent dans l'ordre de lecture de la planche (1 à 16, glyphes compris). Noms de fichiers provisoires : les identifiants définitifs viennent de `ItemData` (E-D1) et des noms de la narration (E-N1). Format : `<id>-28.png` et `<id>-16.png`.

### 2.1 Arme (7) et glyphe d'emplacement

| # | Objet | Ce que l'icône montre | Couleur dominante | Motif qui la distingue | Silhouette |
|---|---|---|---|---|---|
| 1 | **Fer de veneur** (`fer-de-veneur`) | Un fer de lance de chasse : large lame en feuille, pointe en haut, petite traverse, tronçon de hampe | **Brun** cuir et bois, lame acier terne | **Cordon rouge** enroulé sous la lame et une **ébréchure** sur le tranchant | Pointe verticale |
| 2 | **Lame de chandelle** (`lame-de-chandelle`) | Une dague dont la lame est une **bougie de cire** | **Ivoire** | **Flamme orange** à la pointe | Diagonale courte (garde en bas à gauche) |
| 3 | **Éperon d'argent** (`eperon-d-argent`) | Un éperon de profil : arceau en U et grande **molette à six branches** | **Argent** blanc-bleuté | **Étoile** de la molette | Roue étoilée |
| 4 | **Encensoir des veilles** (`encensoir-des-veilles`) | Un encensoir suspendu : chaîne, coupe ajourée en arcs gothiques, couvercle à petite croix | **Vert-de-gris** turquoise | **Volute de fumée** pâle et **braise orange** visible par les ajours | Pendu (chaîne en haut) |
| 5 | **Sablier du Veilleur** (`sablier-du-veilleur`) | Un sablier : plateaux de bois sombre, verre clair | **Jaune sable** et bois brun | Un **œil ouvert** gravé sur le plateau du haut et un filet de sable qui tombe | Sablier (X vertical symétrique) |
| 6 | ***Razolnilas*** (`razolnilas`) | La lance de Thierry en travers de la case, de coin à coin | **Jade** | **Pointe de jade lumineuse**, ruban rouge sous la lame, runes dorées | Diagonale longue |
| 7 | **Pion du duc** (`pion-du-duc`) | Un pion de jeu d'échecs | **Violet profond** (le plus sombre du lot) | **Couronne d'or** autour de la tête, socle doré, deux yeux rouges minuscules | Pion |
| (glyphe) | **Emplacement Arme** | Épée droite, pointe en haut | Crème-gris neutre | Garde large | Croix verticale |

### 2.2 Parure (7) et glyphe d'emplacement

| # | Objet | Ce que l'icône montre | Couleur dominante | Motif qui la distingue | Silhouette |
|---|---|---|---|---|---|
| 8 | **Cotte de chapelle** (`cotte-de-chapelle`) | Une cotte de mailles courte vue de face, manches courtes, ceinture de cuir | **Acier bleu-gris** | **Arc gothique doré** (fenêtre de chapelle) sur la poitrine, mailles en damier de 2 tons | Tunique en T |
| 9 | **Targe hérissée** (`targe-herissee`) | Un petit bouclier rond hérissé de piques | **Rouge vin** | **Six piques** d'acier autour du bord et une pique centrale | Disque hérissé |
| 10 | **Reliquaire de cendre** (`reliquaire-de-cendre`) | Un coffret de reliques à toit en pignon gothique, fenêtre en arc, ferrures d'angle | **Gris cendre** | **Braise orange** unique derrière la vitre grise | Coffret à pignon |
| 11 | **Mantille de veillée** (`mantille-de-veillee`) | Un châle de dentelle drapé en triangle, pointe en bas | **Lilas** (le plus clair du lot) | **Dentelle ivoire** festonnée, franges, fermoir en étoile d'argent | Triangle pointe en bas |
| 12 | **Cadran de minuit** (`cadran-de-minuit`) | Une montre-cadran à gousset : lunette d'or épaisse, couronne et anneau en haut | **Bleu nuit** | **Croissant de lune** pâle au centre, **deux aiguilles d'or** droites sur douze | Disque + anneau |
| 13 | **Sceau de contrôle** (`sceau-de-controle`) | Un médaillon de cire à bord festonné | **Ambre** orange vif | **Tour d'échecs** estampée au centre, deux rubans rouge sombre qui pendent | Disque + deux rubans |
| 14 | **Orbe abyssale** (`orbe-abyssale`) | Une sphère de cristal sombre posée sur trois petites griffes | **Abysse** bleu profond | **Volutes cyan** à l'intérieur et un grand reflet courbe en haut à gauche | Sphère sur griffes |
| (glyphe) | **Emplacement Parure** | Pendentif rond sur chaîne | Crème-gris neutre | Boucle de chaîne | Disque avec boucle |

### 2.3 Paires à risque de confusion à 16 px (à vérifier en priorité)

| Paire | Ce qui les sépare |
|---|---|
| Fer de veneur, Lame de chandelle, *Razolnilas* (trois lames) | Verticale courte / diagonale courte / diagonale longue ; brun / ivoire / jade |
| Cadran de minuit, Orbe abyssale, Sceau de contrôle (trois disques) | Anneau d'or et aiguilles / sphère sur griffes sans repère / bord festonné et rubans ; bleu nuit / bleu abysse et cyan / ambre |
| Éperon d'argent, Targe hérissée (deux étoiles de piques) | Roue ouverte à six branches / disque plein hérissé ; argent / vin |
| Pion du duc, Mantille de veillée (deux sombres-clairs) | Le plus sombre (violet) et vertical / le plus clair (lilas) et triangulaire |

Si une paire échoue au test de silhouette, on **simplifie l'objet le moins important** de la paire (jamais la couleur seule).

---

## 3. Prompts prêts à l'emploi (route d'image de `generate2dsprite`)

Règles de rédaction appliquées : en anglais ; **aucun nom de franchise, de jeu ou d'artiste** ; aucun nom propre du projet (les objets sont décrits, pas nommés) ; aucune liste hexadécimale (les couleurs sont dites en mots, la palette sera apprise sur l'image, `prompt-rules.md` §47) ; pas de taille en pixels ni de grille de pixels demandée au modèle ; aspect carré ; marge de 15 % par case.

### 3.1 Prompt A : la planche complète (16 cases, 1 génération)

Lignes de la planche : 1 = armes (1 à 4), 2 = armes (5 à 7) + glyphe Arme, 3 = parures (8 à 11), 4 = parures (12 à 14) + glyphe Parure. Joindre en `--reference` la planche du roster (`docs/sources/art/forge-essai/planche-roster-pixel.png`, style seulement) si la route l'accepte.

```
A game item icon sheet on a perfectly flat, solid, pure magenta background, with no gradient, no floor and no shadow on the background. The sheet is a 4 by 4 grid of 16 equal square cells (4 columns, 4 rows), read left to right, top row first. Each cell contains exactly ONE icon, centred, drawn at the same scale as all the others, filling about 70 percent of the cell, with at least 15 percent empty magenta margin on every side. Nothing touches or crosses a cell edge. No grid lines, no borders, no frames, no card backgrounds, no labels, no text, no numbers, no letters, no watermark.

Style: chunky, chubby, slightly exaggerated item icons for a dark gothic manor fantasy auto-battler, chibi proportions (the part that defines the object is oversized and simplified), a bold clean dark violet-black outline, flat cel shading with exactly three tones per material plus one tiny bright highlight pixel-like dot, saturated colours with one clearly dominant colour per icon, soft cold moonlight from the top left. No gradients, no blur, no noise, no dithering, no drop shadow, no glow halo, no perspective, front or side view only. Every icon must have a bold readable silhouette that still reads when shrunk to 16 pixels. Do not use pure magenta or hot pink anywhere inside the icons: purples lean blue-violet and reds lean dark wine.

Cell contents, in reading order:
1. A hunting spear head: a broad leaf-shaped dull-iron blade pointing straight up, a small crossbar below it, a short brown wooden shaft stub with a red cord wrapped around it, and one small chip notched out of the blade edge. Dominant colour: warm brown.
2. A short dagger tilted 45 degrees (hilt at bottom left, tip at top right) whose blade is an ivory-white wax candle, with a small orange flame burning at the tip; small dark crossguard and round pommel. Dominant colour: ivory.
3. A silver riding spur seen from the side: a curved U-shaped heel band opening to the left, a small buckle, and a big six-pointed star-shaped rowel wheel at the back. Dominant colour: silver-white with cool blue-grey shade.
4. A hanging incense censer: a short chain from a top ring down to a round bowl with pointed gothic arch cut-outs and a lid topped with a tiny cross; a thin curl of pale smoke rises from it and a warm orange ember glows through the openings. Dominant colour: verdigris turquoise bronze.
5. An hourglass with dark brown wooden top and bottom plates, clear pale glass bulbs, bright yellow sand and a thin stream of falling sand; a small open eye is engraved on the top plate. Dominant colour: golden yellow sand with brown wood.
6. A long thin spear lying diagonally from the bottom left corner to the top right corner of its cell, with a leaf-shaped glowing jade-green blade, a short red ribbon tied just under the blade, and tiny golden rune marks along the shaft. Dominant colour: jade green.
7. A pawn game piece (like a chess pawn), very dark violet, wearing a small golden crown ring around its head, with a gold band at its base and two tiny glowing red eyes. Dominant colour: very dark violet, the darkest icon of the sheet.
8. A plain pictogram of an upright straight sword, tip pointing up, wide crossguard, cream-grey colour, no detail, no gem.
9. A short chainmail tunic seen from the front, T-shaped with short sleeves, a leather belt, mail drawn as a simple two-tone checker pattern, and a small pointed gothic arch window emblem in gold on the chest. Dominant colour: blue-grey steel.
10. A small round buckler shield in dark wine red with six steel spikes sticking out radially around its rim and one larger steel spike in the centre, so the silhouette bristles. Dominant colour: dark wine red.
11. A small ornate reliquary casket: a rectangular box with a pointed gothic gable roof, metal corner straps, a tiny ring on top, and a small arched glass window showing grey ash and one single glowing orange ember. Dominant colour: ash grey.
12. A draped lace shawl (a mantilla) seen from the front, hanging down to a point like an inverted triangle, light blue-violet lilac fabric, an ivory scalloped lace trim and small fringe, closed at the top with a small silver star-shaped clasp. Dominant colour: light lilac, the lightest icon of the sheet.
13. A round pocket-watch style dial: a thick gold ring bezel with a small crown and a loop on top, a deep midnight-blue face with a pale crescent moon in the centre, small gold tick marks, and two gold hands both pointing straight up. Dominant colour: midnight blue with gold.
14. A round wax seal medallion in bright amber orange with a scalloped edge and a tiny castle-tower (rook) stamped in the centre; two short dark red-brown ribbon tails hang below it. Dominant colour: amber orange.
15. A dark abyssal crystal sphere resting on three small black claw feet, deep blue with swirling cyan wisps inside and one large curved bright highlight at the top left. Dominant colour: deep abyss blue with cyan.
16. A plain pictogram of a round pendant medallion hanging from a short chain loop, cream-grey colour, no detail, no gem.
```

### 3.2 Prompt B : correction d'une seule case (édition, jamais un nouveau tirage)

À utiliser avec `master_still.py edit` ou l'outil d'édition d'image, en joignant la planche retenue. Remplacer `<N>` par le numéro de case et `<CHANGE>` par **un seul** changement (exemple : « make the blade shorter and the red cord thicker »).

```
Edit this icon sheet. Change ONLY cell <N> (row <R>, column <C>, counting from the top left): <CHANGE>. Keep the other 15 cells exactly as they are, pixel for pixel, with the same magenta background, the same grid, the same scale and margins, the same bold dark outline and the same three-tone flat shading. Keep the icon centred in its cell with at least 15 percent margin. No text, no labels, no new elements outside this cell.
```

### 3.3 Prompt C : prudent, si la planche A mélange les cases

Même texte que A, mais **8 cases par planche** (2 lignes), 2 planches au format 2:1 : planche 1 = cases 1 à 8 des prompts (7 armes + glyphe Arme), planche 2 = cases 9 à 16 (7 parures + glyphe Parure). Remplacer « 4 by 4 grid of 16 equal square cells (4 columns, 4 rows) » par « 4 by 2 grid of 8 equal square cells (4 columns, 2 rows) », garder la liste des 8 cases concernées (renumérotées de 1 à 8), et joindre la **planche 1 validée** en référence de style pour la planche 2.

---

## 4. Pipeline

Tout se lance depuis la racine du projet avec `py -3.13` (le `python` du Store est un faux exécutable sur cette machine). `<skill>` = `.claude/skills/generate2dsprite/scripts`. Les sorties vont dans `.forge/items/` (ignoré par git) ; **ce qui est validé** est copié dans `docs/sources/art/items/` (planche brute, prompts, palette, provenance).

| Étape | Qui | Action | Sortie |
|---|---|---|---|
| 0. Route | Claude Code | `forge_doctor.py` (une fois par session) ; confirmer la route d'image réelle (API ou Codex local). Ne jamais déclarer une génération qui n'a pas eu lieu. Si `no-route`, prévenir Woody (le repli `codeart2d` n'est utilisé que sur sa demande) | `doctor.json` |
| 1. Planche | Claude Code ou Woody (ChatGPT) | Prompt A dans `route_media.py image --prompt-file ... --size 1024x1024 --out-dir .forge/items/raw-1`, **3 prises** ; choisir en regardant. Corrections de case par le prompt B uniquement | `raw-1/*.png`, prompt, route, modèle, coût |
| 2. Contrôle brut | art-director | `sheet_qc.py spill --input <planche> --rows 4 --cols 4` : aucune icône ne franchit une case ; sinon prompt B ou slicing par appartenance | `sheet-qc.json` |
| 3. Découpe | Claude Code | `<skill>/generate2dsprite.py process --input <planche> --target asset --mode sheet --rows 4 --cols 4 --grid-rounding nearest --background-mode chroma_key --key magenta --despill-radius 1 --scale-strategy fit --fit-scale 0.86 --cell-size 256 --component-mode all --strict-qc --output-dir .forge/items/cells` (la case 1254/4 n'est pas entière : d'où `nearest`). Ajouter `--resampler nearest --logical-pixel M --pixel-scale 1` **seulement** si `pixel_reduce.py` prouve que la planche est déjà sur une grille entière (jamais supposé) | 16 cases RGBA 256×256 |
| 4. Finition pixel | Claude Code | `video2dsprite/scripts/finish_frames.py pixel --frames .forge/items/cells --outline dark --colors 40 --downscale crisp` en **deux passes** : **28** (`--target-height 24 --canvas 28x28`) puis **16** (`--target-height 14 --canvas 16x16`). Premier passage : palette apprise ; on la révise, on la fige avec `palette_tool.py build ... --reserve "#1b1028" --balance --name items`, puis on **relance les deux passes avec `--palette`**. Vérifier que l'échelle commune (calculée sur la 1re case) ne rogne aucune icône ; sinon finir icône par icône | 14 icônes × 2 tailles, 2 glyphes × 2 tailles, alpha binaire, sur palette exacte |
| 5. Cadres | Codex ou `technical-artist` | Script `docs/sources/art/items/make-cadres.ps1` (même principe que `make-ui.ps1`) : 3 cadres × tailles 32 et 20, couleurs du §1.5 | 6 PNG |
| 6. Contrôle | art-director | Planche de contrôle (script d'assemblage de Codex) : toutes les icônes **×8**, **1:1** et **à l'échelle d'affichage** (×2 et ×1) sur le fond `#2a1a3d`, dans chaque cadre. Grille de validation §5 ; liste de corrections **précises** (numéro de case, un seul changement) | `review-items.png`, verdict |
| 7. Palette et sources | Claude Code | Verrouiller `palette-items.hex`, archiver la planche brute, les prompts, la route, le modèle et l'estimation de coût (mention d'IA pour Steam) | `docs/sources/art/items/` |
| 8. Unity | `technical-artist` | Copier dans `Assets/_Project/Art/Items/` (voir ci-dessous), vérifier les imports, ajouter un test « toute icône d'`ItemData` existe en 28 et en 16 » | Assets importés |

### Dossier Unity et import

- Dossier : `Assets/_Project/Art/Items/`, avec `Icons/` (`<id>-28.png`, `<id>-16.png`), `Frames/` (`cadre-commun-32.png`, `cadre-rare-32.png`, `cadre-relique-32.png`, puis `-20`) et `Slots/` (`emplacement-arme-28.png`, `-16`, `emplacement-parure-28.png`, `-16`).
- **À trancher avec le `technical-artist` et le `ui-developer`** : l'interface charge ses images par `Resources.Load` (précédent `Assets/_Project/Art/UI/Resources/Manor/`). Si c'est le cas, placer le contenu sous `Assets/_Project/Art/Items/Resources/Items/`. Le brief ne change pas ; seul le chemin.
- Réglages d'import, **pour chaque PNG** : Texture Type **Sprite (2D and UI)**, Sprite Mode **Single**, Mesh Type **Full Rect**, Pixels Per Unit **32** (comme les unités), **Filter Mode Point (no filter)**, **Compression None**, **Generate Mip Maps désactivé**, sRGB activé, Alpha Is Transparency activé, Wrap Mode Clamp, Read/Write désactivé, Max Size au moins 256. Même méthode que les importeurs de `PrototypeSpriteGenerator` (dimensions conservées, filtre Point, ni compression ni mipmaps).
- Affichage : **toujours en échelle entière** (×2 pour la Malle, ×1 pour la pastille) ; une zone sûre plus petite change le zoom de l'interface par pas entiers, jamais les fichiers.

---

## 5. Grille de validation (art-director)

| # | Contrôle | Seuil |
|---|---|---|
| 1 | Taille, nom, dossier | 28×28 et 16×16 exactement ; nom du §2 |
| 2 | Alpha | Binaire ; aucun pixel semi-transparent ; fond réellement transparent (pas de damier peint) |
| 3 | Palette | Tous les pixels dans `palette-items.hex` ; au plus 7 couleurs par icône ; aucun magenta ni rose vif résiduel |
| 4 | Contour | `#1b1028`, 1 px, continu sur l'extérieur ; marge transparente d'au moins 1 px |
| 5 | Silhouette | Test **noir uni à 16 px** sur `#2a1a3d` : les 16 icônes sont reconnues sans couleur ; les paires du §2.3 se distinguent |
| 6 | Niveaux de gris | Contraste suffisant contre le fond du cadre ; le Pion (le plus sombre) et la Mantille (la plus claire) restent lisibles |
| 7 | Couleur dominante et motif | Conformes aux tableaux §2 (60 % de la famille indiquée, motif présent) |
| 8 | Cohérence de planche | Même contour, même épaisseur de trait, même nombre de tons (3 + éclat), lumière haut gauche, mêmes proportions trapues, même échelle |
| 9 | Pixels nets | Aucun pixel orphelin, aucun escalier irrégulier, pas de mixels, pas de dithering |
| 10 | Rendu en contexte | Capture de la pastille ×1 dans une case du plateau (64 px d'unité) et de la Malle ×2 ; lisible sur fond de dalle clair et sombre |
| 11 | Rareté | Les trois cadres se distinguent **par la forme** en niveaux de gris |
| 12 | Droits | Aucune forme, aucun nom ni aucune palette d'un jeu existant ; provenance et route consignées |

Toute correction est donnée sous la forme : numéro de case, un seul changement, prompt B.

---

## 6. Points à confirmer par Woody

1. **Tailles** : icône 28×28 (Malle, ×2 = 64 px) et 16×16 (pastille, ×1, cadre 20 px), en pixels de l'interface 1280×720. D'accord, ou préfères-tu un autre compromis (par exemple pastille ×2 avec un cadre de 40 px) ?
2. **Raretés des 10 objets complets** : le cadre est une donnée, pas une icône, donc cela ne bloque pas la production. Le design propose gris = commun (Fragments, objets simples), bleu = objet standard, or = relique. Quels objets sont communs ou rares revient au `balance-designer` (E-B1).
3. **Noms** : les noms sont ceux du design, provisoires jusqu'à E-N1. Les fichiers seront renommés avec les identifiants de `ItemData`.
4. **Risque connu** : à 16 px, le modèle d'image fournit une base, pas une icône finie. Prévoir une **retouche à la main** (Aseprite) pour les 2 ou 3 icônes qui échouent au test de silhouette, ou, avec ton accord, le repli en icônes dessinées par code (`codeart2d`, déclaré comme tel).
