# Combat dynamique — Phase 2 : plateau, animations et interface

## Lot 3 · #199 · 18 décembre 2026 · Codex

### Placement et déplacement

Le Rival repère le tireur de portée 3 ou 4 au meilleur produit attaque équipée × vitesse par siège. Quand ses priorités de protection ou de cible fragile ne donnent aucune place, il aligne un combattant de courte portée face à cette menace. La portée effective décide du rang préféré, 1–2 devant et 3–4 derrière. Les erreurs prévues par la difficulté et la réservation du chef restent actives.

L’aperçu de la prochaine porte du Rival et la préparation tirent la dalle avec le même calcul que le combat. Après les terrains de départ et les contres, un avant disponible de portée 1 ou 2 privilégie le départ le plus proche de la dalle utile. La portée la plus courte prime, puis le bénéfice du terrain. Face au Givre, aux Ronces ou aux Braises, il préfère partir à deux hexagones ou plus. Les égalités favorisent sa place actuelle. En duo, seul le siège de la ligne concernée réagit. La distance utilise la projection initiale, avant résolution des collisions et déplacements. Le placement ne garantit donc pas la conquête.

Après deux demi-tours successifs, le parcours en largeur cherche une autre sortie, sauf si revenir met la cible à portée. Après deux tentatives de poursuite par combattant au total sans Offensif adverse au contact, la recherche autorise à nouveau toutes les sorties. Les Offensifs monocibles hors de portée cherchent alors l’ennemi le plus proche en respectant provocation, furtivité et charme. Les coûts en tics, vagues du Silence et limites de durée restent inchangés.

### Aides et vérification

Les leçons Avant/Arrière et Aperçu tiennent sur deux lignes. La bulle courte indique la portée en hexagones, la fiche et la boutique indiquent sa valeur. Le tutoriel garde ses gestes de sélection et d’inspection. Les captures 199-tutoriel-rangs et 199-tutoriel-apercu contrôlent la présence et la hauteur des textes.

HexCampaignsKeepFighting joue 512 graines, en alternant solo et duo sur M0–M5. Il détecte le plafond d’actions, les séquences de plus de 60 actions sans dégâts d’un combattant et les allers-retours répétés sans compétence. La graine 101 en duo reproduisait le cas de Haraald face à deux cibles en R22. Les empreintes de reprise historique de RivalTests changent en manches 5 et 6. Les sept références du Manoir restent identiques. Voir [les mesures des 12 000 parties](../BALANCE.md).

Conserver la même révision sur les deux sièges. Le format réseau et la sauvegarde restent inchangés. Les jauges et animations relèvent des lots 4 et 5. À vérifier sur appareil tactile et en réseau réel.

## Lot 2 · #198 · 18 décembre 2026 · Woody et Codex

Q3 B validé par Woody. Cette section remplace les adaptations provisoires du lot 1. Les tableaux de l’étude initiale décrivent le moteur antérieur.

### Géométrie et déclenchements

- Les six voisins sont à distance 1. Une ligne de tir suit l’axe vers le camp adverse, à r constant. Le premier ennemi choisi reste la cible principale, même si une autre victime de la ligne a un Id inférieur. Les zones de voisinage, isolement, rebonds, soins, réactions, combos et reliques lisent la position au déclenchement. Dalleva cherche le premier adversaire devant chaque garde déjà protégé. Le Rouage avance le plus proche allié aligné.
- L’arrière est la colonne du bord d’origine (0 ou 5 en solo, 0 ou 7 en duo). L’avant inclut la zone neutre. Ce rang physique pilote les filtres de compétence, les effets de famille en combat et le malus hors rang. Les adresses de préparation restent distinctes pour le lecteur, les propriétaires, la retenue et les effets initiaux, dont Remontage, Terre, Cachet, Masque et Passage. Souffle et Héritage départagent les bénéficiaires du même siège par distance puis Id.
- Pleine vapeur repousse d’un hexagone vers le bord d’origine de la victime. Flux et reflux attire les arrières et repousse les avants. Échange avec un allié de la victime, blocage contre l’autre camp ou le bord. Un déplacement maximum par unité et par effet. Le Roque échange les deux positions. Détour choisit une case libre au plus près, avec préférence pour le retrait. Une invocation proche privilégie à distance égale le cône de 120° selon le rang conseillé, puis x et r croissants. Les livres d’Orélie utilisent les premières cases libres du front initial.

### Terrains disputés

La simulation et le lecteur utilisent les mêmes hexagones. Une dalle de préparation vide en duo cherche une case libre si sa projection est déjà prise. Chaque rencontre ajoute une dalle neutre en x 2 ou 3 (solo), 3 ou 4 (duo), hors lignes extrêmes. Le flux PCG `center/manche/porte` reprend un terrain de la rencontre, avec Autel à la place d’une rune au centre. Les deux camps peuvent l’occuper. Le tirage survit à la revanche.

Pas, échange, Détour, poussée et invocation mettent à jour l’occupant. La Brume perd les charges non utilisées au départ. Le Givre recalcule le délai restant. Les Ronces et la Source agissent au début de l’action. Autel et Braises se lisent au coup, une brûlure déjà infligée va à son terme. La Pierre runique actualise les seuils en combat sans rejouer les bonus du tic 0 ni réarmer les effets consommés. Le palier de Détour est celui du coup mortel.

### Références et suite

Le format des commandes et du journal reste identique, protocole 17 et sauvegarde 15. Les règles ont changé, utiliser la même révision sur les deux sièges. MixedPlacements, graine 1234, finit au tic 360 après 60 actions et 261 événements, empreinte `01A8523DE9F0274D`. Les préréglages 2, 4 à 10 et 14 de `BalanceToolTests` changent, ainsi que les manches 2 et 3 de la reprise historique de `RivalTests`. Les quatre premières manches des deux séries du lot 1 restent identiques.

| Manche | Fin Manoir | Manoir | Replay à 1×, 2× et 4× |
|---|---:|---|---|
| 5 | 250 | A74E3EEB3C922352 | AF8E866B6AB8DFB0 |
| 6 | 210 | 1F6CA77D489C7A0A | A2F28628DD5636E5 |
| 7 | 348 | 1741E3BD1FC6232D | 1A836BAAAC6E7CF4 |

Voir [les résultats M0–M5](../BALANCE.md). Les autoshots `198-conquete` et `198-poussee` complètent les contrôles de grille invisible et de contact. Les zones sont signalées par deux chevrons, sans masquer les combattants. Restent les animations et jauges des lots suivants, l’essai sur appareil mobile et une partie réseau réelle. La flèche de préparation estime toujours la première cible avant mouvement. Les projectiles ne sont pas bloqués par les unités intermédiaires.

## Lot 1 · #195 · 18 décembre 2026 · Woody et Codex

Woody a retenu B1 et Q2 C. Pour ce lot, Q3 suit la consigne spécifique de terrain figé. Les sections 1 à 5 ci-dessous conservent l’étude initiale d’Antigravity et les options des lots suivants.

### Règles livrées

- En solo, la case de préparation (rang, c) devient la ligne c de la colonne 0 (Arrière) ou 1 (Avant). Le camp adverse utilise 5 et 4. Les colonnes 2 et 3 sont neutres.
- En duo, les colonnes neutres vont de 2 à 5. Chaque siège garde ses dix adresses de préparation. Ses six hexagones de départ couvrent les lignes 0 à 2 ou 3 à 5. Il est impossible d’y affecter dix adresses simultanément en bijection. Seules les unités présentes sont projetées, dans l’ordre des Id. Les indices locaux 0/1, 2/3, 4 visent respectivement la première, deuxième, troisième ligne. En cas de conflit, on garde le camp, puis le siège, puis le rang, puis la proximité. Les renforts peuvent déborder. La propriété, les modificateurs et la retenue utilisent toujours les coordonnées de départ.
- HexCoord utilise q = x − ⌊ligne/2⌋ et r = ligne. La distance vaut (|Δq| + |Δr| + |Δq + Δr|) / 2. Le BFS cherche une case libre à portée en visitant (+1,0), (−1,0), (+1,−1), (−1,+1), (0,−1), (0,+1). Les deux camps bloquent le passage. Chaque action réserve son premier pas immédiatement. Après les priorités d’objet et l’alternance des camps, le plus petit Id agit en premier.
- La portée de l’Offensif découle du rang conseillé et du ciblage comme pour StrikeStyle. Les combattants de front, EnemyMelee, EnemyFrontRow et orsolf-ombre ont 1, sauf les lances auron et thierry qui ont 2. Un rang conseillé Arrière prime sur cette classification. Les tireurs ont 3, sauf archer, rayat et canon qui ont 4. Les mannequins des tests de cadence peuvent recevoir une portée explicite.
- Après le délai initial habituel, un déplacement remplace l’Offensif et coûte 60 / Vitesse en division entière, avec les ajustements de vitesse et le plancher du combat. Si le chemin est fermé, l’unité attend ce même délai puis recalcule. Ni attaque ni mana d’attaque sur un pas. Les effets par action et les périodiques continuent. Le Silence, la limite de durée et le plafond d’actions restent actifs.
- UnitMoved (26) contient acteur, cible, q, r et durée. Pour UnitPlaced, Summoned et PositionChanged, Flags encode q signé dans les 16 bits hauts et r dans les 16 bits bas. Ces champs sont couverts par CombatFingerprint. Le lecteur suit les cases du journal, anticipe les gestes et conserve le tri en Y. Le retour après combat reste visuel.
- Coop 17 et sauvegarde 15. Une sauvegarde v14 entre deux combats migre. Une frise v14 en cours est incompatible, car les indices de retenue ont changé.

### Adaptations provisoires à revoir au lot 2

- Les six voisins remplacent le voisinage orthogonal pour les zones, l’isolement, les soins, les réactions et les familles. Les transferts utilisent la distance hexagonale. Les anciennes colonnes de tir, le vis-à-vis, l’Atelier et le Rouage utilisent la ligne r actuelle. Une ligne peut contenir plus de deux unités. Le bonus de l’Enversière commence à deux cibles.
- Avant et Arrière restent les rangs de déploiement, modifiables par échange. Ils ne suivent pas la profondeur atteinte en marchant. Le Roque échange les positions réelles. SwapRows, Détour et les invocations sélectionnent encore des adresses de préparation avant de chercher une position physique libre. Les invocations ne naissent donc pas systématiquement contre leur lanceur.
- La portée porte sur la cible principale hostile de l’Offensif. Les zones secondaires, Ultimes, Défensifs et périodiques conservent leurs règles. Pas de ligne de vue bloquante pour les projectiles. La flèche de préparation estime la cible avant les déplacements.
- Le terrain est attribué au départ, même après échange. La Botte de roque réagit aux pas et échanges dans la limite de cinq déclenchements, sans réappliquer le terrain. En duo une adresse vide n’a pas de dalle réservée.
- Les contrôles visuels #195 vérifient le repos, l’avance, le contact central et un tir à portée dans les deux modes. Le contrôle alpha interdit tout pixel de silhouette masqué sur les captures de repos. Les croisements brefs restent possibles en mouvement.

### Empreintes de référence

Les journaux incluent désormais le déploiement physique, les pas et le départage par Id. MixedPlacements, graine 1234, finit au tic 270 en 55 actions et 224 événements, empreinte 57B53888F0CBC800. Les 22 constantes de BalanceToolTests.PresetMatchesPrototype couvrent les préréglages de l’outil. Les deux séries suivantes utilisent les compositions distinctes de PrototypeCombatTests et PrototypePresentationTests.

| Manche | Fin du scénario Manoir | Manoir | Replay à 1×, 2× et 4× |
|---|---:|---|---|
| 1 | 108 | C4876ABF2A025300 | 1E0ABBF29DAC6A47 |
| 2 | 156 | DDA9DC2EBAC21D93 | 73D21B817FE4E291 |
| 3 | 150 | D3E6FF0B8F2DEFFC | 37B8355F2EFC6602 |
| 4 | 165 | 00D2A2396E2EB6A5 | 8A1C21400BBE5DCD |
| 5 | 250 | FE5C21294CF2CCB4 | EDC619FB9409D004 |
| 6 | 210 | 1F6CA77D489C7A0A | 97245FCA70629400 |
| 7 | 360 | FF0993AACEC88436 | 58C0BCA37D4A8DAB |

## Étude initiale


> **Statut** : Étude de conception (proposition pour arbitrage de Woody) · **Base analysée** : version `1.12.0` (`#193` Combat vivant phase 1, protocole coop `16`, sauvegarde `RunState` v14).
> **Contexte** : La phase 1 (`docs/design/combat-vivant.md`) a rendu le combat visuellement continu et parallèle (horloge continue, marche au contact, gestes simultanés, retour aux cases) tout en gardant `CombatSimulator` strictement figé sur ses cases logiques d'origine. Woody demande maintenant d'étudier une **phase 2** pour obtenir une **vraie mêlée façon TFT** : repenser le système de cases, refondre les animations des 87 unités, et refondre les barres de vie et l'interface de combat.

---

## 1. État actuel : plateau logique et dépendances de position

### 1.1 Structure du plateau logique et invariants moteur

Le moteur de combat est en **C# pur, 100 % déterministe, entiers uniquement** (aucun `float`/`double`, `Pcg32` forké par flux) et verrouillé par `CombatFingerprint` (FNV-1a 64 bits sur chaque `CombatEvent`).

| Composant | Fichier | État actuel |
|---|---|---|
| **Grille logique** | `Assets/_Project/Scripts/Gameplay/Combat/CombatBoard.cs` | Tableau `CombatUnit[2, 2, columns]` : **2 camps** (`Player`, `Enemy`) × **2 rangs** (`Front`, `Back`) × **`N` colonnes**. |
| **Dimensions** | `Assets/_Project/Scripts/Gameplay/Run/RunEngine.cs`, `RunPlan.cs` | `ColumnsPerPlayer = 5`. **Solo** : `2 × 5 = 10` cases/camp. **Duo** : `2 × 10 = 20` cases/camp (colonnes `0..4` = J1, `5..9` = J2, `Owner(u) = StartColumn / 5`). |
| **Capacité déployée** | `Assets/_Project/Scripts/Gameplay/Run/RunBoard.cs` | Solo : `rank + 1` recrues + 1 héros (+ bannières d'expédition), soit jusqu'à **8 unités** (+ invocations dans la limite des 10 cases). Duo : `min(4, rank + 1)` recrues + 1 héros = **5 unités/joueur** (**10 alliés** max + invocations). |
| **Vis-à-vis** | `Assets/_Project/Scripts/Gameplay/Combat/UnitPlacement.cs`, `SkillEnums.cs` | La colonne `c` d'un camp fait face à la colonne `c` du camp adverse. Aucune distance entre rangs dans le calcul de proximité. |
| **Voisinage orthogonal** | `Assets/_Project/Scripts/Gameplay/Combat/Targeting.cs` (`L311`), `CombatSimulator.cs` (`L1285`) | `AreOrthogonalNeighbours(a, b)` : même rang & `|colA - colB| == 1`, **ou** autre rang & `colA == colB` (**3 voisins max** : gauche, droite, devant/derrière). |
| **Proximité & départages** | `Assets/_Project/Scripts/Gameplay/Combat/Targeting.cs` (`L330–392`), `CombatSimulator.cs` (`L352–367`, `L1044`) | `IsCloser` : `|col - caster.col|` → colonne la plus à gauche → `Front` → `Id`. Initiative à égalité (`ActsBefore`) : alternance camp → `Column` croissante → `Id`. Mort simultanée d'Esprits (`ResolveDeaths`) : `Column` puis `Row`. |
| **Malus hors rang** | `Assets/_Project/Scripts/Gameplay/Combat/CombatSimulator.cs` (`AttackOf`, `L723`), `CombatSettings.cs` (`L134`) | `OffRowAttackPenalty = 2` sur l'Offensif si `unit.Row != PreferredRow`. *Particularité actuelle* (`Assets/_Project/Scripts/Data/UnitData.cs`, `L94–104`) : `UnitData.ToDefinition()` laisse `PreferredRow == null` pour les recrues ordinaires ; seul le héros (`Camp.cs`) et certaines invocations le renseignent dans le simulateur. |
| **Déplacements en combat** | `Assets/_Project/Scripts/Gameplay/Combat/CombatSimulator.cs` (`L921–937`, `L1129–1187`) | Uniquement téléportations/échanges discrets émettant `CombatEventType.PositionChanged` : `SwapRows` (Front ↔ Back même colonne), `SwapWithCaster` (Roque), `Detour` (Gardiens du Labyrinthe → case libre la plus proche). |
| **Invocations** | `Assets/_Project/Scripts/Gameplay/Combat/CombatBoard.cs` (`TryFindFreeCell`), `CombatSimulator.cs` (`Summon`) | `NearCaster` : rang préféré puis autre rang, distance de colonne croissante (gauche avant droite). `LeftmostFrontRow` : colonne 0 avant puis arrière. Échoue silencieusement si le camp est plein. |
| **Terrains** | `Assets/_Project/Scripts/Gameplay/Combat/TerrainCell.cs`, `Encounter.cs`, `LastingEffect.cs`, `CombatSimulator.cs` | 7 types (`Altar`, `Thorns`, `Mist`, `Spring`, `Frost`, `Embers`, `Rune`), 2 à 3 cases tirées sur `(Side, Row, Column)`. Assignés au tic 0 (`ApplyTerrain`) ; ne changent en combat que si une unité subit `PositionChanged` avec `Botte de roque`. |
| **Présentation phase 1** | `Assets/_Project/Scripts/UI/PrototypeBoard.cs`, `PrototypeLivingCombat.cs`, `PrototypePortraits.cs`, `PrototypeStrikes.cs` | Vue de côté (`640×360` logique, ×2 = `1280×720`, `DesktopBoardScale = 0.87f`), quinconce via `CaseFeet`. En phase 1, les mêlées (`StrikeStyle.IsMeleeFighter`) marchent visuellement vers un poste de contact autour de leur cible (`PlanContact` + `Separate`), sans jamais modifier les cases ni les timings du simulateur. |

---

### 1.2 Inventaire exhaustif des règles, compétences, familles et systèmes lisant la position

#### A. Règles de ciblage (`TargetRule`), portées (`EffectScope`) et déclencheurs (`SkillTrigger`)

*Fichiers : `Assets/_Project/Scripts/Gameplay/Combat/SkillEnums.cs`, `Targeting.cs`, `CombatSimulator.cs`, `RunBoard.cs`.*

| Catégorie | Symboles exacts | Lecture de la position |
|---|---|---|
| **Rangs (`Front` / `Back`)** | `TargetRule.EnemyMelee`, `EnemyBackRowFirst`, `EnemyBackRowLowestHealth`, `EnemyFrontRow`, `EnemyFrontOnly`, `AllyFrontRow`, `EffectScope.AlliedFront`, `EffectKind.SwapRows`, `UnitDefinition.PreferredRow` | Filtre strict sur `BoardRow.Front` ou `BoardRow.Back`, repli vers l'autre rang, ou inversion `Front ↔ Back` dans la même colonne. |
| **Colonnes & vis-à-vis** | `TargetRule.EnemyColumn`, `EnemyTwoColumns`, `EnemyRangedColumn`, `EnemyBehindShieldedFront`, `EffectScope.AlliedColumn`, `EffectScope.DirectFront`, `EffectScope.OtherFront` | Sélectionne les 2 rangs d'une colonne, compare `target.Column == caster.Column`, vérifie la colonne face à chaque avant allié protégé (`EnemyBehindShieldedFront`), ou teste si les 2 rangs de la colonne visée sont occupés (`EnemyRangedColumn`, bonus +10 dégâts). |
| **Voisins orthogonaux** | `TargetRule.EnemySplash`, `SelfAndAdjacentAllies` (même rang ±1 col), `AdjacentAllyMostHealthLost` (même rang ±1 col sinon autre rang même col), `EnemyIsolated` (0 voisin orthogonal), `SkillTrigger.AdjacentAllyHealthAtOrBelow`, `EffectScope.AdjacentAllies`, `EffectScope.SelfAndNeighbours`, `SkillDefinition.ExtraTargets` | Lit `AreOrthogonalNeighbours(a, b)` ou `Row == caster.Row && |Δcol| == 1` au moment de l'exécution. |
| **Proximité par colonne** | `EnemyRanged`, `AllyMostWounded`, `AllyMostHealthLost`, `AllyWithUnitId`, `Taunt` (plusieurs provocateurs), départages de `EnemyLowestHealth`, `EnemyHighestMana`, `EnemyHighestAttack` | Utilise `IsCloser` (`|Δcol|`, gauche, avant, `Id`) ou `IsLeftThenFront` (`Column`, `Row`, `Id`). |

#### B. Unités et compétences lisant explicitement la position

*Fichiers : `Assets/_Project/Editor/PrototypeGenerator.cs`, `Assets/_Project/Scripts/Data/PrototypeManor.cs`, `Assets/_Project/Scripts/Gameplay/Run/Camp.cs`.*

> **Note de cadrage** : Sur les 87 unités, **toutes** les mêlées (43 unités hors `orsolf-ombre`) ont un Offensif `EnemyMelee`, et **toutes** les unités distance standards (38 unités hors `rayat` et `fou`) ont un Offensif `EnemyRanged`. Le tableau ci-dessous recense **toutes les compétences allant au-delà de l'Offensif générique** (rangs, colonnes, voisins, swaps, placements spéciaux).
> Par ailleurs, les **76 Éveils 3★** (`Assets/_Project/Scripts/Data/PrototypeAwakenings.cs`) utilisent tous `OpeningAllies` ou `OpeningEnemies` (camp entier) : **aucun Éveil 3★ ne lit la position**.

| Unité (`Id`) | Fichier source | Compétence(s) & règle de position exacte |
|---|---|---|
| **Raider Brok** (`brok`) | `PrototypeGenerator.cs` (`L114–116`) | Déf. *Mur de terre* (`SelfAndAdjacentAllies`) ; Ult. *Tourbillon enragé* (`EnemyFrontRow`). |
| **Thierry** (`thierry`) | `PrototypeGenerator.cs` (`L117–119`) | Ult. *Charge de Razolnilas* (`EnemyColumn`). |
| **Ignaf** (`ignaf`) | `PrototypeGenerator.cs` (`L120–122`) | Ult. *Éboulement d'Onyxguard* (`EnemyFrontRow`). |
| **Haraald** (`haraald`) | `PrototypeGenerator.cs` (`L123–126`) | Déf. *Provocation* (`AdjacentAllyHealthAtOrBelow`) ; Ult. *Rempart* (`AllyFrontRow`). |
| **Ryujin** (`ryujin`) | `PrototypeGenerator.cs` (`L151–155`) | Ult. *Grain de Port-Vaillant* (`EnemyColumn`). |
| **Eldrichter** (`eldrichter`) | `PrototypeGenerator.cs` (`L156–159`) | Ult. *Les portes de StoneGuard* (`AllyFrontRow`). |
| **Gileon Aebald** (`gileon`) | `PrototypeGenerator.cs` (`L170–174`) | Ult. *Les heures de verre* (`EnemyFrontRow`). |
| **Dalleva** (`dalleva`) | `PrototypeGenerator.cs` (`L175–180`), `Targeting.cs` (`L117–129`) | Ult. *La voûte tient* : bouclier sur `AlliedFront` + dégâts sur `EnemyBehindShieldedFront` (colonne en face de chaque avant allié déjà protégé). |
| **Don Gabriel** (`don-gabriel`) | `PrototypeGenerator.cs` (`L186–190`), `CombatSimulator.cs` (`L591–599`) | Ult. *Charge céleste* : dégâts `EnemyFrontRow` + soin `EffectScope.AlliedColumn` (sa propre colonne). |
| **Mère Braisière** (`mere-braisiere`) | `PrototypeGenerator.cs` (`L196–201`), `CombatSimulator.cs` (`L578–589`, `L633`) | Ult. *La grande flambée* : soin `SelfAndNeighbours` + dégâts `EnemyFrontOnly` (+6 dégâts par voisin soigné, max 3). |
| **Virecric** (`virecric`) | `PrototypeGenerator.cs` (`L202–208`), `CombatSimulator.cs` (`L642–646`) | Ult. *À toute volée* : `AllyFrontRow` avec `DirectFront` (allié devant lui dans sa colonne : +30 mana, +18 bouclier) vs `OtherFront` (+10 mana). |
| **L'Enversière** (`enversiere`) | `PrototypeGenerator.cs` (`L216–221`), `CombatSimulator.cs` (`L623–624`) | Ult. *L'autre côté* : `EnemyRangedColumn` (+10 dégâts si les 2 rangs de la colonne visée sont occupés). |
| **Elena** (`elena`) | `PrototypeGenerator.cs` (`L226–229`) | Ult. *Ordre de mission* (`AllyFrontRow`). |
| **Rayât** (`rayat`) | `PrototypeGenerator.cs` (`L230–233`) | Off. *Flèche de traque* (`EnemyBackRowFirst`) ; Ult. *Piste cachée* (`EnemyBackRowLowestHealth`). |
| **Toltaak** (`toltaak`) | `PrototypeGenerator.cs` (`L234–237`) | Ult. *Voix ennemie* (`EnemyColumn`). |
| **Harpie** (`harpie`) | `PrototypeGenerator.cs` (`L247–250`) | Ult. *Fausse note* (`EnemyFrontRow`). |
| **Canon à éther** (`canon`) | `PrototypeGenerator.cs` (`L264–267`) | Ult. *Rayon d'éther* (`EnemyColumn`). |
| **Herdoick** (`herdoick`) | `PrototypeGenerator.cs` (`L274–277`) | Ult. *Plan de bataille* (`AllyFrontRow`). |
| **Peikko** *(recrue)* (`peikko`) | `PrototypeGenerator.cs` (`L278–281`) | Ult. *Tourelle instable* (`EnemySplash`). |
| **Le Nalthevos** (`nalthevos`) | `PrototypeGenerator.cs` (`L286–289`) | Ult. *Pleine vapeur* (`EnemyFrontRow` + `EffectKind.SwapRows`). |
| **Tavernier** (`tavernier`) | `PrototypeGenerator.cs` (`L290–294`) | Ult. *Soupe brûlante* (`SelfAndAdjacentAllies` + `EffectScope.MeleeEnemy`). |
| **Ricksack** (`ricksack`) | `PrototypeGenerator.cs` (`L295–298`) | Ult. *À la vôtre !* (`AllyFrontRow`). |
| **Fab** *(recrue)* (`fab`) | `PrototypeGenerator.cs` (`L313–315`) | Ult. *Rugissement du lion* (`AllyFrontRow`). |
| **Yunnah** *(recrue)* (`yunnah`) | `PrototypeGenerator.cs` (`L321–325`) | Ult. *Flux et reflux* (`EnemyRanged` + `EffectKind.SwapRows`). |
| **Crocs-de-Suie** (`crocs`) | `PrototypeGenerator.cs` (`L330–334`) | Ult. *Grand pétard* (`EnemySplash` : `PrimaryTarget` + `SecondaryTargets`). |
| **Chandelier hanté** (`chandelier`) | `PrototypeGenerator.cs` (`L356–357`) | Ult. *Cire brûlante* (`EnemyFrontRow`). |
| **Chevalier noir** (`chevalier-noir`) | `PrototypeGenerator.cs` (`L375–379`) | Ult. *Charge* (`EnemyColumn`). |
| **Chandelier-mère** (`chandelier-mere`) | `PrototypeGenerator.cs` (`L390–393`) | Ult. P1 *Flammèches* (`EnemyFrontRow`). |
| **Spectre** (`spectre`) | `PrototypeGenerator.cs` (`L399–400`) | Ult. *Plainte* (`EnemyFrontRow`). |
| **Fou d'ébène** (`fou`) | `PrototypeGenerator.cs` (`L413`) | Off. *Attaque* (`EnemyBackRowFirst`). |
| **Dame Orélie** (`orelie`) | `PrototypeManor.cs` (`L125–127`) | Déf. *Les rayonnages s'ouvrent* (`SummonPlacement.LeftmostFrontRow`). |
| **Orsolf le Gisant** (`orsolf`) | `PrototypeManor.cs` (`L142–143`) | Périodique *Dalle du silence* (`EnemyFrontRow`). |
| **Orsolf, Ombre libérée** (`orsolf-ombre`) | `PrototypeManor.cs` (`L130–132`) | Off. *Griffe d'ombre* (`EnemyBackRowFirst`). |
| **Arbres des 7 héros titulaires** | `Assets/_Project/Scripts/Gameplay/Run/Camp.cs` (`L167–533`) | **Aurun** : T2 opt1 (`PreferredRow=Back`, `EnemyBackRowFirst`), T3 opt1 (`SelfAndAdjacentAllies`), T4 opt1 (`EnemyColumn`). **Dagslys** : T2 opt2 (`EnemyBackRowLowestHealth`), T3 opt1 (`AdjacentAllies`), T4 opt2 (`EnemyColumn`). **Peikko** : T2 opt1 (tourelle `EnemyBackRowLowestHealth`), T4 opt2 (`EnemySplash`). **Dorchadas** : T1 opt2 (`AdjacentAllies`), T2 opt2 (`EnemyBackRowLowestHealth`). **Fab** : T1 opt2 & T3 opt1 (`AdjacentAllies`), T4 opt1 (`AllyFrontRow`). **Lysanne** : T1 opt2 & T3 opt2 (`AdjacentAllies`), T4 opt2 (`AllyFrontRow`). **Yunnah** : T1 opt2 (`AdjacentAllies`), T2 opt2 (`EnemyBackRowFirst`), T3 opt2 (`SelfAndAdjacentAllies`), T4 opt1 (`EnemyColumn` + `SwapRows`). |

#### C. Familles, synergies, combos, reliques, objets, pactes et IA ennemie

| Système | Élément | Fichiers sources | Dépendance de position exacte |
|---|---|---|---|
| **Familles** (8 sur 10) | **Terre** (2/4) | `RunCombat.cs` (`L492`), `FamilyDepth.cs` (`L96`) | Palier 2/4 : bouclier aux Terre en `Front` ; palier 4 : +4 bouclier au `Back` au 1er Ultime. |
| | **Néant** (2/4) | `RunCombat.cs` (`L516`), `FamilyDepth.cs` (`L98`) | Palier 2 : Offensif basculé en `EnemyBackRowFirst` ; palier 4 : drain mana sur le `Back` ennemi. |
| | **Peuple gobelin** (4) | `FamilyDepth.cs` (`L99`) | Palier 4 : +8 mana au `Front` allié au 1er Ultime. |
| | **Céleste** (4) | `FamilyDepth.cs` (`L102`) | Palier 4 : soin +5 PV au `Front` allié au 1er Ultime. |
| | **Atelier de Gromvir** (2/4) | `CombatSimulator.cs` (`L221–227`), `FamilyDepth.cs` (`L83`) | `Remontage` (2) : +25 mana à l'allié en `Front` dans la même colonne qu'un artisan en `Back` ; palier 4 : +12 mana au `Back`. |
| | **La Chope salée** (2) | `CombatSimulator.cs` (`L438–445`) | `Tournée` (2) : au 1er Offensif de chaque membre, soigne ses voisins orthogonaux (`AreOrthogonalNeighbours`). |
| | **Ordre du Dernier Rempart** (2/4/6) | `CombatSimulator.cs` (`L65–70`, `L909–915`), `FamilyDepth.cs` (`L66–68`) | `Relève` (2) : bouclier aux voisins orthogonaux ; (4) bouclier au `Front` ; (6) esquive au `Back`. |
| | **Gardiens du Labyrinthe** (2/4) | `CombatSimulator.cs` (`L921–937`), `FamilyDepth.cs` (`L75`) | `Détour` (2) : déplace vers la case libre la plus proche (`1 + |Δcol|` sur l'autre rang) ; (4) ralentit le `Front` ennemi. |
| | **Esprits** (2) | `CombatSimulator.cs` (`L1044`, `L1064`) | Départage colonne/rang en cas de morts simultanées ; l'écho `bouderie-*` réapparaît sur `(dead.Row, dead.Column)`. |
| | **Traits légendaires (5/9)** | `PrototypeGenerator.cs` (`L481–512`) | `Claveau` (Dalleva), `Pégase de lumière` (Don Gabriel), `Flambée` (Mère Braisière), `Sonnerie` (Virecric), `Double reflet` (L'Enversière). |
| **Combinaisons d'Ultimes** | `Vapeurs`, `Racines`, `Éclats` (+ tous avec `Prisme d'écho`) | `Assets/_Project/Scripts/Gameplay/Combat/UltimateCombo.cs` (`L157–213`) | Propagation/éclaboussure sur `Targeting.AreOrthogonalNeighbours` autour de la cible (ou du soigné pour `Aurore` + `Prisme d'écho`). |
| **Reliques d'expédition** | `SootFuse`, `CrackedVial`, `GromvirWhistle`, `SurveyorCompass`, `RevenantBell` | `CombatSimulator.cs`, `RunCombat.cs` (`L232–249`, `L456`, `L483`), `Encounter.cs` (`L58`) | Propagation/explosion sur voisins orthogonaux (`SootFuse`, `GromvirWhistle`), ennemi le plus proche (`CrackedVial`), ajout/doublement de cases terrain (`SurveyorCompass`), bonus sur l'unité la plus à gauche (`RevenantBell`). |
| **Objets moteurs** | `CastlingBoot`, `OverdriveGear`, `EchoPrism`, `ChameleonSeal` | `Items.cs`, `CombatSimulator.cs` (`L398–409`), `RunCombat.cs` (`L252–264`), `UltimateCombo.cs` (`L157–213`) | `OverdriveGear` avance le voisin de colonne (`otherRow, col`) ; `ChameleonSeal` emprunte l'élément du voisin de colonne ; `EchoPrism` duplique sur un voisin orthogonal ; `CastlingBoot` réapplique le terrain sur `PositionChanged`. |
| **Terrains & Contres** | 7 terrains + 13 Contres | `TerrainCell.cs`, `Encounter.cs`, `ManorRules.cs` | Placement contraint par rang (`Break`/`Tide` = `Front`, `Guard`/`Reap`/`Hook` = `Back`) ou vis-à-vis de colonne (`Counter.Column` *Tenaille*). |
| **Pactes (M5)** | `Passage`, `Mask`, `Legacy`, `Breath` | `ManorRules.cs` (`L30–38`), `Encounter.cs` (`L27–42`, `L69–87`) | `Passage` : 1er `Back` à gauche ; `Mask` : 1er `Front` à gauche ; `Legacy` & `Breath` : allié le plus proche par distance Manhattan `|Δcol| + Δrow`. |
| **IA ennemie & Run** | `RivalScout`, `RivalPlacement`, `RunCombat.Arrange`, `RunBoard.ReadTeam`, `ApplyCombatResult`, `ExplainDefeat` | `Rival/RivalScout.cs`, `Rival/RivalPlacement.cs`, `RunCombat.cs` (`L111–219`, `L617–697`), `RunBoard.cs` (`L38–85`) | Scout et contre-placement par colonne (`TopAttackFront`, `FragileFront`, `FragileBack`, ordre `{2,1,3,0,4}`), placement sur terrains, couverture coop en préparation, suivi des unités par `(StartRow, StartColumn)`, diagnostic « ton premier rang est tombé ». |

**Bilan chiffré de l'emprise positionnelle** : **33 fiches d'unités** + **7 arbres de héros** + **8 familles** + **5 traits légendaires** + **3 combos (+ Prisme)** + **5 reliques** + **4 objets moteurs** + **4 pactes** + **7 terrains** + **3 modules d'IA ennemie** lisent explicitement `(Row, Column)` ou `AreOrthogonalNeighbours`.

---

## 2. Trois options chiffrées pour le plateau en phase 2

### 2.1 Comparaison détaillée

| Critère | Option A — Grille `2×5`/`2×10` conservée, visuel enrichi (Phase 1+) | Option B — Grille tactique agrandie avec déplacements réels (Hexagones ou Carrés façon TFT) | Option C — Espace continu en virgule fixe (Q16.16 / millicases) |
|---|---|---|---|
| **Principe** | `CombatSimulator` inchangé. On enrichit la mise en scène : sauts d'assassins, encerclement amélioré, VFX centrés sur les positions mobiles, nouvelles animations et HUD. | Arène unifiée plus grande (ex. **hexagones `6×5` solo / `8×6` duo**). Les unités ont une **portée en cases** et se déplacent réellement case par case (`CombatEventType.UnitMoved`) avec pathfinding déterministe. | Coordonnées entières fines `(x, y)` (1 case = 1 000 unités), rayons de collision, portées en `dx² + dy² ≤ R²`, déplacement pas-à-pas ou ticks fixes (20 Hz) avec steering/répulsion déterministe. |
| **Sensation « vraie mêlée TFT »** | **Partielle (illusion)** : les tanks ne bloquent pas physiquement un passage, un tir en colonne touche des unités déjà parties ailleurs (dissonance visuelle). | **Authentique** : front qui avance et bloque, contournement par les flancs, portée réelle des tireurs/lances, AoE centrées sur la vraie mêlée, terrains contestés au centre. | **Très fluide** visuellement, mais sensation plus « RTS / auto-brawler » que jeu de plateau tactique ; les portées et zones deviennent moins lisibles avant le combat. |
| **Coût dev (hors art)** | **5 à 8 j·h** | **22 à 34 j·h** (découpable en 4–5 lots jouables) | **42 à 65 j·h** |
| **Déterminisme (PC / ARM)** | **Nul (0 risque)** : `CombatFingerprint` intact. | **Maîtrisé (faible)** : 100 % entiers (coordonnées axiales `(q, r)`), BFS/A* déterministe avec ordre de directions fixe et départage par `Id`. Volume du journal +25 à +40 %. | **Élevé** : multiplication d'événements ou pas de 50 ms (600 ticks/combat), `CombatFingerprint` lourd, risque d'oscillations/blocages de steering en virgule fixe, surcharge CPU sur mobile pour `HoldUltimate` (recalcul depuis `t=0`). |
| **Coop Lockstep (`LockstepPeer`)** | **Inchangé** (protocole `16`). | **Faible** : protocole `16 → 17`, sauvegarde `v14 → v15`. Aucune commande de combat ajoutée (`HoldUltimate` et préfixe restent valides). | **Moyen à élevé** : même protocole de commandes, mais recalcul `ApplyHold` plus lent et vérification de préfixe plus lourde. |
| **Compétences & systèmes à réécrire** | **0** dans le moteur (quelques ajustements VFX dans `PrototypeStrikes.cs`). | **~33 unités + 7 héros + 8 familles + 4 objets + 5 reliques** : la majorité garde son intention via 4 primitives propres (`HexNeighbors`, `HexLine`, `HexCone/Arc`, `PushPull`), mais chaque règle doit être testée. | **Quasi-totalité** des 33 unités + 8 familles + 4 objets + terrains + pactes + `Targeting.cs` à redéfinir en rayons/cônes/distances continues ; perte de la notion simple de « voisin » ou « colonne ». |
| **Équilibrage (`BALANCE.md`)** | **0 impact** (les courbes M0–M5 restent valides). | **Impact fort (maîtrisable)** : le temps de marche donne un premier coup gratuit aux tireurs → compensé par portée réaliste, coût de pas réduit (`BasicActionCost / 2`), et passe `RunSimulation` sur 10 000+ graines. | **Impact massif** : bouleverse complètement la cadence de la frise, le DPS effectif des mêlées (temps d'encerclement/contournement variable) et toutes les valeurs des 22 rounds et M0–M5. |
| **IA ennemie (Rival)** | **0 impact**. | **Modéré** : `RivalScout`, `RivalPlacement` et `RunCombat.Arrange` s'adaptent naturellement si la zone de déploiement reste en 2 rangs (`Front`/`Back`) ; seules les colonnes de vis-à-vis et le contrôle des terrains centraux évoluent. | **Élevé** : `RivalPlacement` et `Arrange` doivent être repensés pour un positionnement spatial continu ; difficile à prédire et à déboguer. |
| **Tutoriel & Découverte** | **0 à 1 j·h**. | **Modéré (2 j·h)** : `Lesson.Ranks` et `Lesson.Preview` restent valides (avant/arrière), ajout d'une ligne sur la portée / zone centrale. | **Élevé** : exige d'expliquer portées en mètres/cercles, rayons de collision et déplacements libres. |
| **Mobile (`780×360`, 20:9)** | **Déjà validé**. | **Bon en solo (`6×5`), vigilant en duo (`8×6`)** : cases hex faciles à viser au doigt en préparation (≥ 44 px), mais nécessite de compacter les barres en mêlée 10v10 et de garder la zone de jeu dans le 16:9 central. | **Risqué** : placement précis au doigt sans grille frustrant ; en duo 20 unités s'agglutinent en tas serré illisible sur écran 6 pouces. |

### 2.2 Choix géométrique interne à Option B : Hexagones vs Carrés

Si l'on choisit l'Option B, **la grille hexagonale** (coordonnées axiales entières `(q, r)`) surpasse la grille carrée pour Dernier Rempart :
1. **Isotropie de distance** : chaque case a **6 voisins à distance exacte 1** (pas de biais diagonal √2 comme en grille carrée où 4 voisins créent des goulots et 8 voisins rendent les diagonales trop longues).
2. **Cohérence immédiate avec le jeu actuel** : `PrototypeBoard.cs:CaseFeet` place déjà les rangs **en quinconce** pour éviter que les silhouettes ne se masquent les unes les autres ! Une grille hexagonale *flat-top* ou *pointy-top* orientée gauche-droite reproduit exactement ce quinconce naturellement.
3. **Encerclement de mêlée supérieur** : jusqu'à 6 attaquants peuvent encercler un boss (`Orsolf`, `Golem d'ossements`) sans que le 4e reste coincé en diagonale.

**Dimensions recommandées pour Option B (Hexagones)** :
- **Solo : 6 colonnes × 5 lignes (30 hexagones)**
  - Colonnes `0–1` (10 hexagones) : **déploiement allié** (`Back` = col 0, `Front` = col 1) — *conservation 1-à-1 des 10 cases actuelles !*
  - Colonnes `2–3` (10 hexagones) : **arène neutre / mêlée centrale** (où apparaissent des terrains contestés `Autel`, `Source`, `Braises` à conquérir pendant le combat !).
  - Colonnes `4–5` (10 hexagones) : **déploiement ennemi** (`Front` = col 4, `Back` = col 5) — *conservation 1-à-1 des 22 vagues de `RunPlan.Long22` !*
- **Duo : 8 colonnes × 6 lignes (48 hexagones)** *(ou `6 × 8` si l'on privilégie la hauteur — à tester sur `1280×720` et mobile)*
  - Colonnes `0–1` : 12 hexagones de déploiement allié (**6 par joueur** : 3 lignes hautes J1, 3 lignes basses J2, pour 5 unités max par joueur → zéro blocage, 1 case libre minimum même au plafond, les deux moitiés se touchent au milieu).
  - Colonnes `2–5` (ou `2–3` en `6×8`) : **arène de mêlée centrale** plus large pour absorber 10v10 sans embouteillage.
  - Colonnes `6–7` : 12 hexagones de déploiement ennemi.

*(Variante « Contact rapide » à 5 colonnes en solo : 2 allié + **1 neutre** + 2 ennemi = mêlée dès le 1er pas, avantage tireurs minimisé. Question soumise à Woody en §5.)*

### 2.3 Recommandation et découpage en lots livrables

**Recommandation : Option B — Grille hexagonale tactique** (déploiement conservé sur 2 rangs Avant/Arrière + arène neutre centrale + déplacements réels `UnitMoved` + portée en hexagones).
C'est la seule option qui livre la **vraie mêlée tactique façon TFT** demandée par Woody tout en préservant :
- le déterminisme entier multiplateforme et `LockstepPeer`,
- les 22 vagues écrites de `RunPlan.Long22` et les 7 héros,
- la simplicité de préparation à 2 rangs (PC et mobile),
- et 100 % du travail visuel livré en phase 1 (`PrototypeLivingCombat.cs`, horloge continue, tri Y).

#### Découpage en 5 lots livrables (chaque lot compilable, testable et jouable)

| Lot | Contenu livrable | Périmètre technique | Critère de fin « lot jouable » | Charge estimée |
|---|---|---|---|---:|
| **Lot 1 — Arène hex & locomotion réelle** | `HexCoord` (entiers), nouveau `CombatBoard` hex (`6×5` solo / `8×6` duo), `UnitDefinition.Range` (`1` mêlée, `2` lance, `3–4` distance), `CombatEventType.UnitMoved`, pathfinding BFS/A* déterministe (pas = `60 / Speed` tics), pont `PrototypeLivingCombat` piloté par `UnitMoved`. | `Gameplay/Combat`, `UI/PrototypeBoard.cs`, `UI/PrototypeLivingCombat.cs`, `Network/LockstepPeer.cs` (protocole 17). | Un combat solo et duo se joue de bout en bout avec de vrais déplacements case par case, blocages de ligne et portées réelles. 100 % déterminisme vérifié. | **7–10 j·h** |
| **Lot 2 — Compétences, familles, objets & terrains hex** | Réécriture des 33 unités, 7 arbres de héros, 8 familles, 3 combos, 5 reliques, 4 objets moteurs et 4 pactes sur primitives hex (`HexRing(1)`, `HexLine`, `HexArc`, `PushPull`). Terrains contestés au centre (activés à l'entrée dans l'hexagone). Règles « au départ » (`Remontage`, `Terre 2`, `Cachet`) lues au tic 0 ; règles « en combat » (`Tournée`, `Relève`, `Flambée`, `Prisme`) lues sur les voisins hex actuels. | `Targeting.cs`, `CombatSimulator.cs`, `FamilyDepth.cs`, `UltimateCombo.cs`, `Encounter.cs`, `TerrainCell.cs`, `RunCombat.cs`. | Tous les archétypes de `combos-casses.md` et les 33 unités fonctionnent et sont couverts par tests EditMode dédiés. | **8–12 j·h** |
| **Lot 3 — IA ennemie, tutoriel & rééquilibrage** | Adaptation `RivalScout`, `RivalPlacement`, `RunCombat.Arrange` (prise en compte portée + terrains centraux), mise à jour `Lesson.Ranks`/`Lesson.Preview`, et campagne `RunSimulation` (10 000+ graines M0–M5 solo/duo) pour recaler PV/ATQ/vagues et durées de combat. | `Gameplay/Run/Rival/`, `RunCombat.cs`, `RunPlan.cs`, `UI/Preparation.cs`, `Tests/EditMode/`. | Taux de victoire M0 solo/duo dans les bornes `BALANCE.md`, zéro blocage infini, autoshots solo/duo verts. | **5–8 j·h** |
| **Lot 4 — Refonte barres de vie & HUD de combat** | Mise en œuvre de la maquette validée en §4 : `_platesLayer`, barre PV graduée + bouclier fusionné + traînée de dégâts, mana + charge, badge étoiles/propriétaire J1/J2, rangée d'altérations haute, étiquette au survol, barre de Boss en haut d'écran, solveur anti-collision. | `UI/PrototypeCombatView.cs`, `PrototypePortraits.cs`, `PrototypeUnitBubble.cs`, `Prototype.uss`, `PrototypeShots.cs`. | 0 chevauchement stationnaire de plaques, lisibilité validée 720p/1080p/mobileHud en solo et duo 10v10 + combat de Boss. | **4–6 j·h** |
| **Lot 5 — Refonte animations (vagues P1 → P5)** | Mise à jour `decouper_animations.py` (mode multi-planches + QA auto) et `PrototypeAnimations.cs` (`walk`, `run`, `skill`, `victory`), puis production et intégration progressive des 87 unités par vagues (§3.4). | `docs/sources/art/antigravity/decouper_animations.py`, `UI/PrototypeAnimations.cs`, `Assets/_Project/Art/...`. | Chaque vague est immédiatement visible et jouable sans bloquer les suivantes (repli procédural propre). | **2 j·h code + 25–60 h art** |

---

## 3. Refonte des animations

### 3.1 État actuel des 87 unités

D'après l'audit de la base (`PrototypeGenerator.cs`, `PrototypeManor.cs`, `Camp.cs`, `docs/design/combat-vivant.md` §3) :
- **87 identifiants** au catalogue : **52 jouables** (24 mêlées, 28 distance/soutien), **29 ennemis** (16 mêlées, 13 distance/soutien), **6 invocations** (4 mêlées, 2 distance).
- **70 unités** disposent de 5 planches (`idle` 4f, `attack` 5f, `hit` 2f, `death` 4f, `ultimate` 4f = 19 frames) découpées par `decouper_animations.py`.
- **17 unités** n'ont aucune planche (`Anim/<id>/` absent : 12 ennemis dont `guerrier` et `petit-slime` dès R1–R2, et 5 invocations).
- **0 unité sur 87** n'a de planche `walk`, `run`, `skill` ou `victory`.
- **3 défauts QA connus** sur `hit` frame 1 quasi vide/tronquée : `invite`, `kobold`, `orsolf`.

### 3.2 Liste des 9 clips par unité, cadence et règles de déclenchement

| # | Clip (`clé JSON`) | Usage en jeu | Boucle | Images | Durée/img (ms) | Cadence ≈ | Événement JSON | Repli / Exemption |
|---|---|---|:-:|:-:|---:|---:|---|---|
| 1 | **`idle`** | Repos sur la case, attente entre actions | Oui | **4** | `240–260` | ~4 FPS | — | Requis (100 % des unités) |
| 2 | **`walk`** | Déplacement d'1 case, repositionnement, retour de fin de combat | Oui | **6** | `110` (660 ms) | ~9 FPS | `step: [110, 440]` | Exempté sur unités fixes (`tourelle-feu`, `tourelle-poison`) |
| 3 | **`run`** | Sprint de mêlée / traversée ≥ 2 cases / charge / assassin | Oui | **4** | `85` (340 ms) | ~12 FPS | `step: [85, 255]` | Repli `walk` ×1,35 pour unités lentes ou pure distance |
| 4 | **`attack`** | Offensif de base (frappe, tir, projectile) | Non | **5** | `110, 90, 80, 130, 140` (550 ms) | ~9 FPS | `release: 200` | Requis (100 % des unités) |
| 5 | **`skill`** | Défensif (Spécial), Périodique, ou impulsion d'Éveil 3★ | Non | **4** | `110, 100, 120, 150` (480 ms) | ~8 FPS | `release: 210` | Repli `attack` pour monstres de base sans Spécial/Périodique |
| 6 | **`ultimate`** | Ultime (et Phase 2 des boss) | Non | **5** | `140, 120, 110, 150, 220` (740 ms) | ~7 FPS | `burst: 370` | Repli `skill` ou `attack` si `Ultimate == null` |
| 7 | **`hit`** | Coup reçu (couplé au recul + flash blanc 1 frame) | Non | **2** | `85, 135` (220 ms) | ~9 FPS | — | Requis (corriger `invite`, `kobold`, `orsolf`) |
| 8 | **`death`** | Chute / dissolution au KO (dernière pose maintenue) | Non | **4** | `110, 130, 150, 650` | ~7 FPS | — | Requis (100 % des unités) |
| 9 | **`victory`** | Pose de triomphe brève (`0,6–0,8 s`) à la fin d'un combat gagné | Oui (ou hold) | **4** | `150, 140, 160, 280` | ~6 FPS | — | Prioritaire sur les 52 jouables ; repli `idle` pour ennemis/invocations |

**Total par unité complète** : **38 frames** (contre 19 aujourd'hui). Pour les ennemis sans Spécial/Ultime ni pose de victoire (ex. `guerrier`, `rats`, `petit-slime`), le kit utile descend à **21–25 frames** ; pour les tourelles fixes (`tourelle-feu`, `tourelle-poison`), **15 frames**.

### 3.3 Format des planches et évolution du pipeline (`decouper_animations.py`)

**Contrainte critique de génération IA** : au-delà de **5 rangées** dans une seule image générée, la cohérence de silhouette chute, chaque sprite perd en définition et les rangées empiètent les unes sur les autres. Il faut donc **scinder en 2 planches de 4 à 5 rangées** plutôt qu'une planche unique de 9 rangées :

- **Format Planche A — « Combat » (5 rangées, fond magenta `#FF00FF` ou vert `#00FF00` si sprite rose, personnage tourné vers la droite)** :
  - R1 `idle` (4) · R2 `attack` (5) · R3 `skill` (4) · R4 `ultimate` (5) · R5 `hit` (2) → **20 frames**.
- **Format Planche B — « Mouvement & Issues » (4 rangées, même master `<id>_0.png` en référence)** :
  - R1 `walk` (6) · R2 `run` (4) · R3 `death` (4) · R4 `victory` (4) → **18 frames**.
- **Format alternatif « Planche Extension » (pour les 70 unités déjà animées en 5 clips)** :
  - Une seule planche de **4 rangées** : R1 `walk` (6) · R2 `run` (4) · R3 `skill` (4) · R4 `victory` (4) → **18 frames**, fusionnée directement avec les 5 planches existantes.

#### Pipeline de production et mises à jour requises

1. **Master de référence** : `<id>_0.png` (fixe la hauteur cible `target` et la palette quantifiée 64 couleurs + contour `OUTLINE = (17, 12, 38, 255)`).
2. **Génération IA (déclarée dans la fiche Steam AI)** : génération de la Planche Extension (pour les 70 unités existantes) ou de Planche A + Planche B (pour les 17 manquantes / refontes), toujours avec `<id>_0.png` fourni en image de référence.
3. **Évolution de `docs/sources/art/antigravity/decouper_animations.py`** :
   - Ajouter un paramètre de profil (`--layout full-a`, `full-b`, `extension`) et une option `--merge-existing` qui **recalcule un canevas `(cw, ch)` et une ancre `[left, top]` uniques sur l'ensemble des 9 clips** (en relisant les planches déjà présentes dans `Anim/<id>/` si on ajoute l'Extension, sinon les pieds sauteraient entre `idle` et `walk` !).
   - Étendre `CLIPS` et `TIMING` aux 9 clips + événements `step` (pour déclencher poussière de pas et bruit de pas en rythme).
   - Ajouter un **contrôle QA bloquant** avant écriture :
     - rejet automatique si une frame a une `bbox` vide ou `< 15 %` de la surface d'`idle[0]` (détecte immédiatement les régressions type `invite`/`kobold`/`orsolf`),
     - vérification de l'alignement des pieds (`±1 px` sur `ground_px` pour `idle`/`walk`/`run`/`victory`),
     - vérification du contour sombre 1 px et de la palette commune issue de `<id>_0.png`.
4. **Évolution de `Assets/_Project/Scripts/UI/PrototypeAnimations.cs` et `PrototypePortraits.cs`** :
   - Ajouter `public Motion run, skill, victory;` dans `Motions` et `int[] step;` dans `Motion.Events`.
   - Priorité de machine à états par acteur : `Death > Ultimate > Skill > Attack > Hit > Run > Walk > Victory > Idle`, avec replis automatiques (`run ?? walk`, `skill ?? attack`, `victory ?? idle`) pour que la production progressive ne casse jamais rien.
   - Règle `.meta` Unity : import Point, RGBA32, `isReadable = true`, sans mipmaps ni compression, commité avec chaque PNG.

### 3.4 Ordre de production (87 unités, mêlées d'abord) et estimation

| Vague | Contenu | Unités | Planches *(Scénario Extension)* | Planches *(Scénario Refonte totale)* |
|---|---|---:|---:|---:|
| **Vague 1 — Mêlées sans aucun clip (P1)** | `guerrier`, `petit-slime`, `rats`, `pion`, `tour`, `majordome`, `araignee-tombes`, `veilleur`, `rejeton`, `objet-anime`, `maree` | **11** | 22 (A+B) | 22 (A+B) |
| **Vague 2 — Mêlées jouables précoces + ennemis Acte 1** | `auron`, `thierry`, `haraald`, `invite` *(+fix hit)*, `tronc`, `tavernier`, `kobold` *(+fix hit)*, `brok`, `elena`, `porte`, `fab` + `slime`, `goule`, `spectre`, `araignee` | **15** | 15 (Ext.) + 2 retouches | 30 (A+B) |
| **Vague 3 — Mêlées coût 3–5 & Boss mêlée** | `ignaf`, `nalthevos`, `nox`, `toltaak`, `seredon`, `nerath`, `eldrichter`, `primas`, `kelemis`, `dalleva`, `don-gabriel`, `mere-braisiere`, `sourdent` + `golem-os`, `chevalier-noir`, `gargouille`, `orsolf` *(+fix hit)*, `orsolf-ombre` | **18** | 18 (Ext.) + 1 retouche | 36 (A+B) |
| **Vague 4 — Distance / Soutien sans clip (P4)** | `fou`, `feu-follet`, `heraut`, `grimoire` (A+B) ; `tourelle-feu`, `tourelle-poison` (A seul, fixes) | **6** | 10 | 10 |
| **Vague 5 — Héros distance, recrues & boss distance (P5)** | 5 héros (`dagslys`, `peikko`, `dorchadas`, `lysanne`, `yunnah`) en priorité, puis 23 recrues distance + 9 ennemis/boss distance (`archer`…`varimas`) | **37** | 37 (Ext.) | 74 (A+B) |
| **Total catalogue** | **87 unités** | **87** | **102 planches** | **172 planches** |

**Estimation réaliste de charge** (base constatée sur les lots précédents : ~15 à 20 min par planche, incluant prompt, 1–2 retakes éventuels, passage dans `decouper_animations.py`, vérification visuelle et import `.meta` ; travail par paquets de 3 à 5 unités) :
- **Scénario Extension (recommandé)** : conserve les 70 kits existants (en corrigeant les 3 frames `hit` cassées) et ne génère que la Planche Extension + les 17 kits complets manquants → **102 planches ≈ 25 à 35 heures** (les **44 mêlées** Vagues 1–3 représentent **55 planches ≈ 14 à 18 heures** et transforment déjà 90 % du ressenti de combat).
- **Scénario Refonte intégrale (9 clips neufs partout)** : homogénéité parfaite entre anciens et nouveaux clips → **172 planches ≈ 45 à 60 heures**.

---

## 4. Refonte des barres de vie et de l'interface de combat

### 4.1 Diagnostic de l'existant (`PrototypeCombatView.cs`, `Prototype.uss`)

Six limites concrètes du HUD actuel deviennent bloquantes dès qu'une vraie mêlée se forme :
1. **Bouclier dissocié des PV** : le bouclier s'affiche en puce texte sur le flanc (`.shieldChip`), pas dans la barre de vie → impossible de jauger la survie réelle d'un tank d'un coup d'œil.
2. **Absence de graduations sur les PV** : un `Rat` (19 PV) et un `Golem d'ossements` (78 PV) ou `Orsolf` (520 PV) ont la même barre verte unie de `56 px`.
3. **Flancs encombrés qui percutent les voisins** : `.flankEffects` place des textes (`"Mana plein"`, `"Bloquée"`, `"Étourdi"`) et des puces sur le côté du sprite ; dès que deux mêlées sont côte à côte, les flancs s'écrasent.
4. **Étoiles cachées dans les pieds** : `.unitMarks` est ancré en bas à droite (`right: 6px; bottom: 4px`), masqué dès qu'une unité passe devant.
5. **Propriétaire J1/J2 invisible en coop** : depuis le retrait des socles (`#185`), aucune marque sur le combattant ne distingue les unités de J1 et J2 en mêlée.
6. **Boss banalisé & pas de nom au survol** : les boss partagent la même barre `56 px` sans repère de Phase 2 (`50 %`), et sur PC aucun nom n'apparaît au simple survol souris.

### 4.2 Principes fonctionnels communs (PC, mobile, boss, coop)

| Besoin | Règle de conception |
|---|---|
| **PV + Bouclier fusionnés** | Si `PV + Bouclier ≤ PVmax` : bouclier doré pâle `#FFE598` accolé à droite des PV. Si `PV + Bouclier > PVmax` : la piste se renormalise sur `PV + Bouclier` (PV à gauche, bouclier à droite avec liséré lumineux blanc-or). **Graduations** 1 px sombres tous les 25 PV (trait plus marqué tous les 100 PV ; au-delà de 250 PV, tous les 50 / 200 PV). **Traînée blanche/corail** (`0,28 s`, coupée si `_reduced`) sur perte de PV. |
| **Mana + Jauge d'action** | Piste Mana bleu azur `#58B8FF` sous les PV (masquée si `MaxMana == 0`). Quand pleine : **lueur dorée sur la bordure** (supprime le label texte `"Mana plein"`). Si bloquée (`Freeze`/`Mute`/`Charm`/`Stun`) : cadenas/barre violette sur la piste Mana. **Jauge d'action** : piste ambre `#FFCF64` de `2 px` collée tout en bas de la cartouche, grisée si étourdi/gelé. |
| **Étoiles, Éveil & Héros** | Déplacés des pieds vers le **cartouche gauche de la barre PV** : fond bronze (`★`), argent (`★★`), or (`★★★`) + losange doré si éveillé ; couronne + niveau (`N1–N5`) pour les héros titulaires. |
| **Altérations (12 effets + 5 statuts)** | Déplacées du flanc vers une **rangée compacte au-dessus de la barre PV** : **max 3 pastilles** `14×14 px` (icône + micro-chiffre en coin bas-droit), triées par priorité (`Contrôle > DoT > Débuff > Buff`), suivies d'une pastille `+N`. Les contrôles durs ajoutent un repère léger sur le sprite (givre/spirale/cœur/croix). |
| **Nom au survol (PC) & toucher (mobile)** | **PC** : survol souris = **étiquette légère instantanée** au-dessus de la plaque (`Nom · PV/Max (+Bouc.) · Mana/Max`), sans ouvrir la grosse bulle ; clic droit / `I` = ouvre `.unitBubble` complète. **Mobile** : appui court = étiquette 2,5 s ; appui long (450 ms) = `.unitBubble`. |
| **Mêlée dense & superpositions** | Toutes les plaques vivent dans un **calque dédié `_platesLayer`** au-dessus des sprites et sous `_fx` (aucune arme ne coupe une barre PV). Un **solveur de plaques** résout les collisions verticales (décalage max `±18 px` avec fin trait de rappel vers la tête si déplacé). L'acteur survolé, ciblé ou en Ultime remonte au premier plan (`BringToFront`). Les **invocations mineures** (`rats`, `araignee`, `petit-slime`, `objet-anime`, `tourelle-*`) utilisent une **mini-barre 38 px** (PV gradués seuls, sans badge étoile) pour aérer les mêlées 10v10. |
| **Boss & Mini-boss** | Grande **barre de Boss épinglée en haut du champ** (centrée sous le bandeau de round, `400 px` PC / `248 px` mobile) : portrait, nom + titre, PV chiffrés (`520/520 +60`), **encoche dorée de Phase 2 à `PhaseThreshold` (50 %)**, barre Mana + libellé de la prochaine Ultime/Périodique, et jusqu'à 6 pastilles d'altérations lisibles sans troncature. Sur le sprite du Boss lui-même : mini-repère discret seulement si plusieurs élites sont en scène. |
| **Coop Duo (sans socle au sol)** | Identification intégrée dans le cartouche gauche de la barre + bordure fine de piste : **J1 = cyan `#3DDCDC` + puce ronde `●`**, **J2 = orange `#FF8C42` + puce losange `◆`**, **Ennemi = cramoisi `#FF4D6D` + puce triangle `▲`**. Double codage couleur + forme (accessibilité daltonisme), respect strict de `#185` (aucun socle sous les pieds). |
| **Mobile (`780×360` / 20:9)** | Piste PV ≥ `10 px` logiques (≥ 20 px physiques à ×2), aucune chaîne texte < `12 px` sur les plaques, aucun chiffre PV sur les unités ordinaires (graduations seules ; chiffres dans la barre de Boss et l'inspection), boutons vitesse/retenue ≥ `44×44 px`, barre de Boss sur une seule ligne compacte. |

### 4.3 Deux propositions de maquettes

#### Maquette 1 — « Cartouche Tactique » *(esprit TFT, habillage Manoir)* — **Recommandée**

Ultra-compacte, pensée pour rester nette jusqu'en mêlée 10v10 et sur téléphone 6 pouces.

```text
         [🧪3] [🔥2] [+1]               <-- Rangée altérations (14x14, max 3 + surplus)
  +---+---------------------------+
  |●★★|███████████|████░░░░░▓▓▓▓▓|     <-- PV gradués (tous les 25/100 PV) + Bouclier doré intégré
  |   +---------------------------+
  |   |███████████████░░░░░░░░░░░|     <-- Mana (#58B8FF ; halo or si plein ; verrou si bloqué)
  +---+---------------------------+
       ▓▓▓▓▓▓▓▓▓▓▓▓▓░░░░░░░░░░░░░      <-- Jauge d'action (2 px ambre #FFCF64)
                    │                  <-- Micro-trait de rappel (affiché uniquement si plaque décalée)

  [Au survol PC / appui court mobile] :
         ┌─────────────────────────────┐
         │  Haraald ★★ · 42/55 (+14)  │
         └─────────────────────────────┘

  [Barre de Boss épinglée en haut du plateau] :
  ┌────┬──────────────────────────────────────────────────────┐
  │ 👑 │ Orsolf Haukke, le Gisant     412 / 520 (+60)   [P2▼] │
  │Port│ ████████████████████|████████|░░░░░░▓▓▓  [encoche 50%]│
  │rait│ ██████████████░░░░░░░░░░  Procession des Restants    │
  └────┴── [🧪4] [🔥2] [❄1] ──────────────────────────────────┘
```

- **Cotes exactes (unités logiques `1280×720`)** :
  - **Unité standard** : `74 × 19 px` PC (`68 × 21 px` mobile) — cartouche gauche `18 × 17 px` (couleur camp/joueur + étoiles `★/★★/★★★` ou `N1–N5` héros + point d'Éveil) + piste PV `54 × 9 px` (`11 px` mobile) + piste Mana `54 × 5 px` + piste Action `54 × 2 px`. Cadre 1 px `#1b1028`, fond `#120d1f` (opacité 92 %).
  - **Invocation mineure** : `40 × 8 px` (PV gradués + trait d'action `2 px`, sans cartouche gauche ni mana).
  - **Barre de Boss** : `416 × 52 px` PC (`256 × 38 px` mobile), centrée en `top: 68 px` PC (`44 px` mobile), bordure or `#c89856`, encoche Phase 2 triangulaire dorée à `left: 50%`.
- **Forces** : empreinte minimale (**−35 % de surface d'écran** vs l'actuel avec flancs), excellente résistance en duo 10v10 et sur mobile, lecture immédiate des PV/bouclier/mana/étoiles en un seul regard.
- **Limites** : esthétique plus « utilitaire / tactique » que le kit parchemin du reste du jeu ; les valeurs exactes PV/ATQ nécessitent le survol ou le clic.

#### Maquette 2 — « Médaillon Manoir » *(esprit jeu de plateau / Battlegrounds, kit bois prune & or)*

Met davantage en valeur l'identité de chaque figurine et les statistiques brutes, au prix d'une empreinte un peu plus haute.

```text
           [🔥2] [🧪3]                  <-- Altérations (max 2 + surplus)
      ╔═══════════════════════╗
  (⚔8)║ █████████████▓▓▓  42  ║(★2)     <-- Pastille ATQ à gauche, PV chiffrés + bouclier, médaillon ★/J1-J2 à droite
      ╠═══════════════════════╣
      ║ █████████░░░░░ · ▓▓▓░ ║         <-- Mana (gauche 70 %) + Jauge d'action (droite 30 %) sur 1 ligne
      ╚═══════════════════════╝

  [Barre de Boss ornée (kit-panneau 9-slice + arche)] :
  ╔═════════════════════════╦═══════════════════════════════════╗
  ║ [Portrait] Orsolf · P1  ║ ████████████▼█████▓▓  412 (+60)   ║
  ║  ⚔ 11 · 🛡 3 · V 3      ║ █████████░░░  Dalle du silence    ║
  ╚═════════════════════════╩═══════════════════════════════════╝
```

- **Cotes exactes (unités logiques `1280×720`)** :
  - **Unité standard** : `92 × 22 px` PC (`78 × 22 px` mobile — pastille ATQ masquée sur mobile), cadre 2 px prune `#3a2340` / or `#936544`, chiffre PV intégré (`11 px` bold avec contour `#1b1028`), médaillon circulaire `16×16 px` à droite portant la couleur J1/J2/Ennemi et le chiffre d'étoiles (`1`, `2`, `3` ou couronne).
  - **Invocation mineure** : `48 × 10 px` (barre PV + chiffre).
  - **Barre de Boss** : `460 × 58 px` PC (`272 × 42 px` mobile) utilisant le 9-slice `kit-panneau.png` existant.
- **Forces** : intégration artistique très forte avec le kit bois prune & or du Manoir ; lecture directe des PV chiffrés et de l'ATQ sans survol (utile pour les builds à croissance d'ATQ type `Balancier fou` ou `Clochette de rebond`).
- **Limites** : **+25 % plus large** que la Maquette 1 → le solveur anti-collision devra décaler plus souvent les plaques en duo 10v10 ; sur mobile, le chiffre PV dans la barre impose de rogner l'ATQ et réduit la visibilité des graduations.

#### Comparatif rapide & recommandation

| Critère | Maquette 1 — Cartouche Tactique | Maquette 2 — Médaillon Manoir |
|---|---|---|
| Lisibilité mêlée dense (duo 10v10) | **★★★** (compacte, 74 px) | **★★** (plus large, 92 px) |
| Lisibilité mobile `780×360` | **★★★** (sans micro-texte) | **★★** (simplification mobile requise) |
| Lecture des gros chiffres (PV / ATQ) | **★★** (graduations + survol) | **★★★** (chiffres permanents) |
| Harmonie DA Manoir | **★★** (sobre, bordure prune/or) | **★★★** (ornée, 9-slice) |
| Coût UI Toolkit / `Prototype.uss` | **Faible** (~4 j·h) | **Moyen** (~6 j·h + petits cadres 9-slice) |

**Recommandation** : retenir la **Maquette 1 « Cartouche Tactique »** habillée aux couleurs du Manoir (bordure `#936544` / `#1b1028`, or `#ffda83`, cyan `#3ddcdc`, orange `#ff8c42`), éventuellement enrichie d'une option « Afficher les chiffres PV sur les barres » dans le menu Options pour les joueurs PC.

---

## 5. Arbitrages attendus de Woody

| # | Décision à trancher | Choix | Recommandation par défaut |
|---|---|---|---|
| **Q1** | **Architecture du plateau phase 2** | **A.** Grille actuelle + visuel enrichi · **B1.** Grille **hexagonale** avec déplacements réels · **B2.** Grille **carrée** avec déplacements réels · **C.** Espace continu | **B1 (Hexagones)** : vraie mêlée TFT, 100 % déterministe, compatible lockstep et mobile. |
| **Q2** | **Profondeur de la zone neutre centrale** *(si B)* | **A.** 0 colonne neutre (contact dès le 1er pas, type TFT pur) · **B.** 1 colonne neutre (marche courte, faible avantage distance) · **C.** 2 colonnes neutres (`6×5` solo : vraie marche + terrains centraux à conquérir) | **C** (`6×5` solo, `8×6` duo) — ou **B** si les tests du Lot 1 montrent les tireurs trop forts. |
| **Q3** | **Comportement des cases de terrain en combat** | **A.** Effet figé sur la case de départ (comme aujourd'hui) · **B.** Effets dynamiques : une unité gagne/subit le terrain dès qu'elle entre sur la case pendant la mêlée | **B** : donne tout son sens tactique aux terrains contestés du centre et aux poussées. |
| **Q4** | **Stratégie de production des animations** | **A.** **Extension** des 70 kits existants (+4 clips `walk`/`run`/`skill`/`victory` + 17 kits complets ≈ 102 planches, 25–35 h) · **B.** **Refonte totale** des 9 clips sur les 87 unités (≈ 172 planches, 45–60 h) | **A (Extension)** : résultat jouable deux fois plus vite, mêlées complètes dès 14–18 h. |
| **Q5** | **Périmètre des clips `run` et `victory`** | **A.** Tous les 9 clips sur toutes les 87 unités · **B.** `run` sur mêlées rapides/assassins (repli `walk` ×1,35 ailleurs) et `victory` sur les 52 jouables (repli `idle` sur monstres/invocations) | **B** : évite ~250 frames à faible valeur ajoutée sans perte visuelle en partie. |
| **Q6** | **Style des barres de vie** | **A.** Maquette 1 « Cartouche Tactique » (graduations, compacte 74 px) · **B.** Maquette 2 « Médaillon Manoir » (PV/ATQ chiffrés, ornée 92 px) | **A (Maquette 1)** : seule à tenir proprement la mêlée 10v10 et le mobile. |
| **Q7** | **Couleur J1 / J2 en coop (sans socle au sol)** | **A.** Toutes les barres alliées **vertes** + cartouche gauche et bordure **cyan J1 / orange J2** (avec formes `●`/`◆`) · **B.** Barres PV entièrement teintées **cyan J1** vs **orange J2** | **A** : évite de confondre orange (J2) avec rouge (ennemi) ou doré (bouclier). |
| **Q8** | **Affichage des Boss / Mini-boss** | **A.** Grande barre de Boss épinglée en haut du plateau avec encoche Phase 2 (`50 %`) · **B.** Barre locale agrandie directement au-dessus du sprite du Boss | **A** : lisibilité maximale des PV, bouclier, altérations et transition de phase. |
