# Pistes pour rendre le jeu encore plus fun : carte, domaine, coop, Rival

Auteur : agent `game-designer`. Date : 2026-12-13. Statut : **proposition d'exploration, aucune décision prise**. Woody tranche ; chaque choix retenu ira dans `docs/DECISIONS.md`.
Ce document ne modifie ni le code, ni `TASKS.md`, ni `DECISIONS.md`. Les chiffres sont des **ordres de grandeur** : le `balance-designer` chiffre, le bot de test (`run-long.md` §6) confirme.

Sources lues : `AGENTS.md`, `docs/GDD.md`, `docs/design/run-long.md`, `rival.md`, `equipements.md`, `docs/DECISIONS.md` (fin), `docs/NARRATIVE.md` (encore l'ancien document à 3 pistes : l'univers du Manoir est dans le GDD §2 et §9.3, il n'y a pas de lore Haukke écrit à part), `TASKS.md` (état du duo et du réseau), skills `roguelike` et `card-game`.

Demande de Woody : « voir ce qui n'a pas encore été fait ». Cette phrase pèse sur tout le document : la section 1 sert à repérer les espaces libres, la section 3 marque d'une étoile les idées qui y entrent.

---

## 0. En bref

| Sujet | Constat |
|---|---|
| Ce qui manque | Entre deux combats, le joueur n'a que la boutique : **aucune décision de parcours**, aucune surprise lisible, un Manoir identique à chaque run (les chefs de vague sont écrits), une méta qui ne donne que des déblocages. En duo, **chacun joue son plateau à côté de l'autre** ; rien n'oblige à se parler. |
| Espace libre n°1 | Aucun auto-battler connu ne fait de la **coop PvE à plateau commun avec une vraie couche de décisions à deux** (le duo existe en PvP : TFT Double Up, Underlords, Mechabellum). |
| Espace libre n°2 | Le **Rival** peut devenir un personnage : il se souvient, il recrute, il traque. Aucun auto-battler n'a un adversaire PvE à mémoire (le « système Némésis » est un jeu d'action). |
| Idées originales (★) | **Deux regards** (information asymétrique sur la carte), **le Grand Livre des Dettes** (sacrifices entre joueurs), **les Revenants** (le Rival recrute tes unités vendues). |
| Recommandation | Commencer par **deux portes + veto + choix du plan du Rival** (coût S à M, énorme gain de décisions), puis **les Revenants**, puis les salles, puis les idées coop ★, et le Domaine **en dernier** (le plus cher, le plus risqué pour l'équilibre). |

---

## 1. État des lieux : ce que font les références

**Honnêteté sur les sources.** La recherche web (WebSearch) a confirmé : TFT Double Up, Darkest Dungeon 2 (Autel de l'Espoir), Slay the Spire 2 (coop jusqu'à 4, énergie non partagée), Backpack Battles (asynchrone, mode Survie), Mechabellum (2c2 et mode coop contre IA, d'après des annuaires tiers). Le reste vient de ma connaissance des jeux, **non revérifié ici** : marqué (m). Je n'ai trouvé **aucun** auto-battler roguelike coopératif PvE à plateau commun ; « personne ne l'a fait » reste une conclusion de recherche limitée, pas une preuve.

Colonnes : **Carte** (choix de parcours), **Rencontres** (événements, risque), **Méta** (entre les runs), **Coop**.

| Jeu | Carte | Rencontres | Méta | Coop |
|---|---|---|---|---|
| **Slay the Spire** (m) | Arbre de salles, on voit l'avenir proche : le chemin **est** la stratégie | Événements à choix risqué, feu de camp (soigner ou améliorer), marchand | Déblocages de cartes et de reliques, pas de puissance | STS2 : coop jusqu'à 4, énergie non partagée (confirmé) |
| **Darkest Dungeon I** (m) | Donjon en couloirs | Stress, bibelots à contrepartie, curios (ouvrir ou pas) | **Hameau** : bâtiments qu'on améliore avec des ressources, héros qui meurent pour de bon | Aucune |
| **Darkest Dungeon II** | Route en étapes, auberges, choix de direction | Auberge, sanctuaires, relations entre héros | Lancé **sans hameau**, puis **Autel de l'Espoir** ajouté (confirmé) : les concepteurs jugeaient la méta trop pauvre en choix | Aucune |
| **Hades / Hades II** (m) | Chaque porte **annonce sa récompense** avant d'être franchie | Salles à pari (boutique du Charon, salle de diable) | **Miroir** (puissance), **Pacte de punition** (difficulté à la carte) | Aucune |
| **Inscryption** (m) | Carte légère, deck et sacrifices comme coût | Salles-énigmes, effets qui touchent le jeu lui-même | Mort = cartes laissées, le jeu change de règles entre actes | Aucune |
| **Loop Hero** (m) | Le joueur **pose les tuiles** du monde pendant que le héros boucle en auto | Le placement crée les rencontres | Camp à reconstruire avec les ressources de la boucle | Aucune |
| **Monster Train** (m) | Arbre de nœuds (batailles, événements, marchands, améliorations) | Événements à choix, boutiques | Clans à débloquer, rangs de difficulté | Non |
| **Wildfrost** (m) | Carte d'étapes avec boutiques, événements, charmes | Compagnons à recruter, événements | Ville enneigée à reconstruire : surtout des **déblocages** | Non |
| **Balatro** (m) | Pas de carte ; boutique entre les manches | Paquets, bons, risque calculé | Déblocages, **mises** (difficulté) | Non |
| **Dicey Dungeons** (m) | Épisodes, règles par héros | Salles à règle (boutique, coffre) | Peu | Non |
| **The Bazaar** (m) | Chaque « heure », on choisit une rencontre parmi 3 (marchand, combat, événement) | Marchands, entraîneurs, rencontres | Rang du joueur, héros | Non (asynchrone) |
| **Super Auto Pets** (m) | Aucune | Aucune | Déblocages de packs | Adversaires asynchrones (« fantômes » d'autres joueurs) |
| **Backpack Battles** | Aucune | Boutique, mode Survie (continuer pour des points de rang, confirmé) | Rangs, héros | Asynchrone |
| **TFT** (m + Double Up confirmé) | Aucune ; rounds PvE de monstres à butin ; carrousel commun | **Augments** (choix 1 sur 3 à paliers), anomalies | Passe, collection | **Double Up** : vie partagée, plateaux séparés, **canon d'équipe** pour envoyer unités et objets, armureries d'aide (confirmé) |
| **Mechabellum** | Aucune | Aucune | Déblocages | 2c2 par équipe, coop contre IA (annuaires tiers) |
| **Hero's Hour** (m) | Carte hexagonale à explorer, villes | Rencontres, gardiens | Campagne | Hot-seat, PvP |

### Ce que ça montre

1. **La carte** et ses portes qui annoncent la récompense (Hades, Slay the Spire) font l'essentiel du « un choix toutes les 2 minutes ». **Aucun** auto-battler ne s'en sert : ils vivent sur la seule boutique.
2. **La méta** marche mieux quand elle donne des **choix** et de la variété (leçon de Darkest Dungeon II), et mal quand c'est un escalier de puissance.
3. **La coop** des auto-battlers se limite à **vie partagée + cadeaux** (Double Up). Elle est PvP : le duo affronte d'autres duos. Personne n'a fait un duo contre un adversaire **IA qui réagit**, avec des décisions qui demandent de **parler**.
4. **Les adversaires à mémoire** existent en asynchrone (fantômes de Super Auto Pets et Backpack Battles : l'équipe d'un autre joueur), jamais comme **personnage récurrent** qui apprend.

---

## 2. Ce qui manque dans notre jeu aujourd'hui

État réel (docs lus) : 22 rounds, boutique, fusions, synergies, équipements, reliques, Rival (plans par acte, achats, adaptation avec retard de deux rounds), Voile commun, bourses séparées, dons d'unités et d'objets, plateau en deux moitiés. Duo jouable dans le moteur (le bot raisonnable ne gagne que 16,5 % en duo : cible 40 à 70 %, à régler), **réseau non choisi** (#025).

| Axe | Ce qui manque | Pourquoi ça pèse |
|---|---|---|
| **Décisions** | Entre deux combats, la seule décision est la boutique. **Pas de choix de parcours** : chaque round est imposé. Les 22 rounds sont une ligne droite. | Les roguelites tirent leur « encore une run » du choix qu'on voit venir (Hades, Slay the Spire). Ici, le joueur optimise, il ne **choisit** pas. |
| **Surprises** | Le pilier 5 (« pas de hasard caché ») rend tout prévisible : Rival annoncé, butin annoncé. C'est bien pour la lisibilité, mais il ne reste **aucune histoire à raconter** (« tu te rappelles quand… »). | Les moments qu'on raconte viennent d'un événement qu'on n'attendait pas et dont on a **choisi** la conséquence. La règle à tenir : **surprise sur l'opportunité, jamais sur le résultat** (on voit l'offre, on mesure le risque, on décide). |
| **Tension** | Elle vient seulement du Voile et des boss. Pas de **pari** : aucun moment « je mise gros ou je joue prudent ». | Un auto-battler sans pari se joue en pilote automatique entre 2 pics. |
| **Progression entre runs** | Archives, héros, mondes, Échos : des déblocages. Pas de **lieu**, pas de personnage qui revient, pas de souvenir de ce qu'on a fait. | Le joueur n'a pas de raison **émotionnelle** de relancer, seulement mécanique. |
| **Rejouabilité** | Le Manoir est quasi identique à chaque run (chefs de vague écrits, 3 actes fixes). Le Rival apporte de la variété d'équipe ennemie, mais l'**ordre** et la **nature** des épreuves ne changent pas. | Après 3 à 5 runs, le joueur connaît la partition. |
| **Ce qui rend le duo spécial** | Aujourd'hui, un duo = **deux solos côte à côte** : plateau en moitiés, bourses séparées, boutiques séparées. Les interactions : dons, synergies communes, Voile commun. **Rien n'oblige à se parler**, rien n'est possible à deux qui ne le soit en solo. Les héros ne diffèrent que dans le combat. | La coop est le pilier 1 du jeu. Un duo doit avoir des **moments** qui n'existent pas en solo : décider ensemble, voir des choses différentes, se sacrifier l'un pour l'autre, se disputer gentiment. |
| **Le Rival** | Il compose bien, mais c'est un **générateur d'armées**, pas un personnage. Il ne se souvient de rien d'une run à l'autre, ne réagit pas à ce qu'on **vend**, n'est pas visible entre les combats. | Le Rival est notre atout le plus original (aucun autre auto-battler n'a un adversaire PvE qui construit comme un joueur) et il est sous-exploité côté émotion. |

**Contraintes de design à respecter dans toutes les idées** (issues du GDD §0, des skills `roguelike` et `card-game`) :
- Tout choix = une **commande** ; le hasard sort de la **graine** (flux dérivés par usage, comme `rival.md` §3.8). La carte est **déterministe** : on la reconstruit depuis la graine, on ne sauvegarde que les commandes.
- Les 22 rounds, les rounds 6/7/13/14/20/22 écrits, le plan de run et la courbe de puissance (`run-long.md` §1.2, §3.8) sont **intouchés** : on ajoute des choix **autour** des rounds, on ne rallonge pas la run.
- **Tout fonctionne en solo** : chaque idée coop a une version solo (compagnon, coût en lueurs).
- Pas de nouveau hasard caché. Une information **cachée à un joueur** est un **filtre d'affichage** (le moteur connaît tout), jamais un état différent d'une machine à l'autre : pas de risque de désynchronisation.

---

## 3. Dix idées et une onzième (huit à douze demandées)

Légende : **★ = originale** (je n'ai trouvé aucun équivalent dans les références ci-dessus). Coût : **S** (quelques jours de Codex), **M** (une tranche), **L** (plusieurs tranches, touche l'interface et la sauvegarde). Impact : sur les cinq axes de la section 2 (D = décisions, S = surprise, T = tension, R = rejouabilité, Duo).

### 3.1 Le parcours : la carte du manoir

#### Idée 1. Les portes du manoir (squelette de la carte)

**Pitch.** Après chaque combat, **deux ou trois portes** s'offrent : chacune annonce **le prochain adversaire** (sa composition et son plan, comme l'aperçu actuel), **une salle** (son effet) et **une récompense**. Sur un acte, on dessine ainsi un **parcours en 7 étapes** dans l'étage du manoir. Les rounds 6, 7, 13, 14, 20, 22 n'ont **qu'une porte** (rendez-vous écrits).

**Trois formes possibles (Woody choisit)**

| Option | Description | Pour | Contre |
|---|---|---|---|
| **A. Deux portes, pas de graphe** | À chaque round, choisir entre deux variantes du prochain round (même numéro, même courbe de puissance) | **S à M**, 22 rounds inchangés, aucun risque pour l'équilibre | Pas de « carte » à regarder ; moins de planification |
| **B. Graphe d'étage** (type Slay the Spire) | Chaque acte est un petit graphe de salles (4 à 5 colonnes) qu'on voit en entier ; on planifie 3 à 4 rounds à l'avance | Planification, identité visuelle forte, belle fiche à montrer en vidéo | **M à L** : UI de carte, génération déterministe, validation des chemins (chaque chemin doit passer les rounds 6/7 ; les ratios de force doivent tenir quel que soit le chemin) |
| **C. Salle avant le combat, sans coût de round** (recommandée pour démarrer) | Le **round** reste un combat (22 rounds inchangés). La porte ajoute une **salle d'entrée** : une courte rencontre qui **modifie ce combat ou la boutique** (bonus et contrepartie), sans prendre de round | Garde la courbe de puissance, la durée (40 min) et les tests existants ; la carte se superpose proprement | Les salles « sans combat » (marchand, autel) sont des **salles d'entrée**, pas des étapes à part : moins de sensation d'exploration |

**En quoi c'est neuf.** Les auto-battlers de la liste n'ont **aucune** carte. Tout le monde a copié la boutique ; personne n'a ajouté le **choix de parcours** de Slay the Spire. L'astuce propre au jeu : une porte annonce le **plan du Rival** (idée 2), pas seulement une récompense.

**Impact.** D ●●●, S ●, T ●●, R ●●●, Duo ● (voir idée 8). **Coût : S (A) / M (C) / L (B).** Compatible avec les sauvegardes (graine + commandes : le choix de porte est une commande `ChooseDoor`).

**Lien avec le manoir et le lore.** Un manoir **est** un enchaînement de portes. Un étage par acte (Salon, Bibliothèque, Crypte) ; les portes ont des **plaques** (« Salon d'honneur », « Cuisines », « Cabinet du duc »). Le Rival est le **maître des lieux** : chaque porte est une partie de sa partie d'échecs.

#### Idée 2. Chaque porte annonce un Rival (choisir son adversaire)

**Pitch.** Le Rival a déjà **deux plans par acte** (`rival.md` §4.2). On les met **face à face** : à la fin du round N, on voit « **Porte gauche : la Nuée (beaucoup de petits, facile à zoner). Porte droite : les Restants (spectres, ils volent le mana)** ». On choisit **contre qui** on joue au round N+1, et ce choix paie différemment (récompenses ou lueurs un peu différentes, annoncées).

**En quoi c'est neuf.** Dans TFT, l'adversaire est tiré. Ici, le joueur **choisit son adversaire** en connaissant sa propre équipe : « j'ai du Néant, je prends les Restants ? non, ils volent le mana, je prends la Nuée ». La décision n'est plus « que j'achète contre ce que je vois » mais « **quel combat je veux livrer** ».

**Impact.** D ●●●, S ●, T ●●, R ●●, Duo ●●. **Coût : M.** Le Rival compose déjà l'équipe de N+1 pendant la préparation de N : il faut **composer deux variantes** (un deuxième plan, un flux de graine dédié `rival/s{j}/round-{k}/alt`) et un test de non-régression. Risque d'équilibre : les deux portes doivent avoir un **ratio de force proche** (les plans existants sont déjà calibrés par acte).

**Lien.** « *Le duc aime les coups audacieux* » : c'est **lui** qui vous laisse choisir la case. Textes d'annonce : sec, gothique, un peu moqueur (`rival.md` §4.4).

#### Idée 3. Les salles du manoir (catalogue de rencontres bonus et malus)

**Pitch.** Une porte mène à une **salle d'entrée** (option C de l'idée 1). Une salle = une rencontre courte avec **une décision** et une **contrepartie lisible**. Tout est visible avant d'entrer : on choisit le risque, jamais l'inconnu.

| Salle (nom provisoire) | Ce qu'on voit | Effet (intention) | Contrepartie |
|---|---|---|---|
| **Salle d'armes** | « Un râtelier de vieilles lames » | Un objet commun **gratuit** pour le prochain combat (retour à la Malle après) | Aucune ; salle **sûre**, rare |
| **Colporteur** (marchand) | Trois Fragments ou objets, prix annoncés | Dépenser des lueurs sur un objet visé (lien `equipements.md` §2.2) | Les lueurs dépensées ne rapportent pas d'intérêts |
| **Autel du duc** | « Offre une unité du banc, reçois une relique » | Échange visible : **une unité ↔ une relique** de la liste (jamais tirée au hasard) | Une unité de moins ; liée à l'idée 7 en duo |
| **Salle des échecs** | Un plateau à 3 pièces | **Pari** : on mise des lueurs ; si le combat est gagné, gain ×2, sinon perdu | Perte sèche des lueurs |
| **Le cabinet du bibliothécaire** | « Un livre qui sait » | **Révèle** le plan du Rival des deux rounds suivants, ou une porte cachée | Coûte 1 achat de boutique (une offre verrouillée au prochain tour) |
| **Salle du bal** | « Les convives dansent » | Intervertit **deux unités** du plateau (au choix) **ou** donne +mana de départ au rang avant | Le rang arrière est « dans le brouillard » (cible plus lisible pour l'ennemi) |
| **Le piège** | « Les dalles sont fendues » | **Annonce** un malus de combat (une unité de départ étourdie, ou l'ennemi gagne +1 étoile sur sa dernière unité) en échange d'une **prime de lueurs** | Le combat est plus dur ; la prime est la récompense |
| **Chambre froide** | « Quelqu'un dort ici » | Soigne **+3 Voile** | Le prochain round se joue **sans** revenu de base (prêt à rembourser) |
| **Fantôme égaré** (Restant) | Un spectre et sa dernière volonté | Recrute un **Restant** : une unité spéciale à ★ fixe, une seule fois | Elle disparaît à la fin de l'acte (« il retourne à son regret ») |
| **Cabinet de curiosités** | 3 reliques **mauvaises mais fortes** | Une relique **à malus** (comme un bibelot de Darkest Dungeon : bonus puissant, défaut annoncé) | Défaut permanent jusqu'à la fin de la run |

**Règles** : 1 salle par round au maximum ; **toujours une salle sûre** parmi les portes d'un round ; jamais de malus **qui fait perdre la run seul** (le Voile ne baisse jamais par une salle d'entrée) ; calendrier : peu de salles dangereuses avant le round 4 (apprentissage), un **pic de choix** juste avant chaque mini-boss.

**En quoi c'est neuf.** Dans Slay the Spire, les événements sont **hors combat**. Ici, la salle **modifie le combat à venir** et la boutique, et le Rival peut en tenir compte (idée 9). Les contreparties lisibles viennent de Darkest Dungeon (bibelots) sans le stress caché.

**Impact.** D ●●●, S ●●●, T ●●, R ●●●, Duo ●. **Coût : M** (les effets réutilisent les mécanismes existants : objets, lueurs, mana de départ, Voile). Chaque salle = une ligne de données + une règle ; l'UI est une fenêtre de choix.

**Lien.** Chaque salle a sa place dans un manoir hanté : le bal, le cabinet de curiosités, la chambre froide. Les salles servent le ton **doux-amer** (GDD pilier 4) : le fantôme égaré est un choix émouvant (on s'attache, il part).

### 3.2 Le domaine : la méta entre les runs

#### Idée 4. Le Domaine des Haukke (un lieu qu'on remet en état, sans escalier de puissance)

**Pitch.** Entre les runs, un écran-lieu : **le domaine** (le manoir vu de l'extérieur, le jardin, la chapelle, l'atelier, la cuisine). Les runs rapportent des **Archives** (déjà dans le GDD §3.3) qu'on dépense pour **restaurer des bâtiments**. Chaque bâtiment donne des **options**, pas de la puissance : on **choisit** avant la run ce qu'on emporte, avec un **budget** limité.

**Les règles qui empêchent le grind** (c'est la partie importante) :

| Règle | Détail | Pourquoi |
|---|---|---|
| **Capacité du domaine** | Chaque run, on a **N points de capacité** (par ex. 3 au début, 6 à terme) à dépenser dans les **vœux** disponibles. Les bâtiments **débloquent** des vœux, ils ne les rendent pas gratuits | Un escalier de puissance se transforme en **draft de départ** : plus on avance, plus on a de **choix**, pas plus de force |
| **Chaque vœu a une contrepartie** | « Départ avec +3 lueurs, mais boutique à 4 offres au lieu de 5 pendant l'acte 1 » ; « Une relique dès le round 3, mais la première défaite coûte +2 Voile » | Même idée que la Chapelle : le bonus **se paie** ; le joueur compose un profil de risque (Darkest Dungeon, Hades) |
| **Plafond de puissance fixe** | Le **bilan net** de tous les vœux d'une run est borné : le balance-designer fixe un plafond (par ex. +5 % de force nette à la run 1, **jamais** davantage). Une run à 0 vœu reste gagnable | Garantit « jouable sans rien débloquer » (GDD §3.3, Q7 recommandation) |
| **Les malus ne sont pas permanents** | Les vœux se **choisissent** à chaque run. Rien ne reste de la run précédente | Pas de dette cachée, pas de run perdue d'avance |
| **Le domaine se détériore si on joue mal ?** | **Non.** Pas de pénalité de déconnexion ni de perte de bâtiment | Éviter la frustration punitive que beaucoup de joueurs reprochent aux méta de gestion |
| **Les Échos** (difficulté) restent séparés | Les **Échos du Silence** (GDD §3.3) = difficulté choisie ; le Domaine = **personnalisation**. Ils se combinent | Deux axes lisibles |

**Bâtiments proposés (6)**

| Bâtiment | Ce qu'il donne | Intention | Lien lore |
|---|---|---|---|
| **La chapelle** | Les **vœux** (bonus avec contrepartie) | Le cœur du système | Vestiges de l'Église du Silence, retournés contre elle |
| **L'atelier de Peikko** | Recettes d'objets, réorganisation d'un objet commun, nouveau Fragment | Variété d'objets, pas de puissance brute | Le bricoleur du duo de référence |
| **La bibliothèque** | **Fragments de vérité** (textes), lecture des plans du Rival avant la run | Lore et information | Dame Orélie et les registres |
| **La taverne** | Nouveaux **héros** et **compagnons de départ** (un tourne par run) | Variété, attachement | Raider Brok (« la taverne au milieu ») |
| **Le portrait du duc** | Les **fantômes** (idée 11) et les statistiques de runs | Mémoire | Varimas, Orsolf |
| **Les écuries / le jardin** | Choix d'un **monde** ou d'une **salle** à mettre au calendrier | Rejouabilité | Le Labyrinthe, les Anciens |

**En quoi c'est neuf.** Les ressorts de Darkest Dungeon (hameau) et de Wildfrost (ville) existent. **Ce qui est neuf ici** : un domaine dont le contenu est un **budget de risque à composer** (vœux + capacité) plutôt qu'une file d'améliorations, et un domaine **partagé** en duo (idée 5).

**Impact.** D ●●, S ●, T ●, R ●●●, Duo ●● (si idée 5). **Coût : L** (écran de domaine, données, sauvegarde de profil, intégration à chaque système touché par un vœu). **Risque principal : équilibrage** (chaque vœu est une règle à tester) et **périmètre** (c'est un second jeu). À faire **en dernier**.

**Lien.** Les Haukke sont une **maison déchue** : le domaine **est** ce qu'il en reste. Restaurer le domaine, c'est restaurer la mémoire (Fragments de vérité) : cohérent avec « la vérité se dévoile au fil des runs » (GDD pilier 4).

#### Idée 5. Le Livre du duo (une méta qu'on ne fait qu'à deux)

**Pitch.** Quand deux héros jouent **ensemble**, ils remplissent un **livre de liens** : à force de runs communes, leur relation monte (rangs : Inconnus, Compagnons, Frères d'armes…). Chaque rang débloque des **options propres au duo** : une réplique d'ambiance, un **Ultime de duo** (si Auron et Peikko ont tous deux leur Ultime prêt, la première Ultime déclenche un effet commun), une salle d'entrée en plus.

**En quoi c'est neuf.** Les « niveaux de lien » existent dans Fire Emblem (m) mais **jamais** dans un auto-battler, et jamais comme **progression de méta** : ici, **on ne progresse qu'en jouant avec le même partenaire**. Chaque paire de héros a son livre. Pas de puissance : les récompenses sont des **options et du texte**.

**Impact.** D ●, S ●●, T –, R ●●, Duo ●●●. **Coût : M** (profil de paire, un petit nombre d'Ultimes de duo, textes). Les textes demandent le `narrative-designer`.

**Lien.** L'Ordre du Dernier Rempart envoie les héros ensemble (décision de Woody) ; ils sont, au début, des **inconnus** qui se détestent peut-être (Auron le noble, Peikko l'ancien esclave d'atelier). Le livre raconte comment ils se rapprochent : ton doux-amer.

### 3.3 La coop : des décisions qu'on ne peut prendre qu'à deux

#### Idée 6 ★. Deux regards (information asymétrique sur la carte)

**Pitch.** Chaque héros **voit un aspect différent** de la porte : Auron voit **les objets et les récompenses** (« regard de l'essence » : il sent ce qui est animable), Peikko voit **les pièges et les mécanismes** (« flair du bricoleur »). Devant une porte, le joueur A lit « Récompense : une relique », le joueur B lit « Danger : le sol est piégé ». **Chacun ne sait que la moitié** ; il faut se parler pour choisir.

**En quoi c'est neuf.** C'est la mécanique de *Keep Talking and Nobody Explodes* (m, jeu de communication asymétrique) greffée sur la **carte d'un auto-battler**. Aucun auto-battler n'a d'information asymétrique entre alliés. Les **héros** gagnent un rôle **hors combat** : on choisit Auron ou Peikko aussi pour ce qu'on **voit**.

**Garde-fous techniques.** L'état est identique sur les deux machines ; **seul l'affichage** est filtré (donc aucun risque de désynchronisation). Un bouton « **Dire** » (ping, GDD §7.4) permet de **désigner** une porte sans écrire. Un joueur qui ne veut pas parler peut **tout révéler** en payant un petit coût (1 lueur, annoncé).

**Version solo.** Les deux regards sont visibles, mais **une porte sur trois est « brumeuse »** (on ne voit pas la contrepartie) ; ou le compagnon non joueur livre un indice. Le solo n'a pas besoin de l'idée, il la perd.

**Impact.** D ●●, S ●●●, T ●●, R ●●, Duo ●●●. **Coût : M** (filtres d'affichage par héros, UI de carte, ping). **Risque** : le joueur qui a « tout vu » pourrait commander l'autre ; les deux moitiés doivent être **chacune insuffisante seule**.

**Lien.** Auron lie son essence aux objets pour les animer (GDD §2) : voir les objets est **naturel**. Peikko fabrique et pose des tourelles : voir les **mécanismes** l'est aussi. Nox pourrait voir **les embuscades**, Thierry les **cachettes**.

#### Idée 7 ★. Le Grand Livre des Dettes (sacrifices et dettes entre joueurs)

**Pitch.** À un **autel**, un joueur peut **offrir** une chose (une unité, un objet, des lueurs, **un point de Voile**) à son **partenaire**, qui reçoit **plus** que ce qui a été donné (par exemple 1,5 fois la valeur). L'offre est **inscrite** dans le **Grand Livre** : la **dette** est visible par les deux. Le débiteur peut la **rembourser** (en rendant) ou le créancier peut l'**effacer** d'un geste gratuit. Une dette non remboursée **pèse** à la fin de l'acte (petit malus lisible pour **le débiteur**).

**En quoi c'est neuf.** La coop des auto-battlers = dons **sans conséquence** (Double Up : canon d'équipe, échanges équilibrés). Ici, **le geste coûte** à celui qui donne, **engage** celui qui reçoit, et **se raconte** (le livre garde la trace : « Auron a donné sa Targe à Peikko à la salle 9, jamais rendue »). Un **vrai dilemme moral entre amis**, pas un menu de trade.

**Exemples de gestes**

| Geste | Coût pour le donneur | Gain pour le receveur | Remboursement |
|---|---|---|---|
| **Don d'unité fusionnée** | Perd la fusion ★★ | Reçoit la ★★ + 1 relique | Rendre n'importe quelle unité ★ |
| **Sacrifice de Voile** | −3 Voile **commun** (!) | +10 lueurs, ou une relique | Aucun : le Voile ne se rend pas, c'est l'**offrande pure** |
| **Prêt d'objet** | Perd l'objet 3 rounds | L'objet porte un effet doublé | L'objet revient seul |
| **Pacte du duc** (autel de Varimas) | Les **deux** signent : bonus pour chacun, malus pour le **plus riche** | Symétrique | À la fin de l'acte |

**Version solo.** L'autel propose les **mêmes échanges** avec **le compagnon non joueur** (il est « un fantôme de l'Ordre ») ou, plus simplement, un échange classique unité ↔ relique (idée 3, autel du duc).

**Impact.** D ●●, S ●●, T ●●●, R ●, Duo ●●●. **Coût : M** (un journal de dettes dans l'état de run, 3 à 5 commandes : `Offer`, `ForgiveDebt`, `RepayDebt`, tout déterministe ; un écran « Grand Livre »). **Risque** : abus (don dans un sens pour bloquer l'autre) : plafonner à une offre par acte et par joueur.

**Lien.** Les **Haukke tiennent les registres** : Dame Orélie est l'archiviste du manoir (`run-long.md` §2.2). Le Grand Livre est **son** livre ; elle peut **réclamer** les dettes impayées à son combat (Index interdit : le mana, la dette, deux « registres »). C'est une raison de lore pour que la mécanique soit **dans le manoir**, pas collée dessus.

#### Idée 8. Vote de porte et veto (décision partagée sur la carte)

**Pitch.** En duo, **les deux joueurs choisissent la même porte** : chacun **désigne** une porte ; s'ils sont d'accord, on y va. S'ils ne le sont pas, chacun a un **jeton de veto** par acte (un seul) : on **tire au sort** avec la graine, mais le joueur qui **cède** garde son jeton, celui qui **impose** le brûle. Pas d'arbitre, un **conflit amical** avec un coût.

**En quoi c'est neuf.** Slay the Spire 2 fait voter le chemin (m, sans confirmation ici), mais aucun auto-battler ne le fait, et le **jeton** donne une règle simple au conflit.

**Impact.** D ●●, S –, T ●●, R –, Duo ●●●. **Coût : S** (deux commandes `PickDoor`, un état de vote, un tirage de graine). Version solo : sans objet (on choisit seul).

**Lien.** Les deux héros n'ont **pas le même but** (Auron veut comprendre qui manipule le royaume ; Peikko veut terminer l'œuvre de Gromvir) : chacun tire vers sa porte, c'est de la caractérisation **jouée**.

### 3.4 Le Rival : un personnage

#### Idée 9. La Traque (le Rival sur la carte)

**Pitch.** Sur la carte, **un pion du Rival** occupe **une des portes** de chaque étape (on le voit venir). Si on **entre** dans sa porte, c'est l'**embuscade** : le combat est contre **sa pleine armée**, avec un butin doublé. Si on l'**évite**, il **grossit** : il gagne de l'or (+ quelques lueurs de budget) et les portes de l'étape suivante sont plus chères.

**En quoi c'est neuf.** C'est le **dilemme de l'élite** de Slay the Spire (on peut le fuir) mais **sans cible fixe** : le Rival est **le même personnage** tout au long de la run, qui s'alimente de nos refus. À ma connaissance, aucun auto-battler n'a de **pion adverse visible sur une carte**.

**Impact.** D ●●, S ●, T ●●●, R ●●, Duo ●●. **Coût : M** (le Rival a déjà un budget d'or par round : on l'ajuste de quelques valeurs). **Risque** : une spirale (on l'évite toujours, il devient trop fort) : plafonner à +3 or cumulés.

**Lien.** « Le duc joue sa propre partie » : le pion est **Varimas** au Salon, **Orélie** à la Bibliothèque, **le Gisant** à la Crypte (la silhouette annonce déjà le boss).

#### Idée 10 ★. Les Revenants (le Rival recrute ce que tu vends)

**Pitch.** Quand tu **vends** une unité, son **âme** reste dans le manoir : elle peut **revenir** dans l'armée du Rival, 1 ou 2 rounds plus tard, **sous le nom de ton unité** (« Thierry, revenant »), ★ fixe, sans objets. Tu **affrontes** ce que tu as jeté. Si tu **bats** ton revenant, tu peux le **reprendre** gratuitement sur ton banc : on **retrouve** son vieil ami.

**En quoi c'est neuf.** Les auto-battlers voient **la vente comme un geste gratuit** (on rend, on récupère). Ici, **vendre est un acte** qui crée un ennemi qui te connaît. Dans TFT, une unité vendue retourne dans la réserve commune (m) ; dans Super Auto Pets, tu ne l'affrontes que si un autre joueur l'a acheté (m). Ici, **c'est ton propre passé qui t'attend**.

**Règles proposées**
- Un revenant par round au maximum, **dans le budget du Rival** (il remplace un achat : jamais de puissance en plus).
- **Visible** dans l'aperçu (« Revenant de Thierry ★ ») : pas de surprise de **résultat**.
- Plafond de force : jamais plus d'étoiles que la vente ; les objets de l'unité restent à la Malle.
- **Retour** : si l'unité est vaincue **sans** que le joueur l'ait perdue à nouveau, elle revient sur le banc (une fois par unité).
- **En duo** : une unité **donnée** n'est pas « vendue » ; un **sacrifice** à l'autel (idée 7) crée un revenant (poids narratif).

**Pourquoi ça améliore le jeu.** (1) La vente prend du poids : on ne vend plus pour optimiser sans y penser, ce qui crée des **histoires** (« il m'a battu avec mon Brok »). (2) Le Rival **réagit** à nos choix, ce que le pilier 5 permet puisque tout est **visible**. (3) Ça résout un point faible des auto-battlers : le « **vente en cascade** » pour fabriquer des fusions sans coût.

**Impact.** D ●●, S ●●●, T ●●, R ●●, Duo ●●. **Coût : M** (le Rival a déjà un pool dédié et un sélecteur d'achats ; on ajoute une file « revenants », un marqueur d'aperçu, un test : modifier la vente ne change **que** la file de revenants). **Risque d'équilibre** : spirale de défaite (on vend, il grandit) → le revenant **coûte du budget** au Rival ; à simuler.

**Lien.** Le manoir **ne laisse rien partir** : ce sont des **Restants**, des morts retenus par un regret (GDD §2). Une unité vendue **a un regret**. Doux-amer, exactement le ton visé. Nom provisoire de l'ennemi : « Revenant de X ».

#### Idée 11. Le Fantôme du duo (le Rival se souvient d'une run à l'autre)

**Pitch.** À la fin de chaque run, le jeu garde **l'équipe finale** (unités, étoiles, objets, placement) dans le profil. À la run suivante, cette équipe devient **un élite** (le « **Fantôme** » : « *l'expédition d'avant* ») à l'acte 2 ou 3. Le Rival **marque** aussi ce qui l'a battu (« Il a appris à craindre le Néant ») : une **cicatrice** légère fait pencher un plan, **plafonnée**.

**En quoi c'est neuf.** Les fantômes de **joueurs** existent (Super Auto Pets, Backpack Battles : l'équipe d'**un autre** joueur, asynchrone). Ici, c'est **ta propre** équipe passée, intégrée à une **histoire** et à un adversaire qui **évolue**. En duo : **le fantôme du duo**, reconnu par les deux joueurs. Aucun besoin de serveur : tout est **local**.

**Garde-fous.** Le fantôme **n'est jamais plus fort** que le round (on l'écrête au ratio du round, `run-long.md` §1.2) ; il **dépend d'une run perdue ou gagnée** (une run de 15 min laisse un fantôme faible) ; la composition fantôme entre dans la **graine de la run** (écrite dans l'en-tête de sauvegarde) pour que la reprise soit identique.

**Impact.** D ●, S ●●, T ●●, R ●●●, Duo ●●. **Coût : M** (un instantané d'équipe dans le profil, un élite écrit par instantané, aucun nouveau système de combat). **Le meilleur rapport fun/coût de la méta.**

**Lien.** Les **Haukke** gardent les portraits des visiteurs : le **portrait du duc** (idée 4) expose les fantômes. « *Le manoir se souvient de vous.* »

---

## 4. Tableau comparatif

Notes de 0 à 3 (● = apport au fun sur l'axe). Coût : S/M/L.

| # | Idée | Décisions | Surprise | Tension | Rejouabilité | Duo | Coût | Originalité |
|---|---|---|---|---|---|---|---|---|
| 1 | Portes du manoir (carte) | 3 | 1 | 2 | 3 | 1 | S à L | moyenne (carte connue, absente des auto-battlers) |
| 2 | Chaque porte annonce un Rival | 3 | 1 | 2 | 2 | 2 | M | élevée |
| 3 | Salles du manoir | 3 | 3 | 2 | 3 | 1 | M | moyenne |
| 4 | Le Domaine des Haukke | 2 | 1 | 1 | 3 | 2 | **L** | moyenne (vœux sous capacité) |
| 5 | Le Livre du duo | 1 | 2 | 0 | 2 | 3 | M | élevée |
| 6 | **Deux regards ★** | 2 | 3 | 2 | 2 | 3 | M | **très élevée** |
| 7 | **Le Grand Livre des Dettes ★** | 2 | 2 | 3 | 1 | 3 | M | **très élevée** |
| 8 | Vote de porte et veto | 2 | 0 | 2 | 0 | 3 | S | élevée |
| 9 | La Traque | 2 | 1 | 3 | 2 | 2 | M | élevée |
| 10 | **Les Revenants ★** | 2 | 3 | 2 | 2 | 2 | M | **très élevée** |
| 11 | Le Fantôme du duo | 1 | 2 | 2 | 3 | 2 | M | élevée |

**Lecture.** Les meilleurs rapports fun/coût : **8** (S), **2** (M, énorme gain de décisions), **10** (M, grosse surprise), **11** (M, rejouabilité). Le plus cher est **4** et il est le moins urgent : sans carte ni histoire, un domaine n'a rien à restaurer.

---

## 5. Trois directions cohérentes

### Direction A. « Le manoir qui s'ouvre » (parcours et rencontres, solo d'abord)

| Contenu | Idées 1 (option C), 2, 3, 9, puis 8 |
|---|---|
| Promesse | Chaque round est un **choix** : quel adversaire, quelle salle, quel risque. Le Manoir devient un lieu qu'on **parcourt**. |
| Pour | Un seul système (la porte) qui apporte décisions, surprise, tension et rejouabilité. Travaille sur ce qui existe (Rival, objets, lueurs). Marche en **solo** dès le départ. |
| Contre | La coop reste « deux solos côte à côte » (seuls l'idée 8 et la Traque la touchent). |
| Coût | **M à L** au total, livrable en 3 paliers. |

### Direction B. « Deux voix, un registre » (la coop comme identité)

| Contenu | Idées 8, 6, 7, 5, puis 1 (option A) |
|---|---|
| Promesse | Un duo **vit** des moments qui n'existent pas en solo : voir des choses différentes, se disputer une porte, se sacrifier. Le **Grand Livre** raconte la run. |
| Pour | **Tout est original** (idées ★ 6 et 7). Aligne le jeu sur son pilier 1. Un argument fort pour un trailer : « le seul auto-battler où on se **parle** vraiment ». |
| Contre | Dépend du **réseau** (#025, non choisi) et du **duo équilibré** (aujourd'hui 16,5 % de victoires). **En solo**, ces idées se dégradent. Beaucoup de textes. |
| Coût | **M à L**. Bloqué par le réseau pour être **testé en vrai**. |

### Direction C. « La mémoire du manoir » (Rival, méta, histoire)

| Contenu | Idées 10, 11, 9, puis 4 (avec 5) |
|---|---|
| Promesse | Le manoir **se souvient** : ce que tu vends revient, ta dernière équipe t'attend, le domaine se remet en état. La run devient un **chapitre**. |
| Pour | Rejouabilité et attachement les plus forts ; exploite l'atout le plus original (le Rival) ; ton doux-amer. |
| Contre | Beaucoup de **systèmes** (profil, fantômes, domaine) et un **risque d'équilibre** (spirales). Le domaine est une **tranche de jeu à part**. |
| Coût | **M** (10, 11) puis **L** (4, 5). |

### Recommandation d'ordre de réalisation

Principe : **le plus fun pour le coût le plus bas, en gardant chaque pas testable seul** (skill `prototype-fast` : une question par pas, un bot pour trancher).

| Étape | Contenu | Coût | Pourquoi dans cet ordre | Question que le pas tranche |
|---|---|---|---|---|
| **1** | **Deux portes** (idée 1 option A) **+ choix du plan du Rival** (idée 2) **+ vote et veto en duo** (idée 8) | **S à M** | C'est la **plus petite** chose qui crée un vrai choix entre deux combats. Pas de nouvel écran de carte : une fenêtre à deux boutons. Rival et plan de run **inchangés**, courbe de puissance **conservée** (les deux variantes sont déjà calibrées). | « Choisir son adversaire rend-il la préparation plus intéressante ? » (playtest et taux de victoire du bot **par porte**) |
| **2** | **Les Revenants** (idée 10) | M | Grosse **surprise** émotionnelle pour un coût modéré (le Rival a déjà un pool et un sélecteur). Résout la vente gratuite. **Marche en solo et en duo.** | « Vendre devient-il un acte ? » (taux de ventes avant/après, spirale de défaite) |
| **3** | **Les salles d'entrée** (idée 3, option C), **4 à 6 salles sûres** d'abord | M | Ajoute la **surprise** et le **pari**. Se bâtit sur l'étape 1 (les portes existent déjà). Garde 22 rounds. | « Les salles créent-elles des histoires ? » (retours des playtests) |
| **4** | **Le Fantôme du duo** (idée 11) **+ la Traque** (idée 9) | M | **Rejouabilité** sans méta lourde ; le Rival devient un **personnage**. | « Retrouver son ancienne équipe donne-t-il envie de relancer ? » |
| **5** | **Deux regards** (idée 6) **et le Grand Livre des Dettes** (idée 7) | M + M | Les deux mécaniques ★ **de la coop** : à faire quand le **réseau** et un duo équilibré existent (sinon on ne peut pas les tester). | « Le duo se parle-t-il ? » (session de playtest à deux) |
| **6** | **Le Livre du duo** (idée 5) puis **le Domaine** (idée 4) | M puis **L** | Méta lourde, à faire **quand le jeu a déjà du fun** : un domaine à restaurer n'est motivant que si le run l'est. | « Y a-t-il envie de revenir ? » |

**Remarque sur le réseau et le duo.** Les étapes 1 à 4 se jouent **en solo** et marchent **en duo local** (le moteur duo existe). Les étapes 5 et 6 ont besoin de #025 (réseau) et d'un duo à 40 à 70 % de victoires. **Je recommande donc de ne pas lancer la Direction B avant** : une mécanique coop non testable à deux est un pari à l'aveugle.

**Ce que la recommandation évite.** Un domaine de gestion trop tôt (le piège classique : méta riche, run pauvre) ; une carte en graphe complète (option B) avant d'avoir validé que **choisir** plaît ; des salles nombreuses avant le catalogue minimal.

---

## 6. Risques de design transversaux

| Risque | Parade |
|---|---|
| **Courbe de puissance** : deux portes avec des forces inégales → une porte « évidente » | Les deux variantes du Rival sont calibrées au même **ratio** (±0,05) ; le bot mesure le taux de victoire **par porte** (règle ajoutée à `run-long.md` §6) |
| **Pilier 5 (« pas de hasard caché »)** | Toute salle montre **son effet et sa contrepartie avant d'entrer** ; la surprise est sur l'**opportunité** |
| **Sauvegarde et reprise** | La carte vient de la graine ; seuls `ChooseDoor`, `Offer`, etc. sont des commandes. La sauvegarde **v5** (Rival) doit être étendue (v6 : carte et dettes) |
| **Duo à 16,5 %** | Ne pas ajouter de contenu au duo tant qu'il n'est pas équilibré ; commencer par les idées qui **aident** le duo (portes, veto, dettes) |
| **Périmètre** (le projet vise PC puis mobile) | Étapes 1 et 2 sans nouvel écran lourd ; carte graphe et domaine en tranche à part, jamais en même temps |
| **Lisibilité mobile** | Une porte = une carte avec 3 icônes (adversaire, salle, récompense) ; textes de 56 caractères au plus (`rival.md` §4.4) |
| **Spirales de défaite** (Revenants, Traque) | Le Rival **paie** ces ajouts sur son budget ; plafond et simulation sur 200 graines |

---

## 7. Questions pour Woody

1. **La carte.** Préfères-tu **A** (deux portes par round, sans graphe), **C** (porte + salle d'entrée, recommandée) ou **B** (un vrai graphe d'étage à la Slay the Spire) ? Peux-tu accepter qu'on **livre A puis C**, et qu'on **laisse B pour plus tard** ?
2. **Rôle du Rival.** Es-tu d'accord pour que le joueur **choisisse son adversaire** (idée 2) ? Cela change l'esprit du « Rival qui nous attend » en « Rival qui nous **laisse choisir** ».
3. **Revenants.** Une unité vendue qui revient contre toi (idée 10) : **excitant ou punitif** ? Peut-on l'essayer en **option** (comme le Rival est une option de moteur) ?
4. **Coop.** Lequel des deux gestes te parle le plus : **Deux regards** (information séparée, il faut se parler) ou **le Grand Livre des Dettes** (sacrifier pour l'autre, avec mémoire) ? Faut-il que le **solo** garde une version de chacun (compagnon, brume) ?
5. **Domaine.** Veux-tu un **domaine** de gestion (idée 4) ou préfères-tu une méta plus légère (**Fantôme + Livre du duo**, idées 11 et 5) ? Accepte-tu le principe « **options sous plafond de capacité** » plutôt que de la puissance permanente ? (Cela confirme ou modifie Q7 du GDD.)
6. **Ton.** Les salles à malus (piège, cabinet de curiosités) te conviennent-elles tant que le **malus est toujours annoncé** ? Le doux-amer (fantôme égaré, revenants) correspond-il à ce que tu veux ?
7. **Priorité.** Faut-il **attendre le réseau (#025)** et le duo équilibré avant de toucher aux idées 6 et 7, ou veux-tu **un prototype local à deux** (deux fenêtres, même machine) pour les tester plus tôt ?
8. **Durée de run.** Les salles ajoutent environ **20 à 30 secondes** par round. Acceptes-tu que la run passe de **40 à 45 minutes**, ou faut-il que chaque salle **remplace** un moment de boutique ?
9. **Lore.** Le **Grand Livre** des Haukke et les **portraits** (Orélie, Varimas) demandent un petit passage du `narrative-designer` : faut-il l'ouvrir maintenant (l'ancien `docs/NARRATIVE.md` décrit encore trois pistes qui ne sont pas celle du jeu) ?

---

## 8. Suite possible (si Woody valide)

À créer par le `producer` dans `TASKS.md` après réponse (aucune tâche créée ici) :
- `balance-designer` : tableau de forces **par porte** (deux variantes par round), règle de plafond de l'idée 4, budgets du Rival pour les Revenants et la Traque.
- `narrative-designer` : plaques de portes, textes de salles (≤ 56 caractères), lore du Grand Livre, nom du fantôme.
- `gameplay-programmer` / Codex : commande `ChooseDoor`, composition de la variante du Rival, file de revenants, instantané d'équipe pour le fantôme, sauvegarde v6.
- `ui-developer` : fenêtre « deux portes » (3 icônes par porte), écran du Grand Livre.
- `qa-tester` : plan de playtest pour les trois questions de l'étape 1 (choix d'adversaire, vente, salles).

## 9. Maquette de la carte (option B)

Auteur : `art-director`. Créée le 2026-12-13. Statut : **maquette pour décision de Woody**, aucun code touché.
Fichiers dans `docs/sources/art/carte-manoir/` : [maquette fixe 1280×720](../sources/art/carte-manoir/carte-manoir-acte1.png), [animation des déplacements](../sources/art/carte-manoir/carte-manoir-deplacements.gif) (GIF, 7,5 s, 15 images par seconde ; le [MP4](../sources/art/carte-manoir/carte-manoir-deplacements.mp4) est identique et plus léger).

**Ce que montre la maquette.** L'acte 1 (le Salon) vu comme le **plan d'un étage du manoir**, de dessus, tracé sur un parchemin : 14 salles reliées par des couloirs, 7 colonnes (une colonne par round, de « Round 1 » à « Round 7 »). Le chemin parcouru est doré, les deux salles accessibles brillent (halo qui pulse, couloir doré), les salles futures sont estompées, les salles devenues inatteignables le sont davantage. Le groupe est un pion (trois portraits de héros sur un socle d'or). Au survol d'une salle, une **plaque parchemin** donne son nom, son effet, sa contrepartie, une étiquette de type (mot, jamais la couleur seule) et le **plan du Rival** qui l'occupe (« La Nuée », « Les Restants », avec trois silhouettes). Le bouton « Entrer » confirme, et un fil d'Ariane rappelle le chemin. Dans l'animation, le pion suit le couloir, la salle s'ouvre (flash, icône qui grossit), puis la plaque se déroule, trois fois de suite.

**Écart à la demande : 7 colonnes, pas 4 ou 5.** Les 7 rounds de l'acte sont des étapes distinctes (les rounds 6 et 7 sont des rendez-vous écrits : Ysold, Varimas) : une étape = une colonne. Avec 4 ou 5 colonnes, il faudrait fusionner des rounds. Si Woody préfère une carte plus courte, on peut grouper les rounds 1-2 et 6-7 sans toucher aux règles ci-dessous.

### Règles de génération du graphe (proposition)
- **Colonnes et largeur.** Une colonne = un round de l'acte. Nombre de salles par colonne, pour l'acte 1 : **1 · 2 · 3 · 3 · 3 · 1 · 1** (14 salles). La colonne 1 (départ) et les deux dernières (rendez-vous écrits : élite Ysold au round 6, mini-boss Varimas au round 7) n'ont **qu'une porte**. Largeur maximale : 3 portes.
- **Arêtes.** Chaque salle a **au moins une entrée et une sortie** ; elle se relie à **une ou deux salles voisines** de la colonne suivante (rangs adjacents), donc **aucun couloir ne se croise**. Toutes les voies **convergent** sur le round 6, puis sur le mini-boss : on choisit son chemin, jamais d'impasse.
- **Un round = un combat.** Chaque salle est un round : 7 combats quel que soit le chemin, donc **la courbe de puissance et la durée ne changent pas**. Le type de la salle (armes, autel, etc.) est la salle d'entrée de l'idée 3 : elle modifie le combat ou la boutique. Une porte « combat » n'a pas de salle.
- **Salles sûres garanties.** Toute colonne de 2 portes ou plus contient **au moins une salle sûre** (combat simple, salle d'armes ou colporteur). Un **chemin de salles sûres** existe toujours du départ au rendez-vous (vérifié à la génération par `check_graph()` : ici Hall, Salle d'armes, Salle à manger, Office, Galerie, Boudoir ; sinon on remplace une porte à risque). Jamais deux portes à malus de suite sur la seule voie sûre.
- **Calendrier.** Colonne 2 : une salle sûre et un combat, **aucun malus** (apprentissage, avant le round 4). Salles à contrepartie (autel, échecs, chambre froide, fantôme) **à partir de la colonne 4** dans cet exemple (colonne 3 au plus tôt). **Pic de choix** : trois portes en colonnes 3 à 5, la dernière juste avant l'élite. Au plus **une salle spéciale de chaque type par colonne**, jamais deux salles à pari ou à échange côte à côte.
- **Plan du Rival par porte.** Chaque porte annonce l'un des deux plans de l'acte (La Nuée, Les Restants), au ratio de force proche (idée 2). Les rendez-vous des rounds 6 et 7 sont écrits.
- **Déterminisme.** La carte est tirée **une fois, au début de l'acte**, avec un flux de graine dédié (`map/act-{A}`), puis rangée dans l'état de la run. Le joueur envoie une commande `ChooseDoor(nodeId)` ; la sauvegarde ne garde que la graine et les choix. En coop, les deux joueurs voient le même graphe ; qui décide de la porte relève de l'idée 8 (vote et veto).

### Intégration à l'interface
- **Écran plein écran entre deux combats** : après l'écran de résultat du round, avant la préparation du suivant. Il remplace le plateau pendant quelques secondes, puis un fondu rapide mène à la préparation. Les rounds 6 et 7 (une seule porte) ne montrent que l'animation du déplacement.
- **Même cadre que la refonte** (`ui-refonte.md`) : cadre bois et or, couche d'art 640×360 agrandie ×2 (1 pixel d'art = 2 px écran), textes en 16, 24 et 32 px, numéros de round en 24 px (la police rend mal le 5 à 16 px). Voile et Lueurs restent en haut à droite.
- **Interaction** : survol (PC) ou premier appui (mobile) = plaque ancrée à la salle, sans recouvrir la salle visée ; clic sur la salle ou « Entrer » = `ChooseDoor`. Le bouton « Entrer » est grisé tant qu'aucune porte n'est choisie. Les états ne reposent pas sur la couleur seule : halo et couloir doré (accessible), coche (déjà visitée), icône propre à chaque type, mot dans la plaque.
- **Mobile** : à l'échelle ×2 de `ui-refonte.md` §5.4, 7 colonnes ne tiennent pas ; la carte défile horizontalement et montre **4 colonnes centrées sur le groupe**, les salles agrandies. À valider avant toute réalisation.
- **Coût et risque** : option B = L (`UI de carte`, génération déterministe, validation des chemins). À décider : B directement, ou C d'abord (salle avant le combat, sans carte) avec cette carte comme évolution.

### Réalisation et reproduction
Le **fond** (plan de manoir sur parchemin) vient de `route_media.py` (route locale Codex `image_gen`, 1 prise sur 3 : `out/prise-1/generated.png`, prompt dans `prompts/plan-parchemin-v1.txt`), réduit à 640×360 et 16 couleurs par `hibit_plate.py` (`fond-plan.png`). Salles, couloirs, huit icônes dessinées en primitives, pion, plaque, halos et animation sont composés en PIL ; la plaque réutilise les têtes des sprites du jeu et le sprite de Varimas. Les textes des salles et des plans sont **provisoires** (à relire avec le `narrative-designer`). Régénérer : `py -3 carte_maquette.py` (image fixe) puis `py -3 carte_anim.py` (images, puis ffmpeg : MP4 `libx264 -pix_fmt yuv420p -crf 14`, GIF `palettegen` + `paletteuse=dither=none`).
