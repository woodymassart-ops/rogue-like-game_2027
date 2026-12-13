# Brief art : la scène du plateau (le Salon des Haukke, vue de côté)

Auteur : `art-director`. Créé le 2026-12-13. Statut : **proposition, en attente de la validation de Woody** (à noter dans `docs/DECISIONS.md` après son choix).
Remplace les dalles bleues et rouges de `plateau-vue-cote.md` (la grille, les dalles, l'estrade). Ce qui reste de ce brief : camps face à face, 2 rangs × 5 par camp, échelle ×2 entière, sprites jamais redessinés.
Sources : `docs/sources/art/scene-salon/` (prompts, deux prises, scripts, couches, données `scene.json`). Maquette : `maquette-scene.png` (avec l'interface actuelle), `maquette-scene-sans-interface.png`, `positions-debug.png`, `runes.png`.

## 1. La direction

Woody : le plateau est laid, on veut une vraie scène peinte avec de la profondeur. On retient le principe de la scène de fond qui porte l'ambiance (sans copier aucun jeu) : **les personnages se tiennent dans une pièce, pas sur une grille flottante**.

- **Lieu** : le grand salon du Manoir des Haukke, la nuit. Mur de damas lie-de-vin et lambris de bois sombre, vitraux hauts en violet, bleu et vin, grosse lune, deux portraits dorés, deux appliques à bougies, rideaux de velours. Au centre du mur, **une grande porte en ogive** qui ouvre sur un couloir lointain (profondeur).
- **Lumière** : clair de lune froid par les vitraux, qui tombe en faisceaux bleus sur le parquet des deux côtés ; halos orange chauds sous les bougies ; coins sombres. Les décors restent plus sombres et moins saturés que les sprites, qui ressortent.
- **Sol** : parquet ancien en grandes lames presque parallèles (perspective douce : point de fuite très haut). Le sol est **calme, sans motif ni objet** là où se tiennent les unités.
- **Frontière centrale** : **un chemin de tapis** étroit, lie-de-vin, bordé d'un filet d'or, qui court du bord bas de l'écran jusqu'à la porte, avec **un fil de lumière dorée au milieu** (la ligne de lumière). Il sépare les deux camps et accentue la profondeur. Plus de damier.
- **Marques de préparation** : 20 **cercles runiques pâles** posés au sol à l'emplacement des pieds, pas de cases pleines. Au repos, très discrets ; ils s'allument au survol et pendant le glisser-déposer (voir section 5).
- **Premier plan** : silhouettes sombres sur les bords : pilier gothique et grand candélabre à gauche, rideau de velours et petit chandelier à droite, cantonnière à glands en haut. Ils cadrent l'action et ne s'approchent jamais de la zone des unités.

Style : peinture à plat sans contour, puis passe « hi-bit » (`hibit_plate.py` : palette de 32 couleurs, vote majoritaire, nettoyage des pixels isolés, passe « papier découpé »). **La palette de la scène est celle de `scene-salon/out/hibit-plate/palette.json`** ; les couches lointain et premier plan l'utilisent aussi. Les sprites gardent leur palette propre (contour `#1b1028`).

## 2. Les couches (toile logique 640×360, ×2 en 720p)

PNG RGBA, filtre Point, sans compression ni mipmaps, 1 PPU. « Origine » = coin haut-gauche de la couche sur la toile 640×360 (peut être négative : marge de parallaxe). Ordre de dessin de bas en haut.

| Ordre | Fichier (`scene-salon/layers/`) | Taille | Origine | Contenu |
|---|---|---|---|---|
| 0 | `fond-nuit.png` | 656×376 | (−8, −8) | aplat `#1b1028`, évite tout trou noir derrière |
| 1 | `loin.png` | 200×140 | (220, 0) | couloir lointain vu par la porte : arcades, appliques, vitrail de fond bleu pâle, brume (opaque) |
| 2 | `mur.png` | 648×360 | (−4, 0) | mur **et** sol peints ; l'ouverture de la porte est **transparente** pour laisser voir `loin` ; 4 px de marge à gauche et à droite (colonnes de bord répétées) |
| 3 | `sol.png` | 640×243 | (0, 117) | le parquet à partir de la plinthe (`y = 117`), même peinture que `mur` ; il reste fixe |
| 4 | `runes/rune-<camp>-<rang>-<état>.png` | 60×20 | pied − (30, 11) | marques au sol (section 5) |
| 5 | (unités) | | | tri par ordonnée des pieds |
| 6 | `premier-plan.png` | 664×360 | (−12, 0) | pilier, candélabres, rideau, cantonnière ; 12 px de marge à chaque bord |
| 7 | (ambiance) | | | flammes, halos, poussière (section 6) |

Pourquoi `sol` est une couche à part alors qu'il double `mur` : à l'arrêt c'est invisible ; en parallaxe, le mur glisse derrière le sol sans ouvrir de couture (la plinthe est horizontale et le décalage est uniquement horizontal).

Autres tailles : 1080p = ×3 exact, 1440p = ×4 exact, 720p = ×2. Aucune mise à l'échelle non entière. Sur un écran plus large que 16:9 (20:9, soit 800×360 logiques), la scène reste centrée sur 640 px ; les bords sont remplis par les colonnes de marge répétées et `fond-nuit` (pilier et rideau sont sombres et unis sur leur bord, la répétition passe). Une version large de la peinture est demandée dans les variantes (section 8).

## 3. Les 20 emplacements (pieds des sprites, toile logique 640×360)

Pieds = point d'ancrage des sprites : premier pixel d'alpha ≥ 32 en partant du bas, comme aujourd'hui (`docs/ART.md`, #038). Rang avant = colonne proche du tapis (`F`), rang arrière = colonne du bord (`B`). Rangées 0 à 4 de haut en bas (le pas vertical est de 40 px). Les rangées 1 et 3 sont décalées de 7 px vers le centre, et l'écartement du centre grandit de 12 % du haut vers le bas (perspective). Source : `scene-salon/positions.json` (généré par `geometry.py` ; c'est la référence, pas le tableau ci-dessous en cas d'écart).

| Rangée | Alliés rang avant (AF) | Alliés rang arrière (AB) | Ennemis rang avant (EF) | Ennemis rang arrière (EB) |
|---|---|---|---|---|
| 0 | (264, 136) | (188, 136) | (376, 136) | (452, 136) |
| 1 | (269, 176) | (190, 176) | (371, 176) | (450, 176) |
| 2 | (260, 216) | (179, 216) | (380, 216) | (461, 216) |
| 3 | (265, 256) | (182, 256) | (375, 256) | (458, 256) |
| 4 | (256, 296) | (170, 296) | (384, 296) | (470, 296) |

Écran 720p : multiplier par 2. Les sprites mesurent environ 64 px de haut (dépassent de la rangée du dessus d'environ 20 px) ; tri de profondeur par ordonnée des pieds, comme dans `plateau-vue-cote.md`. Contraintes vérifiées sur la maquette : les unités du rang arrière restent à plus de 12 px de la colonne latérale d'interface (x ≥ 115), la rangée 4 reste au-dessus de l'étal (y < 300) et le rang avant ne mord pas sur le tapis (demi-largeur du tapis de 14 px en haut à 28 px en bas, unité à 64 px du centre au minimum).

**Duo en coop (2×10)** : à reprendre sur cette scène (le zigzag de `plateau-vue-cote.md` décale la voie de J2 de 46 px vers l'extérieur et de 19 px vers le bas, ce qui dépasse l'étal en rangée 4). Point ouvert, voir section 9.

## 4. Parallaxe

Principe : la scène n'a pas de caméra qui défile. On simule un léger changement de point de vue : une valeur `a` ∈ [−1, 1] (position du pointeur sur PC, gyroscope sur mobile, ou balancement lent automatique de période 12 s quand rien ne bouge). Le plan de jeu (`sol`, runes, unités, barres de vie) **ne bouge jamais**. Chaque autre couche se décale de `shift × a` pixels d'art (arrondi au pixel, **jamais de sous-pixel**) :

| Couche | Décalage maximal (pixels d'art) | Marge dessinée |
|---|---|---|
| `fond-nuit` | 0 | 8 |
| `loin` | +1 | 40 de chaque côté de l'ouverture |
| `mur` | +2 | 4 |
| `sol`, runes, unités | 0 | |
| `premier-plan` | −6 (sens inverse : il passe devant) | 12 |

Plan validé avec `validate_parallax.py` (viewport 640×360, caméra ±6, `docs/sources/art/scene-salon/plan/parallax-plan.json`, rapport `parallax-qa.json`) : passe, trois avertissements de défilement fractionnaire, traités par l'arrondi au pixel à chaque image. Facteurs de défilement équivalents dans le plan : loin −0,75, mur −0,5, premier plan +0,5 (le plan prend la caméra comme référence, la scène prend le plan de jeu).
Pas de parallaxe pendant les cinématiques d'Ultime (cut-in) : décalage figé. Option « effets réduits » : `a` = 0.
La parallaxe doit rester discrète : le but est de décoller le décor des sprites, pas de faire tanguer l'écran.

## 5. Marques au sol (cercles runiques)

20 sprites par camp et par état, générés par `build_scene.py` dans `scene-salon/layers/runes/` (16 fichiers : 2 camps × 2 rangs × 4 états), 60×20, centre = pied. Ellipse de 52×14 px, double anneau.

- **Repos** (préparation seulement) : alpha ≈ 40 %, cyan pâle `#9deff2` côté allié, rose pâle `#ff9aa8` côté ennemi. Absent en combat.
- **Survol** (la souris ou le doigt est sur l'emplacement, ou une unité est tenue au-dessus) : or `#ffe9a8`, alpha ≈ 85 %, halo.
- **Valide** (l'emplacement peut recevoir l'unité tenue) : vert `#85ec8a` ; **cible** (cible de compétence en combat) : or `#ffda83`.
- **Forme et pas seulement couleur** (daltonisme) : le rang avant porte 4 petits losanges aux pôles, le rang arrière 4 encoches carrées ; les runes ennemies ont leurs marques tournées de 45°.
- Les runes sont **sous** les unités mais les états Survol, Valide et Cible se dessinent par-dessus les sprites voisins (liseré d'un pixel qui reste lisible quand une unité du dessous recouvre la rune).
- Le **socle d'appartenance** reste sous chaque unité (ellipse de 40 px : cyan allié `#3DDCDC`, orange J2 `#FF8C42`, rouge ennemi `#FF4D6D`) avec l'ombre de contact (30 px, `#0e0618`, alpha 150).

La frontière est le tapis lui-même. En combat, le fil de lumière du tapis (colonne x = 320, de y = 117 à 360, `#ffe08a`) peut **pulser** (alpha 25 à 55 %, période 2 s) ; une attaque qui franchit la frontière l'éclaire un instant.

## 6. Animation d'ambiance

Tout est dessiné à la même taille de pixel que la scène. Positions dans `scene-salon/scene.json` (`flames`, `moon_beams`, `dust_zones`). Fichiers : `scene-salon/layers/ambiance/`.

| Effet | Données | Réglage |
|---|---|---|
| Flammes | `flamme-4x.png` (4 images de 8×12) posées sur les 12 flammes peintes aux coordonnées `flames` (haut de la flamme ; poser l'image à (x − 4, y − 1)). 4 flammes sur le mur (derrière les unités), 8 au premier plan (devant) | 8 images/s, image de départ décalée au hasard par flamme, une flamme sur quatre à 6 images/s |
| Halos | `halo-flamme.png` (32×32) centré sous chaque flamme, mode additif | alpha 0,55 à 0,85, sinus de période 0,9 à 1,4 s, phase au hasard |
| Faisceaux de lune | polygones `moon_beams`, additifs `#8fb4e8` | alpha ±6 % autour de la valeur peinte, période 7 s |
| Poussière | `poussiere-3.png` (grains 1×1, 2×1, 2×2), 24 grains dans `dust_zones` | montée de 4 à 8 px/s, dérive latérale de ±3 px, alpha 0,3 à 0,6 (cycle apparition, plateau, disparition 4 à 7 s), nombre divisé par deux en « effets réduits » |
| Fil de lumière du tapis | colonne x = 320 | pulsation (section 5) |

Budget mobile : aucune de ces animations ne demande de texture grande ; 12 flammes, 12 halos, 24 grains. Tout se coupe en « effets réduits » sauf les flammes.

## 7. Ce que Codex doit intégrer (agent `technical-artist` / `ui-developer`)

1. **Import** des PNG ci-dessus dans `Assets/_Project/Art/Decor/Salon/` (Sprite, Single, Full Rect, Point, sans compression, sans mipmaps, 1 PPU), avec leurs `.meta`. Le dossier `scene-salon/layers/` est la source ; ne pas recompresser.
2. **Composition en 640×360 puis ×2/×3/×4 entier** (point de départ : un conteneur `scene` de 640×360 logiques mis à l'échelle de l'écran, ou une caméra de monde à pixel perfect ; au choix de l'intégrateur, tant que la grille de pixels reste unique avec les sprites). Retirer le damier, l'estrade et `plateau-manoir.png` du plateau.
3. **Placement des unités** sur les 20 emplacements de `positions.json` / section 3 (ancrage aux pieds), tri par ordonnée des pieds, avec ombre et socle d'appartenance.
4. **Runes** : afficher les marques de repos en préparation, les états survol, valide et cible pendant le glisser-déposer, les masquer en combat. La zone de dépôt est l'ellipse de la rune élargie à 64×40 px.
5. **Frontière** : le tapis ; plus de damier. Pulsation du fil de lumière, éclat au franchissement.
6. **Parallaxe** (section 4) avec valeur `a` pointeur ou gyroscope, arrondi au pixel, option « effets réduits ».
7. **Ambiance** (section 6).
8. **Interface par-dessus** : l'interface actuelle fonctionne telle quelle (voir `maquette-scene.png`). Réserve : le haut de la scène (y < 30 logiques) est sous l'en-tête et les deux colonnes latérales cachent les piliers ; en combat, quand on masque colonnes et étal, le premier plan apparaît en entier. Si le texte des colonnes manque de contraste sur le décor, on assombrit le décor derrière (voile `#1b1028` à 20 %) plutôt que d'éclaircir les panneaux.
9. **Capture** à 720p, 1080p et sur 20:9 ; comparer à `maquette-scene.png`.

## 8. Variantes à produire (même mise en page : plinthe à y = 117, porte au centre, tapis ou fissure au centre, sol vide, 20 emplacements inchangés)

Méthode : `scene-salon/prompts/` + `process_layers.py`. Chaque variante coûte 3 images (plate, premier plan, lointain) plus une retouche. Garder 2 prises au plus pour la plate. Palette propre à chaque lieu (32 couleurs) ; les couleurs de camp et de rareté ne changent jamais.

| Étape du run | Lieu | Changements par rapport au salon |
|---|---|---|
| 1 (avant-poste 1 à 4) | **Salon** (fait) | |
| 2 | **Bibliothèque** | rayonnages hauts de livres reliés au mur à la place du damas, échelle à roulettes, vitrail rond ; parquet clair ciré, vieux tapis central usé à filet de laiton ; faisceaux de lune ambrés, poussière plus dense ; porte = passage voûté entre deux rayonnages ; premier plan : pile de livres et chandelier sur pupitre à gauche, grande tenture à droite ; clé de teinte ambre et vert sombre |
| 3 | **Crypte** | pierre voûtée, ossements dans des niches, torches de fer au lieu des appliques, soupiraux bleu-vert ; dalles de pierre irrégulières ; **frontière = une fissure lumineuse** verte-violette dans les dalles, du bord bas jusqu'à une grille de fer au centre (la « ligne de lumière » devient la fissure, qui pulse) ; premier plan : colonnes trapues et chaînes pendantes ; porte = herse ou escalier qui descend |
| Boss (plus tard) | **Salle du trône** (idée) | décor plus grand, vitrail à rosace, brasiers ; à décider avec le `game-designer` |

Chaque variante s'accompagne des mêmes fichiers (couches, runes recolorées si le sol est trop clair, positions identiques, ambiance). Hors budget de ce lot, à lancer après la validation du salon par Woody.
(Bibliothèque et crypte produites : voir section 10.)
Demande complémentaire : une **version large** du salon (peinture générée en 2048×1024, recadrée à 800×360 logiques) pour les écrans 20:9, sans rien changer à la zone centrale de 640 px.

## 9. Évaluation, limites et décisions pour Woody

Validation de l'art-director sur les images lues :
- **Ce qui marche** : profondeur (porte et couloir, faisceaux de lune, tapis en perspective), lisibilité des sprites sur un sol sombre et calme, socles d'équipe lisibles, runes discrètes mais visibles, lune bien placée, premier plan qui cadre sans gêner.
- **Défauts connus** : (a) la peinture reste un peu « lisse » : l'IA ne produit pas une vraie grille de pixels ; la passe hi-bit en donne une, avec un rendu « papier découpé » nettement plus propre que l'original mais pas retouché à la main ; (b) les faisceaux de lune forment des taches un peu « topographiques » (niveaux de palette visibles) ; (c) les portraits ancestraux sont de simples silhouettes, ce qui convient à l'ambiance ; (d) la lune a été déplacée d'une fenêtre à sa voisine par retouche (le pilier du premier plan cachait la première) ; (e) le haut du mur est rogné par le cadrage 16:9 (48 px de la peinture, focus 0,3) et par l'en-tête ; (f) les cantonnière et pelmet du haut passent derrière l'en-tête de l'interface.
- **Non vérifié** : le rendu sur un vrai téléphone, l'animation d'ambiance en jeu (les flammes sont dessinées et testées en image fixe seulement), le duo en coop.

Décisions à prendre par Woody :
1. **Valider la direction** « Salon des Haukke peint, tapis comme frontière, runes au sol » (et la noter dans `DECISIONS.md`), ou demander un autre ton (plus sombre, plus coloré).
2. **Duo en coop** : garder la voie double en zigzag adaptée à cette scène (rangée 4 trop basse) ou doubler les rangs sur 5 rangées plus serrées (pas de 36 px).
3. **Parallaxe** : par défaut au pointeur et au gyroscope, ou balancement automatique seulement.
4. **Variantes** : lancer la bibliothèque et la crypte tout de suite après validation du salon.

Reproduire : `py docs/sources/art/scene-salon/geometry.py` (positions), `py process_layers.py` (peintures vers couches), `py build_scene.py` (maquettes, runes), `py make_flammes.py` (ambiance). Prises : `out/prise-1` (écartée : tapis trop large, perspective trop forte, lumière plate), `out/prise-2` (retenue), `out/prise-fore`, `out/prise-far`. Route : Codex (local CLI), `generate2dmedia/scripts/route_media.py image`, 1536×1024, coût estimé 0 USD (forfait). Provenance dans les `job.json`.

## 10. Variantes produites : bibliothèque et crypte (2026-12-13)

Même géométrie que le salon (copie exacte de `positions.json`, plinthe à y = 117, tapis ou fissure à x = 320, couches 640×360 de mêmes tailles et origines, mêmes noms de fichiers). Dossiers : `docs/sources/art/scene-bibliotheque/` et `scene-crypte/` (`layers/`, `maquette-scene-sans-interface.png`, `maquette-scene.png`, `runes.png`, `scene.json`, `variant.json`, `prompts/`). Outils partagés : `docs/sources/art/scene-variantes/` (`process_variant.py <nom>` : peintures vers couches ; `build_variant.py <nom>` : runes, ambiance, scene.json, maquettes). Route : Codex local, 1 prise pour la plate, une seule fois chaque couche (la crypte : 2 prises pour le premier plan, flammes trop grandes à la première). La crypte a une plinthe peinte à y = 369 (au lieu de 329) : `process_variant.py` la recale à 117 (mur écrasé verticalement, sol intact).

**Quel décor pour quelle étape.** Le GDD (§3) fixe 3 mondes-épreuves de 7 rounds (rounds 1-5 normaux, 6 élite ou événement, 7 gardien) puis le round 22 (boss final) ; les mondes sont tirés dans un ensemble selon la graine. Le décor suit donc le **monde**, pas le numéro du round :

| Monde / étape | Décor | Rounds par défaut |
|---|---|---|
| Manoir des Haukke (monde 1) | Salon | 1 à 7 (gardien au 7) |
| Monde 2 | Bibliothèque | 8 à 14 (gardien au 14) |
| Monde 3 | Crypte | 15 à 21 (gardien au 21) |
| Round 22, boss final (le Bibliothécaire) | Bibliothèque, ou salle du trône à décider avec le `game-designer` | 22 |

Si la graine tire un autre ordre, chaque monde garde son décor ; seul le salon est lié au monde du manoir. La grande halte (avant-poste) garde son propre décor.

| | Salon | Bibliothèque | Crypte |
|---|---|---|---|
| Teinte | violet, vin, bleu lune | ambre, vert sombre, laiton | bleu-vert froid, os |
| Frontière | tapis lie-de-vin, filet d'or | tapis vert usé, filet de laiton | fissure lumineuse vert-menthe |
| Flammes | orange `#ff9a3c` (12) | orange, 11 flammes ; 2 lustres en halo seul | vert-menthe `#2fa58a`, `#8fe0b8`, `#e4fff0` (8) |
| Halos | orange | orange doré `#ffb04a` (+2 lustres) | vert `#4fd8a8` |
| Faisceaux | bleu lune `#8fb4e8` | ambre `#ffd36b` (verrières) | bleu-gris `#9ab4c4` (soupiraux) |
| Poussière | bleutée, 24 grains | dorée `#ffe08a`, 36 grains, plus dense | spores vert pâle `#c8f5d8`, 20 grains, montée plus lente, plus `brume.png` : 4 bandes de brume qui dérivent au ras du sol |
| Runes (repos) | allié `#9deff2`, ennemi `#ff9aa8` | identiques au salon | allié `#bff4ff` (cyan glacé, le cyan se noie dans la pierre bleue), ennemi `#ff9aa8` ; états survol, valide, cible inchangés |
| Fil de lumière (x = 320) | `#ffe08a` | `#ffe08a` | `#8fe0b8`, c'est la fissure : pulsation plus forte (alpha 28 à 72) |

Les couleurs de socle de camp et de rareté ne changent pas. Palette de 32 couleurs propre à chaque lieu (`out/hibit-plate/palette.json`), partagée par ses trois peintures.

**Limites** : (a) crypte : la fissure est large (environ 8 % en bas) et très lumineuse, elle prend le rôle du tapis mais attire l'œil ; à resserrer en retouche si Woody le demande ; (b) bibliothèque : le tapis est plus large que celui du salon en bas (environ 80 px) et le fond de la porte montre un lambris au lieu du couloir ; (c) lointain de la crypte décalé vers le haut (`far_focus` 1,0) pour que la lueur reste visible dans l'ouverture ; (d) lustres et étagères du mur de la bibliothèque : bougies peintes fixes, seuls les halos pulsent ; (e) rien n'est testé en jeu ni sur téléphone.
