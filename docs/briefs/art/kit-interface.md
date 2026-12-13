# Brief art : kit d'interface gothique (« refonte du basique »)

Auteur : `art-director`. Créé le 2026-12-13. Statut : **proposition, en attente du choix de Woody** (à noter dans `docs/DECISIONS.md`).
Demande de Woody : « revoir le design de certaines choses qui font un peu basique ». Ce brief ne touche pas au code ni au plateau en vue de côté (voir `plateau-vue-cote.md`, que Codex intègre).
Sources : `docs/sources/art/kit-ui/` (prompts, deux prises, planche retenue, découpes, aperçu, script).
Captures auditées : `RogueLikeGame-codex/Builds/Captures/080b-720/` (titre, préparation, fusion, Éveil, combat, ultime, résultat, relique, fin) et les maquettes `docs/sources/art/plateau-cote/`.

## 1. Audit : ce qui fait « prototype »

Cause racine : **tout le jeu est habillé par un seul sprite de 24×24 (`Manor/Panel`, tranches de 9 px) étiré à 1:1**, plus trois variantes de bouton (`Common`, `Uncommon`, `Rare`) qui ne changent que de teinte. L'en-tête, les colonnes, les cartes, les cases du banc, les infobulles, les fenêtres, les lignes de la frise ont donc tous la même bordure fine de 1 à 2 px et le même fond bleu nuit. Le Manoir (rideaux, vitraux, parquet, bougies) est riche, l'interface posée dessus est plate : le contraste de finition saute aux yeux sur les écrans de titre, de résultat et de fin, où un rectangle bleu flotte sur le décor.

Classement : impact visuel (de 1 à 5 étoiles) et coût de production. Ordre de la colonne « Priorité » = ordre de travail.

| Priorité | Élément | Ce qui fait basique | Impact | Coût |
|---|---|---|---|---|
| 1 | **Cadres et panneaux** (en-tête, colonnes, infobulle, fenêtres) | un seul cadre de 1 px, fond bleu uni, aucune hiérarchie entre panneau principal, secondaire et fenêtre | 5 | bas : 3 cadres 9-slice et une passe de USS |
| 2 | **Boutons** | aplat bleu avec liseré, un seul survol (teinte), « pressé » = décalage de 4 px, pas d'état désactivé propre (opacité 0,55) ; Prêt et Relancer ont la même présence | 4 | bas : 4 sprites 9-slice |
| 3 | **Cartes de l'étal** | cadre sans identité : la rareté n'est qu'un mot (« Commune ») et un carré de couleur, le portrait n'a pas de fenêtre, deux boutons aplatis | 4 | moyen : sprite 9-slice + remise en page de la carte |
| 4 | **Écran titre** | panneau bleu avec trois boutons identiques, curseurs réglables en barres grises, logo en simple texte jaune | 4 | moyen : titre sur parchemin, curseurs ornés |
| 5 | **Barres de vie et de mana** | rectangles de 3 à 6 px sans cadre ni fond (invisibles quand une unité se tient sur une case sombre) ; en vue de côté elles flotteront sur le décor | 3 | bas : 2 gabarits ; attention à la lisibilité à 26×3 px |
| 6 | **Icônes de synergie et de famille** | pastilles de couleur de 10×10 ; l'élément et la famille ne se distinguent que par la teinte (daltonisme) | 3 | moyen à élevé : 13 icônes de 16×16, déjà prévues dans `plateau-vue-cote.md` |
| 7 | **Écrans de résultat et de fin** | même fenêtre que le reste, aucune différence entre Victoire, Défaite et élite ; le titre « Round 1 / Victoire » n'a pas de plaque | 3 | bas : plaque de titre + deux variantes d'ornement |
| 8 | **Choix d'Éveil et de relique** | trois rectangles violets presque identiques ; les deux Éveils partagent la même icône en losange | 3 | moyen : icônes par effet (hors kit), cadre de choix sélectionné |
| 9 | **Bandeaux plein écran** (Éveil en cours, Ultime) | bande noire avec deux filets or : correct, mais sans extrémités ni sceau | 2 | bas : réutiliser la plaque de titre |
| 10 | **Frise prévisionnelle** | six rectangles du même cadre, l'unité active n'a qu'un liseré or | 2 | bas |
| 11 | **Curseurs** (`Général`, `Musique`...) | piste grise de 3 px, poignée blanche rectangulaire | 2 | bas : piste en métal, poignée en gemme |
| 12 | **Curseur de souris** | flèche du système, aucune identité | 2 | bas : 3 curseurs de 16×16 |
| 13 | **Titres de section** (« ÉTAL », « SYNERGIES », « Malle 0/6 ») | texte nu, aucun séparateur | 2 | bas : filet doré ornementé |
| 14 | **Cases vides du banc et de la Malle** (« + » ) | carré sombre à bord clair, sans relief | 1 | bas : cadre « case » du kit |

À garder tel quel : la police Pixelify Sans (16 px grille de 8, décision #048), les couleurs de texte (crème `#fff3dc`, or `#ffda83`, cyan `#9deff2`), les ombres `#1b1028`, le décor du Manoir.

## 2. Direction : « bois de manoir, fer forgé et filets d'or »

Une seule famille de matières, trois niveaux de richesse, qui fait écho au Manoir (boiseries, rideaux, parquet) et laisse les sprites des unités porter la couleur.

- **Matières** : bois prune sombre (`#3a2340`, `#2a1a33`, `#5a3a4a`), fer forgé violet-gris (`#3b3a52`, `#5b5a78`) pour les angles et les rivets, filets d'or (`#efb661`, reflet `#ffe9a8`, ombre `#9a6a30`). Le **fond intérieur reste le bleu nuit actuel** (`#1b2045`, `#262c5a`) : le texte et les icônes existants gardent leur contraste.
- **Éclairage** : même convention que le reste du jeu, lumière en haut à gauche, 1 px de reflet sur le haut et la gauche, ton sombre en bas et à droite. Contour 1 px `#1b1028` sur toute forme.
- **Trois niveaux** (la richesse indique l'importance, jamais l'inverse) :
  1. **Case** : bord de fer fin, fond creusé. Pour les emplacements, les lignes de la frise, les cellules de liste.
  2. **Panneau** : bois épais, équerres de fer aux angles, filet d'or intérieur. En-têtes, colonnes, infobulles, cartes.
  3. **Fenêtre** : double filet d'or, fleurons d'or aux angles, encoche en arche gothique en haut au centre. Fenêtres modales, Éveil, relique, résultat, fin.
- **Boutons** : plaque de bois avec filet d'or et deux rivets ; survol = filet d'or éclairé + liseré cyan `#9deff2` (cohérent avec le focus actuel) ; pressé = plaque enfoncée, filet bronze, bord haut sombre, bord bas éclairé, étiquette descendue de 2 px écran ; désactivé = bois gris-violet, fer terne, aucun or. Le bouton principal (Prêt, Entrer dans le Manoir) garde la même forme que les autres mais ajoute un fond de gemme or (variante « primaire », à produire en lot 2).
- **Carte d'unité** : fenêtre de portrait creusée, **bandeau de rareté** en ruban sur le haut (gris acier au repos, recoloré par code : commune `#B8B8B8`, peu commune `#53e4bf`, rare `#4EA8DE`, épique `#B388EB`, légendaire `#FFC43D` ; la teinte remplace le gris, le ruban garde ses reflets), plaque de texte en bas pour les statistiques. La rareté reste aussi écrite (« Commune ») et marquée par le motif du ruban (nombre d'encoches 0 à 4) pour ne pas dépendre de la seule couleur.
- **Titres** : parchemin déroulé, bout enroulé, cadre de bois et gemmes d'or. Pour « Round 1 / Victoire », « Le Voile est tombé », « Manoir des Haukke ».
- **Barres** : gabarit de fer avec embouts d'or ; vie = vert `#85ec8a`, mana = bleu `#62bdfa`, bouclier = or `#ffda83` (couleurs déjà en USS) ; fond creusé `#141322`. Les barres du plateau sont petites (26×3 px en toile logique) : elles gardent un **gabarit simplifié sans embouts** (cadre de 1 px de fer + fond) ; la version ornée sert au HUD et à l'infobulle.
- **Icônes de famille et d'élément** (lot 2, hors planche) : médaillon rond de 16×16, fond de la couleur d'identité, symbole clair au centre, contour `#1b1028`, **forme distincte pour chaque famille** (jamais la couleur seule).
- **Curseur** (lot 2) : main gantée dorée (normal), même main fermée (glisser), flèche à lueur cyan (cible), 16×16, pointe visible sur fond clair et sombre.
- **Échelle** : **1 pixel d'art = 2 px d'écran** en 720p (3 en 1080p), exactement comme le plateau (toile 640×360 en ×2). Les sprites du kit sont donc dessinés à la taille d'art et affichés avec `-unity-slice-scale: 2px`. Une fenêtre fait 24 px d'écran de bordure avec 12 px d'art : lourde, volontairement ; le contenu doit prévoir des marges internes de **16 à 20 px** (aujourd'hui 8 à 10 px) : voir l'aperçu où le texte des colonnes se fait mordre par les nouveaux cadres.

### Décision à prendre par Woody
Trois options pour le ton de l'habillage, toutes dans le même dessin de 9-slice :
- **A. Bois et or (recommandée, c'est la planche produite)** : chaleureux, lisible, proche des boiseries du décor.
- **B. Fer noir et filets d'or** : plus sévère et plus « gothique pur », contraste plus dur avec le décor chaud, risque de lourdeur à 720p.
- **C. Parchemin et encre** : léger, adapté à un ton de conte, mais détonne avec le bleu nuit des fonds et réduit le contraste du texte.
Référence décrite pour A : panneaux de jeux de rôle tactiques à cadre de bois clouté et bordure dorée. Décision à noter dans `docs/DECISIONS.md` après le choix.

## 3. Planche produite

- Route : **Codex (local CLI)**, `generate2dmedia/scripts/route_media.py image`, 1536×1024, fond magenta uni. Prompt anglais, sans nom de franchise : `docs/sources/art/kit-ui/prompt-planche-v2.txt` (v1 conservé).
- Deux prises : `prise-1/` (marges serrées, bouton pressé quasi identique au normal) et `prise-2/` (**retenue** : marges de 60 px, pressé nettement enfoncé, modale ornée, parchemin plus propre). Copie de travail : `planche-kit-v1.png`.
- Découpe et mise à la grille d'art : `build_kit.py` (découpe par composantes, détourage magenta, réduction ÷4 en moyenne de boîte, quantification à 40 couleurs max, 9-slice nearest). Sorties : `decoupes/*.png`, `controle-9slice.png` (chaque cadre à deux tailles pour vérifier l'étirement) et `apercu-preparation-kit.png` (cadres, boutons, bandeaux de rareté appliqués à la capture de préparation).
- **Verdict de validation** : la direction et la lisibilité sont bonnes, les cadres s'étirent proprement, la hiérarchie case / panneau / fenêtre se lit tout de suite. Mais la sortie est du **« pseudo pixel art »** : pas de vraie grille (mesure des pixels : des plages de 1 à 3 px, bruit de dégradé sur le bois). Après réduction ÷4 le rendu est correct à ×2 mais reste à nettoyer à la main : aligner sur la palette du jeu, aplatir le centre des cadres, retirer les pixels isolés du bois, redessiner proprement les rivets et les angles. Ne pas intégrer les découpes telles quelles. Défauts relevés : encoche d'arche de la fenêtre étirée si la fenêtre est plus large que 106 px d'art (la séparer en un ornement posé par-dessus, `modale-arche.png`) ; ruban de carte à agrandir de 2 px à droite et à gauche pour couvrir un nom long ; le parchemin du titre déborde un peu des gemmes ; les embouts de barre sont trop larges pour les barres de 26×3.
- Aperçu : l'aperçu est un montage (cadres collés autour du contenu existant, textes redessinés en Pixelify Sans), pas une capture du jeu : il montre le poids visuel, pas la mise en page finale.

## 4. Découpage 9-slice et liste des assets

Toutes les tailles sont en **pixels d'art** (×2 à l'écran en 720p). Marges de tranche : gauche, haut, droite, bas. Format PNG RGBA, fond transparent, filtre Point, sans compression ni mipmaps, 1 PPU. Fichiers dans `Assets/_Project/Art/UI/Resources/Manor/Kit/`.

| Fichier | Taille source utile | Marges (G,H,D,B) | Usage | Priorité |
|---|---|---|---|---|
| `kit-case.png` | 32×32 | 5, 5, 5, 5 | emplacements, lignes de frise, cellules | 1 |
| `kit-panneau.png` | 48×48 | 10, 10, 10, 10 | en-tête (version à bordure fine à ajouter), colonnes, infobulles | 1 |
| `kit-fenetre.png` | 64×64 | 12, 12, 12, 12 | fenêtres modales, titre, résultat, fin | 1 |
| `kit-fenetre-arche.png` | 40×10 | aucune (posé par-dessus, centré sur le bord haut) | encoche gothique de la fenêtre | 1 |
| `kit-bouton-normal.png`, `-survol`, `-presse`, `-desactive` | 40×24 | 11, 8, 11, 8 | tous les boutons (hauteur 24 art = 48 px écran) | 1 |
| `kit-bouton-primaire-*.png` (4 états) | 40×24 | 11, 8, 11, 8 | Prêt, Entrer dans le Manoir | 2 |
| `kit-carte.png` | 40×64 | 10, 27, 10, 20 | cartes de l'étal, fiche d'unité | 2 |
| `kit-ruban-rarete.png` (ou 5 teintes) | 40×14 | 10, 0, 10, 0 | bandeau de rareté, recoloré par USS `-unity-background-image-tint-color` | 2 |
| `kit-titre.png` | 80×28 | 22, 14, 22, 14 | plaque de parchemin : titre d'écran, résultat | 2 |
| `kit-barre-hud-vie.png`, `-mana.png` (cadre) + `kit-barre-remplissage.png` (1×8, étiré) | 64×10 | 10, 5, 10, 5 | HUD, infobulle | 3 |
| `kit-barre-plateau.png` | 28×5 | 1, 1, 1, 1 | barres au-dessus des unités (vue de côté) | 2 |
| `kit-curseur-piste.png`, `kit-curseur-poignee.png` | 32×6, 12×12 | 4, 0, 4, 0 | curseurs de volume | 3 |
| `kit-icone-famille-*.png` (13) | 16×16 | aucune | familles et éléments (lot 2, voir `plateau-vue-cote.md` point 4) | 3 |
| `kit-curseur-souris-*.png` (3) | 16×16 | aucune | curseurs de souris | 4 |

Remarque : les sources actuelles de `decoupes/` sont plus grandes (par exemple 97×62 pour le panneau) parce que le centre est plat ; la version de production **retire le centre** pour ne garder que la tranche minimale (taille « source utile » ci-dessus), ce qui évite d'étirer du grain de bois.

## 5. Plan d'intégration en UI Toolkit (pour `ui-developer`, après le plateau en vue de côté)

**Correction de nom de propriété** : en USS les propriétés sont `-unity-slice-left`, `-unity-slice-top`, `-unity-slice-right`, `-unity-slice-bottom` (celles déjà utilisées dans `Prototype.uss`), avec `-unity-slice-scale` et `-unity-slice-type`. Il n'existe pas de `-unity-background-image-tick-*`. À vérifier dans l'éditeur 7.0 alpha que `-unity-slice-scale` est disponible (c'est le cas depuis 2022.2) ; sinon repli : exporter les sprites ×2 avec marges doublées.

```
.kit-panneau { background-image: resource("Manor/Kit/kit-panneau");
  -unity-slice-left: 10; -unity-slice-top: 10; -unity-slice-right: 10; -unity-slice-bottom: 10;
  -unity-slice-scale: 2px; -unity-slice-type: sliced; padding: 20px; }
.kit-bouton { background-image: resource("Manor/Kit/kit-bouton-normal"); -unity-slice-left: 11; ... -unity-slice-scale: 2px; height: 48px; }
.kit-bouton:hover   { background-image: resource("Manor/Kit/kit-bouton-survol"); }
.kit-bouton:active  { background-image: resource("Manor/Kit/kit-bouton-presse"); padding-top: 2px; }
.kit-bouton:disabled { background-image: resource("Manor/Kit/kit-bouton-desactive"); opacity: 1; }
```

1. **Import** : un préréglage de l'importeur pour `Resources/Manor/Kit/` (Sprite, Single, Full Rect, Point, sans compression, sans mipmaps, 1 PPU) ; l'importeur existant de `PrototypeSpriteGenerator.cs` le fait déjà pour `Manor/`, étendre le chemin plutôt que d'en créer un second. Revue par `technical-artist`.
2. **Ne rien casser** : ajouter des classes `kit-*` en parallèle ; migrer écran par écran en remplaçant `Manor/Panel`, `Common`, `Uncommon`, `Rare`. Conserver les anciens fichiers jusqu'à la fin de la migration.
3. **Marges internes** : relever le `padding` des panneaux de 8-10 px à 16-20 px, vérifier le texte à 16 px (grille de 8), cibles tactiles de 44 px conservées (bouton de 48 px).
4. **Couleur du ruban de rareté** : `-unity-background-image-tint-color` sur un sprite en gris clair neutre ; contrôler que la teinte ne casse pas le contraste du texte (4,5:1, règle `game-ui-ux`).
5. **Barres du plateau** : `kit-barre-plateau` en `VisualElement` à `width: 52px` (26 art ×2), remplissage en largeur pourcentée, pas de sous-pixel.
6. **Curseur de souris** : `cursor: url(...)` en USS, hotspot à la pointe ; version tactile : aucun.
7. **Validation** : toutes les captures `080b-720` rejouées à 720p, 1080p (×3 exact) et sur 20:9, vérification du texte dans les cartes (noms longs : « Haraald Féfroi ») et en 1440p.

## 6. Ordre de priorité

1. **Lot 1, à produire et intégrer d'abord** : case, panneau, fenêtre + arche, 4 boutons, USS `kit-*` (priorités 1 et 2 de l'audit : plus de la moitié du gain visible pour peu de travail). Écrans à passer en premier : en-tête, colonnes, fenêtres, titre, résultat, fin.
2. **Lot 2** : bouton primaire, carte et ruban de rareté, plaque de titre, barre du plateau (à livrer avec l'intégration du plateau de côté), menu titre complet.
3. **Lot 3** : barres HUD ornées, curseurs de volume, icônes de famille et d'élément (16×16), choix d'Éveil et de relique avec icônes par effet.
4. **Lot 4** : curseurs de souris, séparateurs de section, bandeaux plein écran sceaux.

Avant d'étendre au lot 2 : retoucher le lot 1 à la main sur la grille d'art (palette du jeu), l'intégrer sur **un seul écran** (préparation) et le faire valider par Woody sur capture réelle à 720p, puis sur téléphone.
