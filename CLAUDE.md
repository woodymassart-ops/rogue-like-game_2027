# CLAUDE.md — Règles communes du projet « Rogue Like Game »

Ce fichier est lu par **Claude** (Claude Code et ses agents). Le même contenu se trouve dans `AGENTS.md` pour **Codex**.
Les deux IA travaillent sur ce dépôt ensemble, sous la direction de Woody (le directeur du projet).

## Le projet
- Auto-battler roguelike **coopératif, au tour par tour**, inspiré de The Bazaar et Teamfight Tactics.
- **2D pixel art**, Unity **7.0 Alpha** (7000.0.0a23), URP 2D.
- Plateformes : **PC (Windows)** d'abord, puis **Android / iOS**.
- Le concept détaillé est dans `docs/GDD.md` (rempli après le brainstorming).

## Qui fait quoi
| Domaine | Responsable | Dossier |
|---|---|---|
| Pilotage, brainstorming, décisions, vérification dans l'éditeur | Claude (chat claude.ai) avec Woody | `docs/` |
| **Coordination de l'équipe, intégration, git** | **Claude Code (agent principal)** | tout |
| Game design (règles, unités, synergies, équilibrage) | agent `game-designer` | `docs/` |
| Gameplay (combat, plateau, boutique, IA ennemie) | agent `gameplay-programmer` | `Assets/_Project/Scripts/Gameplay/` |
| Coop / réseau | agent `network-programmer` | `Assets/_Project/Scripts/Network/` |
| UI / UX (PC + mobile) | agent `ui-developer` | `Assets/_Project/Scripts/UI/`, `Assets/_Project/UI/` |
| Relecture du code de Codex | agent `code-reviewer` | — |
| **Outils & données** (ScriptableObjects, éditeurs de données, outils d'équilibrage) | **Codex** | `Assets/_Project/Scripts/Data/`, `Assets/_Project/Editor/` |
| **Tests automatisés** | **Codex** | `Assets/_Project/Tests/` |
| **Relecture du code des agents Claude** | **Codex** | — |
| Direction artistique (concepts pixel art, palette, univers) | ChatGPT, via Woody | `docs/ART.md`, `Assets/_Project/Art/` |

Les agents Claude sont définis dans `.claude/agents/`. Ne modifie pas un dossier dont tu n'es pas responsable sans l'écrire dans `TASKS.md` d'abord.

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
- Espace de noms racine : `RogueLikeGame` (`RogueLikeGame.Gameplay`, `RogueLikeGame.Data`, `RogueLikeGame.Network`, `RogueLikeGame.UI`).
- Un **Assembly Definition** par dossier de scripts (`Gameplay`, `Data`, `Network`, `UI`, `Editor`, `Tests`).
- **Logique de jeu séparée de Unity** : les règles (combat, économie, boutique) sont en C# pur, sans `MonoBehaviour`, pour être testables et rejouables de façon déterministe (indispensable pour la coop).
- Aléatoire : toujours via un générateur à graine partagée (`System.Random` injecté), jamais `UnityEngine.Random` dans la logique.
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
docs/          (GDD.md, DECISIONS.md, TEAM.md)
TASKS.md
```

## Ne jamais commiter
`Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/` (voir `.gitignore`).
