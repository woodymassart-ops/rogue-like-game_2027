# GDD — Document de game design

Tenu par l'agent `game-designer`. Version **v1** du 2026-12-12 (tâche #011).
Statut : **proposition**. Woody tranche ; chaque décision retenue ira dans `docs/DECISIONS.md`.

Conventions de ce document :
- **« À équilibrer »** : ordre de grandeur indicatif. Le chiffre final revient au `balance-designer` (`docs/BALANCE.md`).
- **« Nom provisoire »** : nom inventé ici, à valider par le `narrative-designer` et Woody.
- Les règles disent **quoi** et **pourquoi** (l'intention). Elles ne disent pas comment les programmer.

---

## 0. Rappel des décisions déjà prises (non négociables dans ce GDD)

| Sujet | Décision (Woody) |
|---|---|
| Nom du jeu | **Dernier Rempart** (choisi le 16/12/2026, d’après l’Ordre du Dernier Rempart). Le nom du projet Unity et de l’exécutable reste « Rogue Like Game » pour l’instant. |
| Genre | Auto-battler roguelike **coopératif au tour par tour** (esprit The Bazaar / Teamfight Tactics) |
| Art | 2D pixel art « **Épopée 16 bits** », unités 32×32, boss 64×64 |
| Plateformes | PC Windows, puis Android / iOS |
| Univers | Les JDR de Woody : **le Silence**, **l'Église du Silence**, **le Labyrinthe**, races et éléments du **système D100**, compétences **Attaque / Spécial / Ultime** avec mana |
| Touche FF10 | **Esprit seulement** : calamité cyclique, religion qui ment, pèlerinage, lueurs d'âmes, légendes libérées, ton doux-amer, frise d'initiative visible. Aucun nom ni élément de FFX, FFXIV, Tolkien ou Warcraft |
| Combat | **Hybride à 2 rangs** : avant (tanks, corps à corps) / arrière (mages, archers, soutiens) |
| Coop | **Duo uniquement**, plateau commun |
| Durée d'une run | **45 à 60 min** (~20 rounds et plus) → sauvegarde et reprise en cours de run obligatoires |
| Technique | Logique déterministe à **graine partagée** ; en coop on n'échange que les **actions des joueurs** (commandes) |

**Conséquence pour tout le GDD** : chaque choix d'un joueur est une **commande** (acheter, placer, relancer…). Le combat n'a aucune commande : il se déduit entièrement de l'état du plateau et de la graine. Le hasard (boutique, butin, éventuels coups critiques) vient **toujours** du générateur à graine de la run, jamais d'un tirage local caché. Relancer le jeu ne change donc jamais une boutique ou un combat.

---

## 1. Pitch et piliers

### En une phrase
**Deux héros que tout oppose traversent ensemble les trois actes du Manoir des Haukke, en recrutant des compagnons pour empêcher l'Église du Silence de déchirer le voile qui protège le monde.**

### En un paragraphe
Le Silence revient. Comme à chaque cycle, il éteint les villages, les voix et les couleurs, et l'Église du Silence prêche qu'il faut l'accepter comme une pénitence. Les héros savent que c'est un mensonge : l'Église **provoque** les calamités et invoque d'anciennes légendes pour faire tomber le voile. La piste mène au Manoir des Haukke. Entre deux combats, la boutique permet de dépenser les **lueurs d'éther** récoltées sur les vaincus : recruter des nains, des gobelins, des wombrats, les placer à l'avant ou à l'arrière, assembler des synergies d'éléments et de races. Puis on regarde le combat se jouer seul, la frise d'initiative sous les yeux. Une run est une expédition de 45 à 60 minutes, seul ou à deux sur le même plateau, qui se termine par une victoire chèrement payée… ou par le Silence.

### Piliers
| # | Pilier | Ce que ça veut dire concrètement |
|---|---|---|
| 1 | **Deux voix contre le Silence** | La coop est le cœur, pas une option : plateau commun, synergies comptées sur tout le plateau, une vie partagée. En solo, le joueur garde le même plateau avec un seul héros. |
| 2 | **Préparer, puis regarder** | Toute la décision est dans la phase de préparation. Le combat est automatique mais **lisible** : 2 rangs, frise d'initiative, Ultimes annoncés. On doit comprendre pourquoi on a gagné ou perdu. |
| 3 | **Une expédition, pas une partie** | La run est longue et racontée : exploration du Manoir, rencontres et gardiens. Elle se met en pause et se reprend sans perte. |
| 4 | **Le monde de Woody, en doux-amer** | Personnages attachants et drôles (Peikko, Thierry), monde magnifique qui s'éteint, vérité qui se dévoile au fil des runs. |
| 5 | **Pas de hasard caché** | Tout ce qui est aléatoire est tiré de la graine de la run et visible. Même graine + mêmes actions = même résultat, en solo comme en coop. |

---

## 2. Univers en bref

### Le Silence
Une calamité **cyclique**. Quand il passe, le son s'éteint d'abord, puis les couleurs, puis les âmes : il laisse derrière lui la **Terre morte**. Le monde a appris à vivre avec, comme avec une mauvaise saison. Personne ne se souvient de l'avoir vu vaincu.
En réalité, le Silence est ce qui suinte du **Chaos** quand le **voile** qui protège le monde s'amincit.

### L'Église du Silence
La religion dominante. Elle enseigne que le Silence est une **pénitence méritée** et qu'il faut se taire, prier et payer la dîme pour qu'il passe vite.
La vérité (découverte au fil des runs) : l'Église **reproduit des calamités par la magie occulte** (JDR 2017) et, dans le plus grand secret, **invoque des légendes** — d'anciennes créatures-mythes — pour déchirer le voile et faire entrer son dieu. Elle garde ainsi son pouvoir : un peuple qui a peur est un peuple qui obéit. Ses agents : alchimistes, prêtres en robes rouges, squelettes guerriers, machines à slimes, cultistes infiltrés dans la noblesse.

### L'éther et les lueurs
L'**éther** est le sang d'un ancien être, **Iglios**. Quand une créature tombe, son âme s'échappe en **lueurs d'éther** qu'on peut récolter. C'est la monnaie de la run, et c'est aussi ce que l'Église dérobe pour ses rituels.

### Le Manoir des Haukke

Les héros explorent trois étages du Manoir. Ils choisissent leur chemin jusqu’au duc, entre combats, rencontres et haltes.

### Les « Restants »
Des morts qui refusent de partir, retenus par un regret (comme le drakéide réveillé de sa stase). Ils peuplent le Manoir : ennemis, alliés recrutables, ou boss.

### Pourquoi les deux héros s'allient
**Décision de Woody (2026-12-12)** : les héros sont membres de **l'Ordre du Dernier Rempart**, fondé pour combattre les cultes, et l'Ordre les envoie **en mission ensemble** dans le Labyrinthe. (La proposition « la porte ne s'ouvre qu'à deux voix » n'a pas été retenue.)
- Chaque duo de héros a une raison personnelle d'y aller (voir tableau). Les duos sont pensés pour le contraste, source d'humour et d'émotion : le noble et l'ancien esclave, le bavard et le silencieux…
- En **solo**, le héros est accompagné d'un compagnon non joueur qui « prête sa voix » (simple texte d'ambiance, sans mécanique supplémentaire au prototype).

| Héros candidat | Origine (JDR de Woody) | Pourquoi il entre dans le Labyrinthe |
|---|---|---|
| **Aurun Steinhart** | Noble de Drakeron, cheveux argentés, don familial : **lier son essence vitale aux objets pour les animer** | Le culte a frappé le palais de son ami le prince Primas ; il veut comprendre qui manipule le royaume |
| **Peikko** (« Peko Peko ») | Hobgobelin bricoleur, ancien esclave d'atelier, apprenti de Gromvir ; ses **tourelles explosent** | Son maître Gromvir est un Ancien du Labyrinthe ; il veut terminer ce que Gromvir a commencé |
| **Nox** (Rizmo Noteek) | Gobelin assassin des bas-fonds, élément Néant, **voix intérieure**, portails | Celle qui l'a torturé servait l'Église ; sa voix intérieure le pousse à la retrouver |
| **Raider Brok** | Nain guerrier de la Terre, bon vivant et naïf | On lui a dit qu'il y avait une taverne au milieu. Il n'a pas posé d'autre question |
| **Thierry** | **Wombrat** lancier, jovial, paresseux mais téméraire | Son village est frappé d'un mal inconnu : le Silence |
| **Dagslys et Dorchadas** | Deux frères : l'un blanc, bavard, « élu » de la lumière ; l'autre noir, silencieux, ombre | Le frère silencieux résiste au Silence mieux que quiconque ; l'Église veut s'en servir |

Duo de référence (prototype puis coop) : **Aurun Steinhart + Peikko** — le noble qui anime les objets et le bricoleur qui les fabrique.

> ⚠️ **Exclus** : les fiches écrites par les joueurs de Woody — **Ekmeth, Belomir Dragnof, Kjariel, Mithrandir** — ne sont pas utilisées (et Mithrandir est un nom de Tolkien). **Kelemis** est écarté tant qu'il est de race « Maiar » (Tolkien) ; il pourrait revenir avec une autre race. Le monde « où il ne fait plus jamais nuit » et tout ce qui rappelle FFXIV est laissé de côté.

---

## 3. Boucle de jeu

### 3.1 Une expédition

Les 22 rounds se répartissent en trois actes fixes. La graine détermine les itinéraires et les rencontres. Le plan montre les types de salles de tout l’étage. Seuls les Mystères portent un point d’interrogation. Le détail des adversaires et du terrain se dévoile à l’approche.

### 3.2 Un round

| Phase | Ce qui se passe | Qui agit |
|---|---|---|
| **1. Préparation** | Revenu de lueurs → boutique (acheter, vendre, relancer, verrouiller) → placer ou déplacer les unités sur les 2 rangs → équiper des objets → **aperçu de l'ennemi** (composition visible, rangs compris) → bouton **Prêt**. | Les joueurs (commandes). |
| **2. Combat automatique** | Les deux camps s'affrontent selon la frise d'initiative, jusqu'à la fin du combat. Aucune intervention possible. Accélérable (×1, ×2, ×4) et passable. | Personne : simulation pure. |
| **3. Récompenses** | Résultat → perte de Voile éventuelle → lueurs gagnées (victoire, lueurs des vaincus, série) → butin éventuel (choix d'objet après une élite ou un gardien). Pas d'expérience pour les unités (voir §5.4). | Affichage ; un choix de butin = une commande. |

**Pourquoi l'ennemi est visible avant le combat** : dans un auto-battler à plateau commun, la décision intéressante est « comment je contre ce que je vois ». C'est aussi plus juste en coop (les deux joueurs voient la même chose) et cohérent avec « pas de hasard caché ».

### 3.3 Méta-progression

Au Domaine Steinhart, les Archives permettent de développer les bâtiments et l’arbre des héros. La progression débloque des choix et augmente les PV du groupe, jusqu’à +15 % au total. Les deux premiers héros disponibles sont Aurun Steinhart et Fab.

### 3.4 Dévoilement progressif (mode Découverte)

Pour éviter de submerger un joueur lors de ses toutes premières parties, une option **Découverte** allège l'**Acte 1** (rounds 1 à 7) tout en restant 100 % déterministe et désactivée par défaut côté moteur (aucun impact sur les simulations, empreintes ou parties confirmées) :

| Aspect | Comportement en mode Découverte | Retour à la normale |
|---|---|---|
| **Activation automatique** | En **solo** uniquement, pour les **2 premières parties** réglées du profil tant que la **Menace est à 0**. | Coupée automatiquement dès la 3e partie, dès que la Menace passe au-dessus de 0, ou manuellement via la case à cocher (écran de Menace du Portail et menu Options en partie). Toujours désactivée en **duo** (local ou en ligne) et sur la graine du jour. |
| **Boutique (Acte 1)** | Rotation déterministe (au plus 6 recrues par coût) restreinte à **4 familles lisibles** : **Terre**, **Céleste** (liée à Aurun Steinhart), **Néant** et **Peuple gobelin**. | À partir de l'**Acte 2** (round 8), la boutique puise parmi les 32 recrues de l’expédition, toutes familles confondues, selon les Serments accomplis. |
| **Cases de terrain (Acte 1)** | Uniquement **2 terrains simples et positifs** : **Autel** (+20 % dégâts directs) et **Source** (régénération de 2 PV par action). | À partir de l'**Acte 2** (round 8), les 7 types de terrain habituels reprennent leur tirage normal. |
| **Bandeaux « Nouveau »** | Un bandeau court (étiquette « Nouveau » + une phrase en français, bouton « OK » et fermeture automatique) s'affiche à la **première apparition** de chaque système : **Combinaison d'éléments**, **Case de terrain**, **Effet sur la durée** et **Ultime**. | Chaque sujet vu est mémorisé dans le profil méta (`CampProfile`) pour ne plus jamais revenir. |

---

## 4. Combat

### 4.1 Le plateau : 2 rangs
- Chaque camp a un **rang avant** et un **rang arrière**, de N colonnes. Ordre de grandeur (à équilibrer) : **4 colonnes en solo**, **6 colonnes en duo** (3 par joueur, voir §7).
- Le joueur place librement ses unités sur ses cases. Chaque unité a un **rang préféré** (indiqué sur sa fiche) : placée ailleurs, elle fonctionne mais moins bien (exemple : un archer au rang avant subit une pénalité). *Pourquoi* : garder la liberté tout en rendant le choix lisible.
- Le nombre d'unités sur le plateau est limité par le **rang** (§6.3).

### 4.2 Ciblage (règles fixes, sans hasard)
| Type d'attaque | Qui elle vise |
|---|---|
| **Corps à corps** | Le rang avant ennemi, en priorité la colonne en face, puis la plus proche. Si le rang avant est vide, le rang arrière. |
| **À distance** (archers, mages) | N'importe quel rang. Par défaut : la cible en face, au rang avant. Certaines compétences précisent (« l'ennemi le plus faible », « le rang arrière »). |
| **Assassin** (souvent Néant) | Le **rang arrière** en priorité (portails, sauts). |
| **Zone** | Une colonne, un rang entier, ou une case et ses voisines. |
| **Soutien** | L'allié le plus blessé, ou un rang allié. |

En cas d'égalité entre deux cibles possibles : ordre **fixe et affiché** (colonne la plus proche, puis la plus à gauche). *Pourquoi* : un joueur doit pouvoir prédire qui sera frappé, et la simulation reste identique sur les deux machines.

### 4.3 La frise d'initiative
- Chaque unité a une **Vitesse**. Après chaque action, une unité attend un délai qui dépend de sa vitesse et de l'action faite (une Ultime coûte plus de temps qu'une attaque). L'unité dont l'attente est la plus courte agit ensuite.
- La **frise** en haut de l'écran montre les **six prochaines actions** (portraits alliés et ennemis). Elle se met à jour quand un effet modifie la vitesse (ralentissement, hâte, étourdissement).
- Égalité parfaite : ordre fixe (alternance des camps, puis position sur le plateau).
- *Pourquoi* : on voit venir le danger (« l'Ultime du boss arrive dans 2 actions ») ; c'est le spectacle du combat et l'héritage « tour par tour » du D100.

### 4.4 Compétences, mana et Ultime (système D100)
Chaque unité possède trois compétences :

| Compétence | Quand | Coût | Rôle |
|---|---|---|---|
| **Attaque** | À chacun de ses tours (action normale) | Aucun ; **rapporte** du mana | Le coup de base, propre à l'unité (frappe, tir, sort) |
| **Spécial** | **Automatiquement**, sur une condition propre à l'unité (« la première fois sous la moitié de ses PV », « quand un allié voisin est ciblé ») | Une **part** de la jauge de mana | Réaction : bouclier, esquive, provocation, soin d'urgence |
| **Ultime** | Dès que la jauge de mana est **pleine**, à son prochain tour, à la place de l'Attaque | **Toute** la jauge | Le moment fort : grosse attaque, invocation, retournement |

- Le mana monte **en agissant** et **en recevant des coups** (à équilibrer). Certaines unités commencent le combat avec du mana.
- **Tension voulue** : déclencher le Spécial retarde l'Ultime. Une unité qui se protège frappe fort moins souvent.
- **Option à tester au prototype** (Q6) : une **posture** par unité, réglée pendant la préparation, inspirée de la « position de base » du D100 — *Offensive* (le Spécial ne se déclenche jamais, Ultime plus tôt) ou *Défensive* (Spécial autorisé). C'est un levier de décision simple dans un combat automatique.
- L'Ultime est annoncé : la frise marque l'icône de l'unité quand sa jauge est pleine.

### 4.5 Éléments
Chaque unité a **un élément** (comme chaque personnage du D100). Éléments du D100 : Terre, Néant, Abyssal, Céleste, Cristallisation, Destruction, Gravité, Poison, Nature, Flamme.
- **Au prototype**, les éléments déterminent les synergies et les combinaisons d’Ultimes (§5.2) : pas de table de forces et de faiblesses.
- *Pourquoi* : une table « pierre-feuille-ciseaux » à 10 éléments est illisible et punit la composition au lieu de la récompenser. Une version légère (« résonance » : un élément inflige un petit bonus contre un autre) pourra être testée plus tard (Q5).
- Les ennemis ont aussi des éléments, ce qui permet des règles de monde (« dans ce monde, la Flamme est affaiblie »).

### 4.6 Fin du combat
- Un camp gagne quand **toutes les unités adverses** sont hors de combat. Les invocations ne comptent pas pour la victoire.
- **Limite de durée** : au-delà d'un certain nombre d'actions (à équilibrer), **le Silence tombe** : tous les combattants perdent des PV à chaque action, de plus en plus. Si les deux camps ont encore des unités à la limite absolue, le combat est une **défaite atténuée** pour les joueurs.
- *Pourquoi* : pas de combat infini entre deux murs de tanks ; le thème (le Silence qui étouffe tout) explique la règle.
- Les unités tombées **reviennent** au round suivant. On ne perd jamais définitivement une unité en combat.

### 4.7 Défaite d'un round
| Résultat | Conséquence |
|---|---|
| **Victoire** | Aucune perte de Voile ; lueurs de victoire ; série de victoires prolongée. |
| **Défaite** | Le **Voile** (vie partagée, ~20 à 30 points, à équilibrer) perd une valeur de base **+ un supplément par ennemi encore debout** (pondéré par sa puissance). Les lueurs de base sont quand même versées (le joueur qui perd doit pouvoir se relever). |
| **Défaite atténuée** (limite de durée) | Perte de Voile réduite. |
| **Défaite contre un gardien** | Perte lourde, puis **nouvelle tentative** au round suivant (le gardien revient intact). On ne passe pas au monde suivant sans l'avoir vaincu. Recommandation, voir Q8. |
| **Voile à zéro** | Fin de la run. |

La perte augmente avec l'avancée de la run (une défaite au monde 3 coûte plus qu'au monde 1). *Pourquoi* : les premières erreurs sont pardonnées, la fin de run reste tendue.

---

## 5. Unités

### 5.1 Héros et unités recrutées
| | **Héros** | **Unités recrutées** |
|---|---|---|
| Nombre | **Un par joueur**, choisi au début de la run | Achetées à la boutique, selon la place sur le plateau |
| Sur le plateau ? | **Oui** (recommandé, Q1) : il occupe une case et combat. Il ne compte pas dans la limite d'unités | Oui |
| Vente | Impossible | Possible (remboursement partiel) |
| Progression | Arbre au Domaine et améliorations en expédition | Fusion (§5.4) |
| Compétences | Le héros combat automatiquement | Attaque, Spécial et Ultime selon la fiche |

### 5.2 Synergies

Les familles se composent sur l’ensemble du plateau allié. Les paliers, les exceptions et les dix combinaisons élémentaires figurent dans [BALANCE §3](BALANCE.md#3-familles-et-combinaisons).

### 5.3 Rareté et coût

Le Portail fixe la graine avant le départ. « Cette expédition » indique les dix familles et les noms des épiques et légendaires. La même fiche, complétée par les trois autres raretés, se consulte dans le menu en préparation.

Le socle de 20 recrues garde au moins deux membres de chaque famille et les cinq raretés. La graine ajoute 12 recrues. Les dix familles doivent chacune compter quatre recrues distinctes, sans héros ni pierre. Les Prismatiques et le Dormeur sont des mécaniques spéciales. Une légendaire et deux épiques sont garanties. Le minimum passe à trois épiques dès que le catalogue en propose quatre, pour garder une variation. Le Rival a ses propres monstres. Ses Revenants viennent des recrues cédées pendant la partie.

Au Portail, le héros sélectionné dans le profil sert de favori. La graine propose jusqu’à deux autres héros débloqués. Le duo local partage ces choix et doit retenir deux titulaires différents. Le salon invité conserve le choix libre car la graine arrive après la sélection. L’hôte voit un aperçu provisoire. Le défi du jour utilise la graine UTC du Portail. Comme une recrue titulaire sort du catalogue, un changement de héros peut modifier le tirage, y compris en défi. Les deux pairs ayant les mêmes titulaires obtiennent le même roster.

Les 37 recrues coûtent de 1 à 5 lueurs, de commune à légendaire. Dès le round 8, deux communes identiques du même niveau suffisent pour fusionner.

### 5.4 Niveaux et fusion
- En règle générale, trois exemplaires identiques du même niveau fusionnent automatiquement. L’exception des communes au §5.3 vaut aux deux niveaux.
- La fusion conserve les objets (dans la limite des emplacements) et améliore les trois compétences, pas seulement les statistiques.
- Pas d'expérience par combat pour les unités : *pourquoi* — la fusion suffit comme progression, et l'expérience compliquerait la vente et la cession en coop.
- En coop, on ne fusionne **que ses propres unités** ; on peut **céder** une unité à son allié (§7) pour l'aider à compléter une fusion.

---

## 6. Économie

### 6.1 La monnaie : les lueurs d'éther
| Source | Intention |
|---|---|
| **Revenu de base** à chaque round, en hausse lente au fil de la run | Garantit qu'on peut toujours jouer |
| **Lueurs des vaincus** : chaque ennemi tombé laisse une petite lueur | Lien direct avec le thème ; récompense les victoires nettes |
| **Bonus de victoire** | Gagner doit rapporter |
| **Bonus de série** (victoires ou défaites consécutives) | Les deux stratégies existent : rester fort, ou se renforcer en encaissant |
| **Intérêts** : bonus par tranche de lueurs épargnées, **plafonné** | Décision classique « dépenser maintenant ou investir » ; recommandé, version légère |
| **Vente** d'une unité | Remboursement partiel (une ★★ rapporte plus) |

### 6.2 La boutique

Achats, ventes, relance et verrouillage se font en préparation. Le banc et la malle ont chacun six places.

### 6.3 Rang

Le rang et l’acte modifient la répartition des raretés. Voir [le tableau de la boutique](BALANCE.md#42-boutique).

### 6.4 Objets (« reliques »)
- Obtenus après les élites, les gardiens et certains événements (choix de 1 parmi 3). Pas en boutique au prototype.
- Une unité porte jusqu'à **3 objets** (à équilibrer). Un objet donne un bonus de statistique et parfois un effet (« l'Ultime se déclenche aussi en fin de combat »).
- Un objet équipé peut être retiré ou déplacé pendant la préparation (pour garder la souplesse ; le coût éventuel est à équilibrer).
- Lien avec le monde : armes et artefacts des JDR (la lance *Razolnilas*, les sceaux de contrôle des nains, les orbes abyssales, les pierres d'énergie du culte).

---

## 7. Coop duo

### 7.1 Qui contrôle quoi
| Élément | Règle recommandée | Pourquoi |
|---|---|---|
| **Plateau** | Commun, **2 rangs**, partagé en **deux moitiés** (colonnes de gauche pour le joueur 1, de droite pour le joueur 2). Chaque joueur place ses unités dans sa moitié. | Lisible, pas de conflit de placement ; les moitiés se touchent au centre, donc les zones et les soins traversent. |
| **Unités** | Chaque unité appartient à un joueur (socle cyan ou orange, cf. `ART.md`). Seul son propriétaire la place, la vend, l'équipe. | Responsabilité claire. |
| **Héros** | Un par joueur, dans sa moitié. | Chacun a son identité. |
| **Synergies** | Comptées sur **tout le plateau** : 2 unités Terre du joueur 1 + 2 du joueur 2 = Terre (4). | C'est le cœur de la coop : se coordonner pour monter des synergies ensemble. |
| **Lueurs** | **Bourse séparée** pour chacun, avec la possibilité de **donner** des lueurs à l'allié. | Autonomie de chacun, entraide possible, pas de dispute sur une bourse commune. |
| **Boutique** | Une offre par joueur, tirée de la **réserve commune**. | Chacun fait ses achats ; la réserve partagée oblige à se répartir. |
| **Rang** | Un par joueur (taille de sa moitié). | Chacun décide de son rythme économique. |
| **Voile (vie)** | **Commun** aux deux joueurs. | On gagne et on perd ensemble. |
| **Objets** | Le butin est proposé à tour de rôle (ou un choix chacun) ; un objet peut être **donné** à l'allié. | Partage simple. |

### 7.2 Le relais (entraide)
Pendant la préparation, un joueur peut **céder** une unité de son banc à son allié (elle change de socle). Coût éventuel : aucun ou symbolique (à équilibrer). *Pourquoi* : « je t'ai trouvé ton troisième Raider » est un moment de coop fort.

### 7.3 Difficulté
Les ennemis sont adaptés au duo (plus nombreux ou plus forts, à équilibrer). Le duo doit être **plus amusant** que le solo, pas plus facile.

### 7.4 Communication
- **Signaux** (pings) en un clic : sur une unité de boutique (« je la prends », « je cherche ça »), sur une case (« mets-la ici »), sur une synergie (« on monte Néant ? »).
- **Indicateur Prêt** de chaque joueur ; le combat commence quand les deux sont prêts.
- **Minuteur de préparation** : désactivé en solo ; en duo, minuteur **souple** optionnel (choisi à la création de la partie) qui ne démarre que lorsqu'un joueur est prêt.
- Émotes simples. La voix passe par des outils externes (pas de chat vocal intégré).

### 7.5 Déconnexion et reprise
| Situation | Comportement |
|---|---|
| Déconnexion pendant la préparation | La phase est **suspendue** pour le joueur restant (il peut continuer ses achats mais pas lancer le combat) pendant un délai de grâce. |
| Déconnexion pendant le combat | Le combat est déjà joué (il ne dépend que de l'état et de la graine) : on l'affiche jusqu'au bout. |
| Le joueur revient | Il rejoint en récupérant la graine, l'état sauvegardé et les commandes jouées depuis : sa machine recalcule la même partie. |
| Il ne revient pas | Le joueur restant choisit : **sauvegarder et quitter** (reprise plus tard à deux), ou **continuer seul** — les unités de l'absent restent en place et combattent, sans achats ni changements (option : les adopter si l'abandon est définitif, à valider par Woody). |

---

## 8. Sauvegarde et reprise de run

**Principe** : une run se sauvegarde comme une **graine + un état + une liste de commandes**. Comme tout est déterministe, recharger redonne exactement la même partie.

| Règle | Détail | Pourquoi |
|---|---|---|
| **Sauvegarde automatique** | Au **début de chaque phase de préparation**, plus à chaque commande (l'état de départ + les commandes du round en cours). | On peut quitter n'importe quand (mobile : appel, batterie) sans rien perdre. |
| **Quitter pendant un combat** | À la reprise, le combat est **rejoué à l'identique** depuis son début, puis les récompenses. | Pas de triche possible : le résultat ne change pas. |
| **Pas de « sauvegarde-rechargement »** | Boutique, butin et combats viennent de la graine : recharger ne change aucun tirage. | Chaque décision compte ; la run reste honnête. |
| **Une run en cours par emplacement** | Solo : 1 run en cours. Coop : la run est rattachée aux **deux joueurs** et ne reprend qu'à deux (ou en solo selon §7.5). | Simple à comprendre. |
| **Fin de run** | La sauvegarde de run est supprimée ; les gains de méta-progression sont enregistrés. | Roguelike : pas de retour en arrière. |
| **Version du jeu** | Une run commencée dans une version doit pouvoir se reprendre après une mise à jour, ou être signalée comme incompatible. | À cadrer avec le `gameplay-programmer` et Codex. |

Bonus de design : la liste de commandes permet un **revoir du combat** et la **somme de contrôle** de l'état à chaque round (détection de désynchronisation en coop, cf. `PLANNING.md`).

---

## 9. Contenu jouable

Le Manoir se joue en solo ou en duo. Le catalogue comprend sept héros, 37 recrues, dix familles, dix reliques d’expédition et dix objets moteurs. Les valeurs historiques de simulation sont datées dans [BALANCE](BALANCE.md).

## 10. Historique des questions du prototype

**Réponses de Woody (2026-12-12)** :
- Q1 : héros **sur le plateau**.
- Q2 et Q3 : **Voile commun**, **bourses séparées** avec dons.
- Q9 : duo de référence **Aurun Steinhart + Peikko**.
- Q10 : l'alliance passe par **l'Ordre du Dernier Rempart**, qui envoie les héros en mission ensemble. Cette réponse **remplace** la porte « à deux voix » de la section 2.

Q4 à Q8 : la recommandation du game-designer s'applique **par défaut** au prototype, jusqu'à ce que Woody en décide autrement.

| # | Question | Options | Recommandation du game-designer |
|---|---|---|---|
| Q1 | Le **héros** est-il sur le plateau ou en retrait (comme un commandant) ? | Sur le plateau / en retrait avec seulement un pouvoir | **Sur le plateau** : on s'attache à un personnage visible, et c'est plus lisible en coop. |
| Q2 | En duo, la **vie** est-elle commune ? | Voile commun / une vie par joueur | **Voile commun** : on gagne et on perd ensemble, aucun joueur n'est éliminé avant l'autre. |
| Q3 | En duo, les **lueurs** sont-elles partagées ? | Bourse commune / séparée / séparée avec dons | **Séparée avec dons** : autonomie et entraide sans dispute. |
| Q4 | En duo, comment se partage le **plateau** ? | Deux moitiés fixes / placement libre partout / libre avec quota par joueur | **Deux moitiés fixes** + relais (cession d'unités). Simple et sans conflit. |
| Q5 | Les **éléments** ont-ils des forces et faiblesses entre eux ? | Synergies seulement / « résonance » légère / table complète | **Synergies seulement** au prototype, résonance légère à tester ensuite. |
| Q6 | Ajouter une **posture** par unité (Offensive / Défensive, d'après la « position de base » du D100) ? | Oui / non / plus tard | **Oui, en test au prototype** : un vrai choix dans un combat automatique, peu coûteux à faire. |
| Q7 | La **méta-progression** donne-t-elle de la puissance permanente ? | Déblocages seulement / petits bonus permanents | **Déblocages seulement** + niveaux de difficulté (Échos du Silence). |
| Q8 | Défaite contre un **gardien** : que se passe-t-il ? | Fin de run / grosse perte de Voile et nouvelle tentative | **Grosse perte et nouvelle tentative** : une run de 45 min ne doit pas finir sur un seul combat. |
| Q9 | Quels **héros** et quel **duo de référence** ? | Aurun Steinhart + Peikko / Nox + Raider / autre | **Aurun Steinhart + Peikko** (Aurun Steinhart seul au prototype) ; Dagslys et Dorchadas en **unités** liées plutôt qu'en héros double, plus simple. |
| Q10 | **Pourquoi deux héros** : la porte « qui ne s'ouvre qu'à deux voix » te convient-elle ? | Oui / autre idée (ex. un pacte, une malédiction partagée) | **Oui** : elle relie la coop au thème du Silence (une voix seule s'éteint). À développer avec le `narrative-designer`. |

---

## Suite (pour les autres rôles, via `TASKS.md`)
- `balance-designer` : chiffrer statistiques, coûts, paliers de synergie, revenus, intérêts, Voile, limite de durée du combat (`docs/BALANCE.md`).
- `narrative-designer` : valider les noms provisoires, écrire les textes des 10 unités, le Manoir des Haukke et le glossaire.
- `gameplay-programmer` / Codex : modèle de données (#020) à partir des tableaux §5 et §9 ; liste des commandes joueur (§0, §7, §8).
- `art-director` : briefs des 10 unités, d'Aurun Steinhart, des ennemis du Manoir et de Varimas (64×64).

## #128 · Plan du manoir et scènes des salles

Décision de Woody du 15 décembre 2026. Chaque acte correspond à un étage. On entre en bas et on remonte les couloirs jusqu’au gardien de l’escalier. Dans la crypte, la Veille précède la salle du duc. Chaque rangée correspond à un round. La graine fixe le décalage des pièces sans modifier les rencontres, les liaisons ni les tirages de la partie.

Les pièces visitées restent éclairées. Le trajet parcouru et le passage sélectionné sont dorés. Chaque salle affiche son type. Le brouillard masque les détails des rencontres.

On choisit une pièce éclairée à la souris, au clavier ou à la manette, puis on confirme. En ligne, les deux joueurs doivent confirmer la même porte à chaque bifurcation (#126). Sur écran partagé, les votes et le veto restent disponibles.

La vignette de la pièce sélectionnée apparaît sur le plan avant confirmation. Le marchand propose l’achat à cet endroit. Le repos et le trésor appliquent leur effet automatiquement à l’arrivée. Pour un Mystère, la scène apparaît aussi au-dessus du récit et des choix.

## #180 · Codex des Serments

Le grimoire en haut à droite indique les recrues sous serment, leur coût, leur condition et la progression commune. Il reste accessible en préparation, en combat, pendant les visites et au bilan. Les compteurs de combat avancent au résultat définitif. Les achats et les issues de Mystère comptent dès leur résolution.

Les 32 recrues de #179 restent la référence de la partie. Les coûts 1 et 2 sont libres. Les affinités des deux titulaires se cumulent. Les autres recrues sous serment rejoignent les tirages suivants pour tous, aux actes où leur coût est proposé. Une annonce du niveau des Ultimes signale les ouvertures simultanées. La première rare libérée en jeu offre à chacun une relance conservée jusqu’à utilisation.

Les conditions fixes permettent de planifier un recrutement. Les variantes par graine changent la composition à viser. La page « ??? » donne un indice et reste réalisable sans événement particulier. Tout repart de zéro à chaque nouvelle expédition, y compris le secret. Les Archives et le profil ne mémorisent rien.
