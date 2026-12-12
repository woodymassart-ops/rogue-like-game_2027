# Équipements des personnages : proposition de design

Auteur : agent `game-designer`. Date : 2026-12-12. Statut : **proposition**. Woody tranche ; les décisions retenues iront ensuite dans `docs/DECISIONS.md` et les tâches dans `TASKS.md` (ce document ne modifie ni l'un ni l'autre, ni le code).
Point de départ : Woody, « Je pense que tout un système d'équipements sur les persos serait intéressant. »

Sources lues : `AGENTS.md`, `.claude/skills/rpg/SKILL.md` (pile de modificateurs, retrait par source, règle « un seul PV courant » à l'équipement), `docs/GDD.md` (§4.3, §5.1, §5.2, §5.4, §6.4, §7), `docs/BALANCE.md` (§1.3, §1.4, §1.6, §2.2, §2.3), `docs/DECISIONS.md`, `docs/design/atelier-2026-12-12.md` (Éveils, frise prévisionnelle), et le code existant : `RelicData.cs`, `PrototypeRelics.cs`, `RunState.cs` (`Relic`, `RelicBearerId`, `ChooseRelic`, `EquipRelic`), `RunCombat.StartBonuses`, `RunBoard.Receive`, `RunEngine` (`GiveUnit`).

Rappel des règles du projet : aucun nom ni contenu de Warcraft, Final Fantasy ou Tolkien ; tout est **déterministe** (un choix du joueur = une commande ; pas de hasard en combat ; **entiers uniquement**, durées en tics) ; les **chiffres** reviennent au `balance-designer` (ici, seulement des ordres de grandeur, signalés « à chiffrer »).

---

## 0. En bref

| Sujet | Proposition |
|---|---|
| Emplacements | **2 par unité** : une **Arme** (outil, arme, focus) et une **Parure** (vêtement, talisman). Les héros aussi. |
| Origine | **Butin annoncé** (élite, gardien, grande halte, quelques rounds marqués) ; plus tard un **Colporteur** (boutique d'objets, rare). Jamais dans l'étal des unités. |
| Combinaison | **Oui, mais simple et en 2 temps** : d'abord des objets complets (tranche 0.8) ; ensuite 4 **Fragments** qui se combinent 2 à 2 en 10 objets (aucune matrice à la TFT). |
| Originalité | La moitié des objets jouent sur la **frise d'initiative** (agir plus tôt, cadence, Ultime sans rallonge, priorité d'égalité), et la **frise prévisionnelle** montre l'effet **avant** de valider. |
| Reliques | **Fusion** : une relique devient simplement un objet de rareté « Relique » (unique par run, butin d'élite et de gardien). Un seul concept pour le joueur. |
| Vente, fusion, relais | Les objets **ne sont jamais perdus** : ils reviennent à la **Malle** (inventaire du joueur) ou suivent l'unité. |
| Coop | Malle **personnelle**, **don d'objet** à l'allié, butin à **offres séparées** (pas de dispute). |

---

## 1. Les références du genre

### 1.1 Ce que font les autres

| Jeu | Système d'équipement | Ce qui marche | Ce qui gêne |
|---|---|---|---|
| **Teamfight Tactics** | 8 composants de base ; 2 composants forment un objet complet (36 recettes) ; 3 objets par unité ; composants distribués par des rounds de butin et un carrousel ; objets « emblèmes » qui ajoutent une synergie ; l'objet d'une unité vendue revient sur le banc | Le **plaisir de la recette** (« j'ai une Lame et un Arc, je sais ce que je vise ») ; le choix du porteur est la vraie décision ; les emblèmes relient objets et synergies | **Matrice illisible** pour un débutant (36 recettes à connaître par cœur) ; beaucoup d'objets sont des **blocs de statistiques** sans effet à raconter ; le hasard des composants fait gagner ou perdre des parties |
| **The Bazaar** | Les objets *sont* l'équipe ; ils ont un temps de recharge ; effets d'accélération, de ralentissement et de gel **sur les objets des autres** ; enchantements qui changent un objet | L'**effet de temps** comme levier central ; chaque objet raconte une règle | Le plateau d'objets et le système de combos sont très denses pour de l'écran de téléphone |
| **Slay the Spire / roguelites à reliques** | Reliques **globales** de run (effet passif d'équipe), obtenues sur élites et boss, jamais achetées au hasard | Le **butin d'élite a du poids** ; la relique change la façon de jouer toute la run | Pas de choix de porteur : l'objet ne se « place » pas |
| **Darkest Dungeon** | 2 emplacements de bibelots par héros, avec des effets à **contrepartie** (bonus et malus) | **2 emplacements** suffisent à créer des dilemmes ; l'ambiance gothique des bibelots est excellente | Les malus cachés frustrent ; ici tout doit se voir en préparation |
| **Super Auto Pets** | **1 objet par bête**, simple, lisible sur mobile | La lisibilité, l'absence de gestion d'inventaire | Peu de profondeur ; un seul objet réduit le choix |
| **Auto Chess (Dota)** | Objets déposés par des rounds PvE, composants fusionnables, 3 emplacements | Les rounds de butin créent un rythme (« le round où je gagne un objet ») | Même matrice de recettes que TFT |

### 1.2 Ce qu'on retient, ce qu'on évite, ce qu'on ne copie pas

| | Décision | Pourquoi (intention de jeu) |
|---|---|---|
| **On retient** | Le choix du **porteur** comme décision principale d'un objet ; la **fusion de composants** en deux temps (collecter, puis décider) ; le retour de l'objet à l'inventaire à la vente (rien n'est perdu par erreur) ; l'**objet d'élite** qui a du poids | Le joueur adore « j'ai de quoi faire X, je cherche le porteur ». |
| **On retient** (The Bazaar) | L'objet qui agit sur le **temps** | C'est exactement notre frise d'initiative. Aucun auto-battler à rangs ne le fait. |
| **On retient** (Darkest Dungeon) | **2 emplacements** et l'ambiance gothique | Assez pour des dilemmes, assez peu pour être lisible à l'écran (cases de 48 à 64 px logiques) et au toucher. |
| **On évite** | La matrice de 36 recettes ; les objets « +X statistiques » purs ; le hasard des composants ; les malus cachés | Notre pilier : *préparer, puis regarder*. Tout doit être prévisible avant le combat. |
| **On ne copie pas** | Les noms et recettes de TFT ; le carrousel ; les « 3 objets » de TFT ; les objets d'une licence tierce | Originalité et règles du projet (aucun nom d'une autre licence). |

---

## 2. Proposition adaptée à notre jeu

### 2.1 Les emplacements

| Option | Description | Pour | Contre |
|---|---|---|---|
| A. 1 emplacement | Un objet par unité (à la Super Auto Pets) | Très lisible ; mobile idéal | Peu de choix ; ne justifie pas « tout un système » |
| **B. 2 emplacements typés** (recommandée) | **Arme** + **Parure** | Dilemmes réels (qui prend le tempo, qui prend la défense) ; chaque objet a une place évidente ; 2 pastilles tiennent dans une case | Il faut classer chaque objet (une règle de plus) |
| C. 3 emplacements libres (GDD §6.4 actuel) | Comme TFT | Plus de combinaisons | Illisible sur une case de 48 px ; un plateau de 6 unités = 18 objets pour une run de 20 rounds, soit trop d'objets à distribuer et à comprendre |

**Recommandation : B. Écart assumé avec le GDD §6.4 et BALANCE §2.3 (« jusqu'à 3 objets »)** : à valider par Woody (question 1).

| Règle | Détail | Pourquoi |
|---|---|---|
| **Arme** | Outils, armes, focus : le plus souvent un effet **actif** (attaque, cadence, mana) | Un emplacement « je veux que mon unité fasse mieux ce qu'elle fait » |
| **Parure** | Vêtements, talismans : plus souvent **défensif, réactif ou de temps** | Un emplacement « je veux que mon unité tienne ou joue mieux la durée » |
| **Doublon interdit** | Une unité ne porte **pas deux fois le même objet** | Évite l'empilement dégénéré (deux Sabliers) sans règle de plafond compliquée |
| **Héros** | Ils portent aussi 2 objets. La **Broche du Faucon doré** d'Auron (aucun bonus) occupe sa Parure au départ ; il peut l'ôter. *Lien d'essence* marche avec **n'importe quel** objet équipé | Garde BALANCE §2.2 intact |
| **Invocations** | Pas d'emplacement, sauf l'**Objet animé** qui hérite de l'objet (§2.6) | Les invocations restent des petites unités simples |
| **Équiper / ôter** | Seulement en **préparation**, **gratuit**, déplaçable à volonté (BALANCE §2.3) ; **verrouillé pendant le combat** | Souplesse ; le combat reste une simulation pure |
| **Ordre de calcul** | Base → **étoiles** (×2 / ×4) → **Éveil** → **objets** → **synergies de départ** | Même grammaire que les Éveils (montants ajoutés après les multiplicateurs). Les objets **ne sont pas multipliés par les étoiles** : un objet aide donc plus une unité ★ qu'une ★★★, ce qui rattrape un joueur en retard |
| **Pile de modificateurs** | Chaque objet pose des modificateurs marqués de **son identifiant d'instance** ; on retire **par source**, jamais par valeur. À l'équipement, les PV courants gardent la **valeur absolue** (bornée) | Évite les bugs classiques du skill `rpg` : stats fausses après déséquipement, soin gratuit à chaque échange. Test à écrire : équiper puis ôter chaque objet doit redonner **exactement** les valeurs d'origine |

### 2.2 Comment on obtient les objets

| Source | Ce qu'elle donne | Quand | Pourquoi |
|---|---|---|---|
| **Élite et gardien** | **1 objet parmi 3**, de rareté Relique ou Objet (selon la source). Pour l'élite, les 3 offres sont **liées au monde** (Manoir : objets des Haukke) | Fin du combat d'élite / de gardien (déjà en place pour les reliques) | Le butin d'élite doit peser (leçon de Slay the Spire). L'objet que portait l'ennemi dans l'aperçu fait partie des 3 : on gagne ce qu'on a vu |
| **Grande halte** | Une des 3 récompenses rares peut être « objet » (GDD §3.1) | Après chaque gardien | Le joueur choisit entre objet, soin du Voile, talent : un vrai dilemme |
| **Butin de round annoncé** | 1 **Fragment** (phase 2) ou 1 objet commun | Certains rounds, **marqués dans l'aperçu ennemi** (« Butin : Sable »), tirés de la graine au début de la run | On sait ce qu'on gagne et quand : décision de préparation, pas de loterie après coup |
| **Colporteur** (phase 2) | 3 Fragments ou objets communs à acheter en lueurs | Tous les 3-4 rounds, ou à la grande halte | Permet de **dépenser** des lueurs sur un objet visé, et fait le lien avec l'économie (concurrence avec la boutique d'unités) |
| **Boutique d'unités** | **Rien** | | On garde l'étal pour les unités (lisibilité, GDD §6.4 : « pas en boutique au prototype ») |

**Cadence visée (à chiffrer)** : une run de 20 rounds donne environ **8 à 10 objets** pour 12 emplacements possibles (6 unités × 2). Il en manque toujours quelques-uns : choisir qui porte quoi reste un vrai choix. Au prototype de 7 rounds, il n'y a qu'une élite et un gardien : pour **tester** l'équipement, prévoir un butin au round 3 et deux Fragments de départ (à décider par le `balance-designer`).

**Coop** : chaque joueur reçoit **sa propre offre** de 3 (tirée sans doublon dans le pool de la run : une Relique n'est jamais proposée aux deux).

### 2.3 Combiner ou non ?

| Option | Description | Pour | Contre |
|---|---|---|---|
| A. Objets complets seulement | Aucun composant | Le plus simple à livrer et à comprendre | Pas de décision « collecter vers un but » ; peu d'objets pour une run longue |
| B. Matrice à la TFT | 8 composants, 36 recettes | Très riche | Illisible, 36 icônes, 36 descriptions : hors de portée de l'équipe et du joueur débutant |
| **C. Fragments réduits** (recommandée) | **4 Fragments** (Croc, Écaille, Braise, Sable) ; 2 Fragments quelconques donnent **1 objet** : 4 paires identiques + 6 paires croisées = **10 objets** | Un petit tableau 4×4 qu'on apprend en deux rounds ; l'envie « il me manque du Sable » ; 10 objets au lieu de 36 | Demande une petite fenêtre d'**Établi** |

**Recommandation : C, livrée en deux temps** (question 2).
- **Phase 1** : objets complets seulement (A). On valide l'équipement, les effets de frise et l'UI sans la complexité de la fusion.
- **Phase 2** : on ajoute les Fragments, l'Établi et le Colporteur.

| Règle de l'Établi (phase 2) | Pourquoi |
|---|---|
| Les Fragments **ne s'équipent pas** : ils restent dans la **Malle** | Évite de gérer un objet qui change d'emplacement en fusionnant ; un Fragment est un ingrédient, pas un objet |
| La fusion se fait **dans la Malle** : on glisse un Fragment sur un autre ; un **aperçu** montre l'objet obtenu, puis on confirme (**irréversible**) | Décision claire, pas d'erreur de glissement |
| **La recette est toujours affichée** sur le Fragment (« + Croc = Fer de veneur ») | Personne n'apprend 10 recettes par cœur |
| Les objets de **Relique** ne se fabriquent pas : butin d'élite et de gardien seulement | Garde leur rôle d'événement |

### 2.4 Interactions avec les Éveils et les synergies

**Éveils** : les objets parlent le même langage de **mots-clés** que les Éveils (Offensif, Défensif, Ultime, Mana, Tempo). Les objets sont donc compatibles avec n'importe quel Éveil, et certains mariages sont des « bonnes surprises » à découvrir (jamais une obligation).

| Éveil existant (`PrototypeAwakenings`) | Objet | Interaction |
|---|---|---|
| *Hache folle* (Brok : frappe aussi un voisin) | *Fer de veneur* (+Atq) | Le bonus d'attaque s'applique à **chaque** cible touchée |
| *Tête de mule* (Brok : Défensif une 2e fois) | *Reliquaire de cendre* (le Défensif rend du mana) | Chaque déclenchement rend du mana ; borné par le nombre de charges |
| *Le paresseux* (Thierry : +20 mana au départ) | *Encensoir des veilles* (+30 mana au départ) | **Garde-fou** : le mana de départ total est plafonné à `mana max − 10` (une Ultime ne part jamais au premier tour). Sans cette règle, Thierry (mana max 50) lancerait son Ultime immédiatement |
| Ultime transcendée (★★★) | *Cadran de minuit* (Ultime sans rallonge) | Une ★★★ qui relance son Ultime vite : très forte, c'est voulu (récompense d'un exploit rare). À simuler |

**Synergies** (comptées sur tout le plateau commun, une unité compte une fois) :

| Synergie | Interaction avec les objets | Pourquoi |
|---|---|---|
| **Nains** | Pour un porteur nain : les bonus **chiffrés** de ses objets (Atq, PV, mana) sont augmentés de 50 % (arrondi bas). **Jamais** les effets de tempo | Concrétise GDD §5.2 (« objets plus efficaces ») sans casser la frise |
| **Terre / Néant / Peuple gobelin** | Aucune règle spéciale : les bonus de départ s'ajoutent (après les objets) | Pas de cas particulier à apprendre |
| **Cachets** (objets-emblèmes, phase 3) | Un *Cachet de suie* fait compter le porteur **comme Néant en plus** de son élément, pour les synergies de ce type seulement | C'est le « emblème » de TFT : relie objets et synergies. Une unité compte toujours **une fois** par synergie : inutile sur une unité déjà Néant (l'interface l'indique) |
| **Auron** (passif) | « Les unités qui portent un objet gagnent +20 mana au départ » : **une seule fois** par unité, quel que soit le nombre d'objets | Évite que 2 objets donnent +40 |
| **Auron** (*Lien d'essence*) | L'Objet animé hérite des **bonus chiffrés fixes** de l'objet animé (pas de ses effets de tempo ou de réaction) | Le plafond d'Auron reste maîtrisé |
| **Peikko** | Idée à tester plus tard : à la grande halte, Peikko peut **recombiner** un objet commun en un autre (même emplacement) | Donne un rôle de « bricoleur » au héros sans toucher aux règles d'Auron |

### 2.5 Règles de plafonnement du tempo

Les objets de frise sont notre originalité, donc notre risque d'équilibre.

| Règle | Pourquoi |
|---|---|
| Les durées se donnent en **tics entiers** (vitesses 3 à 6 : délais 40, 30, 24, 20 ; BALANCE §1.3) | Reste calculable à la main |
| **Plancher d'attente** : une attente ne descend jamais sous **8 tics** (chiffre à valider) | Pas d'unité qui agirait presque à chaque tic |
| Plusieurs réductions d'une même unité **s'additionnent** puis sont bornées par le plancher ; jamais de multiplication | Règle d'addition du skill `rpg` ; pas d'explosion tardive |
| Le **premier tour avancé** ne peut pas dépasser la moitié du délai | Même un Sablier ne fait pas agir une unité avant le tic 0 |
| Un objet de tempo est **toujours marqué** sur la frise (petit sablier) | Le joueur voit *pourquoi* une unité agit tôt |

### 2.6 Vente, fusion, relais, Malle

| Événement | Règle | Pourquoi |
|---|---|---|
| **Malle** | Inventaire **personnel** de **6 emplacements** (à chiffrer). Plein : il faut équiper ou **abandonner** un objet pour en recevoir un | Force à décider ; limite la complexité d'écran |
| **Vente d'une unité** | Ses objets retournent à la **Malle** (si pleine : le joueur choisit lequel garder avant la vente ; la fenêtre de confirmation de vente l'indique) | Une erreur de vente ne détruit jamais un objet de relique |
| **Fusion de 3 unités** | Le **survivant** garde ses objets. Les objets des deux autres copies remplissent ses emplacements libres (ordre : Arme puis Parure, puis identifiant d'instance) ; le reste va à la Malle | Aucun objet perdu ; ordre fixe, donc identique sur les deux machines (coop). Reprend « la fusion conserve les objets (dans la limite des emplacements) » du GDD §5.4 |
| **Doublon à la fusion** | Si un objet déjà porté serait dupliqué, la copie va à la Malle | Règle « pas de doublon » respectée |
| **Don d'unité (relais)** | L'unité garde ses objets chez l'allié : ils sont un cadeau. L'allié les voit | Le don est un moment de coop (« je t'ai trouvé ton troisième Raider, et il a un Fer de veneur ») |
| **Objet de relique** | **Jamais vendu** pour des lueurs ; on peut l'**abandonner** (aucun gain) | Pas de boucle d'argent ; une relique n'est pas une monnaie |
| **Héros** | Ne se vend pas ; ses objets se déplacent librement | |

### 2.7 La coop : donner un objet à son allié

| Règle | Détail | Pourquoi |
|---|---|---|
| **Don d'objet** | Pendant la préparation, un joueur peut **donner un objet de sa Malle** à son allié (commande), tant que l'allié n'est pas **Prêt** (même garde que les lueurs et les unités, `RunEngine`) | Cohérent avec « un objet peut être donné » (GDD §7.1) |
| **Gratuit** | Aucun coût | Le don est une joie de coop, pas une transaction |
| **Malle personnelle** | Chaque joueur voit la Malle de l'autre en lecture seule | Se coordonner (« tu as du Sable ? ») sans exposer d'action cachée |
| **Équipement** | Seul le propriétaire de l'unité équipe ses objets | Responsabilité claire (GDD §7.1) |
| **Signal** | Le ping existant (GDD §7.4) peut viser un objet de la Malle : « donne-le à Peikko » | Communication sans chat |
| **Butin** | Offres séparées, sans doublon de Relique | Aucun conflit de choix, aucune attente de l'autre |

### 2.8 Lien avec les reliques actuelles

| Option | Description | Pour | Contre |
|---|---|---|---|
| **A. Fusion** (recommandée) | La relique est un **objet de rareté Relique** : même emplacement, même interface, même moteur. Unique par run, butin d'élite et de gardien | Un seul concept ; moins de code (le code d'aujourd'hui est déjà un objet porté par une unité) ; le butin d'élite reste spécial par sa rareté | Les reliques d'aujourd'hui sont de simples « +X » : il faut leur donner un effet distinctif pour mériter leur rareté |
| B. Distinction nette | Les objets s'équipent sur les unités ; les reliques deviennent des **passifs d'expédition** (effet pour toute l'équipe, sans porteur), à la Slay the Spire | Deux couches distinctes ; la relique redevient « un effet de run » | Deux systèmes à enseigner ; le prototype perd la décision « qui porte la relique ? » qui plaît dans le playtest |
| C. Les deux | Objets sur les unités **et** reliques d'équipe | Le plus riche | Périmètre trop grand pour la tranche actuelle |

**Recommandation : A pour la 0.8**, avec la possibilité de B plus tard sous un autre nom (« bannières d'expédition ») si Woody veut une couche d'effets d'équipe (question 3).

**Migration du code existant** (à titre d'information pour le `gameplay-programmer`, rien n'est modifié ici) : `Relic` (enum de 3 valeurs) → identifiants d'objets dans les données ; `PlayerState.RelicBearerId` et `PlayerState.Relics` → `RunUnit.Items` (2 emplacements) + `PlayerState.Chest` (Malle) ; `CommandKind.ChooseRelic` / `EquipRelic` → `ChooseLoot`, `EquipItem`, `UnequipItem`, `GiveItem` ; `RunCombat.StartBonuses` (bonus écrits en dur par relique) → lecture des modificateurs d'objet ; `RunBoard.Receive` (suit `RelicBearerId` à la fusion) → règle de fusion du §2.6 ; `RelicData` → `ItemData` (emplacement, rareté, effets paramétriques, composants) ; `PrototypeRelics.cs` → écran de butin. Les sauvegardes existantes doivent migrer (champ de version à incrémenter).

---

## 3. Première liste d'objets

Format des effets : valeurs en **ordre de grandeur** (échelle des unités : PV 30 à 90, attaque 3 à 10, mana max 50 à 70). Tout est déterministe et entier. « **à chiffrer** » : le `balance-designer` fixe les nombres. Noms provisoires, à relire avec le `narrative-designer` (univers gothique, Manoir des Haukke). **Frag.** = recette de la phase 2 (C = Croc, E = Écaille, B = Braise, S = Sable).

### 3.1 Objets combinables (10)

| # | Objet | Empl. | Recette | Effet | Rôle visé |
|---|---|---|---|---|---|
| 1 | **Fer de veneur** | Arme | C + C | +3 Atq. Le **premier Offensif** du combat **ignore l'armure** | Ouverture : briser une cible blindée |
| 2 | **Lame de chandelle** | Arme | C + B | +2 Atq. Chaque Offensif donne **+5 mana** de plus | Lanceur d'Ultime |
| 3 | **Éperon d'argent** | Arme | C + S | Après chaque Offensif, l'attente du porteur est réduite de **3 tics** (plancher §2.5) | **Cadence** : agit plus souvent, sans toucher à ses dégâts |
| 4 | **Encensoir des veilles** | Arme | B + B | **+30 mana** au départ (plafonné à `mana max − 10`) | Ultime précoce |
| 5 | **Sablier du Veilleur** | Arme | S + S | Le **premier tour** du porteur est avancé de **12 tics** (jamais plus de la moitié de son délai) | **Ouvreur** : agit avant l'ennemi, utile contre un Ultime annoncé |
| 6 | **Cotte de chapelle** | Parure | E + E | +25 PV et +1 armure | Tank |
| 7 | **Targe hérissée** | Parure | C + E | Quand le porteur subit un coup au **corps à corps**, l'attaquant subit **3 dégâts** (armure appliquée) | Tank punitif contre le rang avant ennemi |
| 8 | **Reliquaire de cendre** | Parure | E + B | Quand le **Défensif** se déclenche, le porteur récupère la **moitié** de son coût en mana | Résout la tension Défensif / Ultime du GDD §4.4 : la protection ne retarde presque plus l'Ultime |
| 9 | **Mantille de veillée** | Parure | E + S | Les **étourdissements subis** sont réduits de moitié (arrondi bas) ; +10 PV | Anti-contrôle (Éboulement d'Ignaf, Charme d'Ysold) |
| 10 | **Cadran de minuit** | Parure | B + S | Après une **Ultime**, l'attente n'est **pas rallongée** (délai normal au lieu de D + D/2) | **Ultime répétée** : redonne le tour plus tôt à un lanceur |

### 3.2 Reliques (butin d'élite et de gardien, uniques par run) (4)

| # | Objet | Empl. | Effet | Rôle visé |
|---|---|---|---|---|
| 11 | ***Razolnilas*** (existant) | Arme | +3 Atq (Thierry : +5, c'est sa lance). **Piste d'effet** : l'Offensif du porteur frappe **aussi la colonne derrière** la cible (à chiffrer) | Carry corps à corps, objet de Thierry |
| 12 | **Sceau de contrôle** (existant) | Parure | +20 mana au départ (plafonné à `mana max − 10`). **Piste d'effet** : le porteur gagne la **priorité d'égalité** de tics contre les ennemis | Ultime tôt, devance l'ennemi |
| 13 | **Orbe abyssale** (existant) | Parure | +20 PV. **Piste d'effet** : sous la moitié de ses PV, le porteur gagne **10 mana** une fois | Tenue et relance d'Ultime |
| 14 | **Pion du duc** (nouveau, gardien du Manoir) | Arme | Le porteur **gagne toutes les égalités de temps** (alliés et ennemis) et son premier tour est avancé de **4 tics** | Maître de la frise : fait écho à Varimas et à ses échecs |

*Pourquoi les « pistes d'effet »* : les trois reliques actuelles ne donnent qu'un bonus de statistique ; une relique de rareté maximale doit changer la façon de jouer. Elles restent des **données** compatibles avec le prototype tant que `balance-designer` ne les a pas arrêtées.

### 3.3 Emblème (phase 3) (1)

| # | Objet | Empl. | Effet | Rôle visé |
|---|---|---|---|---|
| 15 | **Cachet de suie** | Parure | Le porteur compte **aussi comme Néant** pour les synergies. Une famille de Cachets (Terre, Flamme, etc.) suivra | Atteindre un palier de synergie qu'on n'a pas les unités pour monter |

**Objet de départ** (hors liste) : la **Broche du Faucon doré** d'Auron, sans effet, invendable (BALANCE §2.2).

### 3.4 Lecture de la liste

| Axe | Objets | Remarque |
|---|---|---|
| **Tempo / frise** | 3, 5, 10, 12 (piste), 14 | 5 objets sur 15 : notre signature |
| **Statistiques et défense** | 1, 6, 7, 9, 13 | Les valeurs sûres |
| **Mana et Ultime** | 2, 4, 8, 10, 12 | Tension GDD §4.4 |
| **Synergies** | 15, et Nains (§2.4) | Liens avec les compositions |
| **Répartition Arme / Parure** | Arme : 1, 2, 3, 4, 5, 11, 14 (7). Parure : 6, 7, 8, 9, 10, 12, 13, 15 (8) | Équilibrée : chaque unité peut viser un objet de chaque type |

---

## 4. L'interface

Le prototype utilise UI Toolkit sur une grille logique 640×360 ; les cases du plateau font environ 48 à 64 px logiques. À valider par le `ui-developer`.

### 4.1 Équiper en glisser-déposer

| Geste | Résultat | Pourquoi |
|---|---|---|
| **Glisser un objet de la Malle sur une unité** (plateau ou banc) | L'objet va dans l'emplacement de **son type**. Si cet emplacement est occupé : fenêtre « Remplacer ? » avec l'ancien objet qui retourne à la Malle | Un seul geste, aucune erreur silencieuse |
| **Survol pendant le glissement** | L'unité cible se met en surbrillance ; ses 2 emplacements s'affichent (Arme, Parure), le bon est éclairé, l'autre grisé. Les unités qui **ne peuvent pas** porter l'objet (doublon) sont grisées avec la raison | Même grammaire que les cases vertes et rouges du plateau |
| **Glisser d'une unité à une autre** | Déplacement direct, sans passer par la Malle | Souplesse (déplacement gratuit) |
| **Glisser hors de toute unité vers la Malle** | L'objet est ôté | Ôter doit être aussi simple qu'équiper |
| **Mobile** : toucher un objet, puis toucher l'unité (alternative au glissement) ; appui long pour la fiche de l'objet | Précision difficile au doigt | Le glisser est confortable à la souris, pas toujours au toucher |
| **Clavier / manette** : sélectionner l'objet, valider, choisir l'unité | Accessibilité | Les menus existants sont navigables au focus |
| **Verrou** | Pendant le combat et quand le joueur est **Prêt** (comme les autres commandes) | Cohérent avec le moteur |

La **Malle** est un tiroir de 6 emplacements sous le banc (ou dans la colonne de droite, où l'ancienne ligne « relique » est déjà), avec un compteur « Malle 4/6 » (même règle que « Banc 5/6 », E13 de l'audit ergonomie). Chaque objet de la Malle s'affiche en icône avec un cadre de rareté (voir §4.2).

### 4.2 Voir les objets sur le plateau

| Où | Quoi | Pourquoi |
|---|---|---|
| **Case du plateau et du banc** | 2 **pastilles d'objet** (12×12 px logiques) au bas du socle, à gauche (Arme) et à droite (Parure). Vide : un contour pointillé en forme d'icône de l'emplacement | On voit d'un coup d'œil qui porte quoi et **où il reste de la place** (même logique que « Équipe 3/5 ») |
| **Cadre de rareté** | Fragment gris, Objet bleu, Relique or (couleurs de `docs/ART.md`) | Lecture sans texte |
| **Frise de combat** | Un petit **sablier** sur le portrait d'une unité dont un objet modifie le tempo | On relie l'ordre d'action à ce qu'on a choisi |
| **Pendant le combat** | Éclat bref sur la pastille quand l'objet agit (Targe, Reliquaire) ; une ligne dans le journal | Rend les effets lisibles et accélérables (×4) |
| **Accessibilité** | La forme de l'icône d'emplacement (arme, parure) est dessinée, pas seulement colorée | Daltoniens |

### 4.3 L'aperçu dans la fiche et le survol

| Élément | Contenu | Pourquoi |
|---|---|---|
| **Fiche d'unité** | Section « Équipement » : 2 emplacements avec nom, effet en une phrase, et un récapitulatif **chiffré** (« Atq 5 → 8, mana de départ 0 → 20 ») | La fiche est le lieu où l'on évalue une unité |
| **Aperçu au glissement** | Pendant qu'on survole une unité avec un objet : les statistiques affichent **avant → après**, en vert pour un gain et en rouge pour une perte | On décide en connaissance de cause (même idée que le survol des cartes de boutique) |
| **Aperçu de la frise** | Si l'objet modifie le tempo, la **frise prévisionnelle** (proposée dans l'atelier, idée 1) affiche un **fantôme en pointillé** du nouvel ordre | **Notre originalité** : le joueur *voit* l'unité remonter dans la frise avant de valider. Dépend de la frise prévisionnelle (0.7) |
| **Info-bulle d'objet** | Nom, emplacement, effet exact, **recette** (« Croc + Sable ») et d'où vient l'objet | Évite d'apprendre par cœur |
| **Vente** | La fenêtre de confirmation liste les objets qui reviennent à la Malle (§2.6) | Pas de mauvaise surprise |
| **Établi** (phase 2) | Aperçu de l'objet obtenu avant de confirmer la fusion | Irréversible |

---

## 5. Découpage en tâches

Estimation : **S** (quelques jours), **M** (une à deux semaines), **L** (plus). Les identifiants définitifs seront donnés par le `producer` dans `TASKS.md` ; les codes ci-dessous sont provisoires. Ces tâches **ne sont pas** encore créées dans `TASKS.md` : on attend la décision de Woody.

### Phase 1 : équipement par objets complets (tranche 0.8)

| Code | Domaine | Tâche | Qui | Taille | Dépend de |
|---|---|---|---|---|---|
| E-G1 | Gameplay | Modèle : `ItemInstance`, 2 emplacements par unité, **Malle** dans l'état du joueur ; migration des reliques et de la sauvegarde (version) | gameplay-programmer | M | décision Woody |
| E-G2 | Gameplay | Commandes : butin, équiper, ôter, déplacer, abandonner, **don d'objet** ; règles (Prêt, doublon, type d'emplacement, Malle pleine) ; fusion, vente et relais | gameplay-programmer | M | E-G1 |
| E-G3 | Gameplay | **Pile de modificateurs** par source ; ordre étoiles → Éveil → objet → synergie ; plafond du mana de départ ; test « équiper puis ôter » égal à l'état initial | gameplay-programmer | M | E-G1 |
| E-G4 | Gameplay | **Leviers de frise** dans le moteur de combat : premier tour avancé, réduction d'attente après Offensif, Ultime sans rallonge, priorité d'égalité, réduction d'étourdissement, plancher | gameplay-programmer | M | E-G3 |
| E-G5 | Gameplay | **Butin annoncé** : tables par monde, tirage sur la graine, annonce dans l'aperçu | gameplay-programmer | S | E-G2 |
| E-D1 | Données | `ItemData` (emplacement, rareté, effets paramétriques) à la place de `RelicData` ; convertisseur et validation ; conversion des 3 reliques | Codex (outils et données) | M | E-G1 |
| E-D2 | Données | Les objets de la phase 1 en données (5 à 8 objets) | balance-designer + Codex | S | E-D1 |
| E-B1 | Équilibrage | Chiffrer les objets, le plafond de tempo, la cadence de butin ; simulations (dont Cadran de minuit sur une ★★★ et Encensoir sur Thierry) | balance-designer | M | E-G4 |
| E-U1 | UI | **Malle** + glisser-déposer + alternative toucher et clavier | ui-developer | L | E-G2 |
| E-U2 | UI | **Pastilles** sur plateau, banc, frise ; fiche « Équipement » ; aperçu avant → après | ui-developer | M | E-U1 |
| E-U3 | UI | Écran de **butin** (réutilise l'écran de relique) | ui-developer | S | E-G5 |
| E-U4 | UI | **Fantôme de frise** pour les objets de tempo | ui-developer | M | frise prévisionnelle (0.7) + E-G4 |
| E-A1 | Art | **~20 icônes** d'objets (10 + 4 reliques + 4 Fragments + emblème), 3 cadres de rareté, 2 icônes d'emplacement. Brief par l'`art-director`, production par ChatGPT ou pack, intégration `technical-artist` | art-director, technical-artist | M | |
| E-A2 | Art | Effets d'équipement, de fusion et d'éclat en combat | technical-artist | S | |
| E-N1 | Narration | Noms définitifs, descriptions, une ligne de légende par relique | narrative-designer | S | |
| E-S1 | Audio | Sons : équiper, ôter, fusionner, éclat d'objet | audio-designer | S | |
| E-Q1 | QA | Plan de test : équiper / ôter, vente, fusion, relais, Malle pleine, sauvegarde, coop | qa-tester | S | E-G2 |

### Phase 2 : Fragments, Établi, Colporteur

| Code | Domaine | Tâche | Qui | Taille |
|---|---|---|---|---|
| E-G6 | Gameplay | 4 Fragments, table de 10 recettes, commande `CombineItems`, butin de Fragments, Colporteur | gameplay-programmer | M |
| E-D3 | Données | Recettes et Fragments en données ; validation que toute paire donne un objet | Codex | S |
| E-U5 | UI | **Établi** : fusion dans la Malle, aperçu, confirmation | ui-developer | M |
| E-U6 | UI | Écran du **Colporteur** | ui-developer | S |
| E-B2 | Équilibrage | Prix et cadence du butin de Fragments, simulation de run complète | balance-designer | M |

### Phase 3 : synergies et héros

| Code | Domaine | Tâche | Taille |
|---|---|---|---|
| E-G7 | Gameplay | Cachets (compte comme une synergie en plus), bonus nain sur les objets, *Lien d'essence* hérite de l'objet, idée Peikko | M |
| E-N2 | Narration / données | Objets propres à chaque monde-épreuve | M |

---

## 6. Risques et points de vigilance

| Risque | Parade |
|---|---|
| **Le prototype est trop court** (7 rounds, 1 élite) pour juger les objets | Butin au round 3 + 2 Fragments de départ, ou test de l'équipement sur une run de 12 rounds (à décider) |
| **Frise trop optimisable** (agir tôt devient obligatoire) | Plancher d'attente, premier tour borné, un seul objet de tempo par emplacement, simulations (E-B1) |
| **Surcharge d'interface** (Malle + boutique + banc + plateau) | Pastilles légères, Malle dans la colonne de droite, alternative « toucher puis toucher » sur mobile |
| **Reliques peu spéciales** si elles restent des « +X » | Pistes d'effet du §3.2, à valider |
| **Désynchronisation coop** | Tout est une commande ; ordre de résolution fixe (fusion, retour à la Malle) ; tests de rejeu |
| **Mana de départ qui lance l'Ultime au premier tour** | Plafond `mana max − 10` (§2.4) |

---

## 7. Trois questions pour Woody

1. **Emplacements** : 2 emplacements typés (Arme + Parure, recommandé), 3 emplacements libres comme dans le GDD actuel, ou 1 seul objet par unité ?
2. **Combinaison** : livrer d'abord des **objets complets** puis ajouter les **Fragments** (recommandé), ou construire tout de suite les Fragments à la TFT (collecter, combiner) ?
3. **Reliques** : fusionner reliques et objets en un seul système, la relique étant un objet de rareté maximale (recommandé), ou garder les reliques comme **effets d'expédition d'équipe** (à la Slay the Spire), séparés des objets portés ?
