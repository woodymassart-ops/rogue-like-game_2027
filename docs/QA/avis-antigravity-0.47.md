# Second avis de game design — Antigravity (0.47.0, 15/12)

Avis indépendant demandé par Woody, généré par Antigravity en mode lecture seule. Liens locaux retirés.

## 1) Les 3 plus grandes forces

1. **Un positionnement coop├®ratif rare et fort.** Un auto-battler PvE ├á 2 joueurs sur plateau commun, avec synergies globales, r├®serve partag├®e, relais de banc et Assistance d'Ultime priorisant l'alli├® ([combos-elementaires.md], [vision-0.36.md]). Le moment ┬½ je d├®clenche ton combo ou ta fusion depuis ma moiti├® ┬╗ est un vrai crochet, quasi absent du march├®.
2. **Une discipline technique et de transparence exemplaire.** Simulation d├®terministe en entiers, ennemis visibles avant combat, frise d'initiative en tics et terrains annonc├®s ([GDD.md], [BALANCE.md]). Cela fiabilise la coop lockstep (#106, #122), la reprise de run sur mobile et les simulations reproductibles sur 1 000 graines.
3. **Une cha├«ne tactique qui donne enfin du sens au placement.** ├ël├®ment ÔåÆ 10 combinaisons ÔåÆ cases de terrain (#117) ÔåÆ bestiaire ├á r├┤les (#116) ÔåÆ carte ├á embranchements (#114). Le jeu d├®passe le ┬½ tanks devant, tireurs derri├¿re ┬╗.

---

## 2) Les 5 plus gros risques et faiblesses

1. **Surcharge cognitive et lisibilit├® d├®grad├®e pour un nouveau joueur.** Le jeu empile d├®j├á 34 recrues (rotation de 18), 10 familles qui se recoupent, 10 ├®l├®ments, 10 combinaisons, 11 statuts/effets durables (#115, #121), 7 terrains (#117), 13 lots Contres, Pactes, ├ëveils, Reliques et r├¿gles d'exception invisibles (effet de case attach├® ├á l'occupant *initial* m├¬me apr├¿s Roque/D├®tour ; D├®fensif rat├® d├®finitivement faute de mana ; ├ëclipse d'Aurun limit├®e ├á 1/combat mais pas entre recrues ÔÇö [BALANCE.md], [combos-elementaires.md]). En combat, l'audio sabote la lecture : 7 effets durables jouent un saxophone ├á chaque cumul/coup sur Braises, les ticks DoT sont muets et la fin de combat empile 4 ├á 5 sons ([audit-son-0.47.md]).
2. **Jeu r├®gl├® ┬½ ├á l'aveugle ┬╗ sur des bots, surtout en coop.** Aucun humain n'a rejou├® au c┼ôur depuis la 0.23 ([vision-0.36.md]) et `0/5` bin├┤mes ont ├®t├® observ├®s ([TASKS.md] #084). Le duo n'a plus ├®t├® simul├® depuis #115ÔÇô#122 (qui vient pourtant de brider le duo ├á 6 unit├®s/joueur et l'entretien ├á 3), alors qu'en #086 un duo coordonn├® ├®crasait le duo libre (75,3 % vs 58,2 %).
3. **Arbre de talents en contradiction directe avec le design + 1 seul h├®ros.** [heros-et-progression.md] promet ┬½ ouvrir des choix, pas rendre plus fort ┬╗, mais #120 a livr├® 12 n┼ôuds purement statistiques cumulables (+2 ATQ, +13 PV, +1 armure, 12 bouclier, +3 Lueurs, +10 mana, 1 relance) et retir├® les variantes d'Ultime v2. Sans 2e h├®ros (Manoir et Taverne affichent ┬½ Bient├┤t ┬╗, [domaine-steinhart.md]), la m├®ta-progression devient un grind vertical pour survivre ├á Menace 4ÔÇô5 (5 % et 3,4 % sans arbre dans [BALANCE.md] #121).
4. **Profondeur strat├®gique in├®gale et fin de run artificielle (40 min).** Limit├® ├á 3 co├╗ts, le jeu atteint des ÔÿàÔÿàÔÿà d├¿s le R6 ([BALANCE.md] ┬º4.2), plafonne 6 familles sur 10 ├á 2 membres (┬º3), affiche de forts ├®carts entre familles (Gardiens 26,8 % vs Gobelins 60,2 % en #119) et deux murs nets (74 d├®faites R6, 100 au R14 en #121). Aux R15ÔÇô21, la tension tient ├á un gonflage artificiel des stats ennemies (140 % ├á 164 %, #116) plut├┤t qu'├á de nouveaux choix.
5. **Carte et rythme sous-exploit├®s.** Retirer Repos (+0,5 pt), Marchand (0 pt) ou Tr├®sor (0 pt) ne change presque rien au taux de victoire en #086, et les ├®lites R6/R13/R20 restent impos├®es quel que soit le chemin ([TASKS.md] #114). Sur 22 rounds + reprises de boss, la deuxi├¿me moiti├® risque la r├®p├®tition, aggrav├®e par un [GDD.md] obsol├¿te.

---

## 3) 8 propositions class├®es par rapport impact / effort

1. **Geler toute nouvelle m├®canique et ex├®cuter P1 de l'audit audio avant le playtest** *(Impact : tr├¿s fort / Effort : faible-moyen).* Appliquer P1-1 ├á P1-10 d'[audit-son-0.47.md] (fin du saxophone sur les DoT, clic doubl├® supprim├®, s├®quence de fin propre, table `Spec`) et geler les 7 statuts restants de [effets-durables-et-bestiaire.md].
2. **Cr├®er un d├®voilement progressif pour les premi├¿res parties** *(Impact : tr├¿s fort / Effort : faible).* ├Ç la 1re run / Menace 0 : limiter la rotation ├á 4 familles lisibles, n'activer que 2 terrains simples ├á l'Acte 1 (Autel, Source), et afficher clairement sur les cases ┬½ Suit l'unit├® de d├®part ┬╗.
3. **Convertir l'arbre d'Aurun (#120) en choix mutuellement exclusifs** *(Impact : tr├¿s fort / Effort : faible-moyen).* Remplacer les 12 bonus cumulables par 3 paliers de choix exclusif (1 actif par rang) : changement d'├®l├®ment (C├®leste / Flamme / N├®ant), variante d'Ultime, passif orient├® (mana vs bouclier vs Br├╗lure).
4. **Lisser les murs R6 / R14 et ouvrir un 2e palier (4 membres) aux 6 familles plafonn├®es ├á 2** *(Impact : fort / Effort : moyen).* All├®ger Dame Or├®lie (R14 : Index maudit 18ÔåÆ14 ou ÔêÆ15 % PV) et Ysold/├®lite R6 ; ajouter un palier 4 aux familles Atelier, Chope, Reflets, Ordre, Gardiens et Esprits pour remplacer en partie le multiplicateur R15ÔÇô21 (+140ÔÇô164 %).
5. **Re-simuler le duo 0.47 et ajouter un ping tactique en 1 clic** *(Impact : fort / Effort : moyen).* Lancer un `BalanceReport` duo (libre + coordonn├®) avec les r├¿gles #122, afficher l'entretien ÔÿàÔÿàÔÿà dans le d├®tail du revenu, et ajouter un ping rapide sur boutique/case (┬½ je cherche ce combo / cette copie ┬╗) + aper├ºu de l'Assistance probable d├¿s la pr├®paration.
6. **Rendre la carte ├á embranchements r├®ellement engageante** *(Impact : moyen-fort / Effort : faible-moyen).* Supprimer les ├®lites obligatoires communes R6/R13/R20 ([TASKS.md] #114) pour que le trajet compte ; enrichir Repos (soin Voile OU renforcement d'objet) et Marchand (recrue cibl├®e ou relique).
7. **Livrer un 2e h├®ros jouable d'un autre ├®l├®ment au Manoir** *(Impact : fort / Effort : moyen-├®lev├®).* Ajouter un h├®ros Terre ou Flamme (Peikko ou Raider Brok) : en duo, deux ├®l├®ments diff├®rents activent imm├®diatement l'Assistance entre joueurs d├¿s le tour 1 et suppriment l'impasse ┬½ Bient├┤t ┬╗ du Domaine.
8. **Tester un format plus nerveux (16ÔÇô18 rounds) et resynchroniser la doc** *(Impact : moyen-fort / Effort : moyen-├®lev├®).* Si les runs d├®passent 40 min ou s'essoufflent apr├¿s R14, passer ├á 3 actes de 5 rounds + boss final (et limiter les reprises de boss ├á 1 essai bonus) ; mettre ├á jour [GDD.md].

---

## 4) Quoi mesurer en playtest (solo et duo)

- **Rythme et temps mort :** dur├®e totale d'une run, temps moyen par pr├®paration vs combat, et temps d'attente moyen apr├¿s le clic ┬½ Pr├¬t ┬╗ du premier joueur en duo.
- **Lisibilit├® sans explication orale :** au round 5, le joueur sait-il expliquer seul (a) pourquoi une Assistance s'est d├®clench├®e, (b) l'effet d'une case de terrain, (c) pourquoi son D├®fensif n'a pas proc, et (d) la cause de sa d├®faite (pertinence du ┬½ fait d├®cisif ┬╗ #118) ?
- **Qualit├® de la coop :** nombre par run d'Assistances *inter-joueurs*, de relais/dons, de votes de carte en d├®saccord et de moments o├╣ les joueurs n├®gocient un plan commun.
- **Courbe r├®elle vs bots :** taux de victoire ├á Menace 0ÔÇô3 **avec** et **sans** arbre #120, taux d'abandon aux R6/R14, nombre de reprises de boss, et usage r├®el du Marchand, des Int├®r├¬ts et du Verrouillage.
- **Fatigue en session longue :** lisibilit├® en ├ù2/├ù4 et tol├®rance sonore apr├¿s 30 minutes.
