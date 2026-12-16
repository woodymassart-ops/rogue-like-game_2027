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
| Univers | Les JDR de Woody : **le Silence**, **l'Église du Silence**, **le Labyrinthe**, races et éléments du **système D100**, compétences **Offensif / Défensif / Ultime** avec mana |
| Touche FF10 | **Esprit seulement** : calamité cyclique, religion qui ment, pèlerinage, lueurs d'âmes, légendes libérées, ton doux-amer, frise d'initiative visible. Aucun nom ni élément de FFX, FFXIV, Tolkien ou Warcraft |
| Combat | **Hybride à 2 rangs** : avant (tanks, corps à corps) / arrière (mages, archers, soutiens) |
| Coop | **Duo uniquement**, plateau commun |
| Durée d'une run | **45 à 60 min** (~20 rounds et plus) → sauvegarde et reprise en cours de run obligatoires |
| Technique | Logique déterministe à **graine partagée** ; en coop on n'échange que les **actions des joueurs** (commandes) |

**Conséquence pour tout le GDD** : chaque choix d'un joueur est une **commande** (acheter, placer, relancer…). Le combat n'a aucune commande : il se déduit entièrement de l'état du plateau et de la graine. Le hasard (boutique, butin, éventuels coups critiques) vient **toujours** du générateur à graine de la run, jamais d'un tirage local caché. Relancer le jeu ne change donc jamais une boutique ou un combat.

---

## 1. Pitch et piliers

### En une phrase
**Deux héros que tout oppose traversent ensemble le Labyrinthe, monde-épreuve après monde-épreuve, en recrutant des compagnons pour empêcher l'Église du Silence de déchirer le voile qui protège le monde.**

### En un paragraphe
Le Silence revient. Comme à chaque cycle, il éteint les villages, les voix et les couleurs, et l'Église du Silence prêche qu'il faut l'accepter comme une pénitence. Les héros savent que c'est un mensonge : l'Église **provoque** les calamités et invoque d'anciennes légendes pour faire tomber le voile. La seule voie vers la vérité est le Labyrinthe, une suite de mondes-épreuves gardés par les Anciens. Entre deux combats, on s'arrête à l'avant-poste pour dépenser les **lueurs d'éther** récoltées sur les vaincus : recruter des nains, des gobelins, des wombrats, les placer à l'avant ou à l'arrière, assembler des synergies d'éléments et de races. Puis on regarde le combat se jouer seul, la frise d'initiative sous les yeux. Une run est une expédition de 45 à 60 minutes, seul ou à deux sur le même plateau, qui se termine par une victoire chèrement payée… ou par le Silence.

### Piliers
| # | Pilier | Ce que ça veut dire concrètement |
|---|---|---|
| 1 | **Deux voix contre le Silence** | La coop est le cœur, pas une option : plateau commun, synergies comptées sur tout le plateau, une vie partagée. En solo, le joueur garde le même plateau avec un seul héros. |
| 2 | **Préparer, puis regarder** | Toute la décision est dans la phase de préparation. Le combat est automatique mais **lisible** : 2 rangs, frise d'initiative, Ultimes annoncés. On doit comprendre pourquoi on a gagné ou perdu. |
| 3 | **Une expédition, pas une partie** | La run est longue et racontée : mondes-épreuves, avant-postes, boss, légendes libérées. Elle se met en pause et se reprend sans perte. |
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

### Le Labyrinthe
Une suite de **mondes-épreuves** bâtis par les **Anciens** (Gromvir, Ryojin, Simple Paul). Chaque monde est un lieu clos avec sa logique, ses habitants et son gardien. Entre deux épreuves se tient un **avant-poste** : une taverne-halte hors du temps, où l'on se repose, recrute et se prépare. Au bout du Labyrinthe attend **le Bibliothécaire**, qui détient la vérité sur le voile.
La traversée est un **pèlerinage** : chaque épreuve rapproche de la vérité, et la vérité a un prix.

### Les légendes
Les créatures-mythes que l'Église invoque : **le seigneur gobelin Gabou**, **l'idole au miroir**, **le grand serpent**, **la harpie angélique**, **la créature qui coule les navires**. Ce sont des boss. Une fois vaincue, une légende peut être **libérée** de l'emprise du culte et combattre aux côtés des héros jusqu'à la fin de la run.

### Les « Restants »
Des morts qui refusent de partir, retenus par un regret (comme le drakéide réveillé de sa stase). Ils peuplent certains mondes-épreuves : ennemis, alliés recrutables, ou boss.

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

Duo de référence (prototype puis coop) : **Aurun + Peikko** — le noble qui anime les objets et le bricoleur qui les fabrique.

> ⚠️ **Exclus** : les fiches écrites par les joueurs de Woody — **Ekmeth, Belomir Dragnof, Kjariel, Mithrandir** — ne sont pas utilisées (et Mithrandir est un nom de Tolkien). **Kelemis** est écarté tant qu'il est de race « Maiar » (Tolkien) ; il pourrait revenir avec une autre race. Le monde « où il ne fait plus jamais nuit » et tout ce qui rappelle FFXIV est laissé de côté.

---

## 3. Boucle de jeu

### 3.1 Une run (45 à 60 min)

```
[Choix du héros] → Monde-épreuve 1 (rounds 1-7, boss) → Grande halte
                 → Monde-épreuve 2 (rounds 8-14, boss) → Grande halte
                 → Monde-épreuve 3 (rounds 15-21, boss) → Grande halte
                 → Cœur du Labyrinthe (round 22 : boss final) → Fin de run
```

| Élément | Règle | Pourquoi |
|---|---|---|
| **Mondes-épreuves** | **3 mondes** tirés parmi un ensemble (à terme 5-6), dans un ordre déterminé par la graine, puis un **round final**. Chaque monde a un thème, des ennemis, un gardien (boss) et une petite règle locale (« ici, le rang arrière est dans le brouillard »). | Variété d'une run à l'autre ; sensation de voyage. |
| **Rounds** | ~**7 rounds par monde** (à équilibrer), soit ~22 rounds. Rounds 1-5 : combats normaux. Round 6 : **élite** ou **événement**. Round 7 : **gardien du monde**. | Rythme tension → pic → respiration. ~2 à 2,5 min par round. |
| **Avant-poste** | La phase de préparation de **chaque** round se passe à l'avant-poste (boutique, placement). | Un lieu unique et familier pour toutes les décisions. |
| **Grande halte** | Après chaque gardien : l'avant-poste s'agrandit. On y choisit **une récompense rare** parmi 3 (objet puissant, légende libérée, soin du Voile, nœud de talent), et une scène d'histoire courte. Point de sauvegarde naturel. | Récompense le passage d'un monde ; donne un moment pour souffler (et arrêter de jouer sur mobile). |
| **Boss** | Gardiens de monde (64×64) avec une mécanique propre et lisible. Boss final : une **légende** majeure ou le **Haut Prélat du Silence** (nom provisoire). | Pics de difficulté qui testent la composition. |
| **Légendes** | Une légende vaincue (gardien ou élite spéciale) peut être **libérée** à la grande halte : elle devient une unité unique, hors boutique, qui occupe une case. **Une seule légende par joueur** à la fois. | Le grand fantasme « je retourne le monstre contre l'Église » ; récompense de milieu et fin de run. |
| **Fin de run** | **Victoire** : le boss final tombe. **Défaite** : le **Voile** (la vie partagée) tombe à zéro. | Une seule condition de défaite, simple à comprendre. |

### 3.2 Un round

| Phase | Ce qui se passe | Qui agit |
|---|---|---|
| **1. Préparation** (avant-poste) | Revenu de lueurs → boutique (acheter, vendre, relancer, verrouiller) → placer ou déplacer les unités sur les 2 rangs → équiper des objets → utiliser le **pouvoir du héros** → **aperçu de l'ennemi** (composition visible, rangs compris) → bouton **Prêt**. | Les joueurs (commandes). |
| **2. Combat automatique** | Les deux camps s'affrontent selon la frise d'initiative, jusqu'à la fin du combat. Aucune intervention possible. Accélérable (×1, ×2, ×4) et passable. | Personne : simulation pure. |
| **3. Récompenses** | Résultat → perte de Voile éventuelle → lueurs gagnées (victoire, lueurs des vaincus, série) → butin éventuel (choix d'objet après une élite ou un gardien). Pas d'expérience pour les unités (voir §5.4). | Affichage ; un choix de butin = une commande. |

**Pourquoi l'ennemi est visible avant le combat** : dans un auto-battler à plateau commun, la décision intéressante est « comment je contre ce que je vois ». C'est aussi plus juste en coop (les deux joueurs voient la même chose) et cohérent avec « pas de hasard caché ».

### 3.3 Méta-progression (entre les runs) — légère

Principe : **on débloque de la variété, pas de la puissance brute**. Une nouvelle run reste jouable et gagnable sans rien avoir débloqué.

| Ce qu'on débloque | Comment | Pourquoi |
|---|---|---|
| **Héros** | Atteindre un monde, battre un gardien précis | Donne des objectifs ; chaque héros change la façon de jouer |
| **Unités et objets** ajoutés à la réserve de la boutique | Accumuler des « **Archives** » (points gagnés en fin de run, même perdue) | Le jeu s'élargit progressivement, sans noyer le débutant |
| **Mondes-épreuves** et **légendes** | Première victoire contre eux | Renouvelle les runs |
| **Fragments de vérité** (textes, scènes) | Découvertes dans les runs | Raconte le mensonge de l'Église par petits morceaux |
| **Échos du Silence** (niveaux de difficulté) | Gagner une run débloque l'écho suivant, chaque écho ajoutant une contrainte | Rejouabilité pour les joueurs confirmés |

En coop, chacun garde ses propres déblocages ; une run coop utilise **l'union** des déblocages des deux joueurs (le débutant profite de son ami expérimenté).

### 3.4 Dévoilement progressif (mode Découverte)

Pour éviter de submerger un joueur lors de ses toutes premières parties, une option **Découverte** allège l'**Acte 1** (rounds 1 à 7) tout en restant 100 % déterministe et désactivée par défaut côté moteur (aucun impact sur les simulations, empreintes ou parties confirmées) :

| Aspect | Comportement en mode Découverte | Retour à la normale |
|---|---|---|
| **Activation automatique** | En **solo** uniquement, pour les **2 premières parties** réglées du profil tant que la **Menace est à 0**. | Coupée automatiquement dès la 3e partie, dès que la Menace passe au-dessus de 0, ou manuellement via la case à cocher (écran de Menace du Portail et menu Options en partie). Toujours désactivée en **duo** (local ou en ligne) et sur la graine du jour. |
| **Boutique (Acte 1)** | Rotation déterministe (au plus 6 recrues par coût) restreinte à **4 familles lisibles** : **Terre**, **Céleste** (liée à Aurun), **Néant** et **Peuple gobelin**. | À partir de l'**Acte 2** (round 8), la boutique bascule sur la rotation complète habituelle (toutes les familles, au plus 6 recrues par coût). |
| **Cases de terrain (Acte 1)** | Uniquement **2 terrains simples et positifs** : **Autel** (+20 % dégâts directs) et **Source** (régénération de 2 PV par action). | À partir de l'**Acte 2** (round 8), les 7 types de terrain habituels reprennent leur tirage normal. |
| **Bandeaux « Nouveau »** | Un bandeau court (étiquette « Nouveau » + une phrase en français, bouton « OK » et fermeture automatique) s'affiche à la **première apparition** de chaque système : **Combinaison d'éléments**, **Case de terrain**, **Effet sur la durée** et **Ultime**. | Chaque sujet vu est mémorisé dans le profil méta (`CampProfile`) pour ne plus jamais revenir. |

---

## 4. Combat

### 4.1 Le plateau : 2 rangs
- Chaque camp a un **rang avant** et un **rang arrière**, de N colonnes. Ordre de grandeur (à équilibrer) : **4 colonnes en solo**, **6 colonnes en duo** (3 par joueur, voir §7).
- Le joueur place librement ses unités sur ses cases. Chaque unité a un **rang préféré** (indiqué sur sa fiche) : placée ailleurs, elle fonctionne mais moins bien (exemple : un archer au rang avant subit une pénalité). *Pourquoi* : garder la liberté tout en rendant le choix lisible.
- Le nombre d'unités sur le plateau est limité par le **rang de l'avant-poste** (§6.3).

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
- La **frise** en haut de l'écran montre les **~8 prochaines actions** (portraits alliés et ennemis). Elle se met à jour quand un effet modifie la vitesse (ralentissement, hâte, étourdissement).
- Égalité parfaite : ordre fixe (alternance des camps, puis position sur le plateau).
- *Pourquoi* : on voit venir le danger (« l'Ultime du boss arrive dans 2 actions ») ; c'est le spectacle du combat et l'héritage « tour par tour » du D100.

### 4.4 Compétences, mana et Ultime (système D100)
Chaque unité possède trois compétences :

| Compétence | Quand | Coût | Rôle |
|---|---|---|---|
| **Offensif** | À chacun de ses tours (action normale) | Aucun ; **rapporte** du mana | Le coup de base, propre à l'unité (frappe, tir, sort) |
| **Défensif** | **Automatiquement**, sur une condition propre à l'unité (« la première fois sous la moitié de ses PV », « quand un allié voisin est ciblé ») | Une **part** de la jauge de mana | Réaction : bouclier, esquive, provocation, soin d'urgence |
| **Ultime** | Dès que la jauge de mana est **pleine**, à son prochain tour, à la place de l'Offensif | **Toute** la jauge | Le moment fort : grosse attaque, invocation, retournement |

- Le mana monte **en agissant** et **en recevant des coups** (à équilibrer). Certaines unités commencent le combat avec du mana.
- **Tension voulue** : déclencher le Défensif retarde l'Ultime. Une unité qui se protège frappe fort moins souvent.
- **Option à tester au prototype** (Q6) : une **posture** par unité, réglée pendant la préparation, inspirée de la « position de base » du D100 — *Offensive* (le Défensif ne se déclenche jamais, Ultime plus tôt) ou *Défensive* (Défensif autorisé). C'est un levier de décision simple dans un combat automatique.
- L'Ultime est annoncé : la frise marque l'icône de l'unité quand sa jauge est pleine.

### 4.5 Éléments
Chaque unité a **un élément** (comme chaque personnage du D100). Éléments du D100 : Terre, Néant, Abyssal, Céleste, Cristallisation, Destruction, Gravité, Poison, Nature, Flamme.
- **Au prototype**, les éléments servent **uniquement de synergies** (§5.2) : pas de table de forces et de faiblesses.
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
| Progression | Monte en puissance aux **grandes haltes** (choix d'une amélioration de son pouvoir) | Fusion (§5.4) |
| Particularité | Un **pouvoir de héros** : un effet **actif** utilisable pendant la préparation (une fois par round, ou avec un coût en lueurs) **et** un trait **passif** en combat | Race + élément + 3 compétences |
| Synergies | Compte pour sa race et son élément comme une unité normale | Oui |

**Pouvoirs de héros proposés** (intention seulement) :

| Héros | Race / élément | Pouvoir actif (préparation) | Trait passif (combat) |
|---|---|---|---|
| **Aurun Steinhart** | Humain / Céleste | **Lien d'essence** : anime un objet équipé, qui devient une petite unité alliée pour le prochain combat | Les unités qui portent un objet gagnent un peu de mana au départ |
| **Peikko** | Hobgobelin / Flamme | **Tourelle de fortune** : pose une tourelle sur une case libre ; elle tire, puis **explose** à sa destruction | Les invocations alliées explosent en tombant |
| **Nox** | Gobelin / Néant | **Portail** : choisit une unité alliée qui commencera le combat au rang arrière ennemi | Nox agit plus tôt dans la frise au premier tour |
| **Raider Brok** | Nain / Terre | **Mur de terre** : le rang avant allié commence le combat avec un bouclier | Gagne en puissance quand un allié du rang avant tombe |
| **Thierry** | Wombrat / Nature | **Courage du terrier** : renforce l'unité la moins chère du plateau | Plus fort quand son camp est en infériorité numérique |
| **Dagslys et Dorchadas** | Humain (à confirmer) / Céleste et Néant | **Héros double** : alterne à chaque round entre la lumière (soins) et l'ombre (vol de mana) | Selon la forme active |

### 5.2 Synergies : races et éléments
Chaque unité a **une race** et **un élément**. Une synergie s'active quand on a assez d'unités **différentes** de la même race ou du même élément sur le plateau (paliers : 2 / 4 / 6, à équilibrer). En duo, les synergies se comptent **sur tout le plateau commun** (§7).

**Synergies de départ proposées (8)** :

| Synergie | Type | Identité | Intention mécanique |
|---|---|---|---|
| **Terre** | Élément | Murs, roche, endurance | Les unités Terre du rang avant gagnent un bouclier au début du combat. Le « pilier » de l'avant |
| **Néant** | Élément | Portails, possession, l'ennemi esitnaéen | Les unités Néant visent l'arrière et **volent du mana** à leur cible. Contre les Ultimes ennemis |
| **Flamme** | Élément | Brûlure qui se cumule | Les attaques posent des brûlures ; les brûlures font plus mal à chaque palier. Dégâts sur la durée |
| **Céleste** | Élément | Lumière, soins, protection | Les soins alliés sont renforcés et une partie déborde en bouclier |
| **Abyssal** | Élément | Invocations des profondeurs | Les Ultimes Abyssal invoquent des créatures ; plus de paliers = invocations plus fortes |
| **Nains** | Race | Ingénieurs, forgerons, têtus | Les objets portés par des nains sont plus efficaces (lien avec Aurun) |
| **Peuple gobelin** (gobelins et hobgobelins) | Race | Débrouille, pièges, bricolage | À la mort d'un gobelin allié, les autres gagnent du mana ; certaines unités posent des pièges |
| **Wombrats** | Race | Agiles, grimpeurs, nageurs | Esquive ; au premier coup qu'ils devraient recevoir, ils **changent de rang** |

En réserve pour plus tard : Géants (PV énormes, lents), Poison (réduit les soins ennemis), Gravité (ralentit la frise ennemie), Cristallisation (renvoie des dégâts), Destruction (dégâts bruts), Nature (régénération), Elfes, Gnomes (magie), Esprits, Lycanthropes, Élémentaires, Dragons, Tieflings.
Races exclues (Tolkien) : Maiar, Hobbit.

### 5.3 Rareté et coût
- **5 niveaux de coût** (1 à 5 lueurs à l'achat, à équilibrer). Plus une unité est chère, plus elle est rare en boutique et plus elle est puissante ou complexe.
- Couleurs de rareté : celles de `docs/ART.md` (gris, bleu, violet, or). Les légendes libérées ont une couleur à part.

### 5.4 Niveaux et fusion
- **3 exemplaires** identiques d'une unité ★ fusionnent automatiquement en une unité ★★ ; **3 ★★** donnent une ★★★ (à équilibrer).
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

### 6.2 La boutique (l'étal de l'avant-poste)
- **5 unités** proposées à chaque round (solo ; à équilibrer pour le duo).
- **Relancer** : nouvelle offre pour un petit coût. Les offres viennent de la graine : relancer après avoir quitté et rechargé la partie donne **la même offre**.
- **Verrouiller** : garde l'offre pour le round suivant (gratuit).
- **Réserve commune** : chaque unité existe en nombre limité d'exemplaires dans la réserve. En duo, les deux joueurs piochent dans **la même réserve**. *Pourquoi* : en duo, se répartir les familles devient une vraie décision d'équipe.
- Le banc : quelques places pour garder des unités hors du plateau (ordre de grandeur : 6 à 8).

### 6.3 Rang de l'avant-poste
- On dépense des lueurs pour **monter le rang** de son avant-poste (il monte aussi un peu tout seul à chaque round).
- Chaque rang : **+1 unité** sur le plateau et des chances plus élevées de voir des unités chères en boutique.
- *Pourquoi* : c'est le grand choix économique de l'auto-battler (« je grandis ou je me renforce ? »).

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
| **Rang de l'avant-poste** | Un par joueur (taille de sa moitié). | Chacun décide de son rythme économique. |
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

## 9. Contenu du prototype (tranche jouable solo)

Objectif (`PLANNING.md`, jalon 1) : prouver que **boutique → placement → combat → résultat** est amusant. Art provisoire, pas de son, pas de méta-progression, pas de coop.

### 9.1 Périmètre
| Élément | Contenu du prototype |
|---|---|
| Héros | **Aurun Steinhart** (Lien d'essence). Peikko en second si le temps le permet |
| Unités | **10** (tableau ci-dessous) |
| Synergies actives | **3** : **Terre**, **Néant**, **Peuple gobelin** (les autres éléments sont affichés mais inactifs) |
| Objets | 0 à 3 (exemple : *Razolnilas*, Sceau de contrôle, Orbe abyssale) |
| Monde-épreuve | **1** : **Le Manoir des Haukke** (épreuve 1 de la campagne de Drakeron) |
| Rounds | **7** : 5 normaux, 1 élite, 1 boss |
| Plateau | 2 rangs × 4 colonnes, banc de 6 |
| Systèmes | Boutique (achat, vente, relance, verrouillage), lueurs + intérêts, rang de l'avant-poste, fusion ★→★★, frise d'initiative, mana / Défensif / Ultime, Voile, sauvegarde en début de préparation (souhaitée, pas bloquante) |
| Hors prototype | Légendes libérées, grande halte, méta-progression, coop, posture (sauf si test rapide), éléments en forces/faiblesses |

### 9.2 Les 10 unités du prototype
Rang : **A** = avant, **R** = arrière. Coût : 1 (commun) à 3 (rare), à équilibrer.

| # | Unité | Race | Élément | Rang | Coût | Offensif | Défensif | Ultime |
|---|---|---|---|---|---|---|---|---|
| 1 | **Raider Brok** | Nain | Terre | A | 2 | Coup de hache | **Mur de terre** : bouclier sur lui et son voisin | **Tourbillon enragé** : frappe tout le rang avant ennemi |
| 2 | **Thierry** | Wombrat | Terre | A | 1 | Coup de lance | Roulade : esquive le prochain coup | **Charge de *Razolnilas*** : sa lance traverse les deux rangs d'une colonne |
| 3 | **Ignaf Silarrosse** | Géant | Terre | A | 3 | Coup de poing lent et lourd | Peau de roche : réduit fortement les dégâts pendant un moment | **Éboulement d'Onyxguard** : étourdit le rang avant ennemi |
| 4 | **Haraald Féfroi** | Nain | Terre | A | 1 | Coup de bouclier | Provocation : attire les attaques sur lui | Rempart : bouclier sur tout le rang avant allié |
| 5 | **Nox** | Gobelin | Néant | A→R | 3 | Dague qui vole du mana | Voix intérieure : esquive au premier coup mortel | **Annihilation téléportée** : se téléporte au rang arrière et frappe la cible la plus faible |
| 6 | **Dorchadas** | Humain | Néant | R | 2 | Trait d'ombre | Silence : coupe le prochain sort qui le vise | Voile noir : vide le mana d'un ennemi |
| 7 | **Crocs-de-Suie** (nom provisoire) | Gobelin | Néant | R | 1 | Bombe artisanale | Fumigène : se cache un tour | Grand pétard : zone sur une case et ses voisines |
| 8 | **Brikk la Clé** (nom provisoire) | Hobgobelin | Terre | R | 2 | Clé à molette lancée | Réparation : soigne l'invocation ou l'allié le plus proche | Piège à ressort : pose un piège qui étourdit le prochain ennemi qui avance |
| 9 | **Dagslys** | Humain | Céleste | R | 2 | Rayon de lumière | Prière : soin d'urgence sur l'allié le plus blessé | Aube : soin de groupe ; bonus si **Dorchadas** est sur le plateau (lien fraternel) |
| 10 | **Miguel Karolos** | Humain | Abyssal | R | 3 | Chanson moqueuse (affaiblit) | Esquive de comptoir | **Appel des profondeurs** : invoque une créature abyssale + soin de groupe léger |

Répartition : Terre 5, Néant 3, Peuple gobelin 3, Céleste 1, Abyssal 1. Avant 5 / arrière 5.
*Pourquoi ces 10* : tous viennent des JDR de Woody (sauf deux gobelins génériques nommés provisoirement), les trois synergies sont atteignables, et le lien Dagslys / Dorchadas teste une petite règle d'unité à unité.

### 9.3 Le monde-épreuve du prototype : le Manoir des Haukke
Un manoir hanté hors du temps, où l'incube **Varimas, duc des Haukke**, joue aux échecs avec les âmes des visiteurs. Règle locale : *« Le duc aime les coups audacieux »* (l'ennemi change parfois de rang entre deux rounds ; tout est visible dans l'aperçu).

| Round | Ennemis (intention) | Ce que le round apprend au joueur |
|---|---|---|
| 1 | 3 squelettes guerriers | Acheter et placer |
| 2 | Squelettes guerriers + 1 squelette archer | Le rang arrière ennemi existe |
| 3 | Slimes (se divisent en tombant) | Les dégâts de zone |
| 4 | Restants (spectres) qui volent du mana | Le mana et l'Ultime |
| 5 | Mélange + un alchimiste de l'Église qui renforce ses alliés | Cibler le soutien ennemi (Néant) |
| 6 | **Élite : Ysold la succube** + serviteurs. Ultime **Charme** : une unité du joueur change de camp pendant quelques actions | Se préparer à une menace annoncée ; récompense : choix d'objet |
| 7 | **Gardien : Varimas, duc des Haukke** (64×64). « **Coup du roi** » : à intervalle visible sur la frise, il **échange la place** de deux unités du joueur (avant ↔ arrière) ; Ultime « **Échec et mat** » sur l'unité isolée | Composer une équipe solide même désorganisée |

Victoire contre Varimas = fin de la run du prototype (écran de victoire). Voile à zéro = écran de défaite.

---

## 10. Questions ouvertes pour Woody

**Réponses de Woody (2026-12-12)** :
- Q1 : héros **sur le plateau**.
- Q2 et Q3 : **Voile commun**, **bourses séparées** avec dons.
- Q9 : duo de référence **Aurun + Peikko**.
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
| Q9 | Quels **héros** et quel **duo de référence** ? | Aurun + Peikko / Nox + Raider / autre | **Aurun + Peikko** (Aurun seul au prototype) ; Dagslys et Dorchadas en **unités** liées plutôt qu'en héros double, plus simple. |
| Q10 | **Pourquoi deux héros** : la porte « qui ne s'ouvre qu'à deux voix » te convient-elle ? | Oui / autre idée (ex. un pacte, une malédiction partagée) | **Oui** : elle relie la coop au thème du Silence (une voix seule s'éteint). À développer avec le `narrative-designer`. |

---

## Suite (pour les autres rôles, via `TASKS.md`)
- `balance-designer` : chiffrer statistiques, coûts, paliers de synergie, revenus, intérêts, Voile, limite de durée du combat (`docs/BALANCE.md`).
- `narrative-designer` : valider les noms provisoires, écrire les textes des 10 unités, le Manoir des Haukke et le glossaire.
- `gameplay-programmer` / Codex : modèle de données (#020) à partir des tableaux §5 et §9 ; liste des commandes joueur (§0, §7, §8).
- `art-director` : briefs des 10 unités, d'Aurun, des ennemis du Manoir et de Varimas (64×64).

## #128 · Plan du manoir et scènes des salles

Décision de Woody du 15 décembre 2026. Chaque acte correspond à un étage. On entre en bas et on remonte les couloirs jusqu’au gardien de l’escalier. Dans la crypte, la Veille précède la salle du duc. Chaque rangée correspond à un round. La graine fixe le décalage des pièces sans modifier les rencontres, les liaisons ni les tirages de la partie.

Les pièces visitées restent éclairées. Le trajet parcouru et le passage sélectionné sont dorés. Seules les portes accessibles au prochain pas révèlent une nouvelle pièce, sauf le boss annoncé dès l’entrée. Les silhouettes grises « ? » ne donnent aucun indice au survol.

On choisit une pièce éclairée à la souris, au clavier ou à la manette, puis on confirme. En ligne, les deux joueurs doivent confirmer la même porte à chaque bifurcation (#126). Sur écran partagé, les votes et le veto restent disponibles.

La vignette de la pièce sélectionnée apparaît sur le plan avant confirmation. Le marchand propose l’achat à cet endroit. Le repos et le trésor appliquent leur effet automatiquement à l’arrivée. Pour un Mystère, la scène apparaît aussi au-dessus du récit et des choix.
