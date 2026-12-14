# #098 · Les Restants reprennent du service

Proposition à Woody · 14 décembre 2026 · 26 recrues, dont 16 inédites, et 8 familles. Aucun changement livré en jeu.

Dans le Manoir, certains morts attendent toujours la fin de leur service. Le pâtissier regrette un gâteau jamais servi. La souffleuse attend une réplique depuis cent ans. Leur regret dicte le geste qu’on veut faire en préparation.

[L’audit 0.23](../QA/etat-du-jeu-0.23.md) compte dix recrues pour 22 rounds. Le filtre `Cost > 0` de `PrototypeManor.CreateEngine` exclut héros, ennemis et invocations. Objectif après R5, donner envie de remplacer un titulaire même quand il a déjà deux étoiles.

## Dix idées à emprunter aux jeux

| Jeu et source | Principe | Pourquoi c’est amusant |
|---|---|---|
| [Super Auto Pets](https://superautopets.wiki.gg/wiki/Foods) | Une chute appelle un remplaçant qui peut tomber à son tour | On applaudit une série de catastrophes préparées avec soin. |
| [Super Auto Pets](https://superautopets.wiki.gg/wiki/Faint_Pets) | Déclencher une mort en boutique pour conserver son bénéfice | On hésite à garder son préféré ou à lui offrir une sortie magnifique. |
| [Super Auto Pets](https://superautopets.wiki.gg/wiki/Foods) | Nourrir individuellement une petite recrue | Un achat modeste devient la mascotte de la partie. |
| [Backpack Battles](https://store.steampowered.com/app/2427700/) | Organiser les objets dans un espace limité | Un déplacement gratuit peut valoir davantage qu’un achat. |
| [Backpack Battles](https://store.steampowered.com/app/2427700/) | Assembler deux trouvailles en équipement | Un objet médiocre devient la moitié d’une promesse. |
| [Balatro](https://store.steampowered.com/app/2379780/) | Des modificateurs changent les mains qu’on a intérêt à jouer | On se réjouit soudain de tirer ce qu’on jetait hier. |
| [Hearthstone Battlegrounds](https://news.blizzard.com/en-gb/article/23935322/26-2-patch-notes) | Greffer une machine même à plateau plein | On continue à construire son champion sans expulser un allié. |
| [Hearthstone Battlegrounds](https://news.blizzard.com/en-us/article/24244423/34-2-patch-notes-battlegrounds-arena-and-gameplay-updates) | Une mort améliore les futures offres | Perdre un combattant donne envie de revoir la boutique. |
| [Hearthstone Battlegrounds](https://news.blizzard.com/en-us/article/24244423/34-2-patch-notes-battlegrounds-arena-and-gameplay-updates) | Une invocation attaque immédiatement | Le dernier coup adverse peut signer sa propre défaite. |
| [Teamfight Tactics](https://teamfighttactics.leagueoflegends.com/en-ph/news/game-updates/mechanics-cyber-city/) | Une amélioration impose de repenser la formation | La même équipe devient un nouveau casse-tête en un choix. |

## Familles à lire en cinq secondes

Comme au [GDD §5](../GDD.md), compter les définitions distinctes déployées sur le plateau commun, héros compris si éligible. Figer les paliers au départ. Les cinq nouvelles familles sont des métiers ou affinités des Restants, indépendants de la race. Ajouter une affiliation facultative aux données sans réécrire les races de Dagslys et Miguel. Seuls Terre et Néant activent une famille par élément.

| Icône · famille | Mot-clé et info-bulle au premier palier | Précision et faisabilité |
|---|---|---|
| Mur · Terre | Rempart · À 2, protège les Terre devant. | Existant, 8 bouclier, 18 à 4 selon le générateur. |
| Trou de serrure · Néant | Cambriolage · À 2, vise le fond et vole 3 mana. | Existant, à 3 vol de 6 et +2 attaque dans le générateur. |
| Mèche · Peuple gobelin | Héritage · À 2, leur mort donne 15 mana à tous les alliés. | Existant, 10 mana initial aux gobelins, à 3 valeurs doublées dans le générateur. |
| Drap noué · Revenants | Vexation · À 2, le premier tombé revient bouder à 1 PV. | Ajouter R, simulacre à sa place, demi-attaque arrondie par défaut, minimum 1, Offensif simple seul. |
| Clé double · Horlogers | Remontage · À 2, celui de derrière prête son premier tour à celui de devant. | Ajouter H, première colonne complète de deux Horlogers depuis la gauche, un Offensif simple à la place du tour du prêteur. |
| Louche · Cuisines | Goûter · À 2, la dernière recrue achetée sert le dessert à sa première attaque. | Ajouter C, soigne ses voisins de 5, même si elle est d’une autre famille. |
| Masque · Doublures | Bis · À 2, la première Doublure à jouer après un Ultime allié en reprend un geste. | Ajouter B, copie une seule fois le premier dégât, soin ou bouclier direct à 50 % sur une cible. |
| Sonnette · Concierges | Vestiaire · À 2, le premier frappé passe son manteau au voisin. | Ajouter V, après perte de PV d’un Concierge survivant, transférer sa première pièce équipée pour ce combat. |

Les trois premières lignes décrivent la base de `PrototypeGenerator`. Conserver les variantes actives du jeu et tester séparément Relève, Chasse et Leurre des [Contres et Pactes](contres-pactes.md), sans additionner deux paliers hauts. Un seul déclenchement par nouvelle famille et par camp à 2, aucun palier supérieur avant mesure.

## Les 26 fiches

Chaque famille pilote 3 ou 4 fiches. Le signe + indique une seconde appartenance réelle. Terre compte déjà cinq éligibles avec Brikk, donc plafonner aussi les hybrides à quatre obligerait à retirer une synergie existante. Les dix noms en gras restent au catalogue. Pour eux, la phrase propose une variante à tester en remplacement du geste correspondant, jamais un bonus gratuit. Les montants sont ceux de ★. Chaque accessoire nommé sert de repère au sprite.

E signifie que les briques existent dans `Combat/SkillEnums.cs`, avec configuration et validation à faire. U = ManaFull, D = OnDeath, P3 = EveryNthAction toutes les trois actions à la place de l’Offensif. Les autres déclencheurs sont écrits en entier. La colonne moteur donne déclencheur, effet puis cible.

| Recrue | Famille · élément | Lueurs · rôle | Geste | Interaction | Moteur |
|---|---|---|---|---|---|
| **Thierry** | Terre · Terre | 1 avant | Sa lance embroche la colonne pour 12 et lui laisse 3 de bouclier en pourboire. | Encaisser après le Brise-bouclier | E U Damage EnemyColumn + Shield portée Self |
| **Haraald Féfroi** | Terre · Terre | 1 garde | Il déplie son paravent de 10 bouclier devant et réclame les coups pendant 12 tics. | Couvrir un fragile avancé | E U Shield AllyFrontRow + Taunt Self |
| **Raider Brok** | Terre · Terre | 2 frappe | Sa chope cabosse l’avant pour 8 et retire 1 armure pendant 20 tics. | Préparer Thierry | E U Damage + ArmorBuff EnemyFrontRow |
| **Ignaf Silarrosse** | Terre · Terre | 3 contrôle | Son lustre tombe pour 6 sur l’avant et assomme la cible principale 20 tics. | Interrompre un seul garde | E U Damage EnemyFrontRow + Stun portée PrimaryTarget |
| **Dorchadas** | Néant · Néant | 2 drain | Son encrier rature 20 mana du plus chargé et lui tache les doigts pour 8 dégâts. | Retarder le boss | E U ManaDrain + Damage EnemyHighestMana |
| Plumet | Néant + Concierges · Néant | 1 tir | Son plumeau époussette l’arrière le plus fragile pour 3 et lui vole 4 mana. | Ouvrir le Guet | E P3 Damage + ManaSteal EnemyBackRowLowestHealth |
| Tante Minuit | Néant + Revenants · Néant | 3 contrôle | Son réveil sonne à sa mort et assomme le plus chargé 15 tics. | Mourir avant le gros sort | E D Stun EnemyHighestMana |
| **Crocs-de-Suie** | Peuple gobelin + Néant · Néant | 1 zone | Il disparaît dans la fumée de son pétard après 5 dégâts de zone, jusqu’à sa prochaine action. | Retarder le don de mana | E U Damage EnemySplash + Stealth Self |
| **Brikk la Clé** | Peuple gobelin + Terre · Terre | 2 soutien | Sa clé remonte à sa mort le voisin le plus abîmé de 12 mana. | Compléter le don sous Péage | E D ManaGain AdjacentAllyMostHealthLost |
| **Nox** | Peuple gobelin + Néant · Néant | 3 finisseur | Sa dague facture 18 au blessé le plus faible et lui vole 5 mana avant la frappe. | Finir après le pétard | E U ManaSteal + Damage EnemyLowestHealth |
| Drapin | Revenants · Gravité | 1 garde | À sa mort son drap couvre l’avant de 5 bouclier. | Couvrir les autres gardes | E D Shield AllyFrontRow |
| Berthe Encore | Revenants · Poison | 2 affaiblissement | Son éventail posthume retire 3 attaque au plus fort pendant 25 tics. | Sauver le second rang | E D AttackBuff EnemyHighestAttack |
| Le Loueur de fosses | Revenants · Abyssal | 3 invocation | À sa mort son cercueil recrache un tabouret à 8 PV et 1 attaque. | Prévoir une case contre Dévoreur | E D Summon Self, NearCaster |
| Ticote | Horlogers · Cristallisation | 1 relais | Au premier coup reçu sa bobine offre 6 bouclier au voisin le plus entamé. | Prêter son tour depuis le fond | E FirstHitReceived Shield AdjacentAllyMostHealthLost |
| Midi-Moins-Deux | Horlogers · Gravité | 2 frappe | Son balancier cogne l’isolé pour 9 puis l’étourdit 8 tics. | Punir un flanc vide | E P3 Damage + Stun EnemyIsolated |
| Madame Ressort | Horlogers · Destruction | 3 garde | À mi-vie son coucou la fait changer de rang. | Libérer la première ligne après le prêt | E SelfHealthAtOrBelow SwapRows Self |
| Mietton | Cuisines · Nature | 1 soin | Sa passoire arrose de 4 PV sa case et les cases alliées voisines. | Former un carré | E P3 Heal SelfAndAdjacentAllies |
| **Miguel Karolos** | Cuisines · Abyssal | 3 invocation | Sa marmite appelle le rejeton devant à gauche comme premier convive. | Laisser sa chaise libre | E U Summon Self, LeftmostFrontRow |
| Sucrebrun | Cuisines · Flamme | 2 soutien | Son caramel donne 2 attaque pendant 18 tics à tout l’avant. | Servir avant le prêt | E U AttackBuff AllyFrontRow |
| **Dagslys** | Doublures · Céleste | 2 soin | Son miroir soigne tous les alliés de 10 et lui réserve 4 bouclier pour le rappel. | Enregistrer un soin | E U Heal AllyAll + Shield Self |
| Psst | Doublures · Gravité | 1 soutien | Quand un voisin tombe à mi-vie son livret lui souffle 10 mana. | Avancer le premier Ultime | E AdjacentAllyHealthAtOrBelow ManaGain AdjacentAllyMostHealthLost |
| Faux Duc | Doublures · Cristallisation | 3 duel | Son sceptre charme le plus gros bras pendant 12 tics. | Voler le temps du rappel | E U Charm EnemyHighestAttack |
| Porte-Nez | Concierges · Poison | 1 garde | Son trousseau provoque la mêlée pendant 15 tics au premier dégât subi. | Céder son objet tôt | E FirstDamageTaken Taunt Self |
| Colombe | Concierges · Céleste | 2 secours | Sa patère échange sa place avec le voisin le plus blessé quand un voisin passe à mi-vie. | Récupérer le manteau devant | E AdjacentAllyHealthAtOrBelow SwapWithCaster AdjacentAllyMostHealthLost |
| Le Groom sans étage | Concierges · Gravité | 2 tir | Son ascenseur inverse le rang du tireur arrière le plus fragile. | Livrer une cible à Brok | E U SwapRows EnemyBackRowLowestHealth |
| Dame Consigne | Concierges · Cristallisation | 3 protection | Son ticket fait annuler le prochain coup contre l’allié qui a perdu le plus de PV. | Garder le receveur en vie | E U NegateNextHit AllyMostHealthLost |

## Extensions déterministes proposées

| Code | Contrat moteur à ajouter |
|---|---|
| R | Réserver la case au décès, résoudre OnDeath puis Summon sur cette case avant verdict. Simulacre sans objet, famille, mana ni autre compétence. Dévoreur le traite comme une invocation, aucun second don. |
| H | Marquer la paire initiale. Au premier tour disponible du prêteur, vérifier positions et capacité à agir des deux. Sinon tour normal. Le geste prêté utilise la cible du partenaire, sans gain de mana, compteur périodique ni nouveau prêt. |
| C | Sauver le dernier achat de recrue de cette préparation par ordre validé du plateau commun. Suivre son identifiant après fusion, annuler si vendue ou sur le banc. Après son premier Offensif normal, Heal avec portée AdjacentAllies. |
| B | Retenir le premier Ultime allié admissible et son premier effet direct avant mitigation. Après le prochain tour normal d’une autre Doublure, Damage sur EnemyRanged ou Heal/Shield sur AllyMostWounded, moitié entière plafonnée à 8. Aucun rappel de rappel. |
| V | Au premier dégât réel admissible, chercher un voisin orthogonal avec place libre. Sans paire attendre. Transférer les bonus continus du premier objet sans rejouer l’ouverture, borner les PV au nouveau maximum. Restaurer les propriétaires après combat, même en cas de mort. |

Ajouter ces réactions en C# pur. Résoudre chaque événement natif puis ses suites en file avant verdict. À simultanéité, camp, colonne croissante, avant puis arrière, identifiant stable puis code famille. Même ordre pour les voisins à égalité. Consommer le droit avant exécution. Journaliser source, cible et montant. Inclure marques et transferts dans l’empreinte, réarmer à chaque tentative. Aucun tirage en combat. Pour le Rival, garder les contres connus, tirage ordinaire si la famille dominante manque de contre dédié.

## Étal et économie

Conserver [BALANCE §4](../BALANCE.md). Rareté descriptive, sans deuxième tirage. Probabilités par emplacement et rang d’avant-poste.

| Rareté | Lueurs | Fiches | Stock par fiche | Rangs 1 / 2 / 3 / 4 / 5 |
|---|---:|---:|---:|---|
| Commune | 1 | 9 | 14 | 75 / 60 / 45 / 30 / 20 % |
| Peu commune | 2 | 9 | 12 | 25 / 35 / 40 / 45 / 45 % |
| Rare | 3 | 8 | 11 | 0 / 5 / 15 / 25 / 35 % |

Cinq offres de base, banc de six, relance à 1, verrou gratuit, stock partagé, vente avec retour de 1/3/9 copies selon les étoiles. Respecter les exceptions des Pactes. À stock intact au rang 1, Thierry passe de 75 % ÷ 3 = 25 % à 75 % ÷ 9 ≈ 8,3 % sur le premier emplacement.

Si les fusions chutent de plus de 10 points face au témoin, comparer au tirage libre une variante sur les deux dernières cases libres. Tirer le coût normalement puis privilégier une définition de ce coût déjà possédée et encore fusionnable, pondérée par stock restant. Repli ordinaire à coût identique si aucune. Garder les offres verrouillées et le générateur déterministe injecté. Rejeter si la diversité baisse.

### Lecture à 720p

Sur chaque carte, garder prix chiffré, portrait, nom court, rôle et deux pictogrammes maximum. Si l’élément active une famille, son icône fait les deux emplois. Sinon le détail donne l’élément. Au survol, au focus ou au toucher, afficher dans le panneau existant le mot-clé, le compteur « 1 → 2 » et la phrase du tableau en deux lignes, corps cible 16 px. Souligner les cases concernées, flèche entre prêteur et receveur, sans dépendre de la couleur. En combat, griser la pastille consommée, détails dans le journal.

Test à 1280 × 720 sans explication, cinq débutants par famille. Après cinq secondes, au moins quatre doivent montrer qui déplacer ou acheter et prédire le bénéfice. Sinon raccourcir la phrase ou simplifier la règle.

## Quatre lots jouables pour Codex

Chaque lot livre données, règles, tests EditMode et un sprite fixe temporaire par fiche avec son .meta. Réutiliser les visuels disponibles, sinon silhouette avec l’accessoire indiqué. Prévoir aussi le tabouret et une teinte pour les simulacres. Animations ultérieures. Garder les anciens titulaires jouables entre les lots, activer les affiliations inédites à la livraison de leur famille.

| Lot | Fiches travaillées | Vérification propre au lot |
|---|---|---|
| A · Terre et Revenants | 4 + 3 = 7, dont 3 inédites | Retour du dernier vivant, cercueil sur plateau plein, un seul don, Brise-bouclier |
| B · Néant et Peuple gobelin | 3 + 3 = 6, dont 2 inédites | Guet, Péage, mana plafonné, doubles appartenances et doublons |
| C · Horlogers et Cuisines | 3 + 3 = 6, dont 5 inédites | Prêteur étourdi, permutation, vente, fusion, reprise après achat en duo |
| D · Doublures et Concierges | 3 + 4 = 7, dont 6 inédites | Ultime de zone copié une fois, inventaire plein, mort du porteur, restauration |

**À chaque lot**, comparer sur 1 000 graines appariées (1 201–2 200) la 0.23, le lot précédent et le nouveau catalogue sur 22 rounds, solo Rusé puis duo séparé. Rejouer deux fois à commandes identiques et exiger les mêmes empreintes. Garder le bot figé après R5 comme témoin et le bot adaptatif de #093, sans accès aux tirages futurs. Viser **55 à 65 %** de victoires de l’adaptatif dans chaque mode, Orsolf vaincu avant épuisement du Voile, sur toutes les parties lancées.

Par coût, relever le round médian de ★★ et la part de ★★★ avec le scénario ciblé #042. Aux R5, R15 et R22, publier les effectifs encore en jeu, familles actives, remplacements depuis R5 et trios les plus joués hors héros. Au lot D, viser chaque famille active sur au moins 10 % des plateaux R15 et aucun trio présent sur plus de 35 %. Si échec, corriger d’abord l’accès aux copies, puis un seul montant par essai. Confirmer sur 1 000 graines inédites. Seuils proposés, aucune simulation exécutée pour #098.
