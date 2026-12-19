# Joueur automatique · QA des expéditions

Utiliser un lecteur Windows compilé avec #212. Une ancienne version peut ignorer les arguments. Le script lance un processus par graine et actualise l’index après chaque partie.

```powershell
$jeu = '.\Builds\Windows\Rogue Like Game.exe'
.\Tests\Autoplay.ps1 -Build $jeu -Count 3 -Seed 17 -Out '.\Builds\QA-v1-solo'
.\Tests\Autoplay.ps1 -Build $jeu -Count 3 -Seed 17 -Duo -Out '.\Builds\QA-v1-duo'
```

Pour lancer directement trois parties dans le même processus, sans index global, utiliser un chemin de sortie absolu.

```powershell
& $jeu -batchmode -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -autoplay 3 -seed 17 -out "$PWD\Builds\QA-direct"
```

Ajouter `-duo` pour deux joueurs locaux sur le même écran. Garder un périphérique graphique actif. `-nographics` empêche les captures. Le mode batch rend l’interface dans une texture hors écran. Sans `-batchmode`, le lecteur capture la fenêtre. L’option `-autoshot` a priorité si elle est également présente.

## Rejouer une livraison

- Conserver les mêmes graines (ici 17, 18 et 19), le même mode et la même résolution entre versions. Choisir un dossier neuf pour chaque lot. Un journal existant est protégé contre l’écrasement.
- Chaque graine démarre au portail du Domaine sur un profil neuf en mémoire, sans tutoriel ni progression conservée. Le bot choisit entre les deux héros de départ. Le partenaire prend l’autre héros. Le flux PCG32 du bot est indépendant du moteur.
- Les choix de visite passent par les boutons UI Toolkit. Pour la boutique et le plateau, le bot envoie les commandes de jeu du contrôleur. Il privilégie les doubles et les familles communes, pondère coût et rang, améliore l’avant-poste, relance et équipe les objets. Il varie les colonnes sur le rang recommandé. Les fusions, Éveils, récompenses, reprises et défaites suivent les règles du jeu.
- Les combats se jouent à 4×. Une retenue d’Ultime est tentée au début d’environ un combat sur quatre par joueur. Un combat long peut durer plus d’une minute réelle. Les temps et les pixels exacts dépendent de la machine.

## Lecture par Antigravity

Commencer par `index.md`, puis ouvrir en lecture seule les fichiers de chaque `run-<graine>/`.

| Fichier | Contenu |
|---|---|
| `resume.md` | Déroulé, fusions, résultats, meilleur attaquant, durées extrêmes et anomalies |
| `journal.jsonl` | Un objet JSON UTF-8 par ligne, dans l’ordre réel des actions |
| `*.png` | Numéro de capture, manche, joueur et écran. Les reprises d’une manche gardent des fichiers distincts. |

Les entrées indiquent la manche, le joueur, l’or en lueurs, le rang et le Voile commun. Les commandes indiquent l’action et l’état après son application. Pour les lignes `combat`, lire `resultat`, `pvAllies` (somme des PV finaux), `secondes` (temps réel) et `secondes1x` (horloge de présentation du combat). Les lignes `écran` mesurent le temps réel passé sur l’écran. Comparer les tentatives dans l’ordre du journal, y compris les combats répétés à la même manche.

Un combat dépassant 60 s à 1× produit une alerte. Les assertions sont consignées. Un vote de rencontre refusé en duo est journalisé puis rejoué. Une exception, une autre commande refusée, un bouton nécessaire introuvable ou 20 s sans progression interrompent la partie. Le script surveille aussi les gels complets du lecteur et arrête le processus lancé après 180 s sans écriture du journal. Dans ce dernier cas, consulter `player-<graine>.log` à la racine du lot, le résumé peut manquer.

Le lecteur renvoie 0 pour un lot terminé (victoire ou défaite), 1 pour une interruption et 2 pour des arguments invalides. Le script signale les interruptions après avoir construit l’index.

Pour chaque livraison, relever les écarts reproductibles avec version, mode, graine, manche et fichier de capture. Distinguer une difficulté de jeu d’un échec du pilote. Proposer les améliorations sans modifier le lot ni le dépôt.
