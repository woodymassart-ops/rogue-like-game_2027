# Reprise du projet par Codex (si Claude atteint sa limite)

Mis à jour le 18/12 vers 17 h 30. Directeur créatif : Woody (toujours en français, carte blanche sur le design).

## Où en est le projet
- Dernière version livrée : **1.02.0** (main, origin, zip dans RogueLikeGame-codex/Builds).
- En cours : **#183** sur la branche `codex/183-fix` du worktree `C:\Users\demol\Games\UnityProjects\RogueLikeGame-codex` : grands légendaires (Maître des brumes, Don Gabriel) affichés trop petits ; noms des légendaires tronqués dans la boutique. Ensuite build 1.03.
- Lancer Codex : `codex exec -c 'windows.sandbox="unelevated"' -s workspace-write -` (sinon aucune commande ne passe).
- Build : `./build.ps1 -Version X` puis autoshots 720p/1080p ; les tests marqués Unity (icônes, assets) ne tournent qu'au build.

## Prochains lots
1. Livrer 1.03 (#183).
2. Légendaires suivants par paquets de 3 (docs/design/roster-legendaires-epiques.md : Mère Braisière, Virecric, Mèchambre, Sourdent, L'Enversière), puis 9 épiques. Concept validé par Woody avant tout dessin ; pipeline : master magenta (route_media codex-cli) → to_sprite → planche d'animation → decouper_animations.py.
3. Synergies et terrain visibles en combat, boss à phases, problèmes tactiques, écart duo spécialiste (49 %), défis facultatifs, ennemis restants à animer.

## En attente de Woody
Retours de jeu (lisibilité, retenue d'Ultime, difficulté, son), coop en ligne 2 PC (protocole 15), playtest externe, nom du studio.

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
