# #091 — Contres et Pactes

Proposition Codex · 14 décembre 2026 · Valeurs à tester, arbitrage Woody.

## 1. Pourquoi le plateau du round 5 tient jusqu’au bout

Terre 2 → 4 fait passer le bouclier initial de 8 à 18 sur chaque Terre devant. Même placement, meilleur rendement.<br>
Néant 2 cible déjà l’arrière. À 3, le vol passe de 3 à 6 mana et l’attaque gagne 2.<br>
Nox et Crocs-de-Suie comptent aussi pour le Peuple gobelin. Avec Brikk, chaque mort gobeline donne 30 mana aux alliés.<br>
Le ciblage fixe récompense longtemps la même protection par colonne, tandis que les fusions renforcent les titulaires.<br>
Le Grimoire et l’Ombre d’Orsolf perturbent déjà le mana, mais aucune réponse systématique ne sanctionne le cumul de ces trois avantages.

## 2. Annoncer le danger avant de demander une décision

| Rencontre | R6 élite | R7 mini-boss | R13 élite | R14 mini-boss | R20 élite | R22 Orsolf |
|---|---:|---:|---:|---:|---:|---:|
| Traits | 1 | 1 | 2 | 2 | 2 | 3 |

Autres rounds sans trait, y compris la veille R21. À la révélation de chaque porte, afficher sur **la porte et la frise** les icônes, noms, valeurs, moment et parade, même en salle « ? ». En préparation, surligner les victimes prévues après chaque déplacement. Exemple « Faucheur · 12 dégâts à l’arrière le plus fragile au tic 0 · Avancez Crocs-de-Suie ». Les cibles futures restent indicatives.

Le porteur est le boss ou, à défaut, l’ennemi ayant le plus de PV max (départage par rang avant puis colonne gauche). Le montrer sur le plateau. Chaque ligne se déclenche **une fois par combat**, sans coût ni multiplication par les étoiles. Ouverture après les bonus initiaux, avant la première action. Les autres effets exigent un porteur vivant. Aucun renouvellement au changement de phase. Dégâts fixes avant armure et bouclier.

| Trait et plan visé | Déclenchement et effet | Réponse accessible |
|---|---|---|
| Brise-bouclier · Terre | Ouverture, retirer jusqu’à 12 boucliers par unité devant, sans toucher les PV | Garder Haraald pour son bouclier en combat ou reculer une Terre |
| Étouffe-mana · premier Ultime rapide | Avant la 2e action du porteur, retirer 25 mana à EnemyHighestMana | Répartir le mana initial ou viser un départ dès la 1re action |
| Faucheur · soutien fragile | Ouverture, 12 dégâts à EnemyBackRowLowestHealth, rien si rang vide | Avancer le soutien ou lui donner l’Orbe |
| Dévoreur · invocations | Première invocation adverse, 18 dégâts sur elle et soin de 10 au porteur si elle meurt du coup | Invoquer d’abord un leurre ou conserver l’objet équipé |
| Pare-feu · mono-élément | Ouverture, −2 attaque pendant 48 tics aux membres de l’élément annoncé, minimum 1 | Acheter un attaquant d’un autre élément |
| Assassin de porteurs · objets concentrés | Ouverture, étourdir 24 tics le porteur du plus grand nombre d’objets, minimum 2 | Répartir les objets dès l’achat |
| Guet · Néant | Ouverture, chaque défenseur ennemi arrière ignore le prochain coup reçu (NegateNextHit) | Ajouter un tir rapide ou une zone pour consommer la garde |
| Péage funèbre · sacrifice gobelin | Juste après le premier don de mana gobelin, retirer 15 mana aux bénéficiaires | Protéger Brikk jusqu’aux premiers Ultimes |
| Tenaille · duo aligné | Avant la 2e action, 10 dégâts par cible de EnemyColumn | Décaler le soigneur d’une colonne |
| Pilori · attaquant unique | Avant la 3e action, étourdir EnemyHighestAttack pendant 30 tics | Déployer un second attaquant autonome |
| Marée · avant saturé | Avant la 2e action, 7 dégâts à EnemyFrontRow | Ne garder que deux protecteurs devant |
| Crochet · tireur isolé | Avant la 1re action, SwapRows sur EnemyBackRowFirst si arrière occupé | Placer un combattant robuste à l’arrière face au porteur |

**Tirage.** Flux déterministe séparé par graine, round et identifiant de porte. Mélanger les identifiants triés sans remise. Pare-feu précise Terre ou Néant au tirage. Au plus un contrôle parmi Assassin, Pilori et Crochet, une frappe parmi Faucheur, Tenaille et Marée, un frein au mana parmi Péage et Étouffe-mana. Exclure Étouffe-mana à R22 (Dernier Silence). À R6 et R7, écarter Dévoreur et Assassin, trop dépendants des objets. Sauvegarder la sélection avant les achats, identique après défaite ou rechargement.

**Rival** ([§12](rival.md#12-un-rival-plus-ou-moins-fort-selon-les-choix-du-joueur-validé-dans-son-principe-par-woody-à-chiffrer)). À la révélation, prendre le dernier plateau engagé. Parmi les familles actives, classer par nombre de définitions distinctes déployées divisé par le seuil haut, plafonné à 1. Départager par nombre distinct puis identifiant stable. Terre → Brise-bouclier, Néant → Guet, Peuple gobelin → Péage. Intérêt 0–1, tirage libre. À 2–3, réserver le premier emplacement au contre dominant avec 50 % de chances. À 4–5 ou après trois victoires consécutives contre le même plan, le réserver à coup sûr. Sans famille active, tirage libre. Aucun emplacement ajouté. Afficher la raison dans la pastille, respecter le plafond Duc avant R15. En duo, calculer les scores par joueur et retenir le meilleur, égalité départagée par la graine.

## 3. Trois engagements pour la run

Aux **R1, R8 et R15**, avant le premier étal, choisir obligatoirement **1 carte parmi 3** distinctes et compatibles. Les choix restent actifs jusqu’à la fin, sans doublon ni nouveau choix sur reprise. Montrer contrainte, bénéfice et exemple de plateau sur chaque carte. Tirage indépendant de la boutique par acte et joueur. Les limites de placement concernent la préparation, héros inclus. Les effets de combat se réarment à chaque tentative.

| Pacte | Règle et prix | Plan ouvert |
|---|---|---|
| Deux sentinelles | Maximum 2 devant. Chacune répète une fois les dégâts de son premier Offensif sur les mêmes cibles encore vivantes, sans mana ni effet secondaire supplémentaire | Deux cogneurs et des soutiens |
| Écho de vente | Première vente volontaire de la préparation, remboursement nul. Au combat suivant, le premier allié à lancer un Offensif mono-cible reprend le ciblage offensif du vendu pour son premier Offensif mono-cible | Acheter un spécialiste pour un seul duel |
| Dernier souffle | Les Néant renoncent au vol de synergie. À chaque mort alliée non invoquée, transférer jusqu’à 25 mana restant au Néant vivant le plus proche | Avant sacrifiable et finisseur Néant |
| Vitrine | Aucune relance, même gratuite. Une offre supplémentaire par nouvel étal naturel, prise dans la réserve | Jouer les familles disponibles |
| Crédit court | Aucun intérêt. Premier achat d’unité par préparation payable au round suivant, dette prélevée avant tout achat | Recruter tôt une pièce chère |
| Consigne | Verrouillage interdit. À chaque nouvelle préparation, réserver une offre au type de la première unité achetée au round précédent si disponible | Chercher les fusions |
| Passage secret | L’unité arrière la plus à gauche perd son Défensif. Son premier Offensif mono-cible vise EnemyHighestMana | Transformer un tireur en perturbateur |
| Garde liée | Un seul allié autorisé à l’arrière. À son premier coup reçu, échanger sa place avec l’allié devant lui si vivant | Soigneur protégé puis relève |
| Mascarade | L’unité avant la plus à gauche commence cachée jusqu’à sa première action. Elle perd son bouclier initial | Ouvrir avec un spécialiste fragile |
| Héritage | Le premier allié équipé tombé transmet ses bonus d’attaque d’objets au voisin vivant le plus proche pour le combat. Tous les porteurs perdent le mana initial des objets | Équiper un avant destiné à tomber |
| Sans couronne | Héros sans objet. Au départ il provoque pendant 24 tics puis échange sa case avec le voisin arrière de sa colonne s’il existe | Héros en première ligne puis relais |
| Chambre vide | Laisser au moins une case avant libre. La première invocation alliée y apparaît à gauche et provoque 24 tics, mais perd son premier Offensif | Rempart invoqué |

**Garde-fous.** Exclure Deux sentinelles avec Garde liée (plateau réduit à 3), Vitrine avec Consigne (fusion trop régulière), Écho avec Passage secret (deux ciblages), Mascarade avec Sans couronne (cache et provocation). Interdire aussi Crédit court avec Écho pour éviter les ventes à crédit. Dette unique, solde reporté si revenu insuffisant, aucun crédit à R22. Une vente rend toujours les copies au stock. Une offre indisponible redevient ordinaire. Appliquer les variations d’étal des événements après les pactes. Seule la première vente avec Offensif mono-cible déclenche Écho, avec aperçu avant confirmation.

**Duo.** Chacun choisit personnellement à R1 et R15. À R8, vote simultané sur trois cartes communes compatibles avec les deux historiques, égalité tranchée par la graine et annoncée. Le choix commun occupe le deuxième emplacement de chacun. Appliquer chaque pacte sur sa moitié, sans transfert entre joueurs. Un seul tirage de traits par rencontre, une activation par trait sur le plateau partagé.

## 4. Paliers hauts de remplacement

Conserver le comptage distinct de `RunCombat.SynergyTiers` et les paliers 2. Les trois familles enregistrées par `PrototypeGenerator` reçoivent chacune une décision de placement. Les valeurs suivantes remplacent entièrement le palier haut.

| Famille | Nouvelle règle |
|---|---|
| Terre 4 · Relève | Garder 8 de bouclier devant. La première Terre avant passant à 50 % de PV ou moins échange sa place avec l’allié arrière de sa colonne et se cache jusqu’à sa prochaine action. Sans partenaire, pas de relève. Placer un second tank derrière Thierry. |
| Néant 3 · Chasse | Garder le vol de 3 et la priorité arrière. Un Néant placé devant vise plutôt EnemyHighestMana avec ses Offensifs mono-cible. Avancer Nox pour retarder le boss ou le laisser chasser les soutiens. |
| Gobelins 3 · Leurre | Garder 10 mana initial et le don de 15. À la première mort gobeline, invoquer devant à gauche un leurre de 12 PV, 1 attaque, sans famille, avec 24 tics de provocation. Aucune nouvelle donation à sa mort. Exposer Brikk pour couvrir Nox. |

Ordre des ciblages mono-cible, du plus prioritaire au moins prioritaire, provocation et cache du moteur, pacte, famille, règle native. À la mort, résoudre le don, le Péage, les transferts puis l’invocation. Respecter les plafonds de mana. Aucun effet récursif sur les échos.

## 5. Comment décider si la piste fonctionne

Comparer sur les mêmes 1 000 graines (1 201–2 200, [référence #086](../BALANCE.md)) la version actuelle, les traits seuls puis l’ensemble. Même économie et même politique de pactes pour les deux bots. Victoire = Orsolf vaincu avant épuisement du Voile. Les 60,6 % de #086 concernent le bot de référence, pas le bot figé.

- **Figé dès R5** — conserver les types et positions, autoriser fusions, équipement et remplissage des places ouvertes sans remplacement. Viser une baisse de 12 à 18 points face à sa propre référence.
- **Adaptatif** — même base, autoriser avant chaque rencontre annoncée deux permutations et un remplacement par le banc ou l’étal selon les parades du tableau, sans consulter les tirages futurs. Viser 55–65 % en solo. Vérifier aussi la plage 40–70 % du Rival par tranche d’Intérêt suffisamment représentée.
- **Diversité** — signature gagnante = types distincts hors héros et invocations à R22, sans étoiles ni positions. Viser +20 % de nombre effectif de compositions (1 / somme des fréquences au carré) chez l’adaptatif face à sa référence. Publier aussi la part du trio de compositions le plus fréquent, les effectifs et les écarts appariés par graine.

Si les deux bots chutent, atténuer d’abord les paires de traits les plus meurtrières. Si seul le figé résiste, vérifier que les traits touchent bien le plan annoncé avant de monter les dégâts.

## 6. Production proposée à Codex

1. **Traits et annonce.** Deux tables de règles en ScriptableObjects converties en données C# pures. Commencer par `CounterData(id, timing, filter, target, effects[], exclusions, textKey)`. Réutiliser `TargetRule` et `EffectKind`. Ajouter une liste de déclencheurs indépendante des compétences occupées du boss, le retrait borné de bouclier et les filtres objets, élément, invocation et don. Brancher aperçu porte, frise et pastille. Tester les six rounds, les égalités, l’absence de cible, la reprise et les deux phases d’Orsolf.
2. **Pactes et familles.** `PactData(id, rule, parameters, incompatibleIds[], textKey)`, règles typées de boutique, placement et combat. Étendre `SynergyData.Tier` avec un identifiant de règle repris dans `RunCombat`. Ajouter les interceptions de vente, mort, première attaque et temporisation, puis les trois cartes et le vote. Sauvegarder offres, choix, dettes et échos. Tester les 12 règles, la conservation du stock, les trois offres légales pour tout historique, les paliers et la reprise duo sans double activation.
3. **Simulation et réglage.** Ajouter les deux politiques au simulateur, exporter par graine les choix, traits déclenchés, plateau et issue. Vérifier en EditMode la reproductibilité, les flux indépendants et les interactions interdites, puis contrôler en PlayMode les annonces sur PC et tactile. Faire valider les seuils du §5 avant intégration.
