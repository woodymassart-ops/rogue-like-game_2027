# Skills tiers

18 skills issus de https://github.com/gamedev-skills/awesome-gamedev-agent-skills (commit 38c4a02, licence Apache-2.0, voir LICENSE-gamedev-skills et NOTICE-gamedev-skills), installés le 2026-12-12 à la demande de Woody. Relus avant installation : aucun accès réseau dans les scripts, aucune instruction cachée. Le dossier agents/ (spécifique à OpenAI) a été retiré.

En cas de conflit, les règles du projet (CLAUDE.md, AGENTS.md, docs/) priment sur ces skills ; ils visent Unity 6, et nous sommes sur Unity 7 Alpha.

## Agent Sprite Forge (0.7.0)

Les skills codeart2d, generate2dmap, generate2dmedia, generate2dsprite et video2dsprite viennent de https://github.com/0x0funky/agent-sprite-forge (commit 7c9266a, licence MIT, voir LICENSE-agent-sprite-forge). Ils ont été installés le 2026-12-12 avec `tools/install_skills.py --dest`, et le manifeste est `.agent-sprite-forge.install.json`.

Relecture avant installation : les seuls services contactés sont les API officielles (OpenAI, Google, xAI, BytePlus, fal) ; les appels système se limitent à ffmpeg, ffprobe, taskkill et git ; aucune instruction cachée.

Prérequis :
- Python 3.13 (`py -3.13`), avec numpy, Pillow et scipy ;
- ffmpeg 9.

Route d'images disponible : Codex CLI, qui utilise l'abonnement de Woody et ne coûte aucun crédit d'API. Aucune route vidéo n'est disponible (elle demanderait une clé xAI ou fal payante).

Les clés d'API ne vont jamais dans le dépôt.

- 2026-12-12 : ajout de unity-csharp-scripting, unity-input-system, unity-navmesh, unity-physics, unity-tilemap-2d (même dépôt gamedev-skills/awesome-gamedev-agent-skills, même licence).

## Ponytail

Le skill `ponytail` (mode « développeur senior paresseux » : le plus petit changement complet) vient de https://github.com/DietrichGebert/ponytail (`skills/ponytail/SKILL.md`, licence MIT, voir LICENSE-ponytail). Il a été installé le 2026-12-14 à la demande de Woody.

Seul le fichier `SKILL.md` a été copié (52 lignes de consignes, relues : aucune commande, aucun lien, aucune instruction cachée). Les scripts, hooks et plugins du dépôt n'ont **pas** été installés.

Les règles du projet priment : on répond toujours en français, et le résumé de fin de message suit nos conventions.
