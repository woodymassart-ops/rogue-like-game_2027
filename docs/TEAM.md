# TEAM — L'équipe et comment la faire travailler

## Organigramme
```
                         Woody — directeur créatif (décide)
                                        │
            Claude — chat claude.ai (salle de pilotage : brainstorming, décisions)
                                        │   (via les fichiers du projet)
                     Claude Code — coordinateur, intégration Unity, git
                                        │
   ┌────────────────┬───────────────────┼───────────────────┬────────────────────┐
 PRODUCTION       DESIGN              ART & SON           PROGRAMMATION         QUALITÉ & SORTIE
 producer         game-designer       art-director        gameplay-programmer   qa-tester
                  balance-designer    technical-artist    network-programmer    marketing-community
                  narrative-designer  audio-designer      ui-developer          code-reviewer
                                      ChatGPT (visuels,   ─────────────────     ─────────────────
                                      via Woody)          Codex :               Codex :
                                                          outils & données      build & release
                                                          tests automatisés     relecture de Claude
```

## Les rôles
| Rôle | Qui | Ce qu'il défend | Livrables principaux |
|---|---|---|---|
| Producteur | agent `producer` | Que le jeu sorte : périmètre minimal, jalons tenus | `TASKS.md`, `docs/PLANNING.md` |
| Game designer | agent `game-designer` | Une boucle de jeu claire et des choix intéressants | `docs/GDD.md` |
| Designer systèmes et équilibrage | agent `balance-designer` | Pas de stratégie dominante, des nombres lisibles | `docs/BALANCE.md`, valeurs des données |
| Narrative designer | agent `narrative-designer` | Un univers au service du gameplay, des textes courts | `docs/NARRATIVE.md`, textes du jeu |
| Directeur artistique | agent `art-director` | Cohérence et lisibilité du pixel art | `docs/ART.md`, briefs `docs/briefs/art/` |
| Production des visuels | ChatGPT via Woody, ou pack d'assets | — | sprites dans `Assets/_Project/Art/` |
| Technical artist | agent `technical-artist` | Des pixels nets partout, un pipeline simple | réglages d'import, animations, `Assets/_Project/VFX/` |
| Sound designer et compositeur | agent `audio-designer` | Un retour sonore pour chaque action, sans fatigue | `docs/AUDIO.md`, `Assets/_Project/Audio/` |
| Programmeur gameplay | agent `gameplay-programmer` | Moteur en C# pur, déterministe, piloté par commandes | `Assets/_Project/Scripts/Gameplay/` |
| Programmeur réseau | agent `network-programmer` | Coop par échange de commandes, sans désynchronisation | `Assets/_Project/Scripts/Network/` |
| Développeur UI/UX | agent `ui-developer` | Interfaces lisibles sur PC et mobile | `Assets/_Project/Scripts/UI/`, `Assets/_Project/UI/` |
| Testeur QA | agent `qa-tester` | Le point de vue du joueur, zéro bug bloquant montré | `docs/QA/` (plans, bugs, playtests) |
| Marketing et communauté | agent `marketing-community` | Un jeu montrable, une promesse tenue | `docs/marketing/` |
| Relecteur (code de Codex) | agent `code-reviewer` | Qualité avant fusion | verdict dans `TASKS.md` |
| Programmeur outils et données | Codex — `docs/roles/codex-tools-programmer.md` | Contenu facile à créer, impossible à casser | `Scripts/Data/`, `Editor/`, outil d'équilibrage |
| Ingénieur tests automatisés | Codex — `docs/roles/codex-test-engineer.md` | Déterminisme garanti par les tests | `Assets/_Project/Tests/` |
| Ingénieur build et release | Codex — `docs/roles/codex-build-engineer.md` | Une build reproductible en une commande | scripts de build, `CHANGELOG.md` |
| Relecteur (code de Claude) | Codex — `docs/roles/codex-reviewer.md` | Qualité avant fusion | verdict reporté par Claude Code |

Chaque rôle est **indépendant** : il travaille dans son domaine, peut coder dans ses dossiers, et passe par `TASKS.md` pour demander quelque chose à un autre rôle. Les désaccords et les choix créatifs remontent à Woody.

## Fichiers clés
| Fichier | Rôle |
|---|---|
| `CLAUDE.md` / `AGENTS.md` | Règles communes (même contenu) |
| `.claude/agents/*.md` | Les 13 agents Claude |
| `docs/roles/*.md` | Les 4 personas de Codex |
| `TASKS.md` | Tableau des tâches partagé |
| `docs/CONTEXTE.md` | Résumé de ce qui a été décidé avant |
| `docs/DECISIONS.md` | Journal des décisions |
| `docs/PLANNING.md` | Jalons et risques (producteur) |
| `docs/GDD.md` | Concept du jeu (après le brainstorming) |

## Comment Claude Code fait travailler l'équipe
- **Agents Claude** : Claude Code les appelle comme sous-agents (`.claude/agents/`), un par tâche.
- **Codex** : Claude Code crée la branche `codex/<id>-<sujet>`, puis lance `codex exec` avec une consigne qui cite la persona (`docs/roles/…`), la tâche et `AGENTS.md`. Il valide ensuite dans Unity et commite (`[Codex] …`).
- **Quotas** : la réalisation lourde va à Codex par défaut ; Claude Code surveille sa consommation et passe le relais à Codex si besoin (voir `CLAUDE.md`, « Répartition de la charge »).

## Au quotidien
- « Relis TASKS.md et continue » : Claude Code reprend où il en était.
- « Confie #0XX à Codex » / « Fais relire #0XX par Codex » : délégation via `codex exec`.
- « Utilise l'agent art-director pour… » : appel d'un rôle précis.
- Les décisions prises dans le chat claude.ai sont reportées dans `docs/DECISIONS.md`.

## Historique du démarrage
Mise en place faite le 2026-12-11 (tâches #002 à #009 et #013) : projet Unity, git, agents, Codex CLI 0.177.1 (`codex exec`, sans MCP), structure `Assets/_Project/`.
