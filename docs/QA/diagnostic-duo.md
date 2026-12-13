# Diagnostic : pourquoi le duo est trop dur (préparation de #078)

Fait par Claude le 2026-12-13, à partir des mesures existantes (docs/design/rival.md, « Réglages appliqués ») et du code (RunPlan, PrototypeManor, Targeting, RunSimulation). Aucune nouvelle simulation n'a été lancée : les mesures à faire sont listées au §3, pour Codex.

## 1. Où le duo perd

Le bot raisonnable affronte le Rival au cran Rusé. Le tableau donne le taux de victoire au premier essai, sur 200 graines.

| Rounds | Solo | Duo | Lecture |
|---|---:|---:|---|
| R1–R12 | 81–100 % | 86–100 % | **Le duo est égal ou meilleur.** |
| R13–R14 (boss Orélie) | 92 % / 76,5 % | 81 % / 70 % | Il décroche légèrement. |
| R15–R21 | 100 % partout | 90–98 % | Il décroche légèrement, mais régulièrement. |
| **R22 (Orsolf)** | **79,4 %** | **25,4 %** | **L'effondrement.** |

- Les boss tuent 53 duos au R14 et **93 au R22**, sur 200. Un duo gagne la run 15,5 à 16,5 fois sur 100, contre 58,5 à 65,5 en solo.
- **Au R22, les combats en duo sont plus longs alors que l'équipe est deux fois plus grande** : médiane de 466 tics, contre 409 en solo.
- **37,5 % de ces combats finissent en nul** par la limite de temps (contre 20,2 % en solo). Le Silence commence au tic 360 et la limite tombe au tic 560.

**Conclusion : le problème, c'est essentiellement le R22**, plus une érosion des plateaux en fin de partie. Un nul compte comme une défaite.

## 2. Causes probables, par ordre d'importance

1. **Au R22, le duo affronte une vague doublée qui contient des effets de zone.** `RunPlan.Wave` duplique tous les ennemis qui ne sont pas des boss pour chaque joueur : 9 escortes ★★★ et **Ysold ★★ en double**, soit deux Charmes. Le boss n'apparaît qu'une fois, avec 160 % de PV (`DuoBossPercent`). Mais ses capacités frappent des zones, et elles touchent les deux plateaux :
   - la *Dalle du silence* frappe `EnemyFrontRow` : elle étourdit les deux rangs avant ;
   - l'Ombre (330 PV × 1,6) lance *Dernier Silence* sur `EnemyAll` : elle draine le mana des 14 unités au lieu de 7.

   L'ultime du boss invoque 2 guerriers ★★, que le passage en duo ne modifie pas. Ce point est neutre.
2. **Les nuls par la limite de temps.** Plus d'unités des deux côtés, cela veut dire plus d'actions à résoudre et donc des combats plus longs. Le Silence (dégâts croissants à tous) arrive à 360, et la limite à 560 est trop courte pour un duo. C'est un levier direct.
3. **La réserve commune affaiblit les plateaux de fin de partie, et le bot l'exagère.** Une ★★★ demande 9 exemplaires. La réserve n'en a que 11 pour le coût 3, soit une marge de 2. `SimulateDuo` joue **deux bots identiques**, qui visent probablement **les mêmes unités** et s'affament mutuellement. Ça expliquerait l'érosion des R13 à R21. Une partie du « duo trop dur » serait alors un défaut du bot, et pas du jeu.
4. **Le Voile partagé** : une défaite coûte au duo entier. Effet probablement secondaire, puisque le duo n'est pas plus mauvais en début de partie.

## 3. Mesures que #078 doit faire avant de corriger

À ajouter dans `RunSimulation`, sur 200 graines en duo, R22 seul et run complète :

- **A. Le R22 isolé, avec plateaux figés.** Le même plateau rejoue le R22 en solo et en duo (le plateau duo est la copie des deux plateaux solo). On en tire les victoires, les nuls, la médiane de tics et le moment où Orsolf meurt puis où l'Ombre meurt.
- **B. Des interrupteurs, un à la fois, en duo** :
  1. escortes non doublées, avec un seul Ysold ;
  2. Dalle et Dernier Silence limités au plateau d'un seul joueur, le plus proche ou en alternance ;
  3. `silenceStart` 420 et `timeLimit` 680 en duo ;
  4. `DuoBossPercent` à 130.

  Pour chaque interrupteur : le taux de victoire au R22 et le taux de nuls.
- **C. Des bots différenciés** : en duo, le second bot évite les unités que vise le premier. On mesure la victoire de la run complète et le nombre de ★★★ atteintes, comparés au solo.
- **D. Le Voile** : la part des défaites de run dues au Voile en fin de partie, avant le R22.

## 4. Pistes de correction, à valider par les mesures

1. **Escortes du R22 en duo** : 1,5 fois la vague, et non 2 fois. Ysold n'apparaît qu'une fois. Les escortes sont réparties sur les deux plateaux.
2. **Les effets de zone du boss visent un seul plateau à la fois**, en alternant d'un joueur à l'autre. C'est plus lisible (« la Dalle tombe sur Woody, puis sur son allié ») et plus juste.
3. **En duo, au R22 : Silence à 420 et limite à 680**, ou bien des valeurs proportionnelles au nombre d'unités.
4. **Le bot duo se coordonne** : les deux joueurs ne chassent pas les mêmes unités. C'est un correctif de l'outil, pas du jeu.
5. En dernier recours seulement, `DuoBossPercent` passe de 160 à 140.

**Cible** (seuil du §9.1) : 40 à 70 % de victoires en duo avec le bot raisonnable, sans faire bouger le solo de plus de 2 points.
