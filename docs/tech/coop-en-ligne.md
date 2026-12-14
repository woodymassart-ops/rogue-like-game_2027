# Coop en ligne — plan technique (#025)

Claude · 14 décembre 2026 · à décider par Woody. Ce document sert le jalon « Alpha coop » de [PLANNING §3](../PLANNING.md).

## 1. Le principe : on échange des ordres, pas l'état du jeu

Le moteur est **déjà prêt** pour ce modèle (« lockstep par commandes ») :
- tout ce qu'un joueur fait est une `Command` sérialisable (`RunState.cs` : acheter, placer, voter, relais, Pacte, observer…) ;
- la partie est **déterministe** : même graine et mêmes commandes donnent exactement le même résultat, tests à l'appui ;
- le combat est calculé, pas joué en direct, donc aucune physique ni position à synchroniser ;
- il existe déjà des empreintes (`CombatFingerprint`, empreinte du catalogue) pour détecter un écart.

Chaque PC fait donc tourner **sa propre copie** de la partie. Les joueurs s'envoient seulement leurs commandes, quelques octets chacune. Quand les deux ont cliqué sur « Prêt », chaque machine lance le même combat et obtient le même résultat.

## 2. La solution recommandée : Unity Gaming Services, Relay et Lobby

| Brique | Rôle | Pourquoi |
|---|---|---|
| **Lobby** | Créer une partie, la rejoindre avec un **code à 6 caractères**, voir l'autre joueur, partager la graine. | On partage un code avec un ami : pas d'adresse IP, pas de port. |
| **Relay** | Fait passer les messages entre les deux PC. | Fonctionne derrière les box et les pare-feu, sans serveur à louer. |
| **Unity Transport (UTP)** | Envoie nos messages de commandes. | Léger. Netcode for GameObjects est inutile, car nous ne synchronisons aucun objet. |
| **Authentication (anonyme)** | Identifie les joueurs auprès des services. | Aucun compte demandé au joueur. |

**Coût :** l'offre gratuite d'Unity Gaming Services couvre très largement une démo à deux joueurs, car on n'échange que de petits messages. Il faudra vérifier les seuils en vigueur au moment de l'inscription.

**Plus tard, sur Steam :** on pourra ajouter les **invitations via la liste d'amis Steam** (Steam Networking), avec le même protocole de commandes. Relay et Lobby restent la base, indépendante de la plateforme.

## 3. Ce qui est à coder

1. `Scripts/Network/` : une couche `ICommandLink` avec deux implémentations, l'une en local (l'actuel « même écran ») et l'autre en ligne (UTP sur Relay). Le moteur ne change pas.
2. **Le protocole** : une graine et une version du catalogue communes au départ, puis à chaque round les commandes de chacun, horodatées par round et numéro d'ordre. « Prêt » est atteint quand les deux ont validé.
3. **Une somme de contrôle** de l'état, échangée à chaque round. Si elle diffère, on affiche « Désynchronisation », avec un journal envoyé pour l'analyse et une resynchronisation depuis l'hôte.
4. **La reconnexion** : l'hôte renvoie la graine et la liste complète des commandes, et le joueur qui revient rejoue tout localement en quelques millisecondes.
5. **Un abandon** : le joueur restant peut terminer seul, avec la moitié de l'autre jouée par le bot, ou quitter proprement.
6. **L'interface** : « Créer une partie en ligne », « Rejoindre avec un code », une salle d'attente et l'état de connexion de l'allié.
7. **Les tests** : rejouer la même liste de commandes et obtenir la même empreinte, ce qui existe déjà en partie. Il faut aussi des tests de bout en bout entre deux instances sur un même PC, et le critère du jalon : 10 parties complètes sans désynchronisation.

**Estimation :** 2 ou 3 tâches Codex, entre une et deux semaines avec les tests sur deux PC.

## 4. Ce qui dépend de Woody

> **14/12 : c'est fait.** Le projet Unity Cloud est lié : Project ID `a7449cea-ad7c-44e2-a7a6-9ab18f4d9d5e` (dans `ProjectSettings.asset`). Lobby, Relay et Authentication (anonyme) sont activés.


1. **Créer le compte Unity Gaming Services** (dashboard Unity, avec le même compte que l'éditeur), puis **lier le projet** et activer **Relay**, **Lobby** et **Authentication**. C'est à toi de le faire : création de compte et acceptation des conditions.
2. Donner l'identifiant du projet. Ce n'est pas un secret, mais **aucune clé ni aucun jeton ne doit passer par le chat**.
3. Prévoir **un second PC** et un ami pour les 10 parties de validation.

## 5. Risques

| Risque | Parade |
|---|---|
| Un calcul non déterministe entre deux PC (arrondis, ordre d'un dictionnaire, horloge) | Le gameplay est déjà en C# pur avec des entiers et des flux PCG32. Somme de contrôle à chaque round, et un test sur deux machines différentes. |
| Une version différente chez les deux joueurs | Comparer la version et l'empreinte du catalogue au moment de rejoindre, et refuser proprement si elles diffèrent. |
| Les services Unity indisponibles | Le mode « même écran » reste toujours jouable. |
| Le duo local doit rester simple | Une même interface pour les deux modes : seul le lien de commandes change. |
