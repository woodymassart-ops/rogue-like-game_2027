# Plan du premier playtest de Woody (#033)

Auteur : qa-tester. Date : 2026-12-12. Cible : prototype solo (Manoir des Haukke, 7 rounds, Aurun, 10 unités, 3 synergies : GDD §9). Build à tester : celle de la scène `Prototype.unity` (noter le commit dans la fiche).

**Rappel** : Woody est le directeur créatif, il connaît le jeu par cœur. Il joue donc à la fois « en joueur » et « en créateur ». Le plan sépare les deux : pendant la session il joue sans aide, les remarques de design se notent à part.

## 1. Objectifs

1. **Le fun** : une run de 7 rounds donne-t-elle envie d'en refaire une ? Y a-t-il un « moment » (fusion, synergie, victoire serrée) dont Woody parle spontanément ?
2. **La clarté** : comprend-il, sans aide, qu'il faut acheter, placer, puis cliquer sur Prêt ? Lit-il la frise ? Comprend-il pourquoi il gagne ou perd ?
3. **La difficulté** : courbe des rounds 1 à 7 (BALANCE : victoire attendue avec un jeu moyen ; élite au round 6 ; boss au round 7). Un joueur raisonnable perd-il trop tôt ou trop tard ?
4. **L'économie** : les lueurs sont-elles assez rares pour obliger à choisir (BALANCE §4 : ~62 lueurs sur la run) ? Les intérêts sont-ils remarqués ?
5. **Les bugs** : tout comportement inattendu est noté dans `docs/QA/BUGS.md` (créé au premier bug).

Hors périmètre de ce test : son, coop, méta-progression, art définitif (#038 en cours).

## 2. Préparation (10 min avant)

- Build à jour, résolution 1280x720 puis 1920x1080 (noter celle utilisée).
- Écran de capture ou enregistrement d'écran activé (OBS ou Win+G), micro ouvert pour « penser à voix haute ».
- Fiche de notes (section 6) imprimée ou ouverte à côté ; chronomètre.
- Ne pas relire le GDD juste avant. Ne pas toucher à la graine : première run avec la graine par défaut (17), pour comparer les runs entre elles.
- Une personne (ou Claude) joue le rôle d'observateur silencieux : il ne répond **pas** aux questions du joueur (il les note).

## 3. Scénario d'une session (40 minutes)

| Min | Étape | Consigne |
|---|---|---|
| 0-3 | Accueil | Dire seulement : « Voici un petit jeu de stratégie. Joue comme tu veux. Pense à voix haute. » Ne rien expliquer. |
| 3-15 | **Run 1 : découverte** (graine 17) | Jouer sans aide. L'observateur note les hésitations > 10 s et les clics sans effet. |
| 15-20 | Entretien 1 | Questions A (section 5), puis remplir la grille. |
| 20-32 | **Run 2 : maîtrise** (même graine, ou graine 18 si Woody veut changer) | Consigne : « Essaie de gagner. » Tester volontairement une synergie (Terre ou Néant). |
| 32-37 | Entretien 2 | Questions A + B. |
| 37-42 | **Tests ciblés** (5 min, optionnel) | Voir §4. |
| 42-45 | Conclusion | Questions C, priorité n°1 à corriger, note globale. |

Si une run est perdue tôt, la rejouer immédiatement avec la même graine (mesure de l'apprentissage) plutôt que de passer à une autre.

## 4. Tests ciblés (cas limites à provoquer, 5 min)

À faire par l'observateur ou à la demande : on cherche ce qui casse.
1. Acheter une unité avec trop peu de lueurs : le retour d'erreur est-il vu ? (E12)
2. Remplir le banc (6) et tenter un 7e achat. (E13)
3. Remplir le plateau au-delà de la limite (2 unités au rang 1). (E14)
4. Vendre une unité ★★ (fusion de 3 copies, puis vente). (E07)
5. Cliquer sur Prêt avec le plateau vide.
6. Passer le combat avec « Passer », puis utiliser x4 sur un combat entier : la frise reste-t-elle lisible ?
7. Redimensionner la fenêtre (1280x720, 1920x1080) et noter tout élément coupé ou illisible.
8. Perdre volontairement la run (ne rien acheter) : l'écran de défaite est-il clair ? « Recommencer » avec la même graine redonne-t-il les mêmes offres ?
9. Si possible : build mobile en paysage et en portrait, doigt et non souris (glisser-déposer non pris en charge, noter la réaction).

## 5. Questions à poser après chaque run

**A. Compréhension (sans aide, première run surtout)**
1. « Raconte-moi ce que tu as fait pendant la préparation. » (on vérifie qu'il a compris acheter, placer, Prêt)
2. Qu'as-tu cru que tu devais faire en arrivant sur l'écran ? Qu'as-tu cherché sans le trouver ?
3. À quoi sert la frise en haut pendant le combat ? Qu'y as-tu lu ?
4. Pourquoi as-tu gagné / perdu ce round ? (réponse spontanée : montre ce qui est lisible)
5. Que veulent dire « Voile », « lueurs », « rang », « synergie » pour toi ?

**B. Ressenti**
6. Quel a été le meilleur moment ? Le plus frustrant ?
7. Y a-t-il eu un moment où tu t'es ennuyé ? Où tu n'avais pas de vrai choix ?
8. Les combats : trop longs / trop courts ? Tu as accéléré (x2, x4) ? Tu as « Passé » ?
9. Y a-t-il une unité ou une synergie que tu as achetée « à chaque fois » ? Une que tu as ignorée ?
10. Difficulté : trop facile, juste, trop dur ? À partir de quel round ?
11. Les lueurs : t'en as-t-il manqué ? T'en restait-il en fin de round, pourquoi ?

**C. Envie de rejouer**
12. Tu relances une run tout de suite ? Pourquoi ou pourquoi pas ?
13. Une chose à changer en premier ? Une chose à ne surtout pas toucher ?
14. Quelle note de 1 à 5 pour : fun, clarté, difficulté (3 = juste), envie de rejouer.

## 6. Métriques à noter (par run)

À remplir par l'observateur pendant la partie, sauf mention.

| Mesure | Run 1 | Run 2 |
|---|---|---|
| Commit / build / résolution | | |
| Graine | | |
| Durée de la run (min) | | |
| **Rounds atteints** (sur 7) et issue (victoire du manoir / Voile à 0) | | |
| **Voile restant** à la fin (départ 20) | | |
| Voile perdu par round (R1..R7) | | |
| **Unités achetées** (total) / vendues / fusionnées (★★) | | |
| Lueurs dépensées / **lueurs inutilisées en fin de round** (par round) | | |
| Relances, montées de rang, verrous utilisés | | |
| Synergies actives (laquelle, à quel round) | | |
| Relique choisie (round 6) | | |
| Utilisation de la vitesse (x1/x2/x4) et de « Passer » (nombre de fois) | | |
| Temps de préparation par round (secondes) | | |
| **Moments de confusion** (nombre ; voir ci-dessous) | | |
| Erreurs affichées (lueurs insuffisantes, banc plein...) : nombre et réaction | | |
| Bugs rencontrés (référence BUGS.md) | | |

**Moment de confusion** = une hésitation de plus de 10 s, un clic sans effet, une question à voix haute (« c'est quoi... ? », « pourquoi... ? »), un retour en arrière. Noter pour chacun : round, ce qu'il regardait, ce qu'il a dit, ce qu'il a fini par faire.

| # | Round | Où (boutique / plateau / banc / frise / résultat) | Ce que dit Woody | Résolu comment | Lié à (E.. de l'audit) |
|---|---|---|---|---|---|
| | | | | | |

## 7. Grille de retours (à remplir après chaque run)

Note de 1 (mauvais) à 5 (excellent). Une phrase de justification par ligne.

| Axe | Run 1 | Run 2 | Justification |
|---|---|---|---|
| Clarté : je sais quoi faire | | | |
| Clarté : je comprends ce qui se passe en combat | | | |
| Clarté : je comprends pourquoi j'ai gagné/perdu | | | |
| Fun de la préparation (choix, boutique) | | | |
| Fun du combat (spectacle, tension) | | | |
| Difficulté (3 = juste) | | | |
| Économie (lueurs, relances, rang) | | | |
| Synergies : lisibles et utiles | | | |
| Fluidité (clics, temps morts) | | | |
| Envie de rejouer | | | |

Bloc libre : « Top 3 des frustrations » ; « Top 3 des bons moments » ; « Idées » (non triées, à confier au game-designer).

## 8. Critères pour dire « le prototype est fun »

Le jalon 1 (`PLANNING.md`) demande de prouver que boutique, placement, combat et résultat sont amusants. Proposition de seuils, à valider par Woody avant la session :

**Le prototype est considéré fun si, sur la session (2 runs) :**
1. Woody **relance une run de lui-même** sans qu'on le demande, au moins une fois (envie de rejouer >= 4/5).
2. Il décrit **au moins un moment mémorable** non scénarisé (une fusion, une synergie qui change tout, une victoire à 1 PV).
3. **Fun de la préparation et fun du combat >= 3,5/5** en moyenne.
4. Les décisions comptent : lors d'au moins **3 rounds sur 7** il hésite entre plusieurs options crédibles (pas de « meilleur achat évident » à chaque fois).
5. **Difficulté perçue entre 2,5 et 3,5/5** ; la run 1 se termine entre le round 4 et la fin (ni mort au round 1-2 sans comprendre, ni victoire écrasante), et la run 2 est meilleure que la run 1 (il apprend).
6. Le **Voile restant** en victoire est < 15 en moyenne (la victoire coûte quelque chose) et la défaite arrive plutôt aux rounds 5-7 qu'aux rounds 1-3.

**Le prototype est considéré compréhensible si :**
7. Woody enchaîne acheter, placer, Prêt **sans aide** en moins de 2 minutes au round 1 de la première run.
8. **Au plus 5 moments de confusion** en run 1, et **0 bloquant** (un bloquant = il n'a pas su faire une action nécessaire sans intervention de l'observateur).
9. Il explique correctement, après la run 1, pourquoi il a gagné ou perdu au moins un combat.

**Version montrable à quelqu'un d'autre** (règle QA) : aucun bug bloquant connu ; E01, E02, E12, E18 de l'audit (`ergonomie-prototype.md`) corrigés ou contournés.

**Décision en fin de session** : tous les seuils atteints -> passer aux étapes suivantes (coop, contenu) ; fun OK mais clarté KO -> corriger l'UX (top 10 de l'audit) puis refaire un test avec une personne extérieure ; fun KO -> séance de design avec le game-designer et le balance-designer avant d'ajouter du contenu.

## 9. Après la session

1. Même jour : copier les notes brutes dans `docs/QA/playtests/AAAA-MM-JJ-playtest-1.md` (qa-tester).
2. Résumer en 10 lignes : verdict (section 8), 3 forces, 3 faiblesses, chiffres clés (section 6).
3. Ouvrir une entrée dans `docs/QA/BUGS.md` par bug, une tâche dans `TASKS.md` par problème retenu (via le coordinateur), et demander à Codex un test automatisé pour chaque bug corrigé.
4. Répartir les retours : game-designer (règles, fun), balance-designer (difficulté, économie), ui-developer (clarté), art-director (lisibilité).
