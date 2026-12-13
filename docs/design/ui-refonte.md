# Refonte de l'interface : préparation et combat

Auteur : `ui-developer` (Claude). Créé le 2026-12-13. Statut : **proposition, en attente de Woody**. Aucun code touché.
Lu avant : `AGENTS.md`, skills `game-ui-ux` et `game-feel`, `docs/briefs/art/kit-interface.md`, `docs/QA/ui-debordements.md`, `docs/design/rival.md` §7 (frise et annonce), `docs/DECISIONS.md` (#030 UI Toolkit, #045, #048 typographie).
Captures auditées : série `0131` en 720p et 1080p (copies des sept captures utiles dans `docs/sources/art/ui-refonte/avant/`).
Cadre : on garde **UI Toolkit** (#030), le kit bois et or (`kit-interface.md`), les règles du jeu et le moteur. L'UI affiche l'état et envoie des commandes, rien d'autre. Les textes et valeurs des maquettes sont indicatifs.

## 0. En bref

- Le défaut majeur n'est pas le style, c'est la **densité** : 47 % de l'écran est couvert par des panneaux (4 côtés autour du plateau), une soixantaine de textes sont visibles en préparation, et rien ne domine sauf un bouton Prêt noyé dans une colonne de six blocs.
- Deux défauts **bloquants** que le style ne règle pas : la police rend les chiffres **2, 5 et 8 presque identiques** (le joueur lit « Round 1/88 », « Équipe 4/S », « ×8 »), et l'échelle 1280 × 720 **ne tient pas sur téléphone** (bouton de 22 px = 2 mm, texte de 16 px = 4 pt).
- Proposition : plateau libre au centre, trois zones (haut allégé, rail à gauche, bas), **couverture 27 %** au lieu de 47 %, **3 tailles de texte** (16, 24, 32), icônes à la place des mots, informations rares dans des **tiroirs** (Rival, fiches), étal compact (96 px au lieu de 116 avec titre et rangée d'actions), Prêt grand et seul.
- Trois tâches pour Codex (§6). Quatre décisions à prendre par Woody (§7).

## 1. Problèmes classés par gravité

Mesures faites sur la capture 02h en 720p (panneaux : haut 1252 × 63, gauche 219 × 490, droite 207 × 481, bas 1249 × 118). Les positions des textes ci-dessous renvoient aux captures nommées.

### Bloquants

| # | Problème | Preuve | Conséquence |
|---|---|---|---|
| B1 | **Chiffres ambigus.** Dans Pixelify Sans, 2 ressemble à 8 et 5 à S à 16 px (l'atlas SDF à 720p aggrave le flou). | `02-preparation` : « Round 1/88 » (1/22), « Équipe 0/8 » (0/2), « Acheter (8) » (2), « Agrandir (8) » ; `04-combat` : « ×8 » (×2), « -S PV » (-5) ; `02g` : « Équipe 4/S » (4/5), « Terre 8/4 » (2/4). Essai : `docs/sources/art/ui-refonte/avant/essai-chiffres.png` (zoom des captures 1080p, puis la police rendue à 16, 24 et 32 px : le 2 reste proche du 8 et le 5 du S). | Un jeu fait de nombres (prix, paliers, tours, PV) induit des erreurs de lecture. Même nous, en relisant les captures, avons lu 8 pour 2. |
| B2 | **Ne tient pas sur téléphone.** Un téléphone de 6 po fait ≈ 67 mm de haut en paysage : 1 px de la référence 720 = 0,093 mm. Bouton « Acheter » ≈ 22 px = **2 mm** (minimum utile 7 mm). Texte de 16 px ≈ **4 pt** (minimum ≈ 8 pt). Tuiles de frise de 40 px de haut, cases de 44 px. | `02-preparation` (étal), `02h` (frise), `02g` (synergies à 13 px). | Aucune cible touchable, aucun texte lisible. Le panneau 1280 × 720 mis tel quel à l'échelle ne marche pas : il faut une **échelle propre au mobile** (§5.4). |
| B3 | **L'équipement masque le jeu.** La fiche d'équipement est un tiroir de 232 px de haut sur toute la largeur. | `02j-equiper` : cache la moitié basse du plateau (une unité coupée), la **Malle d'où vient l'objet**, le Banc, l'étal et Prêt. Trois lignes de texte centrées de 13 px, bouton Annuler de pleine largeur. | On choisit un porteur sans voir la case d'origine, et on ne peut plus glisser. |

### Majeurs

| # | Problème | Preuve | Effet |
|---|---|---|---|
| M1 | **47 % de l'écran en panneaux, plateau encadré par quatre côtés.** Le décor peint (portraits, bougeoirs, rideau) n'est visible que dans le centre. | `02-preparation`, `02h` : colonnes de 219 et 207 px, bandeau de 63 px, étal de 118 px. | Le plateau « star » est une fenêtre de 740 × 480 px. |
| M2 | **Colonne de droite surchargée : six blocs** (étapes, équipe, synergies, Rival, vente, Prêt), avec les mêmes bordures. Prêt (le seul acte obligatoire) pèse autant qu'un cadre d'information. | `02`, `02h`. | Hiérarchie plate : l'œil ne sait pas où aller. |
| M3 | **Synergies mal logées.** À vide, la boîte affiche le tutoriel sur 3 lignes (`02`). Quand elle se remplit, 2 lignes visibles et un ascenseur (`02g`). La fiche détaillée sort sur Prêt, Relancer et la vente. | `02`, `02g`. | Le joueur ne voit jamais toutes ses synergies d'un coup, et la fiche cache les boutons voisins. |
| M4 | **Frise minuscule et qui se chevauche.** Tuiles de 90 × 40 avec portrait de 22 px, « dans 3 » en 12 px, icônes A et Y de 10 px. En combat, l'étiquette « Ultime » **recouvre « dans 2 »**. | `02h`, `04-combat`, `04b-ultime`. | L'information tactique principale est la moins lisible. |
| M5 | **L'étal est haut et bavard.** Sept éléments de texte par carte (nom, espèce · élément, rareté, position, 2 boutons de 22 px) ; titre « ÉTAL » et rangée Relancer / Agrandir à part : 118 px de haut. La rareté est un mot gris, la position un mot, l'élément un pictogramme **et** un mot. | `02`, `02h`, `02g`. | Lecture lente, 5 cartes de 244 px chacune presque vides, deux boutons identiques par carte. |
| M6 | **Combat : commandes sans hiérarchie, journal illisible.** Quatre boutons de même poids sur 1280 px (×1, ×2, ×4, Passer) et un libellé « Vitesse ×1 » redondant avec le bouton choisi ; journal dans un rectangle sombre bas gauche tronqué ; texte flottant « Squelet… K.O. » posé sur le plateau. | `04-combat`, `04b-ultime`. | Passer (action irréversible) n'est pas distinct de ×4. |

### Moyens

| # | Problème | Preuve |
|---|---|---|
| Y1 | **Barre du haut : 12 textes sur 63 px** (nom du lieu, message du Rival, six tuiles, trois lignes de progression). Le message du Rival est de l'information adverse dans la barre du lieu. | `02`, `02h` |
| Y2 | **Banc et Malle : 12 cases bleues vides** marquées d'un point, titres en toutes lettres, et **Recommencer (action destructive) et la graine posés sous les cases**, en permanence. | `02`, `02i-malle` |
| Y3 | **Étapes « Achète > Place-la > Prêt »** : utile la première fois (Peikko le fait déjà en 7 étapes), du bruit ensuite. | `02` |
| Y4 | **Typographie : 4 à 5 corps** observés (≈ 12 à 14 px pour « Commune », « dans 3 », « Rival au round 2 », 16, 24), alors que #048 prévoit 16 / 24 / 32 / 40. Sous 12 px à 720p (18 px à 1080p) on viole le minimum de `game-ui-ux`. | toutes |
| Y5 | **Couleur seule pour la rareté et le camp** (ruban gris ou turquoise, barre cyan ou rose). | `02`, `02h` |

### Mineurs (hors périmètre de cette refonte, à garder)

Résultat (`05`) et fin (`06`) : lisibles, bonne plaque de titre, fenêtre ornée. Seul défaut : deux plaques empilées dans `06` (« Round … / Défaite » puis « Le Voile est tombé »). Bibliothèque (`07`) : même structure que la préparation, héritera de la refonte.

## 2. Ce qu'on retient des autres jeux

| Jeu | Bonne pratique | Application ici (sans copier le look) |
|---|---|---|
| **Teamfight Tactics** | Synergies en colonne à gauche, **une pastille = icône + compte + palier** ; détail au survol. Banc au-dessus de la boutique, boutique en bas à cinq cartes, boutons Relancer et Niveau empilés à gauche de la boutique. | Rail de pastilles carrées de 64 px (bronze, argent, or). Relancer et Rang empilés à gauche de l'étal. La Réserve reste un bloc compact. |
| **Super Auto Pets** | Presque aucun mot : gros pictogrammes, deux nombres par unité, or en haut, **zone de vente qui n'apparaît que pendant le glisser**, un seul grand bouton de fin de tour en bas à droite. | Prix et rareté en icônes, plus de mot « Commune », vente = glisser vers l'étal, Prêt seul en bas à droite. |
| **Slay the Spire** | **Un acte principal clairement plus gros** (Fin de tour), pas d'écran de statistiques permanent, info-bulles de mots-clés au survol, ressources du joueur sur la barre du haut. | Prêt = le plus grand objet de l'écran, en or. Ressources (Voile, Lueurs) en haut à droite en chiffres de 24 px. |
| **Darkest Dungeon** | Cadre épais et sombre, **peu d'éléments pendant l'action**, le décor garde l'espace, l'ordre de jeu lisible en haut. | Pas de panneau plein pendant le combat : frise en haut, journal et vitesse en bas, point. |
| **Hearthstone / Backpack Battles** | Carte lisible de loin : portrait, nom, un seul chiffre important (coût) mis en évidence ; le détail vient à la demande. | Carte d'étal compacte : portrait, nom, prix de 24 px ; fiche sur survol (PC) ou appui long (mobile). |

Règles retenues : **icônes avant mots**, **un acte principal par écran**, **détail à la demande** (tiroir, fiche), **états vides discrets**, **aucun élément permanent qui ne sert pas à décider maintenant**.

## 3. Nouvelle mise en page

Maquettes 1280 × 720, composées avec le décor et les sprites de vraies captures (`docs/sources/art/ui-refonte/build_mockups.py`) :
- Préparation : `docs/sources/art/ui-refonte/refonte-preparation.png`
- Préparation, tiroirs ouverts (Rival déplié, fiche de synergie) : `docs/sources/art/ui-refonte/refonte-preparation-tiroirs.png`
- Combat : `docs/sources/art/ui-refonte/refonte-combat.png`
- Mobile paysage 19,5:9 (UI à l'échelle ×2, §5.4) : `docs/sources/art/ui-refonte/refonte-mobile-preparation.png`

Couverture mesurée sur ces maquettes (somme des rectangles posés) : **27 %** en préparation (47 % aujourd'hui), **10 %** en combat.

### 3.1 Préparation (PC, 1280 × 720)

```
y   8 ┌ Round 1/22   ┐   [ frise : 6 vignettes 64 x 72, centrée ]    [Voile][Lueurs][≡]
         Acte 1 · lieu                                               [ Rival · Nuée v ] (pastille)
y  76 ┌rail┐┌ Réserve ┐         ┌────────────── plateau libre ──────────────┐
      │ 2/4││ Banc  Malle        │  x 252 à 1030, y 76 à 600 : aucun panneau  │
      │ 2/3││ 6 + 6 cases        │  permanent                                 │
      │ 1/2││ (filigrane)        └────────────────────────────────────────────┘
y 586                                                                [Équipe 4/5 ▪▪▪▪▫▪▪▪]
y 616 [Relancer 1] [carte][carte][carte][carte][carte]                [      Prêt      ]
      [Rang 2   2]                                                    [ 1 place libre  ]
```

| Zone | Rectangle (px à 720p) | Contenu | Règles |
|---|---|---|---|
| **Haut gauche** | 16, 8 → 256, 64 | Plaque « Round 1/22 » (24 px, or) et « Acte 1 · Manoir des Haukke » (16 px, discret). | Remplace le titre en majuscules et les trois lignes de progression. |
| **Haut centre** | 428 → 852, 8 → 80 | **Frise prévisionnelle** : 6 vignettes de 64 × 72, portrait de 48 px (tête du sprite ×2), barre de camp (cyan allié, rose ennemi) **et** position dans l'ordre, délai « dans N » en 16 px. La vignette qui joue en premier a un liseré or. | Même composant et même place en préparation et en combat (continuité). Au survol (PC) ou à l'appui, halo sur l'unité du plateau (déjà prévu par #044). |
| **Haut droite** | 1000, 12 → 1264, 60 | Deux pastilles de ressource (Voile, Lueurs, 24 px) et le bouton menu **≡** de 48 px. | Les Lueurs ont le liseré or (l'œil va à l'argent). Le menu contient **graine, Recommencer (avec confirmation), options, journal**. |
| **Rival** | 1104, 72 → 1264, 108 (fermé) ; 964, 72 → 1264, 262 (ouvert) | Pastille « Rival · Nuée v » (crâne rose). Ouverte : message d'annonce, « Son équipe au round 2 » et ses silhouettes à 48 px avec étoiles. | Fermée par défaut ; s'ouvre au clic, ou **automatiquement à l'entrée de chaque acte**, puis se replie au premier geste du joueur. Source : `RunEngine.PreviewRival` (rival.md §7.1). |
| **Rail de synergies** | 16, 80 → 80, ~290 | Pastilles de 64 × 64 : icône (×3), « compte/seuil » (16 px), trois pastilles de palier. Bord bronze, argent ou or selon le palier atteint ; grisé si le premier seuil n'est pas atteint. | Aucune boîte autour du rail, aucun titre. **Fiche** au survol / à l'appui long, ancrée à la pastille (`…-tiroirs.png`), sans recouvrir l'étal ni Prêt. Plus d'ascenseur : le rail défile seulement au-delà de 7 pastilles. |
| **Réserve** | 92, 76 → 232, 512 | Banc (unités) et Malle (objets) **regroupés** : deux colonnes de 6 cases de 56 px, en-têtes en icônes (« 1/6 », « 2/6 »). Cases vides en filigrane, cases occupées avec cadre cyan. | Plus de titres en mots, plus de graine ni de Recommencer. Le glisser Malle → unité du plateau reste possible (la fiche d'équipement ne masque plus rien, §3.3). Repliable sous 1180 px de large (§5.3). |
| **Plateau** | 252, 76 → 1030, 600 | Aucun panneau permanent. | Bandeaux et fiches transitoires uniquement. Le décor respire sur toute la largeur. |
| **Actions d'étal** | 16, 616 → 176, 712 | Deux boutons de 160 × 44 : Relancer (dé) et Rang 2 (flèche), avec puce de prix en Lueurs. | Libellé complet (« Agrandir l'avant-poste ») en info-bulle. Griser si l'or manque. |
| **Étal** | 184, 616 → 1036, 712 | 5 cartes de 164 × 96, voir §3.2. | 96 px de haut au lieu de 118. |
| **Équipe et Prêt** | 1048, 586 → 1264, 712 | Plaque « Équipe 4/5 » (16 px) avec pastilles de place (or occupée, cyan libre, fer verrouillée). **Prêt** : bouton primaire or de 216 × 82, « Prêt » en 32 px, ligne « 1 place libre » (avertissement) tant qu'il reste une place. | Le plus grand objet de l'écran. Les étapes « Achète > Place-la > Prêt » disparaissent : l'état du bouton Prêt et Peikko suffisent. |

**Vente.** Le bouton permanent « Glisse ici pour vendre » disparaît : pendant le glisser d'une unité ou d'un objet, **tout l'étal passe en rouge** avec « Vendre +N » et la vente différée de 3 s existante (#039) est conservée. Sur mobile, le même geste, ou « Vendre » dans la fiche de l'unité.

### 3.2 Carte d'étal compacte (164 × 96)

Inspirée des cartes de Hearthstone et de Backpack Battles : **le portrait et le prix font la carte**.

- Ruban de rareté de 24 px (teinte du kit) avec le **nom en 16 px** ; la rareté est aussi donnée par le **nombre de losanges** (1 à 5), pas par la teinte seule.
- Fenêtre de portrait de 60 px (tête du sprite ×2). Trois pastilles en coin : exemplaires déjà possédés vers la fusion.
- Ligne A : pictogramme de synergie (avec **+1** s'il active ou fait monter un palier) et pictogramme de position (**»** avant, **«** arrière).
- Ligne B : cadenas (cible 28 px sur PC, agrandie sur mobile) et **prix en 24 px**.
- **Toute la carte est la cible d'achat** : clic (PC). Sur mobile : premier appui = la carte se lève et la fiche s'ouvre avec Acheter et Verrouiller (maquette mobile), deuxième appui sur Acheter = achat. Plus de deux boutons par carte.
- Détails retirés de la carte (disponibles dans la fiche) : espèce, nom de la rareté, nom de l'élément, mot « Avant » / « Arrière ».
- États : normale, survol (liseré or + fiche), trop cher (prix en rouge, carte à 60 %), verrouillée (cadenas fermé en or, liseré bleu).

### 3.3 Fiche d'équipement (remplace le tiroir de 232 px)

Une bulle de 280 × 160 posée **à côté de l'unité visée** (à gauche ou à droite, jamais sur la Malle ni sur les cases voisines), contenant : icône et nom de l'objet (16 px), effet en une ligne, comparaison avant → après sur 2 à 3 statistiques (vert = gain, rouge = perte, 16 px), deux boutons Confirmer / Annuler de 48 px. Le halo vert des porteurs possibles et le glisser restent. Non maquettée (à valider sur la maquette de préparation avant de la produire).

### 3.4 Combat

Maquette : `refonte-combat.png`. Principe : **le plateau seul**, trois petits groupes de commandes.

| Zone | Rectangle | Contenu |
|---|---|---|
| Haut gauche | 16, 8 → 256, 128 | Même plaque Round que la préparation, puis **plaque de l'acteur** (nom 16 px, barres de vie et de mana de 8 px). |
| Haut centre | identique à la préparation | Frise. L'unité qui agit est **remontée de 6 px** avec un liseré or ; « Ultime » est une **étiquette sous la vignette** (fin du chevauchement avec « dans 2 »). |
| Haut droite | 1216, 12 → 1264, 60 | Menu ≡ seul. Voile et Lueurs ne sont pas utiles en combat. |
| Bas gauche | 16, 664 → 440, 704 | **Journal sur une ligne** (« Tic 78 · Auron : Essence partagée »). Le texte flottant sur les unités est supprimé ; ce qui compte est dans les chiffres de dégâts et le journal. Le journal complet s'ouvre au clic. |
| Bas droite | 920, 656 → 1264, 704 | **Contrôle segmenté ×1 / ×2 / ×4** (le choix actif en or, chiffres en 24 px) puis **Passer** séparé (bouton bois, pictogramme « saut »). Plus de libellé « Vitesse ». |

### 3.5 Écrans de résultat, fin, bibliothèque

Inchangés à ce stade, sauf : fusionner les deux plaques de `06-fin` (la plaque de bilan devient une ligne « Voile perdu 1 · Lueurs +0 » sous le titre) et appliquer les trois tailles de texte.

## 4. Règles typographiques, marges et grille

### 4.1 Trois tailles, pas une de plus

Référence 1280 × 720. En 1080p les tailles sont multipliées par 1,5 (24, 36, 48), en 1440p par 2, comme aujourd'hui.

| Rôle | Taille | Usage |
|---|---|---|
| **Corps** | **16 px** | Tout : noms, étiquettes, journal, fiches, boutons, descriptions. Plancher absolu (24 px à 1080p, au-dessus des 18 px de `game-ui-ux`). |
| **Valeur** | **24 px** | Chiffres qui comptent (Lueurs, Voile, prix, vitesse, titres de fiche, « Round 1/22 »). |
| **Titre** | **32 px** | Prêt, bilans, titres de fenêtre. (40 px reste réservé au logo et aux Ultimes, #048.) |

- **Aucun texte sous 16 px**, même « discret » : la hiérarchie vient de la **couleur** (crème principal, or valeur, cyan information alliée, `#c9b8d6` secondaire, rose ennemi), pas de la taille.
- **Deux lignes de texte au plus par composant.** Un mot qu'une icône exprime déjà est supprimé (« Commune », « Avant », « Banc », « Malle », « Équipe » en tête de liste).
- **Contraste** : texte secondaire `#c9b8d6` sur `#1b2045` (≈ 8:1) ; l'information de jeu ne passe jamais par la couleur seule (losanges de rareté, forme des pictogrammes de position, motif de la barre de camp).
- **Chiffres (B1)** : à valider par Woody, **l'une de ces deux options** avant toute autre chose (décision #048 à amender) :
  - A. Garder Pixelify Sans pour les mots et utiliser pour **les chiffres** une police pixel plus nette (candidates sous licence OFL à comparer en jeu : Silkscreen, Tiny5, Jersey 10), avec 24 px minimum pour tout nombre de jeu ;
  - B. Changer de police pour tout le jeu.
  La comparaison se fait sur une page d'essai « 0123456789 / 2 5 8 » à 16, 24 et 32 px, rendue **dans Unity** (atlas SDF), pas seulement dans un éditeur d'image.
- Ombre portée `#1b1028` de 2 px, conservée. Pas de contour sur les 16 px.

### 4.2 Grille et marges

- **Unité de base 8 px** ; grille d'art de **2 px** (1 pixel d'art = 2 px écran en 720p, #048 et kit) : toute position et toute taille est un multiple de 2.
- **Écarts** : 4 px entre éléments liés (icône et texte), 8 px entre cases ou cartes d'un même groupe, 16 px entre groupes, 16 px de marge d'écran sur PC.
- **Tailles de composants** (720p) : pastille de synergie 64 × 64, case de réserve 56 × 56, vignette de frise 64 × 72, carte d'étal 164 × 96, bouton d'action 160 × 44, Prêt 216 × 82, bouton menu 48 × 48, hauteur de barre du haut 56 à 72.
- **Trois niveaux de cadre du kit** (`kit-interface.md`) : *case* (rail, slots, vignettes), *panneau* (fiches, tiroir Rival, cartes), *fenêtre* (modales uniquement). Seuls Prêt et la Lueur ont l'or plein.
- **Zones d'écran** (de l'extérieur vers le centre) : haut y 8 → 80 ; bas y 586 → 712 (≈ 126 px) ; bords gauche x 16 → 232 et droit x 964 → 1264 pour le rail et les tiroirs ; **centre jamais couvert en permanence**.
- **Ordre d'importance** (z et taille) : plateau > Prêt > étal > frise > rail > Réserve > ressources > Rival.

## 5. Formats et mobile paysage

### 5.1 Formats

- **16:9** (référence) : tout est ancré aux bords ; le centre (frise, plateau) garde sa position.
- **19,5:9 et plus larges** : l'espace ajouté s'ajoute **entre les groupes et le plateau**, jamais dans les groupes ; le décor est étiré par répétition. Le rail et la réserve restent collés au bord gauche **après la zone sûre** (encoche), Prêt et les ressources au bord droit.
- **16:10 et 4:3** (< 1180 px de large logique) : la Réserve se replie en un onglet (icône, compte) qui s'ouvre en tiroir ; le rail passe en icônes de 48 px.

### 5.2 Zone sûre

`Screen.safeArea` convertie en marges du panneau racine, recalculée au changement de taille ou d'orientation. Éléments critiques (Prêt, frise, ressources, menu, étal) **dans** la zone sûre ; le décor déborde. Encoche en paysage : jusqu'à ≈ 44 px à gauche et à droite, ≈ 16 px en bas.

### 5.3 Entrées

Souris et tactile dès le départ : survol et appui long donnent la même fiche ; glisser-déposer sur les deux ; clic droit = fiche sur PC. Manette hors périmètre pour l'instant, mais l'ordre de focus suit les zones (rail → réserve → étal → Prêt).

### 5.4 Mobile paysage : échelle propre, pas un zoom

Calcul : sur un téléphone de ≈ 67 mm de haut en paysage, une référence de 720 de haut donne 0,093 mm par px logique. Les cibles tactiles visent **≥ 7 mm** (44 à 48 dp), le texte **≥ 8 pt** (≈ 2,8 mm d'em). Il faut donc **un facteur d'échelle d'environ 2 par rapport au PC**.

- **Profil mobile du `PanelSettings`** : référence **780 × 360** (19,5:9 ; 640 × 360 en 16:9), soit 3 px écran par px logique en 1080p, **exactement comme le plateau** (1 px d'art = 3 px). Mêmes trois tailles de texte (16 / 24 / 32) mais dans cette référence : elles valent 2× celles du PC en proportion d'écran.
- **Cibles** ≥ 36 logiques (6,7 mm) tolérées, **40 visées** ; la maquette (`refonte-mobile-preparation.png`, dessinée à l'échelle ×2 : 1560 × 720) a des cases de 34 à 36, à passer à 40 en production.
- **Contenu réduit pour tenir** : frise avec le seul numéro, rail à 3 colonnes de pastilles de 76 × 88, Réserve en **grilles 3 × 2** (banc au-dessus de la malle), cartes d'étal **sans nom ni cadenas** (nom et verrou dans la fiche), Relancer et Rang en **pictogramme + prix**, Prêt de 232 × 140.
- **Geste d'achat** : premier appui sur une carte = elle se lève et la **fiche** s'ouvre avec **Acheter** (primaire) et **Verrouiller** ; deuxième appui sur Acheter = achat. Appui long sur n'importe quel objet = fiche. Glisser = placer ou vendre.
- **Plateau décalé** : l'étal mobile (140 px logiques de haut dans la maquette ×2) recouvre la dernière rangée de cases. En production, l'UI publie un rectangle libre (`BoardSafeRect`) et la caméra du plateau s'y cale **par décalage entier** (jamais de zoom fractionnaire, pixel perfect ×2 ou ×3).
- **Lisibilité** : en mobile, aucun texte de 16 px ne porte une information de décision ; les nombres de jeu sont à 24 px ou plus.

## 6. Découpage pour Codex (3 tâches)

Chaque tâche : branche `codex/<id>-<sujet>`, `TASKS.md` mis à jour, relecture croisée, captures 720p, 1080p, 20:9 et mobile (`-autoshot`) comparées aux maquettes, règles de `docs/QA/ui-debordements.md` rejouées. Aucune règle de jeu modifiée. Les identifiants sont à attribuer par le coordinateur.

**T1. Fondations : échelle, typographie, composants** (`codex/…-ui-fondations`, rôle ui-developer)
- Variables USS (couleurs du kit, écarts 4 / 8 / 16, trois tailles de texte) ; suppression des tailles hors 16 / 24 / 32 ; test statique qui échoue si le USS contient une autre `font-size`.
- Deux profils de `PanelSettings` (PC 1280 × 720, mobile 780 × 360), sélection selon la plate-forme et le DPI ; `SafeAreaPanel` ; `BoardSafeRect` exposé au plateau.
- Composants réutilisables (UXML + C#) : Pastille de synergie, Case de réserve, Puce de ressource, Bouton primaire et d'action, Tiroir repliable (Rival, fiches), Fiche ancrée sans débordement.
- Après décision de Woody sur B1 : police des chiffres, atlas SDF, page d'essai.
- Dépendances : assets du **lot 2** du kit (`art-director`) : carte compacte, pastilles de synergie, pictogrammes dé, flèche, cadenas, « » / « », avertissement. Les bitmaps de `build_mockups.py` servent de gabarit.
- Critère : une scène d'essai montre tous les composants aux deux profils ; aucune capture de jeu n'est encore changée.

**T2. Préparation refondue (PC)** (après T1)
- Barre du haut (plaque Round, frise 64 × 72, ressources, menu) ; menu avec graine, Recommencer (confirmation), options.
- Rail de synergies et fiche ancrée ; Réserve unifiée ; étal compact (carte entière cliquable, cadenas, prix) et colonne Relancer / Rang ; Prêt et plaque Équipe ; Rival en pastille dépliable ; suppression des étapes, de la colonne de droite, du bouton « vendre » (vente = glisser sur l'étal) ; nouvelle fiche d'équipement en bulle.
- Critères : couverture des panneaux ≤ 30 % ; tous les textes en 16 / 24 / 32 ; aucune superposition (liste de `ui-debordements.md`) ; l'achat, la vente, la fusion, l'équipement et le Rival fonctionnent comme avant (tests EditMode de présentation existants verts).

**T3. Combat refondu et profil mobile** (après T2)
- HUD de combat : plaque de l'acteur, frise avec ultime sous la vignette, journal sur une ligne, contrôle segmenté ×1 / ×2 / ×4 et Passer ; suppression du texte flottant.
- Profil mobile : mises en page §5.4, geste « appui pour la fiche, deuxième appui pour acheter », appui long, `BoardSafeRect` et décalage entier de la caméra, zones sûres.
- Critères : à 2340 × 1080, 2400 × 1080 et 1920 × 1080, aucune cible tactile sous 36 logiques, aucune coupure par l'encoche ; les 7 captures `-autoshot` principales produites en 720p, 1080p et mobile.

Risques : l'atlas de chiffres (B1) peut décaler les largeurs de texte (vérifier les noms longs : « Haraald Féfroi ») ; l'élévation de la carte sélectionnée sur mobile demande de la place au-dessus de l'étal ; le décalage de la caméra du plateau touche `PrototypeBoard` (domaine Gameplay/UI partagé : le dire dans `TASKS.md`).

## 7. Décisions à prendre par Woody

1. **Chiffres (B1)** : option A (police des chiffres séparée) ou B (nouvelle police). Obligatoire avant T1.
2. **Menu ≡** : graine, Recommencer et options sortent de l'écran de préparation. D'accord ?
3. **Étapes « Achète > Place-la > Prêt »** : supprimées en faveur de l'état du bouton Prêt et de Peikko. D'accord ?
4. **Mobile à l'échelle ×2 (référence 780 × 360)** : contenu réduit et geste en deux appuis, à valider avant T3.

À noter dans `docs/DECISIONS.md` après ces réponses (amendement de #048 pour les chiffres, décision d'échelle mobile). Les propositions d'assets sont à transmettre à `art-director` (lot 2).

## 8. Reproduire les maquettes

```
py -3 docs/sources/art/ui-refonte/build_mockups.py
```

Le script (Pillow, numpy) lit les captures du dossier `avant/`, recompose un décor propre (`base-preparation.png`, `base-combat.png`) et redessine les panneaux sur la grille d'art de 2 px aux couleurs du kit. Les anneaux de la dernière rangée, coupés par l'étal dans la capture d'origine, sont recopiés de la rangée au-dessus. Les maquettes montrent le principe de mise en page, pas le rendu final : cadres simplifiés, pictogrammes de cartes et de position dessinés en bitmap provisoire.
