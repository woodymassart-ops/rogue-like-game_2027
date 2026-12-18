# Combat vivant — Conception et plan d'implémentation (Tâche #193, phase 1)

> **Statut** : Plan d’Antigravity complété pour #193, 18/12 · Codex.

**Application au code** — Le journal donne le même instant à la compétence et à ses dégâts. La préparation visuelle du geste et le vol sont donc anticipés, sans consommer le journal. À l’échéance, toutes les sous-étapes sont appliquées dans l’ordre sans pause entre elles, y compris les morts. Les jauges indiquent la prochaine action. Une retenue invalide les gestes anticipés concernés. Le rythme est calibré par combat sur la durée de l’ancien lecteur, les estimations du tableau ne constituent pas des mesures. Les dalles sont déjà dessinées séparément des RuneSlot. On déplace ces conteneurs sur un calque commun pour garder inspection et jauges solidaires du corps. Les positions restent purement visuelles. Les collisions tactiques relèvent de la phase 2.

> **Portée (phase 1)** : **Présentation uniquement**. `CombatSimulator`, les cases logiques, le déterminisme (`CombatFingerprint`), l'équilibrage et le protocole coopératif (`LockstepPeer`, protocole 16) ne changent pas.  
> **Note sur les sources** : `docs/design/combat-interaction-et-lisibilite.md` est absent de la branche courante ; les invariants livrés par `#174`, `#175`, `#177`, `#184`, `#189` et `#192` ont été vérifiés directement dans le code actuel (`PrototypeCombatView.cs`, `CombatReplay.cs`, `PrototypeStrikes.cs`, `PrototypePortraits.cs`, `PrototypeBoard.cs`, `PrototypeShots.cs`).

---

## Livraison du 18 décembre · Codex

Le plan préparatoire est conservé ci-dessous. Les choix suivants précisent la version livrée.

- **Horloge.** `CombatReplay` indexe les tours et calcule les échéances. Les intervalles au-delà de 14 instants comptent pour 45 % sur leur partie excédentaire. Le facteur initial de 0,085 s est ajusté une seule fois pour viser 78 à 98 % du temps séquentiel du journal, ouverture de 0,45 s, fin des impacts de 0,80 s et retour de 0,55 s compris. Les arrêts sur image de 35 à 65 ms s’ajoutent à ce temps. La vitesse multiplie le temps de lecture. En coop, la synchronisation suspend cette horloge.
- **Rendu.** `PrototypeLivingCombat.cs` regroupe le pilotage des acteurs et la séparation. Les attaques, les réactions et les morts ont des chronomètres indépendants. En cas de riposte au même instant, le recul et le flash sont immédiats, la frappe garde sa pose d’impact avant la réaction et la mort est prioritaire. Les jauges suivent les conteneurs inspectables. La frise de préparation reste disponible. La retenue reste accessible par les boutons et U/O.
- **Réutilisation.** Les groupes de `Step()` alimentent le son et le journal dans l’ordre au sein d’une même trame. Le lecteur ne fait aucune pause entre les groupes. Les effets et styles de jauges sont construits dans le code UI Toolkit. Le son, la bulle d’inspection et la feuille USS existants suffisent.
- **Planches.** Les 87 identifiants de la section 3 ont été comparés aux dossiers locaux. Les 70 dossiers contiennent chacun cinq planches. Les 17 kits manquants figurent en P1 et P4. Pour la marche, déposer une bande horizontale lisible `Anim/<id>/<id>_walk_sheet.png` au format du canevas du manifeste ou de la pose statique en son absence. Sans minutage, compter 120 ms par image. Aucun dessin ajouté.
- **Vérification.** 790 tests EditMode hors Unity réussis. Sur les sept journaux de référence, contrôle de l’ordre, des PV, des morts, des empreintes et de la durée aux trois vitesses. Sur le R1 capturé avec Aurun, Thierry et Dagslys, le lecteur Windows à pas de 1/60 s donne **31,60 s** avec les impacts, contre **40,14 s** calculées avec les anciennes temporisations hors arrêts sur image, soit **78,7 %**.
- **Limites des mesures.** Contrôle des pixels masqués toutes les 0,1 s sur cette manche et durant l’ouverture dense en duo. Les captures fixes conservent le seuil de 25 %. Les quatre parcours PC et HUD mobile simulé ont abouti en 720p et 1080p sur copie du lecteur Windows, sans test de téléphone physique ni de Relay distant. Dans `Builds/verify193/final{1280,1920}[-mobileHud]`, les 13 images numérotées couvrent la manche à intervalles réguliers, complétées par avance, contact, retour et duo.

## Principes directeurs (phase 1)

1. **Temps continu « à la TFT »** : la lecture suit l'horloge en « instants » déjà produite par `CombatSimulator`. Toutes les unités avancent, frappent, tirent, encaissent et meurent **en parallèle** à leur instant exact, sans attendre la fin du tour d'un voisin.
2. **Mouvements visibles hors de la case** :
   - **Mêlées (alliées et ennemies)** : quittent leur case d'origine dès l'ouverture du combat, marchent vers leur cible, restent engagées au contact (côté de leur camp, face à la cible) pendant les échanges, se déplacent vers la suivante lorsque leur cible tombe, et reviennent à leur case d'origine à la fin du combat.
   - **Tireurs, mages et soutiens** : restent à distance autour de leur case avec de petits pas de repositionnement (micro-décalage en ligne de tir) et un recul net lorsqu'ils sont frappés.
   - **Marche procédurale + support prioritaire de `walk`** : si `Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits/Anim/<id>/<id>_walk_sheet.png` existe, il est chargé et joué en priorité ; sinon, marche procédurale à partir d'`idle` (rebond vertical, légère inclinaison vers la cible, petites bouffées de poussière au sol).
3. **Sensation de vraie mêlée** : chaque unité joue ses propres planches (`attack`, `hit`, `death`, `ultimate`) en parallèle au bon instant, avec hit-stop bref sur les gros coups, recul de cible, étincelles/poussière au contact et légère secousse caméra.
4. **Lisibilité sans collision stationnaire** :
   - Deux unités ne s'arrêtent jamais au même point (solveur de postes de contact autour de chaque cible). En déplacement, deux silhouettes peuvent se frôler brièvement sans jamais se superposer à **plus de 25 % pendant plus de 0,3 s**.
   - Les barres de vie, bouclier, mana, charge d'action et altérations (`#192`) suivent l'unité mobile ; la case d'origine reste discrètement marquée par le terrain seul.
   - La frise séquentielle « au tour de X » est supprimée/remplacée par une **jauge d'action individuelle** sous la barre de vie.
   - La retenue d'Ultime (`#175`) reste jouable en temps continu (solo et coop).
5. **Rythme et durée** : les vitesses `1× / 2× / 4×` sont respectées ; la durée d'un combat moyen à `1×` reste comprise entre **70 % et 115 %** de la durée actuelle (jamais > +15 %).

---

## 1. Fonctionnement actuel de la lecture des événements (et pourquoi elle paraît « tour par tour »)

### 1.1 La simulation est déjà à échéancier continu

Dans `Assets/_Project/Scripts/Gameplay/Combat/CombatSimulator.cs`, `CombatRun.Play()` fonctionne déjà en temps discret continu :
- Chaque unité possède un `NextActionTime` entier (en « instants »), calculé par `Delay(unit, cost, speed, percent)` à partir de `BasicActionCost = 120`, `UltimateActionCost = 180` (`CombatSettings.cs`) et `minimumDelay = 8` (`RunPlan.SettingsFor`).
- À chaque pas, la simulation saute au plus proche événement (`Math.Min(waveTime, actor.NextActionTime)`), puis exécute `TakeTurn(actor)`.
- Chaque `CombatEvent` (`CombatEvent.cs`) porte son horodatage exact `Time` (en instants) et son numéro d'action `ActionIndex`.
- Des unités de vitesse proche ou égale agissent très souvent **au même instant `Time`** ou à quelques instants d'écart.

### 1.2 La lecture UI sérialise tout avec des pauses fixes

L'impression de tour par tour provient intégralement de la couche de lecture UI :

| Fichier | Méthodes / Champs | Comportement actuel | Effet visible |
|---|---|---|---|
| `CombatReplay.cs` | `Step()` (`L206–254`), `BeginAction`, `Apply` | Consomme `combat.Events` **une sous-étape à la fois** : rompt la boucle dès un `SkillUsed` (`L226`), un `TurnStarted`, un `SilenceTick`, un changement de `Time` (`next.Time != Time`), ou dès que `messages.Count > 0` avant un autre `SkillUsed`/`Damage`/`Heal` (`L231–232`). | Chaque attaque est scindée en **au moins 2 étapes consécutives** (`Casting = true` puis impacts). Deux actions au même `Time` sont jouées **l'une après l'autre**. |
| `PrototypeCombatView.cs` | `CombatScreen.Show`, `UpdateReplay()`, `AdvanceReplay()`, `NextFrame()`, `_remaining` | Un unique minuteur `_remaining` décrémente de `dt * _speed`. `CombatScreen.Show` impose une pause initiale `_remaining = 2.5f` (`L171`). À chaque zéro, `NextFrame()` applique `PresentationMath.StepSeconds()` : `0,60 s` d'élan (`Wind`), `0,50 s` d'impact (`0,75 s` Ultime ou annonce, `1,35 s` niveau 4, `death.Duration + 0,20 s ≈ 1,32 s` sur une mort). | 4 unités agissant au même instant `t = 30` s'étalent sur `4 × (0,60 + 0,50) = 4,4 s` de jeu séquentiel. |
| `PrototypeStrikes.cs` | `_strike`, `_strikeAge`, `_lunging`, `BeginStrike()`, `UpdateStrike()` | Ne gère qu'**un seul `Strike _strike`** et un seul élément mobile `_lunging`. Toute action entrante écrase `_strike` et remet `_lunging.style.translate` à `(0, 0, 0)`. | Aucune animation d'attaque, ruée ou projectile ne peut tourner en parallèle d'une autre. |
| `PrototypeStrikes.cs` & `PrototypePortraits.cs` | `UpdateStrike()` (`L198`), `Portrait()` (`L396–400`) | Le mouvement `Lunge` n'est exécuté **que si `_strike.Clip == null`** (sauf exception `don-gabriel`), et `clips != null` désactive aussi le recul, la respiration et le squash/stretch. Or **70 unités sur 87** possèdent désormais des planches (`clips != null`). | **Toutes les unités jouables restent 100 % immobiles sur leur dalle** pendant leurs attaques et les coups reçus. |
| `PrototypeCombatView.cs` & `PrototypeBoard.cs` | `DrawFrame()`, `CombatSlot`, `_enemyCamp`/`_allyCamp`, `RuneSlot` | `DrawFrame()` détruit et reconstruit (`cell.Clear()`) le DOM des cases modifiées à chaque étape et remet `_animate = null`. Les deux camps vivent dans deux conteneurs parents séparés (`BringToFront()` remonte tout un camp), et `RuneSlot` vérifie toutes les 250 ms (`#if UNITY_ASSERTIONS`) que les pieds restent à ≤ 1 px de `tile.BoardFeet`. | Les silhouettes sont rivées à leur `CombatSlot` fixe et ne peuvent ni persister d'une étape à l'autre ni s'entrelacer en profondeur Y. |
| `PrototypeCombatView.cs` | `Timeline()`, `_timeline`, `_actorHud` | Affiche dans `_forecast` la file des prochains tours (`Upcoming`) et une plaque `_actorHud` dédiée à un acteur unique. | Renforce la lecture « au tour de X » devenue caduque en mêlée simultanée. |

---

## 2. Plan d'implémentation détaillé (fichier par fichier, méthode par méthode)

### 2.1 Horloge continue et calibrage de durée (`1× / 2× / 4×`)

**Conversion `instants → secondes` à `1×`** :
- **`SecondsPerInstant = 0.085f`** (`100 instants = 8,5 s` à `1×`, `4,25 s` à `2×`, `2,125 s` à `4×`).
- Pour une unité de vitesse moyenne 4 (`Delay = 30 instants`), la cadence est d'un coup toutes les `2,55 s` à `1×` : lisible individuellement tout en créant un flux continu dès qu'il y a 3 à 6 combattants par camp.
- **Compression des temps morts** : si l'intervalle jusqu'au prochain événement dépasse `GapThreshold = 14 instants` (`1,19 s`), l'horloge accélère doucement la traversée du vide (`GapScale = 0.45f`) sans jamais sauter d'instant.
- **Trois phases visuelles** :
  1. **`OpeningMarch`** (`0,45 s` à `1×`, divisé par `_speed` ; `0 s` en reprise coop `ResumeAction > 1`) : remplace le `_remaining = 2.5f` fixe. Dès l'ouverture du combat, les mêlées quittent leur case vers leur première cible (pré-lue dans le journal) et rejoignent le contact sur les premiers instants `[0..firstActionTime]`.
  2. **`Fighting`** : `_simTime` progresse continûment (`dt * _speed / SecondsPerInstant`, suspendu pendant un micro hit-stop). Tous les événements `e.Time <= _simTime` sont dépêchés **dans leur ordre exact** (`ActionIndex`, puis index dans `combat.Events`).
  3. **`Returning`** (`0,55 s` à `1×`, divisé par `_speed` ; coupé instantanément par « Passer ») : après `CombatEnded`, les survivants reviennent en marchant à leur case d'origine avant `FinishReplay()`.

**Estimations préparatoires sur les 7 combats de référence (`docs/BALANCE.md` #157)** :

| Manche | Instants simulés | Durée séquentielle actuelle estimée (`1×`) | Durée continue cible (`1×` : ouverture + combat + retour) | Ratio |
|---|---:|---:|---:|---:|
| R1 | 90 | ~11,0 s | `0,45 + 7,65 + 0,55 = 8,65 s` | **79 %** |
| R2 | 120 | ~14,5 s | `0,45 + 10,20 + 0,55 = 11,20 s` | **77 %** |
| R3 | 100 | ~13,0 s | `0,45 + 8,50 + 0,55 = 9,50 s` | **73 %** |
| R4 | 144 | ~18,0 s | `0,45 + 12,24 + 0,55 = 13,24 s` | **74 %** |
| R5 (mini-boss) | 252 | ~28,0 s | `0,45 + 21,42 + 0,55 = 22,42 s` | **80 %** |
| R6 | 168 | ~20,5 s | `0,45 + 14,28 + 0,55 = 15,28 s` | **75 %** |
| R7 (boss) | 380 | ~36,0 s | `0,45 + 32,30 + 0,55 = 33,30 s` | **93 %** |

Les durées estimées ont été remplacées pour le calibrage par le calcul sur le journal réel décrit dans la note de livraison.

---

### 2.2 Changements fichier par fichier, méthode par méthode

#### 1. `Assets/_Project/Scripts/UI/PresentationMath.cs` (C# pur, testable EditMode)
Ajouter les primitives pures du combat vivant :
- **Constantes** : `SecondsPerInstant = 0.085f`, `GapThreshold = 14f`, `GapScale = 0.45f`, `OpeningMarchSeconds = 0.45f`, `ReturnMarchSeconds = 0.55f`, `MeleeMoveSpeed = 260f`, `RangedStepSpeed = 140f`, `MaxOverlapRatio = 0.25f`, `MaxOverlapSeconds = 0.30f`, `HitStopCooldownSeconds = 0.28f`.
- **`SimDelta(float realDt, int speed, float instantsToNextEvent)`** : convertit `realDt` en instants de simulation avec compression douce des trous `> GapThreshold`.
- **`ProceduralWalk(float phaseSeconds, float speedRatio, bool reduced)`** : retourne `(float bobY, float tiltDeg, bool emitDust)` — rebond `|sin(ωt)| * 4f`, inclinaison avant `±4°–6°`, bouffée de poussière à chaque demi-cycle ; retourne `(0, 0, false)` si `reduced`.
- **`ResolveEngagementPoint(float targetX, float targetY, bool attackerIsPlayer, int slotIndex, float bodyRadius, float minX, float maxX, float minY, float maxY)`** : calcule le poste d'arrêt d'une mêlée à côté de sa cible, **du côté de son camp** (`targetX ∓ bodyRadius * 1.55f`), réparti en éventail vertical (`slotIndex = 0, +1, -1, +2, -2` × `bodyRadius * 0.85f`) lorsque plusieurs mêlées engagent la même cible.
- **`SeparatePositions(Span<(float x, float y, float radius, bool moving)> actors, int iterations = 2)`** : passe de répulsion légère garantissant qu'aucun couple d'unités ne s'arrête au même point et que les croisements en transit restent sous la limite **25 % / 0,3 s**.
- **`RangedMicroStep(int unitId, int actionIndex, float homeX, float homeY, float targetY, bool isPlayer)`** : petit pas organique (`±6 px` en X, `±8–14 px` en Y autour de la case d'origine) lors des tirs et changements de cible des tireurs/mages.
- **`KnockbackOffset(float ageSeconds, float force, bool reduced)`** : impulsion amortie de recul sur coup reçu (`5` à `16 px` selon `ImpactForce`, retour en `0,22 s`, `0` si `reduced`).
- **`ContinuousHitStop(bool reduced, bool ultimate, bool critical, bool heavyKill, int speed)`** : gels courts adaptés au temps continu (`0,035 s` critique, `0,050 s` mort notable, `0,065 s` impact d'Ultime, divisé par `speed`, `0` si `reduced`).

#### 2. `Assets/_Project/Scripts/UI/StrikeStyle.cs`
Corriger la classification mêlée vs distance (avec prise en compte du piège `UnitData.ToDefinition()` qui laisse `UnitDefinition.PreferredRow == null` pour les recrues non-héros) :
- **Nouvelle méthode `IsMeleeFighter(UnitDefinition unit)`** :
  - Retourne `false` si `unit == null` ou `unit.PreferredRow == BoardRow.Back` (couvre par exemple **Aurun** quand son talent T2 opt1 le bascule à distance).
  - Retourne `true` si `unit.Offensive?.Targeting is TargetRule.EnemyMelee or TargetRule.EnemyFrontRow` (couvre les 24 mêlées jouables dont `auron` et `thierry`, les 15 ennemis mêlées `EnemyMelee` et les 4 invocations mêlées ; `orsolf-ombre` qui a `PreferredRow == Front` mais cible `EnemyBackRowFirst` peut aussi être inclus en mêlée agressive via `unit.PreferredRow == BoardRow.Front`).
- Retirer `"auron"` et `"thierry"` de `Thrown` lorsque `IsMeleeFighter(unit)` est vrai (aujourd'hui `Thrown` les force en `StrikeKind.Spear` dès que `animatedThrow = true`, ce qui les empêcherait d'aller au contact).

#### 3. `Assets/_Project/Scripts/UI/CombatReplay.cs` (C# pur, testable EditMode)
Ajouter la lecture continue en préservant intégralement le contrat `#175` / `LockstepPeer` :
- **Index interne `RebuildSchedule()`** (appelé au constructeur et dans `ReplaceFuture`) :
  - Pré-calcule pour chaque `unitId` la liste ordonnée de ses instants d'action (`TurnStarted`/`SkillUsed`) et sa cible principale par `ActionIndex`.
  - Expose **`InitialTarget(int unitId)`** (première cible adverse dans le journal, ou adversaire vivant le plus proche par ligne/colonne si l'unité meurt avant d'agir) pour lancer `OpeningMarch` dès `t = 0`.
  - Expose **`NextTargetAfter(int unitId, float simTime)`** pour réorienter immédiatement une mêlée dès la mort de sa cible courante.
- **`AdvanceTo(float simTime, List<CombatEvent> dispatched)`** :
  - Consomme dans l'ordre exact tous les `CombatEvent` avec `e.Time <= simTime`, met à jour `Piece` (PV, bouclier, mana, altérations, `Alive`, `Dying`, `LastActionTime`, `NextActionTime`) et remplit `dispatched`.
  - Contrairement à `Step()`, ne réinitialise pas les états des autres unités : plusieurs actions sur le même `Time` sont retournées ensemble dans `dispatched`.
- **`ActionCharge(int unitId, float simTime)`** :
  - Retourne `Clamp01((simTime - LastActionTime) / Max(1f, NextActionTime - LastActionTime))` pour la **jauge d'action individuelle** sous la barre de vie (0 juste après une action, 1 à l'instant de la suivante ; masquée si mort ou étourdi).
- **`NextEventTime`** : retourne `_combat.Events[Cursor].Time` (ou `+∞` si terminé).
- **Contrat `#175` & Coop inchangé** :
  - `NextAction` retourne `MaxDispatchedActionIndex + 1` (monotone).
  - `ReplaceFuture(CombatResult revised)` garde l'état déjà appliqué (`ActionIndex < from`), remplace `_combat` et rappelle `RebuildSchedule()` uniquement sur `ActionIndex >= from`.
  - Conserver `Step()` / ajouter `SeekToAction(int actionIndex)` pour `ResumeAction > 1`, les tests `PrototypePresentationTests` existants et les sauts d'autoshots.

#### 4. `Assets/_Project/Scripts/UI/PrototypeAnimations.cs`
- Ajouter `public Motion walk;` dans `Motions` (`L20`).
- Ajouter `public float ReleaseSeconds => events != null && events.release > 0 ? events.release / 1000f : Duration * 0.40f;` sur `Motion`.
- Dans `AnimationsFor(string id)` (`L73–88`) :
  - Charger **en priorité** la planche de marche : soit via `m.walk` dans `<id>_animations.json`, soit automatiquement si `Resources.Load<Texture2D>($"PrototypeUnits/Anim/{id}/{id}_walk_sheet")` existe (découpage horizontal sur `data.canvas[0] × data.canvas[1]`, `120 ms`/frame par défaut, `loop = true`).
  - Ne jamais invalider le manifeste si `walk` est absente (`m.walk == null` → marche procédurale).
  - Assouplir la validation (`L84–86`) : `m.idle` requis pour activer le manifeste ; `attack`, `ultimate`, `hit`, `death` chargées individuellement si présentes, avec repli procédural par clip si une planche manque (permet d'intégrer les futurs paquets ennemis sans bloquer).

#### 5. `Assets/_Project/Scripts/UI/PrototypeBoard.cs`
- **Calque d'acteurs unifié (`_actorsLayer`)** :
  - Conserver `_enemyCamp` et `_allyCamp` pour les **dalles de terrain** (`RuneSlot`, qui restent les marqueurs discrets de case d'origine).
  - Créer `VisualElement _actorsLayer` (enfant de `board`, `pickingMode = PickingMode.Ignore`, au-dessus des camps de terrain, sous le calque `_strikes`) hébergeant tous les acteurs de combat (alliés + ennemis).
  - Ajouter **`SortActorsByDepth()`** : trie les enfants de `_actorsLayer` par `feetY` croissant (puis `unitId` pour le déterminisme) dès qu'un acteur bouge, remplaçant les bascules grossières de camp `BringToFront()`.
- **Assertion `RuneSlot` (`#if UNITY_ASSERTIONS`, `L351–384`)** :
  - En préparation (`_replay == null`), l'assertion d'ancrage des pieds sur `tile.BoardFeet` reste intacte.
  - En combat (`_replay != null`), les acteurs étant dans `_actorsLayer`, vérifier que les pieds du sprite restent alignés sur `actor.Pos` (≤ 1 px) et non sur la dalle d'origine.

#### 6. `Assets/_Project/Scripts/UI/PrototypeCombatView.cs`
Refonte de la boucle de lecture et gestion des acteurs persistants :
- **Nouveaux champs** :
  - `private enum ReplayPhase { OpeningMarch, Fighting, Returning, Done }`
  - `private ReplayPhase _phase;`
  - `private float _simTime, _phaseTime, _hitStopUntil, _hitStopCooldownUntil, _shakeTrauma;`
  - `private int _hitStopId;` (discipline `game-feel` : aucun empilement de hit-stop)
  - `private readonly Dictionary<int, CombatActor> _actors = new();` (état persistant par `unit.Id` : `HomePos`, `Pos`, `MoveTarget`, `TargetUnitId`, `IsMelee`, `FacingLeft`, `Anim`, `AnimAge`, `RecoilAge`/`RecoilForce`/`RecoilDir`, `LastFlashTime`, références DOM `Root`, `Body`, `Sprite`, `Overhead`, `HpFill`, `ShieldFill`, `ManaFill`, `ChargeFill`, `FlankEffects`)
  - `private readonly List<CombatEvent> _frameEvents = new();` (tampon réutilisé, zéro allocation GC)
- **`CombatScreen.Show(ui, cursor)`** :
  - Supprime `_remaining = 2.5f`, la frise `_timeline` (« au tour de X ») et `_actorHud` (acteur unique) ; conserve `BuildHoldControls()` (`#175`), `BuildPlaybackControls()` (`1× / 2× / 4× / Passer`), `_log` et `_threat` (annonces Boss / Silence / Ultime).
  - Adapte `Lesson.Timeline` (tutoriel) pour ne jamais déréférencer `_timeline == null` (cible les jauges d'action ou termine l'étape proprement).
  - Crée un `CombatActor` persistant dans `_actorsLayer` pour chaque unité de `combat.Units`, placé à `CaseFeet` de sa case d'origine (les `RuneSlot` gardent uniquement le rendu terrain `.homeOrigin`).
  - Lance `OpeningMarch` (sauf reprise coop `ResumeAction > 1` ou saut `cursor > 0`) avec les cibles initiales `_replay.InitialTarget(id)`.
- **`UpdateReplay()`** :
  1. Garde coop (`_peer?.Synchronizing || _peer?.Waiting`) et raccourcis Ultime (`U`/`O`) inchangés.
  2. Gestion du hit-stop en temps réel (`Time.unscaledTime < _hitStopUntil`, ignoré si `_reduced`) : suspend brièvement `_simTime` et la locomotion sans modifier `Time.timeScale`, pendant que les étincelles/impacts restent lisibles.
  3. Avancement selon `_phase` :
     - **`OpeningMarch`** : déplace les mêlées vers leurs postes d'engagement ; bascule en `Fighting` à `_phaseTime >= OpeningMarchSeconds` (ou arrivée au contact).
     - **`Fighting`** : avance `_simTime += PresentationMath.SimDelta(dt, _speed, _replay.NextEventTime - _simTime)`, appelle `_replay.AdvanceTo(_simTime, _frameEvents)`, puis dépêche chaque événement dans l'ordre exact via **`DispatchEvent(CombatEvent ev)`** :
       - `UnitSummoned` : instancie un `CombatActor` sur sa case d'invocation et assigne sa cible.
       - `SkillUsed` : vérifie/actualise le poste de contact si mêlée (en cas de changement de cible) ou déclenche un `RangedMicroStep` si distance ; passe l'acteur en `Attack` ou `Ultimate` ; crée un `ActiveStrike` dans `PrototypeStrikes.cs` ; met à jour `RefreshHold()` si héros.
       - `Damage` / `EffectTick` : déclenche l'animation `Hit` de la cible, son recul `KnockbackOffset` (vecteur attaquant → cible), étincelles au point de contact, nombre flottant, mise à jour de barre PV/bouclier ; si coup fort / critique / Ultime, déclenche `TriggerHitStop(...)` (respectant `_hitStopCooldownUntil`) et ajoute du trauma `_shakeTrauma`.
       - `Heal` / `ShieldGained` : nombre flottant + mise à jour incrémentale de barre.
       - `EffectApplied` / `EffectExpired` : met à jour uniquement `.flankEffects` de cet acteur (`#192`).
       - `UnitDied` : passe l'acteur en `Death` à sa position courante, libère son poste de contact et réassigne immédiatement toutes les mêlées qui le ciblaient vers `_replay.NextTargetAfter(...)`.
       - `SilenceTick` : bandeau `_threat` + onde visuelle sans bloquer le combat.
       - `CombatEnded` : passe en `Returning` avec `MoveTarget = HomePos` pour tous les survivants.
     - Passe `_frameEvents` à `_audio.ReplayBatch(...)`.
     - **`Returning`** : ramène les survivants en marchant vers `HomePos`, puis appelle `FinishReplay()` à arrivée ou à `_phaseTime >= ReturnMarchSeconds`.
  4. **Mise à jour continue chaque frame** :
     - **`UpdateActorLocomotion(step)`** : déplace chaque acteur vivant vers `MoveTarget`, applique `PresentationMath.SeparatePositions`, ajuste `FacingLeft` vers la cible (ou la direction de retour), émet la poussière de pas.
     - **`SortActorsByDepth()`** (tri Y).
     - **`UpdateActorVisuals(step)`** : échantillonne l'animation de chaque acteur, applique position DOM + recul + marche procédurale, rafraîchit la jauge `.chargeFill` via `_replay.ActionCharge(id, _simTime)`.
     - **`UpdateStrikes(step)`** : fait vivre tous les coups/projectiles/étincelles actifs en parallèle.
     - **Secousse caméra** : `_shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 2.8f)`, amplitude quadratique `trauma² * 6 px` (`0` si `!_options.Shake || _reduced`).
- **`DrawFrame()`** : remplacé par **`SyncActorHud(CombatActor)`** (mise à jour incrémentale des largeurs de barres et icônes de flanc, zéro `cell.Clear()`, zéro réinitialisation d'animation des voisins).
- **Retenue d'Ultime (`#175`)** :
  - `BuildHoldControls()`, `RequestHold(owner)`, `RefreshHold()` et `UpdateHoldControls()` restent inchangés dans leur logique métier : le clic (ou `U`/`O`) envoie `Command.HoldUltimate(..., _replay.NextAction)`, `SoloRun.Apply` recalcule la suite via `RunEngine.ApplyHold`, et `RefreshHold()` appelle `_replay.ReplaceFuture(future)` sans figer ni téléporter les acteurs en cours d'action.
  - En coop, `LockstepPeer` fige `UpdateReplay()` via `_peer.Synchronizing` (`FREEZE`/`BOUND`/`THAW`), vérifie `CombatFingerprint`, puis reprend au même `_simTime`.

#### 7. `Assets/_Project/Scripts/UI/PrototypeStrikes.cs`
Passer d'un unique `_strike` à un rendu parallèle :
- Remplacer `private Strike _strike; private float _strikeAge; private VisualElement _lunging;` par **`private readonly List<ActiveStrike> _strikes = new();`** et **`private readonly List<Particle> _particles = new();`** (étincelles de choc + poussière de marche).
- **`SpawnStrike(CombatEvent ev, CombatActor caster, CombatActor target)`** : ajoute un `ActiveStrike` concurrent sans écraser les autres :
  - **Mêlée** : l'unité étant déjà au contact, courte impulsion d'épaule / arc de lame (`0,28 s` à `1×`) + étincelles au point milieu entre attaquant et cible.
  - **Distance / Mage** : projectile (`Arrow`, `Spear`, `Bomb`, `Spell`) de `ActorChest(caster)` vers `ActorChest(target)` (`0,24–0,30 s` à `1×`).
  - **Ultime** : halo sur le lanceur + onde de zone `Blast` sur les cibles + bandeau `_threat` bref, **sans cut-in plein écran bloquant** en mode parallèle (préserve le rythme continu TFT ; les effets spéciaux épiques/légendaires `PaintEpics`/`PaintLastLegends`/`PaintSecondLegends` restent actifs et ancrés sur les positions réelles).
- **`SpawnSparks(Vector2 pos, bool heavy, bool critical, Color tint)`** & **`SpawnDust(Vector2 feetPos, bool facingLeft)`** : dessinés directement dans `Painter2D` (zéro allocation de `VisualElement`).
- **`ActorChest(int unitId)`** (remplace `Chest(id)` qui lisait la case fixe `SlotOf(id)`) : lit la position courante `_actors[unitId].Pos` pour que projectiles, effets et nombres flottants suivent les combattants.
- **`UpdateStrikes(float step)`** & **`PaintStrikes(MeshGenerationContext ctx)`** : mettent à jour et peignent tous les coups et particules actifs en parallèle.

#### 8. `Assets/_Project/Scripts/UI/PrototypePortraits.cs`
Découpler chaque combattant du chrono unique `_age` et de la case fixe :
- **Machine à états par `CombatActor`** : `Idle`, `Walk`, `Attack`, `Ultimate`, `Hit`, `Death` (priorité `Death > Ultimate > Attack > Hit > Walk > Idle`), chacun avec son propre `AnimAge`.
- **Lecture prioritaire de `walk` / marche procédurale** :
  - Si `Walk` et `clips?.animations.walk != null` : lit `clips.animations.walk.Sample(AnimAge)` + poussière légère.
  - Si `Walk` et `walk == null` (les 87 unités aujourd'hui) : lit `clips.animations.idle` (ou les frames statiques 0–2 pour les 17 unités sans `Anim/`) et applique `PresentationMath.ProceduralWalk` (`bobY`, `tiltDeg`, poussière).
- **Repli procédural pour les 17 unités sans dossier `Anim/`** :
  - `Attack` : bref élan vers la cible (`12 px`) + étirement (`1,08 / 0,94`).
  - `Hit` : recul `KnockbackOffset` + flash bref (capé à **≤ 3 flashs/s** par unité, `0` si `_reduced`).
  - `Death` : bascule progressive (`±75°`) + fondu.
- **Suivi automatique des barres et altérations (`#192`)** : `.overhead` (PV, bouclier, mana, `.chargeTrack`) et `.flankEffects` sont enfants de `actor.Root` (positionnés contre `Head` et le flanc du sprite, comme `#192`), donc suivent l'acteur sans recalcul de coordonnées écran.

#### 9. `Assets/_Project/Scripts/UI/PrototypeUnitBubble.cs`
- En combat, ancrer la bulle d'inspection (clic droit / appui long / `I`) et la détection de clic sur `actor.Root.worldBound` (position courante) plutôt que sur la case d'origine vide.

#### 10. `Assets/_Project/Scripts/UI/PrototypeAudio.cs`
- Ajouter **`ReplayBatch(CombatResult combat, IReadOnlyList<CombatEvent> batch, CombatReplay replay, int speed)`** : remplace l'état unique `_caster`/`_area` par une table par `ActionIndex` (`Dictionary<int, (int caster, bool area)>`) afin que plusieurs actions simultanées ne s'écrasent pas leurs métadonnées sonores, tout en conservant tous les plafonds `CueGate` existants (16 voix, max 3 hits simultanés, fusion des morts sous 80 ms, filtre `×2`/`×4`).

#### 11. `Assets/_Project/UI/Prototype.uss`
- Ajouter `.actorsLayer` (couche absolue plein plateau), `.combatActor` (conteneur mobile), `.chargeTrack` / `.chargeFill` (jauge d'action de `2 px` sous la barre de vie/mana) et `.homeOrigin` (marquage discret sur la dalle d'origine).

#### 12. `Assets/_Project/Scripts/UI/PrototypeShots.cs`
- Adapter les vérificateurs en combat (`CheckCombatLayout`, `CheckReadability`, `CheckHeadAndFlank`, `CheckUnitVisibility`, `CheckBareFeet`) pour inspecter les acteurs vivants dans `_actorsLayer`.
- Adapter le contrôle d'occlusion/chevauchement (`CheckUnitVisibility`) au combat dynamique : aucun chevauchement stationnaire > 25 %, et en transit tolérance d'un frôlement > 25 % uniquement si sa durée est **≤ 0,3 s**.
- Ajouter les autoshots `#193` (voir section 4.3).

---

### 2.3 Limites de la phase 1 et Phase 2 possible

**Limites assumées en phase 1 (présentation seulement)** :
- Les trajets visuels ne retardent jamais l'instant logique `e.Time` de `CombatSimulator` (afin de préserver l'équilibrage et la coop). Si une mêlée change de cible à l'opposé du plateau juste avant son prochain coup, sa vitesse visuelle accélère ponctuellement (bornée) pour atteindre le contact à l'impact.
- Les règles de ciblage (`Targeting.cs`) et les zones d'effet (ligne, colonne, croix) restent calculées sur les cases logiques d'origine ; les effets visuels de zone suivent les positions courantes des cibles effectivement touchées pour rester cohérents.

**Phase 2 possible (déplacements réels en jeu, tâche ultérieure)** :
- Introduire une grille de déplacement logique (ou portée en cases) dans `CombatSimulator.cs` avec un événement déterministe `CombatEventType.UnitMoved`.
- Donner un impact tactique réel aux déplacements (blocage de couloirs, contournement, portée réelle des tireurs, AoE centrées sur la position courante).
- Réutilisation maximale : toute l'infrastructure de phase 1 (horloge continue, locomotion, anti-chevauchement, tri Y, `walk`, animations parallèles, barres mobiles) restera directement en place ; seule la source de `MoveTarget` basculera sur `UnitMoved`.

---

## 3. Inventaire exhaustif des unités et de leurs planches d'animation

Audit complet du catalogue (`PrototypeGenerator.cs`, `PrototypeManor.cs`, `Camp.cs`, `RunPlan.cs`) et du dossier `Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits/Anim/<id>/`.

### 3.1 Synthèse chiffrée

| Catégorie | Total IDs | Avec 5 planches (`idle`, `attack`, `hit`, `death`, `ultimate`) | Sans aucune planche (`Anim/<id>/` absent) | Avec planche `walk` |
|---|---:|---:|---:|---:|
| Unités jouables — Mêlées (`Front`) | 24 | 24 | 0 | **0** |
| Unités jouables — Distance / Soutien (`Back`) | 28 | 28 | 0 | **0** |
| Ennemis — Mêlées (`Front`) | 16 | 8 | **8** | **0** |
| Ennemis — Distance / Soutien (`Back`) | 13 | 9 | **4** | **0** |
| Invocations alliées — Mêlées (`Front`) | 4 | 1 | **3** | **0** |
| Invocations alliées — Distance (`Back`) | 2 | 0 | **2** | **0** |
| **Total catalogue** | **87** | **70** | **17** | **0** |

> **Points importants** :
> - **0 unité sur 87** ne dispose encore d'une planche de combat `<id>_walk_sheet.png` (les 16 PNG de marche de `Resources/Domaine/auron/` servent uniquement au hub du Domaine). La marche procédurale couvre donc 100 % du roster au démarrage.
> - **17 unités n'ont aucune planche d'animation** (`Anim/<id>/` absent) : **12 ennemis** et **5 invocations**, dont **`guerrier`** et **`petit-slime`** rencontrés dès les premières manches.
> - **3 défauts QA détectés** dans les planches existantes (frame 1 de `hit` quasi vide ou coupée dans le manifeste) : `invite` (`bbox [0,0,1,1]`), `kobold` (`bbox [2,69,4,70]`) et `orsolf` (`bbox [2,1,49,5]`).
> - **Variantes dynamiques hors tableau** : les ennemis `-elite` (ex. `guerrier-elite`, `slime-elite`, `archer-elite`…) héritent automatiquement du dossier de base dans `AnimationsFor`, les Revenants réutilisent les IDs jouables, et les échos d'Esprits `bouderie-{id}` (ex. `bouderie-fee`) réutilisent l'unité source. `tourelle-feu` et `tourelle-poison` ont un repli statique sur `canon` et `objet-anime`.

### 3.2 Tableau exhaustif trié par priorité de production (mêlées d'abord)

Légende : `✓` = présent dans `Anim/<id>/` et référencé par `<id>_animations.json` · `✗` = manquant.

#### Priorité 1 — Ennemis et invocations de mêlée SANS aucune planche (11 unités)

| Prio | ID | Nom affiché | Camp / Rôle | Mêlée / Dist. | `idle` | `attack` | `hit` | `death` | `ultimate` | `walk` | Planches manquantes |
|---|---|---|---|---|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **P1** | `guerrier` | Squelette guerrier | Ennemi (R1–R2, invocation Orsolf) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `petit-slime` | Petit slime | Ennemi (scission Slime, précoce) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `rats` | Nuée de rats | Ennemi (Acte 1, essaim rapide) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `pion` | Pion d'ébène | Ennemi (vagues échecs) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `tour` | Tour d'os | Ennemi (vagues échecs) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `majordome` | Majordome spectral | Ennemi (Acte 1, tank Provocation) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `araignee-tombes` | Araignée des tombes | Ennemi (Acte 2) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `veilleur` | Veilleur des tombes | Ennemi (escorte longue) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `rejeton` | Rejeton des profondeurs | Invocation alliée (Miguel) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `objet-anime` | Objet animé | Invocation alliée (Aurun / camp) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P1** | `maree` | Esprit des marées | Invocation alliée (Yunnah) | Mêlée | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |

#### Priorité 2 — Unités jouables de mêlée : 5 planches présentes, manque `walk` (24 unités)

| Prio | ID | Nom affiché | Camp / Coût | Mêlée / Dist. | `idle` | `attack` | `hit` | `death` | `ultimate` | `walk` | Planches manquantes / Notes |
|---|---|---|---|---|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **P2** | `auron` | Aurun | Jouable (Héros · 0 / 2) | Mêlée *(T2 opt1 : Dist.)* | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `thierry` | Thierry | Jouable (Coût 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `haraald` | Haraald | Jouable (Coût 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `invite` | L'Invité | Jouable (Coût 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` *(QA : `hit` frame 1 vide)* |
| **P2** | `tronc` | Tronc vivant | Jouable (Coût 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `tavernier` | Tavernier | Jouable (Coût 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `kobold` | Kobold mineur | Jouable (Coût 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` *(QA : `hit` frame 1 minuscule)* |
| **P2** | `brok` | Raider Brok | Jouable (Coût 2) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `elena` | Elena | Jouable (Coût 2) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `porte` | Porte parlante | Jouable (Coût 2) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `fab` | Fab | Jouable (Héros · Coût 3) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `ignaf` | Ignaf | Jouable (Coût 3) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `nalthevos` | Le Nalthevos | Jouable (Coût 3) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `nox` | Nox | Jouable (Coût 3) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `toltaak` | Toltaak | Jouable (Épique · Coût 4) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `seredon` | Seredon | Jouable (Épique · Coût 4) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `nerath` | Nerath Pyrlos | Jouable (Épique · Coût 4) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `eldrichter` | Eldrichter WaterBellow | Jouable (Épique · Coût 4) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `primas` | Primas | Jouable (Épique · Coût 4) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `kelemis` | Kelemis | Jouable (Épique · Coût 4) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `dalleva` | Dalleva | Jouable (Lég. · Coût 5) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `don-gabriel` | Don Gabriel | Jouable (Lég. · Coût 5) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `mere-braisiere` | Mère Braisière | Jouable (Lég. · Coût 5) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P2** | `sourdent` | Sourdent | Jouable (Lég. · Coût 5) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |

#### Priorité 3 — Ennemis et invocation de mêlée déjà animés : manque `walk` (9 unités)

| Prio | ID | Nom affiché | Camp / Rôle | Mêlée / Dist. | `idle` | `attack` | `hit` | `death` | `ultimate` | `walk` | Planches manquantes / Notes |
|---|---|---|---|---|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **P3** | `slime` | Slime | Ennemi (R1–R2) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `goule` | Goule | Ennemi (Acte 1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `spectre` | Spectre (Restant) | Ennemi | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `golem-os` | Golem d'ossements | Ennemi (Acte 2) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `chevalier-noir` | Chevalier noir | Ennemi (Acte 3) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `gargouille` | Gargouille | Ennemi (Acte 3) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `orsolf` | Orsolf Haukke, le Gisant | Ennemi (Boss final P1) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` *(QA : `hit` frame 1 tronquée)* |
| **P3** | `orsolf-ombre` | Orsolf, l'Ombre libérée | Ennemi (Boss final P2) | Mêlée *(cible arrière)* | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P3** | `araignee` | Petite araignée | Invocation alliée (Elise) | Mêlée | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |

#### Priorité 4 — Ennemis et invocations à distance SANS aucune planche (6 unités)

| Prio | ID | Nom affiché | Camp / Rôle | Mêlée / Dist. | `idle` | `attack` | `hit` | `death` | `ultimate` | `walk` | Planches manquantes |
|---|---|---|---|---|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **P4** | `fou` | Fou d'ébène | Ennemi (vagues échecs) | Distance | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P4** | `feu-follet` | Feu follet | Ennemi (Acte 2) | Distance | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P4** | `heraut` | Héraut du duc | Ennemi (Acte 3) | Distance | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P4** | `grimoire` | Grimoire hanté | Ennemi (escorte / Orélie) | Distance | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate, walk |
| **P4** | `tourelle-feu` | Tourelle de feu | Invocation alliée (Peikko) | Distance (fixe) | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate *(walk inutile)* |
| **P4** | `tourelle-poison` | Tourelle à venin | Invocation alliée (Peikko) | Distance (fixe) | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | idle, attack, hit, death, ultimate *(walk inutile)* |

#### Priorité 5 — Unités jouables et ennemis à distance déjà animés : manque `walk` (37 unités)

*(Priorité basse : ces unités ne font que de petits pas autour de leur case.)*

| Prio | ID | Nom affiché | Camp / Coût | Mêlée / Dist. | `idle` | `attack` | `hit` | `death` | `ultimate` | `walk` | Manquante |
|---|---|---|---|---|:-:|:-:|:-:|:-:|:-:|:-:|---|
| **P5** | `dagslys` | Dagslys | Jouable (Héros · 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `peikko` | Peikko | Jouable (Héros · 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `dorchadas` | Dorchadas | Jouable (Héros · 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `lysanne` | Sœur Lysanne | Jouable (Héros · 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `yunnah` | Yunnah | Jouable (Héros · 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `rayat` | Rayât | Jouable (Coût 1) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `harpie` | Harpie | Jouable (Coût 1) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `crocs` | Crocs-de-Suie | Jouable (Coût 1) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `fee` | Fée | Jouable (Coût 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `taverniere` | Tavernière | Jouable (Coût 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `herdoick` | Herdoick | Jouable (Coût 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `ricksack` | Ricksack | Jouable (Coût 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `cultiste` | Frère repenti | Jouable (Coût 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `brikk` | Brikk la Clé | Jouable (Coût 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `elise` | Elise | Jouable (Coût 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `idole` | L'Idole | Jouable (Coût 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `faconneur` | Façonneur ailé | Jouable (Coût 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `bibliothecaire` | Bibliothécaire | Jouable (Coût 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `ipapip` | Ipapip | Jouable (Coût 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `miguel` | Miguel Karolos | Jouable (Coût 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `canon` | Canon à éther | Jouable (Épique · 4) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `ryujin` | Ryujin | Jouable (Épique · 4) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `gileon` | Gileon Aebald | Jouable (Épique · 4) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `simplepaul` | Simple Paul | Jouable (Lég. · 5) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `maitre-brumes` | Le Maître des brumes | Jouable (Lég. · 5) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `mechambre` | Mèchambre | Jouable (Lég. · 5) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `virecric` | Virecric | Jouable (Lég. · 5) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `enversiere` | L'Enversière | Jouable (Lég. · 5) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `archer` | Squelette archer | Ennemi | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `alchimiste` | Alchimiste de l'Église | Ennemi | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `chandelier` | Chandelier hanté | Ennemi (Acte 1) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `pretre-corrompu` | Prêtre corrompu | Ennemi (Acte 2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `sorciere-sang` | Sorcière de sang | Ennemi (Acte 3) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `ysold` | Ysold la succube | Ennemi (Élite) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `chandelier-mere` | Chandelier-mère | Ennemi (Mini-Boss A1) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `orelie` | Dame Orélie | Ennemi (Mini-Boss A2) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |
| **P5** | `varimas` | Varimas, duc des Haukke | Ennemi (Boss legacy) | Distance | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | `walk` |

**Paquets de production conseillés pour Woody** :
1. **Paquet A (premier combat & Acte 1 immédiat)** : kit complet (6 planches dont `walk`) pour `guerrier`, `petit-slime`, `rats`, `majordome`, `pion`, `tour`.
2. **Paquet B (marche des mêlées de départ)** : `walk` pour `auron`, `thierry`, `haraald`, `invite`, `tronc`, `tavernier`, `kobold`, `brok`, `elena`, `porte` + `slime`, `goule`.
3. **Paquet C (fin P1 mêlées)** : kit complet pour `araignee-tombes`, `veilleur`, `rejeton`, `objet-anime`, `maree`.
4. **Paquet D (marche mêlées coût 3–5 & boss)** : `walk` pour les 14 mêlées jouables restantes + 6 ennemis mêlées + `araignee` (+ nettoyage frame 1 `hit` sur `invite`, `kobold`, `orsolf`).
5. **Paquet E (distance manquante P4)** : kit complet pour `fou`, `feu-follet`, `heraut`, `grimoire`, `tourelle-feu`, `tourelle-poison`.

---

## 4. Risques, tests EditMode et suite d'autoshots

### 4.1 Risques techniques et parades

| Risque | Impact | Parade prévue |
|---|---|---|
| **Désynchronisation coop / retenue d'Ultime (`#175`)** | `CombatFingerprint` divergent ou `FromAction` décalé si plusieurs actions démarrent sur le même instant. | `CombatSimulator` et `LockstepPeer` intacts ; `NextAction = MaxDispatchedActionIndex + 1` ; `ReplaceFuture` ne reconstruit que `ActionIndex >= from` sans téléporter les acteurs. |
| **Empilement visuel en mêlée dense (duo 6v6)** | Silhouettes et barres PV qui se masquent sur un même tank. | Éventail vertical `ResolveEngagementPoint` + répulsion `SeparatePositions` + tri en profondeur Y (`SortActorsByDepth`) + barres compactes ancrées sur `actor.Root`. |
| **Régression sur les vérificateurs existants (`PrototypeShots.cs` & `RuneSlot`)** | `CheckCombatLayout`, `CheckReadability`, `CheckHeadAndFlank`, `CheckBareFeet`, `CheckUnitVisibility` et l'assertion `#if UNITY_ASSERTIONS` dans `RuneSlot` supposent des sprites fixes dans leur case. | Lire les boîtes des acteurs dans `_actorsLayer` pendant le combat ; garder l'invariant strict des pieds sur la dalle en préparation ; adapter l'assertion `RuneSlot` pour vérifier l'alignement sur `actor.Pos` pendant `_replay != null`. |
| **Dérive de durée à `1×` (< 70 % ou > 115 %)** | Combats trop courts ou allongés de > 15 %. | `SecondsPerInstant = 0.085f` + compression des trous `> 14 instants` + test EditMode automatique sur les 7 combats de référence. |
| **Empilement de hit-stop ou flashs > 3/s (WCAG)** | Saccades sur coups simultanés ; inconfort visuel. | Cooldown global de hit-stop (`0,28 s` temps réel) + garde `_hitStopId` ; cap à ≤ 3 flashs/s par unité ; désactivation complète du hit-stop, de la secousse, des flashs et du rebond de marche quand `_reduced` est actif (et secousse désactivée si `!_options.Shake`). |
| **`PreferredRow == null` dans `UnitData.ToDefinition()` et `StrikeStyle.Thrown`** | Auron et Thierry classés en `Spear` (fixes) ou mêlées non-héros mal détectées. | `StrikeStyle.IsMeleeFighter` basé sur `Offensive.Targeting` (`EnemyMelee`/`EnemyFrontRow`) + `PreferredRow != BoardRow.Back`, testé unitairement sur tout le roster. |
| **`Lesson.Timeline` orphelin** | `NullReferenceException` si `_timeline` est retiré du HUD de combat. | Adapter `CombatScreen.Show` et `Preparation.CombatLesson` pour ne plus dépendre de `_timeline`. |

### 4.2 Tests EditMode hors Unity à ajouter

Dans `Assets/_Project/Tests/EditMode/` (en complément de `PresentationMathTests.cs`, `PrototypePresentationTests.cs`, `PrototypeAudioTests.cs` et `LockstepPeerTests.cs`) :
1. **`ContinuousReplay_PreservesFingerprintAndExactEventOrder`** : avance `CombatReplay.AdvanceTo` par pas de `16 ms` à `1×`, `2×` et `4×` sur les 7 combats de référence ; vérifie l'ordre exact des `CombatEvent`, l'état final identique de chaque `Piece` (vs skip instantané) et l'égalité stricte de `CombatFingerprint`.
2. **`ContinuousReplay_DurationStaysBetween70And115PercentAt1x`** : vérifie que la durée totale à `1×` (ouverture + combat + retour) reste dans `[70 %, 115 %]` de la durée séquentielle historique et divise par 2 et 4 à `2×`/`4×`.
3. **`ContinuousReplay_HoldUltimateReplaceFuturePreservesHistory`** : exécute `HoldUltimate` à mi-combat continu via `NextAction`, appelle `ReplaceFuture(revised)`, et vérifie l'absence de doublon d'événement passé et la conformité du combat final.
4. **`EngagementSolver_NoSharedStoppingPointInDuo`** : place 6 mêlées sur une même cible en solo et en duo ; vérifie que toutes les distances entre postes d'arrêt sont `>= bodyRadius` et restent dans le cadre du plateau.
5. **`OverlapWindow_AllowsBriefTransitRejectsLongOverlap`** : valide la règle « superposition > 25 % tolérée ≤ 0,3 s, rejetée au-delà ».
6. **`StrikeStyle_ClassifiesAllMeleeUnitsIncludingAuronAndThierry`** : vérifie `IsMeleeFighter` sur toutes les unités `Front` (y compris `auron`, `thierry`, et le cas `auron` T2 opt1 `Back` qui doit retourner `false`).
7. **`ProceduralWalkAndHitStop_RespectReducedMotionAndSpeed`** : vérifie les bornes de `ProceduralWalk`, `KnockbackOffset` et `ContinuousHitStop` en mode normal et `_reduced = true`.

### 4.3 Autoshots et captures de vérification à ajouter

Dans `Assets/_Project/Scripts/UI/PrototypeShots.cs` :
1. **Trois autoshots dédiés en `1280×720` et `1920×1080`** :
   - **`193-avance`** : capturé pendant `OpeningMarch` (`t ≈ 0,25 s`), vérifiant que les mêlées des deux camps ont quitté leur case d'origine (`> 15 px`), que la case d'origine reste discrètement marquée par le terrain seul, et que les barres suivent les unités.
   - **`193-contact`** : capturé en pleine mêlée parallèle (`Fighting`, plusieurs actions simultanées), vérifiant : mêlées au contact côté camp face à leur cible, tireurs restés à distance, zéro chevauchement stationnaire > 25 %, barres PV / jauge d'action / altérations (`#192`) lisibles dans le viewport, animations d'attaque/hit et étincelles visibles.
   - **`193-retour`** : capturé pendant `Returning` après `CombatEnded`, vérifiant le trajet de retour des survivants vers leur case d'origine avant l'écran de bilan.
2. **Série de captures / GIF du premier combat** : 12 à 16 clichés réguliers (`0,25 s` à `1×`) du premier combat R1 (exportés pour assemblage GIF / revue visuelle de Woody), couvrant l'ouverture, la mêlée simultanée, une mort et le retour aux cases.
3. **Non-régression complète** : l'ensemble de la suite autoshot existante (`#174`, `#175`, `#177`, `#178`, `#184`, `#185`, `#189`, `#192`, `1280×720`, `1920×1080`, duo, retenue d'Ultime) et tous les tests EditMode hors Unity doivent passer au vert.
