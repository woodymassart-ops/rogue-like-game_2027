# TEAM — L'équipe et comment la lancer

## Organigramme
```
                    Woody (directeur du projet)
                               │
          Claude — chat claude.ai (salle de pilotage : brainstorming, décisions)
                               │   (via les fichiers du projet)
                 Claude Code (coordinateur, sur le PC)
     ┌──────────┬──────────┬────────────┬───────────┬──────────────┐
 game-designer gameplay-  network-   ui-developer code-reviewer   Codex (via MCP)
               programmer programmer                              outils, données,
                                                                  tests, relecture
                                                                  
 ChatGPT (direction artistique) ← via Woody
```

## Fichiers clés
| Fichier | Rôle |
|---|---|
| `CLAUDE.md` / `AGENTS.md` | Règles communes (même contenu) |
| `.claude/agents/*.md` | Définition des 5 agents Claude |
| `.mcp.json` | Connexion de Claude Code à Codex (`codex mcp-server`) |
| `TASKS.md` | Tableau des tâches partagé |
| `docs/CONTEXTE.md` | Résumé de ce qui a été décidé avant |
| `docs/DECISIONS.md` | Journal des décisions |
| `docs/GDD.md` | Concept du jeu (après le brainstorming) |

## Démarrage (une seule fois)
1. Ouvrir Claude Code (onglet **Code** de l'app Claude) sur ce dossier.
2. Envoyer le message de lancement ci-dessous. Claude Code installe les agents et la connexion Codex depuis le dossier `setup/` (tâche #005b).
3. Quand Claude Code le demande : ouvrir un terminal et lancer `codex login` (connexion au compte ChatGPT/OpenAI), puis redémarrer la session Claude Code et accepter le serveur MCP `codex` de `.mcp.json`.

## Message de lancement pour Claude Code
> Tu es le coordinateur de l'équipe. Lis CLAUDE.md, docs/TEAM.md, docs/CONTEXTE.md, docs/DECISIONS.md et TASKS.md. Termine #002 si besoin, puis fais dans l'ordre #003, #005b, #006 et #007. Arrête-toi pour me demander quand j'ai une action à faire (codex login, autorisations, redémarrage). À la fin, confie la tâche #004 à Codex via MCP, fais-la relire par l'agent code-reviewer, et donne-moi un compte rendu.

## Au quotidien
- « Relis TASKS.md et continue » : Claude Code reprend où il en était.
- « Confie #0XX à Codex » / « Fais relire #0XX par Codex » : délégation via MCP.
- « Utilise l'agent game-designer pour… » : appel d'un agent précis.
- Les décisions prises dans le chat claude.ai sont reportées dans `docs/DECISIONS.md`.
