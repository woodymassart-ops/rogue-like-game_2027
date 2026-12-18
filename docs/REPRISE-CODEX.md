# Reprise du projet par Codex (si Claude atteint sa limite)

Mis à jour le 18/12 vers 2 h 20. Le directeur créatif est Woody. Toujours lui répondre en français. Il a carte blanche sur le design.

## Où en est le projet

- **Dernière version livrée** : 0.94.0. Elle est sur `main`, poussée sur `origin` (GitHub privé), et le zip se trouve dans `RogueLikeGame-codex/Builds/`.
- **Worktree de travail** : `C:\Users\demol\Games\UnityProjects\RogueLikeGame-codex`. Son code n'est pas encore commité, sur la branche `claude/170-ennemis`. Elle contient :
  - six ennemis animés : alchimiste, archer, chandelier, goule, slime, spectre ;
  - un correctif de `decouper_animations.py` : la hauteur cible est désormais celle du sprite `_0`, sans minimum de 64 px ;
  - le redécoupage de l'araignée, de la gargouille, de la porte, du canon et d'Ipapip ;
  - un correctif des sols de terrain : un nouveau calque `_floors` sous les unités, que `BringToFront` ne fait plus passer devant les personnages (`PrototypeBoard.cs`, `PrototypeShots.cs`, `PrototypeTheme.cs`).
- **Build 0.94** : lancé, résultat inconnu. Pour le relancer :
  - `./build.ps1 -Version 0.94.0` dans le worktree ;
  - puis les autoshots `Builds\Windows\Rogue Like Game.exe -autoshot <dossier> -screen-width 1280 -screen-height 720 -screen-fullscreen 0`, puis la même chose en 1920x1080 ;
  - enfin, chercher `Exception` dans le dernier `Player.log` sous `%USERPROFILE%\AppData\LocalLow`.

## Livrer une version

1. Dans `TASKS.md`, remplacer « À relire » par « relu · Fait (X) ».
2. Ajouter une ligne dans `EQUIPE.md`.
3. Lancer `git checkout -- Assets/Settings ProjectSettings`.
4. Lancer `git add -A Assets/_Project TASKS.md docs EQUIPE.md`.
5. Chercher dans le diff les motifs de clé de `ship.sh` (clés Google, OpenAI, Hugging Face, variable Gemini). Il ne doit y en avoir **aucun**.
6. Commiter.
7. Lancer `git rebase main`.
8. Dans `C:\Users\demol\Games\UnityProjects\Rogue Like Game`, lancer `git merge --ff-only <branche>`, puis `git push origin main`.
9. Zipper `Builds\Windows` (sans `*DontShip*`) dans `Builds\RogueLikeGame-X-Windows.zip`, puis supprimer l'ancien zip.

## Règles

- Ne jamais lire, afficher ou commiter de clé ou de jeton.
- Ne pas créer de compte.
- Woody publie lui-même tout ce qui est public.
- Ne pas lancer de build pendant que Woody joue. Les processus à surveiller : `Rogue Like Game`, `League of Legends`, `SlayTheSpire2`.
- Un seul build par lot.
- Ne jamais affaiblir les ennemis après une défaite : renforcer plutôt le joueur, et vérifier par des simulations.
- Le héros s'affiche « Aurun Steinhart ». Son identifiant interne `auron` ne change pas.
- Ne pas modifier companyName ni productName.

## Prochains lots

1. **Finir et livrer la 0.94.**
2. **#171, familles de Yunnah.** Le brief est `docs/design/brief-171-yunnah.txt` :
   - la recrue Yunnah n'a aucune famille ;
   - l'héroïne a la famille « chope », peu cohérente pour elle ;
   - proposition : lui donner Reflets, plus une 2e famille au palier 3 ;
   - équilibrage visé : ±2 points.
3. **Étude du combat** (lisibilité et interaction pendant les combats).
   - Si `docs/design/combat-interaction-et-lisibilite.md` n'existe pas, la relancer en lecture seule. Woody trouve les informations de combat mal présentées et veut plus d'interaction : comparer avec les auto-battlers solo et proposer 3 options compatibles avec le déterminisme et la coop.
   - **Woody choisit l'option** avant tout prototype.
   - Appliquer directement les corrections de lisibilité.
4. Animer les ennemis restants par paquets de 3. Les feuilles d'animation sont générées avec `route_media.py image --route codex-cli` puis découpées avec `docs/sources/art/antigravity/decouper_animations.py`.
5. Playtest avec d'autres joueurs, avec `docs/QA/playtest-1-*.md`.

## En attente de Woody

- Tests de la coop en ligne sur 2 PC : déplacements et reconnexion.
- Avis sur le son.
- Nom du studio.
- Choix de l'option d'interaction en combat.
