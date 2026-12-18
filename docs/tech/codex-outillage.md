# Outillage Codex
AGENTS.md renvoie aux 13 fiches de rôle et aux 29 skills de `.claude/skills`, où restent licences et SOURCES.md.
Pour activer le menu natif une fois par copie du dépôt, exécuter à la racine dans PowerShell si la jonction est absente.
`New-Item -ItemType Directory -Force .agents | Out-Null; New-Item -ItemType Junction -Path .agents/skills -Target (Resolve-Path .claude/skills).Path`
Relancer `codex` à la racine et chercher `$ponytail` et `$game-ui-ux` avec `$`. Codex CLI 0.177.1 a détecté 29 skills via `skills/list` en test isolé.
