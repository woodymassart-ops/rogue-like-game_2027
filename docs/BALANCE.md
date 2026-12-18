# BALANCE — Chiffrage du prototype

## #199 · Placement hexagonal et revanche · 18 décembre 2026 · Codex

**M0 atteint la cible de 50 à 58 % dans les deux modes.** Le solo passe de 49,1 à 53,1 % et le duo de 46,9 à 52,2 %. La comparaison avec #198 inclut les changements de placement, de poursuite et de chargement des données.

RunSimulation, 12 000 parties hors Unity. Chaque cellule de victoire porte sur les graines 10 001 à 11 000, avec une partie par graine. Même profil que #198, bot raisonnable, 22 manches, Rival 1, E0R3, domaine 7, quatre talents option 1, hors Découverte, Aurun seul ou avec Dagslys, réserve de 3 ou 10 reliques. La base initiale suit les références de GameDatabase.asset, puis PrototypeManor.WithLongEntries complète le catalogue comme au démarrage du jeu.

| Menace | Victoires solo | Victoires duo | Tics moyens solo / duo | Fins à la limite solo / duo |
|---|---:|---:|---:|---:|
| M0 | 531 (53,1 %) | 522 (52,2 %) | 325,5 / 317,8 | 814 / 678 |
| M1 | 468 (46,8 %) | 480 (48,0 %) | 325,3 / 316,8 | 835 / 668 |
| M2 | 347 (34,7 %) | 396 (39,6 %) | 339,6 / 331,6 | 1 129 / 949 |
| M3 | 271 (27,1 %) | 322 (32,2 %) | 336,6 / 329,3 | 993 / 895 |
| M4 | 197 (19,7 %) | 253 (25,3 %) | 339,3 / 335,3 | 854 / 919 |
| M5 | 158 (15,8 %) | 168 (16,8 %) | 340,9 / 339,0 | 924 / 1 348 |

Les durées et limites comptent chaque combat joué, revanches comprises. Sur 169 651 combats, 11 006 atteignent la limite prévue par les règles (6,5 %). Aucun intervalle supérieur à 60 actions sans événement de dégâts attribué à une unité. Le duo M5 mérite un suivi avec 1 348 limites sur 15 024 combats (9,0 %).

**Réglage retenu.** Le premier essai à +40 % en solo et +10 % en duo sur la revanche R22 donnait 49,9 % et 49,3 % en M0. Pour M0 uniquement, cette revanche donne désormais aux alliés +50 % en solo et +14 % en duo. M1–M5 gardent +40 % et +10 %. Ces bonus s’appliquent aux PV et à l’attaque de base de chaque héros et recrue déployés, arrondis par défaut. Le bonus solo de 6 % de R8 au premier R22 reste inchangé. Aucun changement de statistiques, de budget ou de renfort des ennemis. Cette mesure cible les joueurs qui atteignent la revanche finale. Elle ne mesure pas la difficulté du premier parcours Découverte.

## #198 · Terrains dynamiques · 18 décembre 2026 · Codex

12 000 parties de 22 manches avec `RunSimulation.Play` hors Unity. Pour chaque ligne et chaque mode, les graines 10 001 à 11 000 donnent 1 000 observations. Même protocole que #195, bot raisonnable, Rival 1, E0R3, hors Découverte, domaine 7 et quatre talents option 1, Aurun seul ou avec Dagslys, réserve de 3 ou 10 reliques. Le test explicite `HexArenaWinRates` contrôle les quatre intervalles documentés.

| Menace | Solo | Duo | Intervalles de victoire |
|---|---:|---:|---|
| M0 | 491 (49,1 %) | 469 (46,9 %) | Solo 48–60 %, duo 45–60 % |
| M1 | 457 (45,7 %) | 462 (46,2 %) | — |
| M2 | 389 (38,9 %) | 385 (38,5 %) | — |
| M3 | 310 (31,0 %) | 330 (33,0 %) | — |
| M4 | 218 (21,8 %) | 231 (23,1 %) | Solo 18–30 % |
| M5 | 184 (18,4 %) | 170 (17,0 %) | Solo 12–22 % |

Le premier essai du lot 2 donnait 479 et 437 victoires en M0. Les ajustements suivants incluent aussi la mise à jour des familles à l’entrée et à la sortie des runes. Sur une revanche R22, les alliés reçoivent désormais 34 % de leurs PV et de leur attaque de base en solo, 7 % en duo, arrondis par défaut. En solo le bonus reste de 6 % de R8 jusqu’au premier R22. La Détermination s’ajoute selon la variante. Les ennemis gardent leur renfort R22 à chaque tentative (+20 %, +25 % en duo M4–M5).

Le duo M0 et M1 ne diffère que de sept victoires. La progression entre ces deux menaces reste à surveiller avec d’autres graines. Ce panel de profil complet ne mesure ni le démarrage ni les taux individuels par relique.

## #195 · Première courbe hexagonale · 18 décembre 2026 · Codex

Chaque cellule donne les victoires sur 1 000 parties de 22 manches, graines 10 001 à 11 000 incluses. RunSimulation.Play hors Unity, bot raisonnable, Rival 1, E0R3, hors Découverte, profil complet (quatre talents option 1, domaine 7), Aurun seul ou avec Dagslys, réserve de 3 ou 10 reliques. Même panel avant et après réglage. Le cas explicite RunSimulation.HexArenaWinRates reproduit le panel final. Le premier essai hexagonal utilisait encore l’ancien bonus ennemi limité au premier R22 et la Botte réservée aux échanges.

| Menace | Solo 1.12 | Solo hex initial | Solo retenu | Duo 1.12 | Duo hex initial | Duo retenu |
|---|---:|---:|---:|---:|---:|---:|
| M0 | 659 | 445 | **541** | 589 | 737 | **549** |
| M1 | 624 | 407 | **502** | 563 | 728 | **541** |
| M2 | 513 | 309 | **379** | 475 | 644 | **466** |
| M3 | 444 | 238 | **304** | 366 | 589 | **402** |
| M4 | 305 | 162 | **214** | 304 | 537 | **288** |
| M5 | 278 | 111 | **163** | 215 | 417 | **222** |

Le solo rentre dans les intervalles historiques M0 (48–60 %), M4 (18–30 %) et M5 (12–22 %). Le duo M0 atteint 54,9 % dans la plage 45–60 %. Les valeurs M1 à M5 en duo sont des mesures, sans borne spécifique identifiée. L’écart M0–M1 du duo reste faible (0,8 point). Les chiffres décrivent le profil complet et ne prédisent pas le taux d’un nouveau joueur.

Depuis R8, les alliés solo gagnent 6 % des PV et de l’attaque de leur définition, arrondis par défaut. Sur une revanche R22, ce bonus passe à 30 % au total. La Détermination existante s’ajoute selon la variante. Tous les ennemis de R22 gardent leur renfort à chaque essai (+20 %, ou +25 % en duo M4–M5). La défaite ne retire plus ce renfort. La Botte compte les pas réels et conserve son plafond de cinq déclenchements.

## #163 · Démo et courbe M0 · 17 décembre 2026 · Codex

Chaque ligne couvre 2 000 parties, graines 2 001 à 4 000 incluses. Même protocole que #160, bot raisonnable, Rival 1, E0R3, alternance A/B, Aurun seul ou avec Dagslys, 3 ou 10 reliques. Contrôle hors Découverte sauf mention contraire. Catalogue en mémoire. Reproduction par les cas explicites de `RunSimulation.Control163`. Le témoin utilise la courbe et Aurun de 0.84.0.

### Démo R14

Toutes les parties commencées comptent, même les défaites précoces. Un seul déclenchement allié suffit, identifié par `AwakeningAction >= 0` sur une recrue 3★ hors invocation. Les deux sièges comptent ensemble. Le dernier combat est inclus.

| Profil | Victoires à R14 | Au moins un Éveil |
|---|---:|---:|
| Solo de contrôle | 1 577 | 1 623 (81,15 %) |
| Duo de contrôle | 1 929 | 1 938 (96,90 %) |
| Solo neuf en Découverte | 1 920 | 1 821 (91,05 %) |
| Duo neuf Aurun et Fab | 1 919 | 1 939 (96,95 %) |

La cible de 60 % est dépassée sans modifier les portes ni garantir une Taverne. Ces chiffres mesurent le déclenchement dans le moteur. Il reste à observer si les novices le remarquent.

### Victoires à R22 et coût par acte

| Mode | Témoin | Aurun seul modifié | Aurun, courbe et plafond | Écart total |
|---|---:|---:|---:|---:|
| Solo | 632 (31,60 %) | 646 (32,30 %) | 662 (33,10 %) | +1,50 pt |
| Duo | 578 (28,90 %) | 589 (29,45 %) | 594 (29,70 %) | +0,80 pt |

Après le renfort, le réglage de la courbe ajoute 0,80 point en solo et 0,25 en duo. Le bot de contrôle ne revend pas les fusions. Les écarts restent sous les seuils sur cet échantillon.

Les cellules donnent les **éliminations / points de Voile perdus**. Mesure juste avant et après application de chaque résultat, revanches comprises. On compte uniquement les baisses, limitées au solde disponible, avant la résolution des mystères. Les soins ne compensent pas les pertes antérieures.

| Mode | I · R1–7 | II · R8–14 | III · R15–22 |
|---|---:|---:|---:|
| Solo témoin | 1 / 3 303 | 335 / 20 689 | 1 032 / 31 000 |
| Solo #163 | 1 / 3 322 | 422 / 23 653 | 915 / 26 656 |
| Duo témoin | 0 / 2 286 | 49 / 6 346 | 1 373 / 42 023 |
| Duo #163 | 0 / 2 416 | 71 / 7 320 | 1 335 / 40 831 |

Coefficients de base R6/R7 de 78/147 à 79/145, R14/R15 de 101/158 à 106/152. En solo neuf hors Découverte, les multiplicateurs entiers passent de 53/101 à 54/100 et de 69/109 à 73/104. Les autres salles gardent leur réglage. Un essai à 87/141 faisait perdre ou annuler 91 combats solo sur 974 à R6 contre 64 sur 2 064 à R7. La correction plus légère conserve la hiérarchie solo.

| Combats perdus ou nuls / combats joués | R6 élite | R7 | R14 | R15 |
|---|---:|---:|---:|---:|
| Solo témoin | 47/989 | 116/2 115 | 615/2 279 | 885/1 664 |
| Solo #163 | 51/998 | 114/2 113 | 922/2 499 | 604/1 577 |
| Duo témoin | 94/1 046 | 10/2 010 | 105/2 056 | 968/1 951 |
| Duo #163 | 107/1 063 | 10/2 010 | 204/2 133 | 877/1 929 |

En solo, le taux de perte passe de 36,89 % à 38,30 % entre R14 et R15, contre 26,99 % à 53,19 % auparavant. Le prix du lissage est visible en acte II, avec 87 éliminations solo supplémentaires. En duo, le gardien R7 reste beaucoup plus facile que l’élite. Le saut R14–15 diminue mais reste marqué (9,56 % à 45,46 %). Les visites ne figurent pas dans les dénominateurs.

### Revente assistée

Dès R8, deux communes à 1 lueur forment une 2★ qui se revend 2. Sa marge est nulle. Quatre communes forment en réalité une **3★** par fusion de deux paires. Cinq copies sur les neuf sont offertes. La revente à 6 dégageait donc 2 lueurs.

Le bot dédié dépense son épargne dès R8, privilégie les communes à plein tarif déjà présentes puis les nouvelles, et revend dès la quatrième acquisition suivie. Chaque série démarre sans exemplaire détenu. Il joue les offres, limites de banc, relances et revenants du moteur. La marge directe des ventes conclues soustrait les quatre achats, sans attribuer les relances partagées ni les invendus à une vente. Elle mesure le gain de la combine, pas le solde de toute la partie. Les deux sièges sont cumulés par partie.

| Mode | Parties avec vente | Ventes avant | Marge cumulée | Moyenne par départ | Ventes après | Marge après |
|---|---:|---:|---:|---:|---:|---:|
| Solo | 1 250 (62,50 %) | 6 035 | +12 070 | +6,035 | 5 466 | 0 |
| Duo | 1 093 (54,65 %) | 3 012 | +6 024 | +3,012 | 2 810 | 0 |

Le seuil de +5 est dépassé en solo. Les deux modes plafonnent cette revente à 4. La 3★ ordinaire reste à 6. Le contrôle avant plafond se reproduit sur les mêmes paramètres en retirant uniquement le cas spécial de `SellValue`.

### Compatibilité

Le protocole passe à 10. Les anciens journaux concernés redémarrent au début du combat (lecture v3, sauvegarde v14). Les deux empreintes modifiées correspondent à R7 dans les tests de présentation et de combat, après le passage de 147 à 145. Même issue et même durée pour la formation de référence. Les empreintes R1–6, historiques et de catalogue sont conservées.

## #160 · Progression et défaites par acte · 17 décembre 2026 · Codex

Contrôle indépendant `RunSimulation.Control160`, graines 2 001 à 4 000 incluses dans chaque mode. Base générée en mémoire, bot raisonnable, Rival 1, M0, E0R3, profil neuf hors Découverte. Aurun seul avec 3 reliques dans la réserve, ou avec Dagslys et 10 reliques. Les deux modes utilisent les mêmes graines. Le bot alterne A et B séparément pour les Éveils et les mystères, en commençant par A sur graine paire et B sur graine impaire. En rencontre, les deux sièges proposent le même choix. Si le moteur le refuse, le bot essaie l’autre, puis passe. Les graines et la stratégie ont changé depuis #159, ce qui empêche d’isoler l’effet du charme par comparaison directe.

| Mode | Victoires | 3★ visée | 3★ déployée | Éveil déclenché | Combats après le premier Éveil | Moyenne après activation |
|---|---:|---:|---:|---:|---:|---:|
| Solo | 632/2 000 (31,60 %) | 1 996 | 1 712 | 1 712 (85,60 %) | 8 558 | 5,00 |
| Duo | 578/2 000 (28,90 %) | 2 000 | 1 961 | 1 961 (98,05 %) | 11 828 | 6,03 |

Chaque étape compte au plus une fois par partie, sièges réunis. « Visée » désigne un achat réussi alors que le joueur possède déjà la même recrue à 2★, banc compris. Cet indicateur ne mesure pas une intention humaine. « Déployée » exige une 3★ alliée dans un combat, hors invocation. Le déclenchement vient de l’action enregistrée par le simulateur. Les combats suivants incluent les revanches et excluent les visites et le combat de première activation. La moyenne porte sur les seules parties avec activation.

| Mode et mesure | Acte I (R1–7) | Acte II (R8–14) | Acte III (R15–22) | Total |
|---|---:|---:|---:|---:|
| Solo · éliminations | 1 | 335 | 1 032 | 1 368 |
| Duo · éliminations | 0 | 49 | 1 373 | 1 422 |
| Solo · combats perdus ou nuls | 532 | 2 226 | 3 082 | 5 840 |
| Duo · combats perdus ou nuls | 285 | 629 | 4 042 | 4 956 |

L’acte III concentre 75,44 % des éliminations solo et 96,55 % en duo. Sur ce panel, toutes les équipes qui ont déployé une 3★ ont déclenché au moins un Éveil avant la fin. Cela ne garantit ni une activation de chaque recrue ni une activation dès son premier combat.

## #159 · Essence partagée · 17 décembre 2026 · Codex

Aurun gagne 2 dégâts et 2 PV de soin par niveau après le premier, de 14/10 à 22/18. Les deux ultimes de remplacement gardent leurs valeurs.

Mesure hors Unity avec `RunSimulation.Play`, base générée en mémoire, bot raisonnable, Rival 1, M0, E0R3, profil sans achat et hors Découverte. Même panel de graines 10 001 à 12 000 par mode et par version. La réserve compte 3 reliques en solo et 10 en duo avec Dagslys.

| Mode | Témoin | Avec progression | Écart |
|---|---:|---:|---:|
| Solo | 574/2 000 (28,70 %) | 599/2 000 (29,95 %) | +1,25 pt |
| Duo | 501/2 000 (25,05 %) | 517/2 000 (25,85 %) | +0,80 pt |

Les deux écarts respectent la marge de 3 points. Sur la base sérialisée du dépôt, seuls les journaux de référence des salles 5 à 7 changent, au niveau 2. La salle 6 dure 168 tics au lieu de 180. Les vainqueurs restent identiques. Les annotations d’Éveil sont ajoutées à la lecture, après calcul de l’empreinte.

## #157 · Visites, héros et Éveils · 17 décembre 2026 · Codex

### Parties complètes

Mesures hors Unity sur base générée en mémoire, avec `RunSimulation.Play`, Rival 1, bot raisonnable, M0, E0R3, graines 1 à 2 000 incluses. Le témoin est le code de départ de la branche, avant application du lot Antigravity. Aurun est titulaire et Dagslys l’accompagne en duo. Le profil complet a quatre talents, option 1, et les sept améliorations. La réserve est celle du jeu dans les quatre premières lignes. Le mode historique sans Offrande sert de contrôle. Le bot gère son étal avant de valider la prochaine porte, y compris lors des visites. Les gains sont en points de victoire.

| Configuration | Avant | #157 | Écart |
|---|---:|---:|---:|
| Solo vierge, 3 reliques | 117/2 000 · 5,85 % | 555/2 000 · 27,75 % | +21,90 |
| Solo complet, 10 reliques | 1 125/2 000 · 56,25 % | 1 154/2 000 · 57,70 % | +1,45 |
| Duo vierge, 10 reliques | 384/2 000 · 19,20 % | 562/2 000 · 28,10 % | +8,90 |
| Duo complet, 10 reliques | 844/2 000 · 42,20 % | 923/2 000 · 46,15 % | +3,95 |
| Solo vierge, sans Offrande | 162/2 000 · 8,10 % | 518/2 000 · 25,90 % | +17,80 |
| Solo complet, sans Offrande | 904/2 000 · 45,20 % | 931/2 000 · 46,55 % | +1,35 |
| Duo vierge, sans Offrande | 260/2 000 · 13,00 % | 506/2 000 · 25,30 % | +12,30 |
| Duo complet, sans Offrande | 686/2 000 · 34,30 % | 776/2 000 · 38,80 % | +4,50 |

En Découverte, le profil neuf gagne **700/2 000 (35 %)**. La sélection restreinte désactive les Offrandes. Sur les sept héros complets, 1 000 graines chacun avec puis sans Offrande, **7 696/14 000 (54,97 %)** contre 52,66 % pour #155, soit +2,31 points. Le duo de l’interface utilise toujours la réserve complète. Les résultats décrivent le bot sur ces graines, sans garantie statistique pour les joueurs.

### Réglages mesurés

Les visites ne donnent ni XP, ni prime de victoire, ni butin de combat, ni variation de série. Les gains de la salle et le revenu du round suivant subsistent. La [courbe du héros](design/heros-et-progression.md) ajoute 35 % de PV et d’ATQ de base par niveau. Le plafond méta passe de 41 à 15 % de PV. Fil d’Ariane offre une relance après Mystère. Chaque siège conserve un seul veto par acte.

Les coefficients suivants multiplient la courbe #155 avant les corrections historiques du duo. Les divisions entières arrondissent vers le bas. À 100 % de la courbe initiale, après retrait des choix 2★ et avec la nouvelle progression, le premier essai sans Offrande E0R0 donne 0 et 1 victoire sur 500, profils vierge et complet. Le coefficient de 90 % du brouillon n’a pas été repris.

| Mode | Essais | Coefficient retenu |
|---|---|---:|
| Solo sans Offrande | 75 % donne 19,8 % de victoires à vide sur 500 graines E0R3 | 72 % |
| Solo, réserve de 3 | À 72 %, 388/2 000 victoires à vide. À 69 %, 275/1 000 | 69 % |
| Solo, réserve de 4 à 7 | À 72 % et 6 reliques, 1 088/2 000 au profil complet | 72 % |
| Solo, réserve de 8 à 10 | À 72 %, 1 248/2 000 au complet. À 74 %, 580/1 000 | 74 % |
| Découverte | 220/1 000 à 60 % et 337/1 000 à 55 % sur le banc exploratoire | 55 % |
| Duo, réserve complète | À 65 %, 312 et 480 victoires sur 1 000. À 67 %, 241 et 441 | 66 % |
| Duo sans Offrande | À 60 %, 267 et 415 sur 1 000. À 61 %, 242 et 386 | 61 % sur les trois actes |

### Contrôles de régression

`RunSimulation.Progression157` reproduit les profils de référence. `AwakeningIsolatedBalance` compare 114 000 combats sur plateaux appariés. Les [76 Éveils mesurés](design/lot-b-profondeur.md) ajoutent de **1,1 à 5,6 points** de victoire en combat isolé. Le protocole porte sur une recrue 3★ déjà déployée.

Les empreintes de parcours du Rival changent avec les visites sans combat. Les vagues fixes recalibrées modifient les journaux des modes 7 et 22 et les sept relectures de présentation. Le test `ManorReferenceTeam` avait sept écarts préexistants hors Unity. Il mesure désormais Aurun avec l’XP des rounds précédents contre les ennemis au coefficient du round. Les durées mesurées sont 90, 120, 100, 144, 252, 168 et 380 instants, six victoires puis une défaite. Les 22 références brutes de `BalanceToolTests` restent inchangées.

## #155 · Étoiles et rattrapage · 17 décembre 2026 · Codex

[Comparatif complet et protocole](design/etoiles-et-rattrapage.md) · 280 000 parties solo, 10 couples E/R, M0 et M4, graines 1 à 1 000 de #151/#154.

**E0R3 retenu par défaut en jeu.** En M0, les victoires progressent de 48,19 % à 52,66 % (+4,47 points), les parties avec une 3★ de 79,40 % à 80,41 % et les sorties de blocage de 48,35 % à 67,35 %. Les victoires dès la première revanche passent de 33,57 % à 58,42 % des blocages. En M4, 9,29 % → 11,48 % de victoires et 48,63 % → 60,44 % de sorties.

Le bot a une 3★ dans toutes ses victoires. E1R0 (79,95 %), E2R0 (65,34 %) et E3R3 (87,03 %) dépassent le plafond M0 de 54,19 %. Ces réglages restent jouables depuis les Options pour confronter la simulation au ressenti de Woody.

## #154 · Peuple gobelin · 17 décembre 2026 · Codex

Même protocole que #151. Exécution hors Unity du calcul de `RunSimulation.PrincipalWinRates`, parallélisé par profil, graines 1 à 1 000, solo M0, Rival 1, bot raisonnable. La famille dominante est recalculée au dernier combat de chaque partie. La moyenne inclut les parties sans famille active et exclut les deux profils incomplets. Le témoin avant réglage reproduit #151. Deux passages du réglage retenu donnent les mêmes totaux.

| Arbres complets | Avant | Après |
|---|---:|---:|
| Gobelins dominants, témoin | 368/672 | 322/675 |
| Gobelins dominants, expédition | 453/672 | 399/683 |
| Gobelins dominants, ensemble | 821/1 344 (61,09 %) | 721/1 358 (53,09 %) |
| Toutes les parties | 7 030/14 000 (50,21 %) | 6 747/14 000 (48,19 %) |
| Écart à la moyenne, avant arrondi | +10,87 points | **+4,90 points** |

Le mana de départ et le don à tous à la mort passent respectivement de 5/6 à **1/1 au seuil 2** et de 15/20 à **6/8 au seuil 4**. Les réactions au premier Ultime et les seuils 6 et 8 restent inchangés. Brikk passe de 5 à 4 en vitesse et de 40 à 46 PV pour espacer ses actions tout en préservant sa survie. Ses compétences et son coût restent identiques.

Le seuil 4 seul à 6/7 laisse +10,36 points. Même à 1/1 et 5/6 sans toucher aux recrues, il reste +6,87 points. Avec Brikk à 4 en vitesse et 40 PV, le profil intermédiaire descend à 227 victoires pour un minimum de 230. À 46 PV, conserver le départ à 15 au seuil 4 laisse +5,22 points et conserver le don à 20 laisse +5,12 points.

Les 16 profils restent à cinq points ou moins de #148. Aurun Steinhart neuf et intermédiaire gagnent 62 et 231 fois. Dans l’ordre du tableau #151, les titulaires complets gagnent 430, 447, 445, 451, 401, 439 et 408 fois en témoin, puis 546, 508, 589, 532, 532, 498 et 521 fois en expédition. Catalogue réduit #137 sur les mêmes graines, 63 et 255 victoires, puis 445, 458, 453 et 477 en témoin et 535, 524, 621 et 538 en expédition.

**Limites.** La moyenne recule de 2,02 points. Terre (55,65 %) et Esprits (54,29 %) dépassent toujours la borne haute, comme en #151. Sur les graines 1 001 à 2 000, réservées à un contrôle après réglage, les Gobelins gagnent 695/1 315 parties (52,85 %) contre 6 512/14 000 (46,51 %) en moyenne. L’écart de +6,34 points dépasse la cible sur ce second échantillon. Le taux gobelin varie peu, mais la moyenne est plus basse.

## #151 · Profondeur · 16 décembre 2026 · Codex

Protocole #148, RunSimulation.PrincipalWinRates hors Unity. Bot raisonnable, solo M0, Rival 1, graines 1 à 1 000 pour chacun des 16 profils. Les écarts en points comparent chaque profil à #148.

| Titulaire complet | Témoin | Écart | Expédition | Écart |
|---|---:|---:|---:|---:|
| Aurun Steinhart | 45,3 % | −1,0 | 56,3 % | +0,5 |
| Dagslys | 45,7 % | +0,7 | 53,2 % | +2,7 |
| Peikko | 47,1 % | +3,9 | 59,7 % | +2,1 |
| Dorchadas | 47,4 % | +0,5 | 55,6 % | +1,8 |
| Fab | 42,0 % | −1,2 | 55,3 % | +0,4 |
| Sœur Lysanne | 45,9 % | −1,7 | 52,4 % | −0,1 |
| Yunnah | 42,8 % | −1,1 | 54,3 % | −1,2 |

Aurun Steinhart neuf 6,8 % (−1,8), intermédiaire 24,7 % (−3,3). Les 16 profils respectent la marge de 5 points. Catalogue réduit #137, mêmes graines, 10 000 parties supplémentaires. Neuf et intermédiaire 69 et 264 victoires. Aurun Steinhart, Dagslys, Peikko et Dorchadas complets 474, 486, 465 et 496 en témoin, puis 542, 546, 643 et 565 en expédition.

### Famille dominante au dernier combat

Sur les 14 000 parties à arbre complet, le classement retient le plus de paliers atteints, puis le plus de membres avec pierres, puis le premier identifiant par ordre ordinal. Une partie compte une fois. Les colonnes donnent les victoires sur le nombre de parties et le taux.

| Identifiant | Témoin | Expédition | Ensemble |
|---|---:|---:|---:|
| atelier | 629/1382 (45,5 %) | 685/1245 (55,0 %) | 1314/2627 (50,0 %) |
| aucune | 19/298 (6,4 %) | 21/215 (9,8 %) | 40/513 (7,8 %) |
| celeste | 630/1377 (45,8 %) | 796/1402 (56,8 %) | 1426/2779 (51,3 %) |
| chope | 219/555 (39,5 %) | 290/591 (49,1 %) | 509/1146 (44,4 %) |
| dormeur | 1/5 (20,0 %) | 2/5 (40,0 %) | 3/10 (30,0 %) |
| esprits | 103/190 (54,2 %) | 119/197 (60,4 %) | 222/387 (57,4 %) |
| gobelins | 368/672 (54,8 %) | 453/672 (67,4 %) | 821/1344 (61,1 %) |
| labyrinthe | 128/296 (43,2 %) | 159/315 (50,5 %) | 287/611 (47,0 %) |
| neant | 172/356 (48,3 %) | 218/393 (55,5 %) | 390/749 (52,1 %) |
| ordre | 315/691 (45,6 %) | 406/757 (53,6 %) | 721/1448 (49,8 %) |
| prismatiques | 57/118 (48,3 %) | 77/129 (59,7 %) | 134/247 (54,3 %) |
| reflets | 280/577 (48,5 %) | 346/608 (56,9 %) | 626/1185 (52,8 %) |
| terre | 241/483 (49,9 %) | 296/471 (62,8 %) | 537/954 (56,3 %) |

Le Peuple gobelin arrive en tête des familles courantes. Son gain de mana au départ et à la mort a été réduit à 5/6 au seuil 2 et 15/20 au seuil 4. Céleste et Atelier sont plus fréquents. La fréquence et la réussite ne désignent donc pas la même famille. Le classement final favorise les compositions montées tard et dépend du héros. Il ne permet pas de conclure à l’absence d’avantage causal. Surveiller les Gobelins en parties à composition imposée. Les dix plateaux dominés par le Dormeur sont insuffisants pour juger Paul.

**Contrôle gobelin.** Une compilation temporaire hors Unity désactive les gains de mana au départ et à la mort et les réactions gobelines au premier Ultime, en gardant la couleur prismatique. Sur les mêmes 14 000 parties complètes, le nombre de victoires passe de 7 030 à 6 899 (−0,94 point). En conservant les 1 344 couples profil et graine classés Gobelins dans la version jouable, on passe de 821 à 758 victoires (61,1 à 56,4 %, soit −4,7 points). Même sans ces effets, le groupe reste au-dessus de la moyenne. Ce contrôle conserve la sélection initiale des parties, mais le plateau peut changer après un combat différent.

## #148 · Économie et contenu · 16 décembre 2026 · Codex

Même protocole que #138. Exécution .NET hors Unity de la boucle de RunSimulation.PrincipalWinRates par profil, catalogue généré en mémoire, graines 1 à 1 000, Rival 1, solo M0, 22 rounds. Les écarts en points comparent chaque résultat à sa propre référence #138.

| Titulaire | Témoin | Écart | Expédition | Écart |
|---|---:|---:|---:|---:|
| Aurun Steinhart | 46,3 % | +0,9 | 55,8 % | +1,5 |
| Dagslys | 45,0 % | −0,5 | 50,5 % | −0,2 |
| Peikko | 43,2 % | −3,7 | 57,6 % | −0,6 |
| Dorchadas | 46,9 % | +0,9 | 53,8 % | −1,9 |
| Fab | 43,2 % | −0,6 | 54,9 % | −2,6 |
| Sœur Lysanne | 47,6 % | +1,1 | 52,5 % | +0,1 |
| Yunnah | 43,9 % | −2,7 | 55,5 % | +0,3 |

Aurun Steinhart neuf gagne 86 parties (−0,9 point), à mi-parcours 280 (+0,8). Les 16 configurations restent à moins de 5 points. Le bot quitte les mystères et prend la première récompense. Ces chiffres ne mesurent donc pas l’avantage des achats ciblés en Taverne ou des deux places supplémentaires.

Contrôle complémentaire sur les 10 profils du catalogue réduit de #137, avec les règles de #148. Aurun Steinhart neuf puis intermédiaire donne 93 et 285 victoires. Dans l’ordre Aurun Steinhart, Dagslys, Peikko et Dorchadas, les profils complets donnent 457, 455, 459 et 484 en témoin, puis 541, 503, 601 et 560 en expédition. Ces 10 000 parties servent au contrôle de reproductibilité.

**Réglage.** Dès l’acte II, les communes perdent 14 points de tirage, avec un plancher à 5 %. Les rares récupèrent ces points pour compenser la fusion par deux. Les épiques prennent autant de points que le rang sur les peu communes en acte II, puis le rang + 2 en acte III. Les légendaires prennent également le rang en points en acte III. Voir le [barème des offres et des réserves](design/lot-a-economie.md).

## #138 · Sept héros · 15 décembre 2026 · Codex

Même protocole que #137, graines 1 à 1 000, Rival 1, bot Raisonnable, solo M0 sur 22 rounds, 7 améliorations et choix 1/1/1/1. La colonne Expédition ouvre les 10 reliques et 10 moteurs. Les écarts sont en points par rapport à Aurun Steinhart dans la même colonne.

| Titulaire | Témoin | Écart | Expédition | Écart |
|---|---:|---:|---:|---:|
| Aurun Steinhart | 45,4 % | — | 54,3 % | — |
| Dagslys | 45,5 % | +0,1 | 50,7 % | −3,6 |
| Peikko | 46,9 % | +1,5 | 58,2 % | +3,9 |
| Dorchadas | 46,0 % | +0,6 | 55,7 % | +1,4 |
| Fab | 43,8 % | −1,6 | 57,5 % | +3,2 |
| Sœur Lysanne | 46,5 % | +1,1 | 52,4 % | −1,9 |
| Yunnah | 46,6 % | +1,2 | 55,2 % | +0,9 |

Le catalogue étendu modifie les rotations de boutique. Aurun Steinhart neuf gagne 95 fois et à mi-parcours 272 fois. En retirant les nouvelles entrées pour le contrôle hors Unity, les dix mesures #137 sont reproduites à l’identique, dont 86 et 274 pour ces deux profils.

Fab coûte 3 comme Seredon et gagne 21 PV comme titulaire. Lysanne et Yunnah coûtent 2 et gagnent respectivement 36 et 30 PV comme titulaires. Yunnah titulaire gagne aussi 2 ATQ. Ces corrections précèdent les choix d’arbre. Les [paliers et affinités](design/heros-et-progression.md) précisent les effets.

## #137 · Choix du héros principal · 15 décembre 2026 · Codex

Chaque ligne utilise les mêmes 1 000 graines (1 à 1 000) en solo, Menace 0, sur 22 rounds. Le bot Raisonnable affronte le Rival de référence de #133. Le profil complet a 7 améliorations du Domaine et les 4 premières options (1/1/1/1), soit +41 % de PV pour le groupe. La simulation utilise des entiers. Les écarts en points sont calculés par rapport à Aurun Steinhart dans la même colonne.

| Héros complet | Témoin sans reliques ni moteurs | Écart | Expédition avec 10 reliques et 10 moteurs disponibles | Écart |
|---|---:|---:|---:|---:|
| Aurun Steinhart | 466/1 000 (46,6 %) | — | 536/1 000 (53,6 %) | — |
| Dagslys | 464/1 000 (46,4 %) | −0,2 | 507/1 000 (50,7 %) | −2,9 |
| Peikko | 452/1 000 (45,2 %) | −1,4 | 571/1 000 (57,1 %) | +3,5 |
| Dorchadas | 498/1 000 (49,8 %) | +3,2 | 549/1 000 (54,9 %) | +1,3 |

**Témoins Aurun Steinhart inchangés.** Sans Découverte, reliques ni moteurs, le profil neuf gagne 86 parties (8,6 %) et le profil à mi-parcours 274 (27,4 %). Les six premiers achats de la séquence TDDTDDTDDTD donnent deux paliers et quatre améliorations.

**Méthode.** Le test explicite RunSimulation.PrincipalWinRates exécute 10 000 parties et affiche les dix résultats ensemble. En expédition, le bot prend la première offre. La première carte du Seuil favorise le Balancier pour Dagslys, le Compas pour Peikko et le Givre pour Dorchadas quand ils sont disponibles. La Fiole fêlée en première position pour Peikko donnait 594 victoires (+5,8 points). Le Compas respecte la marge de 4 points et profite à sa Source. Cette comparaison porte sur la configuration indiquée, pas sur les 16 combinaisons par héros.

**Réglages de base.** Avant le bonus de groupe, Dagslys a 59 PV et 6 ATQ, Peikko 73 PV et 6 ATQ, Dorchadas 65 PV et 6 ATQ. Les trois commencent à l’arrière. Aurun Steinhart conserve 70 PV et 6 ATQ. En boutique, les quatre valent 2 Lueurs quand ils sont recrutables. Le [détail des arbres](design/heros-et-progression.md#3-les-héros) précise les options et les seuils de déblocage.

Voir les [réglages du Rival et les simulations solo et duo](design/rival.md#réglages-appliqués) pour la courbe de revenus et les résultats de #065.

Mise à jour #111 · Codex · 15 décembre 2026. La campagne complète dure 22 rounds. Les sections 2 à 4 décrivent le catalogue et la boutique actuels. Les calculs du premier Manoir sur 7 rounds (§5 à 10) et le journal daté restent des références historiques.

## #136 · Builds cassés lot 2 : 10 objets moteurs, Trésor/Marchand 1 parmi 3 et 4 dernières reliques · 15 décembre 2026 · Antigravity

Mesure hors Unity (`RunSimulation.RelicWins` et `RunSimulation.RelicControls`, catalogue en mémoire, Rival 1, **1 000 graines** : 1–1 000 en solo, 1 201–2 200 en duo).

### Témoins sans relique ni objet moteur (`relicPool = 0`, `engineItemPool = 0`)

Strictement inchangés par rapport à #134 et #135 :
- **Solo M0** : neuf **86 (8,6 %)** · mi-parcours **274 (27,4 %)** · complet **466 (46,6 %)**.
- **Solo complet** : M4 **90 (9,0 %)** · M5 **75 (7,5 %)**.
- **Duo complet M0 (1 201–2 200, sans relais)** : **238 (23,8 %)**.

### 10 reliques d’expédition (Lot 2 complet : Trésor/Marchand 1 parmi 3 + 10 objets moteurs, 1 000 graines)

Profils alignés sur le déblocage progressif (`CampProfile` v6) : **Neuf** (pool 3 reliques / 2 moteurs), **Mi-parcours** (34 Archives, pool 5 reliques / 6 moteurs), **Complet** (pool 10 reliques / 10 moteurs, `Bot.Archetype`).

| Relique de départ | Neuf M0 | Mi-parcours M0 | Complet M0 | Complet M4 | Complet M5 | R14 méd. | R22 méd. | `N_eff` |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| *Témoin sans relique (#134)* | *86 (8,6 %)* | *274 (27,4 %)* | *466 (46,6 %)* | *90 (9,0 %)* | *75 (7,5 %)* | — | — | — |
| **Mèche de suie** (`SootFuse`) | 53 (5,3 %) | 281 (28,1 %) | 507 (50,7 %) | **178 (17,8 %)** *(−0,2 pt)* | 161 (16,1 %) | 250 | **288** *(+8)* | 507,0 |
| **Balancier fou** (`MadPendulum`) | 78 (7,8 %) | 327 (32,7 %) | **616 (61,6 %)** *(+1,6 pt)* | 207 (20,7 %) | 186 (18,6 %) | 228 | 270 | 616,0 |
| **Bourse du percepteur** (`CollectorPurse`) | 91 (9,1 %) | 335 (33,5 %) | 590 (59,0 %) | 209 (20,9 %) | 201 (20,1 %) | 240 | **284** *(+4)* | 590,0 |
| **Fiole fêlée** (`CrackedVial`) | 225 (22,5 %) | 362 (36,2 %) | **612 (61,2 %)** *(+1,2 pt)* | 226 (22,6 %) | 220 (22,0 %) | 228 | 276 | 612,0 |
| **Sifflet de Gromvir** (`GromvirWhistle`) | 89 (8,9 %) | 309 (30,9 %) | **653 (65,3 %)** *(+5,3 pts)* | 253 (25,3 %) | **244 (24,4 %)** *(+2,4 pts)* | 216 | 250 | 653,0 |
| **Miroir fendu** (`SplitMirror`) | 72 (7,2 %) | 322 (32,2 %) | 556 (55,6 %) | 182 (18,2 %) | 168 (16,8 %) | 228 | 264 | 556,0 |
| **Clou de cercueil** (`CoffinNail`) | 111 (11,1 %) | 347 (34,7 %) | 590 (59,0 %) | 225 (22,5 %) | 208 (20,8 %) | 228 | **285** *(+5)* | 590,0 |
| **Compas d’arpenteur** (`SurveyorCompass`) | 91 (9,1 %) | 329 (32,9 %) | 585 (58,5 %) | 215 (21,5 %) | 210 (21,0 %) | 252 | **295** *(+15)* | 585,0 |
| **Givre d’horloge** (`ClockworkFrost`) | 63 (6,3 %) | 289 (28,9 %) | 564 (56,4 %) | 185 (18,5 %) | 169 (16,9 %) | 252 | **288** *(+8)* | 564,0 |
| **Cloche des revenants** (`RevenantBell`) | 131 (13,1 %) | 392 (39,2 %) | **677 (67,7 %)** *(+7,7 pts)* | 280 (28,0 %) | 209 (20,9 %) | 228 | 280 | 677,0 |
| **Moyenne des 10 reliques** | **100,4 (10,0 %)** | **329,3 (32,9 %)** | **595,0 (59,5 %)** | **216,0 (21,6 %)** | **197,6 (19,8 %)** | **236** | **278** | **4 402,2** *(global)* |

- **Duo libre M0 (graines 1 201–2 200, profil complet, choix disjoints, sans relais)** : témoin **238 (23,8 %)** → Lot 2 **414 (41,4 %)** *(+17,6 pts)*.

### 10 objets moteurs équipables (donnés isolément au R1, sans relique, 1 000 graines)

Mesurés sur le même bot `Raisonnable` que le témoin (avec placement synergique de l’objet moteur), afin d’isoler l’effet pur de chaque objet :

| Objet moteur | Rareté | Empl. | Neuf M0 | Mi-parcours M0 | Complet M0 | Écart Complet vs témoin (466) |
|---|---|---|---:|---:|---:|---:|
| **Dard d’alambic** (`dard`) | Commun moteur | Arme | 161 (16,1 %) | 379 (37,9 %) | 548 (54,8 %) | +82 (+8,2 pts) |
| **Marteau d’égide** (`marteau_egide`) | Commun moteur | Arme | 128 (12,8 %) | 305 (30,5 %) | 492 (49,2 %) | +26 (+2,6 pts) |
| **Clochette de rebond** (`clochette`) | Commun moteur | Parure | 139 (13,9 %) | 341 (34,1 %) | 531 (53,1 %) | +65 (+6,5 pts) |
| **Botte de roque** (`botte_roque`) | Commun moteur | Parure | 109 (10,9 %) | 294 (29,4 %) | 484 (48,4 %) | +18 (+1,8 pt) |
| **Cendre vive** (`cendre_vive`) | Rare moteur | Parure | 101 (10,1 %) | 284 (28,4 %) | 471 (47,1 %) | +5 (+0,5 pt) |
| **Rouage de survitesse** (`rouage`) | Rare moteur | Arme | 103 (10,3 %) | 301 (30,1 %) | 479 (47,9 %) | +13 (+1,3 pt) |
| **Prisme d’écho** (`prisme_echo`) | Rare moteur | Parure | 101 (10,1 %) | 293 (29,3 %) | 480 (48,0 %) | +14 (+1,4 pt) |
| **Balance dorée** (`balance_doree`) | Rare moteur | Parure | 223 (22,3 %) | 463 (46,3 %) | **647 (64,7 %)** | **+181 (+18,1 pts)** |
| **Siphon d’encre** (`siphon_encre`) | Rare moteur | Arme | 96 (9,6 %) | 280 (28,0 %) | 479 (47,9 %) | +13 (+1,3 pt) |
| **Cachet de cire caméléon** (`cachet_cameleon`) | Rare moteur | Parure | 153 (15,3 %) | 305 (30,5 %) | 503 (50,3 %) | +37 (+3,7 pts) |
| **Moyenne des 10 objets** | — | — | **131,4 (13,1 %)** | **324,5 (32,5 %)** | **511,4 (51,1 %)** | **+45,4 (+4,5 pts)** |

### Contrôle des bornes de `docs/design/combos-casses.md` §5.2 et points hors bornes signalés

- **Dans les bornes globales §5.2** :
  - Solo M0 global : **59,5 %** (cible **48–60 %**) ; écart par relique autour de la moyenne : **−8,8 pts à +8,2 pts** (toutes les 10 reliques dans **±12 pts** autour de la moyenne).
  - Solo M4 global : **21,6 %** (cible **18–30 %**) ; Solo M5 global : **19,8 %** (cible **12–22 %**).
  - Diversité effective `N_eff` : **4 402,2** au global et **507–677** par relique (cible **≥ 140**).
  - Durées médianes globales : **R14 = 236 tics**, **R22 = 278 tics** (cible **140–280 tics**).
- **Points hors bornes individuels signalés** :
  - **Solo M0 individuel > 60 %** : `Cloche des revenants` (**67,7 %**), `Sifflet de Gromvir` (**65,3 %**), `Balancier fou` (**61,6 %**), `Fiole fêlée` (**61,2 %**) — toutes restent dans ±12 pts de la moyenne (`59,5 %`), `Cloche des revenants` et `Sifflet de Gromvir` dépassant légèrement `65 %` (à surveiller si les joueurs trouvent le haut du lot trop facile).
  - **Solo M4 / M5 individuels** : `Mèche de suie` termine à **17,8 %** en M4 (−0,2 pt sous 18 %) ; `Sifflet de Gromvir` termine à **24,4 %** en M5 (+2,4 pts au-dessus de 22 %, bien sous l’alerte 35 %).
  - **Duo libre M0 (1 201–2 200)** : **41,4 %** (−3,6 pts sous la borne basse 45 % ; le bot duo joue sans relais ni coordination, et le gain +17,6 pts sur le témoin 23,8 % reste sain sans approcher 60 %).
  - **Durée médiane R22 individuelle > 280 tics** : 5 reliques se situent entre **284 et 295 tics** (contre une médiane globale à **278 tics**, loin du seuil d’alerte Silence à 340).
  - **Objet moteur isolé au R1** : `Balance dorée` culmine à **64,7 %** (+18,1 pts) lorsqu’elle est donnée gratuitement dès le Round 1 (cumul sur 21 combats). En partie réelle, c’est un `Rare moteur` (obtenu en Acte 2–3 ou au Marchand à 7 lueurs), déjà calibré à **+1 ATQ / +3 PV par tranche de 6 lueurs (max +8/+24)** et **+1 lueur/achèvement (max +2)**. Les moteurs de niche (`Cendre vive` +0,5 pt, `Siphon d’encre` +1,3 pt, `Rouage` +1,3 pt, `Prisme d’écho` +1,4 pt) restent discrets sur un bot générique sans relique mais explosent dans leur archétype dédié.

**Calibrations effectuées pendant #136.** `Balance dorée` ramenée de +1/+4 par 5 lueurs (cap +12/+48, max +3 lueurs/combat) à **+1/+3 par 6 lueurs (cap +8/+24, max +2 lueurs/combat)** ; `Clou de cercueil` ramené de 40 % (3..30, Aurun Steinhart +15) à **30 % (2..18, Aurun Steinhart +10)** ; `Cloche des revenants` limitée à **1 relance gratuite/round sur vente de coût ≥ 2 ou ★★+** et **3 ventes/préparation** (ferme l’exploit d’achat/vente gratuit à 1 lueur qui la montait à 72 % M0 / 36 % M4).

## #135 · Reliques d’expédition, Offrande du Seuil et 6 moteurs · 15 décembre 2026 · Codex + Antigravity

Mesure hors Unity avec `RunSimulation.RelicWins` et `RunSimulation.RelicControls`, catalogue en mémoire, Rival 1, 1 000 graines (1–1 000 en solo, 1 201–2 200 en duo). Les témoins sans relique (`relicPool = 0`, bot `Raisonnable`) restent bit-pour-bit identiques à #134 : solo M0 **86 / 274 / 466** (neuf / mi-parcours / complet), solo complet M4 **90** et M5 **75**, duo complet M0 (1 201–2 200) **238**.

Avec reliques (`Bot.Archetype`, profil complet 4 paliers + 7 Domaine, Offrande au R1 + Grandes Haltes R8/R15, choix d’arbre alignés sur la relique), chaque relique de départ est mesurée sur les mêmes 1 000 graines :

| Relique de départ | Solo M0 (cible 45–62 %) | Solo M4 (cible 18–30 %) | Solo M5 (cible 12–22 %) | Synergie Aurun Steinhart (#130/#131) |
|---|---:|---:|---:|---|
| *Témoin sans relique (#134)* | *466 (46,6 %)* | *90 (9,0 %)* | *75 (7,5 %)* | — |
| **Mèche de suie** (`SootFuse`) | 485 (48,5 %) | 201 (20,1 %) | 152 (15,2 %) | Aurun Steinhart Flamme pose Brûlure 3 (2 actions) sur l’Offensif |
| **Balancier fou** (`MadPendulum`) | 548 (54,8 %) | **178 (17,8 %)** *(−0,2 pt)* | 163 (16,3 %) | Aurun Steinhart gagne Hâte +30 % (2 actions) sur son Ultime |
| **Bourse du percepteur** (`CollectorPurse`) | 531 (53,1 %) | 184 (18,4 %) | 190 (19,0 %) | Économie universelle (intérêts 1/8, cap 8 ; relance à 2 dès 20 lueurs) |
| **Fiole fêlée** (`CrackedVial`) | 556 (55,6 %) | 190 (19,0 %) | 182 (18,2 %) | Les lances d’Aurun Steinhart posent 3 doses de Poison (3 actions) |
| **Sifflet de Gromvir** (`GromvirWhistle`) | 611 (61,1 %) | 229 (22,9 %) | 214 (21,4 %) | Amplifie Lien d’essence (Objet animé) et le don Peuple gobelin |
| **Miroir fendu** (`SplitMirror`) | 515 (51,5 %) | **161 (16,1 %)** *(−1,9 pt)* | 133 (13,3 %) | Double Assistance (+75 %) avec Aurun Steinhart Flamme/Néant et Reflets |
| **Moyenne des 6 reliques** | **541,0 (54,1 %)** | **190,5 (19,1 %)** | **172,3 (17,2 %)** | — |
| **Écart max − min** | **126 (12,6 pts)** | **68 (6,8 pts)** | **81 (8,1 pts)** | Cible M0 : ≤ 15 pts (±12 pts autour de la moyenne) |

**Duo libre M0 (graines 1 201–2 200, profil complet, sans relais automatisé).** Témoin sans relique **238/1 000 (23,8 %)** ; avec reliques (trios disjoints via prêt coopératif de la Bibliothèque, première carte choisie par chaque siège) **366/1 000 (36,6 %)** — gain net (+12,8 pts) tout en restant bien sous la borne haute (60 %).

**Courbe roguelite M0 sur les trois profils (#133/#134, 1 000 graines).**
- **Profil neuf (pool 3, témoin 8,6 %)** : `SootFuse` **10,4 %**, `MadPendulum` **11,2 %**, `CollectorPurse` **13,0 %** — le début reste exigeant.
- **Profil mi-parcours (pool 4, témoin 27,4 %)** : `SootFuse` **30,6 %**, `CollectorPurse` **36,0 %**, `MadPendulum` **37,3 %**, `CrackedVial` **39,3 %**.
- **Profil complet (pool 6, témoin 46,6 %)** : **48,5 % à 61,1 %** (tableau ci-dessus), déterminisme vérifié sur deux campagnes identiques.

**Reliques hors bornes signalées.** À M0 et M5, les 6 reliques sont toutes dans les bornes cibles (`45–62 %` et `12–22 %`, écart M0 de `12,6 pts`). À M4 (cible `18–30 %`), la moyenne est dans la cible (`19,1 %`), mais deux reliques terminent légèrement sous 18 % : **Balancier fou** (`17,8 %`, −0,2 pt) et **Miroir fendu** (`16,1 %`, −1,9 pt), les Contres/drain de mana et les ennemis renforcés freinant la montée en cadence avant le lot 2 d’objets moteurs.

**Déblocage progressif et garde-fous.** Un profil neuf démarre avec un pool de 3 reliques simples (`SootFuse`, `MadPendulum`, `CollectorPurse`) hors mode Découverte ; `CrackedVial` se débloque à 3 parties ou 12 Archives cumulées, `GromvirWhistle` en atteignant la Menace 1, `SplitMirror` en atteignant la Menace 2. En combat, la profondeur de cascade est bornée à `MaxChainDepth = 16` (64 réactions max par type), le plancher de délai descend à 5 tics sous `MadPendulum`, `GromvirWhistle` est plafonné à 3 activations/combat, `SplitMirror` à 4 `Bis` (+25 % jauge), et les dégâts indirects de reliques sur les boss (`RunPlan.IsBoss`) sont plafonnés à **15 % des PV max** par déclenchement.

## #134 · Terrain et contre-placement · 15 décembre 2026 · Codex

Même protocole que #133, hors Unity, avec `RunSimulation.Play` et le catalogue en mémoire. Chaque colonne de victoires porte sur les mêmes graines 1 à 1 000, Rival 1, Menace 0, sans Découverte ni relais. La colonne intermédiaire mesure ensemble les changements du bot raisonnable et des ennemis, avant compensation.

| Mode et profil | Victoires #133 | Placement seul | Après réglage | Round moyen final |
|---|---:|---:|---:|---:|
| Solo neuf | 92 | 54 | 86 | 11,37 |
| Solo mi-parcours | 260 | 229 | 274 | 15,51 |
| Solo complet | 457 | 392 | 466 | 18,04 |
| Duo neuf | 92 | 67 | 80 | 13,87 |
| Duo mi-parcours | 138 | 138 | 151 | 16,25 |
| Duo complet | 202 | 198 | 205 | 17,58 |

**Compensation.** Les PV et attaques après étoiles passent de 120 à 116 % aux R1–5 et de 80 à 78 % à R6 dans les deux modes. Les autres coefficients de #133 restent en vigueur. En solo neuf, les éliminations à R5 et R6 passent de 122 et 215 avant compensation à 58 et 151. Les trois taux solo et le round moyen du profil neuf respectent les intervalles de `RogueliteCurve`.

**Menaces.** Avec le profil complet, sur les mêmes 1 000 graines par niveau de M1 à M5, le solo donne 459, 343, 219, 90 et 75 victoires. Le duo donne 202, 163, 125, 79 et 54. L’écart entre M0 et M1 reste faible.

**Placement.** Chaque siège réserve les bonus dans l’ordre du tirage. L’Autel favorise les dégâts directs et les porteurs d’Ultime, la Source favorise les unités résistantes et rapides, la Brume protège un tank et la Pierre runique privilégie les appartenances familiales. Le premier porteur à score égal garde la priorité. Les Contres visibles permettent de couvrir la colonne de l’attaquant le plus puissant. Dès M3, le Rival privilégie les porteurs d’Ultimes compatibles. Les unités quittent ensuite les Ronces, les Braises et le Givre si une place sûre reste libre dans leur siège.

## #133 · Courbe roguelite · 15 décembre 2026 · Codex

Mesure hors Unity avec `RunSimulation.RogueliteCurve`, bot raisonnable, Rival 1, graines 1 à 1 000, Menace 0. Profils fixes avec la première option de chaque palier acquis, sans Découverte. En duo les sièges ont le même profil, sans coordination ni relais automatisé. Le round moyen inclut les victoires à R22.

| Profil | Arbre + Domaine | PV du groupe | Victoires solo | Round moyen solo | Victoires duo | Round moyen duo |
|---|---|---:|---:|---:|---:|---:|
| Neuf | 0 + 0 | +0 % | 92 (9,2 %) | 11,21 | 92 (9,2 %) | 13,38 |
| Mi-parcours | 2 + 4 | +22 % | 260 (26,0 %) | 14,72 | 138 (13,8 %) | 15,87 |
| Complet | 4 + 7 | +41 % | 457 (45,7 %) | 17,73 | 202 (20,2 %) | 17,40 |

**Vagues.** Les PV et attaques après étoiles passent à 120 % aux R1–5, 80 % à R6, 147 % à R7, 125 % aux R8–13, 101 % à R14, 158 à 182 % par pas de 4 aux R15–21 et 127 % à R22. Sur 1 000 départs solo neufs, 152 défaites à R6, 177 à R7 et 34 à R14. Avec tous les achats, ces nombres passent respectivement à 28, 14 et 45. En duo dès R8, appliquer 85 % du coefficient (75 % à R14) puis conserver les 65 % de PV hors boss de #126 et les 160 % des gardiens. Arrondi inférieur à chaque étape. Le duo reste plus difficile en fin de progression, avec 119 éliminations à R14 sur profil complet contre 199 dans un essai à 85 %. Sur ce même profil, R17 passe de 101 à 145 éliminations.

**Déblocages.** 40 Archives pour les paliers, 42 pour le Domaine. Le simulateur achète dès que possible dans cet ordre, T pour un palier et D pour une amélioration du Domaine, T–D–D–T–D–D–T–D–D–T–D. La sixième dépense porte le total à 34 Archives. Sur 100 profils solo indépendants, graines de départ 1, 101, …, 9 901 puis graines consécutives, Découverte sur les deux premières parties, les onze achats prennent **14,78 parties** en moyenne (12 à 19). Chaque partie terminée donne 1 Archive, plus une par tranche de 3 rounds atteints et une pour la victoire. Le score reste distinct.

**Options et Menaces.** Au maximum, les 16 combinaisons donnent 436 à 474 victoires. Les écarts isolés par palier sont de 2,5 / 0,6 / 0,5 / 0,3 points. En solo complet, les Menaces 1 à 5 donnent respectivement 450, 340, 228, 85 et 80 victoires sur 1 000. Les écarts M0–M1 et M4–M5 restent faibles sur cet échantillon.

## Arbre d’Aurun Steinhart

**#131 · 15 décembre 2026 · Codex**

Le bot Raisonnable joue en solo, Menace 0, avec le Rival de niveau 1 sur les graines 1 à 1 000. Chaque version cumule 25 000 parties sur les mêmes graines. Le témoin sans arbre reste à **426 victoires sur 1 000**. Les chiffres « avant » viennent d’une nouvelle mesure de la 0.55.0 sur les 1 000 graines. Le premier relevé de #130 portait sur 200 graines.

### Options isolées

Les trois autres paliers sont désactivés. Les écarts absolus sont exprimés en points de victoire.

| Palier | Option 1 · avant → après | Option 2 · avant → après | Écart avant → après |
|---|---|---|---:|
| Élément | Flamme 42,3 → 45,1 % | Néant 46,9 → 46,9 % | 4,6 → 1,8 |
| Lances | Portée 32,4 → 44,0 % | Braise 44,4 → 44,4 % | 12,0 → 0,4 |
| Garde | Rempart 42,1 → 42,7 % | Élan 41,9 → 41,9 % | 0,2 → 0,8 |
| Ultime | Jugement 42,3 → 44,5 % | Lien 42,5 → 42,5 % | 0,2 → 2,0 |

Flamme passe de 0 à 25 mana initial, soit 40 avec Élan. Portée conserve 100 % de l’ATQ et ajoute 4 dégâts fixes avec Céleste ou Flamme, 2 avec Néant. À +4 pour tous, Néant et Portée dépassaient 53 % dans plusieurs essais. Rempart passe de 12 à 14 de bouclier et Jugement de 12 à 14 dégâts pour relever les combinaisons les plus faibles. Les coûts, la migration et les quatre options 2 restent inchangés.

### Builds complets

Les chiffres indiquent les choix dans l’ordre Élément / Lances / Garde / Ultime. L’écart entre extrêmes passe de 14,9 à **4,0 points**.

| Choix | 0.55.0 | #131 |
|---|---:|---:|
| 1/1/1/1 | 33,4 % | 46,6 % |
| 1/1/1/2 | 36,9 % | 46,8 % |
| 1/1/2/1 | 35,3 % | 47,6 % |
| 1/1/2/2 | 36,5 % | 46,8 % |
| 1/2/1/1 | 40,9 % | 45,4 % |
| 1/2/1/2 | 41,4 % | 45,5 % |
| 1/2/2/1 | 42,3 % | 44,8 % |
| 1/2/2/2 | 42,6 % | 45,3 % |
| 2/1/1/1 | 38,8 % | 46,2 % |
| 2/1/1/2 | 41,9 % | 48,8 % |
| 2/1/2/1 | 41,2 % | 47,0 % |
| 2/1/2/2 | 42,9 % | 48,6 % |
| 2/2/1/1 | 45,1 % | 46,9 % |
| 2/2/1/2 | 46,4 % | 46,8 % |
| 2/2/2/1 | 45,2 % | 47,6 % |
| 2/2/2/2 | 48,3 % | 48,3 % |

Le test explicite `RunSimulation.AuronTreePowerBounds` contrôle le témoin, un écart maximal de 30 victoires par paire et 440 à 490 victoires par build complet. Ces bornes concernent ce bot et ces graines. Elles ne préjugent pas des résultats en duo ou aux Menaces supérieures.

Légende : **[Règle ajoutée]** = le GDD ne disait rien ou laissait « à équilibrer » ; j'ai choisi le plus simple. À confirmer par le `game-designer`.

---

## 1. Contraintes et formules de base

### 1.1 Contraintes
- **Entiers uniquement.** Aucune décimale, ni dans le combat, ni dans l'économie. Les probabilités sont des entiers **sur 100**. Les divisions sont des **divisions entières arrondies vers le bas** (7 / 2 = 3).
- Tout doit se calculer **à la main** avec une feuille et un crayon : peu de formules, des nombres petits (PV de 20 à 300, attaques de 3 à 13).
- Les tirages utilisent des flux déterministes issus de la graine. Les esquives de Thierry, Miguel et Nox dépendent de leur déclencheur et du mana disponible.

### 1.2 Dégâts
```
dégâts subis = max(1, valeur de dégâts − armure de la cible)
```
- L'armure s'applique à **chaque** instance de dégâts (attaque, compétence, zone), sauf au Silence (§7).
- Les **boucliers** absorbent les dégâts **après** l'armure. Ils durent jusqu'à la fin du combat et se cumulent. [Règle ajoutée]
- Les **soins** ne dépassent jamais les PV max.
- « Moitié de ses PV » se teste sans division : `PV × 2 ≤ PV max`. « Un tiers » : `PV × 3 ≤ PV max`.

### 1.3 Frise d'initiative (le temps en « tics »)
- Chaque unité a une **Vitesse** V. Son **délai** D vaut `120 / V`. Vitesses autorisées au prototype : **3, 4, 5, 6** → délais **40, 30, 24, 20** (tous entiers et pairs).
- **Début du combat** : chaque unité a une attente égale à son délai (les plus rapides agissent en premier).
- Après un **Offensif** (ou une action spéciale comme le Coup du roi) : attente = D.
- Après une **Ultime** : attente = `D + D / 2` → 60, 45, 36, 30.
- **Étourdissement de N tics** : on ajoute N à l'attente de la cible (cumulable).
- **Égalité de temps** : alternance des camps **en commençant par le joueur**, puis colonne la plus à gauche. [Règle ajoutée : le GDD dit « alternance des camps » sans dire qui commence.]

### 1.4 Mana
| Règle | Valeur |
|---|---|
| Gain par **Offensif** (action normale) | **+10** |
| Gain par **coup reçu** (une instance de dégâts ; une zone = 1 coup par unité touchée) | **+5** (élite et gardien : **+2**) |
| Gain après une **Ultime** | 0 (la jauge retombe à 0) |
| Coup **esquivé ou annulé** | ne compte pas comme coup reçu (pas de mana) |
| Mana au-delà du maximum | perdu |
| **Vol de mana X** | la cible perd X (au plus ce qu'elle a), le voleur gagne autant |
| Mana de départ | 0, sauf mention (synergie gobelin, Miguel, Sceau, passif d'Aurun Steinhart) |

**Défensif** [Règle ajoutée, la plus simple] : il se teste **au moment où sa condition se produit** ; s'il reste assez de mana, il se déclenche et coûte son prix ; sinon il est **raté**. Dans les deux cas, il ne se teste **qu'une fois par combat**.
**Ultime** : dès que la jauge est pleine, elle part au **prochain tour** de l'unité, à la place de l'Offensif (GDD §4.4).

### 1.5 Rang conseillé
Une unité placée hors de son rang conseillé a **−2 en attaque** (minimum 1) pour ses Offensifs. Ses compétences ne changent pas. [Règle ajoutée : le GDD parle d'une « pénalité » sans la chiffrer.]
Une unité de corps à corps placée au rang arrière frappe quand même le rang avant ennemi (avec la pénalité).

### 1.6 Montée en étoiles (fusion)
| Grandeur | ★ | ★★ | ★★★ |
|---|---|---|---|
| PV, attaque | ×1 | **×2** | **×4** |
| Dégâts, soins, boucliers, vol de mana, statistiques d'invocation des compétences | ×1 | **×2** | **×4** |
| Durées (étourdissement, provocation, cache, charme…) | base | **+10 tics** | **+20 tics** |
| Bonus d'armure temporaire (Peau de roche) | +4 | +6 | +8 |
| Armure, vitesse, mana max, coût du Défensif | inchangés | inchangés | inchangés |

La fusion demande normalement trois exemplaires du même niveau. Voir l’exception des communes au §4.2 et les variantes de réglage #155.

**Éveils (0.7, #042)** : à chaque palier (★★ puis ★★★), le joueur choisit 1 Éveil parmi 2 (commande `ChooseAwakening`, Prêt refusé tant que le choix attend). L'Éveil s'applique **après** les multiplicateurs ci-dessus : ses montants (bouclier ajouté, étourdissement, mana de départ, compétence posée) ne sont pas multipliés par les étoiles. À ★★★, l'Ultime transcendée s'ajoute. Valeurs provisoires dans `Scripts/Data/PrototypeAwakenings.cs`, à chiffrer par le balance-designer.

### 1.7 Indice de force (pour comparer deux camps à la main)
```
IF = (somme des PV du camp) × (somme des DPT du camp) / 100
DPT d'une unité = attaque × vitesse   (dégâts d'Offensif sur 120 tics, sans armure)
```
Un camp dont l'IF vaut le double de l'autre gagne en général nettement. L'IF ignore les compétences, l'armure, les boucliers et les synergies : c'est un **repère**, pas un résultat. L'outil de simulation donnera le vrai résultat.

---

## 2. Unités

### 2.1 Catalogue

La boutique compte **36 recrues et cinq raretés**. Les coûts, les réserves et la fusion accélérée figurent au §4.2. Les statistiques de base sont celles des fiches de `Assets/_Project/Data/Prototype/`. Le Portail du Domaine permet de choisir parmi sept héros, dont Aurun Steinhart et Fab dès le départ.

### 2.2 Ajustements #111

- Simple Paul et le Canon à éther passent de 120 à 90 mana. À vitesse 3, sans autre gain ni dépense, ils chargent en 9 attaques au lieu de 12, soit 120 tics gagnés.
- Crocs-de-Suie passe de 30 à 34 PV et de 5 à 6 ATQ. ATQ × vitesse passe de 25 à 30, à égalité avec Rayât. Grand pétard inflige 10 au centre au lieu de 5 et conserve 5 par voisin orthogonal. Chaque cible reçoit un seul coup.
- Ignaf passe de 90 à 96 PV et de 10 à 11 ATQ. ATQ × vitesse passe de 30 à 33 contre 36 pour Toltaak. Son Ultime inflige 8 au lieu de 6 par ennemi à l’avant et garde 20 tics d’étourdissement. Toltaak frappe une colonne pour 20 par cible.
- À mi-vie ou moins, Thierry annule le prochain coup, Ignaf gagne 4 armure pendant 40 tics et Crocs se cache 24 tics. Haraald provoque 40 tics quand un voisin tombe à mi-vie ou moins. Sous réserve du mana, Nox annule un coup mortel, Dorchadas bloque une Ultime qui le vise et Miguel esquive le premier coup.
- Brikk frappe immédiatement au contact pour 8 dégâts et 30 tics d’étourdissement. Mors de fer à ★★★ inflige 36 dégâts et étourdit 50 tics, contre 32 et 50 avec la seule montée en étoiles. Les compétences complètes d’Éveil remplacent la compétence de base avant les bonus.
- Voile noir cible le plus haut mana. Aube soigne tous les alliés de 12 sans condition de présence. Essence partagée inflige 14 au contact et rend 10 PV à Aurun Steinhart. L’Alchimiste soigne son camp de 10 et lui donne +3 ATQ cumulable. Ysold charme la plus forte attaque pendant 40 tics.

### Mesure reproductible

Dans EditMode, lancer explicitement `RunSimulation.BalanceReport`. La constante `BalanceSeeds` dans `BalanceReport.cs` vaut 1 000. Le bot raisonnable joue seul contre le Rival de niveau 1 sur les graines 1 à N, sans Contres ni Pactes. Le fichier `Builds/balance-report.txt` donne les victoires et le round moyen atteint. Chaque recrue déployée et chaque famille active compte une fois par partie au dernier combat, même en cas de mort. Le banc et les invocations sont exclus. Un tiret indique un échantillon vide. Les taux décrivent les compositions du bot et ne mesurent pas l’effet causal d’une recrue.

Les compteurs couvrent tous les combats joués, reprises comprises. Chaque événement Combo compte une fois. Détour, Bis et Relève comptent dès la consommation de la charge alliée, y compris sans case libre, sans mana manquant ou sans voisin.

### 2.3 Reliques

L’expédition propose dix reliques et dix objets moteurs. Voir les mesures #135 et #136 et les prix du Marchand dans `ExpeditionRelics.cs`.

## 3. Familles et combinaisons

Chaque nom déployé compte une fois sur les plateaux alliés réunis. Une pierre runique peut compléter un palier. Les réactions se cumulent. Pour le mana initial et le vol, le palier supérieur remplace le précédent.

Les dix familles ont des paliers à 2, 4, puis selon la famille 6 et 8. Le [tableau des familles](design/lot-b-profondeur.md) détaille les bonus, les Prismatiques et le Dormeur. Dans le catalogue actuel, le Peuple gobelin donne 1 mana au départ et 1 à la mort au seuil 2, puis 6 et 8 au seuil 4. Les valeurs 5/6 et 15/20 du relevé #154 sont historiques.

### Combinaisons d’Ultimes

| Éléments | Combinaison | Effet ajouté (en plus du bonus de dégâts) |
|---|---|---|
| Flamme + Poison | **Brasier** | Brûlure de 2 et 1 dose de Poison pendant 3 actions |
| Flamme + Abyssal | **Vapeurs** | Brûlure de 2 pendant 3 actions sur la cible et ses voisins orthogonaux |
| Terre + Gravité | **Éboulement** | la cible est étourdie 20 instants (0.33.1) |
| Néant + Céleste | **Éclipse** | vole 8 mana à la cible et les rend au lanceur (0.36.1, baissé par Woody après la simulation) |
| Néant + Abyssal | **Gouffre** | la cible perd son bouclier |
| Cristallisation + Destruction | **Éclats** | 30 % des dégâts rebondissent sur une cible voisine |
| Cristallisation + Flamme | **Fonte** | −2 armure jusqu'à la fin du combat |
| Nature + Terre | **Racines** | Ralentissement de 30 % pendant 2 actions sur la cible et ses voisins orthogonaux |
| Céleste + Flamme | **Aurore** | soigne l'allié le plus blessé de la moitié des dégâts |
| Néant + Poison | **Corruption** | 3 dégâts par action pendant 3 actions, puis le lanceur récupère en mana les PV perdus par cet effet |

## 4. Économie

### 4.1 Revenu par round (lueurs d'éther)
| Round | 1 | 2 | 3 | 4 | 5 | 6 | 7 (et tentatives suivantes) |
|---|---|---|---|---|---|---|---|
| Revenu de base | **6** | 4 | 4 | 5 | 5 | 5 | 6 |

Versé au début de chaque préparation, **victoire ou défaite**. S'y ajoutent, gagnés au round précédent :
| Source | Valeur |
|---|---|
| Bonus de victoire | **+1** |
| Lueurs des vaincus | **+1 par 2 ennemis tombés** (division entière), **max 3**. Les petits slimes et les invocations ne comptent pas. Élite et gardien vaincus : **+3** fixes |
| Série (victoires **ou** défaites consécutives) | 2 ou 3 de suite : **+1** ; 4 et plus : **+2** |
| **Intérêts** | **+1 par tranche de 10 lueurs** possédées au début de la préparation (avant le revenu), **plafond +3** (atteint à 30 lueurs) |

Revenu typique d'un joueur qui gagne : 6, 6, 8, 9, 10, 11, 12 → **environ 62 lueurs** sur la run, intérêts non compris.

### 4.2 Boutique
| Paramètre | Valeur |
|---|---|
| Taille de l'offre | **6 offres** par joueur |
| Relance | **1** lueur |
| Verrouillage | gratuit |
| Banc | **6** places |
| Malle | 6 places |

| Coût | Rareté | Réserve par recrue | Changement |
|---:|---|---:|---|
| 1 | Commune | 14 | Fusion accélérée |
| 2 | Peu commune | 12 | |
| 3 | Rare | 11 | |
| 4 | Épique | 10 | Seredon Steinhart protège le groupe. Toltaak et le Canon à éther frappent une colonne. |
| 5 | Légendaire | 9 | Simple Paul inflige 52 dégâts de base à chaque ennemi au réveil, contre 22 auparavant. |

Au rang 1, l’acte I donne 75 % de communes. Au rang 6, les chances par coût passent de 15/40/45/0/0 % à 5/34/55/6/0 % en acte II, puis 5/26/55/8/6 % en acte III. La réserve épuisée entraîne un repli vers les coûts inférieurs.

À partir du R8, deux communes identiques de même niveau suffisent à chaque fusion. Quatre achats peuvent donc donner une 3★. La règle intervient à la réception, y compris par relais. Le passage d’acte seul ne réorganise pas le plateau. La vente ne restitue que les exemplaires prélevés en réserve.

Les deux joueurs partagent la réserve. La rotation retient au plus six recrues par coût. Voir [Économie et contenu](design/lot-a-economie.md) pour les rencontres et les bannières.

## 5. Le Voile (vie)

| Paramètre | Valeur |
|---|---|
| Voile de départ (prototype solo) | **20** |
| Défaite **normale** (rounds 1 à 5) | **2 + 1 par ennemi encore debout** (un ennemi ★★ compte 2) — **max 8** |
| Défaite contre l'**élite** (round 6) | **4 + 1 par ennemi encore debout** (Ysold compte 3) — **max 10** |
| Défaite contre le **gardien** (round 7 et suivants) | **6 + 1 par serviteur encore debout** (Varimas est compris dans les 6) — **max 10** |
| **Défaite atténuée** (limite absolue du Silence) | moitié de la perte calculée (arrondie vers le bas), **minimum 1** |
| Voile à 0 | fin de la run |

Défaite contre le gardien : nouvelle tentative au round suivant, gardien intact, revenu de base 6 (GDD §4.7, Q8).
*Pourquoi 20* : ~4 points par défaite normale → on peut perdre environ 2 rounds normaux **et** une fois contre Varimas, mais pas 5 rounds de suite. La hausse « plus on avance, plus ça coûte » (GDD §4.7) s'appliquera aux mondes 2 et 3 (proposition : +1 à la base par monde), sans objet au prototype.

---

## 6. Le Manoir des Haukke : les ennemis

### #117 · Cases de terrain · 15 décembre 2026 · Codex

Chaque combat de campagne reçoit **2 ou 3 cases distinctes au total**, au moins une par camp, y compris sans défi. Le flux PCG32 indépendant `terrain/{round}/{porte}/{type de salle}` part de la graine de partie. Le placement, les achats, les prévisions et les nouvelles tentatives ne relancent pas le tirage. Solo et duo utilisent respectivement 5 et 10 colonnes par rang. Une case peut rester vide.

Le plateau et la frise utilisent le même tirage que le combat. Les marques du replay viennent du résultat. **Seul l’occupant initial bénéficie ou pâtit de la case**. Il garde cet effet après Détour, Roque ou recul. Une invocation ou une unité qui arrive ensuite ne prend rien. Les couleurs et les glyphes restent aux positions de départ.

| Case | Règle de combat |
|---|---|
| Autel | Dégâts directs × 120 / 100, division entière après critique et avant armure. Les effets périodiques gardent leur puissance. |
| Ronces | −2 PV au début de chaque action avant les effets périodiques. Ignore armure et bouclier, peut tuer avant la compétence. |
| Brume | Une charge d’annulation du prochain coup. Le ciblage ne comporte aucune portée numérique. |
| Source | Régénération de 2 PV au début de chaque action. La plus forte Régénération prévaut. La Brûlure divise le soin par deux. |
| Givre | Ralentissement de 25 % pour les trois premières actions, dès le premier délai. Interaction normale avec Hâte. |
| Braises | Un coup non annulé, même absorbé par un bouclier, pose Brûlure de puissance 1 pendant deux actions si la cible survit. Rafraîchissement sans cumul. |
| Pierre runique | +1 après décompte des identifiants distincts dans chaque famille de l’occupant. Chez le Rival, les bonus de départ de Terre, Néant, Céleste et Peuple gobelin ne sont ouverts que pour les familles sur pierre. |

Les anciens Contres donnent leur nom aux lots aux rounds déjà annoncés par le mode de défi. Le calendrier, les exclusions, la réservation du Duc et les Pactes restent en place. Chaque nom occupe un emplacement. Aucun effet de salle supplémentaire ne vise une unité, un don ou une invocation. Guet et Dévoreur privilégient le camp ennemi, les autres le camp joueur. La dernière marque garantit les deux camps.

| Lot | Case imposée |
|---|---|
| Brise-bouclier | Ronces devant, perte de PV à travers le bouclier |
| Étouffe-mana | Givre, actions et charge de mana espacées |
| Faucheur | Ronces derrière |
| Dévoreur | Source, soin de l’occupant |
| Pare-feu Terre | Braises |
| Pare-feu Néant | Braises |
| Assassin | Givre, retard de la première frappe |
| Guet | Brume derrière |
| Péage | Givre, charge de mana espacée |
| Tenaille | Braises dans la colonne d’une marque adverse |
| Pilori | Givre, retard des actions |
| Marée | Ronces devant |
| Crochet | Givre derrière |

Pour chaque emplacement libre, une chance sur deux de tirer uniformément parmi les sept types, sinon la salle donne le thème. Autel au Salon, en Élite et chez le Duc, Brume à la Bibliothèque, Givre ou Ronces dans la Crypte, Source en Mystère ou au repos, Braises au R7 et Brume au R14. Les lots nommés peuvent occuper les trois emplacements.

**BalanceReport hors Unity** · Solo, bot raisonnable, Rival 1, sans défi, graines 1 à 1 000, données générées en mémoire avec substituts Unity. Deux rapports identiques, SHA-256 `4377E5D6F189A43819FDA07FC85D1E1099A2C2680DF8CE476AAB1D219C7B887B`. **424 victoires (42,4 %), 576 défaites, round moyen 16,59**. Aucun ajustement des adversaires de #116. Les quatre premiers rounds restent sans élimination. Les défaites sont continues du R5 au R22. Maximum sur trois rounds consécutifs hors boss au R10–12 avec 142 défaites (24,7 %). R15–21 totalise 116 défaites (20,1 %). Le R14 reste le pic à surveiller avec 120 défaites.

| Round | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Défaites | 0 | 0 | 0 | 0 | 4 | 80 | 9 | 13 | 33 | 60 | 31 |
| **Round** | **12** | **13** | **14** | **15** | **16** | **17** | **18** | **19** | **20** | **21** | **22** |
| Défaites | 51 | 43 | 120 | 8 | 7 | 22 | 16 | 21 | 24 | 18 | 16 |

### #116 · Adversaires de la campagne à 22 rounds

Valeurs à une étoile. A désigne l’avant, R l’arrière. La colonne Mana donne le départ et le maximum. Les doses et les durées des effets de #115 restent fixes avec les étoiles. Les dégâts directs fixes, soins directs, boucliers, PV et attaque doublent par étoile supplémentaire.

| Acte | Adversaire | Rang | PV | ATQ | Arm | V | Mana | Effet |
|---|---|---|---:|---:|---:|---:|---|---|
| 1 | Goule | A | 27 | 4 | 0 | 4 | — | Chaque attaque ajoute 2 doses de Saignement pour 2 attaques. |
| 1 | Chandelier hanté | R | 23 | 4 | 0 | 5 | 0/40 | Brûlure 2 sur le premier rang pendant 2 actions. |
| 1 | Majordome spectral | A | 36 | 4 | 1 | 4 | 0/40 | Bouclier 10 au plus faible pourcentage de PV, lui compris. Provoque pendant 18 tics. |
| 1 | Nuée de rats | A | 19 | 3 | 0 | 7 | — | Une case, morsures rapides, sans multiplication. |
| 1 | Chandelier-mère | R | 300 | 10 | 2 | 5 | 20/60 | Brûlure 4 sur le premier rang pendant 2 actions, puis 7 sur les deux rangs pendant 3 actions. |
| 2 | Araignée des tombes | A | 30 | 4 | 0 | 5 | — | Chaque attaque ajoute 2 doses de Poison pour 3 actions. |
| 2 | Prêtre corrompu | R | 30 | 5 | 0 | 5 | 0/40 | Corruption 5 pendant 3 actions sur la cible au plus haut mana. |
| 2 | Golem d’ossements | A | 78 | 6 | 3 | 3 | 0/50 | Frappe de mêlée 6 et ralentissement de 20 % pendant 2 actions. Aucun renvoi. |
| 2 | Feu follet | R | 24 | 3 | 0 | 5 | 0/50 | Esquive le premier coup. Régénération 3 sur son camp pendant 2 actions. |
| 3 | Chevalier noir | A | 83 | 8 | 3 | 3 | 0/60 | Annule pour lui le premier Ultime reçu. Charge à 9 sur une colonne. Reste sensible aux étourdissements. |
| 3 | Sorcière de sang | R | 33 | 6 | 0 | 5 | 0/50 | Saignement 3 pour 2 attaques. Ultime de 9 sur la cible aux plus bas PV et soin personnel de 9, sans sacrifice. |
| 3 | Gargouille | A | 85 | 7 | 3 | 3 | — | Annule le premier coup direct mortel. |
| 3 | Héraut du duc | R | 34 | 5 | 1 | 5 | 30/60 | Chaque fanfare donne +2 ATQ aux alliés présents, lui compris, jusqu’à la fin du combat. |

Les quatre nouveaux chefs de chaque acte arrivent aux rounds 2–5, 8–11 et 15–18. Le Rival recrute leurs escortes dans ses réserves habituelles. Pour chaque salle Élite et chaque moitié du plateau, il retient la plus forte de quatre compositions à budget égal, selon le produit des PV pondérés par l’armure et de la somme des ATQ × V. Le premier tirage gagne les égalités. Les formations fixes figurent dans RunPlan.Long22.

Aux rounds 7 et 14, passer à 50 % des PV ou moins en restant en vie remplace l’Ultime pour le reste du combat. La jauge est conservée. Le Chandelier-mère remplace Varimas, y compris dans la démo. Dame Orélie conserve son bouclier et ses invocations. Son Index maudit passe de 14 à 18 dégâts et vide toujours la jauge de la cible la plus chargée. En duo, un seul mini-boss à 160 % des PV, sans poids supplémentaire sur le Voile.

**Courbe du 15/12/2026** — Aux rounds 10 à 13, le Rival déploie au maximum 7, 8, 7 et 6 escortes par joueur, hors chef (auparavant 8, 9, 9 et 8). Le réglage commence au round 10 car les rounds 9–11 concentraient déjà 165 des 601 défaites. Sans Rival, l’Araignée des tombes passe de ★3 à ★2 aux rounds 12 et 13.

Aux rounds 15 à 21, les ennemis déployés ont respectivement **140, 144, 148, 152, 156, 160 et 164 %** de leurs PV et de leur ATQ après étoiles. Division entière par 100, arrondie vers le bas. Même règle pour les formations fixes et le Rival, en solo et en duo. Les invocations et les rounds de boss restent inchangés.

**BalanceReport hors Unity** — Solo, bot raisonnable, Rival 1, graines 1 à 1 000. Le témoin reproduit le rapport Unity à l’octet près. Après six essais, deux rapports identiques donnent 405 victoires (40,5 %), 595 défaites et un round moyen de 16,48. La pire fenêtre de trois rounds consécutifs sans boss est 10–12 (141 défaites, 23,7 %). Les rounds 15–21 passent de 1 à 126 défaites (21,2 %). Le boss du round 14 reste le pic principal (127 contre 67 auparavant). À confirmer dans Unity.

| Rounds | Défaites dans l’ordre des rounds |
|---|---|
| 1–7 | 0, 0, 0, 0, 4, 74, 12 |
| 8–14 | 15, 33, 57, 42, 42, 47, 127 |
| 15–21 | 4, 16, 23, 21, 21, 19, 22 |
| 22 | 16 |

### 6.1 Fiches du prototype historique (avant #116)
| Ennemi | Rang | PV | Atq | Arm | V (D) | Portée | Mana | DPT | Particularité |
|---|---|---|---|---|---|---|---|---|---|
| Squelette guerrier | A | 30 | 5 | 1 | 4 (30) | CàC | — | 20 | — |
| Squelette archer | R | 24 | 5 | 0 | 5 (24) | Dist | — | 25 | — |
| Slime | A | 30 | 4 | 0 | 4 (30) | CàC | — | 16 | En tombant : **2 petits slimes** (PV 8, Atq 3, V 4, CàC) sur sa case et la case libre la plus proche (même rang d'abord, puis même colonne de l'autre rang) ; un seul s'il n'y a pas de place |
| Spectre (Restant) | A | 40 | 6 | 0 | 5 (24) | CàC | 80 | 30 | Offensif : **vole 10 mana**. Ultime *Plainte* : **5** à chaque unité du rang avant du joueur |
| Alchimiste de l'Église | R | 30 | 3 | 0 | 5 (24) | Dist | 40 | 15 | Ultime *Élixir noir* : **+3 Atq** à tous ses alliés (cumulable, jusqu'à la fin du combat) et soin **10** sur chacun |
| **Ysold la succube** (élite) | R | 140 | 7 | 1 | 5 (24) | Dist | 60, départ 20 | 35 | voir 6.3 |
| **Varimas, duc des Haukke** (gardien) | R | 300 | 10 | 2 | 5 (24) | Dist | 80 | 50 | voir 6.4 |
| Tour d'os | A | 80 | 6 | 3 | 3 (40) | CàC | — | 18 | — |
| Pion d'ébène | A | 35 | 5 | 1 | 4 (30) | CàC | — | 20 | — |
| Fou d'ébène | R | 30 | 6 | 0 | 5 (24) | Dist | — | 30 | Vise l'unité du rang arrière du joueur qui a le moins de PV |

Un ennemi **★★** suit la même règle que les unités du joueur (PV et Atq ×2). Les ennemis à mana gagnent +10 par action et +5 par coup reçu (+2 pour l'élite et le gardien).

### 6.2 Les 7 rounds
Positions : A1…A4 = rang avant, colonnes 1 à 4 ; R1…R4 = rang arrière.

| Round | Composition | PV total | DPT total | IF ennemi |
|---|---|---|---|---|
| 1 | 3 squelettes guerriers (A1, A2, A3) | 90 | 60 | **54** |
| 2 | 3 squelettes guerriers (A1, A2, A3) + 2 squelettes archers (R2, R3) | 138 | 110 | **151** |
| 3 | 4 slimes (A1 à A4) + 1 squelette archer (R2) | 208 (petits slimes compris) | ~90 → 120 | **~210** |
| 4 | Spectre (A1), squelette guerrier (A2), spectre (A3), squelette guerrier (A4) + 2 squelettes archers (R2, R3) | 188 | 150 | **282** + Plaintes |
| 5 | Spectre (A1), squelette guerrier ★★ (A2, A3), slime (A4) + squelette archer (R1), **alchimiste** (R2), squelette archer (R4) | 284 | 191 | **542** + Élixirs |
| 6 | **Ysold** (R2) + spectre (A1), squelette guerrier ★★ (A2, A3), spectre (A4) | 340 | 175 | **595** + Charme |
| 7 | **Varimas** (R2) + Fou d'ébène (R3) + Pions (A1, A3, A4) + Tour d'os (A2) | 515 | 158 | **813** + Coup du roi, Échec et mat |

**Règle locale « Le duc aime les coups audacieux »** [Règle ajoutée] : au début de la préparation des rounds 2 à 6, la graine tire un nombre de 1 à 100 ; sur **1 à 50**, une colonne ennemie (tirée parmi celles qui ont au moins une unité) **échange ses deux cases**. C'est visible dans l'aperçu. Une unité ennemie déplacée hors de son rang subit la pénalité du §1.5 (un archer au rang avant frappe à 3).

### 6.3 Élite : Ysold la succube
- Offensif — *Baiser volé* : 7 à distance, **vole 5 mana**.
- Défensif — *Voile de séduction* : condition **sa moitié de PV** (70) ; bouclier **25**, coût 20.
- Ultime — *Charme* : l'unité du joueur qui a la **plus forte attaque** (égalité : la plus à gauche, rang avant d'abord) **change de camp pendant 40 tics**. Pendant le charme, elle reste sur sa case, **personne ne peut la cibler**, ses Offensifs visent ses anciens alliés (mêmes règles de ciblage, appliquées à son propre camp), et elle ne lance ni Défensif ni Ultime. Si tous les ennemis tombent, le charme cesse et c'est une victoire ; si toutes les autres unités du joueur tombent, c'est une défaite. [Règle ajoutée]
- Rythme : mana 20 au départ, +10 par action → Charme **au 5e tour d'Ysold (tic 120)** si personne ne lui vole de mana.

### 6.4 Gardien : Varimas, duc des Haukke
- Offensif — *Main du joueur d'échecs* : 10 à distance.
- **Coup du roi** : à ses **3e, 6e, 9e… actions**, à la place de l'Offensif (la frise l'annonce) — il choisit la colonne où l'unité du joueur **au rang arrière a le moins de PV actuels** (égalité : la plus à gauche ; une colonne sans unité arrière n'est pas choisie) et **échange les deux cases de cette colonne** (avant ↔ arrière, même si l'avant est vide). Pas de dégâts ; il gagne quand même ses +10 mana ; délai normal (24). Si son Ultime est prête au moment d'un Coup du roi, l'Ultime passe d'abord et le Coup du roi a lieu à l'action suivante.
- Défensif — *Roque* : condition **sa moitié de PV** (150) ; s'il reste une Tour d'os, il **échange sa place avec elle** (il passe au rang avant : le corps à corps peut le frapper) ; bouclier **30**. Coût 20.
- Ultime — *Échec et mat* : **30** dégâts sur l'**unité isolée** (aucun allié vivant sur une case orthogonalement voisine) ; s'il y en a plusieurs, la moins en PV ; s'il n'y en a aucune, l'unité du joueur la moins en PV.
- Rythme : sans vol de mana, +10 par action et ~+4 par tour en coups reçus → **Échec et mat vers sa 6e action (tic ~144)**, puis toutes les ~6 actions.

---

## 7. Limite de durée : « le Silence tombe »

| Paramètre | Valeur |
|---|---|
| Le Silence tombe | au **tic 300** (≈ 12 actions d'une unité de vitesse 5) |
| Puis | une **vague** tous les **20 tics** (tic 300, 320, 340…) |
| Dégâts de la vague n | **2 × n** à **toutes** les unités des deux camps : 2, 4, 6, 8… (ignore l'armure et les boucliers ; ne donne pas de mana) |
| Limite absolue | **tic 500** (10 vagues, 110 dégâts cumulés) : s'il reste des unités dans les deux camps → **défaite atténuée** |
| Les deux camps vidés par la même vague | défaite atténuée |

**Écart assumé avec le GDD** : le GDD parle d'un « nombre d'actions ». Je compte en **tics** de la frise, car le nombre d'actions dépend du nombre d'unités (un combat à 16 unités en fait deux fois plus qu'un combat à 8) ; en tics, la limite est la même pour tous les rounds. Une vague tous les 20 tics ≈ « à chaque action » d'une unité rapide.
*Pourquoi 300* : les combats normaux visés durent **150 à 250 tics** (round 1 : ~170 tics, gardien : ~240). Le Silence ne doit intervenir que dans les combats bloqués (deux murs de tanks) ou perdus d'avance.

---

## 8. Courbe de difficulté

### 8.1 Plateau attendu du joueur (achats raisonnables, pas optimaux)
| Round | Rang | Plateau type (+ Aurun Steinhart + Objet animé) | PV | DPT | IF joueur | IF ennemi | Rapport ennemi / joueur |
|---|---|---|---|---|---|---|---|
| 1 | 1 | Thierry, Haraald | 190 | 88 | **167** | 54 | **0,32** → facile (tutoriel) |
| 2 | 2 | + Dorchadas | 225 | 118 | **265** | 151 | **0,57** |
| 3 | 3 | + Crocs-de-Suie (Néant 2) | 255 | 143 | **364** | ~210 | **0,58** |
| 4 | 3 | Thierry ★★ | 300 | 173 | **519** | 282 | **0,54** + mana volé |
| 5 | 4 | + Raider Brok (Terre 3 → palier 2) | 360 | 203 | **730** | 542 | **0,74** → premier vrai test |
| 6 | 4 | Haraald ★★ (+ synergies) | 415 | 215 | **892** | 595 | **0,67** + Charme ≈ 0,8 |
| 7 | 5 | + Ignaf, *Razolnilas* sur Thierry | 505 | 263 | **1 328** | 813 | **0,61** + mécaniques ≈ 0,9 |

(Les rapports sont écrits avec une virgule pour la lecture ; le moteur, lui, compare des entiers : `IF ennemi × 100 / IF joueur`.)

**Lecture** : l'IF du joueur ne compte ni les Ultimes ni les boucliers de Terre ni les synergies, qui valent en pratique **+30 à +50 %**. Un rapport affiché de 0,6 correspond donc à un combat gagné avec des pertes ; 0,8 à 0,9 (élite et gardien, avec leurs mécaniques) à un combat **serré** qu'une bonne composition gagne.
- **Rounds 1-2** : on gagne même avec des achats maladroits. On apprend à placer.
- **Rounds 3-4** : il faut des dégâts de zone (slimes) et comprendre le mana (spectres). Un joueur qui n'a pas monté son avant-poste commence à perdre.
- **Round 5** : premier mur. Si l'alchimiste n'est pas tué vite, ses Élixirs (+3 Atq à 6 ennemis ≈ +90 DPT) retournent le combat. C'est la leçon « Néant vise le soutien ».
- **Round 6** : le Charme est annoncé ; Néant ou une Ultime de Dorchadas bien synchronisée l'annule.
- **Round 7** : le boss. Il faut une équipe qui tient même réorganisée par le Coup du roi.

### 8.2 Simulations à la main

**Simulation 1 — Round 1 : Aurun Steinhart + Thierry ★ + Haraald ★ + Objet animé contre 3 squelettes guerriers** (calcul complet)
Placement : joueur A1 Thierry, A2 Aurun Steinhart, A3 Haraald, A4 Objet animé ; ennemis A1, A2, A3 (S1, S2, S3), chacun en face.
Dégâts par coup : Thierry → S 4, Aurun Steinhart → S 5, Haraald → S 2, Objet → S 3 ; S → Thierry 5, S → Aurun Steinhart 4, S → Haraald 3.
| Tic | Événements (ordre : joueur d'abord en cas d'égalité) | Après |
|---|---|---|
| 20, 40 | Thierry frappe S1 | S1 22 |
| 24, 48 | Aurun Steinhart frappe S2 | S2 20 |
| 30, 60, 90 | Haraald et Objet frappent S3 ; les squelettes frappent en face | S3 15 ; Thierry 30, Aurun Steinhart 58, Haraald 46 au tic 90 |
| 60, 80 | Thierry frappe S1 ; **sa jauge est pleine au tic 80** (10 × 4 actions + 5 × 2 coups) | S1 14 |
| 72, 96 | Aurun Steinhart frappe S2 | S2 10 |
| 100 | **Ultime de Thierry** (12 − 1 = 11) | S1 3 |
| 120 | Aurun Steinhart frappe S2 (jauge pleine) ; Haraald et Objet frappent S3 (jauge de Haraald pleine) ; squelettes frappent | S2 5, S3 10 ; Thierry 25, Aurun Steinhart 54, Haraald 43 |
| 130 | Thierry frappe S1 | **S1 tombe** |
| 144 | **Ultime d'Aurun Steinhart** : 14 − 1 = 13 sur S2 ; soin 10 sur Thierry (20 PV perdus) | **S2 tombe** ; Thierry 35 |
| 150 | Thierry frappe S3 (6) ; S3 frappe Haraald (40) ; **Ultime de Haraald** : bouclier 10 au rang avant ; Objet frappe S3 | S3 3 |
| 170 | Thierry frappe S3 | **S3 tombe — victoire au tic 170** |
Résultat : **victoire en 170 tics, aucune perte**, 3 Ultimes vues (le joueur découvre la jauge). Revenu au début du round 2 : 4 (base) + 1 (victoire) + 1 (3 tombés / 2) = **6 lueurs**.

**Simulation 2 — Round 2 : Aurun Steinhart + Thierry + Haraald + Dorchadas + Objet contre 3 guerriers + 2 archers** (estimation)
- DPT du joueur contre armure 1 ≈ 4×6 + 5×5 + 2×4 + 5×5 + 3×4 = **94 par 120 tics** (~0,8 par tic), plus les Ultimes de Thierry (~tic 80), Aurun Steinhart (~tic 120), Dorchadas (~tic 120).
- Rang avant ennemi (90 PV) détruit vers le **tic 110** ; les archers (48 PV, arrière) ensuite, vers le **tic 170-180**.
- Dégâts reçus : ~110 DPT au départ, ~50 après la chute des guerriers → environ **90 dégâts** au total, répartis sur le rang avant. L'Objet animé (20 PV) tombe probablement ; Thierry finit vers 15-20 PV.
- **Victoire attendue vers le tic 175, 0 à 1 perte.** Sans la montée au rang 2 (pas de Dorchadas) : DPT ~69, combat vers le tic 230, Thierry tombe : victoire de justesse. → Le round 2 apprend que monter l'avant-poste paie.

**Simulation 3 — Round 3 : la valeur des zones contre les slimes**
- 4 slimes (30 PV) qui tombent donnent 8 petits slimes (8 PV, Atq 3). Sans zone, il faut **8 coups de plus** pour les finir et le DPT ennemi **monte** de 64 à 96 pendant ce temps.
- Le *Tourbillon enragé* de Raider (8) tue **d'un coup tous les petits slimes du rang avant** ; le *Grand pétard* de Crocs-de-Suie (10 + 5 aux voisins) tue un petit slime et blesse les autres ; la *Charge* de Thierry (12) touche aussi l'archer derrière.
- Avec Crocs-de-Suie (plateau type du round 3) : victoire attendue vers le **tic 170**, avec l'Objet animé et parfois Thierry perdus. Sans aucune zone : vers le **tic 220**, deux pertes, combat serré. → Écart voulu : la zone n'est pas obligatoire mais elle se voit.

**Simulation 4 — Round 6 : Néant contre le Charme d'Ysold** (calcul du mana)
Plateau : Dorchadas (R2) et Crocs-de-Suie (R1), Néant 2 actif : leurs Offensifs visent Ysold (rang arrière) et volent 3 mana chacun.
- **Sans Néant** : Ysold 20 → 30, 40, 50, 60 aux tics 24, 48, 72, 96 → **Charme au tic 120** sur la plus forte attaque (Thierry ★★, 10) : 2 attaques de 10 sur ses alliés.
- **Avec Néant** : par tranche de 24 tics, Ysold gagne +10 (action) +2 +2 (deux coups reçus) −3 −3 (vols) = **+8** → 28, 36, 44, 52, **60 au tic 120** → Charme prévu au **tic 144**.
- Dorchadas, lui, gagne 10 + 3 = 13 par action → 13, 26, 39, 52, **60 au tic 120** → Ultime au **tic 144**. À égalité de temps, **le joueur agit d'abord** : *Voile noir* vide la jauge d'Ysold **avant** qu'elle charme. Le Charme est repoussé au tic ~264.
- → Une synergie bien choisie **annule** la menace annoncée. C'est la leçon du round 6 ; elle dépend de la règle d'égalité du §1.3 (à surveiller).

**Simulation 5 — Round 7 : Varimas** (estimation)
Plateau type : A1 Thierry ★★ (*Razolnilas*), A2 Ignaf, A3 Haraald ★★, A4 Aurun Steinhart ; R1 Crocs-de-Suie, R2 Dorchadas, R3 Dagslys, R4 Objet animé. Terre 3 (palier 2 : boucliers 8), Néant 2, lien Dagslys-Dorchadas.
- DPT du joueur ≈ 245 par 120 tics, ~210 après armure → **~1,75 par tic**, +30 % avec les Ultimes. Ennemis : 515 PV → fin attendue vers le **tic 230-250**, avant le Silence (300).
- **Coup du roi** aux tics **72, 144, 216** : au tic 72, la colonne au plus faible arrière est R1 (Crocs, 30) → Crocs passe en A1 face à un Pion (et frappe à 3), Thierry ★★ passe derrière (frappe à 13 − 2 = 11). Le joueur qui a mis son unité la plus fragile derrière son meilleur tank en souffre ; celui qui a équilibré ses colonnes non.
- **Échec et mat** : sans Néant, mana de Varimas +10 par action et +2 × ~2 coups = +14 → plein vers sa **6e action (tic 144)** — conflit avec le Coup du roi : l'Ultime passe d'abord (30 sur l'unité isolée ou la plus faible : souvent Crocs, qui tombe → Peuple gobelin non actif ici). Avec Néant (Dorchadas et Crocs sur lui, −6 par tranche) : +8 par action → plein au **tic 240**, soit **une Ultime de moins** dans le combat.
- **Roque** vers la moitié de ses PV (~tic 170) : Varimas passe au rang avant, bouclier 30 ; tout le corps à corps du joueur le frappe enfin.
- → **Victoire attendue vers le tic 240 avec 2 à 3 pertes** pour ce plateau ; un plateau sans Néant ni Terre perd souvent, ou arrive au Silence.

---

## 9. Hypothèses à vérifier en playtest (et par l'outil de simulation)

1. **Durée des combats** : 150 à 250 tics visés (round 1 ≈ 170). À l'écran, à vitesse ×1, cela doit faire **20 à 40 secondes**. Si c'est trop long, réduire tous les PV de 20 % plutôt que toucher aux délais.
2. **Round 1 trop facile ?** Rapport 0,32 : voulu (tutoriel), mais si le joueur ne voit aucun danger, passer les squelettes à 34 PV.
3. **Objet animé gratuit** chaque round : peut rendre les rounds 1-3 triviaux. Repli : coût de 1 lueur, ou PV 15.
4. **Gain de mana +5 par coup reçu** : les tanks lancent-ils leur Ultime trop tôt ? Repli : +4.
5. **Défensif « raté si pas assez de mana »** : trop punitif ? Repli : le Défensif attend d'avoir le mana (une fois par combat).
6. **Économie** : ~62 lueurs sur la run. Le joueur doit pouvoir faire **1 à 2 unités ★★** et monter au rang 4 ou 5, pas plus. Surveiller la valeur des intérêts (le plafond +3 ne sera sans doute jamais atteint en 7 rounds : est-ce que le joueur épargne quand même ?).
7. **Baisse de 1 du coût de montée par round** : la montée au rang 2 au round 2 (4 lueurs) doit être le choix le plus courant mais pas automatique.
8. **Néant** : un vol de 3 mana par coup divise par ~2 la vitesse des Ultimes ennemies. Si le Charme et l'Échec et mat ne partent plus jamais, réduire à 2.
9. **Terre 4** (72 PV de bouclier) contre le Silence et les murs de tanks : vérifier qu'une équipe « tout Terre » ne finit pas en défaite atténuée systématique.
10. **Élixir noir cumulable** : si l'alchimiste survit à 2 Élixirs, le round 5 est-il perdu d'avance ? Il doit être dur, pas injouable.
11. **Charme** : 40 tics sur la plus forte attaque, est-ce lisible et pas frustrant ? Repli : 30 tics.
12. **Coup du roi** : la règle de choix de colonne (« arrière le plus faible ») doit être comprise en lisant la frise ; à vérifier sur Woody.
13. **Règle d'égalité « le joueur d'abord »** : elle avantage le joueur dans les courses de mana (simulation 4). À garder si le playtest la juge juste.
14. **Pénalité de rang −2 Atq** : assez visible pour que le joueur respecte les rangs, pas assez pour interdire les essais.
15. **Voile 20** : perdre 2 rounds normaux + une fois contre Varimas doit laisser une chance ; 5 défaites normales doivent tuer.

---

## 10. Règles ajoutées à faire valider par le game-designer (récapitulatif)
- Égalité de frise : le joueur commence l'alternance.
- Défensif testé une fois par combat, raté si le mana manque.
- Boucliers jusqu'à la fin du combat, cumulables ; armure avant bouclier.
- Pénalité hors rang : −2 Atq sur l'Offensif.
- Compétences de combat d'Aurun Steinhart, Broche du Faucon doré de départ, Objet animé.
- Paliers 2 / 3 pour Néant et Peuple gobelin au prototype.
- Montée de l'avant-poste par coût dégressif (−1 par round) au lieu d'une expérience.
- Piège de Brikk (#111) déclenché immédiatement au contact.
- Limite de durée en tics (et non en nombre d'actions).
- Règle locale du Manoir : 50 chances sur 100 qu'une colonne ennemie s'inverse (rounds 2 à 6).

---

## Journal des ajustements
- 2026-12-12 — v1 : premier chiffrage complet du prototype (unités, synergies, économie, Voile, ennemis du Manoir, Silence, courbe et 5 simulations à la main) — **balance-designer**, tâche #032.
- 2026-12-12 — 0.7 : réserve 14 / 12 / 11 (★★★ atteignable à tous les coûts, simulation au §4.2), Éveils appliqués après les multiplicateurs d'étoiles (§1.6) — **gameplay-programmer**, tâche #042.

## #078 — Difficulté duo, 13 décembre 2026

**Décision.** Au R22 duo seulement, Orsolf garde 160 % de PV et ses zones. Sept escortes par moitié (14 au lieu de 18, dont une seule Ysold). Retrait des deux spectres centraux, du grimoire gauche et de la seconde Ysold. Silence au tic 420 et limite à 680. Aucun changement de boutique, de Voile, de sauvegarde ou de profil du bot de référence.

Bot raisonnable contre Rusé sans Campement ni Intérêt, graines appariées. Simulations C# hors Unity avec substituts pour les objets Unity. Tests explicites EditMode `RunSimulation.ValidateDuo` et `ReplayFrozenBoards`. Le diagnostic préparatoire utilisait des mesures antérieures. Sur cette branche, avant réglage, le R22 donne 31/118 (26,3 %) en duo et 117/147 (79,6 %) en solo. Les 51 nuls duo sur 232 essais (22,0 %) viennent tous de la limite. On distingue les premiers essais des tentatives cumulées.

| Graines | Solo avant → après | Duo avant → après | R22 duo après, premier essai | Limites duo avant → après |
|---|---:|---:|---:|---:|
| 1–200 | 58,5 → 58,5 % | 15,5 → 48,0 % | 96/118 | 51/232 → 25/158 |
| 201–1 200, validation | 57,8 → 57,8 % | 16,6 → 48,8 % | 488/607 | 477/1 326 → 123/794 |

### A et B — R22 isolé et variantes avant correction

Premiers 200 plateaux solo arrivés au R22 par graine croissante. Rejouer avec la graine brute de la run, en copiant à droite unités et modificateurs initiaux sans recalcul des synergies. Médianes supérieures en tics, morts observées uniquement (effectif entre parenthèses). Chaque variante repart du duo initial. Les deux dernières colonnes suivent séparément les vraies runs duo des graines 1–200, avec réserve commune.

| Variante | Victoires figées /200 | Nuls /200 | Fin | Mort Gisant | Mort Ombre | R22 réel, 1er essai | Nuls réels, tous essais |
|---|---:|---:|---:|---:|---:|---:|---:|
| Solo | 160 | 8 | 384 | 320 (178) | 380 (161) | 117/147 | 33/199 |
| Duo initial | 188 | 5 | 340 | 300 (192) | 338 (188) | 31/118 | 51/232 |
| Une vague, Ysold unique | 200 | 0 | 216 | 180 (200) | 216 (200) | 118/118 | 0/118 |
| Dalle et Dernier Silence sur la moitié du lanceur | 188 | 6 | 336 | 290 (193) | 332 (188) | 32/118 | 73/243 |
| Silence 420, limite 680 | 189 | 3 | 340 | 300 (193) | 338 (189) | 37/118 | 11/200 |
| Deux phases à 130 % | 189 | 5 | 320 | 280 (194) | 312 (189) | 33/118 | 45/226 |
| Une escorte de moins par moitié (les Ysold) | 198 | 2 | 300 | 260 (200) | 300 (198) | 62/118 | 96/226 |
| Réglage retenu | 200 | 0 | 288 | 252 (200) | 288 (200) | 96/118 | 31/158 |

Avec 14 escortes seules, 85/200 runs gagnées mais 100 nuls sur 208 essais au R22. Le délai supplémentaire porte le résultat à 96/200 et ramène les nuls à 31/158 (25 limites et 6 éliminations mutuelles). La médiane passe de 540 à 500 tics, contre 391 avant les deux changements. Les interrupteurs expérimentaux ont été testés sur copies temporaires du moteur.

### C et D — Réserve et Voile

Au premier R22, les plateaux solo ont en moyenne 6,30 unités ★★★, contre 6,65 pour les deux joueurs réunis. Si le second bot exclut les références détenues par le premier, le duo atteint 8,56 ★★★ et gagne 124/200 runs avant réglage, puis **190/200 après**. Ce profil coordonné dépasse la cible. Garder le bot historique pour mesurer le gain à stratégie constante et surveiller les binômes coordonnés au jalon 7. Le test figé surestime lui aussi la puissance du duo.

Avant réglage, le Voile s’épuise avant le R22 dans 82 des 169 défaites duo (48,5 %), dont 70 au R14 et 6 aux R15–21 (3,6 % des défaites). Après réglage, les mêmes 82 éliminations représentent 82/104 défaites. Le R14 est désormais le premier obstacle.

### Comparatif par round, graines 1–200

Victoires au premier essai sur les runs arrivées. Les trois dernières colonnes donnent les totaux solo / duo sur tous les essais. Une cascade compte chaque fusion. Les rounds 1–21 sont identiques avant et après. Au R22 duo avant réglage, 2 275 points de Voile perdus, 0 fusion et 87 éliminations.

| R | Solo | Duo | Voile perdu | Fusions | Éliminations |
|---:|---:|---:|---:|---:|---:|
| 1 | 200/200 | 200/200 | 0 / 0 | 0 / 0 | 0 / 0 |
| 2 | 197/200 | 200/200 | 11 / 0 | 18 / 39 | 0 / 0 |
| 3 | 182/200 | 198/200 | 87 / 12 | 19 / 122 | 0 / 0 |
| 4 | 167/200 | 196/200 | 202 / 27 | 86 / 245 | 0 / 0 |
| 5 | 188/200 | 200/200 | 87 / 0 | 278 / 665 | 0 / 0 |
| 6 | 189/200 | 200/200 | 100 / 0 | 139 / 239 | 2 / 0 |
| 7 | 197/198 | 200/200 | 3 / 0 | 390 / 790 | 0 / 0 |
| 8 | 197/198 | 200/200 | 6 / 0 | 0 / 1 | 0 / 0 |
| 9 | 191/198 | 198/200 | 56 / 20 | 331 / 665 | 1 / 0 |
| 10 | 170/197 | 194/200 | 234 / 50 | 428 / 784 | 2 / 0 |
| 11 | 176/195 | 192/200 | 165 / 76 | 477 / 626 | 3 / 1 |
| 12 | 151/192 | 170/199 | 388 / 256 | 127 / 121 | 4 / 2 |
| 13 | 173/188 | 168/197 | 113 / 276 | 354 / 438 | 7 / 3 |
| 14 | 113/181 | 116/194 | 1033 / 1757 | 533 / 409 | 34 / 70 |
| 15 | 147/147 | 122/124 | 0 / 18 | 789 / 311 | 0 / 0 |
| 16 | 147/147 | 123/124 | 0 / 6 | 211 / 34 | 0 / 0 |
| 17 | 147/147 | 117/124 | 0 / 78 | 127 / 5 | 0 / 0 |
| 18 | 147/147 | 117/124 | 0 / 68 | 55 / 2 | 0 / 1 |
| 19 | 147/147 | 115/123 | 0 / 73 | 17 / 0 | 0 / 2 |
| 20 | 147/147 | 110/121 | 0 / 128 | 6 / 0 | 0 / 2 |
| 21 | 147/147 | 112/119 | 0 / 47 | 1 / 0 | 0 / 1 |
| 22 | 117/147 | 96/118 | 796 / 504 | 0 / 0 | 30 / 22 |

## #086 — Réglage du manoir à deux, 14 décembre 2026 · Codex

Bot raisonnable contre Rusé sans Campement. Même protocole que [#084](QA/manoir-duo-084.md), graines appariées 1 201–2 200, une victoire au plus par graine. Les mesures de retrait ont été faites hors dépôt avec Roslyn avant modification. Les effets ne sont pas additifs.

### Mesures avant réglage

Fusions par joueur et par préparation jouée, reprises comprises. Chaque étage de cascade compte, achats et relais inclus, gains directs de mystère exclus. Les survivants changent entre actes. Le test affiche désormais le numérateur par équipe et le nombre de combats par acte.

| Profil | I avant → après | II avant → après | III avant → après |
|---|---:|---:|---:|
| Solo | 0,85 → 0,75 | 1,71 → 1,66 | 0,84 → 0,87 |
| Duo libre | 0,99 → 0,93 | 1,09 → 0,67 | 0,10 → 0,51 |
| Duo coordonné | 1,08 → 1,00 | 1,47 → 0,68 | 0,18 → 0,77 |

En acte II, la coordination donne 20 698 fusions en 7 019 combats contre 15 740 en 7 210, soit 35 % de plus par combat. Après réglage, une partie de la progression se décale en acte III.

| Duo libre, un effet retiré à la fois | Victoires sur 1 000 | Apport de l’effet actif vs retrait |
|---|---:|---:|
| Tout actif | 758 | — |
| Soin du repos désactivé | 753 | +0,5 pt |
| Achat marchand désactivé | 758 | 0 pt |
| Objet du trésor désactivé | 758 | 0 pt |
| Toutes relances gratuites désactivées | 761 | −0,3 pt |
| Partir à chaque mystère, mêmes règles de vote | 705 | +5,3 pts |
| Intérêt transmis au Rival fixé à zéro, budget et observation ensemble | 766 | −0,8 pt |
| Aucun relais, achats libres | 565 | +19,3 pts |

Selon le [barème des événements](design/evenements.md), le repos soigne jusqu’à 6 points de valeur, le marchand offre 7 − 2 = 5 si achat, le trésor 7 et une relance économise 1. Le bot ne commande jamais au marchand. Aucun effet humain ne peut en être déduit. Les petits écarts de victoire ne justifient pas de réduire les salles ni de renforcer l’Intérêt. Les rencontres restent inchangées car même en les quittant toutes, le duo gagne 70,5 %.

### Règles à relire

- **Recrutement du Rival**. Chaque moitié reçoit 2 lueurs supplémentaires à chaque dotation positive, hors calcul du prix du Revenant. En solo, 72,9 % → 60,6 %. Un essai à +24 par moitié en duo donnait 53,0 % et 76,4 %, mais seulement 156 victoires au R2 sur les 1 200 premières graines en libre. Réglage écarté.
- **Entretien en duo avec Rival**. Chaque joueur consacre 5 lueurs de son revenu par unité trois étoiles déployée. Le banc et l’épargne restent intacts. On protège 4 lueurs avant bonus, ou la base à retirer pour le dormeur. Sur 500 graines à partir de 1 201, avec plancher 3, un coût de 6 descendait à 48,0 % en libre, contre 55,8 % avec 5 et 68,0 % en coordonné. Le plancher de 4 préserve davantage d’achats. À valider par Woody et à afficher dans le détail du revenu.
- **Relais conservé**. Une proposition par joueur par préparation, gratuite, fusion immédiate. Le coordonné gagnait 98,9 % avec seulement 540 dons contre 2 250 en libre. L’entretien cible les fusions avancées quelle que soit leur origine. Le relais apporte encore 13,2 points. Aucun changement de statistiques, de boss ou de récompenses.
- Les trois constantes entrent dans l’empreinte des parties Rival. Les anciennes sauvegardes Rival sont incompatibles avec ce réglage.

### Contrôle hors Unity

| Graines | Solo | Duo libre | Duo coordonné | Sans relais | Écart absolu solo / libre |
|---|---:|---:|---:|---:|---:|
| 1–200 | 60,0 % | 60,5 % | 72,0 % | — | 0,5 pt |
| 201–1 200 | 61,6 % | 57,6 % | 75,6 % | — | 4,0 pts |
| 1 201–2 200 avant | 72,9 % | 75,8 % | 98,9 % | 56,5 % | 2,9 pts |
| 1 201–2 200 après | 60,6 % | 58,2 % | 75,3 % | 45,0 % | 2,4 pts |

ValidateDuo et ValidateManor jouent les profils complets, avec seuils inclusifs de 55–65 %, 50–62 %, au plus 78 % et écart maximal de 10 points. Simulate garde son bot historique qui quitte les mystères, 115/200 en solo Rusé. Les cinq observations humaines de #084 restent à recueillir.


## #092 — Contres et Pactes · 14 décembre 2026 · Codex

### Protocole

RunSimulation.CounterCampaign, solo Rusé, 1 000 graines appariées de 1 201 à 2 200 par ligne. Deux exécutions hors Unity avec substituts pour les ScriptableObjects, mêmes 6 000 lignes de résultats (SHA-256 identique). Victoire si Orsolf tombe avant épuisement du Voile. Les deux bots jouent la boutique et les rencontres du profil complet de #086. Après R5, ils conservent leurs titulaires, avec équipement, fusions et remplissage des places ouvertes. L’adaptatif peut en plus effectuer deux déplacements ou échanges et un remplacement depuis le banc sur les rounds annoncés. Il ne consulte aucun tirage futur. Il traite les menaces de rang, de colonne, de bouclier, d’élément et le Pilori. Il ne cherche pas de remplaçant dans l’étal. Sans annonce, les politiques coïncident. Les 60,6 % de #086 restent ceux du bot historique.

Les deux bots prennent la première carte proposée. Le minimum jouable contient Crédit court, Consigne, Héritage, Dernier souffle, Passage secret et Mascarade. Les incompatibilités de #091 ne concernent aucune paire de ce sous-ensemble. Les paliers hauts restent inchangés. Les valeurs sont mesurées avant réglage.

| Règles | Bot | Victoires / 1 000 | Écart à sa référence | Gains / pertes appariés | Signatures distinctes | Nombre effectif | Trois premières |
|---|---|---:|---:|---:|---:|---:|---:|
| Référence | Figé | 602 (60,2 %) | — | — | 192 | 97,74 | 50/602 (8,3 %) |
| Référence | Adaptatif | 602 (60,2 %) | — | — | 192 | 97,74 | 50/602 (8,3 %) |
| Traits | Figé | 552 (55,2 %) | −5,0 pts | 16 / 66 | 180 | 91,34 | 47/552 (8,5 %) |
| Traits | Adaptatif | 573 (57,3 %) | −2,9 pts | 73 / 102 | 191 | 92,72 | 53/573 (9,2 %) |
| Traits et Pactes | Figé | 484 (48,4 %) | −11,8 pts | 84 / 202 | 159 | 88,27 | 47/484 (9,7 %) |
| Traits et Pactes | Adaptatif | 495 (49,5 %) | −10,7 pts | 93 / 200 | 178 | 93,41 | 44/495 (8,9 %) |

Un gain est une graine perdue en référence et gagnée dans la variante. Une perte est l’inverse. À règles identiques, les traits seuls donnent 101 victoires exclusives à l’adaptatif et 80 au figé (+2,1 points). Avec les Pactes, 98 contre 87 (+1,1 point). La signature gagnante regroupe les types distincts déployés à R22 hors héros et invocations, sans étoiles ni positions. Nombre effectif = carré du total des victoires divisé par la somme des carrés des effectifs par signature.

### Intérêt du Rival

Adaptatif avec traits et Pactes, Intérêt avant chaque combat, tentatives comprises. Les nuls comptent comme non-victoires du joueur. Les tranches mélangent les rounds et les joueurs qui survivent longtemps atteignent plus souvent 5. Cette ventilation ne mesure donc pas l’effet causal de l’Intérêt.

| Intérêt | Combats gagnés / joués | Victoire du joueur |
|---:|---:|---:|
| 0 | 1 913 / 2 582 | 74,1 % |
| 1 | 1 438 / 1 887 | 76,2 % |
| 2 | 1 375 / 1 653 | 83,2 % |
| 3 | 1 173 / 1 442 | 81,3 % |
| 4 | 1 244 / 1 611 | 77,2 % |
| 5 | 9 199 / 9 636 | 95,5 % |

Aucune tranche dans 40–70 %. Même en attribuant tous les nuls au Rival, il reste sous 40 % partout. Le figé manque de 0,2 point la baisse visée de 12 à 18 points. L’adaptatif manque de 5,5 points la plage 55–65 %. Sa diversité effective recule de 4,4 % au lieu de progresser de 20 %. Examiner les paires les plus coûteuses et isoler le coût de chaque Pacte avant de modifier les dégâts.

### Contrôles techniques

Sauvegarde v10, reprise v9 en mode historique. 295 cas non explicites réussis dans le banc C# hors Unity. Compilation UI contre les références Unity. Contrôles géométriques du HUD à 1 280 × 720, 1 920 × 1 080 et en mode compact. Largeurs calculées des cartes et de la frise avec annonce respectivement 738/752 et 400/424 sur PC, 498/540 et 248/260 en compact. Rendu, coupures de texte et interactions tactiles à vérifier avec les autoshots dans Unity. Aucune capture produite pendant cette tâche.

## #093 — Réglage des Contres et Pactes · 14 décembre 2026 · Codex

Avec les six Pactes, l’adaptatif passe de **49,5 à 60,9 %** (156 gains et 42 pertes face à #092). Le figé reste à **48,4 %**, soit 11,8 points sous ses 60,2 %, à 0,2 point de la plage de baisse visée. Sur les mêmes graines, 128 victoires exclusives à l’adaptatif contre 3 au figé donnent **+12,5 points**, contre +1,1 avant. Avec les traits seuls, 97 contre 2 donnent +9,5 points.

### Diagnostic et changements

Le bot #092 ignorait Guet, Péage, Assassin, Dévoreur et Étouffe-mana. Il excluait le héros de ses cibles, avançait parfois le fragile face à Crochet et se rabattait sur la colonne zéro quand aucune colonne n’était libre. Après remplissage, la boutique ne recherchait que des doublons.

- À chaque préparation annoncée, nouvelle tentative comprise, comparer le plateau et les parades avec ForecastEncounter. Le moteur rejoue les ennemis visibles, les équipements, les Pactes et les traits sur une copie avec une graine fictive constante (0). Aucun jet réel ni rencontre future ne sert à comparer les placements. C’est une estimation par simulation, plus informative qu’une simple lecture des icônes.
- Une destination admissible par unité, arrière gauche en premier. Avancer le fragile pour Faucheur, reculer une Terre ou Brikk, alléger l’avant au-delà de deux unités, décaler un arrière aligné ou placer un combattant avec armure dans la colonne du premier échange prévu pour Crochet. Les effets peuvent changer de cible en combat. Brise-bouclier touche tout bouclier avant, Guet protège tout arrière ennemi et Tenaille peut frapper une cible seule. Ces contres visent des plans sans exiger la famille correspondante.
- Répartir les nouveaux objets face à Assassin. Chercher sur le banc un autre élément, un tir rapide ou de zone, une seconde attaque forte, du mana initial ou un porteur moins chargé. Pour Dévoreur, le filtre se limite au remplacement d’un invocateur sans objet identifié par son Ultime par une unité équipée. Pas de leurre garanti. À R22 uniquement, avant une relance, autoriser une nouvelle recrue de parade au coût le plus bas dans le budget restant. L’achat anticipé à chaque annonce faisait tomber la victoire à 50,7 % lors d’un essai intermédiaire.
- Au plus deux mouvements et un remplacement par préparation. Retenir une victoire prévue ou, à défaut, réduire les PV ennemis restants. À victoire prévue égale, accepter un type absent du plateau. Les deux bots gardent la même économie et la première carte de Pacte. Les paliers hauts restent inchangés.

### Effet des paires

Sur le figé #092 avec Pactes, rejouer chaque première tentative R13, R14 et R20 à plateau et graine identiques en retirant les deux traits. Par nombre net de combats perdus, Brise-bouclier + Guet arrive en tête (12 sur 180), puis Brise-bouclier + Pilori (6 sur 135). Cette comparaison mesure le coût conjoint, sans isoler une interaction entre les deux effets.

Après correction du bot et avant atténuation, 552/647 victoires avec les traits seuls et 484/609 avec les Pactes (figé/adaptatif). Abaisser le retrait maximal de 12 à 7 uniquement dans ces deux paires laisse au moins 1 des 8 boucliers de Terre 2. Aucun changement sur trait seul, autre paire ou trio final. Les quatre totaux restent identiques après atténuation. Avec Pactes, une victoire adaptative gagnée et une perdue se compensent. Le gain global vient du bot. Aucune hausse des dégâts.

### Mesures appariées

Même protocole et signatures que #092. Solo Rusé, graines 1 201–2 200 incluses, victoire sur Orsolf. Gains et pertes face à la référence du même bot. Nombre effectif = victoires² / somme des effectifs² par signature.

| Configuration | Victoires avant → après / 1 000 | Écart après / référence | Gains / pertes | Signatures après | Nombre effectif avant → après | Top 3 après |
|---|---:|---:|---:|---:|---:|---:|
| Référence, chacun | 602 → 602 | 0 | 0 / 0 | 192 | 97,74 → 97,74 | 50/602 (8,3 %) |
| Traits, figé | 552 → 552 | −5,0 pts | 16 / 66 | 180 | 91,34 → 91,34 | 47/552 (8,5 %) |
| Traits, adaptatif | 573 → 647 | +4,5 pts | 72 / 27 | 209 | 92,72 → 115,41 | 44/647 (6,8 %) |
| Traits et Pactes, figé | 484 → 484 | −11,8 pts | 84 / 202 | 159 | 88,27 → 88,27 | 47/484 (9,7 %) |
| Traits et Pactes, adaptatif | 495 → 609 | +0,7 pt | 126 / 119 | 207 | 93,41 → 112,83 | 45/609 (7,4 %) |

La diversité effective avec Pactes progresse de **15,4 %** face à la référence. La cible de +20 % (117,28) reste hors d’atteinte sur cet échantillon. Les mêmes graines ont servi au réglage et à la mesure.

Victoires du joueur adaptatif avec Pactes par Intérêt avant combat, tentatives comprises et nuls comptés en non-victoires, de 0 à 5 respectivement — 1 927/2 566 (75,1 %), 1 448/1 869 (77,5 %), 1 375/1 617 (85,0 %), 1 153/1 355 (85,1 %), 1 172/1 444 (81,2 %), 9 831/10 144 (96,9 %). Le Rival reste sous 40 % partout, même en incluant les nuls. Les tranches mélangent les rounds.

Deux exécutions de RunSimulation.CounterCampaign hors Unity avec substituts C# donnent 6 000 lignes identiques chacune (SHA-256 du CSV Windows 00C596782F37550FEBFBB6FF0D4B075D5B045A67FF754C60A523CB04601DB64B). 298 tests non explicites réussis, dont les paires, l’absence de mutation en prévision et la reprise adaptative à R15.

## #094 — Rencontres du Manoir, 14 décembre 2026

Comparaison hors Unity avec le code avant #094, sur les mêmes 1 000 graines (1201 à 2200) par mode. Bot Raisonnable de RunSimulation.Campaign, Rival 1, relais actif, sans coordination forcée. Le bot choisit le bouton 1 + (round modulo 3) sur les nouvelles cartes, sans observer. Les deux joueurs votent pareil.

| Mode | Avant | Avec PNJ | Écart |
|---|---:|---:|---:|
| Solo | 606/1000 | 618/1000 | +1,2 point |
| Duo | 582/1000 | 597/1000 | +1,5 point |

Le premier essai à 25 % remplaçait aussi des cartes duo et donnait 55,4 % en duo (−2,8 points). Le réglage retenu préserve les cartes duo et les départs de chaîne. Les autres cartes laissent place à un PNJ une fois sur quatre en solo et une fois sur six en duo. Les deux écarts observés restent sous deux points. Ces mesures ne couvrent ni une stratégie systématique d’observation ni les choix humains.

## #118 · Score et Archives · 15 décembre 2026 · Codex

Le Domaine Steinhart verse **une Archive par tranche de 35 points entamée** à la fin de la partie. Le calcul entier `(score + 34) / 35` garantit un gain dès le premier round. Le reçu du profil utilise le même identifiant lors de la reprise. En duo, on additionne les ressources et les unités avant les plafonds et on verse une fois par profil.

| Source commune | Points |
|---|---:|
| Round atteint, y compris le dernier joué | 20 × numéro du round |
| Mini-boss vaincus | 40 chacun |
| Boss final vaincu | 60 |
| Élites vaincues | 10 chacune |
| Lueurs conservées | 1 par lueur positive, 10 au maximum |
| Unités trois étoiles présentes, réserve comprise | 10 chacune, 30 au maximum |
| Victoire de la partie | 70 |

Les combats spéciaux comptent uniquement en cas de victoire. Les tentatives ratées ne donnent aucun bonus. Les plafonds limitent la prime à l’épargne et aux fusions peu coûteuses. Sur une ancienne sauvegarde, les compteurs absents commencent à zéro.

- **Défaite R10** avec un mini-boss, une élite, dix lueurs et aucune unité trois étoiles. 200 + 40 + 10 + 10 = 260 points, soit **8 Archives**.
- **Victoire R22** avec deux mini-boss, le boss final, trois élites, dix lueurs et une unité trois étoiles. 440 + 80 + 60 + 30 + 10 + 10 + 70 = 700 points, soit **20 Archives**.

Le rapport de 40 % repose sur ces parties de référence. La moyenne réelle reste à mesurer en playtest.

## #119 · Répartition des éléments

15 décembre 2026 · Codex · À relire

### Boutique et présence élémentaire

34 identifiants achetables (coût positif), sans ajout ni changement de prix. La dernière colonne compte les parties sur 1 000 où au moins un porteur est déployé au dernier combat. Aurun Steinhart, hors boutique, explique les 1 000 présences Céleste.

| Élément | 0.42.0 → #119 | Rang 1 | Rang 2 | Rang 3 | Présence |
|---|---:|---|---|---|---:|
| Terre | 8 → 5 | Thierry, Haraald | Raider Brok, Elena | Ignaf | 798 |
| Néant | 5 → 3 | L’Invité | Dorchadas | Nox | 609 |
| Abyssal | 2 → 3 | — | Frère repenti | Miguel Karolos, Simple Paul | 453 |
| Céleste | 6 → 3 | Harpie | Dagslys | Seredon | 1 000 |
| Cristallisation | 3 → 3 | — | Porte parlante | L’Idole, Ipapip | 435 |
| Destruction | 3 → 3 | — | Peikko | Toltaak, Canon à éther | 435 |
| Gravité | 1 → 4 | — | Herdoick, Brikk la Clé | Le Nalthevos, Façonneur ailé | 557 |
| Poison | 1 → 3 | — | Ricksack | Elise, Bibliothécaire | 438 |
| Nature | 3 → 3 | Rayât, Tronc vivant | Fée | — | 273 |
| Flamme | 2 → 4 | Tavernier, Kobold mineur, Crocs-de-Suie | Tavernière | — | 274 |

- Terre → Flamme pour le grisou du Kobold, Néant → Flamme pour les explosifs de Crocs-de-Suie. Ces deux Ultimes visent des ennemis dès le rang 1.
- Terre → Gravité pour Herdoick (accélération) et Brikk (ressort), Céleste → Gravité pour le Façonneur (immobilisation).
- Céleste → Abyssal pour le réveil de l’Ancien de Simple Paul. Néant → Poison pour la corruption de la Bibliothécaire et Céleste → Poison pour le verre de Ricksack (ivresse, interprétation à valider). Aucun effet de compétence modifié.

### Familles au dernier combat

Les appartenances se recoupent. Une famille compte une fois si son premier palier est atteint, pierres runiques comprises. Le banc et les invocations sont exclus, les morts restent comptés. La dominante suit les paliers atteints, puis l’effectif avec pierres, puis l’identifiant ordinal croissant. Les victoires par dominante décrivent le bot, avec parfois très peu de parties.

| Famille | Recrues achetables #119 | Actives sur 1 000 avant → après | Victoires si dominante |
|---|---|---:|---:|
| Atelier de Gromvir | Herdoick, Peikko, Ipapip, Le Nalthevos, Porte, Canon | 304 → 283 | 101/208 · 48,56 % |
| Céleste | Harpie, Dagslys, Seredon | 636 → 379 | 78/197 · 39,59 % |
| Chope salée | Brok, Miguel, Tavernier, Ricksack, Tavernière | 164 → 191 | 33/76 · 43,42 % |
| Esprits du manoir | L’Invité, Fée, Elise | 81 → 90 | 11/30 · 36,67 % |
| Peuple gobelin | Elise, Peikko, Kobold, Frère repenti, Nox, Crocs-de-Suie, Brikk | 415 → 292 | 71/118 · 60,17 % |
| Gardiens du Labyrinthe | Porte, Tronc, Harpie, Façonneur, Tavernière, Bibliothécaire, Canon | 207 → 226 | 15/56 · 26,79 % |
| Néant | L’Invité, Dorchadas, Nox | 251 → 129 | 10/28 · 35,71 % |
| Ordre du Dernier Rempart | Haraald, Ricksack, Elena, Rayât, Toltaak, Simple Paul | 239 → 295 | 29/87 · 33,33 % |
| Reflets | Dorchadas, Dagslys, Miguel, L’Idole, Simple Paul, Façonneur | 292 → 320 | 28/62 · 45,16 % |
| Terre | Thierry, Haraald, Brok, Elena, Ignaf | 640 → 384 | 49/87 · 56,32 % |
| Aucune | — | — | 1/51 · 1,96 % |

### Combinaisons et courbe

Comparaison appariée avec 0.42.0, distincte du relevé 0.36. BalanceReport hors Unity, générateur en mémoire, bot raisonnable solo, Rival 1, graines 1 à 1 000. Deux sorties #119 identiques. Une possibilité signifie que les deux éléments ont été déployés ensemble au moins une fois, héros inclus, même si la mort, les protections ou le ciblage empêchent l’Ultime. Le numérateur compte les parties avec au moins une assistance annoncée, tous rounds confondus. Voir les [règles de priorité et la limite d’Aurun Steinhart](design/combos-elementaires.md).

| Combinaison | Déclenchements avant → après | Parties avec assistance / possibles | Taux |
|---|---:|---:|---:|
| Brasier | 214 → 1 129 | 74/108 | 68,52 % |
| Vapeurs | 363 → 944 | 68/111 | 61,26 % |
| Éboulement | 2 413 → 8 322 | 370/433 | 85,45 % |
| Éclipse | 30 587 → 11 078 | 596/612 | 97,39 % |
| Gouffre | 2 386 → 4 637 | 195/254 | 76,77 % |
| Éclats | 1 685 → 1 704 | 153/170 | 90,00 % |
| Fonte | 220 → 554 | 59/106 | 55,66 % |
| Racines | 3 663 → 3 633 | 136/199 | 68,34 % |
| Aurore | 2 908 → 5 330 | 272/275 | 98,91 % |
| Corruption | 1 443 → 4 410 | 232/253 | 91,70 % |

**426 victoires contre 424**, round moyen 16,75 contre 16,59. Aucune défaite R1–4. Défaites R5–14 dans l’ordre : 3, 73, 8, 13, 36, 61, 35, 50, 38, 107. R15–22 : 7, 14, 20, 21, 22, 20, 22, 24. Le pic R14 persiste. Éclipse reste première et Éboulement progresse nettement. Le duo et les choix humains restent à mesurer.

## #120 · Progression unique · 15 décembre 2026 · Codex

Le [détail des talents et de la Menace](design/heros-et-progression.md) fixe le coût de chaque branche à 4 + 8 + 12 + 16 = 40 Archives. Les trois plafonnent à 120. Le remboursement intégral v2 vaut au maximum 42 Archives (4 + 4 + 8 + 6 + 8 + 6 + 6). Le solde et les reçus v1 restent acquis.

Le score de base #118 est multiplié par (100 + 10 × Menace), puis divisé par 100 avec arrondi inférieur. Les Archives sont calculées ensuite, par tranche de 35 points entamée. Exemple pour 684 points à Menace 3, 889 points après multiplication, soit 26 Archives. La hausse est linéaire.

### Simulation solo

BalanceReport EditMode exécuté hors Unity avec substituts .NET, bot raisonnable, arbre vide, Rival 1, mêmes graines 1 à 1 000 pour chaque ligne. Les statistiques détaillées du rapport portent sur la Menace 0.

| Menace | Nouvelle contrainte | Victoires | Taux |
|---|---|---:|---:|
| 0 | Base #119 | 426 | 42,6 % |
| 1 | Voile maximal −2 | 417 | 41,7 % |
| 2 | PV ennemis +10 %, arrondi inférieur, minimum +1 | 292 | 29,2 % |
| 3 | ATQ ennemie +1 et Contres | 176 | 17,6 % |
| 4 | Revenu −1 Lueur dès le premier tour | 50 | 5,0 % |
| 5 | Pactes et bonus totaux des salles de boss portés à +20 % PV et +2 ATQ | 36 | 3,6 % |

Le point de départ reste dans la cible de 35 à 45 %. Les deux plus fortes baisses sont aux niveaux 4 (−12,6 points) et 2 (−12,5 points). Vérifier en playtest avec les talents débloqués avant de conclure sur la difficulté en fin de progression. Le bot prend la première offre de Pacte. Ces résultats ne mesurent ni le duo ni le gain d’un arbre complet.

## #121 · Marque, Lien d’âme, Mutisme, Gel · 15 décembre 2026 · Codex

| Ultime | Effet | Durée |
|---|---|---|
| Tourelle instable de Peikko | Après les 16 dégâts de zone, Marque augmente de 25 % tous les dégâts reçus. La dernière pose remplace puissance et durée. | 2 actions |
| Temps gelé d’Ipapip | Gel sur une cible à distance. Le tour perdu laisse passer les effets périodiques et consomme un délai normal. | 1 tour perdu, puis 3 actions immunisées |
| Éclats d’os du Golem | Après 6 dégâts, Lien d’âme avec sa cible. Une seule paire par unité. | 2 actions de la cible, rupture à la mort ou au remplacement |
| Charge du Chevalier noir | Après 9 dégâts sur la colonne, Mutisme bloque gains de mana et Ultime. Les dépenses et drains restent possibles. | 1 action, renouvellement au maximum des durées restantes |

Chaque coup utilise l’armure de la cible initiale selon les règles de sa source. Le lien répartit ensuite le montant en deux, point impair à la cible. Chaque part reçoit la Marque de son destinataire (arrondi inférieur), puis son bouclier si applicable. La part transférée ne déclenche aucun nouveau partage. Par exemple, 9 dégâts donnent 5 et 4, ou 6 et 4 si seule la cible initiale est marquée. Les dégâts périodiques, le terrain et le Silence final passent aussi par ce calcul.

### BalanceReport solo

Bot raisonnable, Rival 1, arbre vide, graines 1 à 1 000 par niveau. Deux exécutions hors Unity avec substituts .NET ont produit des rapports identiques.

| Menace | Victoires #120 | Victoires #121 | Taux #121 |
|---:|---:|---:|---:|
| 0 | 426 | 423 | 42,3 % |
| 1 | 417 | 416 | 41,6 % |
| 2 | 292 | 287 | 28,7 % |
| 3 | 176 | 173 | 17,3 % |
| 4 | 50 | 50 | 5,0 % |
| 5 | 36 | 34 | 3,4 % |

| Rounds à Menace 0 | Défaites dans l’ordre |
|---|---|
| 1–4 | 0, 0, 0, 0 |
| 5–10 | 3, 74, 8, 13, 36, 61 |
| 11–16 | 33, 50, 39, 100, 9, 14 |
| 17–22 | 15, 31, 20, 30, 18, 23 |

Round moyen atteint 16,77. La base reste dans la cible de 35 à 45 %. Chaque round dès le cinquième compte des défaites. Les pics aux rounds 6 et 14 persistent. Les taux décroissent à chaque Menace, avec une baisse maximale de 12,9 points au passage à 2. Le duo reste à mesurer.


## #126 · Duo à cinq unités par joueur · 15/12/2026

Chaque joueur déploie son héros et au plus quatre recrues. Les rangs 1, 2 et 3 ouvrent respectivement deux, trois et quatre places de recrue. Les rangs suivants conservent ce plafond. La progression solo reste inchangée.

**Entretien avec Rival.** Le barème actuel reste de 3 lueurs par unité ★★★ déployée chez son propriétaire, avec 4 lueurs protégées avant bonus. Le banc et l’épargne restent exclus. Ce coût suit déjà le nombre d’unités concernées.

**Difficulté.** Sur les graines 1 201 à 1 400, le passage de six à cinq unités fait tomber les victoires de 35 à 11. Ramener uniquement les boss de 160 % à 130 % de PV donne encore 11 victoires. Le réglage retenu conserve les combats de boss et l’acte 1. Aux rounds 8–13 et 15–21, le coefficient de PV des vagues fixes et du Rival en duo passe à 65 % du coefficient normal du round, arrondi à l’entier inférieur avant application aux PV. L’attaque reste inchangée.

Comparaison hors Unity avec le simulateur existant `RunSimulation.Campaign`, bot raisonnable en duo libre, Rival niveau 1, relais actif, graines 1 201 à 2 200.

| Configuration | Arrivées au duc | Victoires sur 1 000 |
|---|---:|---:|
| Six unités, référence 0.50.0 | 187 | 186 |
| Cinq unités, coefficient à 70 % hors boss dès l’acte 2 | 152 | 143 |
| Cinq unités, coefficient à 65 % hors boss dès l’acte 2 | 187 | 174 |

Le réglage retrouve le nombre d’arrivées au duc avec 1,2 point de victoire en moins. Ces simulations utilisent les choix du bot en duo local. Vérifier en duo humain le ressenti des actes 2 et 3 et le dernier combat.

## #129 · Lissage des rounds 6 et 14 · 15/12/2026

Seuls les coefficients de PV et d’ATQ après les étoiles changent dans `RoundPlan.EnemyPercent`. Ils concernent les vagues fixes et le Rival. Le réglage local épargne les autres apparitions d’Ysold et conserve les 18 dégâts d’Index maudit. Les règles duo #126 restent identiques. Le plan classe R14 comme mini-boss et R15 comme vague ordinaire de l’acte 3. La compensation porte donc sur le Chandelier-Mère et le duc.

| Round | Coefficient avant → après | Défaites solo | Défaites duo |
|---|---:|---:|---:|
| 6 | 100 → 80 % | 74 → 49 | 23 → 16 |
| 7 | 100 → 135 % | 8 → 56 | 0 → 1 |
| 14 | 100 → 95 % | 100 → 80 | 370 → 301 |
| 15 | 140 % inchangé | 9 → 9 | 11 → 12 |
| 17 | 148 % inchangé | 15 → 27 | 38 → 69 |
| 22 | 100 → 109 % | 23 → 68 | 13 → 45 |

Comparaison .NET hors Unity, base générée en mémoire, `RunSimulation.Play`, bot raisonnable, Rival 1, Menace 0, dernière défaite de chaque partie. Solo 1–1 000, duo libre avec relais 1 201–2 200. Le fichier local `Builds/balance-report.txt` avant modification indique 426 victoires solo, 73 pertes au R6 et 107 au R14. La référence recalculée ci-dessus reproduit #121. Utiliser les mêmes conditions avant et après pour mesurer les écarts.

- Solo, 423 → 426 victoires (+0,3 point). R6 et R14 passent ensemble de 174/577 à 129/574 défaites (30,2 → 22,5 %). R7 et R22 passent de 31 à 124. Les autres rounds cumulent 372 → 321 défaites. Un essai à 95/120/95/110 % donnait seulement 398 victoires et encore 66 pertes au R6.
- Duo, 174 → 159 victoires (−1,5 point). R6 et R14 passent de 393/826 à 317/841 défaites (47,6 → 37,7 %). Le report est partiel, avec 187 → 204 arrivées au duc et une hausse au R17. R14 reste le principal obstacle en duo.

**Contrôle Claude.** Relancer BalanceReport sur 1 000 graines. Viser 406 à 446 victoires solo, vérifier la baisse aux R6 et R14, la hausse aux R7 et R22 et l’absence de pic au R15. Rejouer le duo #126 séparément et surveiller surtout R14, R17, les arrivées au duc et les victoires.

## #176 · Pics de difficulté sur 22 rounds · 18 décembre 2026 · Codex

[Rapport par round et essais isolés](QA/difficulte-par-round.md). Le bot raisonnable de #175 gagne à M0 dans 34,20 % des solos et 32,95 % des duos. Le Voile moyen des gagnants passe de 21,09 à 15,32 et de 21,59 à 16,95. Le profil Archétype reste plus efficace en duo (49,15 % contre 37,05 % en solo).

Bases de PV et d’attaque de RoundPlan avant les coefficients de reliques, de Découverte et de duo. Les valeurs sont des pourcentages appliqués après les étoiles.

| Round | Solo avant → après | Duo avant → après | Motif |
|---|---:|---:|---|
| 7, mini-boss | 145 → 185 | 145 → 215 | Première épreuve avant la Halte. Le boss du parcours court reste à 145. |
| 13 | 125 → 135 | 125 → 135 | Faire monter la pression dès la rencontre qui précède le gardien. |
| 14 | 106 → 110 | 106 → 122 | Seulement 7,9 % d’échecs au premier essai en duo auparavant. |
| 15 | 152 → 118 | 152 → 118 | Rétablir la respiration après la deuxième Halte. |
| 16–19 | 162 à 174, inchangé | 162–174 → 126–138 | Progression de 4 par round. Éviter les éliminations en série avant la dernière élite en duo. |
| 20 | 178 → 188 | 178 → 174 | Dépasser R19 en solo et garder le pic duo après le répit. |

R21 reste une Veillée. À R22, la première tentative ajoute à chaque ennemi un cinquième de ses PV et de son attaque en solo, un sixième en duo, arrondis vers le bas. Le bonus de départ s’ajoute à celui de Menace et disparaît dès la première défaite. Le coefficient de base reste 127. Aucun changement de revenu, de soin, de Compensation ou de Détermination.

Les trois empreintes de simulation du mini-boss R7 ont été recalculées hors Unity après la hausse de PV et d’attaque. L’équipe de référence perd toujours, à 360 tics au lieu de 400 (417155941FC97C41). Le journal de présentation donne D02BDEFB687ABE06 et la relecture du parcours long hérité donne 9950425420702071066. Les empreintes R1–6 et celle du boss final du parcours court restent identiques.

## #179 · Rotation par graine — 18 décembre 2026

Référence recalculée avant modification sur 90ad922 (0.99.0). Même banc hors Unity sur les deux versions, RunSimulation.Play, graines 2001 à 4000 incluses, 22 rounds, bot Raisonnable, Rival 1, E0R3, Progress neuf, 3 reliques solo ou 10 duo, hors Découverte, sans rétention manuelle. Aurun seul ou avec Dagslys. Chaque ligne porte sur 2 000 parties par version.

| Mode | Victoires 0.99 | Victoires #179 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 684 (34,20 %) | 707 (35,35 %) | +1,15 |
| M0 duo | 659 (32,95 %) | 645 (32,25 %) | −0,70 |
| M3 solo | 343 (17,15 %) | 345 (17,25 %) | +0,10 |
| M3 duo | 328 (16,40 %) | 350 (17,50 %) | +1,10 |

Les quatre écarts restent sous deux points. Au premier essai sans pondération, la dilution des copies avec 32 recrues limitait le solo M0 à 214 victoires. Le solo réutilise donc les poids de la boutique pondérée pour les unités possédées, ×1,5 en acte 1 et ×2 ensuite. Le duo garde ses poids. Aucun changement de revenu, de stock unitaire, de budget adverse ou de statistiques ennemies.

Paramètres dans PrototypeManor.Core et RotationSize. Avec Aurun, 20 fixes et 12 parmi 17. En duo, Dagslys sort aussi du tirage et les 12 viennent des 16 restantes. Pour 40 actives avec ce socle, régler RotationSize à 20. Le plafond de six par coût reste en Découverte acte 1 et dans les anciens journaux.

### Dispersion entre tirages

Huit compositions fixées successivement en remplaçant seulement la graine passée à ExpeditionRoster par 2001 à 2008 dans une copie de simulation. Pour chacune, les mêmes 2 000 graines de partie 2001–4000 dans les quatre modes, soit 64 000 parties supplémentaires. Écart-type de population des huit taux en points. Les extrêmes portent sur cet échantillon et comprennent le bruit des combats. Les identifiants listés sont les absents du catalogue éligible, titulaires déjà exclus.

| Mode | σ | Pire tirage | Meilleur tirage |
|---|---:|---|---|
| M0 solo | 2,29 | 2008 · 34,10 % · crocs, elena, kobold, nalthevos, tronc | 2005 · 40,20 % · brikk, dorchadas, lysanne, nalthevos, peikko |
| M0 duo | 1,71 | 2003 · 30,45 % · elena, fab, peikko, yunnah | 2006 · 35,35 % · brikk, fab, toltaak, yunnah |
| M3 solo | 1,75 | 2004 · 16,95 % · kobold, lysanne, nalthevos, peikko, toltaak | 2005 · 21,85 % · brikk, dorchadas, lysanne, nalthevos, peikko |
| M3 duo | 1,20 | 2004 · 14,75 % · dorchadas, kobold, lysanne, seredon | 2006 · 18,50 % · brikk, fab, toltaak, yunnah |

Les écarts-types restent sous 2,3 points. L’amplitude maximale de 6,10 points en solo M0 mérite un nouveau contrôle lors de l’extension du catalogue.

## #180 · Codex des Serments

18 décembre 2026 · Woody pour les règles, Codex pour les valeurs proposées. Rotation #179 inchangée. Une condition par ligne, choisie indépendamment par graine quand il existe plusieurs possibilités.

| Recrue | Coût | Affinités immédiates | Condition hors affinité |
|---|---:|---|---|
| Idole | 3 | Aurun, Dagslys, Fab | 1 victoire |
| Élise | 3 | Peikko, Dorchadas | 4 ennemis vaincus ou 24 actions cumulées |
| Façonneur | 3 | Fab, Yunnah | 24 actions cumulées ou 1 victoire |
| Ipapip | 3 | Lysanne, Dagslys | Posséder Thierry, banc inclus |
| Bibliothécaire | 3 | Yunnah, Lysanne, Dorchadas | 4 ennemis vaincus |
| Canon | 4 | Peikko, Aurun | 100 dégâts absorbés, 40 affaiblissements, 12 Ultimes, combat de plus de 300 instants, victoire en moins de 40 actions ou 100 PV soignés |
| Seredon | 4 | Fab, Dorchadas | Éclipse, 3 familles de 2 membres distincts, victoire après 1 contre au moins 3, ou 2 éliminations par une même Ultime retenue (12 Ultimes si Peikko absent) |
| Simple Paul | 5 | Aucune | Page secrète. Six victoires cumulées ou première issue de la Promesse |

Seredon est libre en l’absence de Toltaak pour préserver une épique accessible. Les éliminations et le retournement excluent les invocations. Le retournement se mesure entre deux actions. La progression du groupe ne double pas les événements en duo. Les affinités ne consomment pas la récompense de première rare. Simple Paul est la seule légendaire du catalogue. Sa condition ordinaire peut être remplie avant les tirages de l’acte III.

Une Lueur par rare donnait 806 victoires en solo M0 et 481 en solo M3. La version retenue offre une seule relance par joueur à la première rare libérée. Les doublons de coût 3 en solo conservent le poids ×1,5 de l’acte I aux actes II et III. Les autres coûts gardent leurs poids. Aucun changement de statistiques, de budget ou de composition des ennemis.

Même banc que #179, RunSimulation.Play hors Unity, 22 rounds, Raisonnable, Rival 1, E0R3, Progress neuf, Aurun puis Aurun et Dagslys, 3 ou 10 reliques, sans Découverte ni rétention manuelle. 2 000 parties par ligne, graines 2001 à 4000 incluses. Référence publiée dans #179 (b609fc6).

| Mode | #179 | #180 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 707 (35,35 %) | 704 (35,20 %) | −0,15 |
| M0 duo | 645 (32,25 %) | 660 (33,00 %) | +0,75 |
| M3 solo | 345 (17,25 %) | 375 (18,75 %) | +1,50 |
| M3 duo | 350 (17,50 %) | 322 (16,10 %) | −1,40 |

Les quatre écarts restent dans la tolérance de ±2 points. Les autres titulaires et la rétention manuelle n’ont pas été mesurés dans ce banc.

## #182 · Premier lot de légendaires

18 décembre 2026 · Codex. Même banc que #180, 2 000 expéditions par ligne, graines 2001 à 4000 incluses, 22 rounds, Raisonnable, Rival 1, E0R3, Aurun puis Aurun et Dagslys, sans Découverte ni retenue manuelle. Référence 1.01.0. Aucun changement de statistiques, de vagues ou de règles des ennemis.

Les trois recrues coûtent 5 lueurs, avec neuf copies chacune avant rotation. Les [fiches L1, L7 et L8](design/roster-legendaires-epiques.md) donnent les valeurs et les effets. La rotation conserve 20 recrues du socle et 12 places tirées. Le premier essai solo atteignait 40,75 % en M0 et 21,15 % en M3. Davantage de places prises par les légendaires resserrent le choix aux coûts inférieurs. Pour les parties solo avec Serments, le poids d’un doublon reste à 1,5 aux actes I et II. À l’acte III il passe à 2, sauf pour les communes et rares qui restent à 1,5. Réserve et probabilités de coût inchangées. Aucun ajustement du duo.

| Mode | Victoires 1.01 | Victoires #182 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 704 (35,20 %) | 722 (36,10 %) | +0,90 |
| M0 duo | 660 (33,00 %) | 625 (31,25 %) | −1,75 |
| M3 solo | 375 (18,75 %) | 348 (17,40 %) | −1,35 |
| M3 duo | 322 (16,10 %) | 315 (15,75 %) | −0,35 |

### Sélection et victoire

Chaque expédition compte une fois, même en duo. Ouverture comptée au plus tard au terme de la partie. Achat et sélection sont rapportés aux 2 000 départs. La sélection exige au moins un déploiement dans un combat résolu, hors banc. La dernière colonne mesure la victoire finale parmi ces sélections. L’accès tardif favorise les groupes qui survivent déjà à l’acte II.

| Mode | Recrue | Rotation | Ouverture | Achat | Sélection | Victoire si présente |
|---|---|---:|---:|---:|---:|---:|
| M0 solo | Dalleva | 1223 | 1223 | 92 (4,60 %) | 90 (4,50 %) | 40 (44,44 %) |
| M0 solo | Maître des brumes | 1172 | 926 | 84 (4,20 %) | 84 (4,20 %) | 50 (59,52 %) |
| M0 solo | Don Gabriel | 1196 | 1174 | 72 (3,60 %) | 72 (3,60 %) | 35 (48,61 %) |
| M0 duo | Dalleva | 1262 | 1262 | 9 (0,45 %) | 9 (0,45 %) | 4 (44,44 %) |
| M0 duo | Maître des brumes | 1229 | 1035 | 7 (0,35 %) | 7 (0,35 %) | 5 (71,43 %) |
| M0 duo | Don Gabriel | 1241 | 1241 | 3 (0,15 %) | 3 (0,15 %) | 1 (33,33 %) |
| M3 solo | Dalleva | 1223 | 1222 | 58 (2,90 %) | 58 (2,90 %) | 17 (29,31 %) |
| M3 solo | Maître des brumes | 1172 | 683 | 46 (2,30 %) | 45 (2,25 %) | 21 (46,67 %) |
| M3 solo | Don Gabriel | 1196 | 1152 | 51 (2,55 %) | 51 (2,55 %) | 20 (39,22 %) |
| M3 duo | Dalleva | 1262 | 1262 | 4 (0,20 %) | 4 (0,20 %) | 0 (0,00 %) |
| M3 duo | Maître des brumes | 1229 | 823 | 5 (0,25 %) | 5 (0,25 %) | 2 (40,00 %) |
| M3 duo | Don Gabriel | 1241 | 1241 | 6 (0,30 %) | 6 (0,30 %) | 3 (50,00 %) |

### Combats rejoués à plateau comparable

Le bot remplace rarement une unité en duo, où chaque joueur n’a que quatre places de recrue. Même Simple Paul n’y est déployé que 15 fois en M0 et 16 fois en M3. Le 0/4 de Dalleva en duo M3 reste incertain. Pour distinguer cet effet du rendement en combat, le banc rejoue le premier combat éligible de l’acte III de chaque expédition en remplaçant la première recrue déployée à une étoile de coût inférieur à 5. Même case, mêmes objets, ennemis et graine. Les synergies sont recalculées. Ces remplacements expérimentaux ignorent boutique et serments et ne sont pas conservés.

| Mode | Combats | Victoires initiales | Dalleva | Maître | Gabriel | Paul |
|---|---:|---:|---:|---:|---:|---:|
| M0 solo | 1 074 | 935 | 958 | 980 | 982 | 945 |
| M0 duo | 209 | 183 | 184 | 189 | 195 | 190 |
| M3 solo | 734 | 614 | 629 | 641 | 662 | 619 |
| M3 duo | 165 | 149 | 146 | 155 | 158 | 153 |

Dalleva perd trois combats en duo M3 dans ce remplacement sans choix de rang. En ciblant la première recrue éligible **à l’avant** dans tous les combats éligibles de l’acte III, elle passe de 295 à 304 victoires sur 415 combats en M0 duo et de 220 à 228 sur 315 en M3 duo. Gabriel atteint respectivement 326 et 249. Plusieurs combats peuvent venir de la même expédition. Les trois profils apportent donc des victoires dans certaines configurations. Aucun ne figure dans la majorité des victoires naturelles. Surveiller Gabriel en première ligne et le faible recrutement en duo lors des playtests.

## #186 · Deuxième lot de légendaires

18 décembre 2026 · Codex. [Fiches L2, L4 et L5](design/roster-legendaires-epiques.md). Coût 5, neuf copies avant rotation. Les trois traits personnels comptent pour les Prismatiques. Les familles collectives et leurs paliers restent inchangés.

Banc #180 relancé sur la 1.05.0 et sur #186, 2 000 parties par mode et par version, graines 2001 à 4000 incluses, 22 rounds, Raisonnable, Rival 1, E0R3, Aurun seul ou avec Dagslys, sans Découverte ni retenue manuelle.

| Mode | Victoires 1.05 | Victoires #186 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 722 (36,10 %) | 716 (35,80 %) | −0,30 |
| M0 duo | 625 (31,25 %) | 654 (32,70 %) | +1,45 |
| M3 solo | 348 (17,40 %) | 362 (18,10 %) | +0,70 |
| M3 duo | 315 (15,75 %) | 324 (16,20 %) | +0,45 |

Le premier essai sans plafond donnait 680 victoires en duo M0 (+2,75 points). Pour préserver la variété des coûts inférieurs dans les 32 places, quand il reste juste assez de retraits pour ramener le coût 5 à quatre recrues, le tirage choisit uniformément parmi les légendaires encore amovibles. Le socle de 20, dont Paul, et les garanties de familles restent prioritaires. Ni les ennemis, ni les probabilités par coût, ni les poids des doublons ne changent.

### Présence et recrutement

Chaque colonne compte des expéditions. « Acte III » indique une page déjà ouverte à la première préparation de cet acte, « Ouverte » inclut aussi les ouvertures plus tardives et celles des parties écourtées. Les victoires portent sur les déploiements.

| Mode | Recrue | Rotation | Acte III | Ouverte | Achat | Déploiement | Victoires |
|---|---|---:|---:|---:|---:|---:|---:|
| M0 solo | Mère Braisière | 819 | 580 | 795 | 46 | 46 | 23 |
| M0 solo | Virecric | 887 | 591 | 797 | 40 | 40 | 17 |
| M0 solo | Mèchambre | 842 | 593 | 711 | 55 | 55 | 21 |
| M0 duo | Mère Braisière | 864 | 728 | 864 | 8 | 8 | 1 |
| M0 duo | Virecric | 869 | 719 | 859 | 5 | 5 | 4 |
| M0 duo | Mèchambre | 894 | 712 | 814 | 8 | 8 | 3 |
| M3 solo | Mère Braisière | 819 | 439 | 777 | 34 | 34 | 16 |
| M3 solo | Virecric | 887 | 439 | 764 | 32 | 32 | 7 |
| M3 solo | Mèchambre | 842 | 427 | 585 | 33 | 32 | 9 |
| M3 duo | Mère Braisière | 864 | 550 | 864 | 8 | 8 | 2 |
| M3 duo | Virecric | 869 | 571 | 858 | 6 | 6 | 4 |
| M3 duo | Mèchambre | 894 | 557 | 716 | 10 | 10 | 2 |

Les quatre modes respectent ±2 points. Les 5 à 10 déploiements par recrue en duo ne suffisent pas à classer les trois unités. Surveiller en particulier le placement de Virecric derrière un allié dont la jauge peut encore absorber 30 mana.

## #187 · Sourdent et L’Enversière

18 décembre 2026 · Codex. [Fiches L3 et L6](design/roster-legendaires-epiques.md). Les deux recrues coûtent 5. Les neuf légendaires partagent la rotation de #186, qui vise quatre places, Paul compris, sous réserve des garanties de familles. Les traits personnels Dernier cran et Double reflet comptent pour les Prismatiques. Les paliers de Néant et de Reflets restent inchangés.

Le banc #180 compare la 1.06.0 et #187 sur les mêmes graines 2001 à 4000 incluses, soit 2 000 parties par mode et 8 000 par version. Campagne de 22 rounds, bot Raisonnable, Rival 1, E0R3, Aurun seul ou avec Dagslys, sans Découverte ni retenue manuelle.

| Mode | Victoires 1.06.0 | Victoires #187 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 716 (35,80 %) | 706 (35,30 %) | −0,50 |
| M0 duo | 654 (32,70 %) | 648 (32,40 %) | −0,30 |
| M3 solo | 362 (18,10 %) | 379 (18,95 %) | +0,85 |
| M3 duo | 324 (16,20 %) | 325 (16,25 %) | +0,05 |

Les quatre écarts restent dans la tolérance de ±2 points. Les valeurs des deux fiches sont conservées. Aucun ajustement des ennemis, du joueur ou des règles de boutique.

### Présence et recrutement

Chaque nombre compte des expéditions. « Acte III » indique une page déjà ouverte à la première préparation de cet acte. « Ouverte » couvre aussi les ouvertures ultérieures et les parties écourtées. Les victoires concernent les parties avec déploiement.

| Mode | Recrue | Rotation | Acte III | Ouverte | Achat | Déploiement | Victoires |
|---|---|---:|---:|---:|---:|---:|---:|
| M0 solo | Sourdent | 640 | 377 | 513 | 26 | 26 | 18 |
| M0 solo | L’Enversière | 678 | 322 | 564 | 27 | 27 | 6 |
| M0 duo | Sourdent | 676 | 465 | 566 | 3 | 3 | 2 |
| M0 duo | L’Enversière | 710 | 618 | 710 | 5 | 5 | 1 |
| M3 solo | Sourdent | 640 | 277 | 498 | 16 | 16 | 5 |
| M3 solo | L’Enversière | 678 | 258 | 501 | 17 | 17 | 3 |
| M3 duo | Sourdent | 676 | 356 | 565 | 2 | 2 | 2 |
| M3 duo | L’Enversière | 710 | 469 | 710 | 4 | 4 | 2 |

Le banc mesure l’effet global de la rotation. Avec seulement 2 à 5 déploiements par recrue et par mode en duo, il ne permet pas de classer les deux unités. En playtest, relever la jauge avant la frappe de Sourdent et le nombre de colonnes encore pleines au tir de L’Enversière.

## #188 · Les trois premières épiques des JDR · 18 décembre 2026 · Codex

Le [premier lot](design/roster-legendaires-epiques.md#neuf-épiques--4-lueurs-chacune) porte le catalogue à six épiques. Le socle et les douze places de rotation restent inchangés. Le moteur garantit désormais au moins trois épiques par expédition. Toltaak reste libre. En son absence, Seredon est libre. Si les deux manquent, la première nouvelle épique par identifiant dans la rotation est disponible sans Serment. Une recrue libre reste payante.

| Recrue et famille | PV / ATQ / armure / vitesse / mana | Défense et Ultime à une étoile | Serment ou affinité |
|---|---|---|---|
| Nerath · Néant | 78 / 8 / 1 / 4 / 80 | 16 PV pour 20 mana. Lame du néant inflige 36 à l’ennemi le plus bas en PV. | 4 éliminations hors invocations ou Dorchadas |
| Ryujin · Reflets | 48 / 7 / 0 / 3 / 85 | 12 de bouclier pour 15 mana. Le grain frappe la colonne pour 20 et retarde les survivants de 15 instants. | 12 Ultimes ou Yunnah |
| Eldrichter · Terre | 84 / 6 / 3 / 3 / 80 | 16 de bouclier pour 20 mana. Les portes donnent 20 de bouclier à tout l’avant allié. | 100 dégâts absorbés ou Fab |

Les deux options d’Éveil par recrue se déclenchent au premier Offensif. Les affaiblissements touchent tous les ennemis et les bonus toute l’équipe.

- **Nerath** · Plaie noire inflige 4 de Saignement sur deux actions. Souffle emprunté régénère 3 PV sur trois actions.
- **Ryujin** · Vent debout ralentit de 25 % sur trois actions. Vent arrière donne 20 % de Hâte sur trois actions.
- **Eldrichter** · Herse donne 1 d’armure pendant 160 instants. Source royale rend 12 mana.

### Banc #180 contre la 1.07.0

Référence b0fd3cb recalculée hors Unity. Pour chaque version, 2 000 parties par mode, graines 2001 à 4000 incluses, 22 rounds, Raisonnable, Rival 1, E0R3, progression neuve, Aurun seul ou avec Dagslys, 3 ou 10 reliques, sans Découverte ni retenue manuelle.

| Mode | Victoires 1.07.0 | Victoires #188 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 706 (35,30 %) | 742 (37,10 %) | +1,80 |
| M0 duo | 648 (32,40 %) | 671 (33,55 %) | +1,15 |
| M3 solo | 379 (18,95 %) | 393 (19,65 %) | +0,70 |
| M3 duo | 325 (16,25 %) | 357 (17,85 %) | +1,60 |

En M0 solo, le premier essai atteignait 756 victoires (+2,50 points). Pour réduire les coups ordinaires du finisseur, Nerath est passé de 9 à 8 en attaque et de 5 à 4 en vitesse (749 victoires). Ryujin est ensuite passé de 4 à 3 en vitesse pour aligner sa cadence de contrôle sur celle du Canon. Les quatre écarts finaux respectent ±2 points. Aucun ennemi, aucune vague ni règle adverse modifiés.

### Présence et recrutement

Chaque colonne compte des expéditions. « Acte II » compte les recrues déjà éligibles à la première préparation de cet acte, secours compris. Toutes les recrues présentes en rotation ont fini par être accessibles sur ces graines. La dernière colonne compte les victoires avec déploiement.

| Mode | Recrue | Rotation | Acte II | Achat | Déploiement | Victoires |
|---|---|---:|---:|---:|---:|---:|
| M0 solo | Nerath | 959 | 959 | 105 | 104 | 46 |
| M0 solo | Ryujin | 987 | 981 | 116 | 116 | 35 |
| M0 solo | Eldrichter | 1036 | 815 | 116 | 116 | 42 |
| M0 duo | Nerath | 1020 | 1020 | 11 | 11 | 6 |
| M0 duo | Ryujin | 1027 | 1027 | 7 | 7 | 5 |
| M0 duo | Eldrichter | 1045 | 1026 | 14 | 14 | 11 |
| M3 solo | Nerath | 959 | 950 | 84 | 84 | 32 |
| M3 solo | Ryujin | 987 | 969 | 96 | 96 | 29 |
| M3 solo | Eldrichter | 1036 | 927 | 87 | 87 | 18 |
| M3 duo | Nerath | 1020 | 1014 | 10 | 10 | 5 |
| M3 duo | Ryujin | 1027 | 1016 | 9 | 9 | 3 |
| M3 duo | Eldrichter | 1045 | 1035 | 13 | 13 | 6 |

Avec 7 à 14 déploiements par recrue et par mode en duo, le banc permet de vérifier la courbe globale. Les résultats individuels en duo restent trop rares pour classer les trois recrues. En playtest, vérifier surtout la première protection d’Eldrichter face aux équipes rapides.

## #190 · Primas, Kelemis et Gileon Aebald · 18 décembre 2026 · Codex

Le catalogue compte neuf épiques à 4 lueurs. Les valeurs des [fiches E4 à E6](design/roster-legendaires-epiques.md#e4--primas--primas) sont conservées. Les trois familles existaient déjà.

| Recrue et famille | PV / ATQ / armure / vitesse / mana | Défense et Ultime à une étoile | Serment fixe ou affinité |
|---|---|---|---|
| Primas · Céleste | 74 / 8 / 1 / 5 / 75 | Garde royale donne 14 de bouclier pour 15 mana. La botte du Faucon inflige 24 en mêlée, puis 14 à la même cible vivante si Primas a encore du bouclier. | Déclencher Éclipse ou jouer Aurun |
| Kelemis · Gardiens du Labyrinthe | 82 / 9 / 1 / 4 / 85 | Fer froid donne 16 de bouclier pour 20 mana. Frappe divine inflige 32 à l’ennemi à la plus forte attaque, puis lui retire 1 d’armure pendant 60 instants. | Gagner en moins de 40 actions ou jouer Fab |
| Gileon Aebald · Reflets | 46 / 6 / 0 / 4 / 85 | Facette donne 12 de bouclier pour 15 mana. Les heures de verre infligent 16 au rang avant ennemi et ralentissent les survivants de 25 % pendant deux actions. | Appliquer 40 affaiblissements ou jouer Lysanne |

### Éveils proposés

Au premier Offensif, les bonus s’appliquent à toute l’équipe et les malus à tous les ennemis.

- **Primas** · Ailes d’or donne 9 de bouclier pour préparer la seconde touche. Pointe vive donne 18 % de Hâte sur trois actions.
- **Kelemis** · Fêlure applique une Marque de 20 % sur trois actions. Acier trempé donne 2 d’attaque pendant 160 instants.
- **Gileon** · Heure suspendue ralentit de 20 % sur trois actions. Solstice rend 10 mana.

### Banc #180 contre la 1.08.0

Référence 4574aeb recalculée hors Unity. Chaque version joue les mêmes 2 000 graines par mode, de 2001 à 4000 incluses, sur 22 rounds. Bot Raisonnable, Rival 1, E0R3, progression neuve, Aurun seul ou avec Dagslys, 3 ou 10 reliques, sans Découverte ni retenue manuelle.

| Mode | Victoires 1.08.0 | Victoires #190 | Écart en points |
|---|---:|---:|---:|
| M0 solo | 742 (37,10 %) | 748 (37,40 %) | +0,30 |
| M0 duo | 671 (33,55 %) | 696 (34,80 %) | +1,25 |
| M3 solo | 393 (19,65 %) | 390 (19,50 %) | −0,15 |
| M3 duo | 357 (17,85 %) | 357 (17,85 %) | 0,00 |

Le premier essai donnait 713 victoires en M0 duo (+2,10 points). Donner la priorité au premier lot pour la place libre (714) ou garantir quatre épiques (722) accentuait l’écart. La rotation finale garde le minimum de trois et vise un maximum de quatre, sous réserve des garanties de familles et de la priorité de retrait des légendaires. Sur les 2 000 graines de chaque menace, 1 673 rotations solo et 1 557 rotations duo contiennent trois ou quatre épiques. Les autres en contiennent cinq à sept. Les douze places de rotation et la règle de l’épique libre de #188 restent inchangées. Aucun ennemi ni aucune vague n’a été modifié.

### Recrutement par expédition

« Accessible » compte les parties où la recrue est libre ou son Serment ouvert à la fin de la partie. « Acte II » mesure l’éligibilité à la première préparation de cet acte. La dernière colonne compte les victoires avec déploiement.

| Mode | Recrue | Rotation | Accessible | Acte II | Achat | Déploiement | Victoires |
|---|---|---:|---:|---:|---:|---:|---:|
| M0 solo | Primas | 788 | 788 | 788 | 76 | 76 | 34 |
| M0 solo | Kelemis | 652 | 634 | 634 | 53 | 52 | 26 |
| M0 solo | Gileon | 718 | 647 | 230 | 44 | 43 | 22 |
| M0 duo | Primas | 835 | 835 | 835 | 7 | 7 | 4 |
| M0 duo | Kelemis | 720 | 135 | 134 | 2 | 2 | 1 |
| M0 duo | Gileon | 718 | 718 | 529 | 7 | 7 | 4 |
| M3 solo | Primas | 788 | 788 | 779 | 67 | 67 | 14 |
| M3 solo | Kelemis | 652 | 606 | 597 | 48 | 48 | 13 |
| M3 solo | Gileon | 718 | 597 | 251 | 45 | 44 | 12 |
| M3 duo | Primas | 835 | 835 | 833 | 7 | 7 | 3 |
| M3 duo | Kelemis | 720 | 126 | 126 | 2 | 2 | 0 |
| M3 duo | Gileon | 718 | 717 | 602 | 6 | 6 | 2 |

Le banc valide la courbe globale à ±2 points. En duo, Kelemis n’est déployé que deux fois par mode. Vérifier en playtest l’accès à son Serment de vitesse sans Fab. Les effectifs en duo ne permettent pas de classer les trois recrues.
