# Lot B · Familles, héros et éveils

16 décembre 2026 · Codex · #151

## Composer le plateau

Chaque nom déployé compte une fois. Les pierres peuvent compléter un palier, par exemple sept membres de l’Ordre et une pierre pour huit voix. Les invocations ne modifient pas le décompte en cours de combat. Les réactions des paliers se cumulent. Les valeurs de départ et de vol du palier supérieur remplacent les précédentes. « Premier Ultime » désigne celui du camp.

| Famille | 2 | 4 | 6 | 8 |
|---|---|---|---|---|
| Terre | Avant Terre protégé | Protection renforcée, arrière protégé au premier Ultime | Ralentit le camp adverse au premier Ultime | — |
| Néant | Priorité arrière et vol de mana | Vol doublé, drain du rang arrière au premier Ultime | — | — |
| Peuple gobelin | Mana au départ et à la mort | Gains renforcés, mana à l’avant au premier Ultime | Hâte collective | 60 mana à tous |
| Esprits | Retour du premier tombé | Premier Ultime, drain adverse et esquive collective | — | — |
| Céleste | Halo de mana et bouclier | Halo doublé, soin du front au premier Ultime | Chaque allié bloque un Ultime | — |
| Atelier | Charge l’allié devant chaque artisan | Charge le rang arrière au départ | Hâte collective au départ | — |
| Chope | Premier coup de chaque membre, soin des voisins | Premier Ultime, soin collectif | Régénération de groupe | — |
| Reflets | Premier Ultime, demi-jauge à un autre Reflet | Drain adverse | Recharge collective | — |
| Ordre | Premier membre frappé, bouclier aux voisins | Protège aussi le front | Esquive à l’arrière | Protection collective contre un Ultime |
| Labyrinthe | Premier coup fatal, survie et déplacement si possible | Ralentit le front ennemi | Draine le camp adverse | Étourdit tout le camp adverse |

**Prismatiques.** L’Idole, Dagslys, Ipapip et le Façonneur ailé. À deux, chaque Prisme démarre avec 7 mana par autre famille active. À quatre, le premier Ultime donne aussi 3 bouclier par couleur à chaque allié. Six couleurs maximum, soit 42 mana et 18 bouclier. Un palier supplémentaire dans la même famille ne donne aucune couleur.

**Le Dormeur.** Simple Paul est le seul coût 5 du lot A. Un exemplaire déployé donne une couleur et 4 bouclier à tous au départ. Son premier Réveil soigne le groupe de 12 PV. Aucun cumul par doublon ou pierre. Sans Réveil, aucun soin.

## Salle d’armes

Les quatre rangs et les options 1 et 2 conservent leurs identifiants. Les profils existants gardent leurs sélections. Aurun conserve son arbre déjà orienté vers les mécaniques.

| Héros | I | II | III | IV |
|---|---|---|---|---|
| Aurun | Flamme ou Néant | Portée ou brûlure | Protection des voisins ou départ accéléré | Colonne marquée ou invocation |
| Dagslys | Marque ou soin personnel | Drain ou chasse arrière | Soin voisin ou recharge | Soin collectif ou colonne offensive |
| Peikko | Poison ou feu | Charge des voisins ou chasse arrière | Source ou braises | Nuage toxique ou déflagration |
| Dorchadas | Marque ou garde des voisins | Vol ou chasse arrière | Protection personnelle ou drain | Exécution ou larcin |
| Fab | Soin personnel ou garde des voisins | Marque ou poursuite | Protection des voisins ou provocation | Avant ou groupe |
| Sœur Lysanne | Drain ou soin des voisins | Bouclier ou cible chargée | Soin personnel ou recharge voisine | Groupe ou avant |
| Yunnah | Vol ou garde des voisins | Ralentissement ou priorité arrière | Soin personnel ou brume partagée | Inversion ou double invocation |

## Éveils 3★ · #157 · 17 décembre 2026

À 2★, la recrue reçoit les statistiques et les effets de rang. À 3★, le propriétaire choisit un seul des deux pouvoirs. Il se déclenche une fois par combat à la première attaque ordinaire. Les cibles sont les combattants vivants du camp indiqué, hors charme. Un héros titulaire progresse par XP. Aurun peut aussi être recruté si un autre titulaire a été choisi.

### Mesure isolée

Dans `RunSimulation.AwakeningIsolatedBalance`, chaque ligne compare trois versions du même combat sur les graines 1 à 1 000. La recrue 3★ occupe sa ligne recommandée, accompagnée de quatre 2★, contre une 3★ et quatre 2★ tirées par PCG32, flux 157. Même plateau et même graine de combat pour le témoin sans Éveil et chaque option. Aucun objet ni bonus de Domaine. Les cellules chiffrées donnent les victoires sur 1 000 puis le gain en points. Il s’agit du taux de victoire du **combat** quand la recrue est déployée. La fréquence des fusions et les victoires de partie sont des mesures distinctes.

Les 76 choix vont de **+1,1 à +5,6 points** sur cet échantillon de réglage. Le test vérifie les bornes inclusives de +1 à +6. Les écarts proches des bornes restent sensibles à l’échantillon.

| Recrue | Témoin | Choix A | Victoires (gain) | Choix B | Victoires (gain) |
|---|---:|---|---:|---|---:|
| Aurun | 816 | Épées d’argent · Tous les ennemis · 13 dégâts | 860 (+4,4) | Lien des armures · Toute ton équipe · +1 armure pendant 160 instants | 855 (+3,9) |
| Bibliothécaire | 569 | Index interdit · Tous les ennemis · Marque (+23 % de dégâts subis, 3 actions) | 616 (+4,7) | Silence en salle · Tous les ennemis · Ralentissement (10 %, 3 actions) | 582 (+1,3) |
| Brikk la Clé | 462 | Piège du serrurier · Tous les ennemis · Étourdissement pendant 8 instants | 495 (+3,3) | Réparation générale · Toute ton équipe · 4 bouclier | 512 (+5,0) |
| Raider Brok | 849 | Haches en éventail · Tous les ennemis · Saignement (5 × 2) | 894 (+4,5) | Cri de pillage · Toute ton équipe · Hâte (+15 %, 3 actions) | 886 (+3,7) |
| Canon à éther | 490 | Barrage d’éther · Tous les ennemis · 13 dégâts | 536 (+4,6) | Surcharge des circuits · Toute ton équipe · +8 mana | 514 (+2,4) |
| Crocs-de-Suie | 506 | Feu du lustre · Tous les ennemis · Brûlure (2 × 2) | 545 (+3,9) | Fumée noire · Tous les ennemis · Ralentissement (15 %, 3 actions) | 554 (+4,8) |
| Frère repenti | 416 | Litanie impure · Tous les ennemis · Corruption (1 × 3) | 472 (+5,6) | Pénitence collective · Toute ton équipe · Régénération (2 PV × 3) | 471 (+5,5) |
| Dagslys | 558 | Aube radieuse · Toute ton équipe · Régénération (4 PV × 3) | 602 (+4,4) | Vitrail embrasé · Tous les ennemis · Brûlure (3 × 2) | 603 (+4,5) |
| Dorchadas | 486 | Éclipse · Tous les ennemis · −10 mana | 502 (+1,6) | Ombres dévorantes · Tous les ennemis · Poison (1 × 3) | 497 (+1,1) |
| Elena | 591 | Ordre de marche · Toute ton équipe · Hâte (+15 %, 3 actions) | 635 (+4,4) | Ligne de défense · Toute ton équipe · +1 armure pendant 160 instants | 621 (+3,0) |
| Elise | 600 | Cocon collectif · Tous les ennemis · Ralentissement (12 %, 3 actions) | 648 (+4,8) | Venin de la reine · Tous les ennemis · Poison (1 × 3) | 619 (+1,9) |
| Fab | 650 | Griffes du soleil · Tous les ennemis · Brûlure (3 × 2) | 691 (+4,1) | Halo du gardien · Toute ton équipe · 7 bouclier | 686 (+3,6) |
| Façonneur ailé | 666 | Taille des cristaux · Tous les ennemis · 10 dégâts | 715 (+4,9) | Facettes protectrices · Toute ton équipe · 6 bouclier | 706 (+4,0) |
| Fée | 466 | Pluie de pollen · Toute ton équipe · Régénération (3 PV × 3) | 511 (+4,5) | Essaim lumineux · Tous les ennemis · Marque (+15 % de dégâts subis, 3 actions) | 489 (+2,3) |
| Haraald | 487 | Phalange · Toute ton équipe · 7 bouclier | 532 (+4,5) | Choc des écus · Tous les ennemis · Ralentissement (15 %, 3 actions) | 517 (+3,0) |
| Harpie | 766 | Tempête de plumes · Tous les ennemis · Saignement (4 × 2) | 813 (+4,7) | Vent porteur · Toute ton équipe · Hâte (+18 %, 3 actions) | 808 (+4,2) |
| Herdoick | 324 | Horloge affolée · Toute ton équipe · Hâte (+15 %, 3 actions) | 361 (+3,7) | Ressorts brisés · Tous les ennemis · Ralentissement (15 %, 3 actions) | 364 (+4,0) |
| L’Idole | 501 | Miroirs solaires · Tous les ennemis · Brûlure (2 × 2) | 537 (+3,6) | Prisme d’abondance · Toute ton équipe · +8 mana | 555 (+5,4) |
| Ignaf | 905 | Séisme · Tous les ennemis · Étourdissement pendant 15 instants | 941 (+3,6) | Mur de basalte · Toute ton équipe · 10 bouclier | 942 (+3,7) |
| L’Invité | 355 | Banquet volé · Tous les ennemis · −10 mana | 397 (+4,2) | Toast funeste · Tous les ennemis · Poison (2 × 3) | 406 (+5,1) |
| Ipapip | 422 | Blizzard · Tous les ennemis · Étourdissement pendant 9 instants | 467 (+4,5) | Armure de givre · Toute ton équipe · 4 bouclier | 465 (+4,3) |
| Kobold mineur | 307 | Éboulement · Tous les ennemis · 9 dégâts | 343 (+3,6) | Faille souterraine · Tous les ennemis · Marque (+30 % de dégâts subis, 3 actions) | 355 (+4,8) |
| Sœur Lysanne | 435 | Cantique de vie · Toute ton équipe · Régénération (3 PV × 3) | 489 (+5,4) | Bénédiction des armes · Toute ton équipe · +1 ATQ pendant 160 instants | 487 (+5,2) |
| Miguel Karolos | 758 | Marche triomphale · Toute ton équipe · +1 ATQ pendant 160 instants | 783 (+2,5) | Requiem · Tous les ennemis · Corruption (1 × 3) | 800 (+4,2) |
| Le Nalthevos | 772 | Vapeur sous pression · Tous les ennemis · Brûlure (5 × 2) | 812 (+4,0) | Blindage des machines · Toute ton équipe · 10 bouclier | 820 (+4,8) |
| Nox | 946 | Lames de minuit · Tous les ennemis · Saignement (5 × 2) | 970 (+2,4) | Pillage du Néant · Toute ton équipe · Hâte (+22 %, 3 actions) | 972 (+2,6) |
| Peikko | 630 | Nuage de gaz · Tous les ennemis · Poison (2 × 3) | 661 (+3,1) | Grenade incendiaire · Tous les ennemis · Brûlure (3 × 2) | 660 (+3,0) |
| Porte parlante | 355 | Verrou du manoir · Tous les ennemis · Étourdissement pendant 10 instants | 389 (+3,4) | Barricade · Toute ton équipe · 6 bouclier | 401 (+4,6) |
| Rayât | 486 | Volée de chasse · Tous les ennemis · 10 dégâts | 534 (+4,8) | Piste de sang · Tous les ennemis · Marque (+15 % de dégâts subis, 3 actions) | 500 (+1,4) |
| Ricksack | 511 | Cuvée empoisonnée · Tous les ennemis · Poison (2 × 3) | 547 (+3,6) | Dernière tournée · Toute ton équipe · +8 mana | 535 (+2,4) |
| Seredon | 673 | Rempart du Faucon · Toute ton équipe · 8 bouclier | 710 (+3,7) | Lances de l’Ordre · Toute ton équipe · +1 ATQ pendant 160 instants | 695 (+2,2) |
| Simple Paul | 691 | Sommeil contagieux · Tous les ennemis · Étourdissement pendant 13 instants | 733 (+4,2) | Réveil général · Toute ton équipe · +8 mana | 733 (+4,2) |
| Tavernier | 446 | Bouillon brûlant · Tous les ennemis · Brûlure (3 × 2) | 486 (+4,0) | Festin du front · Toute ton équipe · Régénération (2 PV × 3) | 485 (+3,9) |
| Tavernière | 423 | Tournée générale · Toute ton équipe · +8 mana | 447 (+2,4) | Soupe du soir · Toute ton équipe · Régénération (2 PV × 3) | 456 (+3,3) |
| Thierry | 576 | Ruée gobeline · Toute ton équipe · Hâte (+15 %, 3 actions) | 607 (+3,1) | Bourse éventrée · Tous les ennemis · 8 dégâts | 603 (+2,7) |
| Toltaak | 830 | Fournaise du trésor · Tous les ennemis · Brûlure (5 × 2) | 875 (+4,5) | Écailles d’or · Toute ton équipe · +1 armure pendant 160 instants | 859 (+2,9) |
| Tronc vivant | 347 | Racines nouées · Tous les ennemis · Ralentissement (15 %, 3 actions) | 396 (+4,9) | Sève du printemps · Toute ton équipe · Régénération (2 PV × 3) | 384 (+3,7) |
| Yunnah | 559 | Marée haute · Tous les ennemis · Ralentissement (12 %, 3 actions) | 593 (+3,4) | Courant favorable · Toute ton équipe · Hâte (+15 %, 3 actions) | 601 (+4,2) |

Voir [les résultats des parties complètes](../BALANCE.md). La scène `157-eveil-3etoiles` présente les deux choix de Rayât.
