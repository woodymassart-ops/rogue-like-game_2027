# Le Rival : l'IA ennemie qui compose son équipe

Auteur : agent `game-designer`. Date : 2026-12-13. Statut : **proposition chiffrée, validée dans son principe par Woody** (« le Rival ») ; les chiffres sont des **valeurs de départ** que la simulation (§9) confirme et que le `balance-designer` recale.
Ce document ne modifie ni le code, ni `TASKS.md` (les identifiants de tâches reviennent au `producer`). Il est écrit pour être transcrit tel quel par Codex.

Sources lues : `AGENTS.md`, `docs/GDD.md`, `docs/BALANCE.md`, `docs/design/run-long.md` (dont « Réglages appliqués »), `docs/design/equipements.md`, les skills `game-ai` et `roguelike`, et le code `Scripts/Gameplay/Run/` (`RunPlan`, `RunEngine`, `RunCombat`, `RunBoard`, `RunItems`, `RunState`, `Items`), `Scripts/Data/PrototypeManor.cs`, `Scripts/UI/SoloRun.cs`, `Tests/EditMode/Data/RunSimulation.cs`.

Ce que les deux skills imposent et que ce document applique : une IA en couches (**percevoir, décider, placer**) avec un seul point de perception ; un **score d'utilité** lisible plutôt qu'un arbre opaque ; **aucune omniscience** (l'IA ne lit que ce qu'un adversaire verrait) ; une **graine dérivée par rôle** (un flux par usage, pour que la boutique du joueur ne bouge pas) ; des **tests chiffrés** plutôt qu'un jugement à l'œil.

---

## 0. En bref

| Sujet | Décision | Pourquoi |
|---|---|---|
| Modèle | **Hybride** : chaque round a un **chef de vague écrit à la main** (mob phare ou élite) ; le Rival compose le reste. Les boss 7, 14, 22 restent **entièrement écrits**, escorte comprise | On garde les rendez-vous mémorables (Ysold, Varimas, Orélie, Orsolf) et l'identité des rounds ; on gagne la variété et l'adaptation |
| Ressources | **Or propre** (tableau par round), **armée persistante** (elle grandit, fusionne), **pool dédié** de copies (14 / 12 / 11 par côté, jamais la réserve du joueur) | Une armée qui grandit se lit comme un adversaire ; un pool séparé ne perturbe ni la boutique ni les graines existantes |
| Stratégie | Un **score d'utilité** en 5 termes (plan, équilibre des rôles, puissance, fusion, adaptation) ; un **plan de synergies par acte**, tiré au début de l'acte et tenu | Simple à lire, à tester, à régler |
| Personnalité | 1 palette exclusive par acte : Salon = nombre et mêlée ; Bibliothèque = pièces, contrôle, mages ; Crypte = tanks et drain | L'identité visuelle de chaque décor est préservée |
| Difficulté | **Budget** (×) et **niveau de jeu** (erreurs, profondeur, regard sur le joueur) ; 4 crans. **Jamais** de PV gonflés | Un adversaire plus malin, pas plus gras |
| Lisibilité | L'équipe du round est **figée dès la préparation du round précédent** ; une ligne annonce le plan | La frise prévisionnelle est stable, le joueur ne voit jamais l'ennemi changer pendant qu'il prépare |
| Adaptation | Le Rival voit **seulement le plateau aligné au dernier combat** (comme on scoute un adversaire dans TFT), avec deux rounds de retard | Pas de triche, et un joueur malin peut tromper le Rival |
| Mode | Le Rival est une **option de moteur**. Sans elle, les vagues écrites actuelles restent actives (tests, empreintes, plan à 7 rounds, sauvegardes v4) | Aucune régression ; repli possible si le Rival déçoit |

---

## 1. Le modèle hybride

### 1.1 Qui écrit quoi

| Rounds | Équipe | Qui |
|---|---|---|
| 7, 14, 22 (mini-boss et boss final) | **Intégralement écrite** (`RoundPlan.Wave`, telle que dans « Réglages appliqués » de `run-long.md`) | Le game designer |
| 6, 13, 20 (élites) | **Chef écrit** + Rival (plafond de places plus bas, voir §2.4) | Chef : game designer ; reste : Rival |
| Tous les autres | **Chef écrit** + Rival | idem |

Un **chef de vague** est un mob phare : il est **offert** (il ne coûte rien au Rival), il est à une case **fixe**, il a des étoiles fixes. Le Rival compose **autour** de lui. *Pourquoi* : le joueur retient « le round du Veilleur », « le round des Grimoires » ; le chef donne le titre du round, le Rival donne le reste.

### 1.2 La table des chefs (à ajouter à `RoundPlan`)

Colonnes 0 à 4 (la colonne 2 est le centre). `Av` = rang avant, `Ar` = rang arrière. `Valeur offerte` = coût × copies (★ = 1, ★★ = 3, ★★★ = 9), pour comparer au budget.

| R | Chef (id, étoiles) | Case | Type | Ce que le round enseigne (repris de `run-long.md` §1.2) | Valeur offerte |
|---|---|---|---|---|---|
| 1 | guerrier ★ | Av 2 | Normal | Acheter, placer | 1 |
| 2 | guerrier ★ | Av 2 | Normal | Le rang arrière existe | 1 |
| 3 | slime ★ | Av 2 | Normal | Zones contre les slimes | 1 |
| 4 | spectre ★ | Av 2 | Normal | Mana volé, Ultime | 2 |
| 5 | alchimiste ★ | Ar 2 | Normal | Cibler le soutien | 2 |
| 6 | **ysold ★** | Ar 2 | Élite | Menace annoncée (Charme) | 3 |
| 7 | *écrit* : Varimas | | Mini-boss | Équipe solide, Coup du roi | écrit |
| 8 | grimoire ★★ | Ar 2 | Normal | Le Grimoire vide le mana | 6 |
| 9 | grimoire ★★ | Ar 2 | Normal | Garder du mana en réserve | 6 |
| 10 | tour ★★★ | Av 2 | Normal | Premier mur ★★★ | 18 |
| 11 | alchimiste ★★ | Ar 2 | Normal | Tuer le soutien | 6 |
| 12 | tour ★★★ | Av 2 | Normal | Armure 3 : les petits coups ne passent plus | 18 |
| 13 | **ysold ★★** | Ar 2 | Élite | Charme de 50 tics, seconde danse | 9 |
| 14 | *écrit* : Dame Orélie | | Mini-boss | Index interdit | écrit |
| 15 | veilleur ★★★ | Av 2 | Normal | Le Veilleur : armure 3 puis 5 | 27 |
| 16 | fou ★★★ | Ar 2 | Normal | Fous : protéger le rang arrière | 18 |
| 17 | spectre ★★★ | Av 2 | Normal | Spectres : le mana fond | 18 |
| 18 | veilleur ★★★ | Av 2 | Normal | Dégâts bruts ou armure percée | 27 |
| 19 | veilleur ★★★ | Av 2 | Normal | Mur complet, soutien complet | 27 |
| 20 | **spectre ★★★** | Av 2 | Élite | Chœur des Restants | 18 |
| 21 | veilleur ★★★ | Av 2 | Normal | Dernier test avant le boss | 27 |
| 22 | *écrit* : Orsolf | | Boss final | Voir `run-long.md` §2.3 | écrit |

Poids du Voile (ennemis debout à la défaite) : inchangés pour le chef (étoiles ; Ysold = 2 × étoiles + 1) ; les unités du Rival comptent leurs **étoiles**, comme aujourd'hui.

### 1.3 Données à ajouter dans `RoundPlan`

`RoundPlan` garde `Wave` (boss : tout ; autres rounds : conservé comme **vague écrite de repli**, utilisée quand le Rival est désactivé). Il gagne :

| Champ | Type | Sens |
|---|---|---|
| `Hand` | `bool` | Vrai aux rounds 7, 14, 22 : toute la vague est écrite, le Rival ne compose pas l'équipe |
| `Chief` | `(string id, int stars, BoardRow row, int column)` | Le chef (absent si `Hand`) |
| `RivalIncome` | `int` | Or du Rival ce round (§2.2) |
| `RivalSlots` | `int` | Places du Rival hors chef (§2.4) |
| `RivalRank` | `int` | Rang de boutique du Rival, indice dans `RunPlan.Ranks` (§2.3) |
| `RivalMaxStars` | `int` | Étoiles maximales qu'il peut atteindre (§2.5) |
| `RivalItem` | `bool` | Vrai si le Rival reçoit un objet ce round (§5.1) |

Ces valeurs sont des **tableaux de données** dans `RunPlan` (colonnes ajoutées à la table de 22 lignes de `run-long.md` §7.1), pas des constantes dispersées.

---

## 2. Les ressources du Rival

### 2.1 Un Rival est un « joueur virtuel »

Le Rival a, **par côté** (un côté en solo, deux en duo), la même structure qu'un joueur : un `PlayerState` (unités, banc, malle d'objets, or, rang, offres de boutique) et un stock de copies. *Pourquoi* : on **réutilise** la boutique (`Fill`, `Draw`, `Release`), la fusion (`Receive`, `Partners`, `MergeItems`), la vente (`SellValue`) et la validation de sauvegarde, au lieu d'écrire un second moteur. L'écart (§2.5, §2.6) est limité à ce qui est *voulu* différent.

Réserve : **pool dédié**, jamais la réserve du joueur. Choix et justification :

| Option | Conséquence | Verdict |
|---|---|---|
| A. Réserve du joueur (ennemis dans `RunState.Reserve`) | Le Rival vide la boutique du joueur et inversement ; les graines existantes bougent | Non |
| B. Pool illimité | Pas de rareté : un Rival à ★★★ partout dès qu'il a de l'or | Non |
| **C. Pool dédié par côté, copies 14 / 12 / 11 (coût 1 / 2 / 3)** | Même rareté que le joueur (le test `ThreeStarsAreReachableAtEveryCost` se réutilise), indépendant du joueur | **Retenu** |

Catalogue d'achat du Rival (ennemis ordinaires seulement ; ni chefs d'élite, ni boss) :

| id | Unité | Coût | Rang | Rôle (seau) | Étiquettes |
|---|---|---|---|---|---|
| guerrier | Squelette guerrier | 1 | Av | Dégâts (mêlée) | nombre |
| archer | Squelette archer | 1 | Ar | Dégâts (distance) | nombre |
| slime | Slime | 1 | Av | Tank (appât) | nombre, zone |
| pion | Pion d'ébène | 1 | Av | Tank | pièce |
| tour | Tour d'os | 2 | Av | Tank | pièce, armure |
| fou | Fou d'ébène | 2 | Ar | Dégâts (assassin) | pièce, assassin |
| spectre | Spectre (Restant) | 2 | Av | Dégâts (mêlée) | drain |
| alchimiste | Alchimiste de l'Église | 2 | Ar | Soutien | soutien |
| grimoire | Grimoire hanté | 2 | Ar | Soutien (contrôle) | mage, drain |
| veilleur | Veilleur des tombes | 3 | Av | Tank | armure |

Les trois seaux de rôle : **Tank**, **Dégâts**, **Soutien** (contrôle et mages comptent dans Soutien). Les statistiques ne sont **jamais recopiées** : le Rival les lit dans les `UnitDefinition` (fonction `lookup` déjà utilisée par `RunPlan.Enemies`).

### 2.2 Courbe d'or (tableau)

Valeurs de départ pour le niveau « Rusé » (×1,00). `Revenu` = or reçu au début du round. La colonne `Valeur cible` est la **valeur de l'armée hors chef** (coût × copies) que le tableau doit produire, calée sur la force des vagues écrites actuelles (« Réglages appliqués ») : c'est la cible de calibrage du `balance-designer`.

| R | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 | 17 | 18 | 19 | 20 | 21 | 22 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Revenu | 3 | 2 | 2 | 2 | 3 | 3 | 2 | 8 | 12 | 14 | 18 | 20 | 18 | 4 | 4 | 18 | 19 | 17 | 17 | 17 | 13 | 0 |
| Valeur cible | 2 | 4 | 5 | 7 | 10 | 12 | (12) | 20 | 30 | 42 | 57 | 74 | 90 | (92) | 96 | 112 | 128 | 142 | 156 | 170 | 180 | écrit |

Total : 17 (acte 1), 94 (acte 2), 110 (acte 3), soit 221 lueurs sur la run : du même ordre que le joueur (~258). Les rounds 7 et 14 (boss écrits) **versent quand même** leur revenu : le Rival investit pendant que le boss se bat. Les revenus bas des rounds 14 et 15 sont voulus : l'armée de l'acte 2 est presque entièrement conservée dans l'acte 3 (palettes voisines, §4), donc la respiration du round 15 vient du chef et du plan, pas d'un rachat complet.

Règles d'or :
- Reliquat : l'or non dépensé est **conservé jusqu'à 6** ; le surplus est perdu. Pas d'intérêts (le Rival n'épargne pas : *pourquoi* : un adversaire qui économise est illisible pour le joueur).
- Le revenu est multiplié par le **coefficient de budget** du niveau de jeu (§6), arrondi au supérieur.
- Relance de la boutique du Rival : 1 lueur ; **6 relances maximum** par round.
- Boutique du Rival : **5 offres**, tirées par `Draw` avec le rang de boutique du round (colonne `RivalRank`) et la palette de l'acte (§4).

### 2.3 Rang de boutique (qualité des offres)

Indice de `RunPlan.Ranks` (donc mêmes probabilités commun / peu commun que le joueur) :

| Rounds | 1-2 | 3-4 | 5-6 | 7-9 | 10-12 | 13-22 |
|---|---|---|---|---|---|---|
| `RivalRank` | 1 | 2 | 3 | 4 | 5 | 6 |

Seul le Veilleur est de coût 3 (11 exemplaires, acte 3) : la règle existante de `Draw` retombe sur le coût inférieur quand un coût est épuisé ou absent de la palette.

### 2.4 Niveau d'équipe : places hors chef

Le Rival n'achète pas de niveaux : la taille de l'équipe suit un **tableau** (même idée que le rang du joueur, sans le coût). Total maximal : chef + 9 = 10 cases (5 + 5).

| R | 1 | 2 | 3 | 4 | 5 | 6 | 8 | 9 | 10 | 11 | 12 | 13 | 15 à 21 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `RivalSlots` | 2 | 4 | 4 | 5 | 6 | 5 | 7 | 8 | 8 | 9 | 9 | 8 | 9 |

L'armée peut posséder plus d'unités que de places : le surplus attend sur un **banc de 6** (comme le joueur) et sert à fusionner. Chaque round, le Rival **aligne** les unités qui maximisent le score (§3.4).

### 2.5 Fusion vers ★★ et ★★★ : règles propres

Mécanique reprise du joueur (3 copies identiques de même niveau fusionnent ; banc compris ; objets conservés par `MergeItems`). Écarts voulus :

| Règle | Valeur | Pourquoi |
|---|---|---|
| Éveils | **Aucun** (les ennemis n'en ont pas) ; les statistiques ★★ / ★★★ sont `AtStars` (PV et Atq ×2 / ×4) | Cohérent avec `run-long.md` : les ennemis ★★ suivent les mêmes règles que le joueur, sans choix |
| Plafond d'étoiles (`RivalMaxStars`) | ★★ jusqu'au round 9, ★★★ à partir du round 10 | Lisibilité de la montée en puissance dans l'acte 2, et pas de ★★★ prématurés |
| Achat qui dépasserait le plafond | **Interdit** pour la copie qui ferait fusionner ; le Rival peut garder les copies au banc | Évite les surprises de niveau |
| Vente | Seulement à la réorganisation d'acte (§4.3) | Une armée qui se vend en pleine manche est illisible |
| Valeur de vente | `RunEngine.SellValue` (★ : coût − 1, ★★ : 2 × coût, ★★★ : 6 × coût), copies rendues au pool | Réutilisation directe |

### 2.6 Équipements du Rival

Voir §5.

---

## 3. La stratégie : une fonction d'évaluation lisible

### 3.1 Les trois couches (méthode du skill `game-ai`)

| Couche | Rôle | Fonction |
|---|---|---|
| **Percevoir** | Une seule fois par composition, produire un `ScoutReport` (§3.6) | `RivalScout.Read(state, playerIndex)` |
| **Décider** | Acheter, relancer, fusionner, vendre : maximiser le score | `RivalDirector.Shop(...)` |
| **Placer** | Aligner et poser sur les 10 cases, répartir les objets | `RivalPlacement`, `RivalItems` |

Aucune décision ne lit directement l'état du joueur : tout passe par le `ScoutReport`.

### 3.2 Le score d'une armée

Tous les termes valent 0 à 100. `Score(armée) = (P × Plan + R × Rôles + F × Puissance + U × Fusion + C × Adaptation) / 100`, avec les poids de **personnalité d'acte** (§4.1) qui totalisent 100.

| Terme | Définition | Unités |
|---|---|---|
| **Plan** | Moyenne des poids de palette des unités alignées : favorite = 1, secondaire = 0,5, hors plan = 0 ; × 100 | 0-100 |
| **Rôles** | `100 − 50 × Σ |part_seau − cible_seau|` sur les 3 seaux ; la part est en nombre d'unités alignées ; les cibles viennent du plan (§4.2) | 0-100 |
| **Puissance** | Indice de force de l'armée alignée, `IF = Σ PV_eff × Σ DPT / 100` avec `PV_eff = PV × (1 + 0,12 × armure)` et `DPT = attaque × vitesse` (BALANCE §1.7) ; rapporté à `IF` de la **valeur cible** du round (§2.2) ; plafonné à 100 | 0-100 |
| **Fusion** | Progression vers les fusions : paire en main = 25, fusion imminente (2 copies de même niveau) = 60 ; −15 par unité ★ isolée au-delà de 4 types distincts | 0-100 |
| **Adaptation** | Somme des bonus du `ScoutReport` (§3.6), fois le coefficient de regard du niveau (§6) | 0-100 |

### 3.3 La décision d'achat (formule utilisée en boutique)

Pour chaque offre abordable `o` :

`Q(o) = ( Score(armée + o) − Score(armée) ) / coût(o)`

« Valeur par lueur ». Le Rival achète l'offre de plus grand `Q` si `Q ≥ θ` (`θ = 2,0` par défaut). Sinon il **relance** (1 lueur) tant qu'il reste de l'or pour acheter l'unité la moins chère et qu'il reste des relances (maximum 6). Égalité de `Q` : coût le plus bas, puis ordre alphabétique de l'id (déterminisme).

**Profondeur d'évaluation** (`depth`, niveau de jeu) :

| depth | Méthode |
|---|---|
| 1 | Glouton : meilleur `Q` isolé |
| 2 | Meilleure **paire** d'offres abordables ensemble (somme des `Q`, le second évalué après le premier) ; il achète le premier de la paire |
| 3 | Idem avec les **triplets** (au plus C(5,3) = 10 combinaisons, coût négligeable) |

**Probabilité d'erreur** `ε` (niveau de jeu) : à chaque décision d'achat, avec probabilité `ε` (tirage dans le flux `choice`, §3.8), le Rival se trompe de l'une de ces façons, tirée au sort : acheter une offre abordable **au hasard** ; **ignorer** le meilleur achat et relancer ; **mal placer** une unité (§3.5). Les erreurs sont bornées (jamais plus de 2 par round) pour rester crédibles.

### 3.4 Alignement : quelles unités vont au combat

Après les achats, le Rival choisit ses `RivalSlots` unités alignées par **glouton sur le score** : on part de l'équipe vide, on ajoute à chaque pas l'unité (de l'armée, banc compris) qui améliore le plus `Score`, jusqu'à remplir les places. Les unités restantes restent au banc. Les unités ★★★ et ★★ pèsent mécaniquement plus (Puissance).

### 3.5 Placement (tanks devant, tireurs derrière, assassins en face des fragiles)

Colonnes en « centre vers les bords » : ordre `2, 1, 3, 0, 4`. Le chef garde sa case ; les autres unités prennent les cases libres. Algorithme (une passe, déterministe) :

1. **Tanks** (seau Tank) : rang avant, colonnes dans l'ordre centre-bords. Si le `ScoutReport` donne l'unité du joueur de plus forte attaque en rang avant, un tank va **en face d'elle** (même colonne) en priorité.
2. **Dégâts de mêlée** (guerrier, spectre) : rang avant, sur les colonnes **en face des unités les plus fragiles du rang avant du joueur** (PV les plus bas) ; s'il n'y a plus de place devant, rang arrière (pénalité de rang hors-place du moteur : le Rival évite d'en avoir plus de 5).
3. **Tireurs et mages** (archer, grimoire, alchimiste) : rang arrière, colonnes centre-bords ; l'alchimiste (soutien) en priorité **derrière le tank central**.
4. **Assassins** (fou) : rang arrière, sur la colonne **en face de l'unité du rang arrière du joueur qui a le moins de PV** (le moteur vise le rang arrière le plus proche). Plusieurs assassins : les colonnes des fragiles suivants.
5. Sans `ScoutReport` (rounds 1 et 2, ou niveau « Naïf ») : tout se fait en centre-bords.

Colonnes en duo : le côté `j` utilise les colonnes `5j` à `5j+4` (comme `RunPlan.Wave` aujourd'hui). « En face » = même indice de colonne que dans le `ScoutReport`.

Erreur de placement (niveau de jeu) : l'unité est posée sur une case valide **tirée au hasard** au lieu de la case prévue.

### 3.6 Adaptation au joueur (seule information légitime)

Le Rival ne voit que le **plateau tel qu'il a combattu au round précédent** : unités alignées (pas le banc), leur rang, leurs colonnes, leurs étoiles, et les objets **visibles sur les unités**. Il ne voit jamais : l'or, la boutique et ses offres, les verrouillages, le banc, la Malle, les ordres donnés pendant la préparation en cours, la graine de boutique.

`ScoutReport` (calculé une fois, à la composition, depuis le plateau aligné du joueur humain **en face** de ce côté) :

| Champ | Définition |
|---|---|
| `FragileBack` | Colonnes des unités du rang arrière avec PV ≤ 45 (PV de combat, étoiles comprises) |
| `FragileFront` | Colonnes des unités du rang avant avec le moins de PV |
| `ManaReliant` | Nombre d'unités avec Ultime et jauge ≥ 60 |
| `Wall` | Nombre d'unités avec armure ≥ 2 ou PV ≥ 60 |
| `TopAttackFront` | Colonne de l'unité du rang avant de plus forte attaque |

**Adaptation** (bonus ajouté au terme Adaptation de l'unité candidate ; le total du terme est plafonné à 100 et multiplié par le coefficient de regard) :

| Signal | Condition | Unités favorisées | Bonus |
|---|---|---|---|
| Arrière-garde fragile | `FragileBack ≥ 2` | fou | +60 |
| Joueur dépendant du mana | `ManaReliant ≥ 3` | spectre, grimoire | +50 |
| Mur | `Wall ≥ 3` | alchimiste, archer | +40 |

Garde-fous (lisibilité et équité) :
- **Retard de deux rounds** : l'équipe du round N+1 est composée au début de la préparation de N avec le plateau combattu au round N−1 ; un joueur qui change d'équipe entre-temps trompe le Rival.
- **Le plan d'acte ne change jamais** (§4.1) : l'adaptation déplace 1 à 3 achats, pas l'identité.
- Le Rival ne scoute pas aux rounds 1 et 2 (aucun combat vu).

### 3.7 Pas de triche : liste des garde-fous testables

Le Rival ne reçoit **aucun** accès à `PlayerState` autre que par `RivalScout.Read` ; ce dernier ne lit que `Units` filtrées sur `!OnBench`, `Row`, `Column`, `Stars`, `Items` (identifiants visibles) et les définitions de combat. Test (§9.3) : modifier `Lueurs`, `Offers`, `Locked`, `ShopRandom`, `Chest`, le banc, ne change **pas** la composition.

### 3.8 Aléa : flux de graine par usage

Tout passe par `Pcg32` ; aucun flux n'est partagé avec la boutique du joueur. Clés dérivées de la graine de run :

| Usage | Clé (`Fork`) |
|---|---|
| Choix du plan d'acte | `rival/act-{A}/plan` |
| Offres de boutique du côté `j`, round `k` | `rival/s{j}/round-{k}/shop` |
| Erreurs et départages | `rival/s{j}/round-{k}/choice` |
| Tirage des objets | `rival/s{j}/round-{k}/items` |

Les flux sont **re-dérivés à chaque round** : aucun état de générateur à sauvegarder. L'ordre d'appel dans chaque flux est fixé par l'algorithme (§2.2, §3.3) : pas d'itération sur des ensembles non ordonnés.

---

## 4. La personnalité par acte

### 4.1 Les trois actes

| Acte | Rounds | Identité | Palette (pool exclusif) | Favorites | Poids du score (Plan / Rôles / Puissance / Fusion / Adaptation) |
|---|---|---|---|---|---|
| 1 Salon | 1 à 7 | **Les Squelettes du Salon** : le nombre, la mêlée | guerrier, archer, slime, spectre, alchimiste | guerrier, slime, archer | 25 / 10 / 35 / 25 / 5 |
| 2 Bibliothèque | 8 à 14 | **Les Pièces de la Bibliothèque** : contrôle, mages | pion, tour, fou, grimoire, alchimiste, guerrier, archer | pion, tour, fou, grimoire | 25 / 20 / 25 / 15 / 15 |
| 3 Crypte | 15 à 21 | **Les Gardiens de la Crypte** : tanks, drain | veilleur, tour, pion, spectre, grimoire, alchimiste, fou, guerrier, archer | veilleur, tour, spectre, grimoire | 20 / 25 / 25 / 10 / 20 |

*Pourquoi ces poids* : l'acte 1 est un apprentissage (fusion et puissance brute, peu d'adaptation) ; l'acte 3 demande le plus de finesse (rôles et adaptation). Le pool est **exclusif** : seules les unités de la palette sont tirables par le Rival pendant l'acte (le décor reste cohérent). Les unités hors palette n'entrent que par le **chef** écrit (ex. Ysold, Veilleur à l'acte 3).

### 4.2 Deux plans par acte (tirés au début de l'acte, tenus jusqu'à la fin)

Au premier round de l'acte (1, 8, 15) le Rival tire un plan avec la clé `rival/act-{A}/plan` ; le premier plan est tiré 2 fois sur 3. Un plan = des poids de palette (favorite 1, secondaire 0,5) et des **cibles de seaux** (Tank / Dégâts / Soutien, en %).

| Id | Acte | Nom du plan | Idée | Cibles Tank / Dégâts / Soutien |
|---|---|---|---|---|
| `nuee` | 1 | La Nuée | Beaucoup de petites unités de mêlée | 20 / 70 / 10 |
| `revenants` | 1 | Les Restants | Spectres et soutien, du mana volé | 25 / 50 / 25 |
| `pieces` | 2 | Les Pièces | Mur de pions et de tours, fous derrière | 40 / 35 / 25 |
| `archives` | 2 | Les Archives | Grimoires, alchimistes, contrôle | 20 / 40 / 40 |
| `gardiens` | 3 | Les Gardiens | Veilleurs et tours, drain en soutien | 50 / 30 / 20 |
| `choeur` | 3 | Le Chœur | Spectres, grimoires, alchimistes | 30 / 30 / 40 |

Favorites par plan (le reste de la palette est secondaire) : `nuee` guerrier, slime, archer ; `revenants` spectre, alchimiste, guerrier ; `pieces` pion, tour, fou ; `archives` grimoire, alchimiste, archer ; `gardiens` veilleur, tour, pion ; `choeur` spectre, grimoire, alchimiste.

### 4.3 Réorganisation à l'entrée d'un acte

Aux rounds 8 et 15 (premier round d'acte), avant la boutique : le Rival **vend** toute unité dont le poids de palette dans le **nouveau plan** est 0 (valeur `SellValue`, copies rendues au pool), ajoute l'or à sa bourse, puis joue normalement. Les unités conservées gardent leurs étoiles. *Pourquoi* : le changement de décor doit se voir (nouvelle troupe), sans effacer tout l'investissement.

### 4.4 Texte d'annonce (ton du jeu : sec, gothique, un peu moqueur)

Une ligne courte (56 caractères maximum), affichée **pendant la préparation** du round, qui annonce le plan de l'équipe qui vous attend. Clés de localisation `rival.plan.{id}` et `rival.adapt.{signal}`. Textes provisoires, à relire avec le `narrative-designer`.

| Id | Texte |
|---|---|
| `nuee` | Le Rival mise sur la Nuée. |
| `revenants` | Le Rival mise sur les Restants. |
| `pieces` | Le Rival mise sur les Pièces. |
| `archives` | Le Rival mise sur les Archives. |
| `gardiens` | Le Rival mise sur les Gardiens. |
| `choeur` | Le Rival mise sur le Chœur. |
| Boss 7 | Le duc joue sa propre partie. |
| Boss 14 | L'archiviste range ses livres. |
| Boss 22 | Le Gisant se lève. |

Phrase d'adaptation, **ajoutée** si le bonus correspondant a pesé dans au moins un achat de l'équipe :

| Signal | Texte |
|---|---|
| Arrière-garde fragile | Il a repéré votre arrière-garde. |
| Mana | Il a vu vos Ultimes : il vient les cueillir. |
| Mur | Il a vu votre mur : il apporte de quoi le ronger. |

Exemple : « Le Rival mise sur les Pièces. Il a repéré votre arrière-garde. » En duo : une seule ligne de plan, une phrase d'adaptation par joueur concerné, précédée de son nom.

---

## 5. Les équipements du Rival

### 5.1 Obtention

Pas d'or pour les objets : le Rival reçoit **1 objet commun** aux rounds suivants (8 objets en tout, contre ~10 pour le joueur) : **4, 6, 9, 11, 13, 16, 18, 20**. À chaque réception il tire **3 communs** distincts (flux `items`) et prend celui qui maximise l'affinité (§5.2) avec le meilleur porteur libre ; avec probabilité `ε` il prend le premier. Jamais de relique (uniques, réservées au joueur). Les valeurs de départ du §2.2 comptent déjà ces objets (≈ 4 lueurs de valeur chacun) : à vérifier en simulation.

### 5.2 Répartition entre les porteurs

Un objet va à l'unité alignée **sans objet de cet emplacement** qui a la plus forte **affinité** (tableau). Départage : rang avant d'abord, puis colonne centre-bords. Une unité ne porte jamais deux objets du même emplacement (règle du moteur).

| Objet (id) | Emplacement | Porteur idéal | Affinité par seau / étiquette |
|---|---|---|---|
| cotte | Parure | Tank en rang avant | Tank 100 ; Dégâts avant 40 ; Soutien 10 |
| mantille | Parure | Tank (si le joueur a des étourdissements visibles) | Tank 70 ; Dégâts avant 30 |
| cadran | Parure | Lanceur d'Ultime répétée | grimoire 100, spectre 80, alchimiste 60 ; autres 10 |
| lame | Arme | Dégâts à mana | grimoire 90, archer 70, fou 70 ; Tank 10 |
| eperon | Arme | Meilleur DPT | affinité = DPT de l'unité (attaque × vitesse), ramenée à 100 |
| encensoir | Arme | Soutien et lanceurs d'Ultime | alchimiste 100, grimoire 90, spectre 80 ; Tank 20 |
| sablier | Arme | Unité lente ou assassin | veilleur 100, tour 90, fou 80 ; autres 20 |

`mantille` : « étourdissements visibles » = le joueur aligne au moins une unité dont l'Ultime étourdit (lecture dans les `UnitDefinition` visibles du `ScoutReport`) ; sinon son affinité vaut 20.

### 5.3 Branchement au combat (changement de moteur)

`RunEnemy` gagne `Items` (liste d'identifiants). `BuildCombatSetup` crée un `CombatStartModifier` **côté Ennemi** pour les unités équipées, avec la même somme d'effets que le joueur (extraire de `StartBonuses` la boucle `attaque / PV / armure / mana` en une fonction commune ; les identifiants d'instance des sources sont `1 000 000 + n`, hors espace du joueur). Les ennemis n'ont ni synergie de Terre, ni de Néant, ni de peuple gobelin (race et élément `None`) : **aucun bonus caché**. Les objets du Rival sont **visibles** sur la fiche et la frise (même pastille que le joueur) : le joueur peut contrer l'équipement comme le Rival contre-scoute le plateau.

---

## 6. La difficulté : budget et niveau de jeu

On règle la difficulté sur **deux boutons** seulement. Les PV, l'attaque et l'armure des unités restent ceux du catalogue (`AtStars` pour les étoiles).

| Cran | Nom provisoire | Budget (revenu ×) | Erreur `ε` | Profondeur | Regard sur le joueur (coef. adaptation) | Usage |
|---|---|---|---|---|---|---|
| 0 | Naïf | ×0,80 | 35 % | 1 | 0 | Mode « récit » futur, premier contact |
| 1 | **Rusé** | **×1,00** | **12 %** | **2** | **0,5** | **Défaut de la run** |
| 2 | Maître | ×1,10 | 4 % | 3 | 1,0 | Mode difficile futur |
| 3 | Duc | ×1,25 | 0 % | 3 | 1,0 | Défi / ascension future (le chef gagne aussi 1 étoile aux rounds élites : à décider avec Woody) |
| (test) | Aléatoire | ×1,00 | sans objet | sans objet | 0 | **Test seulement** : achète au hasard, place au hasard, équipe au hasard (§9.2) |

Le niveau est un **paramètre du moteur** (`RivalSettings.Level`), sauvegardé dans la run (il fait partie de l'empreinte). *Pourquoi ce découpage* : le budget fait varier **combien** le Rival peut construire ; le niveau de jeu fait varier **à quel point il construit bien**. Un joueur sent la différence (« il me contre » contre « il achète n'importe quoi ») sans qu'aucun ennemi ait plus de PV que sa fiche.

---

## 7. Lisibilité : la frise et l'annonce

### 7.1 Calendrier de composition

| Moment | Action |
|---|---|
| `Create` (début de run) | Le Rival avance aux rounds **1 et 2** (aucun scoutisme) |
| Début de la préparation du round `N` (appelé dans `Prepare`) | `ScoutReport` = plateau aligné **combattu au round N−1** ; le Rival avance au round **N+1** et fige son équipe |
| Round `N` | Frise et combat lisent l'équipe **déjà figée** de N : le joueur ne peut plus la faire changer en préparant |
| Défaite d'un boss (nouvelle tentative, même round) | **Rien ne change** : le boss revient intact ; pas de nouvelle composition ; pas de nouveau scoutisme |

« Avancer au round k » = (1) réorganisation si premier round d'acte ; (2) revenu ; (3) boutique ; (4) alignement, placement, équipement. Aux rounds `Hand` (7, 14, 22) le Rival **fait les étapes 1 à 3** (il investit) mais l'équipe affrontée est la vague écrite.

La frise prévisionnelle existante (`ForecastTurnOrder`) reçoit `RunEngine.EnemiesOf(state)` au lieu de la vague de `RunPlan`. Optionnel pour l'UI : `RunEngine.PreviewRival(state, round)` expose l'équipe du **round suivant** (silhouettes) puisqu'elle est déjà composée.

### 7.2 Stockage

`RunState.Rival` (nouveau, sérialisable) :

| Champ | Contenu |
|---|---|
| `Level` | cran de difficulté |
| `ActPlan` | 3 identifiants de plan (vides tant que l'acte n'a pas commencé) |
| `Advanced` | dernier round avancé |
| `Sides[]` | par côté : `PlayerState` (unités, banc, malle, or, rang), `Stock[] Pool`, `Offers` |
| `Teams` | équipes figées pour les rounds ≥ `Round` : cellules (rang, colonne, id, étoiles, objets), id de plan, drapeaux d'adaptation (pour le texte) |

Version de sauvegarde **5** (`CurrentVersion`). Une sauvegarde v4 se charge avec `Rival = null` : **mode vagues écrites** pour le reste de la run (aucun changement d'ennemi en cours de run). L'empreinte de catalogue inclut les tables du Rival **seulement si** le Rival est actif.

---

## 8. Le duo

| Question | Réponse | Pourquoi |
|---|---|---|
| Combien de Rivals ? | **Un côté par joueur humain** : deux `Sides` (or, pool, armée, objets séparés), un seul plan d'acte partagé | Même « personne » (même plan, même ton), deux mains. Dédoublement identique à `RunPlan.Wave(round, players)` aujourd'hui (colonnes `5j` à `5j+4`) |
| Qui scoute qui ? | Le côté `j` scoute le joueur `j` (celui en face) | Lisible : « ce que vous avez posé » est ce qui vous répond |
| Budget | Chaque côté touche **100 %** du revenu du niveau choisi (paramètre `DuoBudgetPercent`, à régler) | Le duo double déjà le nombre d'ennemis ; le duo doit être **plus amusant**, pas plus facile (GDD §7.3) |
| Chefs | **Dupliqués** par moitié (comme aujourd'hui pour les mobs et les élites) | Comportement actuel conservé |
| Boss 7, 14, 22 | **Inchangés** : boss **unique** (dans la moitié du joueur 1), PV ×1,6 (`DuoBossPercent`), escorte dupliquée | Décision de `run-long.md` (question 4, option A) |
| Synchronisation | Aucun message réseau : la composition est une **fonction pure** de `RunState` (graine, plateaux alignés au moment de `Prepare`). Les deux clients appliquent les mêmes commandes dans le même ordre, donc calculent la même équipe | Indispensable pour la coop (AGENTS.md) |
| Détection de désynchronisation | `RivalFingerprint(state)` (hachage de `RunState.Rival`) est ajouté aux empreintes échangées | Le `network-programmer` le branche ; test dédié (§9) |
| Don d'unités entre alliés | Pris en compte par le plateau aligné au combat suivant (le Rival scoute ce qui a combattu) | Pas de cas particulier |

---

## 9. Tests et simulation

### 9.1 Critères d'acceptation (200 graines, 1 à 200, solo, niveau Rusé)

| Critère | Seuil | Test |
|---|---|---|
| Bot **raisonnable** | **40 % à 70 %** de victoires de run | `RunSimulation.Simulate` en mode Rival |
| Bot **idiot** | **0 %** (il perd à toutes les graines) | idem |
| **Rival contre Rival aléatoire** à budget égal | le Rival gagne **≥ 75 %** des duels (nuls = ½) | `RivalDuelTests` |
| Paresseux | indicatif (comme `run-long.md`) | idem |
| Ordres de grandeur par round | alertes (pas d'échec) reprises de `run-long.md` §6.2 et §6.6 | rapport |

Ordre de réglage si le bot raisonnable sort de la fourchette (un levier à la fois, 200 graines à chaque fois) :
1. la **courbe d'or** (§2.2), ±1 or par round ;
2. le **niveau de jeu** (§6) : le cran, puis l'erreur `ε` ;
3. les **places** (§2.4) et le **plafond d'étoiles** (§2.5) ;
4. les **chefs** (étoiles, §1.2) ;
5. en dernier : les poids de personnalité (§4.1).
**Jamais** les PV ou l'attaque des unités.

### 9.2 Le duel Rival contre Rival aléatoire (preuve d'intelligence)

Montage (aide de test `RivalArena`) :
- Deux côtés `Sides` créés avec **la même graine, le même budget, le même pool, le même chef, les mêmes offres de boutique** (même flux `shop`), mais deux politiques : **Rival** et **Aléatoire** (achats, relances, placements et objets tirés au hasard avec le flux `choice`).
- Pour chaque graine de 1 à 200 et chaque round de contrôle `{5, 9, 12, 16, 19, 21}`, on fait avancer les deux côtés du round 1 au round de contrôle, puis on fait **combattre** les deux équipes alignées avec `CombatSimulator.Run` (`CombatSetup` construit à la main, objets inclus via `CombatStartModifier` des deux camps). Deux combats : Rival côté joueur, puis côtés échangés (annule l'avantage de position).
- Score du Rival = (victoires + ½ nuls) / combats. Seuil : **≥ 75 % au total**, et **≥ 65 %** pour chaque round de contrôle (alerte si l'un descend dessous : le Rival n'a pas d'avantage sur ce round).

### 9.3 Liste des tests à écrire

Fichier `Tests/EditMode/Gameplay/Run/RivalTests.cs` (règles, rapides) :

| # | Test | Ce qu'il vérifie |
|---|---|---|
| 1 | `SameSeedSameRival` | Deux runs, mêmes commandes : `RivalFingerprint` identique à chaque round ; graine différente : différent |
| 2 | `RivalSurvivesSaveLoad` | `JsonUtility` aller-retour au round 15, puis suite : mêmes équipes |
| 3 | `RivalNeverReadsHiddenState` | Modifier `Lueurs`, `Offers`, `Locked`, `ShopRandom`, `Chest`, banc du joueur entre deux compositions : équipe inchangée |
| 4 | `TeamIsFrozenDuringPreparation` | Déplacer des unités du joueur pendant la préparation ne change ni `EnemiesOf` ni la frise |
| 5 | `NextRoundIsComposedOneRoundAhead` | À la préparation de `N`, l'équipe de `N+1` existe ; à `N+1`, elle est identique |
| 6 | `BossRoundsStayHandWritten` | `EnemiesOf` aux rounds 7, 14, 22 est **identique** aux vagues écrites (`RunPlan.Long22.Wave`), duo compris |
| 7 | `ChiefIsAlwaysPresent` | À chaque round non-boss, le chef est à sa case, avec ses étoiles |
| 8 | `RetryKeepsTeam` | Défaite d'un boss : même round, même équipe, Rival non avancé |
| 9 | `PlanIsHeldForTheAct` | Même identifiant de plan sur tout l'acte ; changement seulement aux rounds 8 et 15 |
| 10 | `PaletteIsExclusive` | Aucune unité hors palette d'acte (hors chef) dans l'équipe |
| 11 | `PoolConservation` | Pour chaque côté : copies en pool + copies possédées = total initial, à chaque round ; jamais négatif |
| 12 | `StarCapRespected` | Aucune ★★★ avant le round 10 ; jamais plus de places que `RivalSlots` ; cellules distinctes, 5 × 2 par côté |
| 13 | `PlacementRules` | Tanks en rang avant, tireurs / mages / soutien en rang arrière ; avec un `ScoutReport` fabriqué, l'assassin est en face de l'unité arrière la plus fragile |
| 14 | `ScoutingMovesPurchases` | Sur 200 graines à l'acte 2, une arrière-garde fragile fabriquée augmente la part de fous d'**au moins 15 points** par rapport à l'absence de scoutisme ; à « Naïf », aucun effet |
| 15 | `ItemRules` | Au plus 1 objet par emplacement et par unité ; objets seulement aux rounds du §5.1 ; aucune relique |
| 16 | `RivalItemsReachCombat` | `BuildCombatSetup` crée des modificateurs côté ennemi ; la somme d'effets égale celle du joueur pour les mêmes objets |
| 17 | `DifficultyLevelsAreOrdered` | Le revenu et l'`ε` suivent le tableau §6 ; aucun PV d'unité n'est modifié (comparaison des `UnitDefinition`) |
| 18 | `AnnouncementsExist` | Une ligne de plan par identifiant et par boss, ≤ 56 caractères, clés de localisation présentes |
| 19 | `DuoBuildsTwoSides` | Deux côtés, colonnes `0-4` et `5-9`, chef dupliqué, boss unique à PV ×1,6, chaque côté scoute son joueur |
| 20 | `DuoClientsStayInSync` | Deux moteurs rejouent le même journal de commandes : `RivalFingerprint` identique à chaque round |
| 21 | `LegacyModesUntouched` | Plan à 7 rounds et moteur sans Rival : empreintes de combat des rounds 1 à 7 **inchangées** ; une sauvegarde v4 se charge en vagues écrites |
| 22 | `RivalCompositionIsFast` | Composer 22 rounds prend moins de 20 ms en moyenne (hors Unity) |

Fichier `Tests/EditMode/Data/RivalDuelTests.cs` (explicite, lent) : `RivalBeatsRandomRival` (§9.2).
Fichier `RunSimulation.cs` : mode `Rival` du bot (`Play(..., rival: true)`), rapport par acte et par round, test `Simulate` étendu avec les critères du §9.1 et une comparaison des 3 niveaux (le bot raisonnable gagne plus souvent contre Naïf que contre Rusé, et contre Rusé que contre Maître).

---

## 10. Découpage pour Codex

Les identifiants reviennent au `producer`. Ordre : R1 puis R2 et R3 en parallèle (R3 peut commencer dès que l'API de R1 est écrite). Chaque tâche : branche `codex/<id>-<sujet>`, mise à jour de `TASKS.md`, résumé court.

### Tâche R1 : moteur du Rival (gameplay)

Réaliser §1 à §5, §7 et §8 (composition, état, sauvegarde, objets ennemis).

Fichiers à créer (`Assets/_Project/Scripts/Gameplay/Run/Rival/`, plus les `.meta`) :
- `RivalTables.cs` : tables du §2 et §4 (palettes, plans, revenu, places, rang, plafond d'étoiles, objets, affinités, textes et clés d'annonce) ;
- `RivalState.cs` : `RivalState`, `RivalSide`, `RivalTeam`, `RivalCell` (sérialisables) ;
- `RivalDirector.cs` : `Start`, `Advance(state, round)`, réorganisation d'acte, boutique (`Shop`), fusion, vente ; politique `Smart` et politique `Random` (tests) ;
- `RivalEvaluator.cs` : score en 5 termes, `Q`, profondeur 1 à 3, erreurs ;
- `RivalScout.cs` : `ScoutReport` et adaptation ;
- `RivalPlacement.cs` : alignement et placement ;
- `RivalItems.cs` : réception et répartition des objets ;
- `RivalSettings.cs` : niveau, table des crans, `lookup`, `DuoBudgetPercent`, `RivalFingerprint`.

Fichiers à modifier :
- `Run/RunPlan.cs` : champs du §1.3, chefs du §1.2, `Hand`, tableaux (`RivalIncome`, etc.) ; la vague écrite reste ;
- `Run/RunState.cs` : `RunState.Rival` ;
- `Run/RunEngine.cs` : constructeur (paramètre `RivalSettings rival = null`), `Create` et `Prepare` (avance du Rival), `ValidateLoad` (version 5, migration v4 en mode écrit), `EnemiesOf(state)`, `PreviewRival(state, round)`, empreinte ; **extraction** de `Draw` pour qu'il prenne un pool, une table de coûts et un biais de palette (même comportement pour le joueur) ;
- `Run/RunBoard.cs` : `Receive`, `FitsFusion`, `Partners` utilisables sans catalogue joueur (fonction « nombre d'Éveils » injectée, nulle pour le Rival) ;
- `Run/RunCombat.cs` : `RunEnemy.Items`, modificateurs côté ennemi (§5.3), extraction du calcul d'objets de `StartBonuses` ;
- `Tests/EditMode/Gameplay/Run/RivalTests.cs` : tests 1 à 22 du §9.3 sauf le 14 si trop lent (déplacé dans R2).

Critères de fin : tests verts, `LegacyModesUntouched` vert, aucun `System.Random`, aucun `Debug.Log`.

### Tâche R2 : simulation et calibrage (tests)

Fichiers :
- `Tests/EditMode/Data/RunSimulation.cs` : mode Rival, politiques de bots inchangées (raisonnable, paresseux, idiot), rapport par acte, niveaux ;
- `Tests/EditMode/Data/RivalArena.cs` (nouveau) : duels Rival contre Aléatoire, `CombatSetup` manuel des deux camps avec objets ;
- `Tests/EditMode/Data/RivalDuelTests.cs` (nouveau) : `RivalBeatsRandomRival` ;
- `Scripts/Gameplay/Run/Rival/RivalTables.cs` : seulement les **valeurs** (calibrage) ;
- `docs/design/rival.md` : section « Réglages appliqués » (modèle : celle de `run-long.md`) avec les résultats ;
- `docs/BALANCE.md` : référence à ce document.

Fin : les critères du §9.1 sont atteints sur les graines 1 à 200 ; le rapport indique les taux par round, la durée des combats, les victoires du Rival contre l'Aléatoire.

### Tâche R3 : branchement jeu, interface et textes

Fichiers :
- `Scripts/Data/PrototypeManor.cs` : `CreateEngine(database, finalRound, rival)` (le Rival actif par défaut pour le jeu, absent pour le plan à 7 rounds et les tests existants), `Enemies` délégué à `EnemiesOf` ;
- `Scripts/UI/SoloRun.cs` : la vague vient de `engine.EnemiesOf(State)` ;
- `Scripts/UI/PrototypeGameController.cs` et `PrototypeRoles.cs` : même source pour la frise et la préparation ; **ligne d'annonce** du plan sous le titre du round ; pastilles d'objets sur les unités ennemies (fiche et frise) ;
- fichiers de textes d'interface (clés `rival.plan.*`, `rival.adapt.*`, `rival.boss.*`) ;
- `Tests/EditMode/…` : un test d'interface minimal (la ligne d'annonce existe à chaque round, ≤ 56 caractères) ;
- `docs/design/rival.md` : coche des points validés.

Fin : une run complète jouable avec le Rival, frise stable en préparation, annonce lisible en 720p et 1080p, captures d'autoshot du round 9 et du round 16 à joindre.

---

## 11. Questions pour Woody

| # | Question | Options | Recommandation |
|---|---|---|---|
| 1 | **Armée persistante ou composition neuve à chaque round ?** | A. Persistante : elle grandit, fusionne, se réorganise à l'acte (proposé) / B. Neuve chaque round avec un budget cumulé : plus simple, moins « vivante » | **A** : un adversaire qui grandit se lit mieux ; coût supplémentaire : l'état est sauvegardé |
| 2 | **Les ennemis ont-ils de vraies synergies ?** | A. Non : le « plan » ne fait que guider les achats (proposé) / B. Bonus d'acte visibles (ex. « Nuée : +1 Atq à partir de 4 squelettes ») | **A** pour cette tranche : B demande une règle de combat nouvelle et une UI ; à reprendre après playtest |
| 3 | **Montrer ou cacher le plan ?** | A. Toujours annoncé en préparation (proposé) / B. Annoncé seulement à partir du round 3 | **A** : l'annonce est le cœur de la lisibilité demandée |
| 4 | **Équipements du Rival visibles ?** | A. Oui, pastilles comme pour le joueur (proposé) / B. Cachés | **A** : le joueur doit pouvoir contrer ce qu'il voit |
| 5 | **Cran de départ et exposition** | A. Un seul cran « Rusé » pour la 1.0, les autres cachés (proposé) / B. Choix du cran au lancement dès maintenant | **A** : les crans existent dans le moteur, on les expose avec les modes futurs |
| 6 | **Budget du Rival en duo** | A. 100 % par côté (proposé) / B. 85 % par côté / C. 100 % puis ajusté par simulation de duo | **C** : partir de 100 %, le `balance-designer` ajuste |
| 7 | **Retard d'information de deux rounds** | A. Oui (équipe N+1 composée avec le plateau de N−1) (proposé) / B. Composer N+1 après le combat de N (le joueur ne verrait plus que le round en cours à l'avance) | **A** : conforme à la demande de frise prévisionnelle, et un joueur malin peut tromper le Rival |
| 8 | **Garder les vagues écrites comme mode de repli ?** | A. Oui, activable (tests, sauvegardes v4, plan à 7 rounds) (proposé) / B. Les supprimer | **A** : aucun risque de régression, et un « mode scripté » reste utile pour l'apprentissage |
| 9 | **Chefs : noms et étoiles du tableau §1.2** | Valider, ou fournir ses propres mobs phares | À valider ; les noms définitifs et les anecdotes de chaque mob phare sont à confier au `narrative-designer` |
| 10 | **Cran « Duc » : chefs avec une étoile de plus ?** | A. Oui, aux élites seulement / B. Non, le budget suffit | **B** : on n'inflate pas l'ennemi ; à rouvrir quand ce mode existera |

## Réglages appliqués

Codex, #065, 13 décembre 2026. Ces valeurs remplacent les propositions des §2 à 4. Les décisions du §11 sont 1A à 5A, 6C, 7A, 8A, chefs du §1.2 et 10B. L’affichage relève de R3.

| Acte | Revenu par round et par côté au cran Rusé | Total | Plan / Rôles / Puissance / Fusion / Adaptation |
|---|---|---:|---|
| Salon | 4, 3, 3, 3, 4, 4, 3 | 24 | 25 / 10 / 35 / 25 / 5 |
| Bibliothèque | 9, 13, 15, 19, 20, 19, 5 | 100 | 5 / 5 / 57 / 3 / 30 |
| Crypte | 30, 28, 14, 12, 11, 10, 9, 0 | 114 | 10 / 10 / 40 / 30 / 10 |

Dans `RivalTables`, le seuil d’achat passe à 1. Les 238 lueurs sur la run renforcent le début de la Crypte pour que les fusions arrivent dès le contrôle R16. Les poids de la Bibliothèque donnent plus d’importance à la puissance et au repérage. Sur le catalogue de test de #064, la part de Fous passe de 5,86 % à 22,87 % face à une arrière-garde fragile (+17,01 points). Aucun effet à Naïf.

Les crans du §6 restent dans `RivalSettings`. Dans l’ordre budget, erreur, profondeur et regard, Naïf vaut 80 % / 35 % / 1 / 0 %, Rusé 100 % / 12 % / 2 / 50 %, Maître 110 % / 4 % / 3 / 100 % et Duc 125 % / 0 % / 3 / 100 %. Rusé reste le cran par défaut. Aucune modification des unités, des chefs, des boss ou des stratégies des bots.

### Résultats sur les graines 1 à 200

`RunSimulation.Simulate` mesure en solo 156 victoires contre Naïf (78 %), 131 contre Rusé (65,5 %) et 110 contre Maître (55 %). En moyenne, une victoire contre Rusé dure 5 064 tics de combat. Les bots idiot et paresseux perdent les 200 runs dans chaque mode à Rusé.

`SimulateDuo` joue deux bots identiques avec la réserve commune. Le raisonnable gagne 33 runs (16,5 %, 4 794 tics par victoire). Le seuil de 40–70 % du §9.1 est atteint uniquement en solo. Les boss écrits R14 et R22 éliminent 53 et 93 duos. Avec la courbe initiale, même à 0 % du revenu du Rival, ils en éliminaient 175 à eux deux. On conserve donc 100 % par côté. À revoir en playtest avec les boss et l’économie coopérative. En solo, surveiller la facilité des R15–21 et les combats longs de R22 (20,2 % de nuls, contre 37,5 % en duo).

`RivalDuelTests.RivalBeatsRandomRival` oppose les deux politiques de #064 sans plateau humain à observer. Les deux camps ont les mêmes revenus, chefs, stocks initiaux et flux de boutique. Leurs achats et relances peuvent ensuite différencier les offres disponibles. Chaque contrôle comprend 400 combats, avec équipements et inversion des camps à graine de combat identique. Un nul vaut un demi-point. Sur 2 400 combats par mode, le Rival obtient **79,19 % en solo** et **76,77 % en duo**.

| Round | Score solo | Tics moyens | Score duo | Tics moyens |
|---|---:|---:|---:|---:|
| R5 | 79,50 % | 264,5 | 77,12 % | 300,9 |
| R9 | 94,75 % | 252,6 | 89,25 % | 301,6 |
| R12 | 74,25 % | 364,2 | 70,87 % | 407,3 |
| R16 | 69,13 % | 305,2 | 65,25 % | 360,0 |
| R19 | 77,50 % | 371,6 | 75,75 % | 407,4 |
| R21 | 80,00 % | 365,1 | 82,37 % | 408,0 |

Bot raisonnable contre Rusé. Victoires au premier essai et durée médiane en tics, toutes tentatives comprises.

| Round | Solo | Tics | Duo | Tics |
|---|---:|---:|---:|---:|
| R1 | 100,0 % | 170 | 100,0 % | 168 |
| R2 | 97,0 % | 228 | 99,5 % | 204 |
| R3 | 89,5 % | 252 | 98,5 % | 204 |
| R4 | 81,0 % | 240 | 99,0 % | 192 |
| R5 | 94,5 % | 192 | 100,0 % | 156 |
| R6 | 97,5 % | 216 | 100,0 % | 180 |
| R7 | 100,0 % | 252 | 100,0 % | 204 |
| R8 | 100,0 % | 156 | 100,0 % | 144 |
| R9 | 99,5 % | 180 | 100,0 % | 168 |
| R10 | 83,5 % | 288 | 96,5 % | 252 |
| R11 | 91,0 % | 204 | 91,0 % | 228 |
| R12 | 83,2 % | 264 | 86,0 % | 276 |
| R13 | 92,5 % | 240 | 81,2 % | 264 |
| R14 | 76,5 % | 300 | 70,1 % | 300 |
| R15 | 100,0 % | 204 | 97,8 % | 282 |
| R16 | 100,0 % | 168 | 96,3 % | 238 |
| R17 | 100,0 % | 176 | 90,3 % | 248 |
| R18 | 100,0 % | 210 | 94,0 % | 290 |
| R19 | 100,0 % | 216 | 97,7 % | 300 |
| R20 | 100,0 % | 186 | 93,0 % | 264 |
| R21 | 100,0 % | 228 | 96,9 % | 310 |
| R22 | 79,4 % | 409 | 25,4 % | 466 |

---

## 12. Un Rival plus ou moins fort selon les choix du joueur (validé dans son principe par Woody, à chiffrer)

Le moteur a déjà 4 crans de jeu (§6 : budget, erreur, profondeur, regard sur le joueur). Ces crans deviennent **une conséquence visible des choix du joueur**, et jamais une triche : tout est annoncé avant le combat.

1. **Les portes audacieuses (#068 et suite).** Une porte peut annoncer un Rival d'un cran au-dessus (« Le duc joue sérieusement »), avec une récompense plus grosse. On choisit son risque.
2. **L'Intérêt du duc** : une jauge visible, de 0 à 5.
   - Elle **monte** quand le joueur écrase un combat (victoire avec presque toutes ses unités), choisit des portes audacieuses ou prend des salles à malus.
   - Elle **baisse** après une défaite.
   - Chaque niveau donne au Rival un peu plus de budget, puis **une meilleure lecture du joueur** : il cible les synergies du joueur et contre ses porteurs d'objets.
   - Effet : le jeu reste tendu pour un bon joueur sans écraser un débutant, avec un ajustement **lisible**, pas un rattrapage caché.
3. **La Traque (idée 9 de pistes-fun.md).** Si le joueur bat trois fois de suite le même plan, le Rival en change et prépare un **contre** annoncé (« Le duc a étudié vos Pièces »).
4. **Les Défis du duc (méta, plus tard).** Avant la run, on accepte des clauses qui rendent le Rival plus fort (budget +, un cran +, revenants plus fréquents), en échange de récompenses de méta (Domaine), à la manière de la Chaleur de Hades. C'est le futur mode difficile.

Garde-fous : l'Intérêt ne dépasse jamais le cran « Duc » avant l'acte 3, et le bot raisonnable doit rester entre 40 et 70 % de victoires avec la jauge active. La jauge et ses raisons sont affichées dans la pastille du Rival.
