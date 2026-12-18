# DECISIONS — Journal des décisions

Format : `AAAA-MM-JJ — décision — pourquoi — décidé par`

- 2026-12-11 — Moteur : Unity 7.0 Alpha (7000.0.0a23), repli possible sur 6.7 LTS — choix de Woody, Unity 7 annoncé comme continuation directe de Unity 6 — **Woody**
- 2026-12-11 — Genre : auto-battler roguelike coop au tour par tour (à la The Bazaar / TFT), 2D pixel art — **Woody**
- 2026-12-11 — Plateformes : PC Windows, puis Android et iOS — **Woody**
- 2026-12-11 — Architecture : logique de jeu en C# pur, déterministe, à graine partagée ; Unity n'affiche que l'état — permet tests rapides et coop par échange d'actions — **Claude**, validé par **Woody**
- 2026-12-11 — Ordre : tranche jouable solo avant la coop — **Claude**, validé par **Woody**
- 2026-12-11 — Organisation : Claude Code + Codex sur le même dépôt, une branche par tâche, relecture croisée, `TASKS.md` partagé — **Woody / Claude**
- 2026-12-11 — Équipe : 5 agents Claude Code (.claude/agents) coordonnés par Claude Code ; Codex appelé via MCP (codex mcp-server, .mcp.json) pour outils, données, tests et relecture croisée — **Woody / Claude**
- 2026-12-11 — Connexion Codex : `codex exec` en ligne de commande au lieu de MCP (remplace la décision précédente sur ce point). Claude Code crée la branche `codex/…` avant l'appel et commite après — `codex mcp-server` n'existe plus dans Codex 0.177.1 ; `codex exec` est plus simple et ne demande pas de redémarrage — **Claude Code**, validé par **Woody**
- 2026-12-11 — Assemblies : outils d'éditeur dans `RogueLikeGame.EditorTools` (et non `RogueLikeGame.Editor`, qui masque `UnityEditor.Editor`). Dépendances figées et vérifiées par test : Gameplay → rien (sans moteur) ; Data, Network → Gameplay ; UI, EditorTools → Gameplay + Data — **Claude Code**
- 2026-12-11 — Équipe complète : 13 agents Claude (ajout de producer, balance-designer, narrative-designer, art-director, technical-artist, audio-designer, qa-tester, marketing-community) et 4 personas Codex (outils et données, tests, build et release, relecture) ; Woody directeur créatif — demande de Woody, organisation par **Claude Code**
- 2026-12-11 — Quotas : la réalisation lourde va à Codex par défaut ; Claude Code surveille sa consommation (70 % : délègue, 90 % : passage de relais écrit dans `TASKS.md`) — demande de **Woody**
- 2026-12-12 — Univers : celui des JDR de Woody (`docs/sources/JDR-WOODY.md`) — l'Église du Silence et le culte qui provoquent des calamités pour briser le voile du monde, la traversée du Labyrinthe, les éléments et les races du système D100 — avec une touche FF10 dans l'esprit seulement (`docs/sources/INSPIRATIONS.md`). Remplace les 3 pistes de `docs/NARRATIVE.md` — **Woody**
- 2026-12-12 — Combat : hybride à 2 rangs (avant : tanks et corps à corps ; arrière : mages, archers, soutiens) — **Woody**
- 2026-12-12 — Coop : duo uniquement (2 joueurs sur un plateau commun) ; l'ouverture à plus de joueurs pourra être étudiée plus tard — **Woody**
- 2026-12-12 — Durée d'une run : 45 à 60 minutes (une longue expédition, environ 20 rounds et plus). Conséquence : sauvegarde et reprise en cours de run obligatoires (mobile, coop) — **Woody** (conséquence notée par Claude Code)
- 2026-12-12 — Taille des sprites : pas de contrainte de 32×32. Le jeu doit être en vrai pixel art (grille de pixels nette, palette limitée), à la taille qui rend le mieux les personnages ; les boss peuvent être plus grands. Essais en cours avec Agent Sprite Forge (images via Codex, puis finition pixel art) — **Woody**
- 2026-12-12 — Direction artistique : B « Épopée 16 bits », pixel art 32×32 (`docs/ART.md`) — **Woody**
- 2026-12-12 — GDD v1 : héros sur le plateau ; duo de référence Aurun + Peikko (Aurun seul au prototype) ; Voile (vie) commun et bourses de lueurs séparées avec dons ; alliance des héros par l'Ordre du Dernier Rempart. Q4 à Q8 du GDD : la recommandation du game-designer s'applique par défaut — **Woody**
- 2026-12-12 — Direction artistique : dans l'esprit de *Crypt of the NecroDancer* et de *Celeste*, en inspiration seulement, sans reprendre d'assets, de personnages ni de palettes exactes. Concrètement : des personnages trapus et très lisibles, à gros contour sombre ; des couleurs saturées avec une couleur d'identité forte par personnage ; une animation expressive (rebond d'attente, écrasement et étirement) ; des décors pixel art riches en ambiance et en lumière. Les sprites restent sur un canevas de 32×32. Remplace la direction B « Épopée 16 bits » ; premier essai dans `docs/sources/art/pixel-essai/` — **Woody**
- 2026-12-11 — Déterminisme multiplateforme : générateur aléatoire maison (pas `System.Random`) et pas de `float`/`double` dans la résolution du combat et de l'économie, pour un résultat identique sur PC et mobile ARM — **Claude Code**

- 2026-12-12 — #030 utilise UI Toolkit avec un UIDocument, des vues dynamiques en C# et une feuille USS. Un même panneau adapte les cases cliquables à la résolution et prend en charge souris et toucher. — **Codex**

## 2026-12-12 — Périmètre de la 0.7 (après le playtest de la 0.6.0)
- **Fusion avec Éveils** (option B de l'atelier) : 3 copies donnent ★★, avec le choix d'un Éveil parmi 2 qui modifie une compétence ; ★★★ ajoute un effet nouveau à l'ultime. La fusion doit être visible (compteur de copies sur les cartes, animation, fenêtre de choix). La réserve est corrigée pour que le ★★★ soit atteignable à tous les coûts.
- **Plateau** : 2 rangs × 5 colonnes en solo, 10 colonnes en duo. Indicateurs « Équipe n/max », cases vertes ou rouges selon le rang préféré pendant le glissement, cadenas quand le plateau est plein.
- **Décor** : option A, l'estrade de marbre façon échiquier hanté, avec le salon des Haukke en parallaxe, sur une grille logique de 640×360 (docs/briefs/art/plateau-manoir.md).
- **Ensuite** : la frise prévisionnelle (l'ordre d'action visible pendant la préparation).
— Woody (« Oui, go » sur la recommandation de l'atelier)

- 2026-12-12 — #045 Lisibilité (UI Toolkit, inchangé) : synergies dans une colonne à gauche du plateau, lues dans les `SynergyData` (une unité compte une fois, plateau seul, comme `RunCombat.SynergyTiers`) ; la graine et « Recommencer » (avec confirmation) passent en bas de cette colonne. Attaques montrées par le code sans toucher au combat : étape d'élan séparée dans `CombatReplay` (0,6 s à ×1), projectile selon la règle de ciblage (`StrikeStyle`), impacts d'une compétence de zone groupés, cut-in d'Ultime de 0,8 s (0,4 s à ×2, aucun à ×4 ni en effets réduits). Poses dessinées optionnelles `Resources/PrototypeUnits/{id}_attack` et `{id}_ultimate`. Relique de l'élite : choix puis confirmation, puis porteur. — **Claude (ui-developer)**

- 2026-12-12 — #048 Typographie UI Toolkit. Woody valide Pixelify Sans (SIL OFL 1.1), en graisse par défaut. TextCore génère les atlas SDF à 64 px avec Manor Symbols en secours pour → ▲ ▼ ○ ● ★. La grille de 8 px donne 16 px pour le texte et les statistiques, 24 pour les sous-titres, 32 pour les bilans et impacts, 40 pour le logo et les Ultimes. Le panneau 1280 × 720 applique le facteur 1,5 en 1080p. Ombres et contours en #1b1028. — **Woody / Codex**

## 2026-12-12 — Équipements (validé par Woody : « Oui, recommandées »)
- **2 emplacements typés** par unité, héros compris : **Arme** et **Parure**.
- **Phase 1 : objets complets** uniquement. Les Fragments et l'Établi viendront en phase 2.
- **Reliques fusionnées avec les objets** : une relique devient un objet de rareté maximale, unique par run. Les 3 reliques actuelles sont converties.
- Les objets ne se perdent jamais : ils suivent l'unité ou retournent à la **Malle** (6 places). En coop, on peut donner un objet à son allié.
- Référence : docs/design/equipements.md. Elle remplace les « 3 objets » du GDD §6.4 et de BALANCE §2.3.

## 2026-12-13 — Plateau en vue de côté (validé par Woody : « Ça pourrait être sympa comme ça »)
- Alliés à gauche, ennemis à droite, face à face, en préparation comme en combat. Les règles ne changent pas : 2 rangs × 5 cases par camp ; le rang avant est la colonne proche du centre.
- Mise en page et duo en zigzag : docs/briefs/art/plateau-vue-cote.md et les maquettes dans docs/sources/art/plateau-cote/.
- Échelle des sprites : ×2 entier partout, pour des pixels nets (choix de Claude, à revoir si Woody préfère ×2,5 en combat).
- Woody demande aussi de revoir le design des éléments qui font « basique » : audit et kit d'interface en cours.

## 2026-12-13 — Kit d'interface : option A, bois prune et or (validé par Woody)
- Cadres en 9-slice sur 3 niveaux (case, panneau, fenêtre), 4 états de bouton, carte d'unité avec bandeau de rareté, plaque parchemin, barres ornées. Détails dans docs/briefs/art/kit-interface.md.
- Intégration par lots : lot 1 (cadres et boutons), puis lot 2 (carte, titre, barres), lot 3 (icônes de synergie, curseurs de volume), lot 4 (curseurs de souris).

## 2026-12-13 — Run longue : 22 rounds en 3 actes (validé par Woody pour la structure ; le reste en proposition)
- **Validé par Woody** : la run passe à environ **22 rounds** en 3 actes calés sur les décors : Salon (rounds 1 à 7), Bibliothèque (8 à 14), Crypte (15 à 21), puis le **boss final au round 22, dans la crypte**. Élites aux rounds 6, 13 et 20 ; mini-boss de fin d'acte aux rounds 7 (Varimas) et 14. Remplace « le boss final au round 22 en bibliothèque ou salle du trône » de `scene-plateau.md` §10.
- **Proposé par le game-designer, à valider** (détail, chiffres et pourquoi dans `docs/design/run-long.md`) : boss final **Orsolf Haukke, le Gisant** en 2 phases (phase 2 invoquée à sa mort) ; 3 nouveaux ennemis (Grimoire hanté, Veilleur des tombes, Dame Orélie) ; Voile de départ et maximum 30 avec soin de +6 aux rounds 7 et 14 ; avant-poste jusqu'au rang 6 (7 unités) ; revenu de base 6 à 9 par round ; défaite de mini-boss ou de boss final **sans avancer le round** (nouvelle tentative) ; 10 objets et 6 reliques sur la run.
- **Durée visée : 40 minutes** (35 à 45) en solo, au lieu de 45 à 60 minutes (décision du 2026-12-12), à confirmer.
- **Contraintes pour les programmeurs** : le plan à 7 rounds (démo, tests, empreintes) reste identique ; `ThreeStarsAreReachableAtEveryCost` doit tenir (réserve 14 / 12 / 11, `finalRound: 22`) ; le bot de test raisonnable gagne 40 à 70 % des runs, un bot idiot 0 %.
— **Claude (game-designer)** ; en attente de Woody pour les 6 questions de `run-long.md` §8.

## 2026-12-13 — Le Rival : l'IA ennemie qui compose son équipe (principe validé par Woody ; détail en proposition)
- **Validé par Woody** : le « Rival ». L'IA ennemie construit elle-même son équipe, de façon intelligente, tout en gardant des mini-boss et des mobs phares à chaque round.
- **Proposé par le game-designer, à valider** (détail, chiffres et pourquoi dans `docs/design/rival.md`) :
  - **Modèle hybride** : un **chef de vague écrit** par round (mob phare ou élite) ; les boss des rounds 7, 14 et 22 restent **entièrement écrits**, escorte comprise ; le Rival compose le reste.
  - **Ressources** : or propre (tableau par round), armée **persistante** qui fusionne vers ★★ et ★★★, **pool dédié** de copies (14 / 12 / 11, jamais la réserve du joueur), objets par calendrier, taille d'équipe par tableau.
  - **Stratégie** : score d'utilité en 5 termes (plan, rôles, puissance, fusion, adaptation) ; plan de synergies tiré en début d'acte et tenu ; placement tanks devant, tireurs et mages derrière, assassins en face des fragiles ; adaptation limitée au plateau combattu au round précédent (pas de triche, retard de deux rounds).
  - **Personnalité** : palette exclusive par acte (Squelettes du Salon, Pièces de la Bibliothèque, Gardiens de la Crypte).
  - **Difficulté** : budget et « niveau de jeu » (erreur, profondeur, regard sur le joueur), 4 crans ; jamais de PV gonflés.
  - **Lisibilité** : équipe du round N+1 composée et figée à la préparation du round N ; ligne d'annonce du plan.
  - **Duo** : un côté de Rival par joueur, un plan commun, boss unique (PV ×1,6) inchangé, aucune donnée réseau ajoutée.
  - **Mode** : option de moteur ; les vagues écrites restent le repli (tests, plan à 7 rounds, sauvegardes v4). Sauvegarde passe en version 5.
- **Critères d'acceptation** (200 graines) : bot raisonnable 40 à 70 %, bot idiot 0 %, Rival contre Rival aléatoire à budget égal au moins 75 %.
- **Découpage** : 3 tâches (moteur, simulation et calibrage, branchement UI et textes), voir `rival.md` §10 ; 10 questions pour Woody en §11.
— **Claude (game-designer)** ; en attente de Woody pour les questions de `rival.md` §11.

## 2026-12-13 — Salles mystère (?) et événements aléatoires (demande de Woody ; catalogue en proposition)
- **Demandé par Woody** : des événements aléatoires comme les salles « ? » de Slay the Spire ou les rencontres de Darkest Dungeon. Une porte « ? » ne révèle sa salle qu'en entrant : un texte court et 2 ou 3 choix.
- **Proposé par le narrative-designer, à valider** (détail, 24 événements, 3 événements propres au duo et structure de données dans `docs/design/evenements.md`) : tirage par la graine, un événement une seule fois par run, pool par acte (Salon, Bibliothèque, Crypte), toujours un choix « Partir » sans effet, **risque annoncé avec sa probabilité, résultat caché**, effets limités aux mécanismes existants (lueurs, Voile, objets, reliques, unités, ★, boutique, mana de départ, Rival et Intérêt du duc, Revenants). 2 salles « ? » par acte (6 par run), 3 chaînes d'événements (Bertrande, l'échiquier du duc, Pinchon). Noms proposés : Bertrande, Pinchon, Frère Amadis.
— **Claude (narrative-designer)** ; en attente de Woody pour les 7 questions de `evenements.md` §6.
## 2026-12-13 — #071, refonte UI (§7, amendement de #048)

Woody valide une police distincte pour les chiffres, le regroupement de la graine, de Recommencer et des options dans le menu ≡, la disparition des étapes après le tutoriel et le profil mobile ×2 (780 × 360). Pour l’essai T1, Codex utilise LegacyRuntime avec atlas SDF dynamique pour les nombres et conserve Pixelify Sans pour les mots. La comparaison en jeu des chiffres à 16, 24 et 32 px reste à faire.
— **Woody**, consigné par **Codex**.


## 2026-12-13 — Jalon « manoir à deux »

Woody valide le jalon complet de docs/design/campement-carte-duo.md : les tâches 1 à 7 du §4, Codex #078 à #084. Le Campement viendra ensuite (tâche 8). Recommandations adoptées : quatre bifurcations par acte, deux spécialistes libres en duo, cour commune à capacité fixe.


## 2026-12-14 — Entretien des ★★★ en duo

Woody garde la règle de #086 : en duo contre le Rival, chaque joueur paie 5 lueurs de son revenu par unité ★★★ déployée. Le revenu ne descend pas sous 4 lueurs, et le banc et l'épargne ne sont pas touchés. Le Rival reçoit aussi +2 lueurs par dotation. Résultat : solo 60,6 %, duo 58,2 %, duo coordonné 75,3 %. L'entretien doit être affiché clairement dans le détail du revenu.


## 2026-12-14 — Profondeur des compositions : Contres et Pactes

Woody trouve les compositions trop simples (« combiner des persos et c'est gagné »). Il choisit la piste **Contres et Pactes** :
- des traits de contre annoncés sur les élites et les boss ;
- 1 pacte au choix parmi 3 à chaque acte ;
- le Rival qui contre la synergie dominante.

Cette piste passe avant le Campement. Le roster plus large viendra plus tard. Tâches Codex #091 (conception) et #092 (première implémentation).

## 2026-12-14 — Réglages validés par Woody

Woody valide :
- le vote commun du Pacte au round 8 en duo ;
- l'objet de départ du Campement à 1 lueur ;
- la garde du Campement à 22 PV et 3 d'attaque.

Il demande aussi un **Campement-hub où l'on se déplace**, dans lequel chaque élément est animé et montre les améliorations, ainsi qu'une **analyse de l'état du jeu**.

## 2026-12-14 — Roster version JDR et noms empruntés

Woody accepte l'orientation du [roster JDR](design/roster-jdr.md) : 8 familles, dont Esprits du manoir, Atelier de Gromvir, La Chope salée, Reflets et Ordre du Dernier Rempart, et 26 recrues. Les lots A à D sont lancés après le nettoyage de la dette (#099).

**Règle assouplie** : les éléments de ses JDR inspirés de Final Fantasy ou de World of Warcraft peuvent être repris **à condition d'en ajuster les noms**, pour qu'aucun nom ni lieu d'une autre œuvre n'apparaisse tel quel. Les noms de Tolkien restent exclus.

## 2026-12-17 — #160 · Charme et Éveil — Woody, mise en œuvre Codex

Le charme reporte l’Éveil jusqu’à la première impulsion effective sur une cible valide. Cette impulsion purifie la Corruption une seule fois par porteur et par combat. Le journal et la simulation utilisent la même action de déclenchement. Protocole coop 9 pour séparer les versions du moteur. À la reprise, un journal antérieur à la version 2 avec Éveil déployé repart au début du combat pour éviter un curseur décalé.

## 2026-12-17 — #165 · Familles des héros — Woody, mise en œuvre Codex

Chaque héros compte une fois par famille sur le plateau. Aurun apporte Céleste et Ordre, Dagslys Céleste et Reflets, Peikko Gobelins et Atelier, Dorchadas Néant et Reflets, Fab Céleste, Sœur Lysanne Céleste et Ordre, Yunnah Chope. La spécialisation élémentaire d’Aurun remplace Céleste et conserve Ordre. Dagslys peut retrouver Prismatiques au palier 3. Les recrues gardent les familles de leur fiche d’origine.

Au palier 3, chaque choix ajoute une famille liée à la technique. Revenir au trait de base la retire. Le jeu déduit cette famille des choix déjà sauvegardés. Le protocole coop 11 sépare les simulations incompatibles. Le journal 4 reprend au premier événement les anciens combats susceptibles d’avoir changé, sans perdre la progression.

## 2026-12-17 — #166 · Peikko ingénieur — Woody, mise en œuvre Codex

Peikko héros conserve Gobelins et reçoit Chope de base à la demande de Woody. En 0.87, Atelier était de base et Chope venait du premier choix du palier 3. Ce choix donne désormais Blindage et Atelier. Surcharge conserve Prismatiques. La recrue reste inchangée.

Chaque attaque ordinaire déploie une tourelle si Peikko n’en a plus et qu’une case est libre. Sans choix, elle inflige Poison 1. Venin et Feu liquide portent la puissance à 2 pendant deux actions. Poste double complète le parc jusqu’à deux tourelles. Obus explosif applique la munition en zone. Chaque tourelle est ciblable et ne compte pas pour la victoire.

Les quatre indices de choix sont conservés. Le journal 5 relit depuis le début les anciens combats avec Peikko héros déployé. Le protocole coop 12 évite que deux versions simulent des invocations différentes.

## 2026-12-18 — #179 · Rotation par graine (Woody, mise en œuvre Codex)

Woody retient un socle fixe et une rotation pour aller vers 40 recrues actives sur 60 et environ dix héros. Codex utilise le flux PCG « expedition » séparé des achats et le flux « heroes » pour le Portail. Les identifiants triés sont conservés dans la sauvegarde et le journal réseau. La reprise locale sans roster rouvre le catalogue complet en conservant les offres. Les journaux coop sans roster rejouent les anciennes boutiques pour retrouver les commandes signées.

À valider par Woody pour garantir quatre membres sans changer les dégâts élémentaires des Ultimes ni les races narratives, Codex ajoute cinq affiliations secondaires. L’Idole compte comme Esprit, le Frère repenti et la Bibliothécaire pour le Néant, Rayât et Elena pour Céleste. Le catalogue initial ne contenait que trois Esprits et trois Néant. Les titulaires possibles réduisaient encore ces effectifs et ceux des Célestes. Les noms techniques sont dans CombatFamilies. Les dix familles sont testées avec chaque paire de héros.

## 2026-12-18 — #180 · Codex des Serments (Woody, mise en œuvre Codex)

Woody réserve les déblocages à l’expédition en cours. Les deux titulaires partagent leurs affinités, leurs compteurs et leurs ouvertures. Codex garde la rotation #179 et filtre les tirages de boutique et de recrutement. Le flux PCG « serment/identifiant » n’avance aucun autre tirage. Les objectifs et leurs compteurs appartiennent à RunState. Les sauvegardes locales antérieures sans livre conservent leur boutique. Le protocole coop passe à 15 pour éviter de rejouer des commandes avec une boutique différente. Les journaux du protocole 14 sont incompatibles.

UI Toolkit réutilise la fenêtre défilante, le sprite du grimoire et l’annonce des Ultimes de niveau 3. Valeurs et affinités proposées dans BALANCE. L’unique légendaire dispose d’une voie de déblocage ordinaire indépendante du tirage des Mystères.

## 2026-12-18 — #182 · Premier lot légendaire (Woody, mise en œuvre Codex)

Woody conserve les six légendaires de #181 et valide Le Maître des brumes et Don Gabriel sur son pégase de lumière. L1, L7 et L8 entrent dans le tirage au coût 5. Codex retient la voie de jeu des Pitons Chantants pour la page secrète du dragon, une victoire avec la Harpie déployée ou huit victoires cumulées, sans nouvelle salle. Gabriel demande 100 PV rendus et Dalleva 100 dégâts absorbés. Aucun des trois ne bénéficie d’une affinité initiale. Mer de brume et Charge céleste passent au niveau audiovisuel 4, La voûte tient au niveau 3. La pondération solo et les mesures figurent dans [BALANCE](BALANCE.md#182--premier-lot-de-légendaires). Le catalogue change d’empreinte. Terminer les expéditions 1.01 avant mise à jour et utiliser la même version entre partenaires.

## 2026-12-18 — #194 · Votes de rencontre en ligne — Codex

Le protocole 16 ajoute la commande `VoteMystery`. Chaque joueur envoie son choix pour la rencontre du tour. L’hôte ordonne les commandes et chaque moteur conserve le premier vote dans l’état synchronisé. Le second vote déclenche la validation commune avant toute dépense. Deux choix incompatibles rouvrent le vote. Une observation réussie l’annule aussi pour que le partenaire profite de l’information. La commande groupée reste utilisée en solo, en duo local et avec un partenaire automatique.

Les deux pairs comparent aussi l’empreinte des rencontres. L’invité vérifie la graine annoncée avec celle du journal. Les journaux coop du protocole 15 ne se chargent plus. Terminer les parties en ligne avant la mise à jour des deux postes.

- 2026-12-18 — #195 · Woody choisit B1 et Q2 C pour le combat. Codex garde les adresses de préparation et sépare les positions physiques hexagonales pour préserver la propriété en duo, les terrains de départ et les commandes de retenue. Protocole 17 et sauvegarde 15. [Détails du lot 1](design/combat-phase-2.md).

- 2026-12-18 — #198 · Woody valide Q3 B. Les terrains suivent l’occupation réelle de chaque hexagone. Codex ajoute une dalle disputée par rencontre, conserve les déclenchements de départ et renforce les alliés lors de la revanche finale. [Règles du lot 2](design/combat-phase-2.md) et [mesures](BALANCE.md).
