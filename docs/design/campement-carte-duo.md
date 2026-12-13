# #076 — Du feu de camp aux deux portes

Codex · game design et production · 13 décembre 2026 · propositions à arbitrer par Woody. Les chiffres ci-dessous sont des hypothèses de test, sauf les résultats de départ du bot.

## 1. Le Campement

De retour du manoir, Aurun Steinhart pose sur l'établi l'objet qu'il a animé. Au fond de la cour, une fenêtre se rallume à chaque restauration. **Le Campement est la cour habitable du Domaine** ([idée 4](pistes-fun.md)). Un seul lieu, une seule monnaie, deux gestes distincts. On restaure une fois pour ouvrir des choix. On prépare gratuitement chaque départ en moins d'une minute.

| Étape dans la cour | Décision du joueur |
|---|---|
| Feu central | Consulter le bilan, choisir son héros et retrouver sa dernière préparation. Aurun est disponible immédiatement. |
| Tente du maître | Explorer un arbre propre à chaque héros, avec 3 branches de 2 nœuds. Le premier ouvre le second. Un seul talent actif, même au dernier nœud. |
| Atelier | Emporter un objet commun parmi 3, équipé sur le héros, contre 2 lueurs du premier revenu. Il occupe un emplacement normal et ne se revend pas. |
| Chapelle | Garder l'ultime d'origine ou choisir une des 2 variantes débloquées. L'aperçu montre ce que l'on perd. |
| Loge des voyageurs | Restaurer une chambre puis accueillir un deuxième héros, par exemple Peikko, après avoir atteint la Bibliothèque. Chaque recrue arrive avec son kit de base complet. |

**Un départ avec Aurun.** Les branches modifient le placement, la durée ou le choix de l'objet animé par Lien d'essence. Dans la première, le nœud 1 autorise une arrivée devant Aurun et le nœud 2 derrière lui, si la case est libre. Les deux coûtent 10 % des PV de l'invocation. À la chapelle, la variante de garde échange 20 % de dégâts contre 20 % de PV, la variante offensive fait l'inverse. Même coût en mana, une seule invocation. Les futurs héros reprennent ces emplacements avec des effets propres.

**Revenus par profil.** À la clôture, même en défaite, verser 2 Archives par tranche de 3 combats terminés, plus 2 par boss vaincu aux rounds 7, 14 et 22. Une défaite au round 9 rapporte 8 Archives, une victoire complète 20. Aucun gain au redémarrage ou à l'abandon. Un identifiant de partie empêche de payer deux fois une reprise. En duo chacun touche la somme entière. Compter 4 Archives par nœud, 8 par restauration ouvrant le premier choix du bâtiment, 6 par variante supplémentaire et 16 pour recruter après restauration. Les Archives du [GDD §3.3](../GDD.md) servent aussi au catalogue. Montrer les deux usages avant achat.

**Plafond dès la première partie.** Les vœux du Domaine consomment les mêmes 3 points fixes par joueur que les talents (1), l'objet (2) et la variante (1). Ainsi Aurun peut prendre le placement et l'objet, ou l'objet et la garde. Le kit de base coûte zéro. Aucun cumul permanent de statistiques. Les Échos règlent séparément la difficulté. Comparer chaque combinaison au kit gratuit sur 1 000 graines appariées, à héros et bot identiques. Au-delà de +5 points de victoire, revoir le coût ou la contrepartie et vérifier aussi les duos de profils inégaux.

**Options pour Woody**

1. **Recommandée — Cour commune et capacité fixe.** Ouvrir d'abord l'atelier et une branche d'Aurun. Vérifier que les joueurs changent de préparation selon leur partenaire.
2. **Cour narrative.** Réserver les Archives aux restaurations et ouvrir talents et variantes par exploits. Plus de surprises, moins de liberté dans l'ordre des déblocages.

## 2. Une carte reproductible du manoir

**Une colonne vaut un combat.** Conserver les 22 rounds de [run-long](run-long.md), les revenus et les deux haltes de +6 Voile. Dans chaque acte, les deux portes d'une colonne rejoignent toutes deux les deux portes suivantes. Le joueur voit donc toujours les mêmes possibilités futures, quel que soit son premier choix.

| Colonnes locales | Salon | Bibliothèque | Crypte | Contenu |
|---|---|---|---|---|
| 1 | 1 | 8 | 15 | Combat d'entrée fixe |
| 2 à 5 | 2–5 | 9–12 | 16–19 | 4 choix entre 2 portes |
| 6 | 6 | 13 | 20 | Élite écrite obligatoire |
| 7 | 7 | 14 | 21 | Mini-boss, mini-boss, puis combat de veille en Crypte |
| 8 | — | — | 22 | Boss final |

### Construction au début de l'acte

1. Poser les colonnes fixes. Dans les 8 emplacements libres, placer **2 mystères, 1 repos, 1 marchand, 1 trésor et 3 combats ordinaires**. Une seule élite par acte, donc aucune paire consécutive. Les quotas portent sur l'offre. Chaque service est accessible depuis tout parcours.
2. Tirer uniformément les colonnes des mystères parmi (2,4), (2,5), (3,5). Placer le repos en 4 ou 5, le marchand en 2 ou 3 et le trésor dans une autre colonne que ces deux services. Énumérer les dispositions compatibles, exclure les paires identiques, puis tirer une disposition et inverser indépendamment gauche et droite. Exemple valide en colonnes 2 à 5 : marchand/combat, mystère/combat, repos/combat, trésor/mystère.
3. Associer deux plans distincts du Rival à chaque paire. Afficher plan, surcoût et gain avant le vote. Garder une porte connue sans surcoût par colonne. Sur une paire sans mystère, autoriser au plus une porte audacieuse par acte, avec un cran supplémentaire pour ce combat et +2 lueurs par joueur en cas de victoire. Si le plafond empêche la hausse, retirer aussi la prime.
4. Résoudre la salle avant revenu et placement. Le repos restaure 2 Voile sur 30, le marchand propose un objet commun pour 2 lueurs, le trésor offre un commun et le combat ordinaire une relance gratuite. À Voile plein, afficher une relance à la place du soin. Viser les 6 points de valeur moyenne de [evenements.md §1](evenements.md) et contrôler les taux de choix. Aucun service ne saute le combat.

### Mystères et pression du duc

Le « ? » masque le gain, jamais le plan. **Partir** consomme la rencontre et conserve la porte. Trier les 24 fiches et les 3 fiches duo par identifiant, filtrer par acte et mode puis tirer sans remise, proportionnellement aux poids entiers. Rare 5, courant 8, fréquent 10, duo 14. Les dés du majordome passent de 8 à 4 hors du Salon. À l'entrée prendre la première fiche encore inédite dont les conditions sont remplies. Sans fiche valide, offrir la relance ordinaire.

Réserver d'abord les suites annoncées « ?! ». Si Bertrande et Pinchon attendent ensemble, remplacer un combat ordinaire d'une colonne sans mystère par un troisième « ? », en conservant l'autre porte sûre. Seule exception à l'espacement. Si aucun événement duo n'a été vu, réserver l'urne au premier mystère ordinaire ouvert en Crypte. Elle reste évitable en ignorant les portes concernées.

Exemple de [pression du Rival §12](rival.md) : jauge commune de **0 à 5**, initialement vide. +1 pour une porte audacieuse, un malus accepté ou une victoire avec au moins 80 % des unités initiales debout. Limiter la hausse totale à 1 par round, puis retirer 1 en cas de défaite. Afficher chaque cause. Chaque niveau ajoute 2 % au prochain budget libre, arrondi au supérieur sur le total. À 3, le duc observe la synergie dominante, à 5 le porteur le mieux équipé. Plafonner au cran Duc avant l'acte III, y compris avec l'audace. L'équipe déjà annoncée reste fixe, sauf effet immédiat explicitement décrit. Aucun changement aux rencontres écrites.

### Partager la graine

Le billet de partie contient graine, version des règles et du catalogue, mode, difficulté et préparations initiales. Le générateur déterministe du projet sépare carte par acte, plans par porte, ordre des fiches, dés par événement et choix, votes, étals par joueur et combats. Une relance ne décale jamais la carte. Pour un risque à 40 %, les valeurs 0 à 39 sur 100 réussissent. Sauvegarder choix, drapeaux et fiches vues. Même billet et mêmes commandes doivent redonner les mêmes résultats après reprise. Une autre décision peut changer les suites.

Pour la course quotidienne, dériver la graine de la date UTC et de la version, prêter le même départ à tous, séparer solo et duo. Classer au round franchi, puis au Voile restant. Vérifier sur 10 000 graines les quotas, l'accès aux services, le chemin sûr et les exceptions de chaînes.

**Options pour Woody**

1. **Recommandée — Quatre bifurcations par acte.** Douze décisions, six mystères possibles en temps normal, cible de 35 à 45 minutes en solo.
2. **Graphe élargi.** Passer à 14 salles par acte dont 3 mystères selon [pistes-fun §9](pistes-fun.md). Vérifier chaque trajet pour éviter les impasses et conserver une sortie sûre. À retenir si les joueurs veulent planifier des détours.

## 3. L'identité du duo

Dans [Slay the Spire 2](https://slaythespire.wiki.gg/wiki/Multiplayer), le vote rend visible la destination souhaitée et le repos permet de soigner un partenaire. [L'or et les récompenses individuels](https://thereplaylab.com/slay-the-spire-2/guides/co-op) laissent chacun construire son jeu. Dans [For the King](https://fortheking.wiki.gg/wiki/Combat), les déplacements à tour de rôle sur la même carte déterminent qui peut rejoindre une bataille. Les spécialités et les effets de soutien donnent une valeur concrète à la proximité.

**Notre promesse : je peux terminer ta combinaison depuis ma moitié du plateau.** Carte, Voile, réserve de recrutement, seuils de synergie et Intérêt sont communs. Chacun garde son héros, son or en lueurs, son étal, son banc, son rang et le contrôle de ses unités. Les deux moitiés se touchent au centre. Les deux joueurs confirment leur préparation avant le combat automatique ([GDD §7](../GDD.md)).

### Cinq mécaniques à prototyper, dans cet ordre

1. **Seuil partagé.** Deux unités Terre de chaque côté activent Terre (4) une seule fois. Avant une vente, montrer aux deux joueurs quel palier disparaîtrait.
2. **Relais de banc.** Signaler la copie recherchée. Une fois par préparation et par joueur, proposer gratuitement une unité du banc. Le partenaire accepte et peut déclencher sa fusion. Si le banc est plein et la fusion impossible, conserver l'unité chez le donneur.
3. **Entraide au centre.** Prévisualiser les soins et zones qui traversent la jonction. Un joueur expose son défenseur au centre pour que le soutien voisin de l'autre moitié puisse le couvrir à portée normale. Aucun bonus de statistiques ajouté.
4. **Vote de porte.** Accord immédiat ou un veto disponible par personne et par acte. En désaccord, un seul veto joué impose la porte. Avec deux ou zéro, la graine départage. Seul le gagnant ayant joué un jeton le dépense.
5. **Mystère à deux.** Même scène, choix privés pour les biens personnels. Pour le Voile, le Rival ou la clé unique, voter avec les jetons restants et appliquer le résultat une fois. Même pari, même dé. Toute cession personnelle exige l'accord du propriétaire, sinon on peut partir.

### Un duc, deux adversaires à observer

Conserver un plan annoncé et deux économies ennemies séparées. Chaque moitié observe uniquement les unités qui lui ont fait face au dernier combat. Après trois victoires contre le même plan, annoncer le changement avant le vote. Une seule hausse d'Intérêt pour l'équipe. Garder d'abord le boss unique à 160 % des PV solo et ses escortes doublées ([rival §8](rival.md)).

**Priorité à l'écart de 43 points.** Le bot raisonnable gagne 15,5 % en duo contre 58,5 % en solo. Rejouer les mêmes 200 graines dans les deux modes sans Campement ni Intérêt, relever les pertes de Voile par round, les fusions et les éliminations par boss. Si la casse précède les boss, comparer 100, 95, 90 et 85 % du budget par moitié, en reportant les fractions. Si elle se concentre sur les boss, tester séparément une escorte de moins par moitié au pic concerné. Garder le plus petit changement efficace.

Rejouer ensuite avec les cinq mécaniques puis avec l'Intérêt. Sur 1 000 autres graines, viser **50 à 60 % en duo**, à moins de 10 points du solo et dans la plage de 40 à 70 % du Rival. Vérifier que le bot sait donner et voter. Faire jouer 5 binômes sans consigne : si moins de 4 peuvent raconter une action du partenaire qui a changé leur préparation, retravailler les aperçus avant d'ajouter des pouvoirs.

**Options pour Woody**

1. **Recommandée — Deux spécialistes libres.** Chacun peut changer de rôle à chaque préparation. Les synergies, les dons et la jonction portent la coopération.
2. **Rôles annoncés par acte.** Chaque joueur indique une priorité, protection ou dégâts, visible sur l'étal du partenaire. Aucun verrou de classe. À essayer si les binômes se disputent régulièrement les mêmes recrues.

## 4. Ordre de production proposé pour Codex

Estimations en jours de travail pour des prototypes avec interface minimale, hors art final et intégration réseau. Chaque ligne donne un résultat vérifiable.

| Ordre | Tâche | Critère de sortie | Jours |
|---|---|---|---|
| 1 | Diagnostiquer et régler la difficulté duo | Comparatif par round sur 200 graines et validation indépendante | 2–3 |
| 2 | Rendre visibles les synergies et la portée centrale | Vente et déplacement prédisent exactement les effets sur l'allié | 1–2 |
| 3 | Prototyper le relais | Tester fusion, refus et banc plein sans perte ni duplication | 1–2 |
| 4 | Générer les colonnes et le billet de partie | 10 000 graines valides, reprise identique et départ quotidien commun | 2–3 |
| 5 | Relier votes, portes et Intérêt | Tester les quatre configurations de jetons et le plafond du duc | 2–3 |
| 6 | Brancher les événements | Jouer une chaîne, la double suite et les 3 scènes duo sans double débit | 3–5 |
| 7 | Valider le duo complet | Rapport sur 1 000 graines et observation de 5 binômes avant extension | 1–2 |
| 8 | Prototyper la cour et le profil d'Aurun | Payer une défaite une seule fois, changer de talent et vérifier le plafond | 3–5 |

**Options de livraison**

1. **Recommandée — Deux jalons.** Valider le manoir à deux après les tâches 1 à 7 (12 à 20 jours), puis ouvrir la cour (3 à 5 jours).
2. **Essai court.** S'arrêter après les tâches 1 à 3 (4 à 7 jours) pour observer si le relais et le placement suffisent déjà à faire discuter les binômes.
