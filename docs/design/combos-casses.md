# Builds cassés et rejouabilité — design (Antigravity, 15/12)

Demande de Woody : rejouabilité maximale, builds marrants et combos « cassés » façon Slay the Spire / Bonk.

## Consignes de Woody (priment sur le reste du document)
- Les reliques se débloquent au fil des runs ET en montant en Menace : un profil neuf n'a qu'un petit pool simple ; les reliques les plus folles arrivent avec les Archives et les niveaux de Menace (lien avec la courbe roguelite #133).
- Pool d'objets large et pool de personnages large, pour que deux runs ne se ressemblent pas (viser par exemple 60+ objets/reliques et 50+ recrues à terme, avec rotation par run).
- Le héros (Auron, plus tard les héros 2 et 3) reste le pilier : les synergies et les reliques de départ s'articulent autour de lui et de ses choix d'arbre, l'équipe se construit autour de sa synergie.
- Les chiffres de référence (426/1000) datent d'avant la courbe roguelite #133 : les lots se calent sur les trois profils de #133 (neuf, mi-parcours, complet).

﻿# Design — Rejouabilité, Builds Cassés et Reliques Moteurs

> **Statut** : proposition de design prête à coder (cible **0.58+**) — en attente d'arbitrage de Woody.  
> **Objectif créatif** : transformer chaque run de 22 rounds en une histoire de build mémorable où l'on peut « casser » le jeu de façon lisible, déterministe et jouissive (sensations *Slay the Spire* / *Bonk*), sans briser les boss finaux, la Menace 4–5 ni le duo.  
> **Contraintes techniques respectées** : C# pur déterministe, entiers uniquement, `Pcg32` par flux dédié, compatible lockstep duo et reprise de sauvegarde.

---

## 1. Diagnostic : pourquoi aujourd'hui les runs se ressemblent

L'analyse du code (`Assets/_Project/Scripts/Gameplay/`, `Assets/_Project/Editor/PrototypeGenerator.cs`) et des mesures réelles (`docs/BALANCE.md` #119, #121, #126, #129, #131) met en évidence **six causes structurelles** qui aplatissent la variété des runs.

### 1.1 Des objets et reliques purement arithmétiques (`Items.cs`)
`ManorItems.All` ne contient que **14 entrées** : 1 objet de départ sans effet (`broche`), 7 objets communs (`lame`, `eperon`, `encensoir`, `sablier`, `cotte`, `mantille`, `cadran`) et 6 reliques (`razolnilas`, `sceau`, `orbe`, `pion_duc`, `plume`, `linceul`).

Le modèle `ItemEffects` ne manipule que des **bonus plats ou de micro-tempo** (`Attack`, `Health`, `Armor`, `Mana`, `OffensiveMana`, `FirstAdvance`, `Recovery`, `LowHealthMana`, `NormalUltimate`, `HalfStun`, `Priority`). En conséquence, **aucun objet ni aucune relique du jeu n'interagit avec** :
- les **12 effets durables** (`LastingEffect.cs`) ;
- les **10 combinaisons d'Ultimes** (`UltimateCombo.cs`) ;
- les **7 cases de terrain** (`TerrainCell.cs`) ;
- les **invocations** (`Summon`) ni les compétences **à la mort** (`OnDeath`) ;
- les **10 familles** (`CombatFamilies`, aucun emblème ni modificateur de règle) ;
- l'**économie de lueurs** (intérêts, boutique, ventes, relances).

Résultat : équiper un objet rend une unité « un peu plus forte », mais ne change **jamais** la manière dont on joue la run.

### 1.2 Une distribution de butin trop rare et sans choix (`RunItems.cs`, `RunTicket.cs`)
- **Acte 1 sans identité** : chaque run démarre à l'identique (Aurun + `broche` vide). Les choix de Pactes n'existent qu'en **Menace 5** (`ChallengeMode == 2`), laissant les Menaces 0 à 4 sans levier d'orientation au Round 1.
- **Salles Trésor et Marchand sans dilemme** : dans `RunTicket.cs` (`ResolveRoom`), `RoomKind.Treasure` et `RoomKind.Merchant` (`MerchantPrice = 2`) délivrent **1 seul objet commun aléatoire sans choix** parmi 7 (`RoomItem`). Il n'y a ni choix parmi 3 ni accès aux reliques.
- **Pool de reliques trop étroit** : `RunPlan.Long22` ne distribue des reliques qu'en `R6`, `R7` (`pion_duc`), `R14` (`plume`) et `R20` (`linceul`). Comme 3 des 6 reliques sont des signatures réservées, l'élite `R6` propose **systématiquement le même trio** (`razolnilas`, `sceau`, `orbe`) à chaque partie.

### 1.3 Des familles et effets durables bridés contre toute boucle
- **Familles « une fois par combat »** : 6 des 10 familles s'arrêtent au palier 2, et 4 d'entre elles sont verrouillées par un booléen à usage unique (`_vexation`, `_bis`, `_releve`, `_detour` dans `CombatSimulator.cs`, plus `TourneeServed` une fois par membre). Impossible de bâtir une machine auto-alimentée autour d'une famille.
- **Effets durables sans synergie ni détonation (`LastingEffect.cs`)** : `Burn` ne cumule pas (seule la plus forte reste), `Poison` plafonne à 10 doses sans dépassement exploitable, `Bleed` à 5, `Corruption` est unique par lanceur. De plus, **presque aucune recrue n'en pose** hors Ultime : Brûlure uniquement via `Tavernier` (Ultime) ou Aurun `Lances de braise`, Poison uniquement via `Elise` (Ultime), Saignement / Lien d'âme / Mutisme par **zéro recrue**.
- **Plafonds anti-enchaînement** : `capStartingMana: true` (`MaxMana - 10` dans `CombatSimulator.cs:290`), 1 seule Assistance par Ultime, et 1 seule `Éclipse` avec Aurun par combat (`_aurunEclipseUsed`).

### 1.4 Des Éveils uniformisés (`PrototypeAwakenings.cs`)
Sur les 34 recrues achetables, **24 recrues** (lots A à E : Invité, Fée, Elise, Idole, Simple Paul, Elena, Rayât, Toltaak, Porte, Tronc, Harpie, Façonneur, Tavernière, Bibliothécaire, Canon, Seredon, Herdoick, Peikko, Ipapip, Nalthevos, Tavernier, Ricksack, Kobold, Cultiste) partagent exactement la même paire d'Éveils à ★★ (`+1 voisin sur l'Offensif` vs `+1 charge Défensif`), et la majorité des ★★★ se contentent de passer l'Ultime en `EnemyAll` / `AllyAll`. Fusionner renforce les chiffres mais change rarement le plan de jeu.

### 1.5 Ce que disent les chiffres réels (`docs/BALANCE.md`)
- **Concentration des compositions (#119)** : Terre est déployé dans **798/1 000** runs (dominante à **56,32 %** de victoires), Peuple gobelin culmine à **60,17 %** en dominante. À l'opposé, **Flamme (274/1 000)** et **Nature (273/1 000)** sont marginaux, et **Gardiens du Labyrinthe (26,79 %)** ou **Ordre (33,33 %)** sous-performent.
- **Combinaisons déséquilibrées (#119)** : `Éclipse` totalise **11 078** déclenchements (97,39 % des parties possibles) et `Éboulement` **8 322**, tandis que `Fonte` stagne à **554** (55,66 %), `Vapeurs` à **944** (61,26 %) et `Brasier` à **1 129** (68,52 %).
- **Variance trop lissée, mur vertical en Menace haute (#121, #131)** : les 16 builds complets de l'arbre d'Auron tiennent tous entre **44,8 % et 48,8 %** (4 points d'écart). Faute de moteurs multiplicatifs capables de « casser la courbe », le taux de victoire du bot s'effondre en Menace 4 et 5 (**5,0 %** et **3,4 %**) face à l'inflation linéaire des PV/ATQ ennemis (`140 %` à `164 %` en R15–R21 + bonus de Menace).

---

## 2. Neuf archétypes de builds « cassés »

Chaque archétype repose sur des **pièces existantes** du catalogue + **1 Relique d'expédition** (globale) et **1 Objet moteur** (équipable) de la section 3.

### Archétype 1 — L'Incendie en Chaîne *(Pyromane perpétuel)*
- **Fantaisie** : allumer une seule étincelle, puis regarder la moitié du plateau adverse s'embraser en réaction en chaîne pendant que tes Ultimes repartent en boucle.
- **Pièces** :
  - *Existantes* : Aurun (Palier 1 **Flamme** + Palier 2 **Lances de braise**), `Crocs-de-Suie` (Flamme, zone), `Tavernier` (Flamme, `Soupe brûlante`), `Frère repenti` (Abyssal → combo **Vapeurs**), `Elise` (Poison → combo **Brasier**).
  - *Nouvelles* : **Mèche de suie** (Relique d'expédition) + **Cendre vive** (Parure).
- **La boucle qui devient absurde** : `Crocs-de-Suie` (portant `Cendre vive`) lance `Grand pétard` assisté par `Frère repenti` → **Vapeurs** pose Brûlure en zone. La première unité faible tombe (rat, squelette, petit slime) → **Mèche de suie** propage sa Brûlure aux voisins à **+2 puissance** (cumulable grâce à `Cendre vive`, jusqu'à 15/action en ignorant la moitié de l'armure) **et** rend **+25 mana** à `Crocs-de-Suie` → son Ultime repart dès le tour suivant, relançant **Vapeurs** et une nouvelle vague de morts. Les soins ennemis (`Alchimiste`, `Feu follet`) sont divisés par 2 en permanence.
- **Comment on le trouve en run** : `Mèche de suie` proposée au Round 1 (filtrée si au moins 2 recrues Flamme sont dans la rotation de la graine) → achat précoce de `Crocs-de-Suie` / `Tavernier` (coût 1) → `Cendre vive` visée en salle Trésor ou Marchand Acte 1–2.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : au R22, `Orsolf` (520 × 1,09 × 1,20 ≈ **680 PV**, armure 3) et ses `Veilleurs des tombes` (armure 3 + 2 à mi-vie) meurent lentement, privant la chaîne de ses premiers déclenchements de mort ; en phase 2, `Orsolf, l'Ombre libérée` (V=6, `Dernier Silence` −40 mana à tous) vide les jauges des lanceurs Flamme fragiles avant la relance.

### Archétype 2 — La Détonation Toxique *(Domino d'alambic)*
- **Fantaisie** : faire gonfler un nuage de Poison qui ignore l'armure jusqu'à le faire exploser d'un ennemi à l'autre dans un effet domino en un seul tic.
- **Pièces** :
  - *Existantes* : `Elise` (Poison, ★★ `Fil tendu` frappe 2 cibles), `Bibliothécaire` (Poison, Corruption), `Ricksack` (Poison), `Tavernier` / `Crocs-de-Suie` (Flamme → **Brasier**).
  - *Nouvelles* : **Fiole fêlée** (Relique d'expédition) + **Dard d'alambic** (Arme).
- **La boucle qui devient absurde** : `Elise` ★★ équipée de `Dard d'alambic` pose 2 doses de Poison sur **2 cibles par Offensif** + 5 doses sur `Cocon`. Dès qu'un ennemi atteint 10 doses et meurt, **Fiole fêlée** transfère ses 10 doses sur le voisin le plus proche déjà à 6 doses → les **6 doses excédentaires détonnent immédiatement** pour `6 × 6 = 36 dégâts bruts` (ignorant l'armure), tuant le voisin instantanément → les 10 doses rebondissent sur le suivant et rasent toute la ligne en cascade.
- **Comment on le trouve en run** : `Fiole fêlée` au Round 1 ou après R7 → `Dard d'alambic` (Commun moteur) accessible tôt sur un tireur rapide (`Rayât`, `Harpie`, `Crocs-de-Suie`) en attendant `Elise` / `Bibliothécaire` au rang 3–4.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : l'`Alchimiste de l'Église ★★★` présent au R22 soigne tout son camp (chaque soin retire **1 dose de Poison** par unité, `LastingEffect.cs:136`), `Ysold ★★` charme le porteur de `Dard d'alambic` qui empoisonne tes propres unités, et le plafond anti-one-shot sur boss (15 % PV max par détonation) empêche de volatiliser Orsolf sur une seule explosion.

### Archétype 3 — L'Usine à Gobelins Kamikazes *(Sacrifice perpétuel)*
- **Fantaisie** : envoyer des vagues de gobelins et d'invocations mourir exprès pour inonder toute l'équipe de mana et déclencher des explosions en chaîne.
- **Pièces** :
  - *Existantes* : `Kobold mineur` (OnDeath étourdit 25 tics), `Frère repenti` (OnDeath +15 mana à tous), `Elise` (OnDeath invoque `Petite araignée`), `Miguel Karolos` (invoque `Rejeton des profondeurs`), Aurun Palier 4 **Lien d'essence** (invoque `Objet animé`), famille **Peuple gobelin 3** (+30 mana à tous par mort) et **Esprits du manoir** (`Vexation`).
  - *Nouvelles* : **Sifflet de Gromvir** (Relique d'expédition) + **Clochette de rebond** (Parure).
- **La boucle qui devient absurde** : `Kobold` ou `Frère repenti` tombe → +30 à +45 mana à toute l'équipe → `Aurun` et `Miguel` lancent aussitôt leurs Ultimes et posent `Objet animé` + `Rejeton` → quand ces invocations meurent, **Sifflet de Gromvir** les fait exploser pour **10 dégâts en zone** **et** déclenche le don de mana gobelin (jusqu'à 3 fois par combat) → `Miguel` (portant `Clochette de rebond`, +15 mana et +2 ATQ à chaque mort alliée) atteint immédiatement 70/70 mana et ré-invoque → le plateau ne désemplit jamais.
- **Comment on le trouve en run** : `Sifflet de Gromvir` au R1 ou Trésor Acte 1 + `Kobold` / `Crocs-de-Suie` (coût 1) dès R1–R2 ; `Clochette de rebond` (Commun moteur) en Marchand/Trésor Acte 1.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : les invocations ne comptent pas pour la victoire (`CountsForVictory == false`) — `Orsolf, l'Ombre libérée` et les `Fous d'ébène ★★★` ciblent directement le rang arrière (`Miguel`, `Frère repenti`). De plus, le terrain `Givre` (Contre `Péage`) ralentit la cadence et le plafond de 3 dons de mana d'invocation empêche l'infini pur.

### Archétype 4 — La Mitrailleuse à Tempo *(Sensations « Bonk »)*
- **Fantaisie** : briser la frise d'initiative pour qu'un seul combattant agisse 4 à 6 fois pendant que l'ennemi cligne des yeux, en gagnant de l'ATQ à chaque coup jusqu'à des chiffres absurdes.
- **Pièces** :
  - *Existantes* : `Thierry` ou `Nox` (V=6, délai 20), `Herdoick` (`Plan de bataille` : Hâte +30 % à l'avant), `Atelier de Gromvir` (`Remontage` +25 mana), `Éperon d'argent` (−3 tics), `Cadran de minuit` (Ultime sans rallonge), `Plume de l'Archiviste`.
  - *Nouvelles* : **Balancier fou** (Relique d'expédition) + **Rouage de survitesse** (Arme).
- **La boucle qui devient absurde** : `Nox` ou `Thierry` (délai 20) sous Hâte +30 % (délai 15) + `Rouage de survitesse` (Hâte auto après Ultime + avance de 4 tics sur le voisin) + `Cadran de minuit` descend sous le nouveau plancher de **5 tics** ouvert par **Balancier fou**. Il joue 3 à 4 actions consécutives avant chaque action d'un tank lent (délai 30–40), empilant **+2 ATQ à chaque doublé d'actions** (jusqu'à +20 ATQ, soit 40+ ATQ à ★★) tout en volant du mana ou en traversant 2 colonnes à chaque cycle.
- **Comment on le trouve en run** : `Balancier fou` au R1 ou après R7 → combinaison immédiate avec `Thierry` (coût 1) + `Éperon d'argent` / `Cadran de minuit` déjà dans le pool commun, puis `Rouage de survitesse` en Acte 2.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : `Ysold ★★` au R22 charme **la plus forte attaque** — ton carry dopé à +20 ATQ et 6 tics de délai découpe alors ta propre équipe en 20 tics ! De plus, un terrain `Givre` annule `Hâte` à l'ouverture (`LastingEffect.cs:93`) et `Orsolf` (armure 3 + bouclier 60) encaisse les premiers petits coups avant la montée en puissance.

### Archétype 5 — La Cascade de Reflets *(Chœur d'Ultimes en rafale)*
- **Fantaisie** : déclencher un premier Ultime qui en alimente un second, qui déclenche deux Combinaisons élémentaires simultanées, qui rechargent le troisième, dans une symphonie d'Assistances.
- **Pièces** :
  - *Existantes* : famille **Reflets** (`Dorchadas` Néant, `Dagslys` Céleste, `Simple Paul` Abyssal, `L'Idole` Cristallisation, `Façonneur ailé` Gravité, `Miguel` Abyssal) + 1 lanceur Flamme ou Poison (`Crocs-de-Suie`, `Bibliothécaire`).
  - *Nouvelles* : **Miroir fendu** (Relique d'expédition) + **Prisme d'écho** (Parure).
- **La boucle qui devient absurde** : `Dorchadas` lance `Voile noir` → **Éclipse** (avec `Dagslys`) **et** **Gouffre** (avec `Simple Paul`) se déclenchent en double Assistance (**+75 % dégâts**, vol 8 mana + brise bouclier) grâce à **Miroir fendu** → `Bis` (débloqué jusqu'à 4 fois par combat) donne +25 % de jauge à `Simple Paul` et `Prisme d'écho` donne +20 mana au partenaire qui vient d'assister → `Simple Paul` lance `Réveil de l'Ancien` (22 dégâts à tous × 1,75 = 38 à ★, 76 à ★★) qui déclenche à son tour **Gouffre** + **Vapeurs** et recharge `L'Idole` (Charme) !
- **Comment on le trouve en run** : `Miroir fendu` au R1 ou après R7 → facile à amorcer dès R2–R4 avec `Dorchadas` + `Dagslys` (coût 2), puis montée en puissance spectaculaire au rang 4–5 avec `Simple Paul` / `L'Idole` / `Prisme d'écho`.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : `Spectres ★★★` (vol 10 mana/coup), `Grimoires hantés ★★★` (drain 30 mana) et `Orsolf, l'Ombre libérée` (`Dernier Silence` −40 mana à tous) coupent la chaîne de mana ; et en Menace 3–5, `Chevalier noir` (Mutisme + `NegateNextUltimate`) bloque le premier maillon de la cascade.

### Archétype 6 — La Forteresse-Bélier *(Épines & Bouclier qui frappe)*
- **Fantaisie** : empiler des murs de boucliers absurdes jusqu'à ce que tes tanks deviennent tes plus gros cogneurs et que les ennemis s'empalent eux-mêmes en tapant dessus.
- **Pièces** :
  - *Existantes* : `Haraald` (Terre, Ordre, Provocation, Rempart), `Elena` (Terre, Ordre, bouclier 15 avant), `Seredon` (Céleste, bouclier 12 équipe), `Porte parlante` (3 armure, Provocation), `Dagslys` (Céleste, soins d'équipe), Aurun Palier 3 **Rempart du Domaine**.
  - *Nouvelles* : **Clou de cercueil** (Relique d'expédition) + **Marteau d'égide** (Arme).
- **La boucle qui devient absurde** : Terre 4 (+18 bouclier) + Céleste 3 (+20) + `Ordre` (`Relève` +10) + Ultimes d'`Elena` (30 à ★★) et `Seredon` (24 à ★★) + soins excédentaires de `Dagslys` convertis en bouclier par `Marteau d'égide` montent `Haraald` ou `Porte parlante` à **100+ de bouclier**. Chaque ennemi qui attaque la Provocation encaisse **30 dégâts de retour** via **Clou de cercueil**, tandis que le porteur de `Marteau d'égide` inflige **+30 dégâts fixes sur chaque Offensif**.
- **Comment on le trouve en run** : `Clou de cercueil` au R1 + `Haraald` (coût 1) dès R1 ; `Marteau d'égide` (Commun moteur) accessible dès l'Acte 1 en Trésor/Marchand.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : les cases `Ronces` (Contres `Brise-bouclier` et `Marée`) et la vague du **Silence** (tic 360) **ignorent totalement armure et bouclier** ; `Orsolf` (armure 3 + bouclier 60) et ses `Spectres ★★★` drainent le mana d'`Elena`/`Seredon` pour étirer le combat jusqu'au Silence.

### Archétype 7 — Le Baron des Lueurs *(Économie cassée)*
- **Fantaisie** : casser le plafond d'intérêts pour rouler sur l'or comme dans un deckbuilder avide, transformer sa bourse en statistiques brutes et collectionner les ★★★.
- **Pièces** :
  - *Existantes* : unités à fort rendement ★★★ à bas coût (`Thierry`, `Crocs-de-Suie`, `Haraald`, `Rayât`), Pacte `Consigne` (en Menace 5), événements économiques (`salon.des`, `biblio.pinchon`).
  - *Nouvelles* : **Bourse du percepteur** (Relique d'expédition) + **Balance dorée** (Parure) + **Cloche des revenants** (Relique optionnelle en Acte 2).
- **La boucle qui devient absurde** : **Bourse du percepteur** fait passer les intérêts à **+1 par tranche de 8 lueurs** (plafond **+8** au lieu de +3). Dès R8, le joueur maintient 48 à 64 lueurs en réserve → touche **14 à 17 lueurs/round** au lieu de 9–10 → dévalise les Marchands d'objets rares et atteint 3 à 4 unités ★★★. Simultanément, son carry équipé de `Balance dorée` démarre chaque combat avec **+12 ATQ et +48 PV** et rembourse jusqu'à +3 lueurs par combat.
- **Comment on le trouve en run** : `Bourse du percepteur` au R1 (décision immédiate : jouer avide dès R1–R4 en acceptant de perdre 4–6 Voile pour franchir le seuil des 32–40 lueurs) → `Balance dorée` visée en Trésor/Marchand Acte 2.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : en Menace 4 (−1 lueur/tour) et en duo (entretien de **3 lueurs par ★★★ déployée**, `RunEngine.UpkeepCost`), accumuler trop tôt fait perdre le Voile sur les pics `R6`/`R7`/`R14`. Au R22, la contrainte de relance à 2 lueurs (si ≥ 20 lueurs) oblige à choisir entre **garder 60 lueurs pour `Balance dorée`** ou **tout liquider** pour survivre à Orsolf.

### Archétype 8 — L'Architecte des Dalles *(Terrain & Roque)*
- **Fantaisie** : détourner le plateau lui-même en arme — activer des familles entières avec une seule recrue sur Pierre runique, doubler les Autels pour des rayons à 140 dégâts et pousser les ennemis dans les pièges.
- **Pièces** :
  - *Existantes* : `Le Nalthevos` (Gravité, `SwapRows` sur tout l'avant ennemi), `Gardiens du Labyrinthe` (`Détour`), `Porte parlante` (Labyrinthe + Atelier), `Canon à éther` (Labyrinthe + Atelier, 34 dégâts colonne), `Toltaak` (Destruction, 20 dégâts colonne).
  - *Nouvelles* : **Compas d'arpenteur** (Relique d'expédition) + **Botte de roque** (Parure).
- **La boucle qui devient absurde** : **Compas d'arpenteur** ajoute 1 case `Autel` ou `Pierre runique` alliée à chaque combat et **double tous les terrains alliés** : `Porte parlante` seule sur `Pierre runique` (+2 membres) active à la fois Atelier 2 et Labyrinthe 2 ; `Canon à éther` sur `Autel` doublé (+40 %) + combo **Éclats** (+50 %) tire une colonne à **71 dégâts à ★ / 142 à ★★** ! Dès que `Le Nalthevos` déclenche `Pleine vapeur` (ou qu'un allié déclenche `Détour`), `Botte de roque` réapplique les effets de terrain d'arrivée et donne **+15 mana et +3 ATQ** par déplacement.
- **Comment on le trouve en run** : `Compas d'arpenteur` au R1 (rend chaque préparation tactique dès le 1er combat) + `Botte de roque` (Commun moteur) en Acte 1, puis recherche de `Le Nalthevos` / `Canon à éther` aux rangs 4–5.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : en Menace 3–5, les 3 Contres de R22 posent des cases **négatives** (`Ronces`, `Givre`, `Braises`) côté joueur, que `Compas d'arpenteur` double également si une unité est forcée dessus ; et `Gargouille` / `Chevalier noir` (ou `Roque` / `Coup du roi`) absorbent le premier tir de `Canon à éther`.

### Archétype 9 — Le Congélateur Siphon *(Contrôle létal)*
- **Fantaisie** : transformer le pur contrôle (Gel, Étourdissement, Ralentissement, Drain de mana) en machine à dégâts bruts qui verrouille la frise adverse pendant que les jauges ennemies explosent.
- **Pièces** :
  - *Existantes* : `Ipapip` (Cristallisation, Gel), `Façonneur ailé` (Gravité, étourdit 35 tics), `Ignaf` (Terre, étourdit l'avant 20 tics), `Dorchadas` (Néant, vide le mana), `Bibliothécaire` (Poison, drain 40 + Corruption), `Nox` (vol 5 mana). Combos **Éboulement** (Terre + Gravité, étourdit 20 tics) et **Racines** (Terre + Nature, ralentit en zone).
  - *Nouvelles* : **Givre d'horloge** (Relique d'expédition) + **Siphon d'encre** (Arme).
- **La boucle qui devient absurde** : chaque étourdissement (`Ignaf`, `Brikk`, `Façonneur`, combo `Éboulement`), ralentissement (combo `Racines`) ou Gel (`Ipapip`, dont `FrostWard` est réduit à 1 action par **Givre d'horloge**) inflige **6 dégâts bruts et retire 10 mana**. En parallèle, `Dorchadas` ou `Bibliothécaire` muni de `Siphon d'encre` convertit **50 % du mana vidé** en dégâts directs et bouclier (vider 80 mana sur un boss = **+30 dégâts et +30 bouclier** d'un coup, tout en retardant son Ultime indéfiniment).
- **Comment on le trouve en run** : `Givre d'horloge` au R1 ou après R7 → immédiat avec `Tronc vivant` (coût 1, étourdit), `Kobold` (coût 1, OnDeath étourdit) et `Brikk` (coût 2, étourdit 30 tics), puis pivot `Dorchadas` / `Ipapip` / `Siphon d'encre` en Acte 2.
- **Pourquoi Orsolf en Menace 4–5 peut le battre** : `Orsolf` génère **20 mana par attaque** (le double d'une recrue) et possède `Dalle du silence` (périodique toutes les 4 actions, insensible au drain) ; `FrostWard` d'1 action laisse toujours une fenêtre, et à sa mort `Orsolf, l'Ombre libérée` arrive propre (0 effet, 30/60 mana, V=6) et déclenche son `Dernier Silence` avant la remise en place du verrou.

---

## 3. Vingt nouvelles reliques et objets « moteurs de combo »

Aucune entrée n'est un « +X % plat ». Toutes modifient une règle en réutilisant les briques existantes, en entiers déterministes, avec des **plafonds explicites** (anti-boucle infinie).

### 3.1 Dix Reliques d'expédition *(passifs globaux de run, hors emplacements Arme/Parure)*

| # | Nom | Système réutilisé | Règle et chiffres de départ | Crochet moteur |
|---:|---|---|---|---|
| 1 | **Mèche de suie** | Brûlure, OnDeath, Mana | Quand un ennemi portant **Brûlure** meurt, sa Brûlure se propage à ses voisins orthogonaux vivants avec **+2 puissance** (plafond 15, durée 2 actions) et la source gagne **+25 mana**. | `CombatSimulator.ResolveDeaths` + `LastingEffect` |
| 2 | **Fiole fêlée** | Poison, OnDeath | Quand un ennemi portant **Poison** meurt, ses doses sont transférées à l'ennemi vivant le plus proche ; chaque dose au-delà de 10 **détonne** aussitôt pour **6 dégâts bruts** (ignore armure ; plafond boss §5). | `CombatSimulator.ReceiveDamage` / `ResolveDeaths` |
| 3 | **Sifflet de Gromvir** | Invocations, Peuple gobelin, OnDeath | Tes **invocations** explosent en mourant pour **10 dégâts** (tueur + voisins orthogonaux) et déclenchent le don de mana du **Peuple gobelin** s'il est actif (**max 3 fois/combat**). | `CombatSimulator.ResolveDeaths` + `RunCombat.StartBonuses` |
| 4 | **Balancier fou** | Frise d'initiative, `MinimumDelay` | Abaisse ton plancher de délai de **8 à 5 tics**. Chaque fois qu'un allié agit **2 fois sans action ennemie entre-temps**, il gagne **+2 ATQ** jusqu'à la fin du combat (max **+20 ATQ**). | `CombatSimulator.Delay` + `TakeTurn` |
| 5 | **Miroir fendu** | Reflets (`Bis`), `UltimateCombo` | **Bis** (Reflets) fonctionne jusqu'à **4 fois/combat** (+25 % jauge au lieu de 50 %). Si un Ultime a **2 partenaires élémentaires compatibles**, les 2 combinaisons partent (**+75 %** dégâts au total, effets secondaires cumulés). | `CombatSimulator.TakeTurn` + `UltimateCombo.FindCombo` |
| 6 | **Clou de cercueil** | Boucliers | Tant qu'un allié a du **bouclier**, chaque coup direct reçu renvoie **40 % de son bouclier actuel** (arrondi bas, min **3**, max **30**) à l'attaquant avant absorption. | `CombatSimulator.DealDamage` |
| 7 | **Bourse du percepteur** | Économie, Intérêts, Relance | Intérêts : **+1 lueur par tranche de 8** épargnées, plafond **+8** (au lieu de +3 par 10). Contrepartie : chaque **relance** coûte **2 lueurs** tant que tu possèdes ≥ 20 lueurs. | `RunEngine.Income` + `Apply(Reroll)` |
| 8 | **Compas d'arpenteur** | Cases de terrain (`TerrainCell`) | Double les effets numériques des **cases de terrain** occupées par tes unités (`Autel` +40 %, `Source` +4, `Brume` 2 charges, `Pierre runique` **+2 membres**, `Ronces` −4, `Givre` −50 %). Ajoute **1 case Autel ou Pierre runique** de ton côté par combat. | `TerrainCell.Draw` + `RunCombat` + `CombatSimulator` |
| 9 | **Givre d'horloge** | Gel, Étourdissement, Ralentissement | Chaque **Étourdissement**, **Gel** ou **Ralentissement** appliqué à un ennemi inflige **6 dégâts bruts** (ignore armure) et lui retire **10 mana**. `FrostWard` ne dure que **1 action** au lieu de 3. | `CombatSimulator.ApplyEffect` + `LastingEffect.ApplyLasting` |
| 10 | **Cloche des revenants** | Vente, Boutique, Revenants | Vendre une recrue offre **+1 relance gratuite** (max 2/round) et donne **+1 ATQ et +4 PV** (×2 si vendue ★★, max 4 ventes/préparation) au combattant le plus à gauche pour le prochain combat. | `RunEngine.Apply(SellUnit)` + `RunCombat.StartBonuses` |

### 3.2 Dix Objets moteurs équipables *(Armes & Parures, emplacements existants)*

| # | Nom | Empl. | Rareté | Règle et chiffres de départ | Crochet moteur |
|---:|---|---|---|---|---|
| 11 | **Dard d'alambic** | Arme | Commun moteur | Chaque **Offensif** du porteur pose **2 doses de Poison** (3 actions) par cible touchée. Si la cible a déjà ≥ 5 doses, applique aussi **Marque** (+25 %, 2 actions). | `CombatStartModifier.OffensiveExtraEffects` + hook on-hit |
| 12 | **Clochette de rebond** | Parure | Commun moteur | À chaque **mort d'un allié ou d'une invocation alliée**, le porteur gagne **+15 mana** et **+2 ATQ** jusqu'à la fin du combat (max 8 déclenchements). | `CombatSimulator.ResolveDeaths` |
| 13 | **Marteau d'égide** | Arme | Commun moteur | L'**Offensif** ajoute **50 % du bouclier actuel** du porteur (max +30) en dégâts fixes. Tout soin excédentaire sur le porteur devient du **bouclier** (max +40/combat). | `CombatSimulator.DealDamage` + `LastingEffect.Heal` |
| 14 | **Botte de roque** | Parure | Commun moteur | Chaque déplacement en combat (`SwapRows`, `SwapWithCaster`, `Detour`) sur n'importe quel camp réapplique la **case de terrain** d'arrivée à l'unité déplacée et donne **+15 mana et +3 ATQ** au porteur (max 5/combat). | `CombatSimulator.SwapRows` / `SwapWithCaster` / `Detour` |
| 15 | **Cendre vive** | Parure | Rare moteur | La **Brûlure** posée par le porteur **se cumule** (jusqu'à 5 charges, puissance plafonnée à 15) au lieu de s'écraser, et ignore la moitié de l'armure (arrondi bas). | `LastingEffect.ApplyLasting` + `Hurt` |
| 16 | **Rouage de survitesse** | Arme | Rare moteur | Quand le porteur lance son **Ultime**, il gagne **Hâte +30 %** (2 actions) et avance de **4 tics** l'action suivante de son voisin de colonne (plancher respecté). | `CombatSimulator.TakeTurn` |
| 17 | **Prisme d'écho** | Parure | Rare moteur | Quand le porteur **assiste** une Combinaison d'Ultime, il gagne **+20 mana** et duplique l'effet secondaire de la Combinaison sur **1 voisin orthogonal** supplémentaire de la cible. | `UltimateCombo.ResolveCombo` |
| 18 | **Balance dorée** | Parure | Rare moteur | Au tic 0, le porteur gagne **+1 ATQ et +4 PV par tranche de 5 lueurs** possédées (max **+12 ATQ / +48 PV**). Chaque ennemi qu'il achève rapporte **+1 lueur** en fin de combat (max +3). | `RunCombat.StartBonuses` + `ApplyCombatResult` |
| 19 | **Siphon d'encre** | Arme | Rare moteur | **50 %** du mana **volé ou drainé** par le porteur est converti en **dégâts directs** sur la cible (max 30/instance) et en **bouclier** sur le porteur. | `CombatSimulator.ApplyEffect(ManaDrain/ManaSteal)` |
| 20 | **Cachet de cire caméléon** | Parure | Rare moteur | En préparation, le porteur compte **en plus** comme l'**élément** de l'allié dans la même colonne (sinon celui d'Aurun), pour les synergies élémentaires **et** les Combinaisons d'Ultimes. | `RunCombat.BuildCombatSetup` + `UltimateCombo.FindCombo` |

> **Cohérence avec les 6 reliques existantes** : `razolnilas`, `sceau`, `orbe`, `pion_duc`, `plume`, `linceul` restent des **Reliques d'équipement** (portées dans un slot Arme/Parure). Les 10 nouvelles **Reliques d'expédition** constituent un bandeau dédié en haut du HUD (3 à 5 pastilles par run) : zéro conflit avec les 2 emplacements d'unité, zéro migration destructive des sauvegardes existantes.

---

## 4. Comment les offrir : rythme, raretés et « Offrande du Seuil »

### 4.1 Hiérarchie des raretés
1. **Commun classique (7 existants)** : `lame`, `eperon`, `encensoir`, `sablier`, `cotte`, `mantille`, `cadran` — valeur sûre, toujours utiles en complément d'un moteur.
2. **Commun moteur (4 nouveaux)** : `dard`, `clochette`, `marteau_egide`, `botte_roque` — ouvrent ou amplifient une boucle dès l'Acte 1.
3. **Rare moteur (6 nouveaux)** : `cendre_vive`, `rouage`, `prisme_echo`, `balance_doree`, `siphon_encre`, `cachet_cameleon` — pièces maîtresses Acte 2–3, uniques par joueur (pas de doublon dans la Malle).
4. **Relique d'équipement (6 existantes)** : signatures de boss et élites (`razolnilas`…`linceul`).
5. **Relique d'expédition (10 nouvelles)** : passifs de run, uniques sur toute la partie (sans doublon entre les deux joueurs en duo).

### 4.2 Dessiner un build dès l'Acte 1 : « L'Offrande du Seuil » (Round 1)
Au tout début du **Round 1, avant l'ouverture du premier étal** (exactement au même point d'accroche que `pacts/1/{player}` dans `RunEngine.Prepare`), chaque joueur choisit **1 Relique d'expédition parmi 3**.

Règles déterministes pour garantir un choix riche sans « graine morte » :
- **Flux dédié** : `Pcg32(seed, 0).Fork($"starter-relic/p{player}")`, indépendant de la boutique et du Rival.
- **Filtrage par la rotation de la graine (`RunEngine.RotationIds`)** : une relique n'est éligible au tirage du Round 1 que si la rotation de la run contient **au moins 3 recrues compatibles** avec son archétype (ex. `Fiole fêlée` exige ≥ 2 recrues Poison ; `Mèche de suie` ≥ 2 Flamme ; `Miroir fendu` ≥ 3 Reflets). Les reliques universelles (`Bourse du percepteur`, `Balancier fou`, `Compas d'arpenteur`, `Cloche des revenants`) sont toujours éligibles.
- **Trois axes distincts** : le tirage force 3 catégories différentes parmi `{Effets durables, Tempo/Terrain/Contrôle, Économie/Invocations/Combos}` — le joueur a toujours 3 directions de run radicalement différentes devant lui.
- **Mode Découverte (#125)** : désactivé lors des 2 premières runs solo Menace 0 (pour ne pas surcharger le tutoriel), activé automatiquement dès la 3e run ou dès que Découverte est décoché.
- **Duo** : le siège 0 et le siège 1 reçoivent **deux trios disjoints** (6 reliques distinctes sur les 10), ce qui évite toute redondance et encourage la spécialisation complémentaire (« je pars Brûlure, pars sur Reflets ou Économie »).

### 4.3 Cadence d'obtention sur 22 rounds (tous en « Choix de 1 parmi 3 »)

| Moment / Salle | Aujourd'hui | Nouveau comportement (Choix de 1 parmi 3) | Fréquence par run |
|---|---|---|---|
| **Round 1 — Seuil** | Rien (hors Pactes M5) | **1 Relique d'expédition** parmi 3 (filtrée sur la rotation). | 1 garantie |
| **Butin de fenêtre (`LootKind.Window`)** | 3 Communs classiques | **2 Communs classiques + 1 Commun moteur** (Acte 1) ; **1 Commun + 1 Commun moteur + 1 Rare moteur** (Actes 2–3). | 4 à 5 par run |
| **Salle Trésor (`RoomKind.Treasure`)** | 1 Commun aléatoire sans choix | **Choix de 1 parmi 3** : Acte 1 = 2 Communs moteurs + 1 Rare moteur ; Actes 2–3 = 1 Commun moteur + 1 Rare moteur + **1 Relique d'expédition**. | 0 à 3 (selon chemin) |
| **Salle Marchand (`RoomKind.Merchant`)** | 1 Commun fixe à 2 lueurs | **Étal de 3 offres visibles** (achat libre de 0 à 3) : 1 Commun moteur (**4 lueurs**), 1 Rare moteur (**7 lueurs**), 1 Relique d'expédition (**12 lueurs**, max 1 achetée par acte). | 0 à 4 (selon chemin) |
| **Élites de carte (hors calendrier)** | Prime d'audace seule | Ajoute un **choix de 1 parmi 3** (2 Communs moteurs + 1 Rare moteur). | 0 à 3 (risque/récompense) |
| **Élites fixes (`R6`, `R13`, `R20`)** | 3 Reliques d'équipement / Communs | Conserve les Reliques d'équipement + complète systématiquement les créneaux libres avec des **Rares moteurs** au lieu de Communs classiques. | 3 |
| **Mini-boss (`R7`, `R14`) — Grande Halte** | 1 Relique signature (`pion_duc`, `plume`) | Conserve le butin de Relique d'équipement **et** ajoute un **choix de 1 Relique d'expédition parmi 3**. | 2 garanties |
| **Événements Mystère (`biblio.grimoire`, `crypte.forge`, `duo.urne`)** | Pool de 3 reliques vite épuisé | Piochent en priorité dans les **Rares moteurs** non possédés si les Reliques d'équipement libres sont épuisées. | 0 à 2 |

**Budget total visé sur une run gagnante de 22 rounds** : **3 à 5 Reliques d'expédition** (R1 + R7 + R14 + 0–2 en Trésor/Marchand) et **5 à 8 objets équipés** (dont 2 à 4 moteurs). C'est suffisant pour monter un vrai combo cassé dès le round 8–10, tout en gardant un HUD propre et un vrai choix de chemin sur `ManorMap` (aller chercher le Trésor ou garder 12 lueurs pour le Marchand).

---

## 5. Garde-fous et protocole de simulation (`BalanceReport`)

### 5.1 Ce qu'on laisse casser vs ce qui doit tenir

| Zone du jeu | Verdict | Raison et garde-fou concret |
|---|---|---|
| **Combats ordinaires Actes 1–2 (R2–R5, R8–R12)** | **Permis de casser** | C'est là que le joueur doit ressentir la puissance de son combo : nettoyer un salon en 70 tics sur une chaîne de Brûlure/Poison ou voir `Thierry` attaquer 5 fois d'affilée crée la dopamine recherchée. |
| **Économie en milieu de run** | **Permis de casser** | Rouler sur l'or avec `Bourse du percepteur` ou vendre en boucle avec `Cloche des revenants` doit permettre de forcer une ou deux ★★★ en solo. |
| **Boucles infinies & crashs déterministes** | **Interdit (dur)** | Plancher absolu de délai à **5 tics** ; profondeur maximale de réactions en cascade `MaxChainDepth = 16` par action dans `CombatSimulator` ; **tous** les déclencheurs réactifs ont un compteur maximal explicite par combat (`Sifflet` : 3, `Miroir fendu` : 4, `Botte de roque` : 5, `Clochette` : 8) ; zéro récursion sur un effet issu de la même relique. |
| **Boss et Mini-boss (`R7`, `R14`, `R22`)** | **Doit tenir** | 1) Les dégâts **indirects issus d'une Relique d'expédition** (détonation de `Fiole fêlée`, renvoi de `Clou de cercueil`, explosion de `Sifflet`, brûlure de contrôle de `Givre d'horloge`) sont plafonnés à **15 % des PV max du boss par déclenchement** (jamais de one-shot d'Orsolf à 680 PV sur une cascade). 2) Les 2 phases d'Orsolf (`OnDeath` → `Orsolf, l'Ombre libérée`) et d'Orélie/Chandelier-mère constituent une rupture naturelle d'états durables. |
| **Menace 4–5** | **Doit rester exigeant** | Les moteurs doivent offrir une **voie de victoire par compétence** là où le bot plafonnait à 3,4–5,0 % (#121), mais sans transformer la Menace 5 en promenade : cible **15–25 %** pour un bot spécialisé, **30–45 %** pour un humain averti. |
| **Coop Duo (#126)** | **Doit rester équilibré** | 1) Chaque Relique d'expédition est **unique sur la run** (tirage disjoint entre siège 0 et siège 1). 2) Une relique n'affecte que **les unités de son propriétaire** (`Owner(unit) == relicOwner`), sauf les reliques de Combinaison (`Miroir fendu`) qui n'ajoutent qu'une seule Assistance supplémentaire par Ultime. 3) L'entretien duo des ★★★ (`UpkeepCost = 3`) et les PV boss ×160 % restent intacts. |

### 5.2 Comment le mesurer avec `BalanceReport` (`BalanceReport.cs` & `RunSimulation.cs`)

Pour éviter que les moteurs ne créent une seule relique dominante ou ne détruisent la courbe, on étend `RunSimulation.BalanceReport` sans toucher au témoin existant :

1. **Conserver le témoin historique** : un paramètre `bool enableRelics = false` garde exactement la référence Menace 0 à **426/1 000** (non-régression).
2. **Ajouter un bot `Bot.Archetype` (spécialiste)** dans `RunSimulation.cs` :
   - Le bot `Raisonnable` actuel choisit toujours `slot 0` sur le butin et achète sans lire ses reliques — il ne peut pas tester la puissance réelle d'un build cassé.
   - `Bot.Archetype` choisit sa Relique de départ, pondère ses achats en boutique selon la **table d'affinités de sa relique** (ex. +50 % de score sur les recrues Flamme/Abyssal avec `Mèche de suie`, épargne jusqu'à 32–40 lueurs avec `Bourse du percepteur`, privilégie les salles Trésor/Marchand sur `ManorMap`) et équipe ses objets moteurs sur le porteur le plus synergique.
3. **Nouvelles sections dans `Builds/balance-report.txt`** (sur les 1 000 graines 1–1 000 en solo et 1 201–2 200 en duo) :
   - **Victoires par Relique de départ** (10 lignes, Menace 0 et Menace 4–5).
   - **Diversité effective des compositions gagnantes** : `N_eff = Victoires² / Σ(effectif_signature²)` (déjà utilisé en #093).
   - **Durée des combats en tics (p10 / médiane / p90)** séparée entre *combats ordinaires Acte 2* et *boss R14 / R22*.
   - **Déclenchements et dégâts attribués** par Relique d'expédition et Objet moteur (détecte les effets morts ou hors-borne).
4. **Seuils d'acceptation automatisés (NUnit EditMode)** :

| Indicateur (`Bot.Archetype`, 1 000 graines) | Borne cible | Alerte / Action |
|---|---|---|
| Victoires solo **Menace 0** (global) | **48 % – 60 %** | > 65 % : trop facile, réduire les chiffres de base de 15–20 %. |
| Écart par **Relique de départ** (Menace 0) | **±12 pts** max autour de la moyenne | > +15 pts : relique trop forte sur toutes les graines ; < −12 pts : renforcer ou assouplir sa condition. |
| Victoires solo **Menace 4 / Menace 5** | **18–30 % / 12–22 %** | > 35 % en M5 : boss finaux cassés ; < 8 % : moteurs trop faibles en fin de run. |
| Victoires **Duo libre** (Menace 0, 1 201–2 200) | **45 % – 60 %** (écart solo ≤ 10 pts) | Vérifier qu'aucune paire de reliques en duo ne dépasse **75 %**. |
| Diversité effective `N_eff` à R22 | **≥ 140** (vs ~98 en #093) | < 120 : une seule famille domine encore malgré les reliques. |
| Durée médiane **R14 / R22** | **140 – 280 tics** | < 80 tics : boss fondu (abaisser le plafond boss de 15 % à 10 %). > 340 : mur du Silence. |
| Stabilité & déterminisme | **0 exception**, `MaxChainDepth` jamais dépassé en boucle, 2 exécutions = même SHA-256 | Bloquant avant fusion. |

---

## 6. Les 2 lots de code à réaliser en premier

Découpage pensé pour livrer un **gain de fun immédiat dès le Lot 1** tout en gardant chaque tranche testable isolément hors Unity (`.NET` + `BalanceReport`) et sous Unity (`EditMode` + `PrototypeShots`).

### Lot 1 — Reliques d'expédition, Offrande du Seuil (R1) et 6 moteurs piliers
**Objectif** : dès le Round 1 et après chaque mini-boss (R7, R14), chaque run prend une direction radicale et jouissive grâce à 6 reliques d'expédition couvrant 6 styles de jeu distincts.

| Sous-tâche | Fichiers principaux | Travail concret |
|---|---|---|
| **1A. Modèle & Sauvegarde v12** | `Gameplay/Run/ExpeditionRelics.cs` *(nouveau)*, `RunState.cs`, `RunEngine.cs` | Créer `enum ExpeditionRelic` (les 6 premières : `SootFuse` Mèche de suie, `CrackedVial` Fiole fêlée, `GromvirWhistle` Sifflet de Gromvir, `MadPendulum` Balancier fou, `SplitMirror` Miroir fendu, `CollectorPurse` Bourse du percepteur). Ajouter `PlayerState.ExpeditionRelics` (`List<ExpeditionRelic>`) et `PlayerState.RelicChoices` (`ExpeditionRelic[]`), commande `CommandKind.ChooseExpeditionRelic`, et migration propre `CurrentVersion = 11 → 12` (v11 chargée avec liste vide). |
| **1B. Tirage filtré R1 & Grandes Haltes** | `RunEngine.cs`, `RunCombat.cs` | Au R1 (hors mode Découverte), après `Rotate(state)`, tirer 3 reliques distinctes (disjointes entre joueurs en duo) sur le flux `starter-relic/p{id}`, filtrées par compatibilité avec `RotationIds`. Réutiliser le même portail de choix en `ApplyCombatResult` après victoire contre R7 et R14. |
| **1C. Hooks moteur de combat** | `CombatSetup.cs`, `CombatSimulator.cs`, `LastingEffect.cs`, `UltimateCombo.cs`, `RunCombat.cs` | Passer `ExpeditionRelic[][] Relics` dans `CombatSetup` (par propriétaire) + constante `MaxChainDepth = 16` + plafond 15 % PV max sur les dégâts indirects contre les boss. Implémenter les 6 règles (`Mèche de suie`, `Fiole fêlée`, `Sifflet de Gromvir`, `Balancier fou`, `Miroir fendu`, `Bourse du percepteur`). |
| **1D. Interface minimale & Lockstep** | `UI/PrototypeRelics.cs`, `UI/PrototypeTheme.cs`, `Network/LockstepPeer.cs` | Afficher le choix de 3 reliques au R1 et après R7/R14 (réutilise la fenêtre de choix de cartes existante avec résumé en 1 phrase + familles recommandées) et les pastilles des reliques d'expédition actives dans le bandeau haut (clic droit / survol = infobulle). Transmettre `ChooseExpeditionRelic` en lockstep. |
| **1E. Tests & `BalanceReport` v1** | `Tests/EditMode/Gameplay/Run/ExpeditionRelicTests.cs` *(nouveau)*, `BalanceReport.cs`, `RunSimulation.cs` | Tests unitaires des 6 reliques (dont propagation en chaîne, détonation > 10 doses, plafond 3 invocations gobelines, plancher 5 tics, double Assistance, intérêts 1/8 + relance à 2, reprise v11→v12, déterminisme duo). Ajouter `Bot.Archetype` et les lignes « Victoires par relique de départ » dans `BalanceReport`. |

**Critère de fin du Lot 1** : 100 % tests EditMode verts, témoin sans relique inchangé à `426/1 000`, et les 6 reliques actives dans la plage `45–62 %` en Menace 0 solo avec un écart inter-reliques ≤ 15 pts.

---

### Lot 2 — Objets moteurs (10), Trésor/Marchand à choix de 3 et 4 dernières Reliques
**Objectif** : rendre les salles **Trésor**, **Marchand** et **Élites de carte** aussi excitantes que les combats, et compléter les 9 archétypes de builds avec les 10 objets moteurs équipables et les 4 dernières reliques d'expédition.

| Sous-tâche | Fichiers principaux | Travail concret |
|---|---|---|
| **2A. Architecture événementielle des objets** | `Gameplay/Run/Items.cs`, `Gameplay/Combat/CombatUnit.cs`, `CombatStartModifier.cs` | Étendre `ItemRarity` (`Common`, `CommonEngine`, `RareEngine`, `Relic`, `Starter`) et ajouter un champ `ItemRule Rule` (enum paramétrique propre plutôt qu'une forêt de booléens) dans `ItemEffects`. Déclarer les **10 nouveaux objets moteurs** (§3.2) dans `ManorItems.All` et les `ItemData` correspondants dans `PrototypeGenerator.cs`. |
| **2B. Implémentation des 10 objets + 4 reliques** | `CombatSimulator.cs`, `LastingEffect.cs`, `UltimateCombo.cs`, `TerrainCell.cs`, `RunCombat.cs`, `RunEngine.cs` | Coder les 10 `ItemRule` (`Dard d'alambic`, `Clochette de rebond`, `Marteau d'égide`, `Botte de roque`, `Cendre vive`, `Rouage de survitesse`, `Prisme d'écho`, `Balance dorée`, `Siphon d'encre`, `Cachet de cire caméléon`) et les 4 dernières `ExpeditionRelic` (`Clou de cercueil`, `Compas d'arpenteur`, `Givre d'horloge`, `Cloche des revenants`). |
| **2C. Refonte Trésor, Marchand & Élites de carte** | `RunTicket.cs`, `RunItems.cs`, `RunState.cs`, `RunEngine.cs`, `Mysteries.cs` | Remplacer `RoomItem` (1 commun sans choix) par un **choix de 1 parmi 3** sur `RoomKind.Treasure` (réutilise `PlayerState.Loot` / `ChooseLoot`) et un **étal de 3 offres à prix distincts** (`4 / 7 / 12` lueurs) sur `RoomKind.Merchant` (nouvelle commande `BuyMerchantSlot`). Ajouter un butin choix-de-3 sur les Élites hors calendrier et brancher les `RareEngine` en repli sur `biblio.grimoire`, `crypte.forge` et `duo.urne`. |
| **2D. Interface Marchand / Trésor / Aperçu** | `UI/PrototypeRelics.cs`, `UI/PrototypeMap.cs`, `UI/PrototypeBoard.cs` | Afficher les 3 offres du Marchand avec leurs prix (et achat individuel), l'icône de rareté « Moteur » sur la Malle/pastilles, et la prévisualisation de l'élément emprunté par `Cachet de cire caméléon` sur la fiche d'unité et les chaînes de Combinaisons. |
| **2E. Calibration complète Menace 0–5 & Duo** | `BalanceReport.cs`, `RunSimulation.cs`, `docs/BALANCE.md` | Lancer la campagne complète (1 000 graines solo Menace 0–5 + 1 000 graines duo 1 201–2 200), vérifier tous les seuils du §5.2 (`N_eff ≥ 140`, durée boss `140–280 tics`, Menace 4–5 `12–30 %`, duo `45–60 %`), consigner les chiffres finaux dans `docs/BALANCE.md` et mettre à jour `PrototypeShots.cs` (captures du choix de départ, du Marchand 3 offres et d'une cascade en combat). |

**Critère de fin du Lot 2** : les 9 archétypes sont jouables et mesurables de bout en bout, chaque salle de `ManorMap` porte un vrai choix de build, et les garde-fous de Menace 4–5, de boss finaux et de duo passent tous les tests EditMode.
