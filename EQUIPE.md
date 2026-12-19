# EQUIPE.md — Qui fait quoi (suivi en direct)

> Mis à jour par Claude (coordinateur) **à chaque lancement et à chaque fin de travail**.
> Dernière mise à jour : **2026-12-14, 19 h 30**.
> Détail des tâches : `TASKS.md`. Rôles complets : `docs/TEAM.md`. Skills à lire par rôle : `AGENTS.md`.

## En ce moment

| Qui | Sur quoi | Statut | Depuis | Branche |
|---|---|---|---|---|
| 🤖 **Codex** | #187 Sourdent et L’Enversière | À relire | 18/12 | codex/187-legendaires3 |
| 🛰️ **Antigravity** | Relais de Codex pour les images ; sprites des 13 adversaires livrés | 🟢 Disponible | 15/12 | — |
| 🧭 **Claude** | Coordination, relecture, builds ; a livré 0.33.1 → 1.24.0 ; carte blanche de Woody sur le design depuis le 15/12 | 🟢 Disponible | 15/12, 3 h | `main` |
| 🎮 **Woody** | Test en duo à deux PC (Woody cherche un 2e joueur) ; personnages de ses JDR pour les héros 2 et 3 ; accès Discord | ⏳ À toi | 15/12 | — |

## Prochaines étapes (dans l'ordre)

Plan complet : [docs/QA/vision-0.36.md](docs/QA/vision-0.36.md).

| # | Quoi | Qui | Quand |
|---|---|---|---|
| 1 | Test en duo à deux PC avec un 2e joueur humain (aucun build pendant le test) | Woody + un ami | Date à fixer par Woody |
| 2 | Prochain plan à établir : Domaine v2 (marche animée), bug de police « ConArmer », pic du round 14 | Claude + agents | Ensuite |

## L'équipe

| Membre | Type | Rôle | Dernière livraison |
|---|---|---|---|
| 🎮 **Woody** | Humain | Directeur créatif : vision, décisions, playtests, publication | Retours du playtest 0.7 (bugs d'UI, son, attaques, synergies) |
| 🧭 **Claude** | Claude Code | Coordinateur : planifie, lance l'équipe, valide (tests, build, captures), fusionne dans `main` | Musiques ACE-Step (4 pistes) ; 0.7.0 |
| 🤖 **Codex** | OpenAI Codex (`codex exec`) | Second développeur : grosses tâches de code, génération d'images (Agent Sprite Forge) | Sprites du roster, son procédural (#041), début de #042 |
| 🎲 game-designer | Agent Claude | Règles, unités, synergies, progression | Atelier 0.7 : fusion, plateau, innovation |
| ⚖️ balance-designer | Agent Claude | Chiffres, économie, simulations | — |
| ⚔️ gameplay-programmer | Agent Claude | Moteur de combat, plateau, boutique (C# déterministe) | #042 gameplay : Éveils, plateau 2×5, réserve |
| 🖥️ ui-developer | Agent Claude | Écrans, HUD, ergonomie PC et mobile | #042 UI : fusion visible, indicateurs de place et de rôle |
| 🖌️ art-director | Agent Claude | Direction artistique, briefs d'images | Brief du plateau et du fond du Manoir |
| 🔧 technical-artist | Agent Claude | Intégration des visuels dans Unity, effets, shaders | Décor du Manoir dans le jeu |
| 🔊 audio-designer | Agent Claude | Sons, musique, mixage | #046 sons Kenney (34 effets + jingles) |
| 📜 narrative-designer | Agent Claude | Univers, noms, textes, tutoriel | Textes du prototype, tutoriel de Peikko |
| 🧪 qa-tester | Agent Claude | Plans de test, audit, bugs | Audit d'ergonomie (46 points), plan de playtest |
| 🌐 network-programmer | Agent Claude | Coop en ligne | — (prévu pour la 1.0) |
| 📋 producer | Agent Claude | Planning, jalons, risques | — |
| 📣 marketing-community | Agent Claude | Pitch, page Steam, trailer | — |
| 🔍 code-reviewer | Agent Claude | Relecture avant fusion | — |

## Outils de l'équipe

| Outil | Sert à | Coût |
|---|---|---|
| Agent Sprite Forge (via Codex) | Sprites et décors en pixel art | Inclus dans l'abonnement ChatGPT |
| ACE-Step 1.5 (local, RTX 5080) | Musique | Gratuit (MIT) |
| Packs Kenney | Effets sonores | Gratuit (CC0) |
| Unity 7000.0.0a23 | Moteur, tests, build | — |

## Journal (le plus récent en haut)

| Heure | Qui | Quoi |
|---|---|---|
| 18/12 | Codex | #187 · Sourdent et L’Enversière, banc #180, tests et autoshots terminés. À relire par Claude. |
| 18/12 | Codex | #187 · Prise en charge du dernier lot de légendaires sur codex/187-legendaires3. |
| 18/12 | Codex | #180 · Codex des Serments, tests et équilibrage terminés sur codex/180-serments. À relire par Claude. |
| 19/12 | Codex + Claude | **1.24.0 livrée** : joueur automatique : expéditions complètes en solo et duo local déterministes, journal JSONL, résumé et captures par partie, détection des blocages ; docs/QA/autoplay.md |
| 19/12 | Codex + Claude | **1.23.0 livrée** : cases de terrain intégrées au sol : marques peintes en perspective, bords adoucis, animations propres à chaque terrain, onde de conquête, plus d'icônes carrées en combat |
| 19/12 | Codex + Claude | **1.22.0 livrée** : déplacements continus et fluides (marche procédurale, évitement, respiration désynchronisée), arène projetée dans le sol de chaque salle (plus rien dans les murs), corrections QA P2/P3/P4/P7 ; tâches #214–#215 |
| 19/12 | Codex + Claude | **1.21.0 livrée** : animations de combat, paquet 3 : rejeton, objet animé, esprit des marées (tous les ennemis de mêlée sont animés) ; rapport QA d'Antigravity 1.20 et tâches #204–#213 |
| 19/12 | Codex + Claude | **1.20.0 livrée** : animations de combat, paquet 2 : tour, majordome, araignée des tombes, veilleur |
| 19/12 | Codex + Claude | **1.19.0 livrée** : animations de combat, paquet 1 : squelette guerrier, petit slime, rats, pion ; les unités animées gardent la hauteur de leur sprite fixe |
| 18/12 | Codex + Claude | **1.18.0 livrée** : combat phase 2, lot 4 : barres de vie « Cartouche tactique » (PV gradués, bouclier, mana, jauge d'action, cartouche J1 cyan / J2 orange), altérations au-dessus, survol, barre de boss en haut d'écran, anti-collision, option PV chiffrés |
| 18/12 | Codex + Claude | **1.17.0 livrée** : combat phase 2, lot 3 : IA ennemie et Rival adaptés aux portées hex et à la dalle centrale, boucles de déplacement corrigées (test 512 graines), tutoriel et portée dans les infobulles, joueur renforcé (M0 53,1 % solo / 52,2 % duo) |
| 18/12 | Codex + Claude | **1.16.0 livrée** : combat phase 2, lot 2 : compétences, familles, combos, objets et reliques réécrits pour la grille hexagonale, terrains dynamiques et dalle centrale disputée, équilibrage recalé (M0 49 % solo / 47 % duo) ; tests Unity alignés sur le chargement du jeu |
| 18/12 | Codex + Claude | **1.15.0 livrée** : contact réel en mêlée : combattants quasi collés (≤ 3,3 px), encerclement réparti, frappes synchronisées avec le coup reçu, étincelles, micro-arrêt, mort face à l'adversaire ; simulation inchangée |
| 18/12 | Codex + Claude | **1.14.0 livrée** : grille hexagonale invisible pendant le combat et au résultat (décor, terrains et unités seulement), cases de placement conservées en préparation |
| 18/12 | Codex + Claude | **1.13.0 livrée** : combat phase 2, lot 1 : arène hexagonale 6×5 / 8×6, déplacements réels case par case, portées en hexagones, coop protocole 17, équilibrage recalé (M0 ~54 %) ; étude phase 2 d'Antigravity |
| 18/12 | Codex + Claude | **1.12.0 livrée** : combat vivant : lecture en temps continu (toutes les unités agissent en même temps), mêlées qui marchent vers leur cible et reviennent, élan rétabli pour les unités animées, jauges individuelles, impacts ; simulation inchangée |
| 18/12 | Codex + Claude | **1.11.0 livrée** : Aurun et héros sous-dimensionnés agrandis, barres de vie au-dessus des têtes, altérations sur le flanc, camp ennemi plus compact (#192) ; coop : plus d'événement sans choix, choix synchronisés, protocole 16 (#194) ; étude du combat vivant par Antigravity |
| 18/12 | Codex + Claude | **1.10.0 livrée** : domaine Steinhart : plus de socle sous les pieds du héros (demande de Woody) |
| 18/12 | Codex + Claude | **1.09.0 livrée** : chevauchement vertical corrigé et contrôlé sur toutes les captures (#189) ; épiques du JDR Primas, Kelemis et Gileon Aebald jouables et animés (#190) ; mise en page mobile corrigée |
| 18/12 | Codex + Claude | **1.08.0 livrée** : épiques tirés du JDR de Woody : fiches des 9 (anciens épiques en réserve) ; Nerath Pyrlos, Ryujin et Eldrichter WaterBellow jouables et animés |
| 18/12 | Codex + Claude | **1.07.0 livrée** : derniers légendaires animés : Sourdent (tenailles, Mutisme) et L'Enversière (tir de cristal) ; les 8 légendaires sont au complet |
| 18/12 | Codex + Claude | **1.06.0 livrée** : légendaires paquet 2 animés : Mère Braisière (rideau de feu), Virecric (cloche, mana), Mèchambre (soin, page secrète de l'échiquier) ; 4 légendaires max par rotation |
| 18/12 | Codex + Claude | **1.05.0 livrée** : plus aucun anneau ni socle sous les unités (demande de Woody) : seul le terrain reste ; sélection sur le contour, repères de dépôt pendant le glisser seulement |
| 18/12 | Codex + Claude | **1.04.0 livrée** : chevauchement des grands légendaires corrigé (ordre de dessin, décalage) sans réduire l'échelle du plateau ; autoshots silhouette masquée et hauteur d'Aurun |
| 18/12 | Codex + Claude | **1.03.0 livrée** : grands légendaires (Maître des brumes, Don Gabriel) affichés à 1,5× Aurun, placement en quinconce ; noms des légendaires lisibles en boutique |
| 18/12 | Codex + Claude | **1.02.0 livrée** : 3 premiers légendaires animés : le Maître des brumes (dragon blanc du JDR), Don Gabriel (pégase de lumière), Dalleva ; fiches des 8 légendaires et 9 épiques ; découpe des planches aux lignes vides |
| 18/12 | Codex + Claude | **1.01.0 livrée** : Codex des Serments : déblocages en partie des coûts 3–5 (15 conditions fixes, tirées ou secrètes), affinités du héros, progression commune en coop, relance offerte au premier rare libéré ; protocole coop 15 |
| 18/12 | Codex + Claude | **1.00.0 livrée** : rotation du roster par graine (32 recrues par partie, socle + tirage garanti), encart « Cette expédition » au Portail et fiche en partie, 3 héros tirés au choix ; 5 familles secondaires ajoutées pour garantir les paliers 4 |
| 18/12 | Codex + Claude | **0.99.0 livrée** : vitesse de combat mémorisée, récompenses accélérables et regroupées, bilan de fin de partie (courbe du Voile, 3 combats les plus durs, MVP, meilleure combinaison, retournement, Ultimes retenues, Menace suivante) |
| 18/12 | Codex + Claude | **0.98.0 livrée** : 4 niveaux d'intensité visuelle et sonore ; sons Ultime prête, bouclier, Ultime libérée, combinaisons ; impacts regroupés et ducking ; musique adaptative |
| 18/12 | Codex + Claude | **0.97.0 livrée** : difficulté mesurée round par round (docs/QA/difficulte-par-round.md) ; pics R7, R13–14, R20–22 renforcés, respirations R8 et R15 ; Voile restant des gagnants 21→15 (solo), 22→17 (duo) |
| 18/12 | Codex + Claude | **0.96.0 livrée** : option B : retenir l'Ultime du héros (1 fois par combat, portrait ou U/O, coop en ligne protocole 14) ; jauges rapprochées des unités, panneau FRISE vide remplacé par les commandes de héros |
| 17/12 | Codex + Claude | **0.95.0 livrée** : lisibilité du combat lot 1 (zones fixes, jauges séparées, frise visible, menaces et Ultimes imminentes, statuts +N, journal application/déclenchement) ; Yunnah en famille Reflets (+ Chope au palier 3) ; Codex outillé (rôles dans AGENTS.md, 29 skills) |
| 18/12 | Codex + Claude | **0.94.0 livrée** : alchimiste, archer, chandelier, goule, slime, spectre animés ; petites créatures à leur vraie taille (araignée, slime, gargouille, porte, canon, Ipapip) ; sols de terrain sur un calque à eux, jamais devant les unités ; note de reprise docs/REPRISE-CODEX.md |
| 17/12 | Codex + Claude | **0.93.0 livrée** : audit UI lot 4 : Portail (choix des héros, déblocages, J1/J2, Menace dépliable), Domaine (enseignes, aides souris/tactile), arbre de talents (aperçu, remboursement confirmé), salon coop (validation du code, copie, connexion annulable) ; 2 vrais bugs corrigés (code coop écrasé, bouton qui débordait au survol) |
| 17/12 | Codex + Claude | **0.92.0 livrée** : audit UI lot 3 : portes et carte harmonisées (destination explicite, accord duo, achat prévu), combat (jauges renforcées, lanceur et cibles signalés, bandeau court), résultats et récompenses clarifiés (gains immédiats / différés, porteur, Archives) |
| 17/12 | Codex + Claude | **0.91.0 livrée** : audit UI lot 2 : boutique allégée (prix, fusion et verrou clairs), rang = « +1 place » distinct du niveau du héros, avertissements avant combat regroupés, synergies, fiches et tutoriel réorganisés |
| 17/12 | Codex + Claude | **0.90.0 livrée** : audit UI lot 1 : menu titre clarifié (Continuer, solo, coop locale, coop en ligne, reprise), hiérarchie des boutons, focus clavier, options défilantes et repliables, avertissement avant d’abandonner des réglages |
| 17/12 | Codex + Claude | **0.89.0 livrée** : interface allégée (fiche au clic droit / appui long / I, cases au sol seulement au placement, onglet Ordre, Banc et Malle repliables, #167) ; coop en ligne : déplacements corrigés, reconnexion avec le même code, attente 5 min, protocole 13 (#168) ; audit UI 0.88 (docs/QA/audit-ui-0.88.md) |
| 17/12 | Codex + Claude | **0.88.0 livrée** : Peikko ingénieur (design choisi par Woody), tourelles feu / poison sur le plateau, arbre et icônes remaniés (#166) |
| 17/12 | Codex + Claude | **0.87.0 livrée** : familles de base des héros + famille au palier 3 (#165), arbre de talents illustré « à la WoW » avec 56 icônes, Invité et Fab redessinés, 9 recrues animées (toutes les recrues sont désormais animées) |
| 17/12 | Codex + Claude | **0.86.0 livrée** : ressenti (secousses, arrêts sur impact, flash, chiffres hiérarchisés, sons distincts, ducking, achat qui vole, fusion célébrée, fins mises en scène, #164) ; bouton explicite Combattre / Continuer vers et carte « Ici » (#164b) ; Yunnah (design de Woody) et Lysanne redessinées et animées ; gargouille, golem d’os, araignée animés |
| 17/12 | Codex + Claude | **0.85.0 livrée** (lot 3 de l’audit) : mode démo (fin après R14, `build.ps1 -Demo`), Aurun 180 PV / 15 ATQ au niveau 5, revente de la fusion assistée plafonnée, courbe R6–R7 et R14–R15 lissée, copie version + graine, checklist démo Steam |
| 17/12 | Codex + Antigravity (images) + Claude | **0.84.0 livrée** : Sorcière de sang, Ombre d’Orsolf et Prêtre corrompu animés |
| 17/12 | Codex (images) + Claude | **0.83.0 livrée** : vrais sols de terrain en pixel art (Autel, Ronces, Brume, Source, Givre, Braises, Pierre runique) à la place des ovales colorés, visibles aussi sous les ennemis |
| 17/12 | Codex + Claude | **0.82.0 livrée** (lot 2 de l’audit) : XP sur les portes de la carte et prochain palier d’Aurun, compteur de fusion « 2/3 » et réserve sur les cartes d’achat, Éveil reporté sous charme, bot de simulation plus réaliste (contrôle 2001–4000 : 31,6 % solo, 28,9 % duo). Échelle entière des sprites retirée par Claude |
| 17/12 | Codex + Claude | **0.81.0 livrée** (lot 1 de l’audit Codex) : sauvegarde solo protégée en fin de partie en ligne, « Retour au salon », réseau plus robuste, sauvegardes incohérentes refusées, bilan de défaite clair, Ultime d’Aurun qui progresse, nom de l’Éveil affiché |
| 17/12 | Codex (Pro) + Claude | **0.80.0 livrée** : salles sans combat corrigées, Éveils uniquement à 3★ (76 effets forts), XP et niveaux d’Aurun, Domaine « variété » (+15 % PV max), badges, offres en cartes ; animations retraitées plus nettes (palette et taille d’origine) |
| 17/12 | Antigravity + Claude | **0.79.0 livrée** : boss animés (Mère-Chandelier, Dame Orélie, Nalthevos). Lot #157 d’Antigravity mis en attente (Éveils déséquilibrés), patch conservé |
| 17/12 | Codex + Claude | **0.78.0 livrée** : héros « Aurun » partout (test anti-régression), terrain sous les unités, récap de fin de combat, types de salles sur la carte, bouton Domaine en fin de partie, Banc/Malle, panonceaux du Domaine, code coop lisible + Copier, tutoiement et vocabulaire unifiés (audit Antigravity) |
| 17/12 | Codex + Claude | **0.77.0 livrée** : 16 variantes d’équilibrage 3★ × rattrapage comparées sur 280 000 simulations ; par défaut E0R3 (Détermination du Rempart +8 %/essai, compensation, relance gratuite, aperçu de l’ennemi) ; option de test dans ≡ → Options → Jeu |
| 17/12 | Codex + Claude | **0.76.0 livrée** : Gobelins rééquilibrés (61 → 53 %), mini-scènes à 3 choix sans défilement (image à gauche, choix à droite), premiers ennemis animés (Orsolf, Chevalier noir, Cultiste) |
| 17/12 | Codex + Claude | **0.75.0 livrée** : fiche d’unité en icônes (familles avec progression, combinaisons, effets), lore retiré de la fiche ; Bestiaire au Domaine (71 personnages, silhouettes des non découverts, filtres, portrait animé et lore) |
| 17/12 | Claude | **0.74.0 livrée** : Canon à éther et Ysold animés (fond vert pour les personnages roses, découpe régulière quand un effet relie deux images) |
| 16/12 | Codex + Claude | **0.73.0 livrée** : lot B, familles jusqu’à 8 avec mécaniques, Prismatiques (bonus par autre famille active), trait légendaire Le Dormeur (Simple Paul), arbres des 7 héros et éveils des 36 recrues revus ; 10 animations (Simple Paul, Seredon, Ipapip, Brikk, Elise, Varimas, Herdoick, Nox, Tavernière, Fée) |
| 16/12 | Codex + Claude | **0.72.0 livrée** : lot C, les événements sans combat (taverne, mystère, repos, marchand, trésor) deviennent des mini-scènes plein écran (illustration, récit, choix, bilan) sans plateau ; animations Ignaf et Rayat |
| 16/12 | Codex + Claude | **0.71.0 livrée** : jeu renommé « Dernier Rempart » ; lot A (Fab de départ, 5 raretés, chances par acte, fusion des communes par deux dès le R8, Taverne 2★/3★ et Sceau, bannières de plateau) ; boutique clic = fiche, double-clic = achat, bourse ; vente immédiate ; Archives visibles au Domaine ; unités à 90 % ; animations Toltaak et Ricksack |
| 16/12 | Codex + Claude | **0.70.0 livrée** : plateau sans chevauchement (échelle des silhouettes), HUD secondaire atténué au repos, glossaire de 12 termes au survol ; captures automatiques muettes |
| 16/12 | Codex + Claude | **0.69.0 livrée** : fiche d'unité en sections avec icônes, épinglée au clic (croix, Échap), achat par bouton ; épée/arc en boutique, portraits centrés ; « tics » → « instants » ; Claude : finition pixel (palette, contour) des 13 persos animés |
| 16/12 | Codex + Claude | **Kit de playtest 1** : guide testeurs, questionnaire, grille d'observation (docs/QA/playtest-1-*.md) et feuille de route d'une page (docs/FEUILLE-DE-ROUTE.md) |
| 16/12 | Antigravity + Claude | **0.68.0 livrée** : animations de combat d'Elena, Miguel et Haraald ; quota d'images Antigravity épuisé (~3 h 40) |
| 16/12 | Antigravity + Claude | **0.67.0 livrée** : animations de combat de Brok, Crocs-de-Suie, L'Invité et du Tavernier |
| 16/12 | Antigravity + Claude | **0.66.0 livrée** : marche de Fab dans le Domaine, animations de combat de Peikko et Dorchadas (fond magenta resserré pour garder les violets) |
| 16/12 | Antigravity + Claude | **0.65.0 livrée** : animations de Fab, Lysanne et Yunnah (planches Antigravity, découpe `decouper_animations.py`), marche du Domaine plus rapide (400 px/s), portraits du Portail à hauteur égale |
| 16/12 | Codex + Claude | **0.64.0 livrée** : menu Options (son, vidéo, jeu, accessibilité, données avec réinitialisation du profil) depuis le titre et le menu ☰ |
| 16/12 | Codex + Claude | **0.63.0 livrée** : héros Fab (Lion de lumière), Sœur Lysanne et Yunnah (7 héros au Portail, recrutables sinon) ; Claude : sprites redécoupés avec transparence, textes des unités |
| 15/12 | Codex + Claude | **0.62.0 livrée** : choix du héros principal au Portail (Auron, Dagslys, Peikko, Dorchadas ; arbre par héros ; héros non choisis recrutables ; duo sans doublon) |
| 15/12 | Antigravity + Claude | **0.61.0 livrée** : lot 2 des builds cassés (10 objets moteurs, Trésor et Marchand 1 parmi 3, 4 reliques, vraies icônes) ; Claude : reliques regroupées en une pastille ×N dans la barre du haut |
| 15/12 | Codex + Antigravity + Claude | **0.60.0 livrée** : Offrande du Seuil, 6 reliques d'expédition à déblocage progressif (lot 1 des builds cassés) ; Codex à court de quota, Antigravity a fini le lot |
| 15/12 | Codex + Claude | **0.59.0 livrée** : adversaire intelligent (cases de terrain, contre-placement, duc qui anticipe les combinaisons en Menace 3–5) |
| 15/12 | Codex + Claude | **0.58.0 livrée** : courbe roguelite (profil neuf 9,2 %, mi-parcours 26 %, complet 45,7 % ; tout débloqué en ~15 runs) |
| 15/12 | Antigravity + Claude | **0.57.0 livrée** : Plan du manoir organique (pièces variées, couloirs coudés, murs et parquet) |
| 15/12 | Codex + Claude | **0.56.0 livrée** : options de l'arbre d'Auron équilibrées (écart ≤ 2 points par palier, builds 44,8–48,8 %) |
| 15/12 | Antigravity + Claude | **0.55.0 livrée** : arbre d'Auron en 4 paliers à choix exclusifs (validé par Woody), migration des profils |
| 15/12 | Codex + Claude | **0.54.0 livrée** : murs R6 (74→49 défaites) et R14 (100→80) lissés, difficulté reportée sur les boss R7 et R22 ; solo 42,6 % |
| 15/12 | Codex + Claude | **0.53.0 livrée** : carte en Plan du manoir avec brouillard, illustrations des salles sans combat, bug « ConArmer » corrigé |
| 15/12 | Antigravity + Claude | **0.52.0 livrée** : bulle d'info au clic droit au-dessus de l'unité, caméra plus large, police (C majuscule) corrigée |
| 15/12 | Codex + Claude | **0.51.0 livrée** : duo à 5 unités par joueur, vitesse, Passer et chemin d'un commun accord (retours du test duo réussi du 15/12) |
| 15/12 | Antigravity + Claude | **0.50.0 livrée** : mode Découverte (2 premières runs solo, Acte 1 simplifié) et bandeaux « Nouveau » |
| 15/12 | Antigravity + Claude | **0.49.0 livrée** : 18 icônes d'effets et de cases, marche d'Auron en 4 directions dans le Domaine |
| 15/12 | Antigravity + Claude | **0.48.0 livrée** : sound design refait d'après l'audit (premier lot de code d'Antigravity, en bac à sable) |
| 15/12 | Claude | **0.47.0 livrée** : nouvelles musiques (versions B choisies par Woody) et une musique par acte (acte 2 B, acte 3 A) |
| 15/12 | Codex + Claude | **0.46.0 livrée** : corrections du duo en ligne après le test de Woody, 6 unités par joueur en duo, code lisible (#122) |
| 15/12 | Codex + Claude | **0.45.0 livrée** : Marque, Lien d'âme, Mutisme, Gel (#121) |
| 15/12 | Codex + Claude | **0.44.0 livrée** : arbre d'Auron (12 talents), Menace 0 à 5, race narrative (#120) — plan vision-0.36 terminé |
| 15/12 | Codex + Claude | **0.43.0 livrée** : répartition des éléments, Éclipse calmée, Brasier et Fonte atteignables (#119) |
| 15/12 | Codex + Claude | **0.42.0 livrée** : score de fin → Archives, bilan avec conseils, cases de terrain plus lisibles (#118) |
| 15/12 | Codex + Claude | **0.41.0 livrée** : cases de terrain visibles (#117), 42,4 % de victoires du bot |
| 15/12 | Codex + Claude | **0.40.0 livrée** : bestiaire élargi, mini-boss à deux phases, acte 3 renforcé (#116) |
| 15/12 | Codex + Claude | **0.39.0 livrée** : effets sur la durée, accélération et ralentissement (#115) |
| 15/12 03 h 00 | Codex + Claude | **0.38.0 livrée** : carte à embranchements (#114) |
| 15/12 02 h 30 | Codex + Claude | **0.37.0 livrée** : Domaine Steinhart en vue de dessus (#113), Éclipse à 8 mana |
| 15/12 02 h 00 | Agents | Analyse de la vision (game design + équilibrage) ; Woody donne carte blanche ; plan #113 → #120 |
| 15/12 01 h 30 | Codex + Claude | **0.34.0 → 0.36.0** : coop en ligne prête (#109), combinaisons visibles (#110), équilibrage et simulation 1 000 parties (#111) |
| 15/12 01 h 00 | 10 agents | Analyse globale 0.33 (docs/QA/etat-du-jeu-0.33.md) |
| 15/12 00 h 30 | Codex + Claude | **0.33.0 livrée** : combinaisons d'Ultimes (+50 %) et Assistance (#107) |
| 15/12 00 h 00 | Claude | **0.32.1** : vrais sprites des 7 Gardiens du Labyrinthe |
| 14/12 23 h 15 | Codex + Claude | **0.32.0 livrée** : lot E (#105), roster tournant à 6 recrues par coût, vrais sprites des lots A à D |
| 14/12 21 h 30 | Claude | **0.31.0 livrée** : lot D (#104), boutique à 6 offres ; Gemini CLI abandonné, Antigravity installé |
| 14/12 20 h 00 | Claude | **0.29.0 et 0.30.0** : familles Remontage, Tournée, Céleste ; Seredon Steinhart |
| 16 h 00 | Codex | #099 dette technique coupée par la limite d'usage, reprise à 17 h 23 ; puis lot A du roster JDR (#101) |
| 15 h 50 | Claude | Roster JDR : 9 familles, 33 recrues (dont le Labyrinthe) |
| 15 h 40 | Claude | **0.24.1 livrée** : bouton « À deux · même écran », graine aléatoire |
| 15 h 30 | Codex + Claude | **0.24.0 livrée** : Campement-hub animé (#097) ; analyse de l'état du jeu (#096) ; roster élargi (#098) |
| 15 h 00 | Claude | **0.23.1 livrée** : animations de Thierry et Dagslys |
| 15 h 00 | Codex + Claude | **0.23.0 livrée** : Campement (#090) |
| 14 h 00 | Codex | **0.22.0 livrée** : PNJ récurrents et issues cachées (#094) |
| 13 h 15 | Codex + Claude | **0.21.0 livrée** : Contres et Pactes (#091–#093) |
| 02 h 30 | Claude | **0.20.3 / 0.20.4** : carte visible et trajet animé |
| 01 h 30 | Claude | **0.20.2 livrée** : entretien des ★★★ visible en duo |
| 01 h 00 | Codex | **0.20.1 livrée** : carte sur parchemin (#087) ; animations de héros bloquées (quota, AUTH_REQUIRED) |
| 00 h 40 | Codex | **0.20.0 livrée** : réglage du jalon (#086), entretien gardé par Woody |
| 00 h 20 | Codex | 0.19.0 : événements (#083) ; #084 validation |
| 00 h 00 | Codex | En cours : gels d'autoshot (#085), puis votes, portes et Intérêt du duc (#082) |
| 23 h 55 | Claude + Codex | **0.17.0 livrée** : relais duo (#080), carte procédurale en jeu (#081) |
| 23 h 30 | Claude + Codex | **0.16.0 livrée** : duo de 15,5 à 48 % (#078), synergies partagées (#079) |
| 23 h 15 | Claude | Générateur de carte procédurale (ManorMap), diagnostic du duo |
| 21 h 00 | Claude + Codex | 0.15.0 et 0.15.1 : refonte de l'interface, Aurun, menu ≡ ; dépôt GitHub privé |
| 19 h 30 | Codex | En cours : refonte de l'interface (#071 à #073) |
| 19 h 25 | Claude + Codex | **0.14.1 livrée** : animations d'Auron en jeu (#070) |
| 19 h 05 | narrative-designer | Catalogue d'événements aléatoires (docs/design/evenements.md) |
| 19 h 00 | Claude + Codex | **0.14.0 livrée** : deux portes (#068), Revenants (#069) |
| 18 h 50 | art-director | Pilote d'animations d'Auron ; maquette de la carte du manoir |
| 18 h 10 | Codex | En cours : #068 les deux portes, puis #069 les Revenants |
| 18 h 05 | art-director | En cours : pilote d'animations d'Auron ; maquette de la carte du manoir |
| 18 h 00 | ui-developer | Refonte de l'interface proposée (docs/design/ui-refonte.md) |
| 17 h 45 | game-designer | Pistes pour rendre le jeu plus fun (docs/design/pistes-fun.md) |
| 17 h 05 | Claude | **0.13.1 livrée** : aperçu du Rival au round suivant (#067) |
| 16 h 45 | game-designer + Codex + Claude | **0.13.0 livrée** : le Rival (#064-#066) ; Codex en limite d'usage jusqu'à 18 h |
| 16 h 05 | Codex | **0.12.0 livrée** : débordements d'interface, animation des ultimes (#062-#063) |
| 15 h 35 | art-director + Codex | **0.11.1 livrée** : vrai art du Grimoire, du Veilleur, d'Orélie et d'Orsolf (#061) |
| 14 h 30 | Claude + Codex | **0.11.0 livrée** : run long de 22 rounds en 3 actes, boss final Orsolf (#060) |
| 13 h 55 | game-designer | Conception du run long (docs/design/run-long.md) |
| 13 h 35 | Claude + Codex | **0.10.0 livrée** : décor selon le round (salon, bibliothèque, crypte), fondu et titre parchemin (#059) |
| 13 h 05 | art-director | Scènes bibliothèque et crypte |
| 03 h 00 | Claude + Codex | **0.9.0 livrée** : scène peinte du salon (#057), personnages vivants (#056), kit bois et or (#055) ; boucle de mise en page 1080p corrigée |
| 02 h 40 | art-director | Scène du salon en couches et brief |
| 01 h 40 | Claude + Codex | **0.8.1 livrée** : plateau en vue de côté (#054) ; kit d'interface (art-director) |
| 00 h 30 | Claude + Codex | **0.8.0 livrée** : équipements phase 1 (#052 gameplay, #053 UI), 14 icônes pixel |
| 23 h 30 | art-director | Brief des icônes d'équipements |
| 22 h 40 | Claude + Codex | **0.7.5 livrée** : musiques titre et boss, textes des 30 Éveils (#051) ; gel intermittent atténué, pas résolu (#050) |
| 22 h 00 | Codex | **0.7.4** : colonnes élargies en 720p (#049) ; 5 skills Unity ajoutés |
| 21 h 05 | Claude | **0.7.3 livrée** (police Pixelify Sans, Codex #048) |
| 20 h 35 | Claude | **0.7.2 livrée** (frise prévisionnelle, son par tour supprimé, musique 8-bit) |
| 20 h 30 | Codex | #044 frise prévisionnelle terminée |
| 20 h 00 | game-designer | Atelier équipements (docs/design/equipements.md) |
| 19 h 25 | Claude | **0.7.1 livrée à Woody** (UI corrigée, synergies TFT, attaques visibles, sons Kenney, musique ACE-Step) |
| 19 h 15 | ui-developer | #045 terminé : relique de fin, synergies, attaques et ultimes visibles |
| 18 h 45 | Claude | 4 musiques choisies (titre B, préparation B, combat A, boss B) |
| 18 h 40 | audio-designer | #046 terminé : sons Kenney branchés sur 34 effets et les jingles |
| 18 h 33 | Claude | 8 prises de musique générées avec ACE-Step |
| 18 h 25 | Claude | 6 packs Kenney (483 sons CC0) téléchargés, ACE-Step installé |
| 18 h 20 | ui-developer | Début de #045 (lisibilité) |
| 18 h 05 | Claude | **0.7.0 livrée à Woody** |
| 17 h 55 | ui-developer | #042 UI terminé (fusion visible, indicateurs) |
| 17 h 20 | gameplay-programmer | #042 gameplay terminé (Éveils, plateau 2×5, 207 tests) |
| 17 h 15 | technical-artist | Décor du Manoir intégré dans le jeu |
| 16 h 50 | Codex | Quota épuisé, bloqué jusqu'à 20 h 03 |
| 16 h 40 | game-designer + art-director | Atelier 0.7 et brief du plateau |
| 16 h 20 | Claude | **0.6.0 livrée** (son procédural, sprites ×2) |
