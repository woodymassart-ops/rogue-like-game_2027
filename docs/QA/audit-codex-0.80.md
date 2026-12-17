# Dernier Rempart · Audit Codex 0.80.0

17 décembre 2026 · Pour Woody · Branche `codex/158-audit` · Révision `b381093`

**Verdict — À corriger avant une démo publique.** Priorité à la sauvegarde locale qu’une fin de partie en ligne peut supprimer. Ensuite, rendre la défaite utile. Le jeu dispose désormais d’un bilan par unité, mais le retire précisément quand le Voile tombe à zéro. Pour la prochaine session avec Woody, je testerais la même défaite avec accès au journal, puis une revanche où le joueur peut nommer le changement qu’il vient de faire.

**Périmètre et preuves.** Relecture ciblée des scripts, données sérialisées, générateur, tests, GDD, BALANCE, dossiers de conception, TASKS et audit 0.75. Les chemins courts partent de `Assets/_Project/Scripts/`, avec `Run/` pour `Gameplay/Run/` et `Combat/` pour `Gameplay/Combat/`. Tests et données partent de `Assets/_Project/`. Les numéros de ligne désignent cette révision. Les tailles S, M et L correspondent à une correction localisée, une fonctionnalité traversant plusieurs écrans ou systèmes, et un chantier nécessitant plusieurs itérations.

Mesures nouvelles en mémoire sur les fichiers du dépôt et sur un portage JavaScript de la génération des cartes. Les résultats de combat cités viennent des campagnes du projet. L’assembly local exige System.Runtime 10, indisponible dans le processus PowerShell utilisé. Aucun lancement Unity, build, test NUnit, essai Relay, écoute ou mesure de performances pendant cet audit. Les 644 tests réussis sont ceux rapportés dans TASKS #157. Les défauts ci-dessous sont déduits du code. Les reproductions proposées restent à jouer.

## 1. Les dix améliorations les plus rentables

Ordre proposé par risque de perte, fréquence et effort. Les points 3 à 10 sont des propositions à arbitrer par Woody.

| Rang | Impact joueur et taille | Intervention précise | Fichiers | Risque à contrôler |
|---|---|---|---|---|
| 1 | Critique · S | Conserver la sauvegarde locale à la fin d’un duo distant. N’effacer que la partie dont l’identifiant correspond au point de reprise. | UI/PrototypeCamp.cs, PrototypeTheme.cs, SoloRun.cs | Une ancienne sauvegarde sans identifiant doit toujours pouvoir se terminer. |
| 2 | Très fort · S | En ligne, remplacer « Réessayer » par « Retour au salon » avec fermeture propre des deux côtés. Réserver la revanche synchronisée à une évolution ultérieure. | UI/PrototypeCombatView.cs, PrototypeGameController.cs, PrototypeOnline.cs | L’invité peut encore lire le bilan. Ne pas le renvoyer de force. |
| 3 | Très fort · S | Donner accès au dernier bilan et au journal même à zéro Voile. Afficher une cause et distinguer « Même graine » de « Nouvelle expédition ». | UI/PrototypeCombatView.cs, UI/UiText.cs, Run/RunCombat.cs | Préserver le versement unique des Archives et la visibilité des boutons en 720p. |
| 4 | Fort · S | À la première défaite, écrire soit « Tu avances en salle N », soit « Même gardien, tentative 2 ». Montrer coût en Voile, XP, relance et Détermination réellement disponibles. | UI/PrototypeCombatView.cs, Run/RunState.cs, UI/Preparation.cs | Ne pas promettre de compensation à un profil R0 ou après élimination. |
| 5 | Fort · M | Sur la carte, inscrire le gain d’XP près de chaque porte et prévisualiser le prochain palier du titulaire. Montrer le delta PV/ATQ après le combat. | UI/PrototypeMap.cs, PrototypeGameController.cs, Run/RunCombat.cs | Les visites cumulant plusieurs effets peuvent surcharger la carte. Garder les détails au survol ou au toucher. |
| 6 | Fort · M | Sur la carte d’achat, montrer le palier suivant, les exemplaires détenus et ceux restant en réserve. Dès R8 expliquer la fusion par deux des communes. En duo signaler les copies chez l’allié et proposer le relais existant. | UI/PrototypeFusion.cs, PrototypeInteraction.cs, Run/RunBoard.cs, Run/RunAwakenings.cs | Les exemplaires offerts et les cartes verrouillées faussent un simple compteur sur neuf. |
| 7 | Fort · M | À la première activation, nommer l’Éveil au-dessus du porteur et inscrire son résultat dans le journal, par exemple « Volée de chasse · 5 cibles ». Afficher « non déclenché » si le porteur est mort trop tôt. | Combat/CombatSimulator.cs, Combat/CombatEvent.cs, UI/CombatReplay.cs, PrototypeCombatView.cs | Un nouvel événement modifie les empreintes et les curseurs. Préférer une annotation de présentation si elle reste exacte. |
| 8 | Fort · S | Pour la refonte terrain en cours, conserver le sol sous les pieds, réserver un coin fixe au pictogramme et afficher l’effet réel quand une unité survole la case. | UI/PrototypeBoard.cs, PrototypeRoles.cs, Combat/TerrainCell.cs | Icône masquée sur les deux rangs centraux en duo ou confondue avec un statut. |
| 9 | Fort · M | Comparer sur trois unités le rendu actuel et un rendu sans réduction fractionnaire. Tester ensuite une silhouette plus cartoon sur un seul personnage, à taille identique. | UI/PrototypePortraits.cs, PrototypeAnimations.cs, Art/Sprites/Prototype/Resources/PrototypeUnits/ | Agrandir peut cacher le rang voisin. Faire valider les formes par Woody avant de refaire les planches. |
| 10 | Fort · S | Faire jouer cinq novices et deux binômes sans aide orale. Consigner première erreur, première 3★ visée et jouée, explication de la défaite et relance spontanée. | docs/QA/playtest-1-questionnaire.md, Tests/EditMode/Data/BalanceReport.cs | Un petit panel révèle des incompréhensions, sans estimer un taux de victoire public. |

### Ce qui a changé depuis [l’audit 0.75](audit-antigravity-0.75.md)

| Livraison | Acquis | Vérification encore utile |
|---|---|---|
| 0.76 · #154 | Gobelins ramenés de 61,09 à 53,09 % sur le panel de réglage. Mini-scènes compactées pour le troisième choix. | Sur les graines de contrôle, écart gobelin encore de +6,34 points à l’époque. Refaire le contrôle sous #157 et tester le défilement tactile. |
| 0.77 · #155 | E0R3 par défaut, compensation et Détermination, aperçu ennemi. | Le sentiment de blocage subsiste si le joueur ignore s’il avance. Les anciennes statistiques comptaient aussi les 3★ sur le banc. |
| 0.78 · #156 | Terrain séparé des sprites, bilan chiffré et journal intermédiaire, carte, banc, fiche de Taverne, copie du code coop, Aurun renommé. | Vérifier les superpositions en duo. Le bilan manque toujours sur la défaite définitive. La copie du code ne valide pas la reconnexion. |
| 0.79 et retraitement `c74b138` | Nouvelles animations, palette et hauteur rapprochées des originaux. | Contrôler le rendu en mouvement et la direction cartoon séparément. |
| 0.80 · #157 | Visites sans combat, XP partagée, Éveils uniquement à 3★, plafond de PV méta réduit de 41 à 15 %, déblocages du Domaine. | Vérifier les choix en conditions réelles, les captures #157 et le passage de la Découverte à la troisième partie. |

Restent ouverts dans les sources examinées le retour de novices consigné, l’homogénéité artistique, le mixage en combat dense, les textes dispersés et l’identité du build. Les anciennes captures ne permettent pas de conclure sur leur état visuel ou sonore actuel.

## 2. Bugs et risques techniques

### Bloquants pour une démo coop

**B1 · Perte d’une sauvegarde indépendante.** `UI/PrototypeTheme.cs:422-432,452-458,510-515` fait confirmer le remplacement en local et ouvre directement le salon en ligne. `UI/PrototypeCombatView.cs:792-803` appelle le versement de fin sans distinction. Après traitement du profil, `UI/PrototypeCamp.cs:157-167` efface la clé commune, y compris à distance. Reproduction proposée — sauvegarder un solo R8, rejoindre une autre expédition, perdre, revenir au titre. Vérifier la clé et la reprise R8 chez l’hôte et l’invité. Ajouter le cas d’un gain déjà versé. Utiliser le RunId conservé dans `UI/SoloRun.cs:25,46-47,89`.

**B2 · La revanche en ligne devient locale.** `UI/PrototypeCombatView.cs:804-811` ferme explicitement le réseau pour le Domaine, puis propose aussi Réessayer. `UI/PrototypeGameController.cs:178-181,187,214-231` recrée deux sièges avec onlineSeat à −1. Le nouveau SoloRun n’a pas de Link, donc Remote vaut faux (`UI/SoloRun.cs:16-17,105-111`). L’ancien pair peut encore être pompé (`UI/PrototypeOnline.cs:377-400`). Tester un seul clic de l’invité pendant que l’hôte lit le score. Aucun des deux ne doit entrer seul en préparation locale sous le même libellé.

### À corriger ou à trancher avant diffusion

| Priorité | Preuve et cas limite | Correction et test |
|---|---|---|
| Haute · reconnexion | `Network/RelayLink.cs:85-97,107-144` garde les octets partiels et la file de sortie quand la connexion tombe. L’hôte accepte ensuite une autre connexion. Une coupure entre deux fragments peut préfixer le prochain message ou livrer une fin de journal périmée. | Isoler les files par connexion. Couper un long WELCOME au milieu, reconnecter, exiger un seul accueil complet puis deux sommes égales. |
| Haute · rattrapage | `UI/PrototypeOnline.cs:152-164` ignore les résultats de Finish et Apply puis valide log.Count. En direct, `Network/LockstepPeer.cs:227-240` détecte au contraire une commande refusée. | Interrompre la reprise au premier refus, indiquer son numéro et réclamer un état cohérent. Introduire une commande de round périmé dans le test de reprise et vérifier que Resume ne valide pas le suffixe. |
| Moyenne · résumé trompeur | `Run/RunCombat.cs:614-625,703` calcule le poids du Silence avec les seuls événements Damage et réserve la cause aux défaites rejouables. Les pertes périodiques sont des EffectTick distincts dans `Combat/CombatSimulator.cs:895-902`. Le bilan les compte dans `UI/CombatReplay.cs:86-105`. | Mutualiser le calcul. Avec 30 PV de Silence, 70 directs et 50 de poison, le bilan doit donner 20 % du total, au lieu de 30 %. Tester aussi la défaite ordinaire et le nul. |
| Moyenne · Éveil | `Combat/CombatSimulator.cs:424-427,538-545` consomme OpeningUsed même si le charme a empêché l’impulsion. Aux attaques suivantes, la purification de Corruption reste active via `:479-481` et `Combat/LastingEffect.cs:67-72`. Les 76 pouvoirs utilisent le même emplacement dans `Data/PrototypeAwakenings.cs:143-144`. | Woody doit trancher si le charme annule ou reporte l’Éveil. Proposition — consommer à la première impulsion effective et purifier une seule fois. Tester charme initial puis Corruption posée après la première attaque. |
| Moyenne · chargement | `Run/RunEngine.cs:326-345,361-371` vérifie les bornes d’XP et les unités présentes mais ces contrôles n’imposent pas un titulaire unique par siège. `UI/SoloRun.cs:70-84` reconstruit directement le combat. | Tester un JSON avec titulaire absent, doublé ou deux unités sur la même case. Refuser avant simulation, préserver la sauvegarde. Ne pas compter sur la seule empreinte du catalogue pour valider l’état. |
| Moyenne · transport | `Network/LockstepPeer.cs:343-350` lit les numéros CMD et SUM avec int.Parse. `:178-183` traite les messages dans la boucle d’image. | Utiliser TryParse invariant, rejeter numéros négatifs et contenu illisible, puis fermer proprement en cas de trame invalide. Tester une trame tronquée sans exception. |
| À surveiller · déterminisme | `Run/Rival/RivalEvaluator.cs:51-58,95-101,138-155,182-188` compare des scores double, parfois à égalité exacte. Le départage ordinal existe. Aucune divergence observée ici. | Comparer achats, placements et empreintes tour par tour sur deux builds cibles avec les mêmes graines. Si divergence, passer à un score entier borné avec règle d’arrondi explicite et versionner la transition. |

**Visites et reprise.** La séparation est bien effective dans le moteur du Manoir. `Run/RunEngine.cs:1012-1023` avance directement en visite et `Run/RunCombat.cs:88-108,300-303` interdit le combat. `Tests/EditMode/VisitFlowTests.cs:14-61` couvre les cinq types avec un héros à 5 000 PV et 1 000 ATQ. Ce test isole le parcours. Ajouter avec les vraies données une visite après défaite, une malle pleine, un choix d’Éveil en attente et une déconnexion entre les deux Prêt. Vérifier une seule avance, sans XP, série ni prime de combat.

La **version écrite est 14** (`Run/RunEngine.cs:32,428`). La v13 citée par TASKS est une entrée de migration. Les anciennes parties reconstituent l’XP depuis les salles traversées et reviennent en préparation si nécessaire (`:237-264,385-399`). Les tentatives passées ne sont pas déductibles de cette seule route. Ne pas promettre une restitution exacte. Conserver des fichiers de référence v13 et v14 en solo et duo avec curseur non nul.

## 3. Équilibrage

### Ce que gagnent les profils

Campagne #157 publiée dans [BALANCE](../BALANCE.md), graines 1 à 2 000, Rival 1, bot raisonnable, M0 E0R3, Aurun puis Dagslys en duo. Les valeurs sont des victoires de partie.

| Profil | Avant #157 | 0.80 | Écart |
|---|---:|---:|---:|
| Solo neuf, 3 reliques | 5,85 % | 27,75 % | +21,90 pts |
| Solo complet, 10 | 56,25 % | 57,70 % | +1,45 pt |
| Duo neuf, 10 | 19,20 % | 28,10 % | +8,90 pts |
| Duo complet, 10 | 42,20 % | 46,15 % | +3,95 pts |

Le gain principal concerne le premier profil. Le différentiel complet/neuf reste de **29,95 points en solo et 18,05 en duo**. Le solo mélange talents, objets, nombre de reliques et difficulté adaptative. Il serait abusif d’attribuer l’écart à l’XP seule. La Découverte gagne 35 % sur profil neuf. La quitter pour le solo neuf standard représente 7,25 points de moins dans ces essais. Mesurer la troisième partie séparément, avec le profil réellement acquis.

Le bot choisit souvent la première option et prépare l’étal même en visite (`Tests/EditMode/Data/RunSimulation.cs:908-948`). `BalanceReport.cs:19-48` imprime les victoires sans seuil de régression. Ajouter les distributions par acte, les choix A/B alternés et une série indépendante de graines 2 001 à 4 000. Distinguer les morts avant revanche des échecs après revanche.

### Courbe par acte recalculée

Pourcentage des statistiques ennemies **après étoiles**, hors effets, objets, formation et composition. En solo le coefficient vaut pour les PV et l’ATQ. La colonne duo indique PV puis ATQ avec les Offrandes. Calcul entier de `Run/RunPlan.cs:30-71` appliqué dans `Run/Rival/RivalPersistence.cs:28-40`. Une valeur de 116 signifie ×1,16.

| Acte et salle si combat | Découverte | Solo neuf (3) | Solo avancé (8–10) | Duo |
|---|---:|---:|---:|---:|
| I · R1–5 | 63 | 80 | 85 | 76 / 76 |
| I · R6 élite | 42 | 53 | 57 | 51 / 51 |
| I · R7 gardien | 80 | 101 | 108 | 97 / 97 |
| II · R8–13 | 68 | 86 | 92 | 44 / 69 |
| II · R14 gardien | 55 | 69 | 74 | 49 / 49 |
| III · R15 | 86 | 109 | 116 | 57 / 88 |
| III · R20 élite | 97 | 122 | 131 | 64 / 99 |
| III · R21 Veillée | — | — | — | — |
| III · R22 final | 69 | 87 | 93 | 70 / 70 |

- **Acte I.** R6 → R7 monte de 53 à 101 pour le solo neuf sur la voie élite. Sur la voie service, le joueur arrive directement au gardien. Prévenir avant la porte et vérifier le Voile à l’entrée.
- **Acte II.** Le Rival peut aligner des 3★ dès R10. Son nombre de places varie de 6 à 8. La réduction des PV en duo rend déterminant l’ordre des premières actions. Comparer les morts avant première action, tous sièges confondus puis séparément.
- **Acte III.** R14 → R15 passe de 74 à 116 en solo avancé et le Rival a neuf places. R21 est une Veillée sur la carte normale. Le chiffre historique de 182 % à R21 n’est donc plus une vague jouée. Mesurer les pertes de Voile par combat réellement engagé et le taux de passage R15 puis R22. Ces multiplicateurs ne donnent pas les taux de défaite.
- **Effet de seuil.** Élargir la réserve de 3 à 4 puis de 6 à 8 relève le coefficient de 69 à 72 puis 74. `Run/CampProfile.cs:243-262` permet ce changement par progression ou achat. À composition inchangée, un déblocage peut rendre les ennemis plus forts. Comparer les mêmes profils juste avant et après chaque seuil en gelant la courbe. En Découverte le coefficient 55 reste actif sur les trois actes, même si les restrictions de terrain cessent à R8.

### Aurun et la valeur d’un détour

J’ai porté en mémoire PCG32, ses sous-flux par acte, les 24 dispositions, les largeurs de couloirs et les liaisons de `Run/ManorMap.cs:85-146,224-248`. Pour chaque graine de 1 à 2 000, énumération des chemins légaux par acte, puis combinaison des distributions d’XP. Chaque graine pèse autant, chaque chemin complet d’un acte est équiprobable. Pas de revanche, de mort, de modification de carte par une double suite de Mystère, ni de préférence du joueur. Les résultats décrivent **l’offre de parcours**, sans exécution du simulateur de combat C#.

- Moyenne de **12,53 combats avant R22**. Après R14, 35,67 % des chemins pondérés atteignent déjà 16 XP. Avant R22, 93,71 % les atteignent. Sur chacune des 2 000 cartes, au moins une route reste sous le plafond et au moins une l’atteint.
- Exemple vérifiable, graine 1. Marchand, Trésor, Repos, Mystère, Élite entre R1 et R7 donnent avec le combat initial et le gardien **6 XP**. Mystère, Élite, Combat, Combat, Élite donnent **10 XP**. La première route entre à R8 niveau 2, la seconde niveau 3. Afficher cette différence avant de choisir.
- Le seuil est de 4 XP par niveau, jusqu’à 16. Combat +1, élite +2, boss +3, même en cas de défaite, visite +0 (`Run/RunState.cs:175-178`, `Run/RunCombat.cs:102-108,654-660`). Une revanche peut donc changer le niveau. L’XP du dernier combat ne peut plus servir après une victoire finale.

**Mesure des données.** Lecture des 37 UnitData de coût positif du dossier `Data/Prototype/` avec Aurun titulaire. Médianes séparées de 45 PV et 5 ATQ. Les neuf communes, quatorze coûts 2, dix coûts 3, trois coûts 4 et un coût 5 n’apparaissent pas tous dans une même rotation. Hors équipement, synergies, camp et talents, `auron.asset:21-22` et `Run/RunCombat.cs:280-297,529-571` donnent les valeurs suivantes.

| Comparaison | PV | ATQ |
|---|---:|---:|
| Aurun niveaux 1 / 2 / 3 / 4 / 5 | 70 / 94 / 119 / 143 / 168 | 6 / 8 / 10 / 12 / 14 |
| Médianes des recrues 2★ | 90 | 10 |
| Médianes des recrues 3★ | 180 | 20 |
| Brok 3★, coût 2 | 240 | 24 |
| Ignaf 2★ puis 3★, coût 3 | 192 / 384 | 22 / 44 |
| Nalthevos 3★, coût 3 | 380 | 28 |

**Le ressenti de Woody reste plausible au niveau maximal.** 19 des 37 recrues à 3★ dépassent strictement les deux valeurs d’Aurun niveau 5. Ignaf le dépasse déjà à 2★, avec une vitesse de 3 contre 5. L’armure de 3 de Nalthevos et celle de Porte (78 PV, 3 ATQ, 3 armure à coût 2) méritent un contrôle de survie. Ces écarts bruts ne prouvent pas un avantage en victoire. Les recrues multiplient aussi les valeurs fixes de dégâts, soins et boucliers par quatre. L’XP ne fait pas évoluer les 14 dégâts et 10 soins fixes de l’ultime de base d’Aurun (`Data/Prototype/auron-ult.asset:24-37`). Le bonus méta est additif avec sa croissance mais s’applique après étoiles aux recrues.

**Essai conseillé.** Comparer le jeu actuel à une variante où Essence partagée gagne 2 dégâts et 2 soins par niveau, soit 22 et 18 au niveau 5, sans changer l’attaque de base. Suivre soins utiles, dégâts, ultimes lancés et survie au premier ultime en R7, R14, R15 et R22. Isoler les arbres remplaçant l’ultime. Garder la variante seulement si la contribution est perceptible et si les victoires M0 restent à moins de 3 points du témoin sur un panel indépendant. Seuil proposé à Woody.

### 3★, Éveils, reliques et objets

**3★ ciblée.** Le résultat de 80,41 % de #155 compte une 3★ quelconque, banc compris, sur profils complets. Il ne répond pas à « puis-je finir ma recrue favorite ? ». Hors Découverte, six identités au plus par coût dans la rotation. Avec Aurun titulaire solo, une recrue précise de coût 2 a donc 6 chances sur 14 d’en faire partie si le tirage est uniforme. En E0, neuf achats ordinaires pour une 3★ hors aide. À partir de R8, quatre suffisent pour une commune achetée entièrement après le changement (`Run/RunBoard.cs:147-151,174-198`). Simple Paul dispose de neuf exemplaires au départ, exactement la demande standard, avant offres, partage et cadeaux. Montrer la rotation avant de conseiller de relancer.

**Économie à surveiller.** Dès R8, quatre communes identiques achetées 4 se revendent 6 après fusion, soit +2 hors relances, avec une relance possible via la Cloche. `Run/RunEngine.cs:21-28,726-734,824-861` utilise GrantedCopies pour le stock, pas pour le prix. Mesurer la fréquence et la valeur cumulée avant de modifier cette récompense. Comparer un plafond de revente de 4 pour cette seule fusion assistée. Les copies disponibles, le coût des relances et le revenant limitent l’opération.

**Éveils.** Recalcul sur les 38 lignes du [lot B](../design/lot-b-profondeur.md), Aurun recrutable inclus. Sur 114 000 combats appariés de #157, la moyenne non pondérée des 76 gains est de **+3,79 points**. Pour 15 paires sur 38, l’écart entre les deux options ne dépasse pas 0,5 point. Un faible écart peut être souhaitable si les usages diffèrent.

| Porteur | Gain A / B en points | Décision proposée |
|---|---:|---|
| Frère repenti | +5,6 / +5,5 | Tester les deux camps complets en duo, les effets collectifs touchent potentiellement plus de cibles. |
| Dorchadas | +1,6 / +1,1 | Mesurer mana effectivement retiré et ticks de poison avant la mort. Éviter un retrait sur jauges déjà vides. |
| Bibliothécaire | +4,7 / +1,3 | Comparer Marque et ralentissement contre un boss rapide. |
| Rayât | +4,8 / +1,4 | Comparer dégâts immédiats et Marque dans une équipe rapide puis lente. Afficher les dégâts supplémentaires attribuables à la Marque. |
| Elise | +4,8 / +1,9 | Refaire le duel sur des graines inédites avant de renforcer B. |

Les combats isolés supposent une 3★ déjà alignée. Ajouter au bilan de simulation le nombre de parties avec 3★ visée, choisie, déployée, ayant effectivement déclenché son Éveil, puis le nombre de combats restants. C’est la mesure manquante pour distinguer un pouvoir faible d’un pouvoir vu trop tard.

**Reliques et objets.** Les mesures individuelles publiées dans BALANCE #136 précèdent les visites et la nouvelle courbe. Cloche des revenants 67,7 % et Sifflet de Gromvir 65,3 % en solo M0 complet, contre 59,5 % de moyenne des reliques. Balance dorée gratuite au R1 à 64,7 % (+18,1 points), Cendre vive +0,5 et Siphon d’encre +1,3. L’avantage de la Balance dépend des combats restants et des lueurs conservées. En 0.80, le témoin solo complet sans Offrande gagne 46,55 % contre 57,70 % avec réserve complète, **+11,15 points pour l’ensemble du changement**, courbe incluse. Refaire les paires avec coefficient fixe, objet proposé à son vrai prix au premier Marchand admissible, puis à R15. Mesurer lueurs nettes, déclenchements par combat et taux de choix. Aucun nerf individuel justifié par ces seules anciennes mesures.

## 4. Lisibilité et ressenti

**Première minute.** Limiter le premier objectif de Peikko à acheter puis poser une recrue. Faire pulser une carte abordable puis sa ligne recommandée. Montrer la cible du premier coup et laisser le joueur déplacer la recrue pour constater le changement. À la première visite, remplacer Prêt par « Continuer vers la porte » si aucun combat n’est prévu. En duo, indiquer quel siège doit encore choisir. Vérifier le retour du focus après fermeture d’une fiche et la lecture sans survol.

**Sprites.** J’ai inspecté les originaux d’Aurun, Dagslys et Ignaf et la planche d’attente d’Aurun. Les contours sont francs à taille native. Les mèches, reflets d’armure et lames d’Aurun se disputent quelques pixels autour du visage. Les 37 dossiers Anim contiennent 185 planches avec filtre Point et mipmaps désactivées dans les métadonnées. `UI/PrototypeAnimations.cs:37-48` reconstruit aussi en Point. Une piste vérifiable reste le redimensionnement fractionnaire des portraits et le facteur de 0,9 à 1 du plateau (`UI/PrototypePortraits.cs:297-336`). Il peut rendre les pixels irréguliers ou scintillants. Le flou en jeu n’a pas été reproduit ici.

Faire deux comparaisons séparées en 720p et 1080p, au repos puis en attaque. D’abord même dessin, échelle entière et pieds alignés au pixel physique. Ensuite même échelle, tête légèrement plus grande, yeux plus contrastés, deux masses de cheveux et trois valeurs par matière, sans micro-reflets concurrents. Garder la pose et la palette. Faire choisir à Woody à taille de jeu. Aucun retraitement global avant cette comparaison.

**Terrain et combat.** `UI/PrototypeBoard.cs:277-305,310-344` sépare déjà le marquage et le pictogramme. Tester Autel et Braises, proches en teinte, sous deux grandes silhouettes, puis Brume consommée et Givre expiré. Garder le terrain visible et griser uniquement l’effet consommé. En mouvement réduit, remplacer l’impulsion d’Éveil par un badge fixe et une ligne de journal. Tester deux ultimes, une mort et un Éveil simultanés avec musique et effets baissés séparément. Donner la priorité sonore au danger ou à la décision utile.

**Après la défaite.** En R3, les revanches donnent +4 puis +6 lueurs, une relance et +8/16/24 % PV et ATQ plafonnés (`Run/RunState.cs:185-187`, `Run/RunCombat.cs:497-500`). Exemple de bilan à tester — « Le premier rang est tombé au tour 4 sur 14. Même gardien. +4 lueurs, 1 relance, +8 % PV et ATQ. » Proposer « Revoir le premier K.-O. » et « Modifier le placement ». En cas de perte définitive, montrer ce que les Archives permettent d’acheter immédiatement. Le bilan actuel identifie les lignes par nom seul (`UI/PrototypeCombatView.cs:756-768`). Ajouter siège et case pour les doublons.

## 5. Contenu et rejouabilité pour une démo Steam

Le Manoir suffit pour tester la promesse. Je proposerais une démo solo et duo local jusqu’au gardien R7, suivie d’un choix au Domaine et d’une deuxième route. Garder une version longue de contrôle. **Cette coupe masque la fusion assistée de R8 et risque de ne jamais montrer un Éveil.** Avant de la retenir, comparer à une fin R14 et à une Taverne de démonstration proposant une 3★ avant R7, sans importer ce cadeau dans les mesures du mode normal.

- **Raison de rejouer.** Montrer à la sortie la porte non prise, un héros disponible et un objectif concret pour la prochaine tentative. Faire réagir Peikko à la première défaite puis à la victoire contre ce même gardien. Éviter un deuxième tutoriel complet.
- **Promesse coop.** Faire réussir un transfert de copie et une décision commune avant la fin. Si le réseau est annoncé, le tester sur deux machines jusqu’à la déconnexion et au retour. Sinon limiter explicitement le périmètre présenté au duo local avec accord de Woody.
- **Build propre.** Fixer l’identité avec Woody. `ProjectSettings/ProjectSettings.asset:16-17` contient encore DefaultCompany et Rogue Like Game. Tester l’accès aux anciens profils avant changement d’identité. Vérifier démarrage hors ligne, nouvelle sauvegarde, reprise, manette si annoncée, crédits et provenance des assets, résolution minimale, sortie et redémarrage. Épingler la version Unity alpha validée pour ce build.
- **Langues et retour.** Déclarer seulement les langues réellement jouables. Pour une démo anglaise, extraire d’abord les chaînes du parcours retenu et tester l’expansion du texte. Fournir une action de copie du numéro de version, graine et variante pour les retours, sans identifiant personnel ni code de salon.

## 6. Dette technique qui freinera la suite

1. **Règles dupliquées.** Le GDD ligne 109 et `design/heros-et-progression.md:114` promettent encore +41 % face à +15 % ligne 96 et `Run/CampProfile.cs:74,88`. Marquer les paragraphes historiques et générer un tableau court depuis les constantes. Séparer explicitement version de jeu, de sauvegarde et de protocole.
2. **UI et transitions.** Le contrôleur partiel répartit préparation, réseau, paiements et restitution du combat dans plusieurs fichiers. Extraire d’abord une fonction de décision testable qui fournit les actions de fin selon phase, mode et présence d’une sauvegarde. Les deux bloquants doivent devenir des tests de cette fonction.
3. **Catalogue et migrations.** Les assets Unity, `Editor/PrototypeGenerator.cs`, les compléments à la volée de `Data/PrototypeManor.cs:141-162` et les empreintes historiques par couple de héros peuvent dériver. Comparer en CI les identifiants, stats, compétences et empreintes de la base sérialisée et de celle des simulations. Conserver un jeu de sauvegardes avant chaque changement de format.
4. **Mesure de combat.** Une seule définition des dégâts et soins utiles devrait alimenter le résumé, le journal et les tests. `UI/PrototypeCombatView.cs:756-758` reparcourt les événements par unité. Si le profilage montre un coût perceptible, agréger en une passe. Mesurer également le découpage des textures à la première apparition et la mémoire après trois parties. Aucun ralentissement chiffré sans build profilé.
5. **Tests de parcours.** Compléter les tests EditMode par un scénario PlayMode qui ouvre une visite, ferme une modale, reprend une sauvegarde et termine une partie. Conserver les tests de journal déterministe et ajouter des assertions sur les résultats visibles. Une même empreinte ne garantit pas que le bouton proposé soit le bon.

## Plan en trois lots ordonnés

### Lot 1 — Protéger la partie et la reprise

**Contenu.** Corriger B1 et B2, vider les fragments à la déconnexion, arrêter le rattrapage sur erreur, renforcer les contrôles de sauvegarde et couvrir les visites en réseau. Synchroniser les versions documentées.

**Critères de fin.** Une sauvegarde solo R8 reste reprenable après victoire et défaite en ligne sur chacun des postes. Aucun bouton distant ne crée silencieusement une partie locale. Deux pairs retrouvent la même empreinte après interruption d’un journal fragmenté. Les cinq visites passent sans combat ni double gain. Les reprises v13 et v14 passent en solo et duo, les fichiers incohérents sont refusés proprement.

### Lot 2 — Comprendre la défaite et voir son équipe progresser

**Contenu.** Bilan terminal, rappel de revanche, XP sur les portes, compteur de fusion, preuve d’activation des Éveils et validation de la refonte terrain. Comparaison graphique avec Woody et essai isolé de l’ultime d’Aurun. Relancer les profils de référence et les témoins indépendants.

**Critères de fin proposés.** Sur cinq novices, quatre expliquent sans aide s’ils avancent ou rejouent, citent une cause de défaite et identifient le prochain palier de fusion. Les deux binômes retrouvent le porteur d’un Éveil et l’effet d’une case occupée. Captures solo et duo lisibles en 720p et 1080p, direction validée par Woody. Rapport par acte avec première 3★ déployée, déclenchements, pertes de Voile et contribution des héros.

### Lot 3 — Choisir et éprouver la démo

**Contenu.** Comparer les coupes R7 et R14, choisir la durée et les modes avec Woody, soigner le retour au Domaine, finaliser l’identité, les langues annoncées et les crédits. Tester le build Windows sur deux machines propres.

**Critères de fin proposés.** Chaque mode annoncé est jouable du lancement à une deuxième expédition. Au moins quatre novices sur cinq voient un Éveil et trois relancent spontanément. Les deux binômes utilisent le relais. Aucun blocage, perte de sauvegarde ou désynchronisation sur le parcours retenu. Woody valide la coupe, le rendu des sprites et le périmètre public.
