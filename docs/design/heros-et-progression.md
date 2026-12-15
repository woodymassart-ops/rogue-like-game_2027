# #112 — Héros jouables, arbres de talents et score de fin de partie

Claude, 15 décembre 2026. Idée de Woody, à valider. Complète le Campement ([#076](campement-carte-duo.md)) et les combinaisons ([#107](combos-elementaires.md)).

> **État #120 · 15 décembre 2026 · Codex** — Les §4 et §10 décrivent la version jouable. Le score de #118 paie directement des Archives. Les propositions de points d’expérience et de personnages supplémentaires restent au stade de conception.

## 1. L'idée de Woody

> « Plusieurs choix de personnage principal avec un arbre de talent pour chacun. On pourrait changer de personnage principal au campement, les améliorer, changer leur ultime, voire des skins plus tard. L'arbre permettra de changer leur type pour certains persos ou donner des boosts sur certaines familles ou types de gameplay (dégâts sur la durée, soins sur la durée sur l'équipe…). L'expérience sera gagnée à la fin de chaque partie, terminée par la mort ou par la réussite, avec un score déterminé par ce qui est effectué dans la partie. »

**Décision liée (15/12)** : le héros reste un membre à part entière de son équipe. Il compte pour le Halo et sert de partenaire de combinaison. C'est voulu : **le héros choisi oriente la composition** (un héros Céleste appelle le Néant et la Flamme, un héros Néant appelle le Céleste et l'Abyssal).

## 2. Principes

1. **Ouvrir des choix plutôt que rendre plus fort.** L'arbre change la façon de jouer : élément, famille favorite, Ultime alternative, style de dégâts. Les bonus bruts (PV, attaque) restent rares et petits. Sinon le jeu devient facile après 20 parties et l'équilibrage casse.
2. **Toute partie rapporte quelque chose**, même une défaite au round 3. C'est la réponse au problème « la défaite ne laisse rien » de [l'analyse 0.33](../QA/etat-du-jeu-0.33.md).
3. **Le Campement est le lieu de la progression** : on y choisit son héros, on y dépense ses points de talent, on y change de tenue.
4. **En duo, chaque joueur a son héros et sa progression.** Deux héros dont les éléments se combinent = l'Assistance entre les deux joueurs dès le début.

## 3. Les héros

Premier lot proposé : **3 héros**, chacun avec un élément, un rôle et une Ultime de base. Noms et personnages à choisir par Woody dans ses JDR.

| Héros | Élément de base | Rôle | Ultime de base | Combine avec |
|---|---|---|---|---|
| **Aurun Steinhart** (existant) | Céleste | Tir arrière, lances | (actuelle) | Néant, Flamme |
| Héros 2 (à choisir, par exemple un personnage Terre) | Terre | Garde avant | Bouclier de colonne | Gravité, Nature |
| Héros 3 (à choisir, par exemple un personnage Poison ou Néant) | Poison | Dégâts sur la durée | Nuage toxique | Flamme, Abyssal |

Le héros reste **toujours posé** sur le plateau, comme Aurun aujourd'hui. Les autres héros se débloquent au Campement (par exemple au premier boss vaincu, puis avec des Archives).

## 4. Salle d’armes · réalisé dans #120

Auron Steinhart (identifiant **auron**, affiché « Aurun » dans le catalogue existant) dispose de douze nœuds. Chaque colonne du panneau se lit du haut vers le bas. Il faut le rang précédent dans la même branche. Les trois branches peuvent être complétées ensemble. Le survol ou le focus détaille chaque effet.

| Branche | 4 Archives | 8 Archives | 12 Archives | 16 Archives |
|---|---|---|---|---|
| Lame | +1 ATQ | +5 points de critique | +1 ATQ | Chaque attaque applique Brûlure 1 pendant deux actions de la cible |
| Égide | +5 PV | +1 armure | +8 PV | 12 de bouclier au début de chaque combat |
| Voile | +1 Lueur au départ | +10 mana initial en combat | Une relance gratuite au premier tour | +2 Lueurs au départ |

Une branche coûte 40 Archives, l’ensemble 120. Réinitialiser rembourse tout, sans frais. La partie conserve les rangs du départ. Le dernier rang de Lame ajoute des dégâts sur la durée et conserve l’élément Céleste. La race du héros reste dans les textes et le catalogue. Le moteur l’ignore pour les familles raciales. Les recrues gardent leurs synergies.

Le profil v3 rembourse une seule fois les achats v2 de placement, d’Ultime et d’objet. Lame et Égide reprennent les orientations offensive et défensive, Voile les avantages de départ. Le placement de l’objet animé et les variantes d’Ultime restent disponibles uniquement dans les anciennes parties. La Salle d’armes concentre tous les achats.

## 5. Score de fin de partie et expérience (proposition initiale, remplacée par #118 et #120)

À la fin de chaque partie, **défaite ou victoire**, un écran de bilan affiche le score, puis l'expérience gagnée par le héros joué.

| Ce qui compte | Points |
|---|---|
| Chaque round atteint | 10 |
| Chaque boss vaincu (rounds 7, 14, 22) | 100 |
| Victoire finale | 300 |
| Voile restant à la fin | 10 par point |
| Chaque recrue montée à ★★★ | 30 |
| Chaque combinaison déclenchée | 5 (au plus 100) |
| Défi du jour ou mode difficile | ×1,5 |

- **Expérience du héros = score.** Un niveau tous les 500 points (à régler), **1 point de talent par niveau**. Ordres de grandeur : défaite au round 9, environ 200 à 300 ; victoire complète, environ 1 000 à 1 300.
- Les **Archives** du Campement restent la monnaie des bâtiments ; l'expérience ne sert qu'au héros joué. Deux progressions séparées, plus simples à comprendre.
- En duo, chaque joueur reçoit le score commun pour son propre héros.
- Le bilan affiche aussi **le fait décisif** de la partie (première unité tombée, Ultime manquée, combinaison la plus utilisée) : c'est le bilan de défaite demandé par l'analyse 0.33.

## 6. Tenues (plus tard)

Des tenues par héros, purement visuelles, débloquées par des exploits (battre Orsolf avec chaque héros, 50 combinaisons…). Jamais payantes dans ce document. Elles demandent un sprite par tenue : à garder pour après la démo.

## 7. Ce qu'il faut dans le moteur

1. **Dégâts et soins sur la durée** (brûlure, poison, régénération) : un nouvel état par unité, appliqué à chaque tic, en entiers. Sert aussi à Brasier et Vapeurs (aujourd'hui simplifiés).
2. **Héros multiples** : choix du héros au début de la partie (aujourd'hui Aurun est fixe), sauvegarde de la progression par héros.
3. **Arbre de talents** : données (ScriptableObject par héros), application des nœuds au début de la partie, sans rien changer pendant le combat.
4. **Score et bilan** : calcul déterministe à la fin de la partie, écran de bilan, sauvegarde de l'expérience.

## 8. Ordre de production proposé

1. Dégâts et soins sur la durée dans le moteur (utile tout de suite pour les combinaisons).
2. Score de fin de partie et écran de bilan, avec le fait décisif (utile même sans héros multiples).
3. Arbre d’Auron réalisé dans #120 (12 nœuds).
4. Héros 2 et 3 (sprites, Ultimes, arbres), puis le choix du héros au Campement.
5. Tenues.

## 9. Autres améliorations de gameplay proposées

Tirées de l'analyse 0.33 et de la relecture du moteur, de la plus rentable à la plus lourde.

| # | Amélioration | Pourquoi | Taille |
|---|---|---|---|
| 1 | **Deuxième palier pour chaque famille** (2 puis 4 membres) | Aujourd'hui la plupart des familles s'arrêtent à 2 membres avec un effet faible : aucune raison d'investir plus loin. Un palier à 4 crée de vrais choix de composition. | Moyenne |
| 2 | **Race du héros** | Choix narratif et visuel, sans bonus de jeu (#120). | Fait |
| 3 | **Coûts 4 et 5** | Avec 3 coûts seulement, la fin de partie n'a plus de cible à viser. 2 ou 3 recrues rares par coût, à l'Ultime spectaculaire, donnent un objectif aux rounds 15 à 22. | Grosse (sprites) |
| 4 | **Intérêts sur les lueurs** (par exemple +1 par tranche de 10 gardées, au plus +3) | Ajoute la décision « dépenser maintenant ou économiser », cœur des auto-battlers, sans rien changer d'autre. | Petite |
| 5 | **Placement qui compte davantage** | Quelques effets liés à la position (protéger la case derrière soi, frapper la colonne en face, bonus quand deux recrues d'une famille sont adjacentes) récompensent le placement au lieu de « devant les costauds, derrière les tireurs ». | Moyenne |
| 6 | **Dégâts et soins sur la durée** | Nouveau style de jeu (poison, brûlure, régénération), base des arbres de talents (§7), et rend Brasier et Vapeurs complets. | Moyenne |
| 7 | **Bilan de défaite avec un fait décisif** | Comprendre pourquoi on a perdu donne envie de relancer. Prévu dans l'écran de score (§5). | Petite |
| 8 | **Choix de combinaison en coop** | Quand les deux joueurs ont un partenaire possible, laisser l'allié « offrir » son Assistance (un bouton en préparation) : une vraie décision à deux. | Moyenne |
| 9 | **Défi du jour** (graine commune + une règle spéciale) | Le moteur est déjà déterministe : une partie identique pour tout le monde, avec un tableau des scores entre amis. | Petite à moyenne |
| 10 | **Plus de variété d'ennemis par acte** | Les rounds se ressemblent entre deux boss. Des rounds « élite » avec une règle (ennemis protégés, horde rapide) obligent à adapter sa composition. | Moyenne |

**Recommandation** : 4 (intérêts) et 7 (bilan) tout de suite, car petits et très rentables ; puis 1 (paliers de famille) et 6 (dégâts sur la durée), qui préparent les arbres de talents ; le reste après le playtest.

## 10. Menace · réalisé dans #120

Au portail du Domaine, choisir un niveau ouvert puis partir. La victoire au plus haut niveau accessible ouvre le suivant, jusqu’à 5. Une défaite, un reçu déjà payé ou une victoire à un niveau inférieur ne changent rien. Chaque contrainte s’ajoute aux précédentes.

| Menace | Ajout | Score |
|---|---|---|
| 0 | Rival de base, niveau interne 1 | ×1,00 |
| 1 | −2 au maximum de Voile, soins compris | ×1,10 |
| 2 | +10 % de PV aux ennemis, au moins 1 PV | ×1,20 |
| 3 | +1 ATQ aux ennemis et activation des Contres | ×1,30 |
| 4 | −1 Lueur de revenu par tour | ×1,40 |
| 5 | Pactes et salles de boss renforcées (+20 % PV et +2 ATQ au total) | ×1,50 |

Les Échos n’ont plus de progression séparée. Les modes historiques restent lisibles à la reprise. La graine du jour passe par le même portail. Le Rival conserve ses adaptations internes. Les mini-boss additionnels et les phases supplémentaires ne font pas partie de cette version.

En ligne, le protocole 2 transmet la Menace de l’hôte et les rangs des deux sièges avant les commandes. Une reconnexion reprend les rangs initiaux. Chaque profil progresse à son propre rythme, même si l’hôte a débloqué davantage de niveaux. Sur un même écran, les deux sièges utilisent le profil local.

## 11. Cases de terrain (idée de Woody, 15/12)

Avant chaque combat, quelques **cases du plateau reçoivent un effet**, des deux côtés, selon l'acte, le boss ou l'événement en cours. Elles sont **visibles pendant la préparation** : on adapte son placement à chaque combat.

| Case | Effet sur l'unité posée dessus | Lieu typique |
|---|---|---|
| Autel | +20 % de dégâts | Manoir, salle du duc |
| Ronces | −2 PV par action | Labyrinthe |
| Brume | 30 % d'esquive, mais −1 portée | Crypte |
| Source | Soin de 2 PV par action | Campement, mystères |
| Givre | Mana gagné −50 % | Acte 3 |
| Braises | Les attaques reçues brûlent (dégâts sur la durée) | Boss Flamme |
| Pierre runique | Compte comme un membre de plus pour sa famille | Rare, récompense |

Règles :
- 2 à 4 cases par combat, tirées avec la graine de la partie (identiques sur les deux PC en ligne).
- **Les ennemis en ont aussi** : une Ronce chez eux est une bonne nouvelle pour toi. Le Rival et les boss peuvent avoir des cases fixes qui font partie de leur identité (le duc sur un Autel).
- Effets simples, appliqués par le moteur comme des modificateurs au début du combat (et à chaque action pour Ronces, Source et Braises) : ça reste en entiers et déterministe.
- Lisibilité : une couleur et une icône par type de case, et une info-bulle au survol.
- Ça donne enfin un sens fort au placement (piste 5 du §9), sans nouvelle recrue.

## 12. Questions pour Woody

1. Quels personnages de tes JDR pour les héros 2 et 3 ?
2. Le barème du score (§5) te convient-il, et un niveau tous les 500 points ?
3. Les nœuds désactivables gratuitement au Campement (on reconstruit son héros à chaque partie), ou un choix définitif ?
4. Faut-il un plafond de niveau (par exemple 9 points, un arbre complet) ?
