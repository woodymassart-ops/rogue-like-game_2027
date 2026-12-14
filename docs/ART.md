# ART — Direction artistique

Responsable : agent `art-director`. Créé le 2026-12-11 (tâche #015).
Statut : **propositions pour le brainstorming**. Aucune direction n'est retenue : le choix revient à Woody et sera noté dans `docs/DECISIONS.md`.

Le jeu : auto-battler roguelike **coopératif au tour par tour**, **2D pixel art**, **PC puis mobile**. L'univers n'est pas encore choisi : les pistes d'univers arrivent dans `docs/NARRATIVE.md` (#016). Chaque direction ci-dessous indique les univers qui lui conviennent.

---

## 0. Contraintes communes (valables quelle que soit la direction)

### Lisibilité sur téléphone
- Repère : un téléphone tenu en **paysage** a un écran d'environ 6,5 à 7 cm de haut. Pour qu'on reconnaisse une unité d'un coup d'œil, elle doit mesurer **au moins 0,8 cm**, soit **environ 12 % de la hauteur de l'écran**. Les trois directions sont dimensionnées pour atteindre ce seuil.
- **Silhouette d'abord** : chaque unité doit être reconnaissable en noir uni (test de la silhouette) et en niveaux de gris (test du contraste).
- **Informations hors du sprite** : barres de vie, bouclier, mana, icônes d'état et niveau d'étoiles sont des éléments d'interface affichés **au-dessus ou en dessous** de l'unité, jamais peints dans le sprite.
- **Appartenance par un socle** : un socle ou une ombre de couleur sous chaque unité indique le joueur propriétaire (coop) ou l'ennemi. La couleur du personnage reste libre pour sa faction ou sa classe.
- Un **flash blanc d'une frame** sur coup reçu, quelle que soit la direction (géré dans Unity, ne coûte aucune frame dessinée).

### Résolution et mise à l'échelle
- Une seule **taille de pixel** pour tout le jeu (unités, décors, effets, interface) : pas de mélange de résolutions (« mixels »).
- Mise à l'échelle **entière** uniquement (×3, ×4, ×6…), sans lissage.
- Hauteurs d'écran courantes : 720, 1080 et 1440 pixels (PC et téléphones). Une résolution de travail dont la hauteur divise ces trois valeurs (comme 180) passe partout en échelle entière ; sinon on affiche un peu plus de décor sur les bords (mode « étendre ») ou un cadre décoratif.
- Téléphones en 20:9 (ex. 2400×1080) : on garde la hauteur, on élargit la vue ; le plateau doit donc tenir dans une zone 16:9 centrale, les bords ne montrent que du décor.

### Codes couleur proposés (à confirmer avec le choix)
| Usage | Couleur indicative |
|---|---|
| Rareté commune | gris clair `#B8B8B8` |
| Rareté rare | bleu `#4EA8DE` |
| Rareté épique | violet `#B388EB` |
| Rareté légendaire | or `#FFC43D` |
| Joueur 1 / Joueur 2 (coop) | cyan `#3DDCDC` / orange `#FF8C42` |
| Ennemis | rouge `#FF4D6D` |

Les teintes exactes seront ajustées dans la palette de la direction retenue. Les synergies auront chacune une **icône** et une couleur ; la couleur ne doit jamais être le seul indice (daltonisme).

### Ce que l'IA (ChatGPT) fait bien et mal en pixel art
- **Bien** : concepts, ambiances, recherches de silhouettes et de couleurs, icônes d'objets isolées.
- **Mal** : une vraie grille de pixels (pixels de tailles variables, anti-crénelage), une palette limitée respectée, la cohérence d'un personnage à l'autre, et surtout l'**animation** (frames incohérentes).
- Chaîne de production réaliste avec l'IA : image générée → réduction en « plus proche voisin » à la taille cible → réduction à la palette du jeu → **retouche à la main** (Aseprite ou équivalent) → animation à la main ou par transformations dans Unity. Plus le sprite est petit et la palette courte, plus la retouche est rapide.

---

## Direction A — « Figurines de poche »

> *Des petits héros ronds et colorés, comme des figurines de jeu de plateau, qu'on reconnaît du premier coup d'œil, même sur un téléphone.*

### Format
| Élément | Valeur |
|---|---|
| Taille de référence des unités | **24×24** (personnage ≈ 20 px de haut) ; les grosses unités et boss en 32×32 ou 48×48 |
| Icônes d'objets | 16×16 |
| Résolution de travail | **320×180** |
| Échelle PC 1080p | **×6** → unité ≈ 144 px à l'écran |
| Échelle téléphone | ×6 sur 1080 px de haut, ×4 sur 720, ×8 sur 1440 : **toujours entière** ; unité ≈ 13 % de la hauteur d'écran (≈ 0,9 cm) |

### Palette
- **24 couleurs**, saturées et chaudes, fond clair à moyen ; ambiance joyeuse, « jouet », lumineuse.
- Codes indicatifs : `#2B1E3A` (contour violet très foncé) · `#F4E9D8` (crème) · `#FF6B6B` (corail) · `#FFD166` (jaune) · `#06D6A0` (menthe) · `#4CC9F0` (ciel) · `#7B5EA7` (lavande) · `#3A7D44` (vert forêt) · `#F28C28` (orange).

### Rendu
- **Contours** : 1 px, extérieur seulement, en violet très foncé (pas de noir pur) ; contours intérieurs rares.
- **Ombrage** : 2 tons par couleur (base + ombre), une touche de reflet sur les yeux et le métal.
- **Éclairage** : lumière douce venant du haut, pas d'ombres portées dessinées (ombre ovale sous l'unité, gérée dans Unity).
- **Proportions** : **chibi**, 2 têtes de haut, grosse tête, arme ou accessoire surdimensionné qui dit la classe (bouclier = tank, arc = tireur).
- **Vue** : de trois quarts face, les deux camps se font face.

### Animation (frames par action)
| Action | Frames |
|---|---|
| Attente | 2 à 4 |
| Attaque | 4 |
| Coup reçu | 1 (+ flash blanc) |
| Capacité spéciale | 4 |
| Mort / KO | 3 (+ petite fumée partagée) |

Environ **15 frames par unité**. Les rebonds, écrasements et sauts sont faits par transformations dans Unity, ce qui donne de la vie sans frame supplémentaire.

### Références de genre
Pixel art moderne « cosy » des jeux indépendants mobiles ; esthétique figurine / jouet de plateau ; personnages chibi des RPG d'action des années 2010 ; couleurs franches de dessin animé.

### Univers compatibles
Fantasy légère, contes, animaux, monstres mignons, cuisine, jouets, pirates rigolos, mythologie humoristique. **Peu adaptée** à un univers sombre ou horrifique (on peut assombrir la palette, mais les proportions chibi gardent un ton léger).

### Forces et risques
| | Forces | Risques |
|---|---|---|
| Lisibilité mobile | **Excellente** : grosses unités, silhouettes rondes et typées, 320×180 se met à l'échelle entière sur tous les écrans | Peu de place pour l'interface en 320×180 : police pixel de 5 à 6 px, à tester tôt |
| Coût de production | **Moyen** : ~15 frames par unité, peu de détails | Il faut beaucoup d'unités distinctes : la variété repose sur les silhouettes et les accessoires |
| IA / pack d'assets | Le style chibi pardonne les petites irrégularités ; facile à retoucher à 24 px | Les packs sont surtout en 16×16 et 32×32 : un pack 32×32 reste compatible (unités plus grosses, même grille), un pack 16×16 non |

---

## Direction B — « Épopée 16 bits »

> *Des combattants détaillés et dramatiques, éclairés comme une fresque, pour un jeu qui veut une ambiance forte et un monde crédible.*

### Format
| Élément | Valeur |
|---|---|
| Taille de référence des unités | **32×32** (personnage ≈ 28 px de haut) ; boss 64×64 |
| Icônes d'objets | 24×24 |
| Résolution de travail | **480×270** |
| Échelle PC 1080p | **×4** → unité ≈ 128 px à l'écran |
| Échelle téléphone | ×4 sur 1080 px de haut (unité ≈ 12 % de l'écran, ≈ 0,8 cm) ; ×2 sur 720 et ×5 sur 1440 en **affichant plus de décor**, les unités paraissent alors un peu plus petites |

### Palette
- **32 couleurs**, plutôt désaturées avec des accents vifs pour la magie et les effets ; ambiance épique, terreuse, contrastée.
- **Décalage de teinte** dans les dégradés (ombres vers le violet ou le bleu, lumières vers le jaune).
- Codes indicatifs : `#1B1B2F` (nuit) · `#3E2C41` (ombre violette) · `#8C3B3B` (rouge sang) · `#E07A5F` (terracotta) · `#C9A227` (or) · `#D8C3A5` (parchemin) · `#2E5A88` (bleu acier) · `#6A994E` (vert mousse) · `#9AD1D4` (lueur magique) · `#F2F2F2` (blanc).

### Rendu
- **Contours** : 1 px **sélectifs** (plus clairs du côté éclairé, foncés côté ombre), contours intérieurs pour séparer armure, peau, tissu.
- **Ombrage** : 3 à 4 tons par matière, matières différenciées (métal brillant, cuir mat).
- **Éclairage** : lumière directionnelle fixe (haut gauche), lumière d'accent pour la magie ; possibilité d'éclairage 2D dynamique d'URP pour les effets (à valider avec le technical-artist).
- **Proportions** : **semi-réalistes**, 3 à 4 têtes de haut, postures de combat marquées.
- **Vue** : de profil ou trois quarts, camps face à face.

### Animation (frames par action)
| Action | Frames |
|---|---|
| Attente | 4 à 6 |
| Attaque | 6 à 8 |
| Coup reçu | 2 |
| Capacité spéciale | 6 à 8 |
| Mort / KO | 5 à 6 |

Environ **25 à 30 frames par unité**, plus les effets de capacité.

### Références de genre
Pixel art 16 bits des RPG tactiques et beat'em all de console de salon ; illustration dark fantasy ; sprites détaillés à éclairage dramatique.

### Univers compatibles
Très polyvalente : dark fantasy, mythologie, chevalerie, steampunk, science-fiction sérieuse, post-apocalyptique. **Moins adaptée** à un ton enfantin ou humoristique.

### Forces et risques
| | Forces | Risques |
|---|---|---|
| Lisibilité mobile | Bonne sur 1080p ; détails riches sur PC | Les détails disparaissent sur téléphone : silhouettes moins franches que A ; échelle non entière sur les écrans de 720 et 1440 px (contournée en élargissant la vue) |
| Coût de production | Rendu le plus « premium » | **Le plus cher** : ~2× les frames de A, 3-4 tons par matière, retouche longue |
| IA / pack d'assets | Nombreux packs 32×32 de bonne qualité, surtout fantasy | **Le plus difficile avec l'IA** : 32 couleurs et des matières détaillées accentuent les incohérences entre unités ; mélanger plusieurs packs casse vite l'unité de style |

---

## Direction C — « Arcade contrastée »

> *Peu de pixels, peu de couleurs, des formes franches sur fond sombre : un style graphique et lisible comme un jeu d'arcade, rapide à produire.*

### Format
| Élément | Valeur |
|---|---|
| Taille de référence des unités | **16×16** ; boss 32×32 |
| Icônes d'objets | 16×16 (même grille que les unités) |
| Résolution de travail | **240×135** |
| Échelle PC 1080p | **×8** → unité ≈ 128 px à l'écran |
| Échelle téléphone | ×8 sur 1080 px de haut (unité ≈ 12 % de l'écran, ≈ 0,8 cm) ; ×5 sur 720 et ×10 sur 1440 en affichant quelques pixels de plus |

### Palette
- **12 couleurs** (palette restreinte type console portable étendue), fond sombre quasi uni, unités en couleurs vives ; ambiance nocturne, néon, très contrastée.
- Codes indicatifs : `#0D0B14` (fond) · `#2A2540` (sol) · `#5C5470` (décor) · `#F5F1E6` (blanc cassé) · `#3DDC97` (vert) · `#4EA8DE` (bleu) · `#B388EB` (violet) · `#FFC43D` (or) · `#FF8C42` (orange) · `#FF4D6D` (rouge).

### Rendu
- **Contours** : 1 px **noir systématique** (ou couleur la plus foncée de la palette) pour détacher l'unité du fond.
- **Ombrage** : 1 à 2 tons, aplats francs ; pas de dégradé.
- **Éclairage** : aucun éclairage dessiné ; ce sont les **effets** (traînées, éclats, particules lumineuses) qui apportent le spectacle, gérés dans Unity.
- **Proportions** : **iconiques**, 1,5 à 2 têtes, presque des pictogrammes : une forme et une couleur dominante par unité.
- **Vue** : de face ou de profil, très frontale.

### Animation (frames par action)
| Action | Frames |
|---|---|
| Attente | 2 |
| Attaque | 3 |
| Coup reçu | 1 (+ flash blanc) |
| Capacité spéciale | 3 |
| Mort / KO | 2 (+ particules) |

Environ **10 frames par unité**.

### Références de genre
Pixel art 8 bits et palettes restreintes des consoles portables ; esthétique « 1-bit » étendue à quelques couleurs ; arcade néon ; jeux de tactique minimalistes à pictogrammes.

### Univers compatibles
Science-fiction, cyber, robots, monde numérique, magie runique ou abstraite, créatures élémentaires, rétro assumé. S'adapte à presque tout grâce à l'abstraction, mais **porte mal** un univers qui mise sur l'émotion des personnages ou un monde réaliste.

### Forces et risques
| | Forces | Risques |
|---|---|---|
| Lisibilité mobile | **Très bonne** : contraste maximal, une couleur dominante par unité | 16 px laissent peu de place pour différencier 40+ unités ; risque de confusion entre unités voisines |
| Coût de production | **Le moins cher** : ~10 frames, peu de couleurs, retouche très rapide | Les effets doivent être soignés, sinon le jeu paraît pauvre ; peu de place pour l'interface en 240×135 (police de 5 px, à tester) |
| IA / pack d'assets | Retouche d'une image d'IA à 16×16 très rapide (presque redessiner) ; énormément de packs 16×16 | Les packs 16×16 courants sont surtout fantasy et colorés : il faudra les recolorer dans la palette ; style perçu comme « rétro » par certains joueurs |

---

## Comparaison rapide

| Critère | A — Figurines de poche | B — Épopée 16 bits | C — Arcade contrastée |
|---|---|---|---|
| Unité / résolution | 24×24 / 320×180 | 32×32 / 480×270 | 16×16 / 240×135 |
| Échelle entière 720 / 1080 / 1440 | oui / oui / oui | non / oui / non | non / oui / non |
| Couleurs | 24 | 32 | 12 |
| Frames par unité | ~15 | ~25-30 | ~10 |
| Lisibilité mobile | ★★★ | ★★ | ★★★ |
| Coût | ★★ | ★ (le plus cher) | ★★★ (le moins cher) |
| Faisabilité IA + retouche | ★★ | ★ | ★★★ |
| Packs d'assets | moyen | très bon | très bon (recoloration) |
| Ton | léger, joyeux | épique, sérieux | graphique, rétro |

---

## Recommandation de l'art-director

**Je recommande la direction A — « Figurines de poche »**, pour quatre raisons :

1. **Le mobile est la contrainte la plus dure.** A offre les plus grosses unités à l'écran et la seule résolution (320×180) qui se met à l'échelle entière sur les écrans de 720, 1080 et 1440 px, donc pas de pixels flous ni de compromis selon le téléphone.
2. **Le risque connu du projet est la cohérence des images d'IA.** Le chibi à 24 px et 24 couleurs pardonne les petites irrégularités et se retouche vite ; B amplifierait ce risque.
3. **Le coût reste raisonnable** (~15 frames par unité) pour un roguelike qui a besoin de beaucoup d'unités et d'objets, tout en gardant plus de personnalité que C.
4. **Un auto-battler se joue en regardant ses unités** : des figurines attachantes et typées aident à s'en souvenir et à les reconnaître en coop.

Nuances :
- Si Woody choisit un **univers sombre ou sérieux**, je recommande plutôt **un hybride** : la grille et l'échelle de A (24×24 sur 320×180) avec des proportions moins chibi (2,5 têtes) et la palette désaturée de B.
- Si le **budget temps** est la priorité absolue (prototype très rapide), C est le choix le plus sûr ; on pourra monter en détail plus tard en restant sur une grille de 16 px.
- Dans tous les cas, **valider avant de produire** : la tâche #012 (3 unités d'exemple) doit être testée sur un vrai téléphone, sur une capture du plateau à l'échelle réelle, avant tout lot de production.

## Questions à poser à Woody

1. **Quelle direction** (A, B, C) ou quel mélange ? Y a-t-il un jeu, un film ou une image dont tu aimes le style (pour le ton, pas pour le copier) ?
2. **Ton de l'univers** : plutôt léger et drôle, épique, ou sombre ? (à croiser avec les pistes de `docs/NARRATIVE.md`)
3. **Orientation sur téléphone** : paysage (plateau large, comme sur PC) ou portrait (jouable à une main, plateau vertical) ? Cela change la résolution de travail.
4. **Disposition du plateau** : deux camps face à face sur une ligne (combat de profil) ou une grille vue de dessus en trois quarts ? Cela fixe l'angle de vue des sprites.
5. **Production** : génération par ChatGPT avec retouche, pack d'assets (avec quel budget ?), ou les deux (pack pour la base, IA pour les compléments) ?
6. **Retouche** : qui nettoie les images générées ? As-tu Aseprite ou un autre éditeur de pixel art, et le temps de t'en servir ?
7. **Volume visé au lancement** : combien d'unités, d'objets et d'ennemis environ ? (impact direct sur le coût par direction)
8. **Les objets** sont-ils montrés comme de petites icônes ou comme de grandes cartes illustrées ? (les cartes demandent un format d'illustration à part)

---

## Guide de style retenu

*À remplir après le choix de Woody (taille de référence, résolution, palette définitive en hex, contours, ombrage, éclairage, proportions, frames par action, codes couleur des raretés, joueurs et synergies, règles de nommage des fichiers).*

---

## Intégration Unity

### Prototype #036 et #037 — portraits animés toon

Dans Unity, lancer **Rogue Like Game/Art/Générer les sprites du prototype** avant les tests EditMode ou le build. En batchmode, utiliser `-batchmode -quit -projectPath "<projet>" -executeMethod RogueLikeGame.EditorTools.PrototypeSpriteGenerator.Generate`.

Les grilles et palettes de `Editor/PrototypePixelArt.cs` sont la source des dessins. Ajouter un appel à `Start` avec l’identifiant exact du nouveau `UnitData`, puis superposer les motifs avec `Stamp`. Les coordonnées partent du coin supérieur gauche. Garder une marge pour le contour et l’étirement. Peikko et sa tourelle partagent un portrait hors catalogue.

Le générateur réécrit les PNG dans `Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits/`. Chaque fichier `<id>_<pose>.png` est un sprite individuel de 32 × 32 (64 × 64 pour Ysold et Varimas), importé en mode Single, Full Rect, Point, 32 PPU, sans mipmaps ni compression. Les poses 0 à 2 forment le rebond, 3 indique une compétence et 4 un impact. L’UI charge les images par identifiant et conserve les initiales ou le libellé si la pose de base manque. Vérifier les imports avec `PrototypeSpriteTests`.

Hors Unity, depuis la racine, lancer `powershell -NoProfile -File docs/sources/art/make-planche.ps1`. Le script compile les mêmes grilles C# avec Add-Type, vérifie les identifiants de GameDatabase et les cinq poses distinctes, puis écrit les PNG et [la planche ×6](sources/art/planche-prototype.png). Les variantes couronnées portent le suffixe `-elite` avant le numéro de pose. Elles restent disponibles pour de futures rencontres. La base actuelle utilise les identifiants ordinaires.

### #038 — Interface du Manoir et remplacement des portraits

Depuis la racine, `powershell -NoProfile -File docs/sources/art/make-ui.ps1` régénère uniquement les 22 PNG de `Assets/_Project/Art/UI/Resources/Manor/`. Les cadres mesurent 24 × 24 avec des tranches de 9 px dans `Prototype.uss`. Les icônes mesurent 10 × 10 et le décor 320 × 180. L’importeur de `Editor/PrototypeSpriteGenerator.cs` conserve les dimensions, le filtre Point et désactive compression et mipmaps.

Pour remplacer un personnage, déposer `<id>_0.png` dans le dossier PrototypeUnits décrit plus haut. Les poses 1 à 4 sont facultatives. Pour une image unique, retirer les anciennes poses de cet id, sinon elles continuent à être jouées. Ne pas relancer le générateur de personnages #036 après remplacement, car il réécrit les anciens dessins.

Prévoir un canevas cohérent entre poses, environ 64 px de haut pour les unités et jusqu’à 120 × 120 pour un boss. Garder le bas transparent sans ombre détachée. Le premier pixel d’alpha ≥ 32 en partant du bas fixe les pieds. La texture reste lisible pour ce calcul et pour créer le masque blanc à la demande. L’échelle de repos est entière en pixels écran, au minimum ×1. Les cases rognent les débordements pendant les déformations. Le plateau de préparation peut agrandir un rang ennemi pour les boss.

Le panneau conserve la référence 1280 × 720. Sur une zone sûre plus petite, la vue défile pour conserver les cibles de 44 px. La police par défaut avec contour et ombre attend une police pixel OFL couvrant les accents français.

### Autres travaux d’intégration

L'intégration technique des visuels relève de l'agent **`technical-artist`** (`Assets/_Project/Art/`, `Assets/_Project/VFX/`). Une fois la direction choisie, il définira notamment :
- la caméra pixel perfect (URP 2D) et la gestion des ratios d'écran PC et téléphone (élargissement de la vue, bords décoratifs) ;
- les réglages d'import des sprites (filtre « point », pas de compression destructrice, pixels par unité égaux à la taille de référence) et les atlas ;
- la mise à l'échelle de l'interface et la police pixel ;
- les animations par transformations (rebond, écrasement, flash blanc) et les effets visuels.

L'art-director lui fournit les valeurs du « Guide de style retenu » ; les demandes passent par `TASKS.md`.

## Animations de Thierry et Dagslys (14/12/2026)

Pour chacun : 16 poses générées par IA (route locale Codex CLI, image), avec la méthode du pilote d'Aurun (`docs/sources/art/animations/gen_hero.py` puis `build_hero.py`). Soit 32 générations, sans coût d'API. Toutes doivent figurer dans la **déclaration IA de Steam**.

## Campement (#097) — déclaration Steam

Le fond de la clairière et les huit sprites des deux niveaux de l’atelier, de la tente, de la chapelle et du feu sont des images pré-générées par IA. Les neuf PNG sont dans Assets/_Project/Art/Decor/Campement/Resources/Campement/. Le jeu anime ces images par code sans génération par IA en temps réel.
