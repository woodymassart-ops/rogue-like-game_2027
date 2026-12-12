# TASKS.md — Tableau des tâches partagé (Claude + Codex)

Statuts : `À faire` · `En cours` · `À relire` · `Terminé` · `Bloqué`
Format : `- [statut] #ID — titre — **responsable** — branche`
Remarques de relecture : en sous-liste sous la tâche.

## Phase 0 — Mise en place
- [Terminé] #001 — Installer Unity 7.0 Alpha (7000.0.0a23) + modules Android/iOS + Visual Studio (via Unity Hub, dans C:\Program Files\Unity\…) — **Claude (chat)**
- [Terminé] #002 — Créer le projet Unity 2D (URP) dans ce dossier, qui contient déjà les fichiers de coordination (ne pas les supprimer). L'éditeur 7000.0.0a23 est installé — **Claude Code**
  - Fait le 2026-12-11 en ligne de commande avec le template officiel « Universal 2D » 9.0.1 (2D Renderer, URP 17.7.0, Input System 7.0.0). Création sans erreur ; URP assigné à tous les niveaux de qualité ; fichiers de coordination intacts. Pas de branche : git pas encore installé (#003). À ouvrir une fois dans l'éditeur par Woody pour valider.
- [Terminé] #003 — Initialiser git + `.gitignore` Unity + premier commit (inclure les fichiers de coordination) — **Claude Code**
  - Fait le 2026-12-11 : Git 2.56.1 installé (winget), dépôt initialisé sur `main`, `.gitignore` (Unity + fichiers régénérés par Unity 7/CoreCLR : `*.gen.csproj`, `*.slnx`, `global.json`, `NuGet.config`) et `.gitattributes` (fins de ligne, YAML Unity, binaires). Identité git réglée pour ce dépôt seulement. Pas encore de dépôt distant (GitHub…) : à décider par Woody.
  - Relecture Codex (2026-12-11) : **OK pour fusion**. Suggestion appliquée en #009 : commentaire sur le pilote `unityyamlmerge` dans `.gitattributes`.
- [Terminé] #005b — Installer la configuration d'équipe préparée dans `setup/` : copier `setup/claude-agents/*.md` vers `.claude/agents/` et `setup/mcp.json` vers `.mcp.json` (avec l'accord de Woody), puis supprimer `setup/` — **Claude Code** — `claude/005b-setup`
  - Fait le 2026-12-11 avec l'accord de Woody. Correction : `code-reviewer` n'a pas d'outil d'édition, il renvoie donc son verdict au coordinateur, qui l'écrit dans `TASKS.md` ; outil `PowerShell` ajouté (PC Windows) pour `git diff` et les tests.
  - Relecture Codex (2026-12-11) : **À corriger** — frontmatter YAML invalide (`: ` non cité dans `description`), aussi présent dans `network-programmer.md`. Corrigé en #009 (descriptions des 5 agents entre guillemets) ; le relecteur ne lance plus Unity lui-même.
- [Terminé] #006 — Connexion Codex : installer Node.js si absent, `npm install -g @openai/codex`, faire lancer `codex login` par Woody, redémarrer la session, puis vérifier que Codex répond via `codex exec` en lecture seule (lui demander de résumer AGENTS.md) — **Claude Code** — `claude/006-codex-exec`
  - Fait le 2026-12-11 : Node.js v26 déjà présent, Codex CLI 0.177.1 installé, déjà connecté au compte ChatGPT de Woody. `codex mcp-server` n'existe plus : avec l'accord de Woody, passage à `codex exec` (`.mcp.json` supprimé, `CLAUDE.md`/`AGENTS.md`/`docs/TEAM.md`/`docs/DECISIONS.md` mis à jour). Test réussi : Codex a résumé `AGENTS.md` en lecture seule.
  - Relecture Codex (2026-12-11) : **À corriger** — `CLAUDE.md`/`AGENTS.md` demandaient à Codex de mettre `TASKS.md` à jour même en relecture. Corrigé en #009 : consignes distinctes réalisation / relecture.
- [À faire] #007 — Vérifier que les 13 agents de `.claude/agents/` sont reconnus (`/agents`, dans une nouvelle session ouverte sur ce dossier) et noter le résultat ici — **Claude Code**
- [Terminé] #004 — Créer la structure `Assets/_Project/` et les Assembly Definitions (après #002 et #006, confiée via `codex exec`) — **Codex** — `codex/004-structure`
  - Codex a créé la structure, les sept `.asmdef`, le marqueur Gameplay et les deux tests NUnit, puis ajouté le Test Framework 1.9.0. Fichiers et dépendances vérifiés statiquement. Génération des `.meta`, compilation et exécution des tests à valider dans Unity par Claude Code.
  - Validé par Claude Code le 2026-12-11 dans Unity 7000.0.0a23 (batchmode) : `.meta` générés, compilation sans erreur, tests EditMode 1/1 et PlayMode 1/1 réussis.
- [Terminé] #005 — Relire #004 — **Claude**
  - Verdict du code-reviewer (2026-12-11) : **OK pour fusion**, rien de bloquant. Dépendances des asmdef conformes, `.meta` complets, aucun avertissement venant du projet.
  - Suggestion 1 : le test EditMode protège peu (une classe vide ne crée pas de référence à UnityEngine même sans `noEngineReferences`) → tester directement l'asmdef ou passer par `CompilationPipeline` (voir #008).
  - Suggestion 2 : l'ancien namespace des outils d'éditeur masque `UnityEditor.Editor` (erreur CS0118 sur les inspecteurs personnalisés) → renommer en `RogueLikeGame.EditorTools` avant les premiers outils (voir #008).
  - Hors périmètre, sans effet : Unity a réordonné deux `rid` dans `UniversalRenderPipelineGlobalSettings.asset` et créé `ProjectSettings/SceneTemplateSettings.json`.
- [Terminé] #009 — Corrections issues de la relecture croisée de #003/#005b/#006 par Codex — **Claude Code** — `claude/009-corrections-relecture`
- [Terminé] #008 — Suites de la relecture de #004 : renommer l'assembly et le namespace Editor en `RogueLikeGame.EditorTools` ; rendre le test d'architecture Gameplay réellement protecteur — **Codex**
  - Assembly et namespace renommés, `.meta` conservé à l'identique. Les tests EditMode lisent les asmdef pour vérifier les dépendances exactes et l'interdiction des références moteur de Gameplay. Vérifications statiques réussies. Compilation et exécution dans Unity à valider par Claude Code.
  - Validé et relu par Claude Code le 2026-12-11 : compilation OK, EditMode 6/6, PlayMode 1/1. Relecture : **OK pour fusion**. Le test lit les `.asmdef` (plus fiable que la classe marqueur) et vérifie les dépendances exactes des 5 assemblies.

- [Terminé] #013 — Équipe complète : 8 nouveaux agents Claude, 4 personas Codex (`docs/roles/`), règle de quota, conventions de déterminisme multiplateforme — **Claude Code** — `claude/013-equipe-complete`
  - Relecture Codex (2026-12-11), 1er passage **À corriger** : chevauchement game-designer / balance-designer, frontières outils / build / tests et dossier `Scenes/`, tâche #026 (GDD, tests séparés en #028), `float`/`double` interdits aussi dans l'économie. Tout corrigé ; 2e passage : #028 manquante et alignement `float`/`double` → corrigés, fusion.

## Phase 1 — Concept (le brainstorming avec Woody, nourri par les propositions des rôles)
- [Terminé] #010 — Brainstorming du concept avec Woody — **Claude + Woody**
  - 2026-12-12 : univers des JDR de Woody + touche FF10, combat hybride 2 rangs, coop duo, run de 45–60 min, art « Épopée 16 bits » 32×32 (voir `docs/DECISIONS.md`, `docs/sources/`).
- [Terminé] #011 — Rédiger `docs/GDD.md` (boucle de jeu, coop, progression roguelike) — **game-designer**
  - 2026-12-12 : GDD v1 écrit, relu par Claude Code (aucun nom emprunté) et complété avec les réponses de Woody (héros sur le plateau, Auron + Peikko, Voile commun, Ordre du Dernier Rempart). Prochaines étapes : #020, #021, #029–#033.
- [À faire] #012 — Concepts visuels pixel art (palette, style, 3 unités d'exemple), sur brief de l'`art-director` (#015) — **ChatGPT (via Woody)**
- [Terminé] #014 — Premier `docs/PLANNING.md` : jalons (prototype solo → tranche verticale → alpha coop → démo → sortie PC → mobile), critères de « terminé », risques et parades — **producer**
- [Terminé] #015 — Proposer 3 directions artistiques (taille des sprites, palette, ambiance) pour le brainstorming ; brief #012 une fois le choix fait — **art-director**
- [Terminé] #016 — Proposer 3 pistes d'univers (ton, factions, conséquences sur les mécaniques) pour le brainstorming — **narrative-designer**
  - #014 : `docs/PLANNING.md` écrit (7 jalons S/M/L, chemin critique, 8 risques, décisions attendues de Woody). #015 : `docs/ART.md`, 3 directions (A « Figurines de poche » 24×24 recommandée, B « Épopée 16 bits », C « Arcade contrastée »). #016 : `docs/NARRATIVE.md`, 3 univers (A « Les Veilleurs du Brasier » recommandé, B « Sous la Souche », C « L'Arche de Ferraille ») — 2026-12-11, à présenter à Woody pour #010.
- [À faire] #017 — Proposer 3 identités sonores, après le choix d'univers et d'art — **audio-designer**
- [À faire] #018 — Positionnement et pitch (1 phrase, 1 paragraphe), après le GDD — **marketing-community**

## Phase 2 — Fondations (à détailler après le GDD)
- [À relire] #020 — Modèle de données : unités, objets, synergies (ScriptableObjects) — **Codex** — `codex/020-data`
  - Codex : modèle, conversions, validation et menu « Rogue Like Game/Données/Générer les données du prototype » livrés. BALANCE v1 à une étoile, coût = rareté (0 hors boutique). Race et élément non précisés = None. 24 unités dont petit slime, Rejeton et Objet animé, 52 compétences, 3 synergies, 3 reliques et Broche de départ. Les compétences purement descriptives renvoient null et ne consomment ni tour ni mana. Voir SkillData.Limitations.
  - Frise exacte avec référence 1 et coûts 120/180. Silence estimé pour 8 acteurs V5 sans pertes ni ultimes (300 × 8 / 24 = 100 actions). Vagues 2 à 20 aux actions 101 à 110 puis limite, soit 110 dégâts. Impossible de garantir les tics 300/320…480 et 500, surtout si les effectifs changent.
  - Écarts généraux : départages par rang avant colonne et proximité selon la cible, tirs et colonnes sur cible proche des deux rangs, seuils stricts <50 % et <34 % au lieu de ≤ moitié et ≤ tiers, défensifs retestés si mana insuffisant, réaction après dégâts. Étourdissement en tours (Ignaf 1 pour 20 tics). Drain sans transfert à Nox, Ysold et au spectre. Gain par coup global +5 même pour élite et gardien (+2 prévu).
  - Recrues : Mur de terre sur tous les voisins, sans sélection du plus blessé. Roulade, Peau de roche, Provocation, Voix intérieure, Silence de Dorchadas, Fumigène et Esquive de comptoir inactifs. Voile noir sans priorité au mana, Grand pétard à 5 partout au lieu de 10 au centre. Réparation sans proximité, Piège à ressort inactif. Prière et Réparation sur le plus blessé au lieu de la cible du seuil, Aube sans lien fraternel. Miguel sans malus d’attaque, placement du Rejeton selon le moteur, sans double soin si plateau plein. Essence partagée sans soin allié (cible commune aux effets).
  - Manoir : pas de division des slimes, bonus cumulable de l’alchimiste, Charme, Coup du roi ni échange du Roque. Échec et mat sans priorité aux isolés, Fou sans priorité aux faibles PV arrière. Inversion locale de colonne hors simulation.
  - Hors moteur : posture, pénalité de rang, fusion et progression des effets, activation des synergies, équipement et bonus de reliques, passif et Lien d’essence d’Auron (dont bonus d’objet animé), préparation, boutique, économie et calcul du Voile.
  - Vérifications : compilation Roslyn avec DLL Unity 7 et NUnit, 7 tests exécutés sous .NET avec substituts Unity, double génération en mémoire (85 objets conservés). Assemblies déjà conformes. Unity non lancé, import, .meta, persistance des assets et Test Runner à vérifier à l’intégration.
- [Terminé] #021 — Moteur de combat au tour par tour en C# pur, déterministe (après #026) — **Claude (gameplay)**
  - 2026-12-12 : `CombatSimulator.Run(CombatSetup)` → résultat + journal d'événements + empreinte FNV-1a. Il gère 2 rangs, une frise en tics (120/V, Ultime 180/V), les compétences Offensif/Défensif/Ultime pilotées par les données, l'étourdissement en tics, le Silence par vagues à partir du tic 300 et la limite au tic 500. Relu par code-reviewer, corrections B1-B3 et I1-I6 faites. EditMode 46/46 sous Unity. Empreinte de référence `0x2bcc9e1e581e6830` (test `ReferenceScenario`).
- [À faire] #035 — Combler les écarts moteur ↔ BALANCE : pénalité hors rang, bonus de départ (synergies, reliques, passif d'Auron), modificateurs de stats en combat, déclencheurs spéciaux (allié adjacent, coup mortel, première Ultime ennemie, toutes les N actions, provocation, charme), effets à la mort, ciblages spéciaux — **gameplay-programmer**
- [À faire] #022 — Tests EditMode du moteur de combat — **Codex**
- [À faire] #023 — Boutique et économie (après #026) — **Claude (gameplay)**
- [À faire] #024 — Éditeur de données / outil d'équilibrage — **Codex**
- [À faire] #025 — Choix de la solution réseau pour la coop — **Claude (réseau)** + validation Woody
- [Terminé] #026 — Générateur aléatoire déterministe maison (graine, sous-flux, état sérialisable), en C# pur dans Gameplay ; ne dépend pas du GDD — **Codex (réalisation confiée par Claude Code)** — `codex/026-rng`
  - Codex : PCG32 XSH-RR en C# pur, tirages bornés par rejet, sous-flux FNV-1a et état restaurable. Tests EditMode de référence ajoutés (six sorties publiées et quatre calculées depuis le code C officiel, restauration, indépendance et bornes). Compilation C# avec contrôle des débordements et essai autonome sous .NET réussis. Validation Unity et génération des `.meta` par Claude Code. La campagne multiplateforme reste en #028.
  - Validé par Claude Code le 2026-12-11 : compilation OK, EditMode 11/11. Relecture code-reviewer : **OK pour fusion** (PCG32 conforme à la référence, 10 valeurs recalculées indépendamment ; `NextInt` sans biais ; déterministe). Suggestions reportées en #028.
- [Terminé] #028 — Tests de reproductibilité du générateur (même graine ⇒ même suite, état sauvegardé puis restauré, sous-flux indépendants) (après #026), et suites de la relecture de #026 : `RngState` en champs publics (sinon `JsonUtility` produit `{}`), graine des sous-flux dérivée du hachage, documenter que `Fork` ne dépend pas de la position du parent (mettre round/combat dans la clé) — **Codex (tests)** — `codex/028-rng-tests`
  - Codex : champs publics sérialisables, validation de l'incrément impair conservée et graine enfant dérivée par XOR avec le hachage. Tests de reprise directe et via JSON, des sous-flux, du mélange et des bornes et fréquences de `NextInt`. Empreinte FNV-1a 64 `0x80a8c84f6e5a0061` sur 10 000 sorties (graine 42, flux 54, octets de poids faible en premier), vérifiée par un calcul indépendant qui retrouve les dix sorties de référence.
  - Compilation C# avec contrôle des débordements et neuf cas RNG exécutés avec succès sous .NET. Claude Code doit lancer la suite EditMode sous Unity pour valider notamment l'aller-retour `JsonUtility`.
  - Validé et relu par Claude Code le 2026-12-11 : EditMode 16/16 (dont aller-retour `JsonUtility`) ; `RngState` en champs, graine des sous-flux dérivée du hachage, doc de `Fork`. **OK pour fusion**.
- [À faire] #029 — Plateau et placement des unités (après #011, #021) — **gameplay-programmer**
- [À faire] #030 — UI minimale du prototype : boutique, plateau, combat, fin de partie (après #029) — **ui-developer**
- [À faire] #031 — Scène de prototype jouable de bout en bout (après #030) — **Claude Code**
- [À faire] #032 — 8 à 10 unités de test en données (après #020 et #011) — **balance-designer**
- [À faire] #033 — Plan de playtest du prototype solo, puis compte rendu du playtest de Woody (après #031) — **qa-tester**
- [Terminé] #027 — Script de build PC Windows en une commande (tests + build) — **Codex (build)** — `codex/027-build-pc`
  - Codex : point d'entrée Windows x64 et script PowerShell 5.1 ajoutés. Version temporaire restaurée après la build. Succès, arrêt au premier échec et -SkipTests vérifiés avec Unity simulé. Validation Unity par Claude Code.
  - Validé par Claude Code le 2026-12-11 : `build.ps1 -Version 0.1.0` → tests EditMode/PlayMode OK, build Windows OK (`Builds\Windows\Rogue Like Game.exe`), `bundleVersion` restaurée. Relecture code-reviewer : **OK pour fusion** ; suggestions reportées en #034.
- [À relire] #034 — Améliorations de build.ps1 issues de la relecture : `$proc.Handle` (ExitCode PS 5.1), message clair si tests échoués (code 2) ou éditeur déjà ouvert, chemin de l'exe recalculé plutôt que lu dans le log, sous-dossiers de résultats horodatés — **Codex (build)**
  - Codex : lecture du code de sortie via Handle, diagnostics en français (projet ouvert détecté dans le journal), chemin calculé depuis productName et dossiers horodatés uniques. Syntaxe et cinq scénarios simulés validés sous PowerShell 5.1, sans lancer Unity.
