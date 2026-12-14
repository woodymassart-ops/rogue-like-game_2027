# État du jeu 0.23.0 — Le Manoir donne-t-il envie de revenir ?

14 décembre 2026 · Codex · QA, game design et production · #096

## 1. Verdict en cinq lignes

1. **Deux voix contre le Silence** — Bon candidat au test local, encore trop tôt pour annoncer une démo coop rejouable. Aucune des cinq paires prévues n’a été observée.
2. **Préparer, puis regarder** — Les choix changent le combat, mais la défaite explique trop peu ce qu’on pourrait tenter autrement.
3. **Une expédition** — Le Manoir tient sur 22 rounds avec reprise et progression entre parties. Sa durée réelle face aux 20 à 40 minutes visées reste à mesurer.
4. **Le monde de Woody** — Trois salles donnent une identité au voyage. Le Campement et les rencontres perdent cette force en revenant au formulaire.
5. **Pas de hasard caché** — La graine permet de rejouer les décisions. Il reste à vérifier que les joueurs distinguent une conséquence secrète d’un risque aléatoire.

Cadre du [GDD §1](../GDD.md), [décisions des 13–14 décembre](../DECISIONS.md) et [jalon 4](../PLANNING.md). Lecture du code et des rapports, inspection de PNG de `Builds/Captures/0230-720/` dans le dossier voisin RogueLikeGame-codex. Les numéros ci-dessous renvoient à ces images. Aucune nouvelle partie, écoute ou exécution de tests. Les simulations citées sont historiques, hors Unity, avec des configurations différentes.

## 2. Ce qui marche

| Domaine | Preuve et intérêt pour le joueur |
|---|---|
| Boucle et économie | En 02-preparation, 6 lueurs permettent de recruter, de relancer pour 1 ou de monter de rang pour 5. Le choix existe dès le premier achat. Trois copies ouvrent un choix entre deux Éveils. En duo face au Rival, l’entretien des ★★★ déployées coûte 5 chacune avec un revenu plancher de 4. Le texte explique les exemptions (`UiText.cs`). |
| Combat et interface | La frise reste au même endroit entre préparation et combat. Vitesse ×1/×2/×4, passage rapide et journal permettent de choisir son rythme (04-combat, 04-journal). Le bouton Prêt indique les places libres. |
| Carte et duo local | En 22-carte, on voit le marchand face au mystère et les salles suivantes. En 20-relais, la copie recherchée par l’allié est nommée. Donner devient une décision précise. Après #086, le bot duo gagne 58,2 % avec relais, 45,0 % sans, 75,3 % en coordination imposée, sur 1 000 graines par profil. |
| Adaptation | En solo avec les six Pactes de #093, le bot adaptatif gagne 60,9 % contre 48,4 % pour le figé. L’écart de 12,5 points récompense un changement de stratégie dans ce protocole. |
| Événements | En 32-pnj, observer coûte une lueur et aide l’autre. En 33-secret, le texte attribue la découverte à l’allié. Avec PNJ, #094 mesure 61,8 % de victoires solo et 59,7 % duo, soit +1,2 et +1,5 point. Le bot n’observe jamais et les votes concordent. |
| Campement | La capacité de 3 oblige à choisir. Sur 24 000 parties simulées (#090), profil vide à 62,1 %, meilleur départ testé à 65,0 %. L’avantage maximal mesuré reste limité à 2,9 points. |
| Art et son | Salon prune, bibliothèque ambrée, crypte froide (02, 07, 08). La palette situe l’acte sans lire le titre. Quatre boucles documentées (#051), thème de boss prévu par `PrototypeAudio.cs`, quatre réglages au titre (01). |
| Technique | `RunEngine.cs` sépare les flux PCG32 et conserve l’état du tirage boutique. Partie v11, profil local `Manor.Camp` v2 avec migration v1 et reçu contre le double paiement. #090 rapporte 306 tests réussis hors Unity, dont le suivi décrit une défaite R9 payée une seule fois. |

Sources chiffrées dans [BALANCE #086, #093 et #094](../BALANCE.md) et [TASKS #051 et #090](../../TASKS.md). Le [diagnostic initial](diagnostic-duo.md) situait la chute à Orsolf. Les 75,8 % de victoires duo du [rapport #084](manoir-duo-084.md) précèdent le réglage #086. Aucun de ces taux ne mesure le plaisir humain.

## 3. À améliorer, par impact sur le plaisir

1. **Donner envie de retenter après une défaite.** En 05-resultat, on lit la perte de Voile et le gain de lueurs. En 06-fin, on peut réessayer. Entre les deux, le joueur doit reconstruire le combat dans le journal. Montrer un fait décisif vérifiable, par exemple la première unité tombée avant son Ultime, avec accès au tour concerné. Demander ensuite ce qu’il changerait.
2. **Faire sentir la présence du partenaire.** Garder visible le bénéficiaire d’un relais, d’un vote ou d’une observation jusqu’à la préparation suivante. Mesurer si l’autre modifie effectivement son achat ou son placement. Le gain du bot ne suffit pas à justifier davantage de pouvoirs.
3. **Alléger la première partie.** Les sept étapes de `Preparation.Lesson` vont de l’achat au résultat. Le titre propose de revoir le tutoriel. Les nouveautés difficiles arrivent ensuite. Expliquer le premier veto, l’entretien et le premier Pacte au moment du choix, avec leur coût et leur durée.
4. **Renouveler les plans de jeu.** La diversité effective des compositions gagnantes du bot passe de 97,74 à 112,83 (#093), soit +15,4 % pour +20 % visés. Tester les six Pactes restants par lots face aux mêmes graines avant d’élargir le catalogue. Compter aussi les stratégies spontanément tentées en deuxième partie.

## 4. Mauvais ou risqué

| Risque | Constat et limite |
|---|---|
| Lecture à 720p | Au premier round, six portraits de frise, cinq cartes, le banc, les ressources et le Rival se disputent l’attention. Dans 22-carte, prix et conséquences tiennent en petites lignes sous le chemin. En 30-pactes, trois colonnes exigent de comparer interdiction, effet et conseil. Vérifier à distance normale ce que le novice peut reformuler avant de confirmer. |
| Contenu inégal | Dix recrues achetables (assets à coût positif, filtre de `PrototypeManor.cs`) pour 22 rounds. Le bestiaire évolue avec grimoires, veilleurs et boss, mais reste centré sur un Manoir. `Mysteries.cs` prévoit 27 fiches et 8 scènes pour 4 PNJ. Le risque porte sur la répétition des visages et des solutions. Les 35 fiches ne sont pas toutes accessibles dans une même partie. |
| Mise en scène | 34-campement superpose quatre onglets au salon. 32 et 33 montrent deux interlocutrices sans portrait dans le même cadre. Les améliorations n’ont pas de présence dans le lieu. Le [projet de cour](../design/campement-carte-duo.md) et le hub animé #097 restent à concrétiser. |
| Animation et son | Trois séries de cinq PNG dans `PrototypeUnits/Anim` (Aurun, Thierry, Dagslys) pour un ordre de grandeur de 25 unités (24 assets avec coût, hors ajouts par code). Le suivi indique encore deux séries en production. Leur lecture dans la build reste à confirmer. Quatre boucles sur 22 rounds exposent à la répétition. Vérifier à l’oreille la fatigue et la distinction des Ultimes à ×2. |
| Dette et stabilité | 16 fichiers UI déclarent une partie de `PrototypeGameController`. `Mysteries.cs` lie des plages d’identifiants au tirage, aux choix et à la validation de sauvegarde. Tester les anciennes parties avant d’ajouter des fiches. Le [gel intermittent](gel-intermittent.md) et les 59 s d’attente en capture #085 justifient un contrôle de focus. Un blocage en jeu normal reste à établir. |
| Plateformes | Duo local avec passage de main, profil local sans synchronisation. La coop en ligne manque au jalon d’alpha coop. Les contrôles statiques mobiles #090 ne mesurent ni temps de trame, ni mémoire, ni chauffe sur téléphone. Garder Windows prioritaire. |
| Publication | Si Steam est retenu, inventorier les contenus livrés créés avec l’aide de l’IA, leur provenance et leurs droits. Renseigner la rubrique du [questionnaire Steamworks](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) avant soumission. Éviter toute promesse de réseau dans la fiche d’une version locale. |

## 5. Dix priorités pour une démo rejouable

Effort relatif proposé · **S** intervention ciblée · **M** fonctionnalité à tester · **L** chantier transversal.

| Rang | Résultat attendu | Effort | Responsable | Woody seul |
|---:|---|:---:|---|---|
| 1 | Observer cinq binômes selon #084. Viser 4/5 capables de relier spontanément leur décision à l’autre. Chronométrer et noter les relances volontaires. | S | qa-tester | Réunir les paires et assister aux essais |
| 2 | Expliquer une défaite depuis le bilan et vérifier que le perdant propose un changement concret. | M | ui-developer et gameplay-programmer | Valider le niveau d’aide |
| 3 | Simplifier le premier écran et guider les premiers choix complexes. Un novice doit terminer sans aide en 720p. | M | ui-developer et qa-tester | Fournir des novices |
| 4 | Montrer l’effet du partenaire avant et après validation. Si le seuil #084 échoue, retester avant tout nouveau pouvoir. | M | game-designer et ui-developer | Arbitrer les informations partagées |
| 5 | Sur PC tiers, tester installation, perte de focus, reprise solo et duo, récompense unique et fin R22. Bloquer la diffusion en cas de gel reproductible. | M | Codex tests/build et qa-tester | Organiser l’essai externe |
| 6 | Définir la diffusion locale ou en ligne. Pour le réseau, vérifier commandes, empreintes et reconnexion sur deux PC avant annonce. | L | producer et network-programmer | Trancher le périmètre et les comptes de service |
| 7 | Prototyper les Pactes manquants et comparer diversité, taux de victoire et deuxième partie aux références #093. | M | balance-designer | Choisir les Pactes retenus |
| 8 | Ajouter des recrues, ennemis et rencontres qui contrent les stratégies répétées observées. Vérifier chaque ajout sur une partie complète. | L | game-designer et narrative-designer | Valider personnages et univers |
| 9 | Réaliser #097 par étapes avec une amélioration visible, un PNJ portraituré puis les unités les plus vues animées. Tester une partie entière au casque. | L | art-director, technical-artist et audio-designer | Valider direction visuelle et sonore |
| 10 | Préparer version signée, options, canal de retours, fiche fidèle et inventaire IA si Steam. Rejouer le plan QA actualisé. | M | producer, Codex build et marketing-community | Choisir la plateforme, ouvrir le compte et autoriser la soumission |

## 6. Questions pour Woody

1. La première démo publique doit-elle attendre la coop en ligne prévue au planning ou assumes-tu une étape locale annoncée comme telle ?
2. Si les 22 rounds dépassent 40 minutes chez les novices, préfères-tu raccourcir la démo ou garder le Manoir entier ?
3. Quels cinq binômes et quels novices peuvent tester sans explication préalable ?
4. Pour #097, quelle première amélioration doit se voir dès le retour au Campement ?
5. Steam est-il la première destination publique ou souhaites-tu d’abord une distribution privée sur PC ?
