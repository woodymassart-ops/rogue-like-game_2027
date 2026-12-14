# Les salles mystère (?) : événements aléatoires du Manoir

Auteur : agent `narrative-designer`. Date : 2026-12-13. Statut : **proposition**, aucune décision prise. Woody tranche ; chaque choix retenu ira dans `docs/DECISIONS.md`.
Ce document ne touche ni au code, ni à `TASKS.md`. Les chiffres sont des **ordres de grandeur** : le `balance-designer` les recale, le bot de test (`run-long.md` §6) les confirme.

Sources lues : `AGENTS.md`, `docs/GDD.md`, `pistes-fun.md` (en entier, dont la §9 « Maquette de la carte »), `rival.md` §4 et §12, `run-long.md`, `equipements.md`, `docs/narrative/textes-prototype.md` (ton), `PrototypeManor.cs` et la liste des objets de `Items.cs` (noms d'unités, de reliques et d'objets).

Demande de Woody : des **événements aléatoires**, comme les salles « ? » de Slay the Spire ou les rencontres de Darkest Dungeon. Une **Salle mystère (?)** ne révèle son contenu qu'en entrant : un événement tiré au sort, un court texte, 2 ou 3 choix.

---

## 0. En bref

| Sujet | Proposition |
|---|---|
| Principe | Une porte « ? » cache **sa salle**, jamais **son adversaire** : on connaît le plan du Rival, on ignore l'événement. Entrer ne coûte rien, car il y a toujours **Partir** (aucun effet). |
| Pilier 5 | Chaque choix définit son niveau (§1.5). Tout vient de la graine. |
| Fréquence | **2 salles « ? » par acte**, soit 6 par run (environ 3 minutes de plus). Sur la carte en graphe : 3 par acte. |
| Catalogue | 24 événements de base, 3 propres au duo et 8 rencontres récurrentes (§1.5). |
| Chaînes | **3 chaînes** : la promesse de Bertrande (acte 1 vers 3), la partie d'échecs du duc (1 vers 2), le prêt de Pinchon (2 vers 3). Une suite attendue est **annoncée** sur la carte (« ?! »). |
| Rival | 9 événements le touchent, dont 5 l'ont pour sujet (4, 6, 9, 11, 22) : le rendre plus faible, l'énerver (Intérêt du duc), découvrir son plan, brouiller son regard. Trois mettent en scène les **Revenants** (12, 20 et l'urne du duo). |
| Pour Codex | Une table de données (§4) : identifiant, actes, poids, conditions, choix, issues, effets, suite. Aucun texte en dur : clés de localisation. |

---

## 1. Règles

### 1.1 Ce qu'est une salle mystère

- Une salle « ? » est une **salle d'entrée** au sens de `pistes-fun.md` §3.1 (option C) : elle ne prend **pas** de round. Le combat du round a lieu quoi qu'il arrive, contre l'adversaire annoncé par la porte.
- Déroulé : résultat du combat N, choix de la porte du round N+1, **événement** (si la porte est « ? »), puis préparation du round N+1 (revenu, boutique, placement).
- **Partir ne ramène pas à l'autre porte** : le joueur a choisi cette porte, son plan de Rival et son combat. Partir veut dire « je ne touche à rien ici ».
- Un événement n'ajoute **jamais** de round, ne change **jamais** un boss ni un round écrit (6, 7, 13, 14, 20, 22), et n'invente **aucune** mécanique de combat.

### 1.2 Tirage déterministe

Toute la règle repose sur les flux de graine **par usage** (méthode de `rival.md` §3.8) : jamais de hasard local, jamais d'ordre de tirage qui dépende du chemin du joueur.

| Quoi | Clé du flux | Quand |
|---|---|---|
| Quelles salles sont « ? » | `mystery/act-{A}/rooms` | Au premier round de l'acte (1, 8, 15) |
| Ordre des événements de l'acte | `event/act-{A}/order` | Au premier round de l'acte : une **permutation pondérée** du pool de l'acte (poids entiers, sans `float`) |
| Issue d'un choix à risque | `event/roll/{eventId}/{choiceId}` | À la validation du choix : un entier de 0 à 99, l'issue est « réussie » si `tirage < pourcentage` |

- La salle « ? » numéro *k* de l'acte prend **le premier événement valide** de la permutation, non encore vu, dont les conditions sont remplies **à l'entrée**. Recharger la partie, relancer le jeu ou jouer sur une autre machine donne le **même** événement et la **même** issue.
- Les pourcentages sont des **entiers** (multiples de 5). Les effets en pourcentage (budget du Rival) s'arrondissent à l'entier supérieur.

### 1.3 Une seule fois par run

- Un événement **n'apparaît qu'une fois** par run : son identifiant entre dans `Seen` à sa résolution, qu'on choisisse ou qu'on parte.
- Partir **consomme** l'événement. Une suite de chaîne qu'on quitte est **perdue** (sans pénalité : la promesse « attend », rien de plus).
- Une chaîne se compose d'événements **distincts** : la suite n'est pas « le même événement deux fois » (voir §1.8).

### 1.4 Le pool dépend de l'acte

Le Manoir a trois décors, trois actes, trois pools. Chaque événement liste **les actes où il peut tomber** (`Acts`).

| Pool | Contenu | Exemples |
|---|---|---|
| **Exclusif** | Lié à un lieu ou à un personnage : n'apparaît que dans **un** décor | Râtelier (Salon), registre d'Orélie (Bibliothèque), pacte du premier duc (Crypte) |
| **Itinérant** | Peut tomber dans **deux** actes voisins, à poids réduit hors de son acte d'origine | Dés du majordome (Salon, Bibliothèque), dîme du Silence (Bibliothèque, Crypte) |
| **Suite de chaîne** | Tiré **en priorité** quand son drapeau est posé (§1.8) | La partie reprend, le médaillon |
| **Duo** | N'existe qu'à deux joueurs (§3) | La clé unique |

Le catalogue compte 8 événements d'origine par acte. Le pool réel d'un acte est donc de **8 à 11** événements selon les itinérants et le mode (solo ou duo). Le joueur en voit **2 ou 3** par acte : il reste toujours des événements qu'il n'a **jamais** vus (rejouabilité).

### 1.5 « Partir » et information par choix (#094)

| Règle | Détail |
|---|---|
| **Partir** | Toujours présent, toujours **sans effet**, jamais grisé. Il ferme l'événement. |
| **Visible** | Chaque choix affiche **ce qu'il peut rapporter, ce qu'il peut coûter et la probabilité** : « 40 % : une relique, sinon Voile −3 ». On voit le pari, on ignore le dé. Un choix sûr l'affiche aussi (« +3 lueurs »). |
| **Plusieurs issues** | Au plus 3, probabilités affichées en mode visible : « 30 % : +1 ★ · 40 % : +8 lueurs · 30 % : Voile −2 ». |
| **Pari sur le combat** | Si l'issue dépend du combat suivant, la **condition** est affichée (« si vous gagnez le prochain combat »), pas un pourcentage : l'aperçu ennemi sert de lecture. (Aucun événement du catalogue n'en a besoin pour l'instant.) |
| **Choix grisé, jamais caché** | Un choix dont on ne remplit pas la condition (assez de lueurs, une unité sur le banc…) reste visible et grisé avec la raison. |
| **Pas de mort par événement** | Un choix qui peut retirer *N* de Voile est grisé quand le Voile est **≤ N** : un événement ne fait jamais perdre la run. |
| **Sécurité** | Une conséquence dissimulée ne peut ni terminer la partie ni compromettre un combat. |

**Flou** avertit sans chiffres. **Caché** affiche « ??? » avec un indice dans la scène. Les anciennes cartes restent visibles. Les nouvelles issues incertaines affectent uniquement la bourse (perte maximale de deux lueurs par personne, solde minimum zéro) et la réputation.

Les suites, les départs de chaîne et les événements duo restent prioritaires. Sur les autres tirages, une chance sur quatre en solo et une sur six en duo de rencontrer Bertrande, Pinchon, Frère Amadis ou Bertille la cirière au Salon (28–31), puis en Bibliothèque ou Crypte (32–35), avec priorité aux visages connus.
Le dernier geste significatif du groupe fixe la réputation (−1 trahi, 0 neutre, +1 aidé). Aider rapporte 2 lueurs ajustées de la réputation. Trahir en rapporte 5 ajustées ou en coûte 1 à chances égales. Le secret en rapporte 6 ajustées dans 40 % des cas, sinon en coûte 2. Secret et départ préservent la réputation. En duo, une fois par salle, une lueur personnelle révèle à l’autre le résultat exact du secret avant le vote commun. Prix conservé même en cas de départ.

La promesse gratuite, le retour du médaillon, le prêt et le respect des scellés comptent comme aide. Vendre le médaillon ou briser les scellés vaut trahison. La réputation ajuste aussi le salaire de Bertrande, la récompense d’Amadis et, en sens inverse, le prix des objets de Pinchon. La sauvegarde v11 déduit les réputations du journal et garde le numéro de l’observateur. Une salle ouverte avant migration conserve le tirage précédent jusqu’à sa résolution.

### 1.6 Ce que les effets ont le droit de faire

Les effets **réutilisent uniquement** les mécanismes existants ou déjà proposés dans les documents de design lus. Aucun nouveau type d'effet de combat.

| Mot du texte | Mécanisme réutilisé | Remarques |
|---|---|---|
| **lueurs** | Bourse du joueur | Gain, perte, dons |
| **Voile** | Vie commune (max 30, `run-long.md` §3.4) | Jamais sous 1 ; en duo, toujours commun |
| **objet commun**, **relique** | `ManorItems` (`equipements.md`) | Un objet va dans la Malle ; une relique est « non possédée » ; **au plus 2 reliques par run** viennent d'événements, jamais une relique signature de boss |
| **unité**, **★** | Banc, fusion `★` | Gain d'une unité de coût 1 ou 2 ; perte d'une unité du banc ; **+1 ★** sur une unité du plateau |
| **boutique** | Étal, relances, verrou | Relance gratuite, une offre en moins pour une fois, revenu de base perdu |
| **mana de départ** | Mana au début du combat (comme les objets 4 et 12 de `equipements.md` §3) | Équipe ou une unité, **pour le prochain combat** seulement |
| **Rival** | `rival.md` : budget, étoiles, adaptation | Voir ci-dessous |
| **Intérêt du duc** | Jauge 0 à 5 (`rival.md` §12) | ±1 par événement et par joueur au plus ; jamais au-dessus du plafond de l'acte |
| **Revenant** | Unités vendues reprises par le Rival (`pistes-fun.md` idée 10) | Créer, reprendre, supprimer |
| **don** | Commandes de don existantes (lueurs, unité, objet) | Duo seulement |

**Effets sur le Rival : à quel round ?** Le Rival compose l'équipe du round N+1 pendant la préparation du round N. Un événement a donc deux portées :
- **« au prochain combat »** : modifie l'équipe **déjà composée** du round de la salle (« un ennemi gagne +1 ★ ») ou **ton** équipe (mana de départ). Immédiat.
- **« à son prochain achat »** : le budget du Rival (+ ou −, en %) s'applique à **la composition suivante**, donc au combat d'après. Le texte dit « budget du Rival » et l'info-bulle précise « pour son prochain achat ».

**Interdits** : de la puissance permanente hors objets, étoiles et Voile ; modifier un boss ; ajouter une unité qui n'existe pas dans la boutique ; tout ce qui demande un nouveau type de compétence.

### 1.7 Les salles « ? » sur la carte

**Les deux portes (étape 1 de `pistes-fun.md` §5, option A).** Deux portes par round, chacune annonçant le plan du Rival (« La Nuée » ou « Les Restants »), une salle et une récompense.

| Règle | Valeur |
|---|---|
| Rounds éligibles | **2 à 5**, **9 à 12**, **16 à 19** (12 rounds). Jamais aux rounds 1, 8, 15 (entrée d'acte), ni aux rendez-vous écrits (6, 7, 13, 14, 20, 21, 22). |
| Nombre par acte | **Exactement 2** salles « ? », soit **6 par run**. Deux rounds de suite sont exclus : paires possibles (2,4), (2,5), (3,5) dans le Salon, de même ailleurs. |
| Place sur la plaque | Une porte « ? » montre : le **plan du Rival** (comme toute porte), l'icône « ? » à la place de la salle, « Inconnue » à la place de la récompense. |
| Jamais deux « ? » | À un round, **une seule** des deux portes est « ? » : l'autre est connue (le joueur compare « le connu » et « l'inconnu »). |
| Parité de valeur | La valeur **moyenne** d'un événement vaut une salle simple (≈ 6 « points », §1.10), avec plus de **variance**. Une porte « ? » n'est ni piège ni cadeau garanti. |
| Calendrier | Aucune salle « ? » ne **remplace** une salle sûre : un round de 2 portes a toujours au moins une porte sûre (règle de `pistes-fun.md` §9). Une porte « ? » **compte comme sûre** (Partir). |

**La carte en graphe (option B, §9 de `pistes-fun.md`).** Les 14 salles d'un acte dont 3 sont « ? » (environ une sur cinq) : colonnes **2 à 5** uniquement, **une par colonne** au plus. Aucune en colonne 1, 6 ou 7. Un chemin traverse donc **1 ou 2** salles « ? » par acte. Même plaque au survol : plan du Rival, type « ? », mot et icône (jamais la couleur seule).

**Effet sur la durée.** Un événement se lit en 20 à 30 secondes : **+3 minutes par run** (40 à 43 minutes). Répond à la question 8 de `pistes-fun.md` §7 : acceptable si la run reste sous 45 minutes.

### 1.8 Les chaînes

| Règle | Détail |
|---|---|
| **Drapeau** | Un choix de départ pose un drapeau (`bertrande=free`, `echiquier=bold`, `pinchon=loan`…). |
| **Suite annoncée** | Au début de l'acte visé, une des deux salles « ? » devient **« ?! »** (plaque dorée : « Bertrande vous attend »). On sait qu'une suite attend, pas ce qu'elle contient. |
| **Priorité** | La suite **remplace** un tirage normal : elle ne s'ajoute pas. Si deux suites sont en attente (acte 3 : Bertrande et Pinchon), les deux salles sont « ?! » et **une troisième salle « ? »** ordinaire s'ajoute, sur le round éligible restant (exception à la règle « pas deux rounds de suite »). |
| **Évitable** | Le joueur peut ne jamais entrer dans la porte « ?! » : la suite est perdue sans pénalité. Une promesse non tenue n'est une faute que si on la **rompt** en choisissant. |
| **Variantes** | Une suite peut avoir des **variantes** de texte et de chiffres selon le drapeau (« Dame sacrifiée » ou « pion avancé »). C'est **un seul** événement du catalogue. |

### 1.9 Solo et duo

- **Solo** : tout est jouable seul. Les événements propres au duo n'existent pas ; les variantes en duo sont ignorées.
- **Duo, règle générale** : les deux joueurs voient **le même événement** au même moment et chacun choisit.
  - **Choix individuel** (lueurs, objets, unités, ★, mana) : chacun résout **son** choix, avec **ses** gains (les offres sont séparées, comme le butin). Deux joueurs peuvent prendre deux choix différents.
  - **Choix commun** (Voile, Rival, Intérêt du duc, prochain combat adverse) : l'effet s'applique **une seule fois**. Si les deux joueurs ont pris des choix communs différents, c'est le **vote et veto** de `pistes-fun.md` idée 8 : le choix de la graine l'emporte, celui qui a cédé garde son jeton, celui qui a imposé le brûle.
  - **Dés** : si les deux joueurs prennent le **même** choix à risque, **un seul tirage** est fait, commun. S'ils prennent deux choix différents, un tirage chacun.
  - **Rivals** : une pénalité sur « le Rival » touche **le côté du joueur qui a choisi** ; un budget du Rival s'applique aux deux côtés si le choix est commun.
- **Événements propres au duo** : §3. Pondérés pour apparaître **au moins une fois par run** (§3.1).

### 1.10 Repères de valeur (à recaler par le `balance-designer`)

Une « salle simple » vaut environ **6 points** pour un joueur raisonnable. Barème de départ, **ordres de grandeur** :

| Gain ou perte | Points |
|---|---|
| 1 lueur | 1 |
| Un objet commun | 7 |
| Une relique | 14 |
| 1 point de Voile | 3 |
| +1 ★ sur une unité du plateau | 6 |
| Une unité de coût 1 ou 2 | 3 |
| +10 mana de départ (équipe) | 2 |
| Une relance gratuite | 1 |
| Rival : −30 % de budget à son prochain achat | 4 (acte 1) à 8 (actes 2 et 3) |
| Intérêt du duc +1 | −3 (+1 est un coût) ; −1 vaut +3 |
| Un ennemi +1 ★ au prochain combat | −4 |

Chaque événement vise : **meilleur choix ≈ +6**, **choix à risque ≈ le même, avec variance**, **jamais** un choix dominant sans contrepartie. Plafond : **6 de Voile perdus par acte** au pire, par événements.

---

## 2. Catalogue : 24 événements

Légende de lecture.
- **Type** : aubaine, pari, échange, dilemme moral, rencontre, combat suivant, Rival, chaîne.
- **Pool** : exclusif (Salon, Bibliothèque ou Crypte) ou itinérant. **Poids** : 5 (rare), 8 (courant), 10 (fréquent) ; les suites de chaîne n'ont pas de poids (priorité).
- Texte d'ambiance : 2 ou 3 lignes, **sans aucun chiffre**. Colonne « Affiché » : ce que lit le joueur sous chaque bouton (56 caractères au plus).
- **Partir** n'est pas répété : il est dans **chaque** événement, sans effet.
- Les noms de personnages nouveaux (Bertrande, Pinchon, Frère Amadis) sont **proposés** : à valider par Woody.

### 2.0 Vue d'ensemble

| # | Identifiant | Nom | Acte | Type | Pool | Rival ? |
|---|---|---|---|---|---|---|
| 1 | `salon.ratelier` | Le râtelier du hall | 1 | Aubaine | Salon | |
| 2 | `salon.des` | Les dés du majordome | 1 | Pari | Salon, Bibliothèque | |
| 3 | `salon.bertrande` | La promesse de Bertrande | 1 | Rencontre, dilemme, **chaîne A** | Salon | |
| 4 | `salon.echiquier` | L'échiquier du petit salon | 1 | Rival, **chaîne B** | Salon | Intérêt |
| 5 | `salon.chambre_froide` | La chambre froide | 1 | Échange | Salon | |
| 6 | `salon.portrait` | Le portrait du duc | 1 | Rival | Salon | Intérêt |
| 7 | `salon.dalles` | Les dalles fendues | 1 | Combat suivant | Salon, Bibliothèque | Étoile |
| 8 | `salon.visiteur` | Le visiteur égaré | 1 | Rencontre | Salon | |
| 9 | `biblio.partie` | La partie reprend | 2 | **Chaîne B** (suite), Rival | Suite | Budget |
| 10 | `biblio.pinchon` | Pinchon, colporteur | 2 | Échange, **chaîne C** | Bibliothèque | |
| 11 | `biblio.copiste` | Le copiste des coups | 2 | Rival (plan, adaptation) | Bibliothèque | Plan |
| 12 | `biblio.registre` | Le registre des départs | 2 | Rencontre (Orélie), **Revenants** | Bibliothèque | Revenants |
| 13 | `biblio.grimoire` | Le grimoire qui murmure | 2 | Pari | Bibliothèque | |
| 14 | `biblio.dime` | La dîme du Silence | 2 | Dilemme moral | Bibliothèque, Crypte | Budget |
| 15 | `biblio.gobelin` | Un gobelin dans les rayonnages | 2 | Dilemme moral | Bibliothèque | |
| 16 | `biblio.cadran` | Le cadran arrêté | 2 | Combat suivant | Bibliothèque | Étoile |
| 17 | `crypte.medaillon` | Le médaillon | 3 | **Chaîne A** (suite) | Suite | |
| 18 | `crypte.pinchon` | Pinchon revient | 3 | **Chaîne C** (suite) | Suite | |
| 19 | `crypte.amadis` | Frère Amadis | 3 | Rencontre, dilemme moral | Crypte | Budget |
| 20 | `crypte.pacte` | Le pacte du premier duc | 3 | Rencontre (Orsolf), sacrifice | Crypte | Revenants |
| 21 | `crypte.forge` | La forge funéraire | 3 | Échange | Crypte | |
| 22 | `crypte.pillage` | Les tombes pillées | 3 | Rival (affaiblir) | Crypte | Budget, Intérêt |
| 23 | `crypte.sarcophage` | Le sarcophage vide | 3 | Pari | Crypte | |
| 24 | `crypte.reliquaire` | Le reliquaire intact | 3 | Aubaine | Crypte | |

Couverture : 3 aubaines (1, 8, 24), 4 paris (2, 13, 23, et la partie d'échecs 9), 4 échanges (5, 10, 21, 14), 6 dilemmes moraux (3, 14, 15, 17, 19, 20), 6 rencontres (3, 8, 12, 19, 20, 4), 4 événements de prochain combat (5, 7, 16, 22), **9 événements qui touchent le Rival** (4, 6, 7, 9, 11, 14, 16, 19, 22), 3 chaînes. Un même événement porte plusieurs types.

---

### 2.1 Acte 1 — Le Salon

**1. Le râtelier du hall** `salon.ratelier` · aubaine · exclusif Salon · poids 5 · aucune condition

> Un râtelier d’armes, toutes rouillées sauf une. Quelqu’un l’astique encore, la nuit. Personne n’a voulu dire qui.

| Choix | Affiché |
|---|---|
| Prendre l’arme luisante | Un objet d’Arme commun. |
| Tout emporter | Arme + Parure. 50 % : il s’écroule, Voile −3. |

**Duo.** Un objet par joueur. « Tout emporter » pris par les deux : un seul tirage, le Voile n'est perdu qu'une fois.

**2. Les dés du majordome** `salon.des` · pari · Salon et Bibliothèque (poids 8 dans le Salon, 4 en Bibliothèque) · condition : au moins 3 lueurs

> Le majordome n’a plus de mains, seulement des phalanges, mais il agite très bien le cornet. « La maison perd rarement, dit-il. Elle perd avec élégance. »

| Choix | Affiché |
|---|---|
| Miser 3 lueurs | 50 % : +6 lueurs, sinon −3 lueurs. |
| Miser 8 lueurs | 40 % : +16 lueurs, sinon −8 lueurs. |

**Duo.** On peut miser à deux sur **un seul jet** : mises et gains s'additionnent, chacun garde sa part.

**3. La promesse de Bertrande** `salon.bertrande` · rencontre, dilemme · **chaîne A, départ** · exclusif Salon · poids 8

> Une gouvernante en tablier vous époussette l’épaule d’une main qui ne touche rien. « Mon médaillon est resté dans la crypte, près d’Orsolf. Jamais pu le lui rendre. »

| Choix | Affiché |
|---|---|
| Promettre, gratuitement | Voile +2. Suite à la Crypte : tenir parole rapporte. |
| Promettre, contre salaire | +6 lueurs. Suite à la Crypte : elle rapporte moins. |

Pose `bertrande=free` ou `bertrande=paid`. La suite est **annoncée** au début de l'acte 3 (« ?! »). Suite : `crypte.medaillon`.
**Duo.** La promesse engage le groupe, un seul drapeau ; « contre salaire » donne +6 lueurs à **chaque** joueur.

**4. L’échiquier du petit salon** `salon.echiquier` · Rival, chaîne · **chaîne B, départ** · exclusif Salon · poids 8

> Une partie d’échecs, abandonnée au trente et unième coup. Sous la tour, un mot : « Jouez, ou je jouerai pour vous. — V. »

| Choix | Affiché |
|---|---|
| Avancer un pion | +3 lueurs. Suite à la Bibliothèque. |
| Sacrifier la Dame | −4 lueurs, Intérêt du duc +1. Suite : elle paie. |

Pose `echiquier=safe` ou `echiquier=bold`. Suite : `biblio.partie`. L'Intérêt du duc s'applique à partir du prochain round.
**Duo.** Choix **commun** (Intérêt et suite) : si les joueurs divergent, vote et veto.

**5. La chambre froide** `salon.chambre_froide` · échange · exclusif Salon · poids 8

> Quelqu’un dort ici, sous trois couvertures et une toile d’araignée. Il ne ronfle pas, mais l’air est plus doux près de lui.

| Choix | Affiché |
|---|---|
| Dormir un instant | Voile +3. Pas de revenu de base au prochain round. |
| Veiller le dormeur | +20 mana de départ (équipe). 30 % : Voile −1. |

Grisé : « Dormir » si le Voile est au maximum.
**Duo.** Le lit n'a qu'une place : « Dormir » est pris par **un seul** joueur ; le Voile est soigné pour deux, mais **seul le dormeur** perd son revenu de base.

**6. Le portrait du duc** `salon.portrait` · Rival · exclusif Salon · poids 8

> Le duc vous suit des yeux depuis son cadre doré. Quelqu’un a griffonné une moustache. Il n’a pas l’air de vouloir se venger. Pas encore.

| Choix | Affiché |
|---|---|
| Lui tirer la langue | +6 lueurs. Intérêt du duc +1. |
| S’incliner bien bas | −3 lueurs. Intérêt du duc −1. |

Grisé : « S'incliner » si l'Intérêt est à 0. C'est le **bouton de difficulté** du jeu, sous forme d'événement : le joueur règle lui-même la pression.
**Duo.** L'Intérêt est commun, borné à ±1 par événement : deux langues tirées valent +1, pas +2 (mais +6 lueurs **chacun**).

**7. Les dalles fendues** `salon.dalles` · combat suivant · Salon et Bibliothèque (poids 8 / 4) · aucune condition

> Les dalles du couloir sont fendues d’une ligne trop droite pour être un accident. De l’autre côté, quelqu’un s’impatiente poliment.

| Choix | Affiché |
|---|---|
| Passer en force | +8 lueurs. Un ennemi +1 ★ au prochain combat. |
| Longer le mur | +3 lueurs. 25 % : une dalle cède, Voile −1. |

**Duo.** Chacun choisit pour son côté du Rival : le « +1 ★ » touche **le côté** de celui qui est passé en force.

**8. Le visiteur égaré** `salon.visiteur` · rencontre · exclusif Salon · poids 8 · condition : une place libre sur le banc (pour le premier choix)

> Il tient son chapeau à deux mains, comme un homme qui a oublié pourquoi. « Je suis venu pour une partie, dit-il. Il y a combien de temps, déjà ? »

| Choix | Affiché |
|---|---|
| L’emmener | Une unité de coût 1 ou 2, tirée au hasard, sur le banc. |
| Lui montrer la sortie | +3 lueurs et 1 relance gratuite à la boutique. |

Si le joueur **vend** plus tard cette unité, le Rival peut la reprendre comme **Revenant** : la règle générale, aucun cas particulier.
**Duo.** Chacun reçoit **sa** réponse ; deux joueurs qui prennent « l'emmener » reçoivent deux unités distinctes.

---

### 2.2 Acte 2 — La Bibliothèque

**9. La partie reprend** `biblio.partie` · **chaîne B, suite** · Rival · tirée **seulement** si `echiquier ∈ {safe, bold}`

Deux variantes, un seul événement. La suite est **annoncée** (« ?! : l’échiquier a changé de pièce »).

> **Variante « Dame sacrifiée »** : L’échiquier a changé de pièce : on l’a posé sur un pupitre de la Bibliothèque. Le duc a gardé votre Dame dans sa poche. Il vous laisse le trait.

| Choix | Affiché |
|---|---|
| Annoncer le mat | 60 % : +12 lueurs, Rival −50 % budget. Sinon Intérêt +1. |
| Offrir la nulle | +4 lueurs. |

> **Variante « Pion avancé »** : La partie vous attend sur un pupitre, au coup trente-huit. Le duc n’a pas bougé depuis votre pion. Dame Orélie tient le score d’une belle écriture.

| Choix | Affiché |
|---|---|
| Pousser l’avantage | 50 % : +4 lueurs, Rival −20 % budget, sinon −2 lueurs. |
| Proposer la nulle | +4 lueurs. |

Le chemin audacieux **coûte** plus au départ et **rapporte** plus ici (budget du Rival à son prochain achat). **Duo.** Choix commun (budget du Rival) : vote et veto.

**10. Pinchon, colporteur** `biblio.pinchon` · échange · **chaîne C, départ** · exclusif Bibliothèque · poids 8 · condition : au moins 1 lueur

> Pinchon pousse sa charrette entre les rayonnages en criant : « Reliures, rabais, sorts garantis ! » La charrette sent la poussière et un peu le soufre.

| Choix | Affiché |
|---|---|
| Acheter un objet | −8 lueurs. Un objet commun au choix parmi 2. |
| Lui prêter 6 lueurs | 70 % : 12 lueurs rendues à la Crypte, sinon perdues. |

Le prêt pose `pinchon=loan`. Le tirage des 70 % est fait **à la suite** (`crypte.pinchon`), et non ici : le pourcentage est annoncé dès maintenant, le dé est jeté plus tard.
**Duo.** Chacun peut prêter ; les remboursements sont individuels.

**11. Le copiste des coups** `biblio.copiste` · Rival (plan, adaptation) · exclusif Bibliothèque · poids 8

> Un Restant copie des parties à la plume, sans lever la tête. « Ce sont les coups du duc, dit-il. Les prochains, aussi. Je peux vous les lire. »

| Choix | Affiché |
|---|---|
| Lire le plan de la Crypte | Plan de l’acte 3 révélé. Boutique à 4 offres, 1 fois. |
| Brouiller ses copies | Le Rival ignore votre plateau 1 fois. 25 % : Intérêt +1. |

« Ignore votre plateau » : le **bonus d'adaptation** du Rival (`rival.md` §3.6) est mis à zéro pour son prochain achat. Le plan du prochain acte vient déjà du flux `rival/act-{A}/plan` : on le calcule plus tôt, sans rien tirer de nouveau.
**Duo.** Commun. Le plan révélé l'est pour les deux.

**12. Le registre des départs** `biblio.registre` · rencontre (Dame Orélie), **Revenants** · exclusif Bibliothèque · poids 10 · condition : au moins 1 unité vendue dans la run **ou** au moins 1 Revenant en attente

> Dame Orélie tient le registre de ceux qui sont partis. D’une plume fine, elle vient d’y ajouter l’une des vôtres. « Elle reviendra, dit-elle. Ils reviennent tous. »

| Choix | Affiché |
|---|---|
| Racheter la page | −5 lueurs. Un de vos Revenants revient sur le banc. |
| Effacer la ligne | −2 lueurs. Vos 2 prochaines ventes sans Revenant. |
| Y inscrire un nom | +8 lueurs. Une unité du banc passe chez le Rival. |

Conditions de choix : « Racheter » demande un Revenant en attente ; « Y inscrire » une unité sur le banc. Le Revenant livré garde ses ★ et perd ses objets (règle de `pistes-fun.md` idée 10).
**Duo.** Le registre est **individuel** : on ne rachète que ses propres Revenants.

**13. Le grimoire qui murmure** `biblio.grimoire` · pari · exclusif Bibliothèque · poids 8

> Un grimoire s’est ouvert tout seul sur un pupitre. Il murmure votre nom, avec le sérieux d’un notaire. On voit bien qu’il aimerait être lu à voix haute.

| Choix | Affiché |
|---|---|
| Lire à voix haute | 40 % : une relique, sinon Voile −3. |
| Lire en silence | +10 mana de départ (équipe) au prochain combat. |

La relique est « non possédée » et **jamais** une relique signature de boss. Si toutes sont prises : un objet commun.
**Duo.** « À voix haute » : le lecteur reçoit la relique, mais le Voile perdu est **commun**. Si les deux lisent, deux tirages, deux reliques éventuelles.

**14. La dîme du Silence** `biblio.dime` · dilemme moral · Bibliothèque et Crypte (poids 8 / 4) · aucune condition

> Un prêtre en robe rouge secoue un tronc devant la porte. « Une pièce pour le Silence, mes enfants. Il passera plus vite. » Il sourit comme un homme qui connaît la fin.

| Choix | Affiché |
|---|---|
| Payer la dîme | −5 lueurs. Voile +4. Rival +15 % de budget. |
| Vider le tronc | +9 lueurs, Intérêt +1. 40 % : les gardes, Voile −2. |

Le soin est **réel**, et c'est le piège : l'Église du Silence aide à tenir… en nourrissant l'adversaire. Aucune vérité n'est dite : le joueur sait le prix, pas le mensonge.
**Duo.** « Payer » est commun (Rival) : un seul +15 %, même si les deux paient ; chacun paie ses 5 lueurs.

**15. Un gobelin dans les rayonnages** `biblio.gobelin` · dilemme moral · exclusif Bibliothèque · poids 8

> Un gobelin à l’air de fouineur remplit sa besace de reliures dorées. Il vous voit, se fige et dit : « Je range. » Il ne range pas.

| Choix | Affiché |
|---|---|
| Le dénoncer | +6 lueurs (Orélie est reconnaissante). |
| L’aider à emballer | Un objet commun. 40 % : on vous surprend, Voile −2. |
| Lui dire « frère » | Un gobelin (coût 1) au banc. Il faut 2 gobelins en jeu. |

« Frère » est **grisé** sans 2 unités du Peuple gobelin en jeu (synergie `gobelins`, comptée sur tout le plateau en duo).
**Duo.** Le troisième choix compte les gobelins des **deux** moitiés ; la recrue va à celui qui l'a choisi.

**16. Le cadran arrêté** `biblio.cadran` · combat suivant · exclusif Bibliothèque · poids 8

> Un cadran sur la cheminée s’est arrêté à minuit moins une. Dessous, un mot : « Ne pas remonter. » Quelqu’un a barré « ne pas ».

| Choix | Affiché |
|---|---|
| Remonter le cadran | +20 mana de départ (équipe). Un ennemi +1 ★. |
| Le remonter à moitié | +10 mana de départ (équipe). Rien d’autre. |

Le bon choix dépend de l'**aperçu ennemi** : face à un rang arrière fragile, un ennemi +1 ★ coûte peu.
**Duo.** Chacun remonte pour **son côté** : mana de son équipe, étoile sur **son** côté du Rival.

---

### 2.3 Acte 3 — La Crypte

**17. Le médaillon** `crypte.medaillon` · **chaîne A, suite** · tirée **seulement** si `bertrande ∈ {free, paid}` · annoncée « ?! »

> Le médaillon pèse moins que l’air. Le Gisant dort sous sa pierre, une main sur la poitrine, comme s’il attendait qu’on lui rapporte quelque chose.

Variante **gratuite** (`free`) :

| Choix | Affiché |
|---|---|
| Le poser sur la tombe | Voile +4 et +15 mana de départ (équipe). |
| Le vendre | +10 lueurs. Voile −2 : les fantômes savent. |

Variante **salariée** (`paid`) :

| Choix | Affiché |
|---|---|
| Le poser sur la tombe | Voile +2. |
| Le vendre | +10 lueurs. Voile −3 : elle vous a payé. |

Tenir parole rapporte plus à celui qui a **promis gratuitement**. Rompre coûte plus à celui qui s'est **fait payer**. C'est la chaîne la plus **morale** du catalogue : aucune route n'est interdite, aucune n'est gratuite.
**Duo.** Choix commun (Voile) ; si les deux joueurs divergent (« poser » contre « vendre »), vote et veto.

**18. Pinchon revient** `crypte.pinchon` · **chaîne C, suite** · tirée **seulement** si `pinchon=loan` · annoncée « ?! »

Le dé (70 %) est jeté **à l'ouverture**, avec la clé `event/roll/crypte.pinchon/loan/{joueur}`. Deux textes :

> **Il est là.** Pinchon vous attendait devant un cercueil transformé en comptoir. La caisse est intacte. Lui aussi, ce qui est plus surprenant.

| Choix | Affiché |
|---|---|
| Reprendre son dû | +12 lueurs. |
| Prendre la marchandise | Un objet commun et +6 lueurs. |

> **Il n’est plus là.** Un manteau de colporteur est plié sur un sarcophage, avec un mot : « Parti en tournée. » La caisse n’y est pas.

| Choix | Affiché |
|---|---|
| Fouiller le manteau | +3 lueurs. |
| Garder le manteau | Un objet de Parure commun. |

Le pourcentage a été annoncé en acte 2 : aucune surprise injuste, seulement le dé.
**Duo.** Chaque prêteur a son dé.

**19. Frère Amadis** `crypte.amadis` · rencontre, dilemme moral · exclusif Crypte · poids 8

> Un prêtre en rouge, à genoux, ressoude les scellés d’un sarcophage avec de la cire et beaucoup de prières. « Chut, dit-il. Il est presque réveillé. Je n’ai pas fini. »

| Choix | Affiché |
|---|---|
| Le laisser finir | +8 lueurs. Rival +15 % de budget. |
| Briser les scellés | Voile −2. Rival −30 % de budget. |
| Demander où frapper | +20 mana de départ à 1 unité. 50 % : Voile −1. |

C'est l'Église du Silence qui **relève** Orsolf (`run-long.md` §2.3) : le joueur n'en sait pas plus. « Où frapper » est la seule route qui **apprend** quelque chose sans choisir un camp.
**Duo.** « Où frapper » donne le mana à une unité **de chacun** ; le Voile éventuel est commun.

**20. Le pacte du premier duc** `crypte.pacte` · rencontre (Orsolf), sacrifice · exclusif Crypte · poids 5 · condition : au moins 1 unité sur le banc (premier choix)

> Le Gisant ne parle pas. Mais dans la pierre de son lit, une voix de basse propose un marché : « Un nom contre une force. Le nom, je le garde. »

| Choix | Affiché |
|---|---|
| Donner un nom | +1 ★ à une unité. L’unité donnée devient Revenant. |
| Donner du souffle | +1 ★ à une unité. Voile −2. |

L'unité donnée (banc) est **perdue** et créée comme **Revenant** : le Rival pourra la jouer contre le joueur (règles des Revenants : un par round, sans objets, jamais plus de ★ que l'unité). Orsolf ne se bat pas : il **se souvient**.
**Duo.** Chacun conclut le pacte à son compte ; le Revenant porte le nom de son ancien propriétaire.

**21. La forge funéraire** `crypte.forge` · échange · exclusif Crypte · poids 8 · condition : 2 objets communs (équipés ou en Malle) pour le premier choix

> Une forge froide au fond d’un caveau : on y fondait le plomb des cercueils. Le marteau est resté sur l’enclume, comme si l’ouvrier était juste sorti.

| Choix | Affiché |
|---|---|
| Fondre deux objets | 2 objets communs rendus : une relique au choix parmi 2. |
| Forger du neuf | −8 lueurs. Un objet commun au choix parmi 3. |

Une relique n'est jamais proposée aux **deux** joueurs en même temps (règle d'`equipements.md` §2.2).
**Duo.** Chacun fond **ses** objets.

**22. Les tombes pillées** `crypte.pillage` · Rival (affaiblir) · exclusif Crypte · poids 8

> Le long mur de niches : dans chacune, un squelette en armure, rangé comme un manteau au vestiaire. C’est ici que le duc range son armée. Personne ne garde.

| Choix | Affiché |
|---|---|
| Piller les niches | Rival −35 % budget. 40 % : réveil des morts, Voile −3. |
| Voler un casque | +6 lueurs. Intérêt du duc +1. |

**Duo.** Choix commun : le budget du Rival baisse pour les **deux** côtés. Le Voile éventuel est commun.

**23. Le sarcophage vide** `crypte.sarcophage` · pari · exclusif Crypte · poids 8

> Un sarcophage ouvert, vide, avec un coussin. On dirait que l’occupant est parti en voyage, ou que quelqu’un l’a invité à se lever.

| Choix | Affiché |
|---|---|
| Fouiller le fond | 30 % : +1 ★ · 40 % : +8 lueurs · 30 % : Voile −2 |
| Prendre le coussin | +3 lueurs. |

**Duo.** Un tirage par joueur qui fouille ; le Voile perdu est commun.

**24. Le reliquaire intact** `crypte.reliquaire` · aubaine · exclusif Crypte · poids 5

> Un reliquaire a échappé aux pilleurs, faute de les avoir intéressés : il est laid, et lourd. À l’intérieur, quelque chose cliquette doucement.

| Choix | Affiché |
|---|---|
| L’ouvrir | Un objet commun. |
| Le fondre | +9 lueurs. |
| Y laisser une offrande | −3 lueurs. Voile +2. |

**Duo.** Un reliquaire par joueur. « Y laisser une offrande » soigne le Voile commun **une fois** quel que soit le nombre d'offrandes.

---

## 3. Les 3 événements propres au duo

### 3.1 Règles

- Ils n'existent **qu'à deux joueurs** et s'ajoutent aux 24. Un par acte (Salon, Bibliothèque, Crypte).
- Poids **14** (un événement courant a 8) : ils tombent plus souvent. **Garantie** : si aucun événement duo n'a été vu à la fin de l'acte 2, `duo.urne` est tiré en priorité au premier « ? » de l'acte 3 (donc **au moins un par run**).
- Ils racontent trois façons de coopérer : **décider** (qui reçoit ?), **donner** (récompenser le don), **sacrifier** (offrir ce qu'on a de plus cher).
- Aucun d'eux ne **pénalise** un joueur seul : le pire qui puisse arriver est une dispute amicale.
- Solo : ces événements n'existent pas. Aucune version « compagnon » n'est nécessaire pour la première livraison (variante possible plus tard : l'idée du compagnon de `pistes-fun.md` §3.3).

### 3.2 `duo.cle` — La clé unique (Salon) · décision à deux · poids 14

> Un coffre, une clé, deux voyageurs. La serrure est ancienne et très diplomate : elle ne s’ouvre que si l’on s’est mis d’accord, ou si l’on a menti avec aplomb.

| Choix | Affiché |
|---|---|
| Désigner un bénéficiaire | Le coffre va à celui que vous désignez tous deux. |
| Forcer la serrure | 50 % : un objet commun chacun, sinon Voile −2. |

Résolution de « Désigner » :
- les deux nomment **le même** joueur : il reçoit un objet commun, l'autre **+6 lueurs** ;
- les deux se nomment **eux-mêmes** : la graine tranche ; le perdant reçoit **+3 lueurs** et **garde** son jeton de veto, le gagnant le brûle ;
- les deux nomment **l'autre** : « il y a des politesses qui se paient » : le coffre se change en pièces, **+5 lueurs chacun**.

### 3.3 `duo.livre` — Le Grand Livre des dons (Bibliothèque) · dons · poids 14

> Dame Orélie a ouvert un registre à deux colonnes : « Donné » et « Reçu ». Elle trouve le déséquilibre indécent et propose, avec une petite prime, de l’effacer.

| Choix | Affiché |
|---|---|
| Offrir à l’autre | Une unité, un objet ou 5 lueurs. +3 lueurs pour vous. |
| Garder pour soi | +2 lueurs. |

Si **les deux** offrent, la prime passe à **+5 lueurs chacun** : le don mutuel est le meilleur résultat, mais chacun doit **faire le premier pas**. Le don est une commande de don **existante** (unité du banc, objet de la Malle ou lueurs) : la prime est la seule nouveauté.

### 3.4 `duo.urne` — L’urne des adieux (Crypte) · sacrifices · poids 14

> Une urne de marbre, deux noms encore à graver. Ici, on offre ce qu’on a de plus cher, et on regarde l’autre dans les yeux en le faisant.

| Choix | Affiché |
|---|---|
| Offrir une unité | L’autre prend une relique. Votre unité : Revenant. |
| Offrir 3 de Voile | L’autre gagne +1 ★ sur une unité. Voile −3 (commun). |

- « Offrir 3 de Voile » exige l'**accord** du partenaire (il paie aussi). Le refus ne coûte rien.
- Le sacrifice d'unité donne un **Revenant** : l'unité est jouée **contre** le duo plus tard, avec un poids narratif fort (« tu as donné Thierry pour moi »).
- La relique offerte compte dans la limite de **2 reliques par run** venant d'événements.

---

## 4. Structure de données proposée (pour Codex)

Principe : un événement est une **donnée**, pas du code. Un petit interpréteur applique des **effets** typés. Aucune chaîne de caractère affichée n'est dans la donnée : tout passe par des **clés de localisation**.

### 4.1 Types

```text
EventDefinition
  Id            string        "salon.des"            identifiant stable (jamais renommé)
  Kind          enum          Boon | Gamble | Trade | Dilemma | Meeting | NextFight | Rival | ChainStart | ChainFollow | Duo
  Acts          int[]         [1,2]                  actes où il peut tomber
  Weight        int           8                      poids dans la permutation ; surcharge par acte : Weights[act]
  Weights       int[]         [8,4]                  facultatif, un poids par acte de Acts
  Conditions    Condition[]   conditions d'entrée de l'événement (pool)
  Mode          enum          Both | Solo | Duo
  Variants      Variant[]     facultatif : textes et choix selon un drapeau (chaînes, §4.4)
  Choices       Choice[]      2 ou 3 choix (Partir est implicite, jamais déclaré)
  FollowUp      FollowUp      facultatif : drapeau posé et événement attendu (§4.4)
  QuipKeys      string[]      facultatif : répliques de héros (peikko, ...)

Choice
  Id            string        "c1"
  Scope         enum          PerPlayer | Shared     (§1.9)
  Requires      Condition[]   condition du CHOIX (grisé sinon) : lueurs, Voile, unité, objets
  Outcomes      Outcome[]     1 issue sûre, ou 2 à 3 issues dont les Chance somment à 100
  
Outcome
  Chance        int           0..100 (multiple de 5)
  Effects       Effect[]
  ResultKey     string        clé de la ligne de résultat

Effect
  Kind          enum          (voir §4.2)
  Amount        int           valeur entière signée
  Target        enum          Self | Partner | Both | Team | Rival
  Param         string        objet, rareté, drapeau, unité...
  
Condition
  Kind          enum          (voir §4.3)
  N             int           seuil
  Key, Value    string        drapeau, valeur, identifiant de synergie, rareté
  
FollowUp
  Flag          string        "bertrande"
  Value         string        "free" | "paid"
  EventId       string        "crypte.medaillon"
  Act           int           acte visé
```

### 4.2 Effets (`EffectKind`)

| Kind | Mécanisme réutilisé | Param |
|---|---|---|
| `Glints` | Lueurs du joueur (±) | |
| `Veil` | Voile commun (±, jamais sous 1) | |
| `GainItem` | Objet commun dans la Malle | `Common`, `Weapon`, `Adornment`, ou « au choix parmi n » (`Pick`) |
| `GainRelic` | Relique non possédée, hors signatures de boss | `Pick` (parmi 2 ou 3) |
| `LoseItems` | 2 objets communs rendus (échange) | |
| `GainUnit` | Une unité tirée au hasard dans le pool, sur le banc | `Cost: 1..2`, ou `Synergy: gobelins` |
| `LoseUnit` | Une unité du banc, choisie par le joueur | |
| `StarUp` | +1 ★ sur une unité du plateau choisie | |
| `StartMana` | Mana de départ pour le prochain combat | `Team` ou `Unit` |
| `EnemyStar` | Une unité ennemie déjà composée gagne +1 ★ | côté du joueur |
| `RivalBudgetPct` | Budget du Rival à son prochain achat (± %) | |
| `RivalInterest` | Intérêt du duc (±1) | |
| `RivalIgnoreBoard` | Adaptation du Rival nulle à son prochain achat | |
| `RevealPlan` | Révèle le plan du Rival d'un acte | `Act` |
| `FreeRerolls` | Relances gratuites de la prochaine boutique | |
| `ShopOffers` | Offres de la prochaine boutique (−1) | |
| `SkipBaseIncome` | Pas de revenu de base au prochain round | |
| `RevenantCreate` | Crée un Revenant depuis une unité perdue | |
| `RevenantRecover` | Un Revenant du Rival revient sur le banc | |
| `RevenantSuppress` | Les n prochaines ventes ne créent pas de Revenant | |
| `GiveToPartner` | Don existant (unité, objet, lueurs) | |
| `SetFlag` | Pose un drapeau de chaîne | `Key`, `Value` |

### 4.3 Conditions (`ConditionKind`)

`MinGlints`, `MinVeil` (grise les choix qui font perdre du Voile : `Veil > N`), `VeilBelowMax`, `BenchUnit`, `BenchFree`, `ItemsInChest` (n objets communs, équipés ou non), `SynergyCount` (Id, N), `InterestAtLeast`, `UnitsSold` (n), `RevenantsPending` (n), `RelicsLeft` (n), `Flag` (Key, Value), `Duo`, `Solo`.

### 4.4 Chaînes et variantes

```text
FollowUp (dans le choix de départ, par issue)
    SetFlag  bertrande = "free"
    FollowUp { EventId: "crypte.medaillon", Act: 3, Flag: "bertrande" }

Variant (dans la suite)
    When      Flag bertrande == "free"
    TextKey   event.crypte.medaillon.text         (le même texte : variante de chiffres seulement)
    Choices   [...]                                (choix et issues propres à la variante)
```

Si le drapeau existe au début de l'acte visé, l'événement est **forcé** dans une des deux salles « ? » (« ?! »). Sinon l'événement n'est **jamais** tiré (condition `Flag`).

### 4.5 Exemples

```json
{
  "id": "salon.des",
  "kind": "Gamble",
  "acts": [1, 2],
  "weights": [8, 4],
  "conditions": [{ "kind": "MinGlints", "n": 3 }],
  "choices": [
    {
      "id": "c1", "scope": "PerPlayer",
      "requires": [{ "kind": "MinGlints", "n": 3 }],
      "outcomes": [
        { "chance": 50, "effects": [{ "kind": "Glints", "amount": 6, "target": "Self" }], "resultKey": "event.salon.des.c1.win" },
        { "chance": 50, "effects": [{ "kind": "Glints", "amount": -3, "target": "Self" }], "resultKey": "event.salon.des.c1.lose" }
      ]
    },
    {
      "id": "c2", "scope": "PerPlayer",
      "requires": [{ "kind": "MinGlints", "n": 8 }],
      "outcomes": [
        { "chance": 40, "effects": [{ "kind": "Glints", "amount": 16, "target": "Self" }], "resultKey": "event.salon.des.c2.win" },
        { "chance": 60, "effects": [{ "kind": "Glints", "amount": -8, "target": "Self" }], "resultKey": "event.salon.des.c2.lose" }
      ]
    }
  ]
}
```

```json
{
  "id": "salon.bertrande",
  "kind": "ChainStart",
  "acts": [1],
  "weight": 8,
  "choices": [
    {
      "id": "c1", "scope": "Shared",
      "outcomes": [{
        "chance": 100,
        "effects": [
          { "kind": "Veil", "amount": 2, "target": "Both" },
          { "kind": "SetFlag", "key": "bertrande", "value": "free" }
        ],
        "followUp": { "eventId": "crypte.medaillon", "act": 3, "flag": "bertrande" }
      }]
    }
  ]
}
```

### 4.6 État de run à sauvegarder

```text
EventState (dans la sauvegarde de run ; la version doit être coordonnée avec celle de la carte)
  Seen          string[]               identifiants déjà ouverts
  Flags         map<string,string>     drapeaux de chaîne
  Pending       FollowUp[]             suites attendues (acte, identifiant)
  Rooms         MysteryRoom[]          round, état (Cachée, Ouverte, Quittée), identifiant d'événement une fois ouvert
  RelicsFromEvents int                 plafond de 2 par run
```

Seule la **graine** et les **commandes** sont sauvegardées : la permutation de chaque acte, l'emplacement des salles et chaque dé se **recalculent**.

### 4.7 Commandes et tests

Commandes : `EnterMystery(roomId)`, `ChooseEventOption(eventId, choiceId, params)` (`params` : unité, objet, joueur désigné), `LeaveEvent(eventId)` (équivaut au choix Partir). En duo, un choix `Shared` demande deux `ChooseEventOption` concordants, sinon la règle du vote et du veto s'applique.

Tests proposés :

| Test | Vérifie |
|---|---|
| `SameSeedSameEvents` | Même graine et mêmes commandes : mêmes événements, mêmes issues, sur 200 graines |
| `NoEventTwice` | Aucun identifiant de `Seen` ne se retire deux fois dans une run |
| `PoolByAct` | Un événement exclusif ne sort jamais hors de son acte ; les itinérants ont le bon poids |
| `LeaveHasNoEffect` | Après « Partir », l'état de run (lueurs, Voile, objets, unités, Intérêt) est **identique** |
| `VeilNeverBelowOne` | Aucune issue ne descend le Voile sous 1 ; les choix concernés sont grisés |
| `ChanceIsDisplayed` | En mode visible, chaque issue à risque affiche sa probabilité et les `Chance` d'un choix somment 100 |
| `ChainFlagsAndAnnouncement` | Un drapeau posé en acte 1 fait apparaître « ?! » au bon acte ; sans drapeau, la suite ne sort jamais |
| `MysteryRoomsPlacement` | Exactement 2 salles « ? » par acte, jamais deux rounds de suite, jamais sur un round écrit |
| `MaxTwoRelicsFromEvents` | Jamais plus de 2 reliques issues d'événements par run |
| `DuoSharedChoices` | Un choix `Shared` aux issues différentes se résout par vote et veto |
| `NoNewMechanics` | Chaque `EffectKind` du catalogue figure dans le tableau §4.2 |

---

## 5. Textes d'interface et localisation

### 5.1 Clés

Tout texte est **dans une table de clés** (français d'abord, anglais ensuite) : jamais dans le code. Les nombres sont des paramètres `{0}`, `{1}` (pas de chiffres écrits dans le texte).

| Clé | Contenu |
|---|---|
| `event.{id}.name` | Nom de l'événement |
| `event.{id}.text` | Texte d'ambiance (2 à 3 lignes) |
| `event.{id}.v.{variante}.text` | Variante de texte (chaînes) |
| `event.{id}.{choix}.label` | Intitulé du bouton (28 caractères au plus) |
| `event.{id}.{choix}.risk` | Ligne « Affiché » (56 caractères au plus), **générée** à partir des effets quand c'est possible |
| `event.{id}.{choix}.{issue}` | Ligne de résultat après le dé (une phrase) |
| `event.{id}.quip.{heros}` | Réplique d'un héros (facultative) |
| `event.leave`, `event.leave.hint` | Bouton « Partir » et son info-bulle |

### 5.2 Textes d'interface (provisoires)

| Clé | Texte FR | Contexte |
|---|---|---|
| `door.mystery.title` | Salle mystère | Plaque de la porte « ? » |
| `door.mystery.reward` | Inconnue | À la place de la récompense |
| `door.mystery.hint` | Un événement vous attend. Vous pourrez toujours ressortir. | Info-bulle |
| `door.mystery.chain` | {0} vous attend. | Porte « ?! » (nom du personnage) |
| `door.mystery.chain.hint` | Une suite vous attend. Elle disparaît si vous passez votre chemin. | Info-bulle de « ?! » |
| `event.leave` | Partir | Bouton, dans chaque événement |
| `event.leave.hint` | Aucun effet. | Info-bulle |
| `event.risk.chance` | {0} % : {1}, sinon {2} | Format d'un pari à deux issues |
| `event.risk.triple` | {0} % : {1} · {2} % : {3} · {4} % : {5} | Format à trois issues |
| `event.grayed.glints` | Pas assez de lueurs. | Choix grisé |
| `event.grayed.veil` | Le Voile est trop bas. | Choix grisé (jamais mortel) |
| `event.grayed.bench` | Aucune unité sur le banc. | Choix grisé |
| `event.duo.wait` | En attente de votre partenaire. | Duo, choix commun |
| `event.duo.disagree` | Vous n’êtes pas d’accord : la graine tranche. | Duo, vote et veto |
| `event.result.dice` | Le dé est jeté… | Avant l'issue d'un pari |

### 5.3 Style d'écriture

- **Ton** : gothique et doux-amer, avec une pointe d'humour sec (dans l'esprit de « Votre tour. Faites-moi plaisir, jouez mal. »). La dernière phrase d'un texte sert de **chute**.
- **Longueur** : le texte d'ambiance tient en **3 lignes** (environ 170 caractères, y compris les espaces) ; un bouton en **28 caractères** ; une ligne « Affiché » en **56 caractères**, comme les annonces du Rival (`rival.md` §4.4).
- **Aucun chiffre** dans le texte d'ambiance : les chiffres sont dans les lignes « Affiché ».
- **Vocabulaire fixe** : *lueurs*, *Voile*, *avant-poste*, *banc*, *Revenant*, *Intérêt du duc*, *relique*, *objet commun*, *mana de départ*.
- **Personnages** : Varimas (le duc), Dame Orélie, Orsolf le Gisant (inchangés). Nouveaux, **proposés** : Bertrande (gouvernante, Restant), Pinchon (colporteur), Frère Amadis (prêtre de l'Église du Silence). Aucun nom de Warcraft, de FFX/FFXIV ou de Tolkien.
- **Pas de morale appuyée** : un dilemme montre deux prix, jamais « le bon choix ».
- **Art** (pour l'`art-director`) : une **vignette par décor** (Salon, Bibliothèque, Crypte) et un **pictogramme par type d'effet** (lueurs, Voile, objet, étoile, mana, Intérêt) suffisent pour la première livraison ; une illustration par événement viendra après validation.

---

## 6. Questions pour Woody et suite

### 6.1 Questions

1. **Fréquence.** Acceptes-tu **2 salles « ? » par acte** (6 par run, environ +3 minutes), ou préfères-tu plus rares (1 par acte) ou plus fréquentes (3) ?
2. **Voile.** Les événements peuvent faire perdre jusqu'à **3 de Voile** (jamais sous 1, 6 au plus par acte). Est-ce acceptable, ou le Voile doit-il rester un tabou des événements ?
3. **Suites annoncées.** Le « ?! » dévoile qu'une suite attend (pas son contenu). Préfères-tu cette lisibilité ou une vraie surprise (suite non annoncée) ?
4. **Intérêt du duc.** Les événements 4, 6, 11, 14, 22 font **monter ou baisser la jauge**. Veux-tu que le joueur règle sa difficulté ainsi (portrait du duc) ?
5. **Duo.** Les trois événements propres au duo te conviennent-ils ? Le meilleur candidat est-il la **clé unique** (décision) ou l'**urne** (sacrifice) ?
6. **Noms.** Bertrande, Pinchon et Frère Amadis te conviennent-ils ?
7. **Revenants.** Deux événements (12 et 20, plus l'urne) créent ou reprennent des Revenants : à garder seulement si Woody valide les Revenants (`pistes-fun.md` idée 10).

### 6.2 Suite (via `TASKS.md`, après validation)

- `balance-designer` : recaler les chiffres (§1.10), simuler la valeur de chaque choix, plafond de Voile par acte.
- `narrative-designer` : écrire les **lignes de résultat** de chaque issue (`event.{id}.{choix}.{issue}`), les répliques de héros et la version anglaise ; relire avec l'`art-director`.
- `gameplay-programmer` / Codex : table de données et interpréteur d'effets (§4), commandes, tests.
- `ui-developer` : fenêtre d'événement (texte, 2 ou 3 boutons, risque, Partir) et plaque des portes « ? » et « ?! ».
- `art-director` : vignettes par décor et pictogrammes d'effets.
- `qa-tester` : plan de test (répétition, Partir, duo, rechargement de partie).
