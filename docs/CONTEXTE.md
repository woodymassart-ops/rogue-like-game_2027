# CONTEXTE — Ce qui a été décidé avant ta session

Résumé de la conversation de pilotage entre Woody (directeur du projet) et Claude (chat claude.ai, « salle de pilotage »).
Mis à jour le 11/12/2026.

## Le projet
- Nom provisoire : **Rogue Like Game**
- Genre : **auto-battler roguelike coopératif, au tour par tour**, inspiré de **The Bazaar** et **Teamfight Tactics**.
- Style : **2D pixel art**.
- Plateformes : **PC (Windows)** d'abord, puis **Android / iOS**. iOS nécessitera un Mac pour compiler.
- Le concept détaillé n'est **pas encore figé** : un brainstorming avec Woody va le définir, puis `docs/GDD.md` sera rédigé.

## Environnement
- PC Windows de Woody (`C:\Users\demol`).
- **Unity 7.0 Alpha (7000.0.0a23)**, installé via Unity Hub avec Visual Studio 2026 Community, Android Build Support (OpenJDK + SDK/NDK) et iOS Build Support. Choix assumé de Woody malgré le statut Alpha ; Unity 6.7 LTS est aussi installé et sert de repli si l'Alpha bloque.
- Dossier du projet : `C:\Users\demol\Games\UnityProjects\Rogue Like Game`
- Template visé : 2D URP.

## L'équipe
- **Claude (chat claude.ai)** : pilotage, brainstorming, décisions, manipulation de l'éditeur à l'écran si nécessaire. N'a pas de terminal sur le PC.
- **Claude Code (toi)** : code et commandes locales (Unity en ligne de commande, git, tests), et les rôles d'agents Claude décrits dans `CLAUDE.md` (designer, gameplay, réseau, UI, relecture).
- **Codex** : outils, données (ScriptableObjects), tests automatisés, relecture croisée. Lit `AGENTS.md`.
- **ChatGPT** : direction artistique (concepts pixel art, palette, univers).
- **Woody** : directeur du projet, arbitre les choix.

## Le plan
1. **Fondations** : projet Unity, git, structure `Assets/_Project/`, Assembly Definitions, tests qui tournent.
2. **Tranche jouable solo** : boutique → placement → combat auto → victoire/défaite.
3. **Boucle roguelike** : rounds, progression, objets, synergies, fin de run, outil d'équilibrage par simulation.
4. **Coop en ligne** : échange des actions joueurs uniquement + simulation déterministe identique sur chaque machine (graine partagée).

Règle d'or : **solo jouable d'abord, coop ensuite**. Le cœur du jeu est en **C# pur, déterministe et testable sans Unity**.

## Risques connus
- Unity 7 Alpha peut avoir des bugs bloquants → repli possible sur 6.7 LTS.
- Le pixel art cohérent est le point faible des IA → prévoir un pack d'assets comme base.
- Le « fun » se valide en jouant : les retours de Woody priment.

## Où trouver quoi
- Règles de l'équipe : `CLAUDE.md` / `AGENTS.md` (même contenu)
- Tâches : `TASKS.md`
- Décisions : `docs/DECISIONS.md`
- Concept : `docs/GDD.md` (à venir)
