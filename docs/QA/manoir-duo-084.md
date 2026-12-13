# #084 — Le manoir à deux, 14 décembre 2026

**Extension en attente.** Le duo dépasse la cible de victoire. Les cinq observations humaines restent à recueillir.

## Reproduction

Lancer le test EditMode explicite `RunSimulation.ValidateManor`. Mesures hors Unity avec Roslyn, .NET 11 et substituts Unity, catalogue en mémoire. Chaque ligne rejoue les graines 1 201 à 2 200 incluses, inédites pour #078, face au Rusé, sans Campement. Chaque graine compte une fois, reprises de boss comprises. La carte et l’Intérêt sont actifs dans toutes les séries.

Le bot raisonnable conserve ses achats et son placement automatique. Il vote pour la formation estimée la plus faible. J2 préfère le mystère et utilise son veto en cas de désaccord s’il lui en reste un. Avant les achats, chaque joueur donne la première copie libre à une étoile qui déclenche une fusion chez l’autre. Les deux joueurs gardent le choix de leurs recrues. Le témoin coordonné exclut chez J2 les références présentes chez J1 à l’achat.

Le bot tente le premier choix des fiches 2, 3, 4, 9, 10, 17, 18 et 26, le troisième de la clé et le deuxième de l’urne. Il part dans les autres cas ou si une condition manque. Les effets de synergie et de portée sont ceux du simulateur. Le bot ne cherche pas à optimiser la jonction et ne mesure pas la compréhension des aperçus.

## Résultats sur 1 000 parties par profil

| Profil | Atteignent R22 | Victoires | Taux |
|---|---:|---:|---:|
| Solo | 869 | 729 | 72,9 % |
| Duo libre | 822 | 758 | 75,8 % |
| Duo libre sans relais | 636 | 565 | 56,5 % |
| Duo avec relais et achats coordonnés | 993 | 989 | 98,9 % |

Activer le relais apporte 193 victoires nettes et 186 arrivées supplémentaires au R22. L’écart apparaît donc déjà avant le boss. Le témoin sans relais tombe dans la cible duo mais reste à 16,4 points du solo. Les achats coordonnés ajoutent encore 23,1 points au duo libre malgré seulement 540 dons. Avant de modifier Orsolf, comparer la vitesse de fusion par acte et les ressources offertes par les salles dans les deux modes. Ces séries ne permettent pas d’isoler l’effet de l’Intérêt. Aucun réglage modifié.

Le duo libre perd 178 parties avant R22 et 64 au dernier combat. L’écart de +2,9 points avec le solo respecte la limite stricte de 10 points. Le taux dépasse de 15,8 points la cible haute de 60 % et de 5,8 points le plafond Rival de 70 %. Le solo dépasse également ce plafond.

Le duo réalise 2 250 relais avec fusion, 22 674 votes individuels et 2 103 vetos de porte. Sur 5 286 rencontres, 2 447 se terminent par un choix actif, dont 328 clés, 329 livres et 545 urnes. Les 30 893 fusions comptées concernent les achats et relais, hors récompenses d’événement. Les 15 357 relevés d’Intérêt à 5 sont des fins de combat après résolution éventuelle du mystère, tentatives comprises.

## Tests

288 réussites et 3 échecs hors Unity, JSON simulé. Le nouveau test court reproduit sur les graines 1 201–1 205 les mêmes compteurs, dont 10 dons et 12 vetos. Le test explicite ValidateManor échoue au seuil de 600 victoires. Les tests historiques Simulate et ValidateDuo échouent sur le solo Rusé à 143/200, au-dessus de leurs plafonds respectifs de 70 % et 60,5 %.

## Observation sans consigne tactique

Faire jouer cinq binômes distincts en duo local, chacun sur une partie neuve. Conserver la version et le billet. Laisser les partenaires discuter librement sans leur montrer de mécanique. Noter le round, le geste observable de l’un et le changement de préparation de l’autre. Après la partie, demander séparément « Comment avez-vous décidé de votre préparation ? Qu’est-ce qui a changé en cours de partie ? »

| Binôme | Billet et round | Action observée → changement | Citation anonymisée | Critère |
|---|---|---|---|---|
| A | — | — | — | En attente |
| B | — | — | — | En attente |
| C | — | — | — | En attente |
| D | — | — | — | En attente |
| E | — | — | — | En attente |

Compter une réussite par binôme si au moins un partenaire relie spontanément une action précise de l’autre à sa propre décision et que l’observation la confirme. Une simple mention de la victoire ne suffit pas. **0/5 observés, score inconnu.** Sous 4 réussites sur 5, retravailler les aperçus avant d’ajouter des pouvoirs.
