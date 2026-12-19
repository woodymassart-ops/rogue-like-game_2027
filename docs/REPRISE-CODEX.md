# Reprise du projet par Codex (si Claude atteint sa limite)

Mis à jour le 18/12 vers 17 h 30. Directeur créatif : Woody (toujours en français, carte blanche sur le design).

## Où en est le projet
- Dernière version livrée : **1.02.0** (main, origin, zip dans RogueLikeGame-codex/Builds).
- En cours : **#183** sur la branche `codex/183-fix` du worktree `C:\Users\demol\Games\UnityProjects\RogueLikeGame-codex` : grands légendaires (Maître des brumes, Don Gabriel) affichés trop petits ; noms des légendaires tronqués dans la boutique. Ensuite build 1.03.
- Lancer Codex : `codex exec -c 'windows.sandbox="unelevated"' -s workspace-write -` (sinon aucune commande ne passe).
- Build : `./build.ps1 -Version X` puis autoshots 720p/1080p ; les tests marqués Unity (icônes, assets) ne tournent qu'au build.

## Point au 19/12 ~00:30 (Claude, quota hebdo 88 %)
- Livré : 1.11 → 1.20 (hexagones lots 1-4, contact mêlée, barres « Cartouche tactique », animations de 11 ennemis). 1.21 (#203 : rejeton, objet animé, esprit des marées) : build INTERROMPU (PC éteint le 19/12 ~01:00) ; fichiers non commités sur codex/203-anim-p3 dans le worktree (planches + .meta + TASKS #204–#213) : relancer build121 puis livrer.
- Suivant : #204 (brief prêt dans le scratchpad de Claude ; résumé : arène projetée dans le sol de chaque salle, rien dans les murs ; locomotion continue et fluide, marche procédurale, idle désynchronisé ; présentation seulement). Puis #205 retours visuels/sons, puis mode « joueur automatique » (bot qui joue une partie complète avec journal + captures) pour qu'Antigravity analyse chaque livraison.
- Règle Woody : Antigravity ne produit pas de sprites (études/QA uniquement). Rapport QA d'Antigravity sur 1.20 en cours.

## Prochains lots (mis à jour le 18/12 au soir)
1. **1.11** — #192 (taille d'Aurun, barres de vie au-dessus des têtes, altérations sur le flanc, emprise des ennemis) puis #194 (coop : événement sans choix, « Retour au menu » seul). Briefs dans le scratchpad de Claude ; Codex tourne sur `codex/192-194`.
2. **Phase 2 du combat (décidée par Woody le 18/12 : option B, grille hexagonale)** — étude docs/design/combat-phase-2.md, 5 lots ; lot 1 = #195 (arène hex + déplacements réels), choix par défaut de la section 5. Barres : maquette 1 « Cartouche tactique » ; animations : scénario Extension.
   - (livré) **1.12** — #193 combat vivant : lecture en temps continu (toutes les unités agissent en même temps, façon TFT), mêlées qui marchent vers leur cible, animations d'attaque/hit/mort sur chaque unité, chocs. Présentation seulement : simulation, coop et équilibrage inchangés. Phase 2 éventuelle : déplacements réels dans les règles.
3. Animations manquantes (liste produite par #193) et cycles de marche, par paquets.
4. Épiques du JDR restants : Estald Colmund, le Troll lanceur de vache, l'Ours de flamme (concept validé : docs/sources/art/epiques-jdr-concept.png).
5. **Héros Aldo Cinano, le Désaccordé** (barde au violon, masque vénitien noir et rouge, balafre joue gauche) — fiche fournie par Woody le 18/12 (PDF dans ses Téléchargements, non copié). Woody d'accord pour le faire après le combat vivant. Retirer « Sigil » (D&D). À confirmer : à qui appartient le personnage (accord du joueur) ; planche de concept à faire valider avant tout dessin.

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
