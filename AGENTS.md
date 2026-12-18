# AGENTS.md — Règles communes du projet « Rogue Like Game »

Ce fichier est lu par **Codex**. Le même contenu se trouve dans `CLAUDE.md` pour **Claude**.
Les deux IA travaillent sur ce dépôt ensemble, sous la direction de Woody (le directeur du projet).

## Le projet
- Auto-battler roguelike **coopératif, au tour par tour**, inspiré de The Bazaar et Teamfight Tactics.
- **2D pixel art**, Unity **7.0 Alpha** (7000.0.0a23), URP 2D.
- Plateformes : **PC (Windows)** d'abord, puis **Android / iOS**.
- Le concept détaillé est dans `docs/GDD.md` (rempli après le brainstorming).

## Qui fait quoi
**Woody est le directeur créatif** : il tranche toutes les décisions de design, d'art, de son, de nom et de publication. Chaque rôle est **indépendant** : il a son domaine, ses dossiers et ses livrables, et passe par `TASKS.md` pour demander quelque chose à un autre rôle. La présentation complète de l'équipe est dans `docs/TEAM.md`.

| Rôle | Qui | Domaine et dossiers |
|---|---|---|
| Pilotage, brainstorming, décisions | Claude (chat claude.ai) avec Woody | `docs/` |
| **Coordination, intégration dans Unity, git, scènes** | **Claude Code (agent principal)** | tout, et `Assets/_Project/Scenes/` (les autres rôles y demandent leurs modifications via `TASKS.md`) |
| Production (planning, jalons, périmètre, risques) | agent `producer` | `TASKS.md`, `docs/PLANNING.md` |
| Game design (concept, règles, boucle de jeu) | agent `game-designer` | `docs/GDD.md` |
| Systèmes et équilibrage (économie, chiffres, difficulté) | agent `balance-designer` | `docs/BALANCE.md`, valeurs dans `Assets/_Project/Data/` |
| Narration (univers, textes, localisation) | agent `narrative-designer` | `docs/NARRATIVE.md` |
| Direction artistique (style, palette, briefs, validation) | agent `art-director` | `docs/ART.md`, `docs/briefs/art/` |
| Production des visuels | ChatGPT (via Woody) ou pack d'assets, sur brief de l'`art-director` | `Assets/_Project/Art/` |
| Intégration graphique (import, pixel perfect, animations, VFX) | agent `technical-artist` | `Assets/_Project/Art/`, `Assets/_Project/VFX/` |
| Son et musique | agent `audio-designer` | `docs/AUDIO.md`, `Assets/_Project/Audio/` |
| Gameplay (combat, plateau, boutique, IA ennemie) | agent `gameplay-programmer` | `Assets/_Project/Scripts/Gameplay/` |
| Coop / réseau | agent `network-programmer` | `Assets/_Project/Scripts/Network/` |
| UI / UX (PC + mobile) | agent `ui-developer` | `Assets/_Project/Scripts/UI/`, `Assets/_Project/UI/` |
| QA et playtests (plans de test, bugs) | agent `qa-tester` | `docs/QA/` |
| Marketing et communauté | agent `marketing-community` | `docs/marketing/` |
| Relecture du code de Codex | agent `code-reviewer` | — |
| **Outils et données** | **Codex** — persona `docs/roles/codex-tools-programmer.md` | `Assets/_Project/Scripts/Data/`, `Assets/_Project/Editor/` |
| **Tests automatisés** | **Codex** — persona `docs/roles/codex-test-engineer.md` | `Assets/_Project/Tests/` |
| **Build et release** | **Codex** — persona `docs/roles/codex-build-engineer.md` | scripts de build, `CHANGELOG.md` |
| **Relecture du code des agents Claude** | **Codex** — persona `docs/roles/codex-reviewer.md` | — |

Les agents Claude sont définis dans `.claude/agents/`, les personas de Codex dans `docs/roles/`. Tous les rôles peuvent écrire du code dans leur domaine. Ne modifie pas un dossier dont tu n'es pas responsable sans l'écrire dans `TASKS.md` d'abord.

## Répartition de la charge (quotas)
- Claude (forfait Pro de Woody) et Codex (compte ChatGPT de Woody) ont des **quotas séparés**. Par défaut, **la réalisation lourde va à Codex** ; Claude Code garde la coordination, les décisions d'architecture, l'intégration dans Unity et les relectures.
- **Claude Code vérifie sa consommation au début de chaque tâche** (outil de suivi d'usage de l'application Claude : fenêtres de 5 heures et de 7 jours ; si la mesure est indisponible, il délègue par défaut à Codex et écrit la note de relais à la fin de chaque tâche) : au-dessus de ~70 % de sa fenêtre de 5 heures, il confie à Codex tout ce qui peut l'être ; au-dessus de ~90 %, il écrit une **note de passage de relais** en tête de `TASKS.md` (où on en est, branche, prochaine étape) et s'arrête proprement.
- Si Claude n'est plus disponible, Woody peut lancer Codex lui-même avec « Lis AGENTS.md et TASKS.md, puis reprends la note de passage de relais ».
## Connexion Claude Code ↔ Codex
- Claude Code appelle Codex **en ligne de commande** avec `codex exec` (la commande `codex mcp-server` est absente de la version installée, Codex 0.177.1) :
  - travail : `codex exec -C "<dossier du projet>" -s workspace-write "<consigne>"` ;
  - relecture : `codex exec -C "<dossier du projet>" -s read-only "<consigne>"`.
- **Git autour d'un appel à Codex** : Claude Code crée la branche `codex/<id>-<sujet>` avant l'appel, puis commite le travail de Codex après l'appel (message préfixé `[Codex]`). Le bac à sable de Codex peut empêcher l'écriture dans `.git/`.
- **Claude Code est le coordinateur** : il donne à Codex ses tâches (outils, données, tests) et lui demande les relectures. Chaque demande à Codex cite l'identifiant de la tâche (`#020…`) et lui rappelle de lire `AGENTS.md` et `TASKS.md`.
- **Codex, quand Claude Code te confie une tâche de réalisation** : travaille uniquement sur la tâche demandée, sur la branche `codex/<id>-<sujet>` déjà créée par Claude Code (ne change pas de branche et ne commite pas : Claude Code le fait), mets `TASKS.md` à jour, puis réponds avec un résumé court (fichiers modifiés, tests lancés et résultat, points d'attention).
- **Codex, quand Claude Code te demande une relecture** (`-s read-only`) : examine la branche ou les commits indiqués, ne modifie aucun fichier (pas même `TASKS.md`), et réponds avec un verdict **OK pour fusion** / **À corriger** et des remarques précises (fichier, problème, correction), en séparant le bloquant des suggestions. Claude Code reporte le verdict dans `TASKS.md`.
- Les deux IA ne se voient pas l'une l'autre en dehors de ces appels : **tout ce qui doit durer va dans les fichiers** (`TASKS.md`, `docs/DECISIONS.md`, `docs/GDD.md`).

## Méthode de travail
1. **Toute tâche passe par `TASKS.md`** : prends une tâche `À faire` qui t'est assignée, passe-la `En cours`, puis `À relire` quand elle est finie.
2. **Une branche git par tâche** : `claude/<id>-<sujet>` ou `codex/<id>-<sujet>`. Jamais de commit direct sur `main`.
3. **Relecture croisée** : une tâche `À relire` est relue par l'autre IA avant fusion dans `main`. Les remarques vont dans `TASKS.md` sous la tâche.
4. **Petites tâches** : une tâche = un système ou une fonctionnalité testable.
5. Les décisions importantes (architecture, règles du jeu) vont dans `docs/DECISIONS.md`, datées et signées (Claude / Codex / Woody).
6. En cas de désaccord ou de doute sur le design : on demande à Woody.

## Conventions de code (C#)
- Espace de noms racine : `RogueLikeGame` (`RogueLikeGame.Gameplay`, `RogueLikeGame.Data`, `RogueLikeGame.Network`, `RogueLikeGame.UI`, `RogueLikeGame.EditorTools`).
- Un **Assembly Definition** par dossier de scripts (`Gameplay`, `Data`, `Network`, `UI`, `Editor`, `Tests`).
- **Logique de jeu séparée de Unity** : les règles (combat, économie, boutique) sont en C# pur, sans `MonoBehaviour`, pour être testables et rejouables de façon déterministe (indispensable pour la coop).
- Aléatoire : toujours via un **générateur maison déterministe** à graine partagée, injecté (pas `System.Random`, dont l'algorithme n'est pas garanti d'un runtime .NET à l'autre ; jamais `UnityEngine.Random` dans la logique).
- Données (unités, objets, synergies) en **ScriptableObjects** dans `Assets/_Project/Data/`.
- Nommage : `PascalCase` pour les types et méthodes, `_camelCase` pour les champs privés, `[SerializeField] private` plutôt que des champs publics.
- Pas de `Debug.Log` laissé dans le code fusionné. Pas de code mort.
- Chaque `.cs` et chaque asset est commité **avec son fichier `.meta`**.

## Structure
```
Assets/_Project/
  Scripts/{Gameplay,Data,Network,UI}/
  Editor/
  Tests/{EditMode,PlayMode}/
  Data/        (ScriptableObjects)
  Art/         (sprites pixel art)
  UI/          (UXML/USS ou prefabs)
  Scenes/
docs/          (GDD.md, DECISIONS.md, TEAM.md, PLANNING.md, BALANCE.md, NARRATIVE.md, ART.md, AUDIO.md, QA/, marketing/, briefs/, roles/)
TASKS.md
```

## Ne jamais commiter
`Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/` (voir `.gitignore`).

## Rôles
Avant de travailler, lis et adopte la fiche `.claude/agents/<rôle>.md` indiquée ci-dessous. Suis `ponytail` et les skills du tableau suivant. Ouvre directement `.claude/skills/<nom>/SKILL.md` même si le menu de Codex ne les liste pas. Les règles du projet priment.

| Tâche | Rôle |
|---|---|
| Planning et jalons | `producer` |
| Règles et boucle de jeu | `game-designer` |
| Équilibrage et économie | `balance-designer` |
| Univers, textes et traduction | `narrative-designer` |
| Direction artistique et briefs | `art-director` |
| Import, animation et effets visuels | `technical-artist` |
| Son et musique | `audio-designer` |
| Combat, plateau, boutique et IA | `gameplay-programmer` |
| Coop et réseau | `network-programmer` |
| Interface et ergonomie | `ui-developer` avec `game-ui-ux` |
| Ressenti des interactions | `ui-developer` ou `technical-artist` selon le support, avec `game-feel` et `audio-design` |
| Playtests et anomalies | `qa-tester` |
| Marketing et communauté | `marketing-community` |
| Relecture de code | `code-reviewer` |

## Skills à lire avant de travailler (`.claude/skills/`)
Chaque rôle lit le `SKILL.md` des skills de sa ligne **avant** de commencer une tâche de son domaine, et applique leurs règles (Codex compris : lis-les dans le dépôt).

| Rôle | Skills |
|---|---|
| game-designer | roguelike, card-game (fusion, Éveils, boutique), rpg (statistiques, compétences), prototype-fast |
| balance-designer | rpg, roguelike |
| gameplay-programmer | roguelike (graines, ordre des tours), game-ai (IA ennemie), save-systems (sauvegarde de run), unity-scriptableobjects, unity-csharp-scripting (cycle de vie, sérialisation, discipline .meta/GUID) |
| ui-developer | game-ui-ux, game-feel, unity-input-system (glisser-déposer, tactile), unity-csharp-scripting |
| technical-artist | unity-tilemap-2d (décors en tuiles), unity-animation, shader-programming (flash d'impact, dissolution, contour de sélection), game-feel, performance-optimization |
| art-director | create-game-assets, generate2dsprite, generate2dmap, video2dsprite, codeart2d (seulement sur demande) |
| audio-designer | audio-design |
| network-programmer | roguelike (déterminisme), save-systems, unity-csharp-scripting |
| (référence, rarement utile : grille au tour par tour sans physique ni pathfinding) | unity-navmesh, unity-physics |
| producer, build | unity-build-pipeline, unity-build-size (mobile), steam-publish |
| qa-tester | game-ui-ux (accessibilité), performance-optimization |
| Selon le sujet | tower-defense (défense par vagues), generate2dmedia (médias 2D) |

## Suivi de l'équipe
`EQUIPE.md` (à la racine) montre en direct qui fait quoi pour Woody. Le coordinateur le met à jour à chaque lancement et à chaque fin de travail (tableau « En ce moment » et journal).
