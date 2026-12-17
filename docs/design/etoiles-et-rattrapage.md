# Étoiles et rattrapage après défaite

17 décembre 2026 · #155 · Codex · proposition à Woody

**E0R3 est le réglage par défaut des nouvelles parties.** Le taux de victoire M0 passe de 48,19 % à 52,66 % (+4,47 points). Sur 14 000 parties, les défaites par épuisement après une nouvelle tentative passent de 1 139 à 391. La plupart des blocages sont résolus dès le deuxième combat, en M0 (58,42 %) comme en M4 (51,45 %).

Dans **≡ → Options → Jeu → Variante d’équilibrage (test)**, choisir E et R, appliquer puis lancer une nouvelle partie. Pour comparer à graine fixe, conserver aussi le titulaire, son arbre, la Menace et les déblocages. Le récapitulatif final indique le couple joué. En ligne, l’hôte choisit pour les deux sièges.

## Pourquoi conserver E0

Le bot obtient déjà une recrue 3★ dans 79,40 % des parties M0 et dans toutes ses victoires. Le critère de 50 % des victoires distingue donc mal les variantes sur ce panel. E2 seul porte les victoires à 65,34 %, au-dessus du plafond de 54,19 %. E1 atteint 79,95 %. E3R3 permet de tester toute la proposition de Woody et donne une 3★ dans 94,54 % des parties, mais porte les victoires à 87,03 %. Aucune simplification des étoiles mesurée ne respecte la bande M0.

Le bot joue avec des profils complets. Ces résultats ne mesurent ni la difficulté d’un premier Domaine ni celle de viser une recrue précise. Pour un essai humain, comparer en priorité E0R3 et E3R3 et noter le round de première 3★, sa rareté et si c’était la recrue visée.

## Règles

- **E0** conserve le témoin #154. Trois unités identiques de même niveau fusionnent. Dès le round 8, les communes fusionnent par deux aux deux paliers, comme avant #155.
- **E1** demande deux 2★ pour une 3★ dès le premier round, toutes raretés. Le premier palier reste inchangé.
- **E2** conserve les fusions E0. À coût égal, le poids des copies restantes d’une recrue déjà possédée sur le plateau ou le banc du siège est multiplié par 1,5 en acte I et par 2 ensuite. Le multiplicateur s’applique une fois par identité. La rotation et la réserve réelle restent inchangées.
- **E3** combine E1 et E2.
- **R0** conserve les récompenses ordinaires.
- **R1** ajoute par siège 4 lueurs après le premier échec puis 6, avec une relance gratuite pour la préparation suivante à chaque fois.
- **R2** accorde la Détermination du Rempart aux unités déployées des deux sièges. Chaque échec donne +8 % ATQ et PV max, arrondis à l’entier le plus proche, jusqu’à +24 %. Le compteur disparaît au changement de round.
- **R3** combine R1 et R2 et détaille les positions dans le volet Rival. Le plateau montre déjà la formation adverse dans toutes les variantes. Le bot n’exploite pas le volet. Les statistiques adverses restent inchangées.

Après un échec à essais, le bilan utilise le journal du combat pour signaler la limite de temps, le poids du Silence, une chute précoce du premier rang ou les survivants adverses. Les anciennes sauvegardes sans champs E/R reprennent en E0R0. Le protocole 7 transmet les choix de l’hôte à la connexion et à la reconnexion.

## Comparatif

`RunSimulation.CompareVariants` dans `Tests/EditMode/Data/BalanceReport.cs` reproduit le calcul. Exécution hors Unity, répartie par profil, sur les graines 1 à 1 000 de #151 et #154. Chaque ligne couvre 14 000 parties solo, Rival 1, bot raisonnable, sept titulaires avec arbre complet, chacun en témoin puis en expédition. Total de 280 000 parties. Le témoin M0 reproduit les 6 747 victoires de #154.

| Variante | Victoires % | 3★ % | 3★ si victoire % | Essais moyens | Sorties % | En ≤ 2 % | Épuisements | Tics médians |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| E0R0 M0 | 48,19 | 79,40 | 100,00 | 1,15 | 48,35 | 33,57 | 1139 | 5337 |
| E0R0 M4 | 9,29 | 25,44 | 100,00 | 1,54 | 48,63 | 29,50 | 1499 | 3076 |
| E0R1 M0 | 48,94 | 80,26 | 100,00 | 1,14 | 51,03 | 40,41 | 1039 | 5360 |
| E0R1 M4 | 11,06 | 29,47 | 100,00 | 1,45 | 54,92 | 41,72 | 982 | 3205 |
| E0R2 M0 | 51,81 | 79,39 | 100,00 | 1,11 | 66,19 | 55,03 | 430 | 5331 |
| E0R2 M4 | 9,70 | 24,96 | 100,00 | 1,46 | 56,47 | 41,40 | 856 | 3132 |
| E0R3 M0 | 52,66 | 80,41 | 100,00 | 1,11 | 67,35 | 58,42 | 391 | 5368 |
| E0R3 M4 | 11,48 | 29,03 | 100,00 | 1,40 | 60,44 | 51,45 | 509 | 3247 |
| E1R0 M0 | 79,95 | 92,67 | 100,00 | 1,09 | 49,57 | 40,01 | 920 | 5165 |
| E1R0 M4 | 29,19 | 44,07 | 100,00 | 1,37 | 50,14 | 31,62 | 1441 | 3156 |
| E2R0 M0 | 65,34 | 85,52 | 100,00 | 1,11 | 46,70 | 35,96 | 1012 | 5308 |
| E2R0 M4 | 15,74 | 32,46 | 100,00 | 1,44 | 49,52 | 32,19 | 1449 | 3261 |
| E3R0 M0 | 81,49 | 94,23 | 100,00 | 1,09 | 41,38 | 35,99 | 1028 | 5060 |
| E3R0 M4 | 33,81 | 48,64 | 100,00 | 1,33 | 49,96 | 33,58 | 1493 | 3444 |
| E3R1 M0 | 81,73 | 94,55 | 100,00 | 1,09 | 41,94 | 39,71 | 1032 | 5068,5 |
| E3R1 M4 | 37,66 | 52,89 | 100,00 | 1,29 | 55,69 | 46,19 | 1091 | 3741 |
| E3R2 M0 | 86,79 | 94,24 | 100,00 | 1,06 | 73,28 | 62,62 | 278 | 5053 |
| E3R2 M4 | 36,84 | 48,84 | 100,00 | 1,28 | 60,61 | 46,58 | 727 | 3484 |
| E3R3 M0 | 87,03 | 94,54 | 100,00 | 1,06 | 73,50 | 64,64 | 282 | 5067 |
| E3R3 M4 | 41,14 | 53,09 | 100,00 | 1,25 | 64,97 | 56,64 | 418 | 3759,5 |

- **3★** compte les parties où au moins une recrue 3★ est présente au départ d’un combat, banc compris. Une unité fusionnée puis vendue avant le combat peut échapper au relevé.
- **Essais moyens** divise les combats joués aux rounds 7, 14 et 22 par le nombre de ces rencontres atteintes, premier essai inclus.
- **Sorties** rapporte les victoires après échec aux rencontres perdues au premier essai, y compris si le Voile tombe immédiatement à zéro. **En ≤ 2** garde le même dénominateur et compte uniquement une victoire à la première revanche. En M0, E0R3 résout 2 684 blocages sur 3 985, dont 2 328 dès la revanche.
- **Épuisements** compte les parties perdues sur le combat bloqué après au moins une revanche. Les défaites immédiates sans revanche sont exclues de ce nombre. En M0 E0R3, 910 défaites immédiates s’ajoutent aux 391 épuisements.
- **Tics médians** mesure la somme des durées de combat d’une partie, reprises incluses, hors temps de préparation, menus et animations.

## Contrôle visuel dans Unity

Les scénarios PrototypeShots `155-determination` et `155-apercu-ennemi` placent le plateau au round 14 après deux échecs. Vérifier la flamme ×2, l’infobulle +16 %, la lecture des colonnes et le volet Rival sur PC et mobile. Aucune capture PNG produite hors Unity.
