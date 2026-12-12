# Audit d'ergonomie du prototype (écrans de préparation et de combat)

Auteur : qa-tester. Date : 2026-12-12. Méthode : lecture du code (`Assets/_Project/Scripts/UI/*.cs`, `Assets/_Project/UI/Prototype.uss`, `PrototypePanel.asset`), des règles (GDD §3, §4.3, §6, §9 ; BALANCE §4) et des règles d'UI du projet (`.claude/skills/game-ui-ux`). **Aucune session de jeu réelle n'a été faite pour cet audit** : tout ce qui touche au rendu (tailles perçues, couleurs à l'écran) est déduit du code et sera à confirmer au playtest (voir `playtest-plan.md`).

Légende. Gravité : **bloquant** (le joueur novice ne peut pas avancer ou perd sans comprendre), **gênant** (frustre ou fait perdre du temps/des lueurs), **confort** (améliore sans être nécessaire). Plateforme : PC, Mobile, ou Les deux.
Colonne #038 : **Oui** = la refonte visuelle de Codex (thème pixel art, boutique en cartes, info-bulles, game feel) le traite probablement ; **Partiel** ; **Non** = hors périmètre annoncé, à planifier. Attention : #038 n'apparaît pas encore dans `TASKS.md` ni `docs/` ; le périmètre ci-dessous vient de la demande de Woody et doit être confirmé par Codex.

## 1. Constats de structure (à garder en tête)

- Écran de préparation = une seule page 1256x704 (`.page`, fixe) dans un panneau en mise à l'échelle 1280x720 (`m_ScaleMode: 2`). Elle contient : en-tête, plateau ennemi (aperçu) + plateau joueur + banc à gauche, panneau latéral à droite (graine, synergies, aide, erreur, **Prêt**), puis boutique en bas (barre + 5 cartes).
- Toute action réussie **reconstruit la page entière** (`Send` puis `Prepare`, `_page.Clear()`). Conséquences : la sélection est perdue après chaque achat, aucune animation ne peut s'accrocher à un élément, le survol et le focus clavier sont perdus.
- Aucune entrée autre que le clic/tap : pas de glisser-déposer, pas de raccourci clavier, pas de clic droit, pas d'info-bulle.
- Le combat n'a aucune commande hors vitesse (x1, x2, x4) et « Passer ».

## 2. Problèmes, par thème

### 2.1 Découvrabilité (acheter puis placer)

| # | Où | Problème | Pourquoi ça gêne un novice | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|---|---|
| E01 | Boutique -> banc | Après « Acheter », l'unité part au **banc** (`Receive`), sans rien d'autre : pas de flash, pas de message, pas de mise en évidence. Si la fusion se déclenche, l'unité « disparaît » et une étoile apparaît sans explication. | Le joueur ne sait pas où l'unité est allée ni qu'il doit encore la placer. Un joueur qui n'a pas placé son unité envoie un plateau vide ou incomplet. | **Bloquant** | Mettre en surbrillance (pulsation) la case de banc qui vient de recevoir l'unité ; ajouter une ligne de journal (« Raider Brok acheté : placez-le sur le plateau ») ; pour une fusion, une bannière « Fusion ! Haraald passe ★★ ». | Les deux | Partiel (game feel) |
| E02 | Panneau latéral, `.hint` | Le seul guide est « Cliquez sur une unité puis sur sa destination... », affiché seulement quand rien n'est sélectionné, en petit texte beige (15 px) en bas d'un panneau chargé. Rien n'indique « 1. Achetez 2. Placez 3. Prêt ». | Le flux boutique -> banc -> plateau -> Prêt n'est écrit nulle part. Le novice clique sur Prêt trop tôt ou cherche un glisser-déposer. | **Bloquant** | Bandeau d'étape contextuel au-dessus du plateau : « Achetez une unité » (si banc et plateau vides), puis « Placez-la sur une case de l'équipe » (si banc non vide et places libres), puis « Prêt ! » (le bouton **Prêt** pulse). Voir aussi section 2.8. | Les deux | Non |
| E03 | Plateau joueur | Les cases vides affichent « + », mais le plateau n'a aucune distinction visuelle entre case libre et case atteignable quand une unité est sélectionnée. | Le novice ne voit pas où il a le droit de poser. | Gênant | Quand une unité est sélectionnée : surligner les cases valides (liseré doré), assombrir les autres, et afficher « Limite atteinte » si le plateau est plein. | Les deux | Partiel (thème) |
| E04 | Boutique | Les cartes montrent nom, race/élément, rareté (texte) et prix, mais **ni PV/ATQ, ni rang préféré (avant/arrière), ni compétences**. Les stats ne s'affichent qu'après sélection d'une unité déjà possédée. | On achète « à l'aveugle » : comment choisir entre Thierry et Dorchadas ? Le choix avant/arrière (le cœur du jeu à 2 rangs) n'est pas guidé. | **Bloquant** pour la profondeur du jeu, gênant pour le round 1 | Sur la carte : icône avant/arrière, PV/ATQ/VIT, une phrase par compétence (ou info-bulle au survol/appui long). | Les deux | Oui (cartes, info-bulles) |
| E05 | Plateau/banc | Le rang préféré d'une unité n'est visible nulle part sur le plateau. La pénalité hors rang existe dans le moteur mais n'est pas expliquée. | Le joueur place un archer devant sans savoir que c'est mauvais. | Gênant | Marqueur « A / R » sur la fiche et sur la carte, avec avertissement visuel (icône rouge) sur une unité hors de son rang. | Les deux | Non |

### 2.2 Retour visuel des actions

| # | Où | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|---|
| E06 | Toute la préparation | La page est reconstruite à chaque action : pas de transition, les lueurs changent d'un coup dans l'en-tête, l'offre achetée disparaît en « Épuisé ». Rien ne confirme visuellement l'achat. | Gênant | Animation courte (carte qui vole vers le banc, compteur de lueurs qui décroît, son). Techniquement, mettre à jour des éléments existants plutôt que tout reconstruire. | Les deux | Oui (game feel) pour l'habillage ; **Non** pour la reconstruction totale (dette technique, à demander à Codex) |
| E07 | Vente | « Vendre (+N) » apparaît dans le panneau latéral après sélection d'une unité. Aucune confirmation, aucun retour, aucune annulation de la vente. Une ★★ à 4 ou 6 lueurs peut être vendue d'un clic mal visé (le bouton « Annuler » est juste à côté). | Gênant, **bloquant** si une ★★ est perdue | Zone « Vendre » visible (déposer l'unité dessus) ou confirmation pour toute unité ★★ et plus ; message « Vendu +N » ; annulation possible jusqu'au prochain achat. | Les deux | Non |
| E08 | Plateau joueur | L'unité sélectionnée a un liseré doré de 3 px (`.selected`), contrairement au reste. Contraste correct, mais la couleur seule (or sur bleu foncé) et une épaisseur fine passent mal sur petit écran. | Confort | Ajouter un second indice (légère élévation, flèche, rebond d'animation). | Mobile surtout | Oui (game feel) |
| E09 | Synergies | « SYNERGIES ACTIVES » n'affiche que les synergies **déjà actives** (« Terre 2 »). Pas de seuil, pas de progression (« Terre 1/2 »), pas d'effet, pas de liste des synergies disponibles. Le gain d'une synergie n'est annoncé nulle part. | Gênant | Liste permanente des 3 synergies du prototype avec un compteur et le seuil suivant, effet en info-bulle, et un « ping » quand un palier s'active. | Les deux | Partiel (info-bulles) |
| E10 | Fusion | L'unité fusionnée est signalée par « ★★ » en texte, après le nom. | Gênant | Étoiles en icône, couleur distincte, animation de fusion, et message (cf. E01). | Les deux | Partiel |
| E11 | Reliques | Choix de relique en boutons texte sans description (« Sceau de contrôle », etc.) ; l'équipement passe par « Équiper la sélection ». Un seul porteur possible, pas d'indication de l'effet. | Gênant | Afficher l'effet de chaque relique dans le bouton et sur le porteur (icône). | Les deux | Partiel |

### 2.3 Gestion des erreurs

| # | Où | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|---|
| E12 | Lueurs insuffisantes | Cliquer sur « Acheter (3) » sans les lueurs renvoie « Lueurs insuffisantes. » dans le label `_notice` du **panneau latéral, tout en haut-droite, loin de la boutique en bas**. Aucun feedback sur le bouton cliqué. Les boutons ne sont pas grisés quand on ne peut pas payer. | Un novice clique, ne voit rien près de son doigt, croit que le jeu est bloqué. | **Bloquant** pour le round 1 si l'argent est serré | Griser et marquer « trop cher » les cartes inabordables **avant** le clic ; au clic, secouer le bouton + message près de la boutique ; afficher le manque (« il vous manque 2 lueurs »). | Les deux | Partiel (cartes) ; messages **Non** |
| E13 | Banc plein | « Banc plein. » apparaît dans le même label distant. Aucune indication que le banc a 6 places ni lesquelles sont occupées avant l'achat. | Gênant | Compteur « Banc 5/6 » à côté du titre BANC ; au clic, mettre le banc en rouge ; proposer « Vendre une unité » en action rapide. | Les deux | Non |
| E14 | Limite du plateau | « Limite du plateau atteinte. » sans chiffre. Le plafond (rang + 1 unités, BALANCE §4.3 : 2 au rang 1) n'est pas affiché. | Gênant | Compteur « Équipe 2/3 » et lien clair vers « Monter de rang » (+1 place). | Les deux | Non |
| E15 | Zone d'erreur | `.error` fait 45 px, texte rouge clair 15 px. Une erreur n'est effacée que par la prochaine reconstruction de page. Une erreur ancienne reste donc visible après un échec, puis un clic sans effet. | Confort | Disparition automatique (3 s) et association à l'élément fautif. | Les deux | Non |
| E16 | Prêt avec plateau vide | « Plateau vide. » (moteur) mais l'ordre de lancement de combat n'est pas expliqué. Prêt sans avoir dépensé ses lueurs ne prévient pas. | Gênant | Confirmer : « Il vous reste 5 lueurs et 2 unités au banc. Lancer le combat ? » (une seule fois, désactivable). | Les deux | Non |
| E17 | Relance avec offres verrouillées | « Toutes les offres sont verrouillées. » : message distant, et le verrou n'est expliqué nulle part (« Verrouiller » = conserver l'offre au round suivant). | Gênant | Icône cadenas explicite + info-bulle. | Les deux | Partiel |

### 2.4 Lisibilité de la frise d'initiative (combat)

| # | Où | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|---|
| E18 | `DrawFrame`, `.turn` | La frise est faite de 8 pastilles texte (131 px, 14 px) du type « SC 3 · t 12 » : **initiales + numéro de combattant + temps**. Aucun portrait, alors que le GDD §4.3 demande des portraits alliés et ennemis. Les « initiales » de deux unités différentes peuvent coïncider (ex. « Squelette guerrier » et « Squelette archer » -> « SG », « SA » ; « Slime » -> « SL »). | Le joueur ne sait pas à qui correspond « SC 3 ». Il doit croiser avec les numéros dans les cases (« 3 · Squelette »). Gros effort de lecture à vitesse x4. | **Bloquant** pour comprendre l'idée centrale du jeu (anticiper les actions) | Portraits (sprites déjà générés, `PrototypePortraits`) dans la frise, liseré couleur bleu/rouge **plus** une forme (bouclier plein vs creux) par camp ; supprimer les initiales. Mettre le tour courant à gauche, agrandi. | Les deux | Partiel (thème) ; **portraits dans la frise : à demander à Codex** |
| E19 | Frise | `t 12` est un temps absolu sans unité de lecture. Le joueur novice ne sait pas si c'est « dans 12 secondes » ou « le 12e coup ». | Gênant | Remplacer par un ordre (1, 2, 3...) ou « dans N actions ». | Les deux | Non |
| E20 | Frise | « Ultime » et « Spécial » sont écrits sous les initiales, avec la même taille et couleur. Une Ultime ennemie imminente (la menace clé du round 6) n'est pas mise en avant. | Gênant | Icône étoile/éclair + liseré rouge pulsant pour une Ultime ennemie dans les 3 prochaines actions. | Les deux | Non |
| E21 | Frise | La frise est **reconstruite à chaque pas** (`_field.Clear()`) : pas de glissement quand l'ordre change, elle « saute ». À x2 ou x4, illisible. Elle ne montre pas les effets d'étourdissement/hâte qui la modifient (GDD §4.3). | Gênant | Animer le décalage ; surligner les pastilles déplacées. | Les deux | Partiel |

### 2.5 Lisibilité du combat

| # | Où | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|---|
| E22 | `.fighter` | Chaque case de combat contient portrait 32 px, nom, trois jauges de 6 px et une ligne « PV 12/20  Mana 3  Bouclier 0 » en 15 px, plus statut en 14 px. Beaucoup d'informations, très petit, 8 cases + frise + message sur 704 px de haut. | Gênant | Chiffres sur la jauge, couleurs de jauge cohérentes, un seul statut en icône ; masquer Mana/Bouclier quand ils valent 0. | Les deux (mobile pire) | Partiel |
| E23 | `.impact` | Les dégâts apparaissent dans un petit encart noir en haut à droite de la case, 19 px, pendant un pas de 0,42 s, puis disparaissent à la reconstruction. À x4 le chiffre reste ~0,1 s. | Gênant | Chiffres flottants plus gros, couleur par type (dégât, soin, bouclier), durée indépendante de la vitesse. | Les deux | Oui (game feel) |
| E24 | `.message` | Le message de combat (en bas, 19 px) concatène plusieurs événements (« A frappe B / ... »), remplacé à chaque pas. | Confort | Journal de combat défilant (3 dernières lignes) consultable après coup. | Les deux | Non |
| E25 | Vitesse | « x1, x2, x4, Passer » : la vitesse choisie est conservée (`_speed`), mais il n'y a ni pause ni raccourci, et « Passer » saute le combat sans confirmation. | Gênant | Pause, touche espace, mémoriser le choix, et résumé de combat (qui a le plus fait de dégâts). | Les deux | Non |
| E26 | Fin de combat | L'écran de résultat montre « Voile perdu » et « Lueurs gagnées » mais **pas pourquoi** on a perdu (quels ennemis restent, quelle unité n'a rien fait). | Gênant | Récap de 3 lignes + bouton « Revoir » (le GDD prévoit un revoir). | Les deux | Non |

### 2.6 Nombre de clics pour les actions fréquentes

Mesuré sur le code actuel (un clic = un clic ou un tap) :

| Action | Clics actuels | Cible conseillée |
|---|---|---|
| Acheter une unité | 1 | 1 |
| Acheter **et** la placer sur le plateau | **3** (acheter, sélectionner au banc, cliquer la case) | 2 (acheter, puis toucher la case) ; ou **1** avec « placement automatique » à la première case libre de son rang préféré |
| Déplacer une unité | 2 (unité, case) | 2 ou 1 glissé |
| Vendre une unité | 2 (unité, Vendre) | 1 glissé vers la zone Vendre, ou clic droit |
| Relancer | 1 | 1 (raccourci R) |
| Lancer le combat | 1 (Prêt) | 1 (touche Entrée) |
| Équiper une relique | 3 (unité, Équiper, aucun retour) | 2 |
| Acheter la 3e copie pour fusionner | 1 (fusion automatique) | 1 (OK, mais à annoncer) |

- E27 **(gênant, les deux, #038 : Non)** : le coût en clics d'« acheter puis placer » (3) est le geste le plus répété de la partie. Recommandation : un clic sur une case libre du plateau pendant qu'une unité du banc est sélectionnée la place (déjà là) **et** sélectionner automatiquement l'unité qu'on vient d'acheter pour que le clic suivant sur une case la place (passe à 2).
- E28 **(confort, PC, Non)** : aucun raccourci clavier (R relance, Espace ou Entrée Prêt, D vendre, 1 à 5 acheter).

### 2.7 Glisser-déposer et tactile

| # | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|
| E29 | Pas de glisser-déposer : placement en « sélectionner puis cliquer ». Les joueurs de TFT/The Bazaar s'attendent à glisser. Un novice qui tente de glisser n'obtient rien, sans message. | Gênant | Implémenter le glisser (UI Toolkit : `PointerDown/Move/Up`) **en plus** du clic-clic ; seuil de déplacement pour ne pas confondre avec un clic ; case valide surlignée sous le doigt. | Les deux | Non |
| E30 | `Prototype.uss` : boutons de 42 px de haut, cases de 60 px, texte de 15 px, à l'échelle du panneau 1280x720. Sur un téléphone en paysage 2400x1080, l'échelle est ~1,5 : 42 px donne ~63 px physiques, soit ~9 mm sur un écran de 6 pouces : correct. En **portrait** (hypothèse à vérifier), la mise en page fixe 1256x704 serait réduite à la largeur de l'écran et n'occuperait qu'une bande de sa hauteur, avec un texte minuscule : inutilisable. | **Bloquant** pour le mobile | Imposer le paysage (verrouillage d'orientation) ou concevoir une mise en page portrait ; sinon, message « Tournez votre appareil ». Supprimer les dimensions fixes `.page` et les remplacer par des proportions. | Mobile | Non |
| E31 | « Acheter » et « Verrouiller » sont côte à côte dans 150 px de large environ (carte de 1/5 de 836+ px), 42 px de haut, avec 3 px de marge. Risque de toucher le mauvais bouton, surtout avec le gros doigt. | Gênant | Séparer ou espacer les zones ; toucher la carte entière = acheter, cadenas = petite icône à l'écart avec une zone de toucher de 48 px. | Mobile | Partiel (cartes) |
| E32 | Pas d'état « survol » sur mobile, pas d'appui long : les info-bulles prévues par #038 doivent fonctionner à l'appui long, pas seulement au survol. | Gênant | Définir un équivalent tactile (appui long 0,4 s ou bouton « i »). | Mobile | À vérifier dans #038 |
| E33 | Les cases adjacentes du plateau et du banc ont 3 px de marge : mauvaise touche possible quand on place précisément une unité. | Confort | Marges 6-8 px ou zone de toucher plus large que la case visible. | Mobile | Partiel |
| E34 | Pas de sélection au clavier / manette ; boutons sans ordre de focus conçu (`game-ui-ux` recommande un focus initial et un style de focus distinct). | Confort (PC), non requis tant que la manette n'est pas une cible | Définir l'ordre de focus et un style de focus visible. | PC | Non |

### 2.8 Onboarding du premier round

| # | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|
| E35 | Aucun tutoriel ni écran d'accueil : la scène se lance directement sur la préparation du round 1 (graine 17 imposée, `Restart(17)`). Aucun contexte (pas de nom de héros, d'objectif, d'explication du Voile). | **Bloquant** pour un joueur qui n'a pas lu le GDD | Écran d'intro de 10 secondes (but, vie = Voile, « 7 rounds »), puis tutoriel guidé du round 1 (acheter, placer, Prêt) avec bandeaux d'étape et flèches (section 2.1, E02). | Les deux | Non |
| E36 | **Vocabulaire** non expliqué : lueurs, Voile, Avant-poste, rang, ★, synergie, Néant, Mana, Ultime, graine. Seule « Graine » est visible en haut du panneau, ce qui est le terme le moins utile à un novice. | Gênant | Info-bulles/glossaire et bloc « ? » ; masquer la graine et « Recommencer » dans un menu « Options / Debug ». | Les deux | Partiel (info-bulles) |
| E37 | En-tête : « Round 1 / Voile 20 / 6 lueurs / Avant-poste 1 » est une phrase unique en 18 px dorée, séparée par des espaces. Aucune icône ni mise en valeur de la ressource clé. | Gênant | Quatre pastilles distinctes avec icône, et la valeur qui change clignote. | Les deux | Oui (thème) |
| E38 | L'aperçu ennemi (en haut du plateau) est correct (PV/ATQ visibles, rangs respectés) mais rien ne dit que c'est l'ennemi du **prochain** combat ; seul le séparateur « ENNEMIS / VOTRE ÉQUIPE » le laisse comprendre. Il n'y a pas de menace nommée (Ysold, Varimas) alors que le GDD en fait un enjeu. | Gênant | Titre « Aperçu : prochain combat » ; nom et capacité marquante du boss/élite. | Les deux | Non |
| E39 | « Monter de rang (N) » est à côté de « Relancer » sans explication ; le coût change chaque round. | Gênant | Info-bulle « +1 unité sur le plateau, meilleure boutique » ; indiquer le nombre d'unités avant/après. | Les deux | Partiel |
| E40 | Pas de sauvegarde ni de menu pause visibles (attendu au prototype), mais un joueur qui ferme perd tout. | Confort au prototype | Rappeler dans le plan de test que la run n'est pas sauvegardée. | Les deux | Non |

### 2.9 Accessibilité

| # | Problème | Gravité | Recommandation | Plateforme | #038 |
|---|---|---|---|---|---|
| E41 | **Couleur seule** pour distinguer les éléments (`.tint-Earth` vert #456038, `.tint-Abyssal` bleu-vert #206060, `.tint-Void` violet #60407c, `.tint-Celestial` bleu #2e5a88). Le vert et le sarcelle sont proches pour les daltoniens (deutéranopie/protanopie). L'élément n'est écrit que sur les cartes (« Nain · Terre »), pas sur le plateau. | Gênant | Ajouter une **icône par élément** (formes différentes) et le nom abrégé sur les cases ; vérifier avec un simulateur (Coblis ou outil Unity). | Les deux | Partiel (palette) ; **icônes : à demander** |
| E42 | **Rareté** : uniquement un mot (« Commune », « Peu commune », « Rare ») en petit texte `.small` 15 px, sans couleur ni cadre. Peu lisible, mais aussi sans piège daltonien tant qu'il n'y a pas de couleur. À ne **pas** remplacer par une simple couleur. | Gênant | Cadre + gemmes (1/2/3) **et** libellé ; couleur en renfort seulement. | Les deux | Oui (cartes) si pas de couleur seule |
| E43 | **Camps** : allié/ennemi distingués par la teinte de fond (#20344a vs #3e2c41), l'écriture rose pâle (`.red`) et l'étiquette « ENNEMIS ». Fonds proches pour un daltonien ; l'étiquette sauve la situation. | Gênant | Forme de cadre différente (bord plein contre pointillé) et position fixe (ennemi toujours en haut). | Les deux | Partiel |
| E44 | **Contraste** : texte clair (#f2f2f2) sur fond sombre (#121222 / #25243c) correct. `.hint` beige #d8c3a5 sur #25243c, `.muted` #9ad1d4, `.error` #ffac99 : ratios estimés au-dessus de 7:1, OK. En revanche `.fallen` (#b6a8ad sur #20344a, ~5:1) et la barre de mana/santé de 6 px sont fines. Les jauges : vert (#94ce78) et bleu (#62bdfa) proches pour un protanope. | Confort | Ajouter les chiffres sur les jauges ; forme (hachures) pour distinguer. Mesurer les ratios au playtest. | Les deux | Partiel |
| E45 | **Taille du texte** : 14 px (`.status`, `.seed`), 15 px (`.small`, boutons des cartes et du panneau, axes), 16-17 px ailleurs, 24 px titre, à l'échelle du panneau 1280x720. Pour le mobile, le minimum recommandé est d'environ 16 px logiques ; 14 px à 1280x720 sur un téléphone de 6 pouces donne environ 2,2 mm de hauteur de capitale : trop petit. Aucun réglage de taille de texte. | **Gênant** (mobile : bloquant en portrait) | Minimum 16 px (18 px en mobile), option « Texte plus grand ». | Surtout Mobile | Partiel |
| E46 | Pas de réglage ni d'alternative visuelle pour le son (pas de son au prototype) ; pas d'option « réduire les animations » (à prévoir quand #038 ajoutera secousses et flashs). | Confort | Option « Effets réduits ». | Les deux | À prévoir dans #038 |

## 3. Ce que #038 couvre, ce qu'elle ne couvre pas

Périmètre annoncé : thème pixel art, boutique en cartes, info-bulles, game feel.

**Probablement couvert** : lisibilité visuelle générale (E08, E37), cartes de boutique (E04, E31, E42), info-bulles sur souris (E09, E11, E17, E36, E39), animations et feedback d'achat (E01 partiel, E06, E10, E23).

**Non couvert, à planifier** (tâches à créer, voir le top 10) :
1. Le **flux d'onboarding** et le bandeau d'étapes (E02, E35).
2. Les **erreurs** : message près de l'élément, boutons grisés, compteurs banc/équipe (E12 à E17).
3. La **frise d'initiative à portraits** (E18 à E21).
4. Le **glisser-déposer** et le **tactile** (appui long, portrait, zones de toucher, E29 à E33, E45).
5. La **vente** sûre (E07), le **placement en moins de clics** (E27) et les raccourcis (E28).
6. L'**accessibilité** (icônes d'éléments, formes, taille du texte, E41 à E46).
7. La **reconstruction complète de la page** à chaque action, qui limite tout game feel (E06) : à signaler à Codex avant #038 pour éviter de peindre sur une structure à refaire.

## 4. Top 10 priorisé

Ordre = impact sur un joueur novice divisé par le coût. « T » = tâche à créer dans `TASKS.md` (par le coordinateur ; je ne modifie pas `TASKS.md` dans ce livrable).

| Rang | Problème | Gravité | Plateforme | #038 | Recommandation courte |
|---|---|---|---|---|---|
| 1 | **E01 + E02 + E35** : rien ne dit « achète, puis place, puis Prêt » ; l'unité achetée part au banc sans signal | Bloquant | Les deux | Non | Bandeau d'étape contextuel, surbrillance de la case de banc, Prêt qui pulse |
| 2 | **E12** : les erreurs de lueurs/banc s'affichent loin du bouton ; rien n'est grisé | Bloquant | Les deux | Partiel | Grisage préventif + message à côté de la boutique |
| 3 | **E18** : frise d'initiative en initiales, sans portraits | Bloquant (promesse du jeu) | Les deux | Partiel | Portraits + forme de camp + « dans N actions » |
| 4 | **E04 + E05** : les cartes ne montrent ni stats, ni rang préféré, ni compétences | Bloquant (profondeur) | Les deux | Oui | À valider dans #038 : icône avant/arrière et stats sur la carte |
| 5 | **E27 + E29** : 3 clics pour acheter+placer ; pas de glisser-déposer | Gênant | Les deux | Non | Sélection auto de l'unité achetée, puis glisser en plus |
| 6 | **E30 + E45** : mise en page fixe 1256x704, texte 14-15 px, inutilisable en portrait | Bloquant (mobile) | Mobile | Non | Verrouiller le paysage ou refaire en proportions ; texte 16 px minimum |
| 7 | **E07** : vente sans retour ni confirmation (★★ perdue) | Gênant | Les deux | Non | Confirmation pour ★★, zone de vente, annulation |
| 8 | **E41 + E42 + E43** : couleur seule pour éléments, camps et jauges | Gênant | Les deux | Partiel | Icônes par élément, cadres de rareté, bord de camp |
| 9 | **E09 + E36 + E39** : synergies sans seuil, vocabulaire non expliqué | Gênant | Les deux | Partiel | Liste permanente avec compteur, info-bulles, glossaire |
| 10 | **E06** : reconstruction complète de la page à chaque action | Gênant (dette) | Les deux | Non | Mises à jour ciblées, avant d'empiler le game feel de #038 |

## 5. À vérifier en jeu (hypothèses non confirmées)

- Rendu réel à 1280x720, 1920x1080 et en portrait téléphone (taille perçue du texte, éléments coupés, `.hint` de 76 px suffisant ?).
- Lueurs de départ et premier achat possible (le round 1 permet-il d'acheter 2 unités et de les placer ?).
- Lisibilité de la frise à x1, x2, x4 pour un joueur qui n'a jamais vu le jeu (voir `playtest-plan.md`).
- Position réelle de `.error` quand le contenu du panneau latéral dépasse sa hauteur (400 px) : l'élément « Prêt » peut-il sortir de l'écran avec une relique en attente et une unité sélectionnée ? (6 à 7 blocs empilés : graine, synergies, relique ou aide, boutons, relique équipée, bouton d'équipement, erreur, Prêt.)
