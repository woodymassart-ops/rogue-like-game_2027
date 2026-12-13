# Run longue : 22 rounds, 3 actes, boss final dans la crypte

Auteur : agent `game-designer`. Date : 2026-12-13. Statut : **proposition chiffrée**, à valider par Woody ; les chiffres sont des **cibles de départ** que le bot de test (§6) doit confirmer, le `balance-designer` les ajuste ensuite.
Ce document ne modifie ni le code, ni `TASKS.md`. Il est écrit pour être transcrit tel quel en données par Codex (§7).

Sources lues : `AGENTS.md`, `docs/GDD.md` (§3, §4.7, §6, §9), `docs/BALANCE.md` (§1 à §8), `docs/design/equipements.md`, `docs/briefs/art/scene-plateau.md` (§10), et le code `Scripts/Gameplay/Run/` (`RunEngine`, `RunCombat`, `RunItems`, `RunState`, `Items`) et `Scripts/Data/PrototypeManor.cs`, `Editor/PrototypeGenerator.cs`, `Tests/.../PrototypeAwakeningTests.cs`.

**Décision déjà prise par Woody** : environ 22 rounds en 3 actes calés sur les décors : Salon (1 à 7), Bibliothèque (8 à 14), Crypte (15 à 21), puis le **boss final au round 22, dans la crypte**.

---

## 0. En bref

| Sujet | Proposition | Pourquoi |
|---|---|---|
| Structure | 3 actes de 7 rounds + 1 round final. Dans chaque acte : 4 rounds normaux, une montée, un **élite** (rounds 6, 13, 20), un **mini-boss** (7, 14). Round 21 normal (« la veille »), round 22 boss final | Le rythme « tension, pic, respiration » du GDD §3.1 se répète 3 fois ; le joueur sait toujours où il en est |
| Ennemis | On réutilise d'abord : squelettes, pièces d'échecs, spectres, alchimistes, Ysold, Varimas, avec des **étoiles** (★★, ★★★). **3 nouveaux** seulement (Grimoire hanté, Veilleur des tombes, Dame Orélie) + le boss final (2 formes) | Zéro nouvelle donnée pour les rounds 1 à 7 ; les étoiles suffisent pour monter en puissance, comme pour le joueur |
| Boss final | **Orsolf Haukke, le Gisant** (premier duc de la maison), 2 phases : le Gisant (lent, blindé) puis l'Ombre (rapide, vise l'arrière). Phase 2 = une unité invoquée à la mort de la phase 1 | Compatible avec le moteur actuel sans nouveau type d'effet (§2) |
| Moteur | Un **plan de run** (tableau de 22 lignes) remplace les `if round == 6/7` codés en dur. Le plan à 7 rounds reste identique (démo, tests) | Voir §7 |
| Durée | Cible **40 minutes** (35 à 45) en solo | §5 |
| Chiffres clés | Voile 30 (max 30), avant-poste jusqu'au **rang 6** (7 unités), réserve et coûts d'unités **inchangés** (14 / 12 / 11), soin du Voile de +6 aux deux grandes haltes | §3 et §4 |

Les rounds 1 à 7 gardent **exactement** leurs ennemis, leurs revenus de base et leurs butins actuels (BALANCE §4 et §6) : tout ce qui est validé reste valide.

---

## 1. Structure par round

### 1.1 Lecture des tableaux

- **Rang avant / arrière** : 5 cases, colonnes `c1` à `c5` (indices 0 à 4), `.` = vide. Rounds 1 à 7 : colonnes historiques (la 4e est vide, `PrototypeManor.Wave` renvoie la 4e file en colonne 5). Rounds 8 et suivants : **colonnes 0 à 4 sans remappage**.
- Codes : **G** squelette guerrier, **A** squelette archer, **S** slime, **Sp** spectre (Restant), **Al** alchimiste de l'Église, **T** tour d'os, **P** pion d'ébène, **F** fou d'ébène, **Y** Ysold, **V** Varimas, **Gr** Grimoire hanté (nouveau), **Vt** Veilleur des tombes (nouveau), **Or** Dame Orélie (nouveau mini-boss), **Gis** Orsolf le Gisant (boss final). Suffixe **2** ou **3** = ★★ ou ★★★ (PV et attaque ×2 ou ×4, `RunEngine.AtStars`).
- **PV / DPT / IF** : somme des PV, somme des DPT (attaque × vitesse), indice de force `PV × DPT / 100` (BALANCE §1.7). **IF joueur** : plateau type d'un joueur qui joue raisonnablement (§3.8). **Ratio** = IF ennemi / IF joueur. Les mécaniques (Charme, Élixirs, Ultimes de boss) s'**ajoutent** au ratio : +0,15 à +0,30 pour un élite ou un mini-boss.
- Les poids du Voile (ennemis restés debout à la défaite) restent ceux du prototype : étoiles pour les ennemis normaux, **3** pour Ysold (5 à ★★), **0** pour les mini-boss et le boss (leur perte est dans la base, §3.5).

### 1.2 Les 22 rounds

| R | Acte (décor) | Type | Rang avant (c1 à c5) | Rang arrière (c1 à c5) | PV | DPT | IF ennemi | IF joueur | Ratio | Ce que le round enseigne |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1 Salon | Normal | G G G . . | . . . . . | 90 | 60 | 54 | 167 | 0,32 | Acheter, placer |
| 2 | 1 | Normal | G G G . . | . A A . . | 138 | 110 | 151 | 265 | 0,57 | Le rang arrière existe |
| 3 | 1 | Normal | S S S . S | . A . . . | 208 | ~105 | ~210 | 364 | 0,58 | Zones contre les slimes |
| 4 | 1 | Normal | Sp G Sp . G | . A A . . | 188 | 150 | 282 | 519 | 0,54 | Mana volé, Ultime |
| 5 | 1 | Normal | Sp G2 G2 . S | A Al . . A | 284 | 191 | 542 | 730 | 0,74 | Cibler le soutien |
| 6 | 1 | **Élite** : Ysold | Sp G2 G2 . Sp | . Y . . . | 340 | 175 | 595 | 892 | 0,67 | Menace annoncée (Charme) |
| 7 | 1 | **Mini-boss** : Varimas | P T P . P | . V F . . | 515 | 158 | 813 | 1 328 | 0,61 | Équipe solide malgré le Coup du roi |
| 8 | 2 Bibliothèque | Normal (respiration) | P G2 T G2 P | . Gr F Gr . | 356 | 218 | 776 | 1 500 | 0,52 | Le Grimoire vide le mana |
| 9 | 2 | Normal | G2 Sp P Sp G2 | A Gr Al Gr A | 369 | 275 | 1 015 | 1 700 | 0,60 | Deux Grimoires : garder du mana en réserve |
| 10 | 2 | Normal | G2 P2 T P2 G2 | . Gr Al Gr A | 450 | 268 | 1 206 | 1 950 | 0,62 | Premier mur de pions ★★ |
| 11 | 2 | Normal | Sp2 G2 T G2 Sp | Gr Al F Al A | 462 | 298 | 1 377 | 2 150 | 0,64 | Deux alchimistes : tuer le soutien |
| 12 | 2 | Normal (pic) | G2 P2 T2 P2 G2 | Gr Al F Gr A | 560 | 316 | 1 770 | 2 400 | 0,74 | Armure 3 de la Tour ★★ : les petits coups ne passent plus |
| 13 | 2 | **Élite** : Ysold ★★ | Sp2 G2 . G2 Sp2 | Gr Y2 . Gr . | 616 | 320 | 1 971 | 2 650 | 0,74 | Charme de 50 tics, seconde danse |
| 14 | 2 | **Mini-boss** : Dame Orélie | P2 T P2 T P | Gr Or F2 Gr . | 711 | 291 | 2 069 | 2 900 | 0,71 | Index interdit : ne pas empiler son mana |
| 15 | 3 Crypte | Normal (respiration) | G2 P2 Vt P2 G2 | Gr A2 Al2 A Gr | 548 | 339 | 1 858 | 3 200 | 0,58 | Le Veilleur : armure 3, puis 5 à mi-vie |
| 16 | 3 | Normal | G2 P2 Vt P2 G2 | Gr Al2 F2 Gr2 A | 588 | 374 | 2 199 | 3 500 | 0,63 | Fous ★★ : protéger le rang arrière |
| 17 | 3 | Normal | Sp2 G2 Vt G2 Sp2 | Gr2 Al2 F2 Gr2 A | 636 | 439 | 2 792 | 3 800 | 0,73 | Spectres ★★ : le mana fond |
| 18 | 3 | Normal | G2 Sp2 Vt2 Sp2 G2 | Gr Al2 F2 Gr2 A | 708 | 438 | 3 101 | 4 100 | 0,76 | Veilleur ★★ : il faut des dégâts bruts ou de l'armure percée |
| 19 | 3 | Normal | P2 G2 Vt2 G2 P2 | Gr2 Al2 F2 Gr2 A2 | 740 | 448 | 3 315 | 4 400 | 0,75 | Mur complet, soutien complet |
| 20 | 3 | **Élite** : Chœur des Restants | Sp2 G2 Vt2 Sp2 Sp2 | Al2 Al2 F2 Gr2 A2 | 784 | 488 | 3 826 | 4 700 | 0,81 | Trois spectres + deux alchimistes : Néant ou dégâts de zone |
| 21 | 3 | Normal (la veille) | G2 Sp2 Vt2 Sp2 G2 | Gr2 Al2 F2 Gr2 A2 | 760 | 488 | 3 709 | 5 000 | 0,74 | Dernier test avant le boss |
| 22 | 3 (crypte) | **Boss final** : Orsolf | . Vt Gis Vt . | Gr2 Al2 F2 . . | 896 + 330 (phase 2) | 221 + 72 | 1 980, puis 3 592 cumulé | 5 300 | 0,68 | Voir §2 |

Lecture de la courbe : le ratio monte de 0,52 à 0,76 dans un acte normal, puis les élites et mini-boss ajoutent leurs mécaniques. **Le premier round de chaque acte (8, 15) retombe volontairement à 0,52 et 0,58** : respiration après le mini-boss, et le joueur découvre un nouvel ennemi dans de bonnes conditions. Les ratios du round 20 (0,81) et du round 22 (0,68 + phase 2 + mécaniques ≈ 1,0) sont les deux pics de difficulté de la run.

Variantes à prévoir par les programmeurs : les rounds 8 à 21 ne contiennent jamais plus de **10 ennemis** (5 + 5), pour tenir dans le plateau et rester lisibles. **Duo** : le moteur double les vagues (une copie par joueur, colonnes décalées de 5) ; c'est le comportement actuel, à conserver pour les rounds normaux. Pour les mini-boss et le boss final, **ne pas dupliquer le boss** (voir question 4, §8).

### 1.3 Règles de reprise après une défaite contre un mini-boss ou le boss

Le prototype avance le round après une défaite et rejoue la vague finale (`Wave(round >= 7)`). Avec trois boss, ce n'est plus possible. **Règle proposée** (voir question 1) :
- Une défaite **normale ou d'élite** : le round avance, comme aujourd'hui (Voile perdu, revenu de base versé).
- Une défaite contre un **mini-boss (7, 14) ou le boss final (22)** : le round **ne change pas**. Le Voile perd la valeur lourde (§3.5), le boss revient **intact**, le joueur dispose du revenu de base du round (+ série de défaites) et peut reconstruire. On compte une **tentative** (`state.Attempt`) ; elle sert à **changer le tirage de la boutique** (clé de flux `…/try-N` seulement si `Attempt > 0`, donc aucune graine existante ne bouge).
- *Pourquoi* : une run de 40 minutes ne doit pas finir sur un seul combat (GDD Q8), et le round 7 reste le round 7.

### 1.4 Nouveaux ennemis (3, plus le boss)

Chiffres au format des fiches de BALANCE §6.1. Rang A = avant, R = arrière. Les noms sont **provisoires** (`narrative-designer`). Aucune référence à une autre licence.

| Ennemi | Rang | PV | Atq | Arm | V (délai) | Portée | Mana | DPT | Compétences (correspondance moteur) |
|---|---|---|---|---|---|---|---|---|---|
| **Grimoire hanté** | R | 28 | 5 | 0 | 5 (24) | Dist | 60 | 25 | Offensif *Page tranchante* (Dégâts 100 %, `EnemyRanged`). Ultime *Page noire* : `EnemyHighestMana`, Dégâts plats **6** + `ManaDrain` **30**. Pas de Défensif |
| **Veilleur des tombes** | A | 100 | 8 | 3 | 3 (40) | CàC | 60 | 24 | Offensif *Hallebarde de veille* (Dégâts 100 %, `EnemyMelee`). Défensif *Pierre tombale* : `SelfHealthAtOrBelow` 1/2, coût 20, `ArmorBuff` **+2** permanent sur lui. Pas d'Ultime |
| **Dame Orélie, archiviste** (mini-boss, rang R) | R | 260 | 9 | 1 | 5 (24) | Dist | 80, départ 20 | 45 | Voir §2.2 |

*Pourquoi ces trois-là* : le Grimoire apporte la **leçon d'acte 2** (le mana se fait voler, donc on ne l'empile pas sans plan : écho au Néant et aux Spectres, sans nouvelle règle) ; le Veilleur apporte la **leçon d'acte 3** (un mur lent à armure 3 puis 5, que seuls des dégâts bruts, des zones ou le combo Éperon/Lame percent) ; Orélie est le mini-boss de l'acte 2, comme Varimas l'était. Les trois n'utilisent que des effets déjà dans `EffectKind` (Dégâts, ManaDrain, ArmorBuff, Shield, Summon).

---

## 2. Les boss

### 2.1 Mini-boss du round 7 : Varimas (inchangé)

Fiche et mécaniques : BALANCE §6.4 (Coup du roi, Roque, Échec et mat). Seule différence : il n'est plus « le gardien du dernier round » mais le **mini-boss de l'acte 1**. Son butin signature (*Pion du duc*) reste proposé. Défaite : le round 7 est rejoué (§1.3).

### 2.2 Mini-boss du round 14 : Dame Orélie, archiviste du manoir

Une gardienne des registres des Haukke, ancienne bibliothécaire retenue par un regret (un « Restant »). Elle range les livres, et le mana de ceux qui en ont trop.

| Compétence | Déclencheur | Effet |
|---|---|---|
| Offensif *Plume acérée* | À chaque tour | Dégâts 100 % (9), `EnemyRanged` |
| Défensif *Les rayonnages s'ouvrent* | `SelfHealthAtOrBelow` 1/2, coût 20 | Bouclier **25** sur elle + invoque **2 Grimoires hantés** ★ (`SummonPlacement.LeftmostFrontRow`, ne comptent pas pour la victoire) |
| Ultime *Index interdit* | `ManaFull` (80 ; +10 par action, +2 par coup reçu) | `EnemyHighestMana` : Dégâts plats **14** + `ManaDrain` à fond. Vide la jauge de l'unité qui allait lancer son Ultime |

Rythme : première Ultime vers le **tic 144** (frise), puis toutes les ~7 actions. *Pourquoi* : c'est la version « boss » de la leçon du round 8 (le Grimoire) ; elle punit celui qui a un seul gros lanceur d'Ultime et récompense celui qui en a plusieurs (l'Ultime la plus avancée est prise, les autres passent). Le Néant (vol de mana) la retarde, comme pour Ysold. Durée visée : **200 à 280 tics**.

### 2.3 Boss final (round 22) : Orsolf Haukke, le Gisant

**Intention.** Le premier duc de la maison, enterré dans la crypte et relevé par l'Église du Silence comme **légende-gardienne** : c'est le fondateur dont Varimas n'était que le descendant joueur d'échecs. Le combat se joue en **deux temps** : d'abord un mur lent et blindé qui rythme le plateau à coups de dalles et de processions, puis, quand la pierre se brise, une **ombre rapide qui cherche le rang arrière**. Le joueur doit s'organiser pour **tenir** (phase 1) puis **protéger l'arrière** (phase 2). Pas de coup du roi : le thème de Varimas (échecs, déplacements) n'est pas repris ; ici, c'est la pierre, le silence et le temps.

Nom provisoire. Le **Bibliothécaire** (GDD §2, « au bout du Labyrinthe ») reste le meneur narratif ; la place de ce personnage par rapport à Orsolf est une question pour le `narrative-designer` (§8, question 5).

**Phase 1 : Orsolf Haukke, le Gisant** (64×64, rang avant, colonne 3, `id: orsolf`)

| PV | Atq | Arm | V (délai) | Portée | Mana | Départ | Mana par coup reçu |
|---|---|---|---|---|---|---|---|
| **520** | 11 | 3 | **3 (40)** | CàC | 90 | 0 | +2 (comme les boss) |

| Compétence | Déclencheur | Effet |
|---|---|---|
| Offensif *Lame du premier duc* | À chaque tour | Dégâts 100 %, `EnemyMelee` |
| **Périodique** *Dalle du silence* | `EveryNthAction`, N = **4** (à la place de l'Offensif ; il l'annonce sur la frise) | `EnemyFrontRow` : Dégâts plats **8** + `Stun` **20** tics |
| Défensif *Le Gisant s'éveille* | `SelfHealthAtOrBelow` 1/2, coût 30 | Bouclier **60** + `AttackBuff` **+4** permanent sur lui (`EffectScope.Self`) |
| Ultime *Procession des Restants* | `ManaFull` (90) | Invoque **2 squelettes guerriers ★★** (`NearCaster`, ne comptent pas pour la victoire) |
| **À sa mort** (`OnDeath`) | Quand ses PV tombent à 0 | Invoque **1 Orsolf, l'Ombre libérée** (`NearCaster`, **compte pour la victoire**) |

**Phase 2 : Orsolf, l'Ombre libérée** (`id: orsolf-ombre`, invoquée sur la case du Gisant)

| PV | Atq | Arm | V (délai) | Portée | Mana | Départ | Mana par coup reçu |
|---|---|---|---|---|---|---|---|
| **330** | 12 | 0 | **6 (20)** | CàC, mais vise l'arrière | 60 | 30 | +2 |

| Compétence | Déclencheur | Effet |
|---|---|---|
| Offensif *Griffe d'ombre* | À chaque tour | Dégâts 100 %, `EnemyBackRowFirst` (assassin) |
| Ultime *Dernier Silence* | `ManaFull` (60 ; départ 30, +10 par action) | `EnemyAll` : Dégâts plats **10** + `ManaDrain` **40** |
| Défensif, Périodique | aucun | |

**Escorte** : 2 Veilleurs des tombes ★ (colonnes 2 et 4), puis au rang arrière un Grimoire ★★ (c1), un Alchimiste ★★ (c2), un Fou ★★ (c3). L'Alchimiste ★★ **soigne et renforce le boss** : le « tuez le soutien » du round 5 revient en grand. Poids de Voile : 0 pour Orsolf (compris dans la base), étoiles pour l'escorte.

**Pourquoi ça marche avec le moteur actuel.**
- Aucune règle nouvelle : tout vient de `SkillTrigger` (`EveryNthAction`, `SelfHealthAtOrBelow`, `ManaFull`, `OnDeath`) et d'`EffectKind` (Dégâts, Stun, Shield, AttackBuff, Summon, ManaDrain).
- Le « changement de phase » est une **invocation à la mort** : la phase 2 est une vraie unité, avec sa propre ligne sur la frise, ses propres PV et son propre mana. Le joueur voit le Gisant tomber puis l'Ombre arriver. `ApplyCombatResult` ignore les invocations pour le poids du Voile : il n'y a rien à changer.
- **Point à vérifier par le `gameplay-programmer` (test obligatoire)** : une `OnDeath` qui invoque une unité avec `CountsForVictory = true` doit maintenir le combat ouvert jusqu'à la mort de l'Ombre. **Solution de repli** si le moteur refuse : une seule unité Orsolf (PV 850, sans OnDeath) avec le Défensif « s'éveille » à mi-vie (bouclier 60, `AttackBuff` +6, `ArmorBuff` −3 permanent pour représenter la pierre qui se brise) ; la phase 2 devient alors un état et non une unité, et la frise ne change pas.

**Rythme attendu** (plateau type du round 22, §3.8) :
| Moment | Tic |
|---|---|
| Première *Dalle du silence* (4e action du Gisant) | 160 (puis 320) |
| *Procession des Restants* | ~200 (mana +20 par action, une action tous les 40 tics) |
| Mort du Gisant | 200 à 260 |
| Première Ultime de l'Ombre | ~60 tics après son arrivée |
| Fin du combat visée | **320 à 400** (avant la limite absolue de 500) |

**Silence (limite de durée).** Le Silence tombe au tic 300 (BALANCE §7) : des vagues de 2, 4, 6… dégâts à tous. Le boss final vise 320 à 400 tics, soit 1 à 5 vagues, un coût acceptable. **Levier si le bot montre plus de 15 % de « défaite atténuée » au round 22** : passer ce round à `silenceStartTime` 360 et `timeLimit` 560 (paramètre de `BuildCombatSetup`, jamais pour les autres rounds).

**Butin du round 22** : aucun (la run se termine) ; l'écran de victoire affiche le bilan et les Archives gagnées.

---

## 3. Courbes

Tout ce qui suit est du **tableau de données**. Les valeurs de départ des rounds 1 à 7 sont celles du prototype (`RunEngine.Income`, `RunCombat.VeilLoss`, BALANCE §4 et §5) ; seules les lignes de 8 à 22 sont nouvelles.

### 3.1 Lueurs : revenu de base par round

| Round | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 | 17 | 18 | 19 | 20 | 21 | 22 (et tentatives) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Base | 6 | 4 | 4 | 5 | 5 | 5 | 6 | 6 | 6 | 6 | 7 | 7 | 7 | 7 | 7 | 8 | 8 | 8 | 8 | 9 | 9 | 9 |

Total de base : acte 1 = 35, acte 2 = 46, acte 3 = 57. *Pourquoi* : le revenu monte d'environ 1 lueur tous les 4 rounds, plus lentement que le coût des unités utiles, pour que l'argent reste une contrainte jusqu'au bout (le joueur a toujours quelque chose à acheter).

**Sources ajoutées au revenu de base (inchangées, `Income`)** :

| Source | Valeur | Remarque |
|---|---|---|
| Bonus de victoire | +1 | |
| Lueurs des vaincus | +1 par 2 ennemis tombés, **max 3** ; élite et mini-boss vaincus : **+3** fixes | Les invocations et les petits slimes ne comptent pas |
| Série | 2 ou 3 de suite : +1 ; 4 et plus : +2 | Victoires ou défaites |
| **Intérêts** | +1 par tranche de 10 lueurs en début de préparation, **plafond +3** | **Inchangé** : un plafond plus haut récompenserait l'épargne au détriment du plateau ; avec 22 rounds, le joueur atteint déjà 30 lueurs souvent |
| **Prime de grande halte** (nouveau) | **+5** lueurs au round 8, **+8** au round 15, à **chaque** joueur | §4 |
| Vente | inchangée (★ : coût − 1, min 1 ; ★★ : 2 × coût ; ★★★ : 6 × coût) | |

**Lueurs cumulées attendues** (joueur qui gagne presque tout, intérêts moyens +2) : acte 1 ≈ 62 (BALANCE §4.1), acte 2 ≈ 89, acte 3 ≈ 107 ; total ≈ **258**.
**Dépenses attendues** : rangs 2 à 6 ≈ 33 à 42 ; unités (copies achetées, y compris celles perdues dans des fusions) ≈ 90 ; relances ≈ 100 ; total ≈ 225 à 235. Marge de 10 % : le joueur ne roule jamais sur l'or.

### 3.2 Coût des niveaux d'avant-poste, taille de l'équipe, rareté de la boutique

| Rang | Unités sur le plateau (héros et invocations non compris) | Coût de montée vers ce rang | Plancher du coût | Coût 1 | Coût 2 | Coût 3 |
|---|---|---|---|---|---|---|
| 1 (départ) | 2 | — | — | 75 % | 25 % | 0 % |
| 2 | 3 | 5 | 1 | 60 % | 35 % | 5 % |
| 3 | 4 | 7 | 1 | 45 % | 40 % | 15 % |
| 4 | 5 | 8 | 1 | 30 % | 45 % | 25 % |
| 5 | 6 | 10 | 1 | 20 % | 45 % | 35 % |
| **6 (nouveau)** | **7** | **12** | **6** | **15 %** | **40 %** | **45 %** |

- **Rang max 6** (7 unités + Auron + Objet animé = 9 cases sur 10 ; une case libre pour une invocation). Les rangs 1 à 5 restent **identiques** (tests et démo).
- Le coût de la prochaine montée **baisse de 1 par préparation sans montée** (règle existante), jusqu'au **plancher** de la colonne. Plancher 6 pour le rang 6 : sinon, attendre 6 rounds diviserait le prix par deux.
- **Rang attendu d'un joueur raisonnable** : 2 au round 2, 3 au round 4, 4 au round 6, 5 au round 8, **6 entre les rounds 12 et 14**. *Pourquoi* : le rang 6 est le grand investissement de l'acte 2, il ouvre l'acte 3 avec 7 unités et 45 % de coût 3.
- **Coûts d'unités** : on garde les coûts 1 à 3 et la réserve **14 / 12 / 11** (test `ThreeStarsAreReachableAtEveryCost`). Il n'y a que 3 unités de coût 3 (33 exemplaires) : à 45 %, la rareté épuisée retombe sur le coût inférieur (règle existante de `Draw`). Piste hors périmètre : coût 4 et 5 (GDD §5.3), qui demandent de nouvelles unités.
- **Banc** : 6 (inchangé). **Malle** : 6 (inchangée). La run offre 10 objets pour 16 emplacements (8 porteurs × 2) : il en manque toujours quelques-uns, c'est voulu (équipements.md §2.2).

### 3.3 Taille de l'équipe attendue (plateau type, pour les simulations)

| Moment | Rang | Unités | Étoiles | Objets |
|---|---|---|---|---|
| Round 7 | 5 | 5 + Auron + Objet animé | 1 à 2 ★★ | 2 |
| Round 14 | 5 ou 6 | 6 + Auron + Objet animé | 3 ★★ dont 1 ★★★ de coût 1 | 6 |
| Round 21 | 6 | 7 + Auron + Objet animé | 2 ★★★, 3 à 4 ★★ | 9 |

### 3.4 Voile (vie commune)

| Paramètre | Valeur |
|---|---|
| Voile de départ et maximum | **30** (solo et duo) |
| Soin automatique | **+6** après la victoire du round 7, **+6** après celle du round 14 (jamais au-dessus de 30) |
| Défaite atténuée (limite absolue du Silence) | moitié de la perte, minimum 1 (inchangé) |

*Pourquoi 30* : 7 rounds à 20 de Voile donnaient une marge de ~2 défaites normales ; 22 rounds demandent une marge proportionnelle (BALANCE §5, GDD §4.7 « 20 à 30 »). Le soin de grande halte fait de chaque acte une nouvelle chance, sans effacer les erreurs.

### 3.5 Dégâts de défaite

`Perte = min(plafond, base + poids des ennemis debout)`, poids plafonné à 10 (inchangé).

| Type de round | Acte 1 (base / plafond) | Acte 2 | Acte 3 |
|---|---|---|---|
| Normal | 2 / 8 (rounds 1 à 5) | 3 / 10 | 4 / 12 |
| Élite | 4 / 10 (round 6) | 5 / 12 (round 13) | 6 / 14 (round 20) |
| Mini-boss | 6 / 10 (round 7) | 7 / 12 (round 14) | — |
| Boss final | — | — | **10 / 15** (round 22) |

Pour les rounds 1 à 7, ce sont **exactement** les valeurs actuelles de `VeilLoss`. *Pourquoi* : « plus on avance, plus ça coûte » (GDD §4.7) ; le boss final coûte jusqu'à la moitié du Voile, donc **deux échecs consécutifs terminent la run** : la tension finale est réelle.

### 3.6 Butin : coffres et équipements par acte

Le butin « annoncé » (équipements.md §2.2) reste la règle : le round marqué est connu dès le début de la préparation.

| Acte | Rounds avec butin | Nature | Total |
|---|---|---|---|
| 1 | Un round tiré dans la **fenêtre 2 à 4** ; **6** (élite) ; **7** (mini-boss) | 1 objet commun (1 sur 3) ; 1 relique (1 sur 3) ; 1 relique (1 sur 3) dont le **Pion du duc** | 3 objets |
| 2 | Un round tiré dans la fenêtre **9 à 10**, un dans **11 à 12** ; **13** (élite) ; **14** (mini-boss) | 2 objets communs ; 3 objets communs au choix **et +3 lueurs** ; 1 relique dont la **Plume de l'Archiviste** | 4 objets |
| 3 | Un round tiré dans **16 à 17**, un dans **18 à 19** ; **20** (élite) | 2 objets communs ; 1 relique dont le **Linceul des Haukke** | 3 objets |
| Final | 22 | aucun | 0 |

**Total : 10 objets** pour 16 emplacements. Les tirages de fenêtre viennent du flux `manor/loot` avec la clé `block-{première ronde de la fenêtre}` ; la fenêtre 2 à 4 donne **exactement** le tirage actuel.

**Reliques (6 au total, les 4 actuelles + 2 nouvelles).** Pool borné à 6 pour que la Malle (6 places) ne soit jamais pleine de reliques seules (le bot de `Hunt` ôte « le premier objet commun » ; voir §6).

| Relique | Emplacement | Effet proposé (champs `ItemEffects` existants) | Obtenue |
|---|---|---|---|
| *Razolnilas*, *Sceau de contrôle*, *Orbe abyssale* | existants | inchangés | Élite 6, puis rounds suivants selon le pool |
| *Pion du duc* | Arme | existant | Signature du mini-boss du round 7 |
| **Plume de l'Archiviste** (nouveau) | Arme | `Attack` 3, `OffensiveMana` 5, `Recovery` 2 | Signature du mini-boss du round 14 |
| **Linceul des Haukke** (nouveau) | Parure | `Health` 35, `Armor` 2, `HalfStun` | Signature de l'élite du round 20 |

Règle de l'offre : une relique « signature » est **toujours** proposée au round de son ennemi, avec 2 autres reliques non obtenues ; s'il en manque, on complète avec des objets communs (comportement actuel de `PreviewLoot`). En duo, les offres sont séparées (équipements.md §2.2), donc les rounds 14 et 20 mélangent reliques et objets communs. Valeurs numériques des deux reliques : à fixer par le `balance-designer` (ce sont des points de départ).

### 3.7 Calendrier des « fenêtres » de butin et des rangs (synthèse)

| Round | 2-4 | 6 | 7 | 8 | 9-10 | 11-12 | 13 | 14 | 15 | 16-17 | 18-19 | 20 | 21 | 22 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Butin | 1 commun | relique | relique (Pion) | halte | 1 commun | 1 commun | 3 communs | relique (Plume) | halte | 1 commun | 1 commun | relique (Linceul) | — | — |

### 3.8 Courbe de puissance : IF du joueur type contre IF ennemi

Plateau type = un joueur qui joue raisonnablement (§6.1), **hors Ultimes, boucliers et synergies** (BALANCE §8.1).

| Round | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| IF joueur | 167 | 265 | 364 | 519 | 730 | 892 | 1 328 | 1 500 | 1 700 | 1 950 | 2 150 |

| Round | 12 | 13 | 14 | 15 | 16 | 17 | 18 | 19 | 20 | 21 | 22 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| IF joueur | 2 400 | 2 650 | 2 900 | 3 200 | 3 500 | 3 800 | 4 100 | 4 400 | 4 700 | 5 000 | 5 300 |

Le joueur type croît d'environ 330 par round en moyenne grâce aux étoiles (×2 et ×4), au rang 6 et aux objets (+30 à +50 % de puissance réelle non comptés). Les IF ennemis du §1.2 en découlent (ratio visé au tableau). **Si le bot ne tient pas son taux de victoire (§6.3), le premier levier est ce tableau**, ligne par ligne : ajouter ou retirer une étoile ou une unité à un round fait bouger l'IF de 10 à 20 %.

---

## 4. Ce qui change en douceur entre les actes

### 4.1 La grande halte (après les rounds 7 et 14)

Tout ce qui suit est **automatique**, sans nouvelle commande (le choix de relique réutilise `ChooseLoot` et l'écran de butin existant).

| Récompense | Valeur | Pourquoi |
|---|---|---|
| **Relique au choix** | 1 sur 3, dont la signature du mini-boss (§3.6) | Le butin d'un mini-boss pèse (équipements.md §2.2) |
| **Soin du Voile** | **+6**, plafonné à 30 | Respiration : l'acte suivant commence avec de la marge |
| **Prime de lueurs** | **+5** (après le round 7), **+8** (après le round 14), à chaque joueur | Un acte neuf se prépare avec de quoi acheter ; le montant monte avec le prix de l'avant-poste |
| **Décor et musique** | Salon → Bibliothèque (8), Bibliothèque → Crypte (15) | `ManorScenes.SceneFor` fait déjà le calage ; la musique de boss (`PrototypeAudio.CombatTheme`) joue aux rounds 7, 14 et 22 |
| **Scène d'histoire courte** | 3 à 4 phrases, une par grande halte | `narrative-designer` ; point de sauvegarde naturel (GDD §3.1) |

**Pas d'effacement du plateau** : l'équipe, les objets et le rang traversent les actes. La difficulté est lissée uniquement par le **ratio** (le round 8 vaut 0,52, le 15 vaut 0,58) et par la nouvelle ressource, jamais par une remise à zéro.

### 4.2 Un acte, un ennemi nouveau

- Round 8 : le **Grimoire hanté** (acte 2). Round 15 : le **Veilleur des tombes** (acte 3). Le premier round qui le contient est un round « facile » (ratio 0,52 et 0,58).
- Les ennemis déjà connus reviennent avec des **étoiles** supérieures : le joueur reconnaît son adversaire et lit tout de suite qu'il est plus fort. L'aperçu ennemi (étoiles et rangs visibles) suffit, aucune explication à écrire.
- Peikko (conseils d'onboarding) gagne **une phrase par nouvel ennemi** (3 au total) ; texte : `narrative-designer`.

### 4.3 Règles locales d'acte (hors périmètre de cette tranche)

Le GDD prévoit une règle locale par monde (« le duc aime les coups audacieux »). On garde celle du Manoir aux rounds 2 à 6. Pistes pour plus tard, sans engagement : Bibliothèque, « les pages se tournent » (une colonne ennemie change de place avant chaque combat) ; Crypte, « le Silence monte plus tôt » (`silenceStartTime` 260 aux rounds 15 à 21). Le moteur sait déjà faire la seconde.

---

## 5. Durée visée d'un run

**Cible : 40 minutes en solo** (fourchette 35 à 45), contre 45 à 60 dans le GDD. C'est un écart assumé, demandé par Woody (« environ 22 rounds »).

| Phase | Durée moyenne | Remarque |
|---|---|---|
| Préparation (boutique, placement, objets) | 60 s aux rounds 1 à 7, 75 s aux rounds 8 à 14, 85 s aux rounds 15 à 21, 100 s au round 22 | Le joueur a plus de décisions en avançant (plus d'unités, d'objets, de fusions) |
| Combat à ×1 | 20 à 40 s (150 à 250 tics, BALANCE §9) ; mini-boss : 40 à 60 s ; boss final : 70 à 90 s | |
| Résultat et récompenses | 8 s ; grande halte : 45 s | |

| Acte | Rounds | Durée |
|---|---|---|
| 1 (Salon) | 7 | ~11 min (dont halte) |
| 2 (Bibliothèque) | 7 | ~13 min |
| 3 (Crypte) | 7 | ~14 min |
| Boss final | 1 | ~3 min |
| **Total** | **22** | **~41 min** |

- À ×2 (accélération), un joueur expérimenté tombe vers **33 min**. Une run avec tentatives sur les boss ajoute **3 à 8 min**.
- **Coop** : +10 à 15 % (double décision, signaux). Le minuteur souple optionnel du GDD §7.4 protège la durée.
- La **sauvegarde** au début de chaque préparation reste obligatoire (GDD §8) ; une run de 40 minutes se joue très bien en 2 ou 3 sessions mobiles.
- **Mesure** : le bot de test (§6) doit publier le **nombre de tics de combat** par round (somme sur la run) ; avec 22 rounds, la somme des fins de combat doit rester autour de **4 500 à 5 500 tics** pour tenir les 40 minutes.

---

## 6. Checklist pour le bot de test

### 6.1 Définition des bots

| Bot | Stratégie | Résultat exigé sur 200 graines (solo) |
|---|---|---|
| **Raisonnable** | Achète d'abord les copies qui complètent une fusion, puis l'unité de coût le plus élevé abordable ; vise les synergies Terre et Néant ; monte le rang selon le tableau du §3.2 (priorité sur la relance dès qu'il peut payer) ; garde au moins 10 lueurs jusqu'au round 8, 20 jusqu'au round 14 pour les intérêts ; place le rang avant en tanks et le rang arrière en distance ; remplit toujours toutes les cases autorisées ; choisit le premier Éveil ; équipe la Parure sur le tank, l'Arme sur la plus forte attaque ; prend la relique de la liste « *Orbe*, *Plume*, *Linceul*, *Razolnilas*, *Sceau* » | **Victoire du run : 40 à 70 %**. Mort moyenne de la run perdue : rounds 13 à 22 |
| **Paresseux** (n'améliore jamais l'avant-poste, achète le moins cher, ne relance pas) | | **5 à 20 %** de victoires du run ; il passe le round 7 dans au plus 60 % des cas |
| **Idiot** : n'achète rien ou achète au hasard, n'équipe rien, place au hasard (distance au rang avant), ne monte jamais le rang | | **0 % de victoire sur 200 graines**, mort avant le round 10 dans plus de 95 % des cas |

### 6.2 Taux de victoire par round (bot raisonnable, 1re tentative)

| Round | 1 à 3 | 4 | 5 | 6 | 7 | 8 à 12 | 13 | 14 | 15 à 19 | 20 | 21 | 22 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Victoire | ≥ 97 % | 92 à 97 % | 85 à 93 % | 80 à 90 % | 70 à 85 % | 90 à 96 % | 78 à 88 % | 65 à 80 % | 87 à 94 % | 70 à 82 % | 80 à 90 % | 55 à 70 % |

**Budget de Voile** : un run gagné perd en moyenne **16 à 24 points** de Voile sur 42 disponibles (30 + 2 × 6). Un run gagné avec moins de 8 points perdus est trop facile ; avec plus de 32, trop serré.

### 6.3 Réglages dans l'ordre (si le taux sort de la fourchette)

1. Les **étoiles et unités** de la ligne du round concerné (§1.2) : ±1 étoile sur un squelette = ±10 à 20 % d'IF.
2. Le **revenu de base** des rounds 8 à 21 (§3.1) : ±1 par round vaut ~±15 lueurs sur la run.
3. Le **soin du Voile** (§3.4) et la prime de halte (§3.1) : ±2.
4. Les **PV des mini-boss et du boss** (±10 %).
5. En dernier : le **plafond de perte** (§3.5).
Un seul levier à la fois, 200 graines à chaque fois.

### 6.4 Tests existants qui doivent rester verts

| Test ou contrainte | Condition à respecter |
|---|---|
| `ThreeStarsAreReachableAtEveryCost` (`PrototypeAwakeningTests`) | `PrototypeManor.ReserveCopies` reste `{ 0, 14, 12, 11 }` ; `CreateEngine(finalRound: 22)` doit fonctionner ; au moins 12 graines sur 20 pour Thierry (rang 2), Brok (rang 3), Ignaf (rang 5). Le bot de ce test ne regarde que la boutique, les rangs ≤ 5, `ChooseAwakening`, `ChooseLoot`, `DiscardItem`, `MoveItem` : **la montée en rang 6, la prime de halte et le soin du Voile n'y changent rien** (plus de lueurs ne peut qu'aider) |
| Même test, la Malle | Il ôte « le premier objet `Common` » quand la Malle est pleine : avec 6 reliques au total, il reste toujours au moins un commun (pool de reliques ≤ 6, §3.6). Si on ajoute une relique, adapter le test |
| Même test, les rounds 8 à 22 | Après chaque victoire contre le « mob » du bot, `ApplyCombatResult` doit réussir à tous les rounds, **y compris le soin du Voile et la prime de lueurs à 7 et 14** |
| Tests à 7 rounds (`EquipmentTests`, `PrototypePresentationTests`, `BalanceToolTests`) | Le plan à 7 rounds (`finalRound: 7`, valeur par défaut) reste **identique** : `Wave(1..7)`, `Income`, `VeilLoss`, `PreviewLoot`, Voile de départ 20, rang max 5. `BalanceTeam.Manor(1..7)` et leurs empreintes de combat ne bougent pas |
| `ManorSceneTests`, `PrototypeAudioTests` | `SceneFor(round, 22)` : 1 à 7 salon, 8 à 14 bibliothèque, 15 à 22 crypte ; thème de boss au round 22 |
| Sauvegardes | `RunEngine.CurrentVersion` passe à **4** ; migration de la version 3 (`Attempt = 0`, `Veil` inchangé). Les empreintes de catalogue changent (nouvelles reliques dans `ManorItems.All`) : **ajouter** les 2 reliques **à la fin** du tableau (`Ordre stable des trois premières entrées`) |
| Déterminisme | Même graine et mêmes commandes : même empreinte de combat et même état final, y compris avec tentatives (clé de flux `try-N`) |

### 6.5 Nouveaux tests proposés (Codex, `docs/roles/codex-test-engineer.md`)

| Test | Vérifie |
|---|---|
| `LongRunPlan_HasTwentyTwoRounds` | 22 lignes, types attendus (élite 6/13/20, mini-boss 7/14, boss 22), `FinalRound = 22`, aucune vague à plus de 10 ennemis, toutes les unités de vague existent dans la base |
| `LongRunPlan_SevenRoundPlanUnchanged` | Les empreintes de combat des 7 premiers rounds du plan long sont celles du plan à 7 rounds |
| `BossDefeat_DoesNotAdvanceRound` | Défaite aux rounds 7, 14, 22 : `Round` identique, `Attempt` +1, Voile − perte lourde, boutique différente |
| `OrsolfSecondPhase_OnDeathSummons` | À la mort du Gisant, l'Ombre apparaît ; la victoire n'est déclarée qu'après sa mort ; le poids de Voile reste 0 |
| `ActEnd_HealsVeilAndPaysBonus` | +6 (plafonné à 30), +5 puis +8 lueurs, une seule fois par halte |
| `Income_PerRoundTable` | Les 22 valeurs de base du §3.1, plus intérêts, série, butin |
| `Rank6_EnablesSevenUnitsAndOdds` | Capacité 7, coût 12, plancher 6, probabilités 15 / 40 / 45 |
| `LootCalendar_TenItemsPerRun` | 10 objets, reliques uniques, aucun coffre qui déborde, signatures aux bons rounds |
| `FullRun_Reproducible` | Run complète à graine fixe (bot raisonnable) : même résultat deux fois, enregistrement et reprise au round 15 sans écart |
| **Outil, pas test** : `RunSimulation` | Joue N graines avec les 3 bots, écrit le rapport du §6.6. À lancer à la demande (attribut `Explicit` ou menu Éditeur) |

### 6.6 Rapport que doit produire la simulation

Pour chaque bot : taux de victoire du run ; mort par round (histogramme) ; taux de victoire par round (1re tentative) ; Voile moyen perdu par acte ; lueurs gagnées et dépensées par acte ; rang et nombre d'unités ★★ et ★★★ au début des rounds 7, 14, 21 ; tics de combat par round (min, médiane, max) ; part de « défaites atténuées » (Silence) par round ; nombre moyen de tentatives sur les rounds 7, 14, 22. **Seuils d'alerte** : un round à moins de 50 % de victoire (hors 22) ; un combat de plus de 450 tics ; plus de 15 % de défaite atténuée au round 22.

---

## 7. Pour Codex : plan de données et découpage

### 7.1 Le plan de run (une ligne par round)

Un tableau unique `RunPlan` (classe C# de données, ou `ScriptableObject`), lu par `RunEngine`, `RunCombat`, `RunItems` et `PrototypeManor`. Il remplace les `round == 6`, `round == 7`, `round >= 7`, `FinalRound` éparpillés (`RunEngine.Income`, `RunCombat.VeilLoss` et `eliteReward`, `RunItems.PreviewLoot`, `PrototypeManor.Wave`). Deux plans : `Prototype7` (valeurs actuelles, par défaut) et `Long22` (ce document).

| Champ | Type | Contenu |
|---|---|---|
| `Round` | int | 1 à 22 |
| `Act` | int | 1 à 3 |
| `Kind` | enum | `Normal`, `Elite`, `MiniBoss`, `FinalBoss` |
| `BaseIncome` | int | §3.1 |
| `VeilBase`, `VeilCap` | int | §3.5 |
| `LootKind` | enum | `None`, `Window` (id de fenêtre), `Commons3PlusLueurs`, `RelicSignature` (id de la relique) |
| `Wave` | liste de (rang, colonne, id, étoiles) | §1.2 |
| `Retry` | bool | `true` aux rounds 7, 14, 22 (le round ne change pas, §1.3) |
| `GrandHalte` | enum | `None`, `Act1To2`, `Act2To3` (soin +6, prime +5 ou +8) |

Paramètres globaux du plan : `VeilStart` et `VeilMax` (20 / 20 pour `Prototype7`, 30 / 30 pour `Long22`), `MaxRank` (5 / 6), table des rangs (coût, plancher, probabilités du §3.2), plafond d'intérêts (3).

### 7.2 Découpage proposé (les identifiants définitifs reviennent au `producer`)

| Code | Domaine | Tâche | Qui | Taille |
|---|---|---|---|---|
| RL-1 | Gameplay | `RunPlan` + lecture dans `Income`, `VeilLoss`, `PreviewLoot`, `Prepare` ; `Attempt` (clé de flux, version 4, migration) ; défaite de mini-boss sans avancer le round ; grande halte (soin, prime) ; rang max et table de coûts / probabilités paramétrés ; `Draw` du rang 6 | gameplay-programmer (puis Codex pour les tests) | L |
| RL-2 | Données | Unités : Grimoire hanté, Veilleur des tombes, Dame Orélie, Orsolf (2 formes) dans `PrototypeGenerator` ; 2 reliques (`ManorItems`, `ItemData`) ; vagues 8 à 22 dans `PrototypeManor.Wave` (colonnes sans remappage au-delà de 7, bosses non dupliqués en duo) | Codex (outils et données) | M |
| RL-3 | Tests | Tests du §6.5 ; extension de `BalanceTeam` avec des presets des rounds 8 à 22 pour `PresetMatchesPrototype` (nouvelles empreintes, anciennes inchangées) | Codex (test-engineer) | M |
| RL-4 | Outil | `RunSimulation` (3 bots, rapport §6.6) | Codex | M |
| RL-5 | Équilibrage | Premier passage sur les chiffres avec le rapport de RL-4 ; mise à jour de `docs/BALANCE.md` (§4, §5, §6, §8) | balance-designer | M |
| RL-6 | UI | « Rang max » lu depuis le moteur (aujourd'hui `Rank >= 5` en dur dans `Preparation.cs`, `PrototypeGameController.cs`, `PrototypeRoles.cs`) ; libellé « Butin » lu du plan (`State.Round == 6` en dur) ; écran de grande halte ; indicateur « Round n / 22 » et « tentative » | ui-developer | M |
| RL-7 | Art / Audio | Sprites 64×64 (Orsolf, Orélie), 32×32 (Grimoire, Veilleur), icônes des 2 reliques ; thème de boss aux rounds 7, 14, 22 ; scène de crypte au round 22 | art-director, technical-artist, audio-designer | M |
| RL-8 | Narration | Noms définitifs, scènes de grande halte, phrases de Peikko, place du Bibliothécaire | narrative-designer | S |
| RL-9 | Doc | Mettre à jour `docs/GDD.md` §3 (22 rounds, durée 35 à 45 min, boss final) une fois la décision de Woody notée | game-designer | S |

Ordre conseillé : RL-1 puis RL-2 (le plan donne tout ce qu'il faut), RL-3 et RL-4 en parallèle, RL-5 avec les premiers rapports, RL-6 à RL-8 ensuite.

---

## 8. Décisions à trancher par Woody

| # | Question | Options | Recommandation |
|---|---|---|---|
| 1 | **Défaite contre un mini-boss ou le boss final** | A. Le round ne change pas, perte lourde, nouvelle tentative (recommandé) / B. Le round avance, le boss revient plus tard (comportement actuel du prototype, impossible avec 3 boss) / C. Fin de run immédiate | **A** : une run de 40 minutes ne finit pas sur un seul combat (GDD Q8) ; le Voile fait le prix |
| 2 | **Taille max de l'équipe** | A. Rang 6, 7 unités, coût de montée 12 (recommandé) / B. Rester à 6 unités (rang 5) : l'argent d'après le round 8 n'a presque plus d'usage / C. Rang 7 et 8 unités : plateau plein, plus d'invocation | **A** : un seul rang de plus ; plus loin, il faudrait des unités de coût 4 et 5 |
| 3 | **Soin du Voile aux grandes haltes** | A. +6 automatique à 7 et 14 (recommandé) / B. Au choix parmi 3 récompenses (GDD §3.1 : objet, légende, soin) / C. Aucun | **A** pour cette tranche (aucune nouvelle commande). B est un enrichissement naturel quand les légendes libérées existeront |
| 4 | **Les boss en duo** | A. Boss unique, PV ×1,6, escorte dupliquée (recommandé) / B. Boss dupliqué (comportement actuel, injouable à Orsolf) / C. Un boss par joueur dans sa moitié | **A** : le boss reste un événement unique ; chiffres de la variante duo à faire par le `balance-designer` |
| 5 | **Place du Bibliothécaire et nom du boss final** | A. Orsolf est le boss ; le Bibliothécaire est la voix qui parle à la fin / B. Orsolf est le gardien de la crypte, le Bibliothécaire arrive en épilogue / C. Autre nom | À écrire avec le `narrative-designer` ; sans impact sur les chiffres. **Écart avec `scene-plateau.md` §10** (round 22 en bibliothèque ou salle du trône) : Woody a tranché « crypte » |
| 6 | **Durée** | 40 minutes (recommandé), ou rester à 45-60 comme dans le GDD actuel | À noter dans `DECISIONS.md` pour remplacer « 45 à 60 min » |

---

## 9. Récapitulatif des règles ajoutées (à faire valider)

- Défaite de mini-boss / boss : le round ne change pas (`Attempt`).
- Voile de départ et maximum 30 ; soin de +6 aux rounds 7 et 14.
- Prime de lueurs aux grandes haltes : +5, +8.
- Revenu de base étendu aux rounds 8 à 22 (6 à 9) ; intérêts inchangés.
- Rang 6 : 7 unités, coût 12, plancher 6, boutique 15 / 40 / 45.
- Dégâts de défaite par acte et par type de round (§3.5).
- Butin : 10 objets, 6 reliques dont 2 signatures nouvelles, fenêtres de butin à 5 endroits.
- 3 nouveaux ennemis, 1 boss final à deux formes (phase 2 par invocation à la mort), 1 solution de repli.
- Durée visée : 40 minutes.

## Réglages appliqués

Codex, 13 décembre 2026, #060. Les valeurs ci-dessous remplacent les compositions de départ du §1.2 pour les rounds 8 à 22. Les sept premiers rounds conservent leurs empreintes. Les chiffres de force du tableau initial restent ceux de la proposition.

Sur les graines solo 1 à 200, le bot raisonnable gagnait les 200 runs avec les vagues initiales, en 3 144 tics de combat en moyenne. Il atteint plus de six unités ★★★ en moyenne au round 21, nettement plus que les deux prévues au §3.3. Les essais successifs ont donc renforcé les étoiles et les escortes (premier levier du §6.3). Au round 22, les défaites atténuées ont dépassé 15 % lors des essais. Le Silence y commence au tic 360 et la limite passe à 560 (§2.3). Les autres combats conservent 300 et 500. Revenus, soins, primes, PV des boss et plafonds de perte restent ceux des tableaux.

| Round | Avant, c1 à c5 | Arrière, c1 à c5 |
|---|---|---|
| 8 | P2 G2 T2 G2 P2 | . Gr F2 Gr . |
| 9 | G2 Sp2 P2 Sp2 G2 | A2 Gr2 Al2 Gr2 A2 |
| 10 | G2 P2 T3 P2 G2 | . Gr2 Al2 Gr2 A2 |
| 11 | Sp2 G3 T2 G3 Sp2 | Gr2 Al2 F3 Al2 A2 |
| 12 | G3 P3 T3 P3 G3 | Gr2 Al2 F3 Gr2 A3 |
| 13 | Sp3 G3 T2 G3 Sp3 | Gr3 Y2 . Gr3 . |
| 14 | P3 T3 P3 T3 P3 | Gr3 Or F3 Gr3 F3 |
| 15 | G3 P3 Vt3 P3 G3 | Gr2 A3 Al2 A3 Gr2 |
| 16 | G3 P3 Vt3 P3 G3 | Gr3 Al3 F3 Gr3 A3 |
| 17 | Sp3 G3 Vt3 G3 Sp3 | Gr3 Al3 F3 Gr3 A3 |
| 18 | G3 Sp3 Vt3 Sp3 G3 | Gr3 Al3 F3 Gr3 A3 |
| 19 | P3 Vt3 Vt3 Vt3 P3 | Gr3 Al3 F3 Gr3 A3 |
| 20 | Sp3 Vt3 Vt3 Sp3 Sp3 | Al3 Al3 F3 Gr3 F3 |
| 21 | G3 Sp3 Vt3 Sp3 G3 | Gr3 Al3 F3 Al3 A3 |
| 22 | Sp3 Vt3 Gis Vt3 Sp3 | Gr3 Al3 F3 Y2 F3 |

### Résultats de la simulation

Lancer le test explicite `RunSimulation.Simulate` pour reproduire les trois séries de 200 graines. Les achats, équipements, placements, Éveils, montées de rang et relances passent par les commandes du jeu. Le bot raisonnable complète sa formation puis recherche les copies des recrues déjà achetées. Il privilégie les fusions, le coût élevé, puis Terre et Néant. Le bot paresseux achète au moindre coût sans relance ni montée de rang. Le bot idiot conserve Auron seul.

- Raisonnable — **135/200 (67,5 %)**. Les victoires durent en moyenne **4 956 tics** de combat, tentatives comprises. La durée réelle avec préparation reste à chronométrer pour valider la cible de 40 minutes.
- Idiot — **0/200**. Les 200 runs se terminent au round 5.
- Paresseux — **0/200**, sous la cible indicative de 5 à 20 %. L’acte 1 est facile pour le bot raisonnable et plusieurs combats dépassent 450 tics. Le round 22 donne 11,5 % de défaites atténuées et 81,8 % de victoires au premier essai. Ces écarts restent à examiner en playtest.

<details>
<summary>Rapport par acte et par round</summary>

Les taux par round et les effectifs décrivent la première tentative. Les tics (minimum, médiane, maximum) et la part de défaites atténuées incluent les reprises. Les moyennes par acte portent sur les runs entrés dans cet acte. Les lueurs sont comptabilisées à la préparation où elles deviennent disponibles. Le signe ! indique un seuil d’alerte du §6.6.

```text
Première victoire : 1
Raisonnable : 135/200 (67,5 %), tics par victoire 4956
Acte 1 : Voile perdu 0,0, lueurs +66,7 −56,2
Acte 2 : Voile perdu 7,1, lueurs +106,8 −96,9
Acte 3 : Voile perdu 5,5, lueurs +125,5 −144,8
R1 : 100,0 %, morts 0, tics 132/168/276, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 0,0
R2 : 100,0 %, morts 0, tics 96/192/320, atténuées 0,0 %, essais 1,00, rang 2,0, ★★ 0,1, ★★★ 0,0
R3 : 100,0 %, morts 0, tics 110/168/252, atténuées 0,0 %, essais 1,00, rang 2,0, ★★ 0,2, ★★★ 0,0
R4 : 100,0 %, morts 0, tics 100/168/276, atténuées 0,0 %, essais 1,00, rang 3,0, ★★ 0,8, ★★★ 0,0
R5 : 100,0 %, morts 0, tics 96/165/324, atténuées 0,0 %, essais 1,00, rang 3,0, ★★ 2,6, ★★★ 0,0
R6 : 100,0 %, morts 0, tics 120/195/300, atténuées 0,0 %, essais 1,00, rang 4,0, ★★ 3,3, ★★★ 0,1
R7 : 100,0 %, morts 0, tics 152/240/400, atténuées 0,0 %, essais 1,00, rang 4,0, ★★ 4,1, ★★★ 0,4
R8 : 100,0 %, morts 0, tics 120/192/360, atténuées 0,0 %, essais 1,00, rang 5,0, ★★ 4,3, ★★★ 0,4
R9 : 98,5 %, morts 0, tics 108/180/408, atténuées 0,0 %, essais 1,00, rang 5,0, ★★ 4,6, ★★★ 0,7
R10 : 99,0 %, morts 0, tics 130/228/460, atténuées 0,5 %, essais 1,00, rang 5,0, ★★ 3,9, ★★★ 1,5 !
R11 : 89,0 %, morts 0, tics 120/207/460, atténuées 0,0 %, essais 1,00, rang 5,0, ★★ 2,7, ★★★ 2,5 !
R12 : 85,0 %, morts 2, tics 168/250/480, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 2,6, ★★★ 2,8 !
R13 : 81,8 %, morts 14, tics 150/276/420, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 2,7, ★★★ 3,2
R14 : 81,0 %, morts 17, tics 192/312/500, atténuées 1,8 %, essais 1,20, rang 6,0, ★★ 2,6, ★★★ 3,8 !
R15 : 100,0 %, morts 0, tics 130/180/276, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 1,1, ★★★ 5,6
R16 : 100,0 %, morts 0, tics 152/204/312, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 0,7, ★★★ 6,0
R17 : 98,2 %, morts 0, tics 148/216/408, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 0,4, ★★★ 6,3
R18 : 98,8 %, morts 1, tics 160/207/390, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 0,4, ★★★ 6,4
R19 : 100,0 %, morts 0, tics 210/264/408, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 0,3, ★★★ 6,4
R20 : 92,2 %, morts 0, tics 180/267/460, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 0,3, ★★★ 6,4 !
R21 : 98,8 %, morts 1, tics 150/212/408, atténuées 0,0 %, essais 1,00, rang 6,0, ★★ 0,3, ★★★ 6,4
R22 : 81,8 %, morts 30, tics 264/408/560, atténuées 11,5 %, essais 1,26, rang 6,0, ★★ 0,3, ★★★ 6,4 !
Paresseux : 0/200 (0,0 %), tics par victoire 0
Acte 1 : Voile perdu 11,6, lueurs +85,2 −16,8
Acte 2 : Voile perdu 24,4, lueurs +53,1 −0,9
R1 : 100,0 %, morts 0, tics 96/190/276, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,3, ★★★ 0,0
R2 : 98,0 %, morts 0, tics 96/170/360, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 1,2, ★★★ 0,0
R3 : 100,0 %, morts 0, tics 120/170/300, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 1,7, ★★★ 0,0
R4 : 99,0 %, morts 0, tics 120/225/348, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 1,9, ★★★ 0,0
R5 : 81,5 %, morts 0, tics 130/320/384, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 1,8, ★★★ 0,2
R6 : 56,0 %, morts 0, tics 168/324/420, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 1,5, ★★★ 0,5
R7 : 40,5 %, morts 21, tics 216/432/500, atténuées 30,5 %, essais 2,38, rang 1,0, ★★ 1,2, ★★★ 0,8 !
R8 : 79,9 %, morts 0, tics 168/320/390, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,4, ★★★ 1,6
R9 : 0,0 %, morts 8, tics 120/156/240, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,2, ★★★ 1,8 !
R10 : 0,0 %, morts 50, tics 120/324/420, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,2, ★★★ 1,8 !
R11 : 0,0 %, morts 91, tics 90/120/144, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,1, ★★★ 1,9 !
R12 : 0,0 %, morts 30, tics 96/96/120, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 2,0 !
Idiot : 0/200 (0,0 %), tics par victoire 0
Acte 1 : Voile perdu 30,0, lueurs +32,0 −0,0
R1 : 0,0 %, morts 0, tics 210/210/210, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 0,0 !
R2 : 0,0 %, morts 0, tics 144/144/144, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 0,0 !
R3 : 0,0 %, morts 0, tics 150/150/150, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 0,0 !
R4 : 0,0 %, morts 0, tics 96/96/96, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 0,0 !
R5 : 0,0 %, morts 200, tics 90/90/90, atténuées 0,0 %, essais 1,00, rang 1,0, ★★ 0,0, ★★★ 0,0 !
```

</details>
