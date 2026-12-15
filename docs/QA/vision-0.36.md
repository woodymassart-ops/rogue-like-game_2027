# La vision a-t-elle du sens ? — analyse 0.36 (15/12/2026)

Demandée par Woody. Deux agents (game design, équilibrage) ont relu le GDD, les documents de design (dont [héros et progression](../design/heros-et-progression.md)), le code de la boucle de partie et la simulation sur 1 000 parties, en lecture seule.

## Verdict commun : oui, la vision tient

**Le crochet est clair et original** : un auto-battler **coopératif contre l'IA**, en partie longue. Les deux joueurs partagent un plateau et une vie (le Voile), et **« je peux terminer ta combinaison depuis ma moitié du plateau »**. L'Assistance met ce moment en scène. Aucun auto-battler connu n'occupe cette place.

Ce qui se renforce bien :
- élément → combinaisons → héros qui oriente la composition : la chaîne la plus solide du projet ;
- cases de terrain : donnent enfin un sens au placement, faciles à faire avec le moteur actuel ;
- score de fin de partie : toute partie rapporte, et c'est le bilan de défaite attendu ;
- carte à deux portes : un choix entre les combats.

**Mais** la surface des systèmes a dépassé ce qu'une petite équipe peut équilibrer et ce qu'un joueur peut lire avant chaque combat. Et on construit la méta sur un cœur qu'aucun humain n'a rejoué depuis la 0.23.

## Ce qui se contredit (consensus)

| # | Problème | Proposition |
|---|---|---|
| 1 | **Deux arbres de talents.** La Tente du maître existe déjà dans le code (`Camp.cs`, 3 points, branches de 2 nœuds), et le nouveau document en ajoute un de 9 nœuds avec une nouvelle monnaie (l'expérience) en plus des Archives. | **Une seule progression** : le score devient des Archives ; l'arbre par héros vit dans la Tente ; on débloque des choix, pas de la puissance. |
| 2 | **Le document se contredit** : « ouvrir des choix, pas rendre plus fort », puis « +1 lance », « Ultime 20 % plus vite »… | Nœuds de puissance brute plafonnés (+3 points de victoire chacun, +8 pour un arbre complet), Menace 0 réglée sur un héros sans talents. |
| 3 | **Trois ou quatre systèmes de difficulté** : Échos, modes de défi et Pactes, pression du Rival, et maintenant la Menace. | **La Menace devient le seul réglage** et absorbe les Échos et les modes de défi. |
| 4 | **Deux couches de modificateurs avant chaque combat** : les 13 Contres de salle (déjà codés) et les cases de terrain. | **Les Contres deviennent des cases visibles** (2 ou 3 par combat, des deux côtés). |
| 5 | **Trois façons de classer une recrue** (race, élément, famille), dont la race, muette. | **Deux axes** : élément pour les combinaisons, famille pour les paliers (avec un deuxième palier à 4). La race reste pour le récit. |
| 6 | **Des éléments mal répartis** : Terre a 8 recrues, Céleste 6 plus Aurun, mais Poison et Gravité 1 chacun, Flamme et Abyssal 2. Brasier (10 déclenchements), Fonte (84) et Vapeurs (152) sont mortes ; un héros Poison naîtrait faible. | **Au moins 3 recrues par élément** avant de créer les héros 2 et 3 (convertir 2 ou 3 recrues Terre). |
| 7 | **Éclipse écrase tout** : 27 505 déclenchements contre 3 159 pour Racines, Néant à 70 %. C'est le héros qui garantit le +50 % sans que le joueur ait rien décidé. | En gardant Aurun partenaire et dans le Halo : **+25 % quand le partenaire est le héros**, une recrue compatible est toujours prioritaire, vol de mana 15 → 10. Le nœud « +25 % d'Assistance » devient un rattrapage lisible. |
| 8 | **Les documents ne suivent plus le code** : les intérêts existent déjà (au plus +3), alors que le document les propose ; le GDD v1 parle encore de 5 coûts et de synergies 2/4/6. | GDD à remettre à jour après les décisions ci-dessous. |
| 9 | **Barème du score cassable** : la limite de 100 points de combinaisons est toujours atteinte grâce à Aurun ; les ★★★ de coût 1 sont gratuites. | 20 points par combinaison **différente** (au plus 100), ★★★ à 10, 20 ou 40 points selon le coût. |

## Ce que disent les chiffres (à lire avec prudence)

- 38 % de victoires pour le bot, round moyen 15,4 ; la courbe de mort n'est pas encore mesurée (le rapport doit ajouter l'histogramme du round de défaite).
- Les recrues à 3 lueurs semblent fortes surtout parce qu'on les a quand on survit longtemps : ce sont des corrélations. Il faudra une mesure causale (même graine, recrue forcée).
- Moins de 20 parties pour Harpie, Tronc vivant, Tavernier et Rayât : rien à conclure.
- En duo, le bot gagne bien moins qu'en solo (15 % contre 58 %) : la coop est à régler après le test humain.

## À garder, fusionner, couper, geler

- **Garder** : plateau commun et Assistance, combinaisons d'éléments, carte à deux portes, héros définis par leur élément, terrain, score.
- **Fusionner** : arbre de talents → Tente du maître ; Menace + Échos + modes de défi ; terrain + Contres.
- **Couper** : race comme règle de jeu, bonus bruts des talents.
- **Geler jusqu'au playtest** : tenues, coûts 4 et 5, héros 2 et 3, nouveaux événements.

## Ordre proposé

1. **Demain : test en duo à deux PC** (préalable à tout le reste).
2. Éclipse (+25 % avec le héros, recrue prioritaire, mana 10) et rapport de simulation complété (round de défaite, taux par combinaison). Petit.
3. Les Contres deviennent des cases de terrain visibles. Moyen.
4. Répartition des éléments (3 recrues minimum par élément). Moyen.
5. Score de fin de partie converti en Archives, bilan de défaite. Moyen.
6. Ensuite seulement : arbre du héros dans la Tente, Menace, héros 2 et 3.

## Décisions pour Woody

1. Une seule progression (score → Archives, arbre dans la Tente) ?
2. Les Contres deviennent les cases de terrain, et la Menace le seul réglage de difficulté ?
3. Éclipse : +25 % quand le héros assiste (il reste partenaire et dans le Halo) ?
4. La race devient purement narrative ?

## Décision de Woody (15/12, soir)

« Je fais confiance à nos agents IA pour améliorer le jeu… je leur laisse carte blanche. » Les fusions ci-dessus sont adoptées ; on en reparle si le ressenti en jeu ne va pas. Éclipse : vol de mana baissé à 8 (demande de Woody). Aurun reste partenaire de combinaison et compte pour le Halo.

## Plan adopté (un lot à la fois, un build par lot)

| Lot | Contenu | État |
|---|---|---|
| #113 | Domaine Steinhart en vue de dessus 3/4 (remplace le Campement) + Éclipse à 8 | Fait (0.37.0) |
| #114 | Carte à embranchements : graphe de salles par acte, départ et mini-boss communs, chemin choisi qui engage (demande de Woody, [design](../design/carte-embranchements.md)) | Fait (0.38.0) |
| #115 | Effets sur la durée : Poison, Brûlure, Corruption, Régénération, Saignement, Accélération, Ralentissement ; Brasier, Vapeurs et Corruption complets ([design](../design/effets-durables-et-bestiaire.md)) | Fait (0.39.0) |
| #116 | Bestiaire élargi : 13 nouveaux adversaires (6 à 8 par acte) et mini-boss à deux phases | Fait (0.40.0) |
| #117 | Les Contres de salle deviennent des cases de terrain visibles, des deux côtés, 2 ou 3 par combat | Fait (0.41.0) |
| #118 | Score de fin de partie converti en Archives (seule monnaie) + bilan de défaite avec le fait décisif | Fait (0.42.0) |
| #119 | Répartition des éléments : au moins 3 recrues par élément (conversion de recrues Terre) + simulation complétée (round de défaite, taux par combinaison) | Fait (0.43.0) |
| #120 | Une seule progression : arbre du héros dans la Salle d'armes ; Menace comme seul réglage de difficulté (absorbe Échos et modes de défi) ; race purement narrative | Fait (0.44.0) |
| — | Test en duo à deux PC avec Woody | 16/12 |
