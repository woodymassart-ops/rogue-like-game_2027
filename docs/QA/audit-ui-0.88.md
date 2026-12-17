# Dernier Rempart — Audit UI/UX et ergonomie 0.88

**Verdict — À corriger avant la prochaine passe de finition de la démo.**

| Information | Valeur |
|---|---|
| Version examinée | 0.88.0 |
| Référence Git | `main` · `1c01c57` |
| Périmètre | Parcours joueur, interfaces, ergonomie, accessibilité et onboarding |
| Supports | PC souris, clavier et tactile visé |
| Résolutions | Captures 1920 × 1080, analyse du dimensionnement 1280 × 720 et mobile |
| Méthode | 14 captures, lecture du code C#, des styles USS et des textes |
| Intervention | Lecture seule, aucun fichier modifié |
| Hors périmètre | Travaux #167 et #168 déjà confiés à un autre agent |

Les observations visuelles concernent les captures fournies. Les comportements supplémentaires sont identifiés par lecture du code. Les risques de débordement à 720p et sur mobile restent à confirmer par des captures Unity dans ces configurations. Aucun playtest interactif ni test matériel n'a été effectué.

---

## 1. Synthèse pour Woody

### Pourquoi l'interface paraît extrêmement lourde

Le jeu possède déjà une identité graphique reconnaissable. Le manoir, les personnages, les cadres dorés et la palette nocturne fonctionnent bien ensemble. Le principal problème vient de la quantité d'informations qui réclament simultanément l'attention du joueur.

Sur l'écran de préparation, le joueur doit comprendre son argent, sa vie, son niveau, son rang, ses unités, ses synergies, ses possibilités de fusion, son adversaire, la prochaine salle et ses possibilités d'achat avant même d'avoir effectué sa première action.

L'interface donne presque la même importance à chacune de ces informations.

La préparation concentre cinq difficultés.

1. **Trop d'informations permanentes.** Certaines données utiles à une décision ponctuelle occupent de la place pendant tout le round.
2. **Trop de cadres et de couleurs concurrentes.** Les contours dorés, les fonds colorés, les pictogrammes et les textes jaunes se disputent le regard.
3. **Une hiérarchie insuffisante.** Les informations indispensables et les explications avancées sont souvent présentées au même niveau.
4. **Des actions difficiles à deviner.** Un joueur qui découvre le jeu ne sait pas toujours ce qu'il peut cliquer, ce qu'il possède ou ce qui va changer après son clic.
5. **Une accumulation de fonctionnalités dans les mêmes fenêtres.** Le Domaine, les options et les résultats affichent progressivement davantage de systèmes sans réorganisation suffisante du contenu.

Le chantier #167 devrait déjà améliorer sensiblement la respiration du plateau. Les recommandations suivantes complètent ce travail.

### Les dix améliorations prioritaires

| Priorité | Amélioration | Impact | Effort |
|---|---|---|---|
| 1 | Simplifier les six cartes de boutique | Fort | M |
| 2 | Clarifier les achats, les verrouillages et la montée de rang | Fort | M |
| 3 | Séparer visuellement les actions principales, secondaires et les informations | Fort | M |
| 4 | Corriger le dimensionnement, les textes et les débordements à 720p | Fort | L |
| 5 | Simplifier le parcours de sélection du héros et de la difficulté | Fort | M |
| 6 | Regrouper les avertissements avant combat | Fort | S |
| 7 | Unifier les choix de portes et la carte | Fort | M |
| 8 | Réduire les chevauchements pendant le combat | Fort | M |
| 9 | Simplifier les résultats et clarifier les récompenses | Fort | M |
| 10 | Réorganiser l'arbre de talents et la navigation du Domaine | Fort | M |

### Ce qu'il faut conserver

- La direction artistique du manoir et ses variations d'ambiance.
- Les silhouettes et les animations des unités.
- La boutique horizontale à six offres.
- La séparation spatiale des alliés et des ennemis.
- Le positionnement général du bouton de lancement du combat.
- Les illustrations de salles sur la carte.
- Les statistiques détaillées disponibles après un combat.
- Les aperçus des talents et leurs icônes existantes.
- La possibilité de copier le code coopératif et son épellation.
- Les réglages d'accessibilité déjà présents.

Une première amélioration importante est réalisable sans nouvelle production graphique.

---

## 2. Grille de gravité et d'effort

### Gravité

| Niveau | Définition |
|---|---|
| **Bloquant** | Empêche de terminer une action essentielle, rend une commande inaccessible ou provoque une perte involontaire importante. |
| **Fort** | Provoque régulièrement une incompréhension, une erreur, une surcharge ou une friction dans la boucle principale. |
| **Moyen** | Dégrade le confort, ralentit une décision ou complique l'apprentissage. |
| **Faible** | Défaut de finition ou de cohérence avec un impact limité. |

### Effort

| Taille | Estimation relative |
|---|---|
| **S** | Correction locale de texte, de style, d'état ou de comportement. |
| **M** | Réorganisation d'un composant ou d'un écran avec plusieurs états à vérifier. |
| **L** | Modification transversale impliquant plusieurs écrans, résolutions ou modes d'interaction. |

Aucun blocage absolu n'est démontré par les captures fournies. Les problèmes de visibilité potentiellement bloquants sur petits écrans sont signalés comme risques à reproduire.

---

## 3. Problèmes transversaux

### 3.1. Lisibilité et dimensionnement

Le dimensionnement actuel mérite une attention particulière.

`SafeAreaPanel.cs` établit une référence de 1280 × 720 sur ordinateur et de 780 × 360 en mode compact. `PrototypeTheme.cs` applique ensuite son propre calcul d'échelle. La page PC utilise une surface fixe de 1256 × 704 dans `Prototype.uss`.

À 100 % et sur un écran 16:9 sans restriction de zone sûre, les tailles nominales donnent approximativement les valeurs suivantes.

| Élément | Déclaration USS | 720p | 1080p |
|---|---:|---:|---:|
| Texte courant | 16 px | 16 px | 24 px |
| Valeur importante | 24 px | 24 px | 36 px |
| Compteur de boutique | 13 px | 13 px | 19,5 px |
| Indication de round sur la carte | 11 px | 11 px | 16,5 px |
| Libellé de position sur la carte | 12 px | 12 px | 18 px |
| État de palier de talent | 14 px | 14 px | 21 px |

Ces chiffres décrivent la taille nominale des styles. La hauteur réellement occupée par les glyphes dépend de la police.

La police pixel art rend les petits textes particulièrement sensibles à la taille et au contraste.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| G01 | Fort | M | **Les petits caractères restent nombreux.** Les compteurs de réserve, les paliers, certains marqueurs de carte et certaines aides utilisent 11 à 14 px. Viser 16 px pour les informations nécessaires à une décision sur PC, réserver 14 px aux indications secondaires et supprimer les textes décisionnels inférieurs à cette taille. `Prototype.uss`, notamment `.fusionCount`, `.mapRoundEdge`, `.pawnLabel`, `.treeTierStatus`. |
| G02 | Fort | L | **Le réglage de taille de l'interface promet davantage que le plateau ne peut afficher.** Dans `PrototypeTheme.cs:249`, l'échelle est plafonnée par `available * 1280 / 1256`. Sur un écran 16:9 standard, le gain maximal du plateau est d'environ 1,9 %, même si le réglage atteint 125 %. Introduire un agencement adapté aux grandes tailles ou indiquer explicitement les limites du réglage selon l'écran. |
| G03 | Fort | M | **La taille du texte ne s'applique pas uniformément.** Les classes `.largeText` et `.largestText` modifient les variables globales, mais beaucoup de composants conservent une taille explicite. Remplacer les tailles fixes des contenus importants par des variables typographiques compatibles avec ces classes. `PrototypeOptions.cs:81-82`, `Prototype.uss`, `PrototypeCamp.cs`. |
| G04 | Fort | M | **Les fenêtres fixes peuvent devenir insuffisantes.** `.page.home`, `.menu` et certaines fenêtres ont une hauteur imposée. `KitWindow()` ajoute automatiquement un défilement en mode mobile seulement. Prévoir un corps défilant lorsque le contenu dépasse la hauteur disponible sur PC, avec actions essentielles toujours accessibles. `PrototypeGameController.cs:261-273`, `Prototype.uss`. |
| G05 | Moyen | S | **Le contraste dépend excessivement du décor.** Les cadres transparents devant les bougies et les fenêtres lumineuses dégradent certaines informations. Augmenter l'opacité du fond des données importantes et conserver davantage de transparence sur les zones décoratives. `Prototype.uss`, `.rail`, `.roundPlate`, `.rivalBody`, `.campDrawer`. |

### 3.2. Hiérarchie des boutons

Aujourd'hui, le jeu emploie fréquemment un bouton encadré pour représenter une action importante, une commande secondaire, un réglage, une sélection ou une information.

La multiplication de ces cadres contribue beaucoup à la sensation de lourdeur.

**Hiérarchie recommandée**

| Fonction | Traitement proposé |
|---|---|
| Action principale | Fond doré plein, texte sombre, une seule action dominante par zone de décision |
| Action secondaire | Fond sombre, contour discret |
| Navigation | Texte clair, cadre fin, taille constante |
| Sélection active | Coche ou marqueur explicite, fond distinct |
| Information | Texte ou icône sur fond uniforme, sans apparence de bouton |
| Action destructive | Libellé explicite et confirmation contextualisée |
| Action indisponible | État visuel atténué, raison consultable |
| Focus clavier | Contour cyan indépendant de l'état sélectionné |

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| G06 | Fort | M | **Presque tous les boutons ont une présence graphique importante.** Créer des variantes USS partagées pour les actions principales, secondaires, discrètes et destructives. Réduire l'épaisseur et la luminosité des cadres des commandes secondaires. `Prototype.uss`, `PrototypeGameController.Click()`. |
| G07 | Moyen | M | **Le focus peut concurrencer l'action principale.** Les captures des résultats et de la victoire montrent respectivement le journal et la copie des informations avec le contour cyan. Définir explicitement le focus initial des écrans et le restaurer sur la commande d'origine après fermeture d'une fenêtre. `PrototypeTheme.FocusFirst()`, `PrototypeCombatView.cs`, `PrototypeCamp.cs`. |
| G08 | Moyen | M | **Les boutons indisponibles n'expliquent pas toujours leur état.** Ajouter une raison courte au focus, au survol ou à la sélection tactile. Exemples possibles, « Il manque 2 lueurs », « Débloqué après 3 parties », « Malle pleine ». `PrototypeGameController.cs`, `PrototypeCamp.cs`, `PrototypeMap.cs`. |
| G09 | Moyen | S | **Des formulations techniques sont dispersées dans le code.** Centraliser les nouveaux libellés, confirmations et retours d'action dans `UiText.cs`. Employer le même vocabulaire dans les boutons, tutoriels et messages d'erreur. |

### 3.3. Accessibilité et tactile

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| G10 | Fort | M | **Certaines commandes sont petites ou très proches.** Le cadenas PC mesure 30 × 28 unités et la fermeture de fiche 32 unités de largeur. Vérifier également les variantes tactiles et les commandes des fenêtres épinglées. Viser une cible tactile d'au moins 44 × 44 unités logiques compactes, quitte à agrandir uniquement la zone interactive. `Prototype.uss`, `.padlock`, `.unitClose`, `.compactHud`. |
| G11 | Fort | M | **Certaines distinctions reposent trop sur la couleur.** Les raretés, familles, chemins disponibles et états sélectionnés doivent conserver une différence de forme, de symbole ou de libellé. Réutiliser les coches, losanges, cadenas et glyphes existants. `PrototypeSynergies.cs`, `PrototypeMap.cs`, `PrototypeGameController.Shop()`. |
| G12 | Moyen | M | **Les informations accessibles principalement au survol sont mal adaptées au tactile.** Assurer un accès par pression ou focus aux explications des ressources, rangs, bonus et restrictions. Réutiliser les mécanismes de prévisualisation existants. `PrototypeTheme.cs`, `PrototypeInteraction.cs`, `PrototypeCamp.cs`. |
| G13 | Moyen | M | **L'ordre de navigation doit rester stable après reconstruction.** Plusieurs interfaces vident puis reconstruisent leur contenu. Conserver l'identité de la commande sélectionnée et le défilement utile. `PrototypeCamp.cs`, `PrototypeOnline.cs`, `PrototypeOptions.cs`. |

**Objectif de validation proposé**

- Contraste du texte courant d'au moins 4,5:1 sur son fond effectif.
- Contraste d'au moins 3:1 pour les grands textes et les indicateurs essentiels.
- Toutes les décisions importantes compréhensibles sans distinction rouge/vert.
- Toutes les commandes essentielles utilisables sans survol.
- Aucun texte indispensable coupé à 720p, y compris avec la taille de texte maximale.

---

## 4. Audit du parcours joueur

## 4.1. Écran titre

**Capture** `01-titre.png`

L'écran est accueillant et le décor remplit bien son rôle. Le titre reste lisible et le bouton principal ressort immédiatement.

La difficulté vient de la quantité de choix présentés dès le lancement. Un nouveau joueur rencontre huit boutons avant de connaître le fonctionnement du jeu. Une sauvegarde ajoute également une commande de reprise.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| T01 | Fort | S | **Le mode solo est implicite.** « Entrer dans le Manoir » mène au parcours solo, alors que les autres modes mentionnent explicitement le nombre de joueurs. Employer « Jouer en solo » ou « Entrer en solo ». Conserver l'univers du manoir dans le titre et le décor. `UiText.cs`, `ui.title.play`, `PrototypeTheme.TitleScreen.Show()`. |
| T02 | Moyen | M | **Les modes de jeu et les fonctions secondaires ont presque le même poids.** Organiser le menu en trois groupes visuels, jouer, progression et services. Conserver l'accès direct aux deux modes coopératifs. `PrototypeTheme.cs:396-441`, `Prototype.uss`, `.home`, `.menu`. |
| T03 | Moyen | S | **« Graine du jour · UTC » utilise un vocabulaire technique.** Afficher « Défi du jour » et expliquer la graine et le renouvellement UTC dans une indication secondaire. `PrototypeTheme.TitleScreen.Show()`, `UiText.cs`. |
| T04 | Moyen | S | **« Revoir le tutoriel » suppose qu'il a déjà été suivi.** Utiliser « Tutoriel » avant la première complétion, puis « Revoir le tutoriel ». Exploiter `TutorialKey`. `PrototypeTheme.cs`, `PrototypeGameController.cs`, `UiText.cs`. |
| T05 | Fort | M | **La présence d'une sauvegarde augmente la hauteur nécessaire.** Tester la configuration avec « Continuer », les deux coopérations et la taille de texte à 125 %. Adapter les espacements ou rendre le corps défilant si nécessaire. Préserver la confirmation de remplacement de sauvegarde existante. `PrototypeTheme.cs:399-427`, `Prototype.uss`. |

### Organisation proposée

```text
              DERNIER REMPART

              [ Continuer ]         si sauvegarde

              [ Jouer en solo ]
              [ Coop locale   ]
              [ Coop en ligne ]

        [ Domaine ]   [ Défi du jour ]

          Tutoriel     Options     Quitter
```

L'objectif est de permettre au joueur d'identifier son mode de jeu immédiatement, sans ajouter une fenêtre intermédiaire.

---

## 4.2. Choix du héros et de la difficulté

**Source** `PrototypeCamp.cs`, `HeroSelector()` et branche `CampPlace.Gate` de `CampOffers()`.

Le portail de sélection n'est pas visible dans les captures jointes. Les observations suivantes reposent sur le code.

La sélection rassemble actuellement les héros, leurs conditions de disponibilité, leur spécialité, la Menace, les contraintes de difficulté, le multiplicateur de score, la Découverte et le départ.

En duo, deux sélections de héros s'ajoutent à ce contenu.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| H01 | Fort | M | **Trop de décisions sont présentées avant la première partie.** Structurer l'écran autour du héros sélectionné, de la difficulté actuelle et du bouton de départ. Présenter les règles détaillées de Menace dans une section dépliable. `PrototypeCamp.cs:729-735, 897-933`. |
| H02 | Fort | M | **Les conditions de déblocage concernent uniquement le premier héros indisponible rencontré par la boucle.** Permettre de consulter chaque héros verrouillé et d'afficher ses propres conditions, sans pouvoir le sélectionner pour partir. `PrototypeCamp.HeroSelector()`, lignes 644-694. |
| H03 | Fort | M | **Les boutons de héros et de difficulté utilisent le même style principal que le départ.** Réserver le fond doré dominant à « Partir ». Employer une coche, un cadre et un état sélectionné pour le héros et la Menace. `PrototypeCamp.cs`, `Prototype.uss`. |
| H04 | Fort | M | **Le sélecteur duo peut rendre la comparaison difficile.** Afficher un en-tête persistant J1 et J2 avec le nom et la spécialité de chacun. Expliquer pourquoi le héros déjà pris par J1 est indisponible pour J2. `PrototypeCamp.HeroSelector()`. |
| H05 | Moyen | S | **Les portraits disparaissent en mode étroit et dans le sélecteur en ligne.** Préserver un petit portrait du héros sélectionné au minimum. Les textures et le chargement existent déjà. `PrototypeCamp.cs:650-678`. |
| H06 | Moyen | M | **La reconstruction du panneau peut renvoyer le focus au premier bouton.** Après un changement de héros ou de difficulté, restaurer le focus sur la sélection et conserver la position de défilement. `PrototypeCamp.cs:408-422`. |
| H07 | Moyen | S | **Les six niveaux de Menace exigent une lecture importante.** Présenter d'abord « Menace 0 · Découverte » ou le niveau courant avec ses contraintes actives. Conserver la liste complète disponible sur demande. `PrototypeCamp.cs:901-925`, `UiText.cs`. |

### Critère ergonomique

Un joueur satisfait du héros et de la difficulté proposés doit pouvoir commencer en deux actions depuis le titre, hors confirmation de remplacement d'une sauvegarde.

1. Jouer en solo.
2. Partir.

---

## 4.3. Préparation et HUD

**Captures** `02-preparation.png`, `145-boutique.png`.

Il s'agit de l'écran à traiter en priorité. Il concentre la majorité des décisions répétées au cours d'une partie.

Les modifications déjà prévues dans #167 ne sont pas reprises ici.

### A. Informations de round et ressources

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| P01 | Fort | M | **Le niveau, le rang et la capacité semblent appartenir au même système.** Le joueur voit simultanément « Niv. 1 », « Rang 1 » et « Équipe 0/2 ». Nommer explicitement « Héros niv. 1 » et présenter l'amélioration de rang par son effet sur la capacité. `PrototypeGameController.Header()`, `UpdateHud()`, `Shop()`, `PrototypeRoles.TeamLine()`. |
| P02 | Fort | S | **Le héros est visible alors que l'équipe indique 0/2.** Ce comportement peut donner l'impression d'un compteur incorrect. Employer « Recrues 0/2 » si le héros est effectivement hors capacité et préciser la règle dans l'aide. `PrototypeRoles.TeamLine()`, `UiText.cs`. |
| P03 | Moyen | M | **Les ressources sont présentées dans de grands cadres qui ressemblent à des boutons.** Regrouper le Voile et les lueurs dans une barre de ressources plus compacte, avec leurs symboles et une aide explicite. Garder la carte et le menu visuellement distincts. `PrototypeGameController.Header()`, `Prototype.uss`, `.resources`. |
| P04 | Moyen | S | **Le texte « Ici · Combat · Ensuite · Mystère » est petit et passe derrière d'autres priorités.** Afficher une formulation courte avec une flèche et une distinction forte entre la salle courante et la suivante. Exemple « Combat → Mystère ». `PrototypeGameController.Banner()`, `UiText.cs`. |
| P05 | Fort | S | **« Combattre · Combat » est redondant.** Afficher « Combattre » pour un combat standard, « Affronter le boss » ou « Affronter l'élite » dans les cas particuliers. `PrototypeVisits.cs:52`, `VisitFlow.ActionLabel()`. |
| P06 | Fort | S | **Le bouton de combat peut demander trois appuis successifs.** `PressReady()` traite séparément les places libres avec unité sur le banc et la relique non portée. Regrouper les deux avertissements et proposer une seule confirmation « Combattre quand même ». `PrototypeRoles.cs:189-218`, `UiText.cs`. |
| P07 | Moyen | M | **Les places libres sont signalées à plusieurs endroits.** Le compteur d'équipe et le bouton de combat répètent une partie de l'information. Conserver le compteur comme référence permanente. Réserver le message sur le bouton aux situations où une action concrète est possible. `PrototypeGameController.cs:748-756`. |

### B. Synergies et lecture du plateau

**Capture** `02g-synergies.png`.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| P08 | Fort | M | **Les synergies inactives peuvent devenir presque illisibles.** `.rail` a une opacité de 0,78 et `.tier0` de 0,74. Leur combinaison réduit fortement la visibilité devant les bougies. Employer un fond stable et atténuer uniquement l'ornementation des paliers inactifs. `Prototype.uss:746-763`. |
| P09 | Fort | M | **La colonne peut contenir plus de familles que sa hauteur visible.** Le défilement existe avec une barre masquée. Ajouter un indicateur de contenu restant, conserver les familles actives en tête et indiquer les paliers proches. `PrototypeSynergies.cs:146`, `.rail`, `.railBadge`. |
| P10 | Moyen | M | **Le détail d'une synergie mobilise une grande surface pour afficher tous les paliers.** Mettre en avant l'effet actif et le prochain palier, puis les effets ultérieurs en texte secondaire. Regrouper en bas les règles générales de comptage. `PrototypeSynergies.cs`, `SynergyView.cs`. |
| P11 | Fort | S | **« Terre 3/4 » suivi de deux noms comptabilisés peut sembler contradictoire.** Afficher une décomposition compréhensible telle que « 2 unités + 1 pierre » lorsque les données le permettent. `PrototypeSynergies.cs`, `SynergyView.cs`, `UiText.cs`. |
| P12 | Moyen | M | **Les marqueurs de terrain à côté des unités sont difficiles à associer à leur effet.** Uniformiser leur ancrage près du socle, renforcer leur fond et permettre une explication au focus ou à la pression. `PrototypeBoard.cs`, `PrototypeTheme.cs`, `Prototype.uss`, `.terrainTipIcon`. |

---

## 4.4. Boutique et fiche d'unité

**Captures** `145-boutique.png`, `02b-info-unite.png`.

### A. Boutique

Chaque carte présente actuellement plusieurs informations concurrentes.

- Nom.
- Portrait.
- Couleur de rareté.
- Losanges.
- Famille ou familles.
- Portée.
- Bonus de synergie potentiel.
- Prix.
- Verrouillage.
- Nombre de copies.
- Réserve.
- Certaines informations supplémentaires de fusion ou d'allié.

À six offres simultanées, le joueur doit analyser plusieurs dizaines de petits signaux graphiques.

La boutique gagnerait à être organisée autour de trois questions.

1. Quelle unité vais-je obtenir ?
2. Combien coûte-t-elle ?
3. Est-ce qu'elle améliore immédiatement mon équipe ?

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| B01 | Fort | M | **Les cartes manquent de priorité interne.** Agrandir visuellement le portrait et le prix, conserver le nom et un marqueur d'amélioration pertinent. Déplacer les détails de réserve et les informations avancées vers la fiche ou un état de détail. `PrototypeGameController.Shop()`, `PrototypeFusion.OfferFusion()`, `Prototype.uss:803-838`. |
| B02 | Fort | S | **Les compteurs « 0/3 · Rés. 13 » sont répétés sur toutes les unités dès le premier round.** Afficher prioritairement la progression lorsque le joueur possède déjà une copie. Conserver systématiquement l'information de réserve dans la fiche. `PrototypeFusion.cs:71-87`. |
| B03 | Fort | M | **Le bouton « Rang 1 · 5 » ne décrit pas l'achat.** Employer « +1 place · 5 » lorsque l'amélioration augmente effectivement la capacité d'une place. Sinon afficher l'effet calculé du prochain rang. Garder le rang actuel dans le détail. `PrototypeGameController.cs:882-887`, `Preparation.cs`, `UiText.cs`. |
| B04 | Fort | M | **Le cadenas est difficile à distinguer d'une autre commande d'inventaire.** Le placer dans un coin constant, distinguer nettement les états verrouillé et déverrouillé, ajouter un retour « Conservée à la prochaine relance ». Vérifier que son activation ne déclenche jamais un achat. `PrototypeGameController.cs:970-977`, `.padlock`, `.offer.pinned`. |
| B05 | Fort | M | **Un refus d'achat ne doit pas obliger à chercher une explication.** Présenter immédiatement la raison près de la carte concernée. Exemples « Il manque 2 lueurs », « Banc plein ». Réutiliser les erreurs calculées par `Preparation.Purchase()` et `Preparation.Error()`. `PrototypeGameController.Shop()`. |
| B06 | Moyen | S | **Les couleurs de rareté sont très présentes, même pour les offres ordinaires.** Réduire la hauteur ou la saturation des rubans et garder les losanges comme second signal. Préserver une distinction nette pour les raretés importantes. `Prototype.uss`, `.market .offer .ribbon`, `.diamonds`. |
| B07 | Fort | M | **La conséquence d'un achat n'est pas suffisamment expliquée avant validation.** Mettre en évidence les effets immédiats utiles, par exemple « Fusion 2★ », « Active Terre 2 » ou « Copie alliée ». Prioriser une seule indication principale dans la carte et détailler les autres dans l'aperçu. `PrototypeFusion.cs`, `PrototypeSynergies.cs`, `PrototypeGameController.Shop()`. |
| B08 | Moyen | M | **La relance peut être difficile à comprendre quand toutes les offres sont verrouillées.** Afficher la raison quand elle est indisponible et conserver l'état des cadenas clairement visible après une relance. `Preparation.Refresh()`, `PrototypeGameController.Shop()`. |

### Maquette fonctionnelle proposée

```text
┌─────────────────────┐
│ Harpie           ◇  │
│                     │
│  Portrait    ☀  ➶   │
│              ◆ 1    │
│                     │
│  Fusion 2★       🔒 │
└─────────────────────┘
```

Les symboles de cette maquette sont indicatifs. L'implémentation doit réutiliser les glyphes existants du projet.

### B. Fiche d'unité

La capture de la Harpie montre une fiche d'environ 900 × 710 pixels à 1080p. Elle occupe presque la moitié de la largeur de l'écran et couvre une grande partie des alliés.

Une partie importante du contenu est pertinente. La difficulté vient de sa présentation uniforme et du manque de regroupement.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| B09 | Fort | M | **La fiche répète des catégories proches.** Le type, les familles, la rareté, la position, les synergies et les combinaisons occupent plusieurs lignes avant les capacités. Regrouper l'identité et les familles en tête, puis les caractéristiques et les trois compétences. Réserver les combinaisons et Éveils à une section détaillée. `PrototypeTheme.cs`, construction des détails d'unité, `PrototypeUnitBubble.cs`, `Prototype.uss`, `.tip`. |
| B10 | Fort | S | **Le bouton d'achat contient surtout une icône et un chiffre.** Afficher « Acheter · 1 » ou « Acheter » accompagné du prix lorsque la largeur le permet. Présenter une raison si l'achat est indisponible. `.unitBuy`, `.unitBuyCost`, `PrototypeGameController.Shop()`. |
| B11 | Moyen | M | **Le rapport entre les caractéristiques et les effets pourrait être plus direct.** Mettre les nombres essentiels en évidence et raccourcir les formulations. Exemple « Serre affûtée — 5 dégâts à l'ennemi le plus proche ». `UiText.cs`, `PrototypeTheme.cs`. |
| B12 | Moyen | S | **La fermeture est petite par rapport à la surface de la fiche.** Augmenter la zone interactive de la croix, conserver Échap et une fermeture accessible au tactile. `Prototype.uss:686-690`, `PrototypeUnitBubble.cs`. |

---

## 4.5. Carte et choix des portes

**Captures** `13-portes.png`, `22-carte.png`.

La carte complète est l'un des écrans les plus intéressants visuellement. Le chemin entre les salles est compréhensible et le panneau d'illustration donne une bonne projection de la prochaine rencontre.

La difficulté vient de la coexistence de deux représentations de la même décision.

Dans le panneau Rival, le joueur voit les portes et les compositions ennemies. Sur la carte, il retrouve un autre mode de sélection, d'autres informations et une confirmation.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| C01 | Fort | M | **Les deux interfaces de choix n'ont pas le même comportement.** La sélection d'une porte Marchand dans le panneau Rival ouvre la carte après l'envoi du choix. D'autres portes peuvent être sélectionnées directement. Uniformiser le retour d'action. Expliquer si une salle est sélectionnée, proposée ou confirmée. `PrototypeCombatView.cs:317-352`, `PrototypeMap.cs:1297-1340`. |
| C02 | Fort | M | **Le panneau Rival couvre les ennemis que le joueur souhaite comparer.** Réduire sa largeur utile, aligner les compositions et employer des portraits de taille constante. Éviter la disposition de quatre portraits puis un portrait isolé lorsque l'espace permet une meilleure répartition. `PrototypeCombatView.cs`, `.rivalBody`, styles des portes. |
| C03 | Fort | S | **« Confirmer » est trop générique.** Afficher la destination, par exemple « Choisir Marchand » ou « Confirmer Mystère ». En coop, distinguer « Proposer », « Confirmer » et « En attente de l’allié ». `PrototypeMap.cs:1302,1558-1570`, `UiText.cs`. |
| C04 | Fort | M | **« Acheter · 2 » ressemble à un achat immédiat.** Le code modifie d'abord une intention locale puis applique la commande à la confirmation. Employer « Prévoir l'achat · 2 » et « Achat prévu ✓ ». Afficher clairement l'objet et son coût à proximité de la commande. `PrototypeMap.cs:1301,1580-1592`. |
| C05 | Moyen | S | **La barre de défilement grise rompt la cohérence graphique.** Appliquer un style adapté au manoir avec un ascenseur visible et contrasté. Préserver sa largeur de manipulation, notamment au tactile. `Prototype.uss`, `.mapGraph`, styles du `ScrollView`. |
| C06 | Fort | M | **Les salles reposent fortement sur des pictogrammes parfois très proches.** Afficher le nom des destinations actuellement accessibles sous leur icône ou dans une étiquette au focus. Renforcer le marqueur de salle courante et la direction du parcours. `PrototypeMap.cs`, `.mapArt`, `.pawnLabel`, `.mapRoundEdge`. |
| C07 | Moyen | M | **Le panneau latéral mélange la destination, le héros, l'expérience et les récompenses.** Organiser les informations dans l'ordre de décision, salle choisie, effet de la salle, opposition, coût éventuel, puis progression du héros. `PrototypeMap.cs`, `.planPreview`, `.mapDetail`. |
| C08 | Moyen | S | **« Intérêt du duo 0/5 · Aucune variation » mobilise beaucoup d'espace dans son état neutre.** Présenter un indicateur compact et réserver l'explication complète aux changements ou à la consultation volontaire. `PrototypeMap.cs`, `PrototypeCombatView.cs`. |

### Objectif de parcours

| Situation | Parcours cible |
|---|---|
| Consultation de la carte | Ouvrir puis revenir |
| Choix d'une salle ordinaire | Sélectionner puis confirmer au maximum |
| Choix avec achat facultatif | Sélectionner, prévoir l'achat, confirmer |
| Coopération | Sélectionner, confirmer, voir immédiatement l'état de l'allié |

La sélection d'une destination ne doit jamais laisser planer un doute sur le moment où les lueurs seront dépensées.

---

## 4.6. Combat

**Capture** `04-combat.png`.

Le combat profite du retrait de la boutique. Le décor et les personnages retrouvent une place importante.

Le principal problème est maintenant la lisibilité de l'action. Certains personnages se recouvrent, les jauges sont fines et plusieurs messages se trouvent loin de l'endroit où se déroule l'événement.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| F01 | Fort | M | **Les silhouettes et les jauges se chevauchent.** Sur la capture, la Harpie recouvre une partie d'Aurun et les deux squelettes de droite se superposent. Décaler légèrement les indicateurs et les ancrer par rapport aux silhouettes visibles. Tester les files verticales complètes. `PrototypeCombatView.cs:482-535`, `PrototypeBoard.cs`. |
| F02 | Fort | M | **Les jauges de vie et de mana sont difficiles à suivre.** Renforcer leur fond sombre, conserver une hauteur minimale en pixels écran et différencier le bouclier par une superposition clairement identifiable. `PrototypeCombatView.cs`, `Gauge()`, `Fill()`, `Prototype.uss`. |
| F03 | Fort | M | **Le journal immédiat est tronqué.** La capture affiche « Instant 80 · Squelette archer −8 PV / Squele… ». Présenter un événement court et compréhensible, par exemple « Harpie → Archer · 8 dégâts ». Conserver les détails complets dans le journal consultable. `PrototypeCombatView.cs:112,546`, `CombatReplay.cs`, `.battleLog`. |
| F04 | Moyen | S | **« Instant 80 » expose une mesure interne.** Retirer ce préfixe du bandeau principal ou le remplacer par une information utile au joueur. Conserver l'horodatage dans le journal détaillé. `UiText.cs`, `ui.combat.tick`. |
| F05 | Fort | M | **La cible d'une capacité n'est pas toujours évidente.** Lors d'une action importante, signaler brièvement l'acteur et la cible par un contour ou une variation lumineuse des éléments existants. Limiter cet effet aux événements pertinents et respecter les animations réduites. `PrototypeCombatView.cs`, `PrototypeStrikes.cs`, `PrototypeAnimations.cs`. |
| F06 | Moyen | S | **La vitesse sélectionnée repose surtout sur le fond jaune.** Ajouter une marque de sélection ou un état visuellement enfoncé, préserver le focus distinct. `PrototypeCombatView.cs:30-56`, `Prototype.uss`. |
| F07 | Moyen | S | **« Passer » peut être interprété comme abandonner le combat.** Employer « Voir le résultat » en solo et une formulation indiquant la demande de passage en coop. Préserver la logique de consentement existante. `UiText.cs`, `PrototypeCombatView.cs:24-56`. |

### Recommandation de lecture du combat

Le joueur doit pouvoir répondre en un regard à trois questions.

- Qui vient d'agir ?
- Quelle unité a été touchée ?
- Quel effet a été produit ?

Les détails de résolution restent disponibles dans le journal.

---

## 4.7. Résultat de combat et récompenses

**Capture** `05-resultat.png`.

Le tableau de statistiques est utile et l'organisation générale est bonne. La fenêtre pourrait cependant être plus directe concernant les gains et la prochaine action.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| R01 | Fort | S | **Le texte de victoire invite à ramasser des lueurs sans commande correspondante dans cette fenêtre.** « Ramasse-les avant qu'elles se dispersent » suggère une interaction urgente. Employer une formulation correspondant au versement réel ou à la rencontre suivante. `UiText.cs:226`, `PrototypeCombatView.cs:934-970`. |
| R02 | Fort | M | **« Revenu après la rencontre » ne précise pas ce qui est déjà acquis.** Séparer les gains reçus des gains différés. Exemple « +1 XP » et « Lueurs après la rencontre ». Afficher les montants disponibles lorsque le moteur les connaît. `PrototypeCombatView.cs:934-949`. |
| R03 | Fort | S | **Le focus initial tombe sur le journal.** Affecter explicitement le focus à l'action de continuation une fois la fenêtre construite. Conserver le journal accessible en secondaire. `PrototypeCombatView.cs:763,841,970`, `PrototypeTheme.FocusFirst()`. |
| R04 | Moyen | S | **Le bouton du journal occupe presque autant de surface que la continuation.** Réduire son poids graphique et son emprise verticale. `Prototype.uss`, `.reportJournal`. |
| R05 | Moyen | M | **Les colonnes de statistiques peuvent être difficiles à comparer sur une grande équipe.** Conserver les en-têtes visibles, aligner les valeurs et ajouter les portraits existants lorsque la place le permet. Vérifier le traitement des soins et dégâts à zéro. `PrototypeCombatView.CombatReport()`, lignes 829-841. |
| R06 | Fort | M | **Le parcours de butin mélange sélection, confirmation et attribution.** Afficher une progression courte « Choisir un objet » puis « Choisir un porteur ». Annoncer dès la sélection si l'objet s'applique immédiatement, demande un porteur ou peut rejoindre la Malle. `PrototypeRelics.cs:214-286`. |
| R07 | Moyen | S | **Le report du butin peut être difficile à retrouver.** Après « Plus tard », afficher un message court indiquant où reprendre le choix et conserver l'indicateur de butin disponible. `PrototypeRelics.cs:214,323-324`, `UiText.cs`. |
| R08 | Moyen | M | **Certaines confirmations peuvent devenir répétitives.** Conserver une validation explicite pour les décisions irréversibles, mais éviter une confirmation supplémentaire après une attribution déjà explicite sans remplacement. `PrototypeRelics.cs`, `ShowRelicBearer()`, `ConfirmItem()`. |

### Structure proposée

```text
             VICTOIRE · ROUND 1

       Voile intact    +1 XP    Gains différés

       Équipe        Dégâts    Soins    Reçus
       Aurun             56       10       23
       Harpie            31        0       32

                   Journal du combat

              [ Préparer le round 2 ]
```

Les récompenses supplémentaires peuvent occuper une ligne dédiée lorsqu'elles existent.

---

## 4.8. Fin d'expédition et victoire de démo

**Capture** `164-victoire.png`.

Le changement d'ambiance dorée donne une bonne sensation d'accomplissement. La fenêtre contient cependant un grand nombre de lignes utilisant des poids typographiques similaires.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| V01 | Fort | M | **Le score final et les Archives sont moins visibles que leur décomposition.** Présenter les deux résultats immédiatement sous le titre, en grand. Conserver le détail du calcul dans une section secondaire dépliable. `PrototypeCamp.CampReward()`, `PrototypeCombatView.cs:855-903`. |
| V02 | Moyen | S | **Les codes de variante comme « E0R3 » ne sont pas expliqués.** Les déplacer dans les informations techniques copiables ou les nommer explicitement. `PrototypeCombatView.cs`, `UiText.cs`. |
| V03 | Fort | S | **La commande de copie reçoit le focus avant le Domaine.** Donner le focus à « Domaine » après la victoire, ou à l'action de reprise adaptée au contexte. `PrototypeCombatView.cs:873-903`. |
| V04 | Moyen | S | **« Copier version + graine » occupe toute la largeur.** Présenter la copie comme un outil secondaire avec un retour « Informations copiées ». Préserver les données utiles aux signalements. `PrototypeCombatView.cs:873-881`. |
| V05 | Moyen | S | **Le calcul des Archives est présenté sous forme de formule longue.** Afficher d'abord « +6 Archives · Solde 6 ». Placer le calcul détaillé dans la section du score. `PrototypeCamp.CampReward()`. |
| V06 | Moyen | S | **L'appel à la liste de souhaits apparaît comme une action potentielle sans bouton correspondant sur la capture.** Utiliser une présentation clairement informative. Si un lien Steam validé existe, traiter son ouverture dans une intervention dédiée. `PrototypeCombatView.cs:866-868`. |

---

## 4.9. Domaine Steinhart

**Capture** `34e-domaine-marche.png`.

Le Domaine constitue une récompense visuelle appréciable. Le décor est riche, les bâtiments sont identifiables et la promenade donne une existence physique à la progression.

Les commandes et les destinations méritent une meilleure intégration.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| D01 | Fort | M | **Le bandeau supérieur concurrence les étiquettes des bâtiments.** La zone de la Chapelle et son point d'exclamation rencontrent le bord du bandeau. Réserver une bande d'information indépendante du placement des enseignes ou décaler les étiquettes concernées. `PrototypeCamp.cs:337-373`, `Prototype.uss`, `.campBar`, `.domainSign`. |
| D02 | Fort | M | **Le nom des bâtiments n'explique pas toujours leur fonction.** Ajouter un résumé court lorsqu'un bâtiment est sélectionné ou approché. Exemple « Salle d'armes · Talents du héros ». `PrototypeCamp.cs`, `Sites`, `.doorPrompt`. |
| D03 | Fort | M | **La souris et le tactile ne disposent pas d'une aide équivalente à celle du clavier dans la capture.** Adapter la consigne à la méthode d'entrée active. Expliquer comment sélectionner ou rejoindre un bâtiment avec la souris et le doigt. `PrototypeCamp.cs:348`, `.domainHelp`. |
| D04 | Moyen | S | **Les points d'exclamation ont une signification ambiguë.** Indiquer dans l'aperçu du bâtiment la raison précise du marqueur, par exemple « Amélioration disponible » ou « Nouveau contenu ». `PrototypeCamp.cs`, calcul des alertes du Domaine. |
| D05 | Moyen | M | **Le joueur peut perdre de vue son personnage dans le décor détaillé.** Ajouter un repère discret sous ses pieds ou un contour accessible avec les éléments graphiques existants. `PrototypeCamp.cs`, `Draw()`, `LoadWalkFrames()`. |
| D06 | Faible | S | **Les Archives et le statut du héros apparaissent dans deux cadres de styles différents.** Harmoniser leurs marges, leur hauteur visuelle et leur contraste. `Prototype.uss`, `.archiveChip`, `.campBar`. |

---

## 4.10. Arbre de talents

**Capture** `165-arbre-talents.png`.

La structure en quatre paliers avec deux alternatives est compréhensible. Les illustrations des talents fonctionnent bien. La séparation entre le choix, l'achat, la consultation et la progression globale demande davantage de clarté.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| A01 | Fort | S | **La barre inférieure mélange une amélioration, son prix et toute la progression du Domaine.** Sur la capture, la fin de « max +15 % » passe maladroitement à la ligne. Séparer « Relance d'ouverture · 4 Archives » de « Domaine 0/7 · Bonus actuel +6 % PV ». `PrototypeCamp.cs:829-850`. |
| A02 | Fort | M | **« Gratuit » indique mal l'état d'un palier déjà débloqué.** Employer « Débloqué », « Équipé » ou « Changement gratuit » selon l'état réel. Pour un palier verrouillé, afficher le coût et le manque éventuel. `PrototypeCamp.cs:762`, `UiText.cs`. |
| A03 | Fort | M | **Le talent actif et le talent prévisualisé peuvent être confondus.** Conserver la coche sur le choix équipé et utiliser un cadre spécifique pour l'aperçu. Nommer explicitement l'action proposée dans la description inférieure. `PrototypeCamp.cs:740-829`, `.treeOption`, `.treeTier`. |
| A04 | Fort | S | **La réinitialisation de l'arbre agit immédiatement.** Le bouton appelle `p.ResetTree()` directement. Ajouter une confirmation indiquant le héros concerné, les choix perdus et les Archives rendues. `PrototypeCamp.cs:852-865`. |
| A05 | Moyen | M | **Le décor et les anciennes enseignes restent visibles derrière le panneau de progression.** Renforcer la séparation visuelle de la fenêtre lorsque l'arbre est ouvert. Réduire les distractions liées aux autres bâtiments. `Prototype.uss`, `.campDrawer.progression`. |
| A06 | Moyen | M | **La présentation gauche/droite devient coûteuse à lire sur une faible largeur.** Prévoir une variante compacte avec deux choix par palier et une description commune stable. Vérifier les héros portant les noms de talents les plus longs. `PrototypeCamp.CampOffers()`, `.compactHud .treeTier`. |
| A07 | Moyen | S | **Le passage d'un héros à un autre dépend du Portail.** Ajouter dans le titre de la Salle d'armes une indication « Héros choisi au Portail » afin que cette dépendance soit compréhensible. `PrototypeCamp.cs:733-744`. |

### Organisation proposée

```text
           SALLE D'ARMES · AURUN
           3/4 paliers · +6 % PV

  ✓ Flamme            Élément          Néant
  Lances de portée    Lances       ✓ Lances de braise
  ✓ Rempart           Garde            Élan tactique
  Jugement            Ultime           Lien d'essence
                      16 Archives

  Aperçu du talent
  Effet et action disponible

  Relance d'ouverture · 4 Archives
  Progression du Domaine · 0/7

  Réinitialiser les talents · remboursement 24 Archives

                    Retour
```

---

## 4.11. Options et accessibilité

**Capture** `139-jeu.png`.

Le classement par onglets est pertinent. Le panneau présente toutefois un problème immédiatement visible. La dernière ligne est coupée au-dessus de la barre d'actions, et aucun indicateur de défilement n'apparaît.

Le code confirme que les deux barres de défilement sont volontairement masquées.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| O01 | Fort | S | **Du contenu est coupé sans indication évidente de défilement.** Rendre visible la barre verticale lorsque nécessaire ou ajouter un indicateur de contenu restant. Conserver les trois actions de pied de fenêtre. `PrototypeOptions.cs:205-211`, `Prototype.uss`, `.optionsBody`. |
| O02 | Fort | M | **Des boutons « Oui » identiques donnent peu d'indications sur leur fonctionnement.** Employer une case cochée ou un interrupteur stylisé pour les réglages binaires. Conserver le texte « Oui/Non » pour l'accessibilité. `PrototypeOptions.cs:234-235`. |
| O03 | Moyen | M | **Les choix cycliques ne montrent pas leurs valeurs disponibles.** Ajouter des chevrons ou une liste de valeurs pour la vitesse, la résolution et les réglages comportant plusieurs possibilités. `PrototypeOptions.cs`, `Cycle()`, `Pick()`. |
| O04 | Fort | M | **Les variantes d'équilibrage de test encombrent les réglages ordinaires.** Regrouper ces paramètres dans une section avancée « Variantes de partie » ou les isoler selon la configuration de distribution décidée par Woody. Conserver les réglages existants et l'indication de l'autorité de l'hôte. `PrototypeOptions.cs:300-323`. |
| O05 | Fort | M | **La portée des réglages de taille reste difficile à anticiper.** Ajouter un aperçu du texte et une explication de la taille de l'interface. Corriger le plafonnement décrit en G02. `PrototypeOptions.cs:290,324`, `PrototypeTheme.cs`, `LocalOptions.cs`. |
| O06 | Moyen | S | **L'onglet sélectionné et le focus utilisent des traitements proches.** Ajouter un fond distinct ou un repère permanent à l'onglet actif. Garder le contour cyan réservé au focus. `Prototype.uss`, `.optionTabs`, `.action:focus`. |
| O07 | Moyen | M | **« Par défaut » et « Retour » doivent avoir une conséquence prévisible.** Afficher clairement la portée de la réinitialisation et signaler les modifications non appliquées avant fermeture lorsque nécessaire. Préserver les confirmations vidéo existantes. `PrototypeOptions.OpenOptions()`. |
| O08 | Moyen | S | **La situation après application doit être explicite.** Afficher brièvement « Options appliquées » ou « Réglages restaurés » sans fenêtre supplémentaire. `PrototypeOptions.cs`, `UiText.cs`. |

### Risque à reproduire en priorité

Tester l'onglet Jeu en 1280 × 720 avec la taille du texte réglée à 125 %.

Vérifier que :

- La dernière option peut être entièrement lue.
- Le défilement tactile fonctionne.
- La navigation au clavier amène automatiquement chaque contrôle dans la zone visible.
- Le pied de fenêtre ne recouvre aucun contrôle.
- La modification des paramètres reste possible sans revenir à une taille inférieure.

Si un contrôle essentiel devient inaccessible dans cette configuration, reclasser O01 en **bloquant**.

---

## 4.12. Coopération locale et en ligne

**Capture** `156-code-coop.png`.

La présentation du code de connexion est déjà bien pensée. Le code est grand, sa police est adaptée et l'épellation réduit les erreurs entre lettres et chiffres.

Les difficultés principales concernent l'organisation du salon et les retours d'action.

Les déplacements en ligne et la reconnexion relèvent de #168 et sont exclus de ce rapport.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| CO01 | Fort | M | **La création de partie, la saisie du code et le choix du héros sont mélangés.** Placer le choix du héros dans une zone commune clairement identifiée, puis présenter deux parcours « Créer » et « Rejoindre ». Aujourd'hui, la sélection apparaît entre le champ de code et le bouton Rejoindre. `PrototypeOnline.cs:37-75`. |
| CO02 | Fort | M | **Le menu en ligne contient un grand nombre de contrôles dans une fenêtre fixe.** Avec sept héros répartis sur plusieurs lignes, vérifier la hauteur disponible à 720p et à 125 % de texte. Employer un corps défilant ou adapter la disposition du sélecteur. `PrototypeOnline.cs:55-70`, `PrototypeCamp.HeroSelector()`, `Prototype.uss`, `.onlineMenu`. |
| CO03 | Moyen | S | **« Copier le code » n'offre pas de confirmation visible.** Le bouton écrit directement dans le presse-papiers. Afficher « Code copié ✓ » pendant une courte durée puis rétablir le libellé. `PrototypeOnline.cs:100`. |
| CO04 | Moyen | S | **Le bouton Rejoindre accepte une tentative avant que le code soit complet.** Indiquer l'avancement de la saisie et activer la commande lorsque les six caractères sont présents. Garder la validation actuelle côté connexion. `PrototypeOnline.cs:44-55,132-140`. |
| CO05 | Fort | M | **Les opérations réseau doivent avoir un état immédiatement lisible.** Pendant la création ou la connexion, éviter plusieurs demandes concurrentes depuis l'interface, afficher « Création en cours… » ou « Connexion en cours… », conserver Annuler et restaurer les commandes après échec. `PrototypeOnline.HostOnline()`, `JoinOnline()`. |
| CO06 | Moyen | S | **L'écran d'attente occupe beaucoup de hauteur.** Rapprocher le code, l'épellation et la copie. Regrouper l'état de connexion dans un bloc distinct et conserver Annuler clairement séparé. `PrototypeOnline.ShowRelayCode()`, `.onlineMenu`, `.hostCode`. |
| CO07 | Fort | M | **L'état de l'allié pendant la préparation mérite une référence permanente.** Afficher une sortie unique et compacte « Moi prêt ✓ · Allié en préparation » ou « Accord sur la porte attendu ». Réutiliser les états réseau déjà disponibles. `PrototypeGameController.RefreshPreparation()`, `PrototypeRoles.PressReady()`, `PrototypeMap.cs`. |
| CO08 | Moyen | M | **En duo local, l'identité du joueur actif doit rester immédiatement visible.** Associer J1 et J2 à leur portrait, leur nom et un marqueur distinct. Vérifier particulièrement les achats, l'équipement et le changement de joueur. `PrototypeGameController.cs`, `PrototypeInteraction.cs`, `PrototypeCamp.HeroSelector()`. |

---

## 5. Onboarding et compréhension des règles

Le projet possède déjà un tutoriel séquencé. C'est un avantage important. Plusieurs textes dépendent cependant directement des anciennes commandes ou de la disponibilité de certains panneaux.

Toute évolution de l'interface doit être accompagnée d'une vérification de ces textes.

| ID | Gravité | Effort | Problème et correction |
|---|---|---|---|
| N01 | Fort | S | **La première instruction d'achat peut devenir fausse après les changements de commandes.** `tuto.01.buy` demande de sélectionner une carte puis d'appuyer sur Acheter. Adapter le texte au comportement réellement livré sur PC et sur tactile après intégration de #167. `UiText.cs:422`, `PrototypeInteraction.cs:42-47`. |
| N02 | Fort | S | **Le tutoriel de placement est formulé uniquement avec « touche ».** Décrire le geste correspondant au périphérique actif et à la méthode de placement réellement disponible. `UiText.cs:423`, `PrototypeInteraction.Bubble()`. |
| N03 | Fort | S | **Le tutoriel cite directement des éléments dont la visibilité va changer.** Vérifier les étapes de placement, d'inspection et de prévision après #167. Chaque consigne doit désigner une commande visible ou expliquer comment y accéder. `UiText.cs:424-425,461,477-478`, `PrototypeInteraction.cs`. |
| N04 | Fort | M | **La différence entre le héros, les recrues, le rang et le niveau n'est pas suffisamment expliquée.** Ajouter une seule explication contextuelle lors de la première amélioration de rang et de la première progression du héros. `PrototypeDiscovery.cs`, `DiscoveryBanners.cs`, `UiText.cs`. |
| N05 | Moyen | M | **Les comportements de fusion, de réserve et de maintien de boutique risquent d'être appris par erreur.** Déclencher des explications courtes à la première paire, au premier verrouillage et à la première fusion possible. Réutiliser le système de découverte existant. `PrototypeDiscovery.cs`, `PrototypeFusion.cs`. |
| N06 | Moyen | S | **Le vocabulaire peut être stabilisé.** Employer régulièrement « lueurs », « Voile », « Archives », « héros », « recrues », « rang » et « Menace ». Éviter les abréviations « Rés. », « A » et les codes de configuration dans les écrans destinés à la découverte. `UiText.cs`, textes intégrés aux composants. |

### Principe recommandé

Une première partie doit guider le joueur à travers des décisions successives.

| Moment | Information prioritaire |
|---|---|
| Première boutique | Acheter une unité |
| Premier achat | Placer la recrue |
| Première préparation terminée | Lancer le combat |
| Premier combat | Identifier les unités et leurs jauges |
| Premier résultat | Comprendre les gains et le Voile |
| Première amélioration | Comprendre la capacité de l'équipe |
| Première paire | Comprendre la fusion |
| Première bifurcation | Comprendre le choix de destination |
| Première fin de partie | Comprendre les Archives et le Domaine |

Limiter chaque intervention à une seule notion et éviter les fenêtres de confirmation pédagogiques répétées.

---

## 6. Nombre de clics et retours d'action

Les valeurs ci-dessous correspondent aux parcours visibles dans le code ou aux objectifs recommandés. Elles doivent être vérifiées sur la version intégrée après #167 et #168.

| Action | Situation actuelle | Objectif |
|---|---|---|
| Nouvelle partie solo avec choix par défaut | Titre puis Portail puis départ | 2 actions |
| Changement de héros puis départ | Sélection et reconstruction du panneau | 1 sélection et 1 départ, focus conservé |
| Achat d'une unité | Interaction PC en cours de modification | 1 action directe PC selon #167, validation explicite tactile |
| Verrouillage d'une offre | 1 clic, retour essentiellement graphique | 1 clic avec état et conséquence compréhensibles |
| Amélioration de rang | 1 clic, effet peu explicite avant achat | 1 clic avec effet annoncé |
| Combat sans avertissement | 1 clic | 1 clic |
| Combat avec deux avertissements | Jusqu'à 3 appuis | 2 appuis maximum |
| Choix de porte | Comportement variable selon la salle | 2 actions maximum hors achat facultatif |
| Copie du code coop | 1 clic sans retour visuel | 1 clic avec confirmation |
| Réinitialisation de talents | 1 clic immédiat | 2 actions avec confirmation explicite |
| Passer au round suivant | 1 clic, focus initial sur le journal | 1 clic ou une validation clavier |

### Retours d'action recommandés

| Événement | Retour immédiat |
|---|---|
| Achat réussi | Coût déduit et apparition de l'unité clairement localisable |
| Achat impossible | Raison au voisinage de l'offre |
| Verrouillage | Cadenas fermé et indication de conservation |
| Relance | Changement identifiable des offres renouvelées |
| Fusion | Nouvelle étoile et unité fusionnée clairement signalées |
| Amélioration de rang | Nouvelle capacité mise en évidence |
| Sélection d'une porte | Destination sélectionnée et état de confirmation |
| Gain de récompense | Quantité reçue et destination de l'objet |
| Copie | Confirmation temporaire dans le bouton |
| Échec de connexion | Cause compréhensible et action de nouvelle tentative |

Réutiliser les animations et sons existants. Les retours doivent rester brefs et ne pas bloquer l'action suivante.

---

## 7. Proposition de validation QA

### 7.1. Matrice minimale de résolutions

| Configuration | Contrôles prioritaires |
|---|---|
| 1920 × 1080, texte 100 % | Hiérarchie visuelle, espacement, intégration graphique |
| 1280 × 720, texte 100 % | Lisibilité réelle et taille des commandes |
| 1280 × 720, texte 125 % | Débordements, fenêtres, boutons accessibles |
| 1920 × 1080, interface 125 % | Effet réel du réglage, absence de contenu coupé |
| Mode compact 16:9, largeur logique 640 | Cibles tactiles, cartes, menus et panneaux |
| Mode compact large, largeur logique 780 | Répartition de la boutique et des fenêtres |
| Mode compact avec zone sûre réduite | Marges, encoches, commandes proches des bords |

### 7.2. États fonctionnels indispensables

- Première partie sans sauvegarde.
- Retour au titre avec sauvegarde.
- Sept héros, avec plusieurs verrouillés.
- Deux héros sélectionnés en coop locale.
- Boutique initiale et boutique avancée.
- Offre chère, offre gratuite, offre verrouillée.
- Double exemplaire et fusion disponible.
- Banc plein, Malle pleine, budget insuffisant.
- Nombre maximal de familles pertinentes.
- Places libres et relique non équipée simultanément.
- Combat avec nombreux personnages sur les mêmes colonnes.
- Récompense avec choix d'objet et de porteur.
- Carte avec salle ordinaire, Marchand et bifurcation.
- Arbre avec paliers gratuits, achetés et verrouillés.
- Options avec texte maximal.
- Code coop invalide, création en cours, code copié, attente de l'allié.

### 7.3. Critères qualitatifs de playtest

Ces objectifs sont proposés pour mesurer l'amélioration. Ils ne constituent pas des résultats observés.

| Test avec un joueur découvrant le jeu | Objectif |
|---|---|
| Identifier le bouton de départ solo | Moins de 3 secondes |
| Identifier le prix d'une recrue | Moins de 2 secondes |
| Comprendre comment augmenter la capacité | Moins de 10 secondes |
| Distinguer héros et recrues disponibles | Sans explication extérieure |
| Identifier la prochaine salle | Moins de 5 secondes |
| Comprendre les gains après une victoire | Moins de 5 secondes |
| Retrouver un objet mis de côté | Sans aide extérieure |
| Trouver le changement de héros | Moins de 15 secondes |
| Copier un code coop et savoir que l'opération a réussi | Une action |
| Terminer le tutoriel | Aucune instruction incompatible avec les commandes |

---

# 8. Plan d'implémentation en quatre lots

Les lots suivants sont proposés dans leur ordre d'intégration. Ils peuvent être réalisés avec les composants UI Toolkit, les styles USS, les polices, les icônes et les illustrations déjà disponibles.

**Aucun nouveau PNG et aucune modification des PNG existants ne sont nécessaires.**

Les quatre lots portent sur la présentation et les interactions locales. Ils doivent préserver les règles de combat, les graines, le calcul économique, les sauvegardes et le protocole réseau.

---

## LOT 1 — Hiérarchie visuelle, lisibilité et accessibilité

**Priorité maximale · Effort M/L**

### Objectif

Établir une présentation commune plus légère et corriger les problèmes de dimensionnement avant de réorganiser les écrans métier.

### Contenu

- Définir les styles communs d'action principale, secondaire, discrète, destructive et sélectionnée.
- Réduire la présence des contours dorés secondaires.
- Harmoniser les marges, les titres et les niveaux typographiques.
- Remplacer les petites tailles fixes des informations décisionnelles.
- Distinguer le focus du choix sélectionné.
- Corriger ou expliciter le plafonnement du réglage de taille de l'interface.
- Ajouter le défilement des fenêtres qui dépassent leur espace disponible.
- Corriger l'indicateur de défilement des options.
- Rendre les réglages binaires plus compréhensibles.
- Regrouper les paramètres d'équilibrage avancés.
- Améliorer le menu titre et ses libellés.
- Préserver les mécanismes de confirmation existants pour les sauvegardes et les réglages vidéo.

### Fichiers principaux

- `Assets/_Project/UI/Prototype.uss`
- `Assets/_Project/Scripts/UI/PrototypeTheme.cs`
- `Assets/_Project/Scripts/UI/PrototypeGameController.cs`
- `Assets/_Project/Scripts/UI/PrototypeOptions.cs`
- `Assets/_Project/Scripts/UI/LocalOptions.cs`
- `Assets/_Project/Scripts/UI/SafeAreaPanel.cs`
- `Assets/_Project/Scripts/UI/UiText.cs`

### Critères de fin

- [ ] Une action dominante identifiable par zone de décision.
- [ ] Focus clavier et état sélectionné visuellement distincts.
- [ ] Aucun contrôle des options inaccessible à 720p.
- [ ] Dernière ligne des options entièrement consultable.
- [ ] Aucun chevauchement avec le pied de fenêtre.
- [ ] Menu titre complet avec et sans sauvegarde.
- [ ] Taille de texte à 125 % utilisable sur les fenêtres traitées.
- [ ] Effet du réglage de taille d'interface cohérent avec son libellé.
- [ ] Aucune régression sur les confirmations vidéo et de sauvegarde.
- [ ] Aucun fichier graphique modifié.

### Captures à ajouter

```text
ui-lot1-titre-1080
ui-lot1-titre-sauvegarde-720
ui-lot1-titre-texte125-720
ui-lot1-options-jeu-720
ui-lot1-options-jeu-bas-720
ui-lot1-options-accessibilite-125
ui-lot1-options-compact
```

---

## LOT 2 — Préparation, boutique et compréhension des actions

**Priorité maximale · Effort M/L · Après intégration de #167**

### Objectif

Réduire la charge visuelle de l'écran le plus fréquemment utilisé et permettre au joueur de comprendre immédiatement les conséquences de ses achats.

### Contenu

- Simplifier les six cartes de boutique.
- Mettre en avant le nom, le portrait, le prix et l'amélioration immédiate.
- Réduire les compteurs systématiques et les informations de réserve.
- Clarifier la commande de verrouillage.
- Expliquer les achats refusés près de la carte.
- Afficher l'effet de la prochaine montée de rang.
- Distinguer le niveau du héros et la capacité des recrues.
- Simplifier le libellé de lancement du combat.
- Regrouper les avertissements de préparation.
- Renforcer la lisibilité des synergies.
- Expliquer les contributions des pierres et des unités.
- Structurer le contenu interne de la fiche d'unité.
- Mettre à jour les textes du tutoriel en fonction des commandes effectivement livrées par #167.

### Fichiers principaux

- `PrototypeGameController.cs`
- `PrototypeFusion.cs`
- `PrototypeRoles.cs`
- `PrototypeSynergies.cs`
- `SynergyView.cs`
- `PrototypeTheme.cs`
- `PrototypeUnitBubble.cs`
- `PrototypeInteraction.cs`
- `PrototypeDiscovery.cs`
- `PrototypeVisits.cs`
- `UiText.cs`
- `Prototype.uss`

### Critères de fin

- [ ] Six offres simultanément visibles à 720p.
- [ ] Prix de chaque offre identifiable sans lecture de la fiche.
- [ ] Progression de fusion visible lorsqu'elle est pertinente.
- [ ] Réserve toujours consultable dans le détail.
- [ ] Verrouillage impossible à confondre avec un achat.
- [ ] Motif d'achat refusé accessible immédiatement.
- [ ] Coût et effet du prochain rang compréhensibles avant validation.
- [ ] Compteur d'équipe cohérent avec la présence du héros.
- [ ] Un seul appui pour combattre sans avertissement.
- [ ] Deux appuis maximum avec plusieurs avertissements simultanés.
- [ ] Chaque étape du tutoriel correspond aux commandes réelles.
- [ ] Aucun rétablissement des éléments déjà traités par #167.
- [ ] Aucune modification du moteur économique ou des règles de fusion.

### Captures à ajouter

```text
ui-lot2-preparation-initiale-1080
ui-lot2-preparation-initiale-720
ui-lot2-boutique-fusion-verrouillage
ui-lot2-boutique-budget-insuffisant
ui-lot2-boutique-compact
ui-lot2-fiche-unite-720
ui-lot2-synergies-nombreuses
ui-lot2-confirmation-combat-double-alerte
ui-lot2-tutoriel-premier-achat
ui-lot2-preparation-duo
```

---

## LOT 3 — Carte, combat et récompenses

**Priorité forte · Effort M/L**

### Objectif

Rendre les transitions de round plus compréhensibles et rétablir une lecture claire des conséquences d'un combat.

### Contenu

- Harmoniser les états de sélection de porte entre le Rival et la carte.
- Afficher la destination dans la confirmation.
- Clarifier l'achat prévu chez le Marchand.
- Rendre les salles accessibles plus explicites.
- Harmoniser la barre de défilement de la carte.
- Améliorer les ancrages et le contraste des jauges de combat.
- Raccourcir les événements du bandeau de combat.
- Renforcer l'identification des actions importantes et de leurs cibles.
- Clarifier la commande de passage du combat.
- Réorganiser le résultat autour des gains et de la continuation.
- Corriger les textes suggérant un ramassage inexistant.
- Donner le focus à l'action principale du résultat.
- Structurer les étapes de choix et d'attribution du butin.
- Mettre en avant le score et les Archives de fin d'expédition.

### Fichiers principaux

- `PrototypeMap.cs`
- `PrototypeCombatView.cs`
- `CombatReplay.cs`
- `PrototypeBoard.cs`
- `PrototypeStrikes.cs`
- `PrototypeRelics.cs`
- `PrototypeCamp.cs`, uniquement `CampReward()`
- `UiText.cs`
- `Prototype.uss`

### Critères de fin

- [ ] Destination choisie et statut de confirmation toujours compréhensibles.
- [ ] Différence explicite entre achat prévu et achat effectué.
- [ ] Aucune dépense supplémentaire introduite par l'interface.
- [ ] Jauges lisibles dans une formation dense.
- [ ] Événement de combat courant compréhensible sans texte tronqué essentiel.
- [ ] Journal détaillé toujours disponible.
- [ ] Fonctionnement des vitesses et du passage coopératif conservé.
- [ ] Gains acquis et différés distingués.
- [ ] Action de continuation sélectionnée par défaut.
- [ ] Attribution d'un objet et mise en Malle compréhensibles.
- [ ] Score final et Archives visibles avant le détail du calcul.
- [ ] Aucun changement de déterminisme ou de résolution des combats.

### Captures à ajouter

```text
ui-lot3-portes-selection
ui-lot3-carte-marchand-720
ui-lot3-carte-achat-prevu
ui-lot3-carte-accord-duo
ui-lot3-combat-dense-1080
ui-lot3-combat-dense-720
ui-lot3-combat-ultime
ui-lot3-resultat-victoire
ui-lot3-resultat-defaite
ui-lot3-recompense-objet
ui-lot3-recompense-porteur
ui-lot3-victoire-demo
```

---

## LOT 4 — Choix du héros, Domaine, talents et salon coopératif

**Priorité forte · Effort M/L · À coordonner avec #168 pour `PrototypeOnline.cs`**

### Objectif

Rendre les écrans de progression et de préparation de partie accessibles à un nouveau joueur, avec une navigation stable sur PC et au tactile.

### Contenu

- Réorganiser le Portail autour du héros choisi, de la difficulté et du départ.
- Permettre la consultation des conditions de déblocage de chaque héros.
- Distinguer les choix J1 et J2.
- Réduire le poids visuel des règles détaillées de Menace.
- Préserver la sélection et le défilement après reconstruction.
- Corriger les superpositions du bandeau et des enseignes du Domaine.
- Adapter les aides à la souris, au clavier et au tactile.
- Expliquer la fonction de chaque bâtiment dans son aperçu.
- Séparer l'achat d'amélioration de la progression générale dans l'arbre.
- Différencier talent équipé, aperçu et talent verrouillé.
- Confirmer la réinitialisation des talents.
- Clarifier l'organisation du salon coopératif.
- Ajouter une confirmation de copie du code.
- Afficher les états de connexion et éviter les demandes concurrentes.
- Harmoniser l'affichage de l'état de préparation de l'allié.

### Fichiers principaux

- `PrototypeCamp.cs`
- `PrototypeOnline.cs`
- `PrototypeGameController.cs`
- `PrototypeRoles.cs`
- `PrototypeMap.cs`, uniquement présentation de l'accord
- `UiText.cs`
- `Prototype.uss`

### Critères de fin

- [ ] Départ solo avec paramètres par défaut en deux actions depuis le titre.
- [ ] Conditions de chaque héros verrouillé consultables.
- [ ] Identification immédiate des sélections J1 et J2.
- [ ] Bouton de départ accessible à 720p et avec texte agrandi.
- [ ] Aucun chevauchement important entre le bandeau et les enseignes du Domaine.
- [ ] Consignes adaptées au périphérique actif.
- [ ] Aucun libellé de l'arbre coupé ou rejeté maladroitement à la ligne.
- [ ] Talent actif et talent prévisualisé clairement distingués.
- [ ] Réinitialisation des talents annulable avant exécution.
- [ ] Menu coop utilisable avec les sept héros.
- [ ] Retour visible après copie du code.
- [ ] État de l'allié compréhensible pendant la préparation.
- [ ] Aucun changement du protocole réseau, des règles de reconnexion ou des déplacements.

### Captures à ajouter

```text
ui-lot4-portail-solo-720
ui-lot4-portail-heros-verrouille
ui-lot4-portail-duo-720
ui-lot4-portail-compact
ui-lot4-domaine-souris
ui-lot4-domaine-tactile
ui-lot4-arbre-talents-720
ui-lot4-arbre-talents-apercu
ui-lot4-arbre-confirmation-remboursement
ui-lot4-coop-salon-720
ui-lot4-coop-code-copie
ui-lot4-coop-connexion-erreur
ui-lot4-coop-attente-partenaire
```

---

**Recommandation finale à Woody**

Commencer par les lots 1 et 2, puis refaire une comparaison visuelle de la préparation avant d'engager les deux suivants. Ces deux premiers lots, associés à #167, devraient produire le gain perceptible le plus important sur la sensation de lourdeur.

Le critère décisif sera la capacité d'un nouveau joueur à identifier spontanément sa prochaine action, son coût et sa conséquence, tout en conservant l'accès aux informations stratégiques dont un joueur expérimenté a besoin.