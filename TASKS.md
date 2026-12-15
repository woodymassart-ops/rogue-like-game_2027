> **Où on en est (14/12, 16 h 30)** — Livrées aujourd'hui : 0.21.0 (Contres et Pactes), 0.22.0 (PNJ), 0.23.0 (Campement), 0.23.1 (animations de Thierry et Dagslys), 0.24.0 (Campement-hub), 0.24.1 (bouton « À deux · même écran », graine aléatoire). **Codex a atteint sa limite hebdomadaire jusqu'au 19/12 à 15 h 03** : Claude reprend la file lui-même.
> **File de Codex (départ à 17 h 23)** : #099 dette technique (0.24.2), puis #101 lot A, #106 coop en ligne, puis #102 à #105 (lots B à E). Les consignes sont prêtes.
> **Validé par Woody** : le [roster JDR](docs/design/roster-jdr.md) (9 familles, 33 recrues, avec le Labyrinthe) ; les éléments FF et WoW sont repris en ajustant leurs noms ; Unity Gaming Services est lié au projet (Lobby, Relay, Authentication) ; les paquets réseau sont installés.
> **En attente de Woody** : l'accès Discord ; la démo en coop locale ou en ligne ; 5 parties en duo avec de vraies paires.

> **#122 · Retours du duo en ligne · Codex + Claude · Fait (0.46.0)** — Le siège 2 voit le combat (PumpOnline lance le replay dès la phase Combat, quel que soit le joueur qui déclenche) et agit sur ses unités (commandes en attente de l’hôte acceptées, « Passer la main » masqué en ligne) ; duo limité à 6 unités par joueur (5 recrues + héros), entretien duo 3 ; champ du code lisible (fond sombre, majuscules). Reste à vérifier sur deux PC.

> **#121 · Marque, Lien d'âme, Mutisme, Gel · Codex, relu par Claude · Fait (0.45.0)** — Quatre Ultimes, moteur, fiches, journal, glyphes et sons existants. Générateur et quatre assets synchronisés.
> - **Règles** — [Effets](docs/design/effets-durables-et-bestiaire.md), [mesures](docs/BALANCE.md). Peikko marque, Ipapip gèle, le Golem partage les dégâts avec sa cible et le Chevalier noir inflige Mutisme.
> - **Courbe** — 423, 416, 287, 173, 50 et 34 victoires sur les mêmes 1 000 graines par Menace. Pic de 100 défaites au round 14.
> - **Vérifications** — Hors Unity, 17 tests d’effets et 2 tests audio réussis, deux BalanceReport identiques. Claude doit régénérer et vérifier les données sous Unity, relancer EditMode et BalanceReport, vérifier les badges et actualiser les empreintes.

> **#120 · Progression unique · Codex, relu par Claude · Fait (0.44.0)** — Salle d’armes, douze talents, portail de Menace 0–5, race du héros narrative. Le profil v3 rembourse les anciens achats. Le protocole 2 conserve la Menace de l’hôte et les deux arbres à la reconnexion.
> - **Règles** — [Arbre et Menace](docs/design/heros-et-progression.md), [barème et mesures](docs/BALANCE.md#120--progression-unique--15-décembre-2026--codex). Coûts 4, 8, 12, 16 par branche, réinitialisation gratuite. Contres à 3, Pactes à 5. Score +10 % de la base par niveau.
> - **Courbe** — 426, 417, 292, 176, 50 et 36 victoires sur les mêmes 1 000 graines par niveau, sans talents. À surveiller avec Woody, le passage à 4 coûte 12,6 points de victoire au bot.
> - **Vérifications** — Compilation C# hors Unity avec références locales, 18 cas ciblés réussis sous .NET avec substituts, deux rapports identiques. Claude doit relancer EditMode et BalanceReport sous Unity, contrôler les captures 34c-arbre et 34d-menace en 1280 × 720, tester Relay et actualiser les empreintes. Générateur inchangé.

> **#119 · Répartition des éléments · Codex, relu par Claude · Fait (0.43.0)** — 34 recrues, huit changements d’élément, aucun ajout. Au moins trois recrues et deux rangs par élément.
> - **Règles** — [Inventaire et mesures](docs/BALANCE.md#119--répartition-des-éléments). Priorité au partenaire distant puis aux recrues. Une Éclipse avec Aurun par combat, sans limite entre recrues. À valider avec Woody, notamment le thème Poison de Ricksack.
> - **Courbe** — 426 victoires sur 1 000, défaites continues R5–22. Terre culmine à 38,4 %, Néant à 12,9 %. Brasier 74/108 parties possibles, Fonte 59/106, Éclipse 11 078 déclenchements contre 30 587 en 0.42.0.
> - **Vérifications** — Six cas ciblés réussis sous .NET avec substituts, deux rapports identiques. Claude doit régénérer les données de PrototypeGenerator, relancer EditMode et BalanceReport sous Unity, vérifier le duo et actualiser les empreintes laissées intactes.

> **#118 · Score, Archives et bilan · Codex, relu par Claude · Fait (0.42.0)** — Bilan de victoire et de défaite, paiement commun au duo et conseils déterministes.
> - **Règles** — [Barème et exemples](docs/BALANCE.md#118--score-et-archives--15-décembre-2026--codex). 8 Archives au R10 contre 20 pour la victoire de référence. Les anciennes sauvegardes ne comptent que les victoires spéciales enregistrées après la mise à jour.
> - **Interface** — Sept lignes, total, reçu du Domaine et un à trois conseils. Cases teintées, contour coloré, icône de 28 px et infobulle ajustée au texte.
> - **Vérifications** — Compilation C# hors Unity de Gameplay, Data, UI et des deux fichiers de tests. Six cas réussis sous .NET avec sérialisation de substitution. Claude doit relancer EditMode, contrôler 06-fin et 31b-terrain à 1280×720, vérifier le tactile et actualiser les empreintes laissées intactes.

> **#117 · Cases de terrain · Codex, relu par Claude · Fait (0.41.0)** — 2 ou 3 cases déterministes par combat, des deux côtés. Les 13 Contres nomment les lots visibles. Déclenchements invisibles supprimés, Pactes conservés.
> - **Règles** — [Sept effets, conversion des lots et courbe](docs/BALANCE.md#117--cases-de-terrain--15-décembre-2026--codex). L’effet suit l’occupant initial. Préparation et replay avec glyphes, infobulles et paliers de famille actualisés.
> - **Courbe** — 424 victoires sur 1 000 (42,4 %), deux BalanceReport hors Unity identiques. Défaites continues du R5 au R22, 120 au R14 et 116 sur R15–21. Adversaires de #116 inchangés.
> - **Vérifications** — Compilation Gameplay, Data et UI contre les références Unity. 190 cas ciblés réussis sous .NET avec substituts. Claude doit relancer EditMode et BalanceReport dans Unity, vérifier le survol, l’appui long et les captures 1280×720 (03-placement, 04-combat, 31a-frise-contres, 31b-terrain), puis actualiser les empreintes laissées intactes.

> **#116 · Bestiaire élargi · Codex, relu par Claude · Fait (0.40.0)** — 13 adversaires et imports, formations fixes, chefs du Rival et sélection Élite. Chandelier-mère au round 7 et Dame Orélie au 14. À mi-vie, changement d’Ultime et bandeau dans le replay.
> - **Courbe** — Escortes réduites aux rounds 10–13, araignée ★2 aux rounds fixes 12–13, PV et ATQ de 140 à 164 % aux rounds 15–21. Le pourcentage entre dans l’empreinte du Rival.
> - **Règles** — [Statistiques et adaptations](docs/BALANCE.md). Nuée sur une case, golem ralentisseur, chevalier protégé contre un Ultime, soin fixe de la sorcière et fanfare persistante. L’empreinte du catalogue du Rival change.
> - **Vérifications** — 13 GUID uniques. Claude a régénéré les données et mesuré 399 victoires sur 1 000 dans Unity avant ajustement. Après ajustement hors Unity, 27 cas ciblés réussis sous .NET, deux rapports identiques, 405 victoires sur 1 000. Maximum hors boss sur trois rounds de 23,7 % des défaites, 21,2 % aux rounds 15–21. Surveiller les 127 défaites au round 14. Claude doit relancer EditMode et BalanceReport, vérifier les captures 1280×720 et actualiser les empreintes laissées intactes.

> **#115 · Effets sur la durée · Codex, relu par Claude · Fait (0.39.0)** — Sept effets, journal, replay, compteurs sous les PV, sons existants et rapports de combat. Floraison régénère, Cocon empoisonne, Soupe brûlante brûle aussi un ennemi, Prêt prolongé corrompt et Plan de bataille accélère.
> - **Règles** — [Combinaisons et ordre des effets](docs/design/combos-elementaires.md). Brasier (Flamme + Poison), Vapeurs (Flamme + Abyssal), Corruption (Néant + Poison) et Racines (ralentissement de zone). La compétence éveillée purifie son lanceur. La Corruption rembourse les PV réellement perdus. Les cinq assets et le générateur sont synchronisés.
> - **Vérifications** — Compilation C# hors Unity, 118 cas combat/replay dont 200 plateaux supplémentaires et 2 tests audio réussis sous .NET. Claude doit lancer EditMode, la simulation et les captures en 1280×720, vérifier le son et les issues avant de renouveler les empreintes laissées intactes. Police inchangée. Dans Pixelify Sans, la ligature fi (glyphe 263) ressemble à un A et le C ne s’ouvre que sur 80 unités sur 1 000.

> **#114 · Carte à embranchements · Codex, relu par Claude · Fait (0.38.0)** — Trois actes à chemins reliés, 22 rounds. Le parchemin affiche les liaisons, le trajet doré, les salles accessibles, les votes et les aperçus du Rival. Survol ou appui long pour les gains.
> - **Partie** — Les votes désignent une salle de la colonne suivante. La reprise vérifie chaque liaison de Route, incluse dans la somme de contrôle. L’empreinte du catalogue du Rival change, les anciennes parties à deux portes sont incompatibles. Les élites hors calendrier utilisent le cran et la prime d’audace du Rival. Les combats et récompenses programmés aux rounds 6, 13 et 20 restent communs à tous les chemins.
> - **Vérifications** — Compilation C# hors Unity réussie. 123 cas passés sous .NET avec substituts Unity, dont 10 000 graines, empreintes de référence inchangées, bot solo et duo en désaccord jusqu’au round 22 (graine 1203), reprise en mémoire et quatrième salle. Claude doit lancer EditMode dans Unity et contrôler les captures 13, 22, 22b, 22c, 23 et 29 en 1280×720 et 1920×1080, le défilement et l’appui long.

> **#113 · Domaine Steinhart (vue de dessus) · Codex, relu par Claude · Fait (0.37.0)** — Aurun parcourt les allées entre sept bâtiments. Le portail revient au menu de départ, quatre bâtiments reprennent les panneaux existants et le manoir et la taverne annoncent les fonctions à venir.
> - **Contrôles** — ZQSD, WASD, flèches, stick ou croix. Clic ou toucher pour marcher puis second clic, E, Entrée ou A pour entrer. Tab ou gâchette haute droite pour passer directement au bâtiment suivant.
> - **Vérifications** — Compilation C# de l’interface hors Unity et quatre tests de navigation réussis sous .NET. GUID uniques et diff vérifiés. Claude doit lancer EditMode et contrôler les captures 34a, 34b et 34 en 1280×720 et 1920×1080, puis vérifier les contrôles et les portes dans Unity. Décor unique et sprite retourné pour cette version.

> **#111 · Équilibrage (compétences vides, mana, simulation) · Codex, relu par Claude · Fait (0.36.0)** — Les 7 Défensifs et l’Ultime de Brikk fonctionnent à ★. Halo et combinaisons d’Aurun inchangés, décision réservée à Woody.
> - **Chiffres** — Simple Paul et Canon à éther passent de 120 à 90 mana. Crocs-de-Suie passe de 30 à 34 PV, de 5 à 6 ATQ et de 5 à 10 dégâts au centre (5 aux voisins). Ignaf passe de 90 à 96 PV, de 10 à 11 ATQ et de 6 à 8 dégâts par cible avant (étourdissement maintenu à 20 tics).
> - **Réactions** — Thierry annule le prochain coup, Ignaf gagne 4 armure pendant 40 tics, Haraald provoque 40 tics pour un voisin à mi-vie, Nox annule un coup mortel, Dorchadas bloque une Ultime, Crocs se cache 24 tics et Miguel esquive le premier coup. Coûts inchangés. Les compétences complètes d’Éveil remplacent la base. Brikk frappe immédiatement pour 8 et étourdit 30 tics. Mors de fer ★★★ passe de 12 à 36 dégâts et de 30 à 50 tics pour dépasser la base multipliée (32 et 50).
> - **Autres compétences** — Voile noir vise le plus haut mana. Aube soigne de 12 sans bonus conditionnel de 6. Essence partagée rend 10 PV à Aurun lui-même après ses 14 dégâts. L’Alchimiste ajoute 3 ATQ cumulables au soin de 10. Ysold charme la plus forte attaque pendant 40 tics. Les libellés UI précisent les cibles et le drain complet.
> - **Rapport et documentation** — RunSimulation.BalanceReport [Explicit], 1 000 graines réglables, solo raisonnable contre Rival 1, sortie Builds/balance-report.txt. Plateau final hors banc et invocations, événements Combo et charges alliées consommées. BALANCE.md recense 34 recrues achetables (33 + Seredon), 10 familles, 10 combinaisons, 6 recrues en rotation par coût et 6 offres.
> - **Vérifications** — Compilation C# hors Unity réussie avec avertissements de version .NET réseau. 23 tests ciblés réussis sous .NET avec substituts Unity, dont ThreeStarsAreReachableAtEveryCost. Deux rapports identiques sur 5 graines. Claude doit régénérer les données si nécessaire, lancer EditMode et le rapport complet dans Unity, puis vérifier les issues avant de réviser les empreintes laissées intactes.

> **#110 · Combinaisons et familles visibles · Codex, relu par Claude · Fait (0.35.0)** — Les Ultimes alliées affichent leur nom et, en cas de combinaison, le partenaire, la combinaison et le bonus de +50 %. Le bandeau reste lisible à vitesse ×4 et en mode effets réduits.
> - **Combat et son** — Assistance si au moins un adversaire échappe aux protections. Combo reste accolé à SkillUsed pour le replay. Deux variantes de sons Kenney existants distinguent Assistance et palier de famille.
> - **Préparation** — Les dix familles du générateur ont chacune une icône. Les fiches listent les familles, les paires élémentaires et un partenaire possible, plateau avant banc, deux joueurs inclus.
> - **Vérifications** — Compilation C# hors éditeur et 105 cas de combat et audio réussis sous .NET. Dix PNG distincts sur disque. À vérifier dans Unity : suite EditMode avec chargement des icônes, captures 1280 × 720, vitesse ×4, effets réduits et écoute des sons.

> **#109 · Coop en ligne prête pour le test à deux PC · Codex, relu par Claude · Fait (0.34.0)** — L’hôte et l’invité restent actifs en arrière-plan dès la connexion, attente comprise. À la fermeture, à l’annulation ou en cas d’échec, le jeu restaure la valeur précédente.
> - **Allié absent** — L’hôte enregistre les commandes du siège 1 dans le journal lockstep jusqu’au Prêt. Il traite les Éveils, le butin, les reliques, les pactes, les portes et le plateau vide. Un refus affiche la raison et suspend les essais jusqu’au prochain changement. La reprise en main cesse au retour de l’allié.
> - **Mystères** — Le moteur exige une commande commune du siège 0. En l’absence de l’allié, il vérifie les deux choix ensemble avant envoi, en privilégiant le vote de l’hôte pour les choix communs.
> - **Vérifications** — Gameplay et UI compilés hors éditeur. Six tests EditMode ciblés réussis sous Mono, dont le passage du round 8 au 9. À valider dans Unity et sur deux PC avec Relay, notamment Alt+Tab en salle d’attente, départ pendant un choix et reconnexion avec le même code.

> **#107 · Combinaisons d'Ultimes et Assistance · Codex, relu par Claude · Fait (0.33.0)** — Les 10 paires du [tableau de Woody](docs/design/combos-elementaires.md) sont symétriques. Une seule Assistance par Ultime allié, hors invocations. Priorité à l’autre joueur selon la colonne de départ, puis au premier partenaire local dans l’ordre stable. L’événement Combo accompagne l’annonce de l’Ultime avec nom français flottant et copie du sprite qui bondit puis disparaît.
> - **Calcul** — +50 % après critique et armure, avant bouclier, arrondi inférieur. L’effet offensif vise la première cible adverse non protégée de l’Ultime. Aurore et Éclats utilisent le total des PV retirés par l’Ultime. Éclats frappe le premier voisin orthogonal valide. Corruption divise les soins par deux jusqu’à la fin du combat, sans cumul.
> - **Simplifications** — Brasier et Vapeurs infligent les 3 × 2 dégâts en un coup immédiat de 6 soumis à l’armure. Vapeurs touche aussi les voisins orthogonaux. Racines étourdit 1 tic au lieu de verrouiller la cible. Un Ultime purement allié ne reçoit pas de cible ennemie supplémentaire.
> - **Vérifications** — Compilation C# du gameplay et de l’UI hors éditeur. Sous Mono, 82 tests de combat sans paramètres réussis dont 3 nouveaux, et 20 contrôles temporaires de lecture des 10 paires dans les deux sens réussis. Suite Unity, rendu de l’Assistance et build à vérifier par Claude.

> **#101 · Lot A du roster JDR · Codex puis Claude · Fait (0.25.0)** — Famille **Esprits du manoir** et sa règle **Vexation**, codées par Codex : à deux Esprits différents, le premier tombé revient bouder à 1 PV et à demi-attaque, une fois par camp. Codex a été coupé par sa limite hebdomadaire ; Claude a terminé le lot : textes, sprites temporaires tintés, données régénérées et 3 tests EditMode de Vexation. Recrues : **Invité fantôme** (1 lueur, attire les coups en boudant), **Fée de Warzilate** (2, soigne et revient en luciole), **Elise** (3, Esprit et Gobelin, cocon puis petite araignée à sa mort). Brok, Thierry et Haraald restent inchangés : leurs gestes « drôles » sont reportés après une mesure.
> Les sauvegardes de parties en cours créées avant la 0.25 sont refusées proprement, car la réserve dépend du catalogue. Le test de partie complète prend la première graine gagnante parmi 1 à 10. 391 tests EditMode réussis et 0 échec, 2 PlayMode, 62+62 captures. **Pas encore fait** : les simulations sur 1 000 graines et une capture d'un Esprit qui boude. Elles sont à faire au retour de Codex (19/12) ou par Claude.

> **Roster tournant et sprites · Claude · Fait (0.32.0)** — Choix de Woody : à chaque partie, la boutique tire au plus **6 recrues par coût** (graine de la partie). Diagnostic sur 40 graines : Ignaf ★★★ sur 37/40 à 6 (1/40 sans rotation), et le bot de campagne va jusqu'au round 22. Limite connue : une copie rendue par un fantôme du Rival peut ramener une recrue hors rotation. **Vrais sprites** (Codex puis Antigravity, images générées par IA à déclarer sur Steam) pour les 16 recrues des lots A à D  ; ceux du lot E (Labyrinthe) suivent en 0.32.1. Races affichées en français (« Créature » quand il n'y en a pas). Idée de Woody pour #107 notée dans docs/design/combos-elementaires.md.
>
> **#105 · Lot E du roster (Labyrinthe) · Codex, relu par Claude · Fait (0.32.0)** — 7 recrues : **Porte parlante** (Cristallisation, 2, Atelier), **Tronc vivant** (Nature, 1), **Harpie** (Céleste, 1), **Façonneur ailé** (Céleste, 3, Reflets), **Tavernière** (Flamme, 2, Chope), **Bibliothécaire** (Néant, 3) et **Canon à éther** (Destruction, 3, Atelier). 21 Éveils, répliques, biographies et 7 sprites temporaires recolorés.
> - **Détour** : à 2 identifiants distincts hors invocations, le premier coup mortel par camp laisse un allié hors invocation à 1 PV et le déplace sur la case libre la plus proche. À égalité, priorité au même rang puis à gauche. Plateau plein, il reste en place. Le Silence ne consomme pas Détour.
> - **Adaptations** : la Porte provoque. Le Tronc étourdit l’ennemi de mêlée en face à l’Ultime (20 tics). La Harpie inflige 8 dégâts au premier rang occupé. Le Façonneur étourdit la plus forte attaque (35 tics). La Tavernière soigne le plus blessé (26 PV). Le Bibliothécaire retire 40 mana à l’ennemi qui en a le plus. Le Canon charge 120 mana et inflige 34 dégâts sur une colonne. Gardes devant, cinq autres derrière. Valeurs provisoires.
> - **Vérifications** : échec de génération Unity avant exécution (licence, code 199). 29 assets préparés à partir des modèles du lot D et contrôlés avec le générateur en mémoire. Aucun asset du mode long ciblé ni GUID orphelin. Hors éditeur sous Mono, 6 tests de familles réussis, 8 tests de données et 1 test des Éveils réussis avec API Unity simulées (54 unités, 0 erreur de validation). Le seul passage EditMode a également quitté sur le code 199 avant les tests. Génération et suite EditMode à valider dans Unity avec la licence disponible. L’unique passage EditMode a également quitté sur le code 199 avant les tests. Génération et suite EditMode à valider dans Unity avec la licence disponible.
>
> **#104 · Lot D du roster (Reflets et Ordre) et boutique à 6 offres · Claude · Fait (0.31.0)** — 5 recrues : **L'Idole** (Cristallisation, 3 lueurs, charme l'ennemi le plus fort), **Simple Paul** (Céleste, 3 lueurs, 22 dégâts à tous les ennemis), **Elena** (Terre, 2 lueurs, bouclier de 15 à la ligne avant), **Rayât** (Nature, 1 lueur, vise l'arrière) et **Toltaak** (Dragon · Destruction, 3 lueurs, frappe une colonne). Familles : **Reflets** (Bis : après l'Ultime d'un Reflet, un autre Reflet gagne une demi-jauge, une fois par combat) et **Ordre** (Relève : le premier membre touché donne 10 de bouclier à ses voisins, une fois par combat). Boutique passée à **6 offres** (choix de Woody, pour la variété) ; noms des cartes en police 14 ; Ignaf, Fée et Haraald raccourcis sur les cartes. Vrais sprites (Antigravity, image générée par IA à déclarer sur Steam) : Seredon, l'Invité, la Fée. Les 13 autres recrues de A à D gardent une recoloration en attendant le quota d'Antigravity.
>
> **Familles et Seredon · Claude · Fait (0.29.0 et 0.30.0)** — Demandes de Woody.
> - **0.29.0** : règles Remontage (Atelier, 2 membres : l'allié devant un membre commence avec +25 mana) et Tournée (Chope, 2 membres : au premier coup d'un membre, ses voisins orthogonaux récupèrent 6 PV). Les familles sont définies par identifiants dans `CombatFamilies` ; une unité peut appartenir à plusieurs familles.
> - **0.30.0** : famille **Céleste**, avec l'effet Halo (2 Céleste : 10 de bouclier et 10 mana ; 3 Céleste : 20 et 20), et **Seredon Steinhart**, père d'Aurun (Humain · Céleste, 3 lueurs, avant ; Ultime « Phalange illuminée » : bouclier de 12 à toute l'équipe). Le nom ne figure pas dans les documents de JDR ; le personnage est bâti sur la description de la famille.
> - Reste à faire : la Tournée « dernière recrue achetée » (version complète), l'équilibrage sur 1000 graines, les vrais sprites.
> - Vérifications : 403 EditMode réussis, 0 échec + 2 PlayMode ; 62+62 captures.

> **#103 · Lot C du roster (Atelier de Gromvir et Chope salée) · Claude · Fait (0.28.0)** — 6 nouvelles recrues :
> - **Herdoick** (Nain · Terre, 2 lueurs) : son Ultime donne +25 mana à l'avant allié.
> - **Peikko** (Hobgobelin · Destruction, 2 lueurs) : sa tourelle explose sur la cible et ses voisins.
> - **Ipapip** (Gnome · Cristallisation, 3 lueurs) : son Ultime étourdit tous les ennemis pendant 20 tics.
> - **Le Nalthevos** (objet animé · Gravité, 3 lueurs) : ses dégâts touchent l'avant ennemi, puis il échange les rangs.
> - **Tavernier** (Humain · Flamme, 1 lueur) : sa soupe soigne ses voisins et lui-même.
> - **Ricksack** (Humain · Céleste, 2 lueurs) : son Ultime donne +3 attaque à l'avant allié pour le combat.
>
> « Invité fantôme » devient **« L'Invité »**, car son nom débordait de sa carte. La vérification du débordement nomme désormais le texte fautif.
> **Reste à faire** : les règles de famille Remontage (Atelier) et Tournée (Chope), qui demandent du code moteur ; les simulations sur 1000 graines ; les vrais sprites (Peikko a déjà son pixel art, les autres sont des recolorations).
> Vérifications : 399 EditMode réussis, 0 échec + 2 PlayMode ; 62+62 captures.

> **#102 · Lot B du roster (Néant et Gobelins) · Claude · Fait (0.27.0)** — 2 nouvelles recrues : le **Kobold mineur** (Gobelin · Terre, 1 lueur ; en tombant, il étourdit l'ennemi d'en face pendant 25 tics) et le **Frère repenti** (Gobelin · Abyssal, 2 lueurs ; ancien cultiste de Gabou, renommé à la demande de Woody ; en tombant, il donne +15 mana à toute l'équipe). Nox, Dorchadas, Crocs, Brikk et Elise existaient déjà. Les sprites sont des recolorations temporaires.
> **Fiche de recrue** : une ligne décrit l'Ultime, chiffres compris (dégâts calculés sur l'Attaque, cible, effets) et ajoute la note de la donnée. Demande de Woody.
> Vérifications : 399 EditMode réussis, 0 échec + 2 PlayMode ; 62+62 captures.

> **#106 · Coop en ligne, première tranche · Claude · Fait (0.26.0), à tester en vrai** — Écrit par Claude, car Codex est bloqué jusqu'au 19/12.
> - `Scripts/Network/LockstepPeer.cs` : l'hôte numérote toutes les commandes ; poignée de main (version et catalogue) ; graine et journal ; somme de contrôle après chaque commande ; reconnexion par rejeu ; doublons et désordre gérés.
> - `RelayLink.cs` : Unity Relay et Transport, code à 6 caractères, authentification anonyme.
> - `UI/PrototypeOnline.cs` : menu « À deux · en ligne » (Créer ou Rejoindre), salle d'attente, et Prêt passé automatiquement pour un allié parti.
> - `SoloRun.Seat` : l'interface joue le siège local. **Cela corrige aussi le duo même écran**, qui ne permettait pas au joueur 2 de jouer depuis la 0.24.1 : l'écran passe désormais au joueur 2 après « Prêt ».
> - 6 tests LockstepPeer (8 cas) ; 399 EditMode réussis, 0 échec, 2 PlayMode ; 62+62 captures.
>
> **Connexion Relay réelle vérifiée le 14/12** (0.26.1), avec deux instances sur le même PC et les options `-netHost -netCodeFile <fichier>` et `-netJoin <code>`. Résultats : code à 6 caractères obtenu, allié accepté, graine reçue, même somme de contrôle des deux côtés. L'achat automatique `-netPlay` ne prouve pas l'échange de commandes, car la boutique est vide avant le premier choix de la partie : l'échange est couvert par les tests en mémoire. **À faire ensuite** : les 10 parties de validation entre deux PC avec Woody. Limites connues : pas de Campement en ligne ; l'invité ne peut pas continuer si l'hôte part ; pas de sauvegarde locale en ligne.
>
> **Sprites** : la route Gemini est configurée (clé dans l'environnement utilisateur), mais le projet est en offre gratuite (quota d'images à 0). Woody doit activer la facturation. Le script `gen_lotA.py` est dans le scratchpad ; le dossier `.forge/invite/master-run1` est un essai raté.
> **Gemini CLI** : Woody l'installe avec `npm i -g @google/gemini-cli` et se connecte avec Google (abonnement Pro).

> **#101 · Codex · En cours** — Terre et Esprits, générateur, gameplay, UI, tests et mesures.

> **#102 à #105 · Roster JDR, lots A à E · Codex · À faire** — A Terre et Esprits du manoir ; B Néant et Gobelins (culte de Gabou) ; C Atelier de Gromvir et Chope salée ; D Reflets et Ordre du Dernier Rempart ; E Gardiens du Labyrinthe. Pour chaque lot : tests, 1 000 graines, sprite fixe.

> **#098 · Codex · Fait (conception relue par Claude)** — [Roster élargi](docs/design/roster-elargi.md). 26 recrues, 8 familles et 4 lots jouables proposés. Documentation seule, simulations à venir.

> **#096 · Codex · Fait (analyse relue par Claude)** — [État du jeu 0.23](docs/QA/etat-du-jeu-0.23.md). Audit documentaire et visuel 720p, dix priorités et cinq arbitrages. Aucun nouveau playtest.

> **#090 · Codex · Fait (0.23.0, relu et livré par Claude)** — Cour commune, Atelier, Tente, Chapelle et Feu. Profil local `Manor.Camp` v2, migration v1, reçus par partie et préparation figée à la reprise. Défaite R9 payée une fois (8 Archives), victoire R22 (20). Une branche à deux talents, trois objets et deux variantes sous 3 points fixes. Pactes et réputation inchangés.
>
> Bot adaptatif #093 avec Pactes et PNJ #094, graines 1201–2200 par préparation, 24 000 runs. Profil vide 62,1 %, minimum 57,6 % (encensoir), maximum 65,0 % (garde), soit +2,9 points. Rejouer via `RunSimulation.CampPowerCeiling` (explicite). À valider par Woody après équilibrage : l’objet coûte 1 lueur au lieu de 2 (encensoir seul à 53,6 % avec 2), garde 22 PV / 3 Atq. Lien d’essence remplace les 14 dégâts d’Essence partagée uniquement avec un talent ou une variante. Un profil local, pas de synchronisation duo.
>
> 306 tests hors Unity réussis et compilation C# de l’UI. HUD contrôlé statiquement en 720p, 1080p et mobile. Autoshots `34-campement` et `06-fin` à produire et inspecter dans Unity. Sans commit ni .meta.

> **#094 · Codex · Fait (0.22.0, relu et livré par Claude)** — 4 PNJ, 8 scènes, réputation, observation et sauvegarde v11. Voir [règles](docs/design/evenements.md) et [mesures](docs/BALANCE.md). 303 tests hors Unity réussis. Vérification statique des trois formats. Rendu des autoshots 32-pnj et 33-secret à contrôler dans Unity.

> **#093 · Codex · Fait (0.21.0, relu et livré par Claude)** — [Réglage](docs/BALANCE.md), 1 000 graines par configuration. Référence 60,2 %, traits seuls 55,2 % / 64,7 %, avec Pactes 48,4 % figé / 60,9 % adaptatif (+12,5 pts contre +1,1). Figé à −11,8 pts. Diversité 112,83 contre 97,74 (+15,4 %, cible +20 %). Deux paires atténuées, Rival sous 40 %. Deux séries identiques, 298 tests hors Unity réussis.

> **#092 · Codex · Fait (0.21.0, relu et livré par Claude)** — [Mesures](docs/BALANCE.md) sur 1 000 graines par profil. Référence 60,2 % chacun, traits seuls 55,2 % figé / 57,3 % adaptatif, avec six Pactes 48,4 % / 49,5 %. Diversité adaptative 93,41 contre 97,74. Objectifs manqués. 295 tests hors Unity réussis. Autoshots 30-pactes, 31a-frise-contres et 31-contres à contrôler dans Unity. Sur la branche fournie codex/091-contres-pactes, sans commit ni .meta. Données C# intégrées, six autres Pactes et tables ScriptableObject hors de ce minimum jouable.

> **#091 · Contres et Pactes · Codex · Fait (0.21.0)** — [Proposition](docs/design/contres-pactes.md) sur codex/091-contres-pactes. 12 traits, 12 pactes, 3 paliers hauts. Woody, valider le vote commun à R8. Équilibrage à simuler après implémentation.

> **Idée de Woody (14/12) : PNJ et issues cachées — fait en #094 (0.22.0).**

﻿> **#087 · Carte parchemin · Codex · À relire** — codex/087-carte-parchemin. PrototypeMap, Prototype.uss, PrototypeShots et 11 PNG dans Art/UI/Resources/Manor. Aurun suit la porte gagnante en 0,40 s puis marque une pause de 0,16 s. Mobile avec icônes de 56 × 44 et nom dans le détail. Roslyn OK hors Unity (2 avertissements existants de PrototypeSoundBank). Unity non lancé sur consigne. Laisser Unity générer les .meta puis contrôler 22-carte, 22b-deplacement et 23-veto en 720p, 1080p et mobile.

> **#086 · Réglage manoir · Codex · À relire** — codex/086-reglage. [Mesures](docs/BALANCE.md), graines 1 201–2 200. Solo 72,9 → 60,6 %, duo libre 75,8 → 58,2 %, sans relais 56,5 → 45,0 %, coordonné 98,9 → 75,3 %. Écart 2,4 points. Simulate, ValidateDuo et ValidateManor au vert hors Unity. Rival +2 par moitié, entretien duo de 5 par trois étoiles déployée, plancher 4. Woody / UI, valider et afficher cet entretien. Empreinte Rival modifiée.

> **#084 · Validation duo · Codex · À relire** — codex/084-validation. [Rapport et grille QA](docs/QA/manoir-duo-084.md). Graines 1 201–2 200, solo 72,9 %, duo libre 75,8 % (+2,9 points), sans relais 56,5 %, achats coordonnés avec relais 98,9 %. 2 250 dons et 2 103 vetos en duo libre. Hors Unity, 288 réussites et 3 échecs de seuil (Simulate, ValidateDuo, ValidateManor). Extension en attente, cible 50–60 % dépassée et 0/5 binômes observés. Woody / QA, recueillir les cinq séances sans consigne et vérifier le seuil de 4/5.

> **#083 · Événements et carte #082 · Codex · À relire** — `codex/083-evenements`. 24 fiches + 3 duo, avant revenu. Partie d’échecs jouée sur la graine 19, double suite Bertrande et Pinchon puis urne sur la graine 55. Clé, Livre et urne testés avec reprise et rejet du second envoi. Don de 5 lueurs, variations nettes de −2 et +7 avant revenu, +5 chacun si don mutuel. Urne à −3 Voile une seule fois après accord, ou 1 Revenant contre 1 relique. Choix locaux successifs réunis en une commande, aucune dépense personnelle imposée. Le bot de simulation choisit Partir. Sauvegarde v9, anciennes cartes Rival v5–8 refusées, migrations sans Rival conservées.
>
> Roslyn OK (2 avertissements existants de PrototypeSoundBank). 285 tests hors Unity réussis dont 11 nouveaux, JSON simulé, simulations longues exclues. 200 graines duo, 1 200 salles identiques après reprise, 58 paris communs. 10 000 cartes de Crypte à double suite avec services et porte sûre. Vérification complémentaire hors dépôt sur 100 graines alternant solo et duo, vente préalable simulée, 3 447 résolutions acceptées sur les 27 fiches, refus sans mutation. Votes reformulés et jauge d’Intérêt 0–5 avec causes. Dimensions calculées hors Unity, contrôle des libellés de carte avec Pixelify Sans. Rencontre de 860×580 en 720p, 1290×870 en 1080p, 614×338 sur 640×360 et 749×338 sur 780×360 avec défilement. Autoshots 24–29 ajoutés, rendu et captures à valider dans Unity. Menu solo inchangé. Aucun .meta créé sur consigne.

> **#082 · Votes, portes et Intérêt · Codex · À relire** — codex/082-votes. 4 configurations × 16 graines = 64 désaccords avec reprise, accord gratuit, seul le veto gagnant est dépensé, renouvellement par acte. Audace sur la porte basse de la première paire sans mystère de chaque acte, +1 cran et +2 lueurs par joueur en victoire en plus du butin normal, aucun des deux au cran Duc. Intérêt commun 0–5, hausse limitée à 1 par round, −1 en défaite, +2 % par niveau sur le budget libre avec plafond Duc en actes I–II, observation aux seuils 3 et 5. Malus prêt à brancher avec les événements. Sauvegarde v8, Rival v5–7 refusé. Roslyn OK, 274 tests hors Unity réussis dont 7 nouveaux, JSON simulé, simulations longues exclues. 7 contrôles HUD OK. Carte duo locale estimée à 1200×580 en 720p, 1800×870 en 1080p et 614×338 sur 640×360 mobile (cases de 68×46 au minimum). Rendu et autoshot 23-veto à valider dans Unity. Menu solo inchangé.

> **#085 · Gels autoshot · Codex · À relire** — Branche fournie codex/082-votes. Player.log du 13 décembre, 02b2 à 22 h 46 min 39 UTC, reprise 59 s plus tard avec expiration du délai puis PNG enregistré. La préparation précède les modales duo et carte. Perte de focus plausible (runInBackground désactivé), aucune boucle démontrée. Arrière-plan activé avant la scène uniquement avec -autoshot et dossier, captures toujours différées. Gel.log indique focus, arrière-plan et premier élément dépassant trois passes de taille dans OnSizeChanged par trame. Roslyn avec assertions et 7 contrôles HUD OK. Unity non lancé. À vérifier en 720p et 1080p en retirant le focus dès le démarrage puis à 17-menu et 02b2, comparer avec les lancements au premier plan.

> **#081 · Carte et billet · Codex · À relire** — Branche codex/080-relais-carte. ManorMap réutilisé, 10 000 graines valides, 22 rounds, 12 bifurcations. Billet copiable et vérifié au redémarrage, départ UTC par mode avec kit fixe. Sauvegarde v7 du chemin et des commandes, anciennes parties Rival v5/v6 refusées, migrations sans Rival conservées. Reprise identique sur 6 cas duo. Repos +2 plafonné à 30, relance si plein ou combat de bifurcation, trésor commun, marchand facultatif à 2 avant intérêt (écart mesuré de 3 à 10 lueurs). Malle pleine sans livraison ni débit. Mystère sans fiche = relance en attendant les événements. Vote existant conservé. 267 tests hors Unity réussis dont 8 nouveaux, JSON simulé, simulations longues exclues. Roslyn OK, 7 contrôles HUD réussis. Carte calculée à 1200×580 en 720p, 1800×870 en 1080p et 614×338 en 640×360. Autoshot 22-carte et rendu à valider dans Unity. Menu solo, duo local comme #080.

> **#080 · Relais de banc et lisibilité #079 · Codex · À relire** — `codex/080-relais-carte` · Duo local, demande de copie et 1 proposition gratuite par joueur et préparation, consommée même si refusée. Sur 6 places occupées, échec sans mutation ou fusion de 3 copies en une 2★ avec 5 places occupées après réception. Sauvegarde v6, migration v5 et chemins antérieurs conservés. 253 tests passés hors Unity, 0 échec, dont 4 nouveaux cas de relais, simulations longues exclues. Compilation Roslyn OK. Aperçus en phrases, sans défilement jusqu’à 4 entrées. 7 configurations HUD contrôlées hors Unity, relais estimé à 660×280 en 720p, 990×420 en 1080p et 580×252 à l’échelle mobile 640×360. Autoshots 20-relais et 21-offre-relais ajoutés, 18–19 renforcés. Rendu et captures à valider dans Unity. Accès duo par scénario local comme #079, menu solo et réseau inchangés.

> **#079 · Synergies et portée centrale · Codex · À relire** — Rail partagé et aperçu avant vente ou déplacement, sur copie du plateau, du stock et des revenants. Terre 4 → 2 (18 → 8 de bouclier au premier rang), 4 → 4 avec doublon. Jonction 4/5 dans les deux sens, soin adjacent de Dagslys +10 distinct du soin conditionnel. 248 tests passés hors Unity dont 5 nouveaux, simulations longues exclues. Compilation Roslyn OK. Modale estimée à 540×486 en 720p, 810×729 en 1080p et 580×316 en 640×360. Autoshots 18-jonction et 19-vente-duo avec contrôles à exécuter dans Unity. Le menu reste solo, scénario duo local par autoshots, diffusion réseau hors périmètre. Sauvegarde inchangée.

> **#078 · Difficulté duo · Codex · À relire** — codex/078-manoir-duo · R22 duo, 14 escortes dont une Ysold, Silence 420, limite 680. Sur 200 graines, duo 15,5 → 48,0 %, solo stable à 58,5 %. Sur 1 000 autres, duo 16,6 → 48,8 %, solo stable à 57,8 %. Diagnostic A–D dans docs/BALANCE.md. Bot coordonné à surveiller (95 %). 245 tests passés hors Unity.

> **#077 · Menu ≡ en partie · Codex (ui-developer) · À relire** — `codex/077-menu` · Modale, Échap, pause, options, copie de graine et confirmations. Sauvegarde solo locale au retour titre et à la sortie PC, reprise au même événement de combat. Deux cas EditMode et autoshot `17-menu.png` à mi-combat avec contrôles de disposition. Compilation Roslyn UI et tests de présentation OK, dimensions vérifiées par calcul en 720p, 1080p et mobile. Unity non lancé sur consigne de Woody, tests et captures à exécuter à l’intégration.

> **Retours de Woody (13/12, soir)**
> 1. Le menu ≡ des options n'a ni bouton « Retour au menu principal » ni bouton « Reprendre la partie ». À ajouter, avec une confirmation pour quitter.
> 2. Les noms des personnages ne tiennent pas dans leur cadre : corrigé en #074, à vérifier aussi dans la frise, les fiches et les portes.
> 3. **Le Campement (hub hors des parties)** : faire progresser le héros principal entre les runs (talents, équipement de départ, variantes). À concevoir avec le Domaine (pistes-fun.md idée 4).
> 4. **La carte et les événements sont générés de façon procédurale** (graine) : chaque partie est différente.
> 5. **Le duo** : définir l'identité de la coop, en s'inspirant de Slay the Spire 2 (coop) et de For the King (carte partagée, tours, choix communs).

> **À faire après la refonte (#071 à #073)** : renommer le héros « Auron Steinhart » en **« Aurun Steinhart »** (choix de Woody, le 13/12 : éviter le nom de FFX). Seul le nom affiché change (UiText, données, docs/GDD.md) ; l'identifiant interne `auron` et les fichiers de sprites restent tels quels.

> **Note de reprise (2026-12-13, 03 h 40)**
> - **Dernière version livrée : 0.9.1**, fusionnée dans main. Elle contient la scène peinte du salon, les personnages vivants, le kit bois et or, les équipements, la frise prévisionnelle et la vue de côté.
> - **En cours** : l'art-director produit les scènes bibliothèque et crypte (`docs/sources/art/scene-bibliotheque/` et `scene-crypte/`, section « Variantes » de `docs/briefs/art/scene-plateau.md`).
> - **Suite** : faire intégrer par Codex le changement de décor selon l'étape du run (même géométrie que le salon, `positions.json`), puis build, captures et livraison.
> - **Ouvert** : le gel en mode autoshot (1 lancement sur 8) ; voir `docs/QA/gel-intermittent.md` et `Gel.log`.

# TASKS.md — Tableau des tâches partagé (Claude + Codex)

- [À relire] #075 — Codex ui-developer — ManorDigits, génération, intégration UI et test PlayMode. Générateur Node sans dépendance dans docs/sources/art. FontAsset dynamique créé au premier chargement par UiFontBuilder, puis réimport USS. Roslyn, CheckHud et couverture des 24 noms OK. Vérifier dans Unity le rendu et le journal PlayMode après import, inclure les .meta générés.

- [À relire] #074 — Codex ui-developer — Rubans, typographie globale, test PlayMode, nom affiché dans les données, générateur et documentation.
  - Aurun Steinhart (id auron inchangé). Rubans avec retrait de 14 px et ellipse à droite. Chiffres LegacyRuntime prioritaires, lettres Pixelify. Roslyn et CheckHud OK, métriques des trois noms vérifiées en 720p et 1080p. CS0618 sur le mode statique qui limite la police aux dix chiffres. Vérifier le rendu et exécuter le test PlayMode dans Unity lors de l’intégration. Aucune note de renommage trouvée en tête.

- [À relire] #073 — Codex ui-developer — T3 sur `codex/071-refonte-ui`. Combat avec plaque d’acteur, frise, journal ouvrable limité au tour en cours, vitesses et Passer. Profil mobile ×2, achat en deux appuis, appui long, tiroir Rival défilant avec portes et Revenant. PrototypeBoard décale les cases et les effets ensemble en pixels entiers. Prêt mesure 84 unités sous 676 de largeur sûre, 116 au-delà.
  - Compilation isolée de Scripts et 23 cas NUnit de présentation et fusion réussis. `Tests/CheckHud.ps1` valide les rectangles théoriques sur 7 configurations PC/mobile en 720p et 1080p, dont 2340 et 2400 avec marges. Chevauchement Équipe / dernière case corrigé en 16:9 mobile.
  - Autoshots adaptés, dont 04-journal et contrôles des cibles. Ajouter `-mobileHud` à `-autoshot <dossier>` pour forcer le profil tactile sur PC. Unity non lancé sur consigne. Restent à valider en jeu les captures, les textes et le tactile (glisser, appui long, équipement, fenêtres défilantes). Aucun commit ni .meta.

- [À relire] #072 — Codex ui-developer — T2 préparation PC sur `codex/071-refonte-ui`. Plaque de round, frise, ressources, menu (graine et confirmation, options, journal), rail, réserve, étal, vente par glisser, équipe et Prêt. Le tiroir Rival réunit les annonces, le Revenant et les deux portes. La bulle d’équipement suit la hauteur du porteur sur le bord droit pour dégager les cases.
  - Compilation isolée et 23 cas NUnit hors Unity réussis (présentation et textes de fusion). `Tests/CheckHud.ps1` OK, couverture théorique PC de 29,14 % avec 7 pastilles, tiroir fermé. Six formats/profils vérifiés pour la zone sûre, le plateau et les fiches. Le profil de jeu mobile ×2 et le combat restent en T3.
  - Autoshots adaptés (menu, vente, tiroirs 11 à 14, contrôles de débordement). Unity non lancé sur consigne, aucun .meta créé. À vérifier en jeu en 720p et 1080p, notamment le cadrage des portraits, les textes, les interactions et les tests EditMode nécessitant Unity.

- [À relire] #071 — Codex ui-developer — T1 fondations UI sur `codex/071-refonte-ui`. Variables et tailles USS, profils PC/mobile, zone sûre, BoardSafeRect, composants, chiffres SDF dynamiques. Scène additive en mode Play via `Rogue Like Game/UI/Essai/PC` ou `Mobile`. Cliquer sur la pastille pour la fiche et sur Rival pour les deux portes et le Revenant (données d’essai). Prêt ferme l’essai.
  - Compilation isolée C# et `Tests/CheckHud.ps1` OK (tailles USS, géométrie plateau et fiches, 6 formats/profils). Unity non lancé sur consigne. Revoir visuellement les chiffres 2/5/8 et les libellés agrandis de Prototype.uss (frise, boutique, duo, portes). Autoshots existants conservés, dont 13 et 14. Aucun .meta créé.
  - T2 raccordera les commandes du Rival et les données du Revenant à la nouvelle présentation. T3 raccordera la caméra et le profil mobile. Les pictos du lot 2 restent à intégrer.

- [À relire] #070 — Codex technical-artist — animations Aurun, lecteur dans Scripts/UI et autoshots 15–16 sur codex/070-anim-auron.
  - Cinq planches et manifeste vérifiés. Compilation C# hors Unity réussie. Replay simulé (graine 17) avec attaque et ultime d’Aurun. Autoshots 15-auron-attaque.png et 16-auron-ultime.png à générer en intégration, vérifier les pieds et le fondu. Unity non lancé, aucun .meta créé.

- [À relire] #069 — Les Revenants — Codex — gameplay, UI, autoshot et tests sur `codex/068-portes`.
  - Première vente éligible pour N+2 hors boss, N+1 étant déjà annoncé. Copies réservées jusqu'au résultat. Même revenant dans les deux portes, payé sur le revenu du Rival, sans objets. Retour unique au vendeur en cas de victoire, perte si banc plein.
  - Compilation Gameplay/Data/UI hors Unity, 247 tests réussis (JsonUtility simulé). Solo Rusé, graines 1–200, raisonnable 117/200 et idiot 0/200. Les bots ne vendent pas. Tests ciblés sur vente, budget, sauvegarde, retour, banc plein et don.
  - Scénario autoshot 14-revenant.png vérifié hors Unity (Thierry au R3 et en aperçu R4). Capture et rendu à vérifier en intégration.

- [À relire] #068 — Deux portes du Rival — Codex — `codex/068-portes`.
  - Deux plans pour N+1, flux indépendant /alt, vote avant Prêt (0 par défaut, joueur 0 prioritaire), armée et stock retenus au changement de round. Un seul passage vers R6/7/13/14/20/22. Les victoires à deux portes rapportent 1 ou 2 lueurs à la place du butin variable. Les cumuler donnait 76 % de victoires. Nouvelle empreinte du catalogue Rival, anciennes sauvegardes Rival incompatibles.
  - Hors Unity, compilation séparée Gameplay/Data/UI, 243 tests réussis (JsonUtility simulé). Sur les graines 1–200 à Rusé, raisonnable 117/200 solo (58,5 %) et 31/200 duo (15,5 %), idiot 0/200 dans les deux modes. Ratio de force faible/forte en solo 96,44 % en moyenne, 82,69 % au minimum, calculé sur PV avec armure et attaque × vitesse. Au moins 95 % des paires à 90 % ou plus.
  - Plaques, textes UiText et autoshot 13-portes.png avec contrôle de disposition. Estimation statique en 1280×720 et 1920×1080 (88 et 132 px utiles par plaque). Rendu et capture à vérifier en intégration, Unity non lancé sur consigne.

- [En cours] #066 — Rival R3, interface, textes, autoshots, tests et docs/design/rival.md — Codex — `codex/064-rival`.

- [À relire] #065 — Simulation et calibrage du Rival (R2), Gameplay, fabrique PrototypeManor, tests et docs/design/rival.md, docs/BALANCE.md — Codex — `codex/064-rival`.
  - Duels Rusé à budget égal sur 2 400 combats par mode, solo 79,19 %, duo 76,77 %. Sur 200 graines, raisonnable solo 78 / 65,5 / 55 % (Naïf / Rusé / Maître), idiot 0 % dans les deux modes. Règle 14 de #064 résolue (+17,01 points). Voir « Réglages appliqués ».
  - Duo raisonnable 16,5 %, dont 146 éliminations aux boss écrits R14 et R22. Budget conservé à 100 % par côté. R3 peut passer le paramètre facultatif rival à PrototypeManor.CreateEngine.
  - Roslyn C# 9 hors Unity, Gameplay séparé, 238 cas Gameplay et Data réussis, simulations explicites incluses. Catalogue généré en mémoire et System.Text.Json en remplacement des API Unity.

- [À relire] #064 — Moteur du Rival (R1), Gameplay et tests de règles — Codex — `codex/064-rival`.
  - Sur 22 rounds, passer `rival: new RivalSettings(lookup)` au constructeur de `RunEngine`. Rusé par défaut, budget duo 100 % par côté. Combat et frise utilisent les équipes figées. Boss, plan court, absence de Rival et migration v4 conservent les vagues écrites. Pour R3, utiliser `EnemiesOf(state, lookup)` en repli et `state.Rival.Teams[0]` pour l’annonce si actif.
  - Choix R1 : prix de vente réel (minimum 1), IF cible estimé sur la palette moyenne, progression des fusions évaluée par type à l’achat, place réservée pour éviter un banc bloqué aux élites. Les rounds écrits conservent la capacité du round précédent.
  - Roslyn C# 9, Gameplay et tests séparés, hors Unity. 163 cas réussis et 1 échec explicite. Empreintes des sept combats vérifiées contre la révision v4 recompilée. Environ 2 ms pour 22 rounds sur catalogue synthétique. JSON substitué par System.Text.Json, tests dépendant des assets Unity non exécutés.
  - R2 : règle 14 sur 200 graines, part de Fous parmi les unités alignées hors chef aux rounds 8–13 de 12,13 % à 20,30 % (+8,17 points, seuil +15 non atteint). Aucun effet à Naïf. Test explicite `ScoutingMovesPurchases` conservé avec le seuil demandé. Vérifier aussi la progression tardive sur le vrai catalogue.

- [À relire] #063 — Animation procédurale des ultimes et autoshots — Codex — `codex/062-ui-ult`. Compilation Roslyn de l’UI et `git diff --check` réussis. À vérifier dans Unity : 04e (concentration), 04b (frappe), 04d (zone) et poses des soutiens selon la silhouette.
- [À relire] #062 — Débordements UI et inventaire dans `docs/QA/ui-debordements.md` — Codex — `codex/062-ui-ult`. Contrôles statiques effectués, rendu à vérifier dans Unity.

- [À relire] #061 — Art des cinq ennemis du run long — Codex — `codex/061-art-ennemis`.
  - Sprites propres au Grimoire, au Veilleur, à Orélie et aux deux formes d’Orsolf. Portraits et test EditMode sur les identifiants réels. Autoshot 09 au round 22 et 10 au round 14.
  - Copies vérifiées par SHA-256 et règle d’import contrôlée dans le code. À l’intégration Unity, générer les .meta, lancer le test et vérifier les captures.

- [À relire] #060 — Run long — Codex — `codex/060-run-long` — Gameplay, Data, Editor, UI, tests et docs/design/run-long.md.
  - Préparation : progression uniquement à droite, aide contextuelle conservée sur la frise. Capacité vérifiée dans le code (rang + 1, hors héros).
  - 22 rounds, 3 actes, haltes, Orsolf en deux phases, nouvelles tentatives, rang 6, migration v3 → v4. Plan à 7 rounds conservé par défaut. La scène complète en mémoire une ancienne base jusqu’à régénération par PrototypeGenerator.
  - Vérifications hors Unity : compilation séparée des assemblies, 270 cas réussis (substituts pour ScriptableObject, JsonUtility et base en mémoire), dont les 9 tests du §6, les anciennes empreintes et ThreeStarsAreReachableAtEveryCost.
  - RunSimulation, 200 graines par bot : raisonnable 135 victoires, paresseux 0, idiot 0. Réglages et rapport dans docs/design/run-long.md. À surveiller en playtest : acte 1 facile, paresseux sous la cible indicative, combats longs, durée réelle visée de 40 minutes.
  - Intégration Claude Code : générer les .meta des nouveaux scripts. Vérifier rendu, audio, haltes et durée de l’autoshot (< 100 s) dans Unity. La capture de fin force le round 22 avec 1 de Voile.
  - Art à produire : icônes Plume et Linceul.

- [À relire] #059 — Décors par étape — Codex — `codex/059-variantes` — Art/Decor/Manoir, Scripts/UI, UI et Tests/EditMode.
  - Salon 1–7, bibliothèque 8–14, crypte 15–22. Fondu et plaque désactivés en effets réduits. Le prototype reste limité au round 7. Autoshot force les rounds 8 et 15 pour 07-bibliotheque.png et 08-crypte.png.
  - Hors Unity, compilation UI réussie, 8 cas NUnit exécutés directement et 49 PNG vérifiés par SHA-256. Import .meta, rendu, transition et captures à vérifier dans Unity.

- [À relire] #058 — Gel intermittent — Codex — `codex/058-gel` — Scripts/UI et docs/QA/gel-intermittent.md.
  - Deux abonnements géométriques et 14 tâches planifiées audités. Seuil de 0,5 px physique, garde de trois passes, surveillance tous modes dès BeforeSceneLoad, autoshot au dixième Update. Cause intermittente à confirmer sur Windows.
  - Roslyn avec assertions OK (deux CS0649 connus). Version initiale uniquement — test isolé du chien de garde OK à 5, 10 et 15 s. Unity non lancé.

- [À relire] #057 — Salon peint — Codex (UI et art technique) — `codex/057-scene-salon` — Art/Decor/Manoir/Salon, Scripts/UI et UI/Prototype.uss.
  - Suite 090 — 3/3 démarrages 1080p confirmés par Woody. Anti-boucle conservé. Sprites ×2/×3, CaseFeet commun à la préparation et au combat, assertions de ciblage et pieds au repos. Roslyn UNITY_ASSERTIONS OK (2 CS0649 existants), 20/20 cases conformes à positions.json aux deux tailles. Rendu combat à confirmer sous Unity, pas attendu EF0–EF2 de 120 px entre rangées en 1080p.
  - Gel au démarrage 1080p — suppression du double découpage plein écran, ajustement hors planificateur UI sur changement écran/zone sûre, trois passes maximum par ajustement et par trame. Roslyn avec assertions OK. Marges de page calculées en pixels (x, y) à 720p (12, 8), 900p (172, 98), 1080p (18, 12), 1440p (24, 16). Cause non confirmée, refaire les quatre démarrages 1080p et les captures.
  - Suite 090 — Cadre fixe sans défilement global, étal dans les 704 px, runes centrées et sprites solo réduits pour limiter le recouvrement. Roslyn avec UNITY_ASSERTIONS OK (mêmes avertissements), 20 coordonnées vérifiées aux deux résolutions. À vérifier sous Unity en préparation et combat avec assertions actives (pieds hors mouvements volontaires) et nouvelles captures.
  - 24 PNG sous Salon/Resources/Manor/Salon. Parallaxe au pointeur, runes, premier plan traversable et ambiance désactivée en effets réduits. Coordonnées solo reprises de positions.json, duo en zigzag de pas 34 px avec décalage J2 de 17 px.
  - Roslyn hors Unity réussi (deux CS0649 existants dans PrototypeSoundBank). Empreintes des PNG, 20 positions solo et 40 positions duo vérifiées en 720p et 1080p. Halos et faisceaux en transparence UI Toolkit, sans matériau additif.
  - Unity non lancé, aucun .meta généré. À contrôler à l’import avec -autoshot aux deux résolutions puis en jeu pour les dépôts, pastilles, frise, ruées, projectiles et effets réduits.

- [À relire] #056 — Vie des personnages — Codex (UI et art technique) — `codex/056-vie-persos` — `Assets/_Project/Scripts/UI/Prototype*.cs`
  - Tick commun des portraits, respiration aux pieds et balancement par InstanceId (position pour la vague, identifiant de combat sans porteur). Flottement Aurun, spectres et objet animé. Survol, dépôt et secousse du portrait de vente en fin de délai.
  - Anticipation, recul, flash d’une trame avec limite existante de fréquence, poussière, ultime et pause de 50 ms à ×1 sur critique ou premier impact d’ultime. Vitesses et effets réduits pris en compte. Aucun changement Gameplay.
  - Roslyn .NET 10 hors Unity réussi (deux CS0649 existants dans PrototypeSoundBank), git diff --check propre. Unity non lancé. Comparer les captures `02h-frise-prevue` et `02l-idle` à 550 ms d’écart, vérifier netteté, vente, ×1/×2/×4, effets réduits et GC Alloc au Profiler.

- [À relire] #055 — Kit bois prune et or, lots 1 et 2 — Codex — `codex/055-kit-ui`
  - `docs/sources/art/kit-ui/build_assets.py` (Python + Pillow, option `--preview fichier.png`) produit 18 PNG dans `Assets/_Project/Art/UI/Kit/`. Intégration dans `Prototype.uss` et `Scripts/UI/Prototype*.cs` (cadres, arche, boutons, raretés, parchemin, jauges de la fiche et de l’acteur). Plateau inchangé.
  - Tranches adaptées aux boutons de 28 px et cartes de 92 px. En duo, cadre fin et marge horizontale de 8 px pour les trois cases de front. Contrôle ×4, alpha, tranches, régénération identique, références USS et calculs de dimensions en 720p/1080p réussis. Compilation Roslyn hors Unity réussie (deux CS0649 existants dans PrototypeSoundBank).
  - Unity non lancé, aucun .meta créé. À valider après import avec `-autoshot` (26 vues par résolution, références 081), notamment les offres avec fusion et bonus, le banc en duo, les titres et les jauges. Vérifier les états au clavier et à la souris.

- [À relire] #054 — Plateau en vue de côté — Codex (UI et art technique) — `codex/054-plateau-cote`
  - Géométrie commune à la préparation et au combat, zigzag duo, sprites du plateau ×2/×3 en solo et ×1/×2 en duo (720p/1080p), pieds centrés et barres plafonnées sous la frise (à confirmer en jeu après 081). Les PNG facultatifs vont dans `Art/Decor/Manoir/cote/Resources/Manor/cote/` (fond-salon-cote, plateau-cote-estrade et plateau-cote-estrade-duo).
  - Retour captures 081 (52 images) — pieds et socles centrés, glissement et effets alignés, cartes de combat à 44, marges Banc/Malle. Roslyn UI hors Unity réussi (deux avertissements CS0649 existants dans PrototypeSoundBank). Calcul sur 120 positions (20 solo et 40 duo par résolution), bordures 0/2/3 et marges transparentes 0 à 32. À vérifier dans Unity en 720p et 1080p : frise et première rangée, gestes, équipements, ruées, cut-in et série complète `-autoshot`. Le prototype démarre toujours en solo.

- [À relire] #053 — Équipements phase 1, UI E-U1 à E-U4 — Codex — `codex/053-equipements-ui`
  - Malle sous le banc, clic et glissement, remplacement et abandon confirmés, pastilles, fiche, frise, butin et porteur, 12 glyphes et sons Kenney. Don si un allié est présent. Le prototype démarre en solo.
  - Roslyn hors Unity, 18 cas moteur EquipmentTests réussis. Vérifier en jeu les gestes et les captures 02i à 02k en 1280×720 et 1920×1080. L’API exige une place en Malle pour prendre le butin ou jeter/donner un objet porté.

- [À relire] #052 — Équipements phase 1 — Codex (Gameplay, Data, tests, raccord UI de la relique et aperçu, docs/design) — `codex/052-equipements-gameplay`
  - Suite EditMode : Ready → ChestFull reproduit hors Unity (Ignaf, graine 150461, tour 21). Hunt choisit le butin et équipe l’Orbe. 113 cas et simulation Hunt sur roster simplifié réussis sous Roslyn. À revalider en EditMode, seuil 12/20 inchangé.
  - E-G1 à E-G5 et E-D1/D2. Sept objets, quatre reliques, broche, Malle, commandes coop, migration v2 → v3, prévision et butin. Voir `docs/design/equipements-api.md`.
  - Roslyn hors Unity, 111 cas réussis dont 16 nouveaux. À vérifier dans Unity après import par le coordinateur : sérialisation, annonce et écran d’élite. En cas de doublon v2, le second joueur reçoit l’autre relique du même emplacement. Frappe de colonne de Razolnilas en attente de chiffrage.

- [À relire] #051 — Musiques titre et boss, textes des Éveils — Codex (Audio, Editor, UI, Data, tests, docs) — `codex/051-musiques-eveils`
  - Quatre boucles 8-bit, fondu de 1,5 s et thème du boss selon FinalRound. Catalogue français de 30 Éveils et Ultimes, effets paramétrés et documentation synchronisée.
  - Roslyn hors Unity et FinalRoundUsesBossMusic sous .NET OK. 30 textes vérifiés, effets sur 3 lignes maximum à 300 px avec Pixelify Sans. À contrôler dans Unity en 720p, écouter les transitions et vérifier la banque régénérée. Les deux .meta des anciens chemins AceStep restent à rapprocher des OGG déplacés avant import. Les noms entrent dans la signature de RunEngine, vérifier la compatibilité des sauvegardes.

- [À relire] #050 — Gel intermittent au démarrage Windows avec `-autoshot` — Codex (gameplay, QA, Scripts/UI) — `codex/050-gel-demarrage`
  - Gel après 05-resultat / mise en page, splash écarté. FinishReplay annule replay et animations avant Capture. Cause toujours à confirmer. Reconstruction différée après la fin de trame, rappels de taille limités à 8 par élément et par trame, pointillés et replay bornés, prévision limitée à la préparation. PCG32 lève une exception après 256 rejets (Gameplay sans Unity).
  - Roslyn hors Unity OK (2 CS0649 PrototypeSoundBank), 2 tests de prévision exécutés sous .NET avec succès dont plateau vide et phases inactives. Claude Code : lancer EditMode puis 30 lancements Windows -autoshot, vérifier toutes les captures et sorties, conserver Player.log. Si gel, relever le dernier [Boot] (minuteur indépendant de 15 s pendant la mise en page) et capturer la pile du thread principal.

- [À relire] #049 — Colonnes de préparation en 720p et 1080p — Codex (ui-developer) — `codex/049-colonnes-720` — Largeurs contrôlées avec les métriques Pixelify Sans hors Unity. Rendu à confirmer en jeu.

- [À relire] #048 — Pixelify Sans — Codex (UI, Editor, Scripts/UI, crédits et décision) — `codex/048-typo`
  - Intégration : après import, lancer « Rogue Like Game/UI/Polices » ou `-executeMethod RogueLikeGame.EditorTools.UiFontBuilder.Generate` pour créer les deux FontAssets et réimporter Prototype.uss. Inclure les assets générés et les métadonnées lors de l’intégration.
  - Hors Unity : générateur compilé contre les bibliothèques 7000.0.0a23, couverture des caractères et mesures de largeur contrôlées. Vérifier en 720p et 1080p les cartes verrouillées, les synergies, les graines longues, les textes du tutoriel, les reliques, les impacts et les Ultimes.

- [À relire] #045 — Lisibilité après le playtest 0.7 : écran de relique et autres défauts d'UI, colonne des synergies à la TFT, attaques et Ultimes visibles (élan, projectiles, impact, cut-in) — **ui-developer** — `codex/045-lisibilite` (Scripts/UI, UI, Tests ; aucune règle modifiée) Fait : relique en 2 temps (choix + confirmation, puis porteur), colonne des synergies (paliers, bulle, unités illuminées, +1 en boutique, palier animé), élan + trait de visée + projectiles dessinés + impact, cut-in d’Ultime (0,8 s à ×1, 0,4 s à ×2, aucun à ×4 ou en effets réduits) puis zone, poses `{id}_attack`/`{id}_ultimate`, vente en fenêtre compacte, « Recommencer » confirmé, bilans en icônes. Tests + build 0.7.1 OK ; captures Builds/Captures/045-720 et 045-1080.

- [Terminé] #042 — Fusion, Éveils, plateau élargi, réserve et tests — **Codex**, puis **gameplay-programmer** (A, C) et **ui-developer** (B) — `codex/042-eveils-plateau` (inclut Data/PrototypeManor.cs et UI)
  - Partie gameplay (A + C) : faite, **à relire par Codex**. Plateau 2×5 (duo 2×10), `ChooseAwakening` (Prêt et relais bloqués tant que l'Éveil attend), `AwakeningDefinition` paramétrique (cible prioritaire, rebond, charges de Défensif, durée, effets aux voisins `EffectScope.AdjacentAllies`, mana de départ, compétence posée), Éveils des 10 recrues dans `Scripts/Data/PrototypeAwakenings.cs` (`// TODO narrative`), ★★★ = rechoix + Ultime transcendée, réserve 14/12/11 simulée (BALANCE §4.2), `RunEngine.FinalRound`. EditMode 207/207, PlayMode 2/2. Empreintes du Manoir et de `ReferenceScenario` mises à jour (plateau à 5 colonnes, issues inchangées) ; `combat.asset` passé à 5 colonnes.
  - Reste : partie UI (B), par l'ui-developer. À trancher par le balance-designer : la ★★★ de coût 1 reste trop facile (BALANCE §4.2).

Statuts : `À faire` · `En cours` · `À relire` · `Terminé` · `Bloqué`
Format : `- [statut] #ID — titre — **responsable** — branche`
Remarques de relecture : en sous-liste sous la tâche.

## À faire après #066 (Rival)
- ~~Aperçu du Rival au round N+1~~ : fait en 0.13.1 (colonne de droite).
- Duo : le bot raisonnable ne gagne que 16,5 % des runs (cible 40 à 70 %). Revoir les boss écrits et le budget du Rival en duo (balance-designer).

## Phase 0 — Mise en place
- [Terminé] #001 — Installer Unity 7.0 Alpha (7000.0.0a23) + modules Android/iOS + Visual Studio (via Unity Hub, dans C:\Program Files\Unity\…) — **Claude (chat)**
- [Terminé] #002 — Créer le projet Unity 2D (URP) dans ce dossier, qui contient déjà les fichiers de coordination (ne pas les supprimer). L'éditeur 7000.0.0a23 est installé — **Claude Code**
  - Fait le 2026-12-11 en ligne de commande avec le template officiel « Universal 2D » 9.0.1 (2D Renderer, URP 17.7.0, Input System 7.0.0). Création sans erreur ; URP assigné à tous les niveaux de qualité ; fichiers de coordination intacts. Pas de branche : git pas encore installé (#003). À ouvrir une fois dans l'éditeur par Woody pour valider.
- [Terminé] #003 — Initialiser git + `.gitignore` Unity + premier commit (inclure les fichiers de coordination) — **Claude Code**
  - Fait le 2026-12-11 : Git 2.56.1 installé (winget), dépôt initialisé sur `main`, `.gitignore` (Unity + fichiers régénérés par Unity 7/CoreCLR : `*.gen.csproj`, `*.slnx`, `global.json`, `NuGet.config`) et `.gitattributes` (fins de ligne, YAML Unity, binaires). Identité git réglée pour ce dépôt seulement. Pas encore de dépôt distant (GitHub…) : à décider par Woody.
  - Relecture Codex (2026-12-11) : **OK pour fusion**. Suggestion appliquée en #009 : commentaire sur le pilote `unityyamlmerge` dans `.gitattributes`.
- [Terminé] #005b — Installer la configuration d'équipe préparée dans `setup/` : copier `setup/claude-agents/*.md` vers `.claude/agents/` et `setup/mcp.json` vers `.mcp.json` (avec l'accord de Woody), puis supprimer `setup/` — **Claude Code** — `claude/005b-setup`
  - Fait le 2026-12-11 avec l'accord de Woody. Correction : `code-reviewer` n'a pas d'outil d'édition, il renvoie donc son verdict au coordinateur, qui l'écrit dans `TASKS.md` ; outil `PowerShell` ajouté (PC Windows) pour `git diff` et les tests.
  - Relecture Codex (2026-12-11) : **À corriger** — frontmatter YAML invalide (`: ` non cité dans `description`), aussi présent dans `network-programmer.md`. Corrigé en #009 (descriptions des 5 agents entre guillemets) ; le relecteur ne lance plus Unity lui-même.
- [Terminé] #006 — Connexion Codex : installer Node.js si absent, `npm install -g @openai/codex`, faire lancer `codex login` par Woody, redémarrer la session, puis vérifier que Codex répond via `codex exec` en lecture seule (lui demander de résumer AGENTS.md) — **Claude Code** — `claude/006-codex-exec`
  - Fait le 2026-12-11 : Node.js v26 déjà présent, Codex CLI 0.177.1 installé, déjà connecté au compte ChatGPT de Woody. `codex mcp-server` n'existe plus : avec l'accord de Woody, passage à `codex exec` (`.mcp.json` supprimé, `CLAUDE.md`/`AGENTS.md`/`docs/TEAM.md`/`docs/DECISIONS.md` mis à jour). Test réussi : Codex a résumé `AGENTS.md` en lecture seule.
  - Relecture Codex (2026-12-11) : **À corriger** — `CLAUDE.md`/`AGENTS.md` demandaient à Codex de mettre `TASKS.md` à jour même en relecture. Corrigé en #009 : consignes distinctes réalisation / relecture.
- [À faire] #007 — Vérifier que les 13 agents de `.claude/agents/` sont reconnus (`/agents`, dans une nouvelle session ouverte sur ce dossier) et noter le résultat ici — **Claude Code**
- [Terminé] #004 — Créer la structure `Assets/_Project/` et les Assembly Definitions (après #002 et #006, confiée via `codex exec`) — **Codex** — `codex/004-structure`
  - Codex a créé la structure, les sept `.asmdef`, le marqueur Gameplay et les deux tests NUnit, puis ajouté le Test Framework 1.9.0. Fichiers et dépendances vérifiés statiquement. Génération des `.meta`, compilation et exécution des tests à valider dans Unity par Claude Code.
  - Validé par Claude Code le 2026-12-11 dans Unity 7000.0.0a23 (batchmode) : `.meta` générés, compilation sans erreur, tests EditMode 1/1 et PlayMode 1/1 réussis.
- [Terminé] #005 — Relire #004 — **Claude**
  - Verdict du code-reviewer (2026-12-11) : **OK pour fusion**, rien de bloquant. Dépendances des asmdef conformes, `.meta` complets, aucun avertissement venant du projet.
  - Suggestion 1 : le test EditMode protège peu (une classe vide ne crée pas de référence à UnityEngine même sans `noEngineReferences`) → tester directement l'asmdef ou passer par `CompilationPipeline` (voir #008).
  - Suggestion 2 : l'ancien namespace des outils d'éditeur masque `UnityEditor.Editor` (erreur CS0118 sur les inspecteurs personnalisés) → renommer en `RogueLikeGame.EditorTools` avant les premiers outils (voir #008).
  - Hors périmètre, sans effet : Unity a réordonné deux `rid` dans `UniversalRenderPipelineGlobalSettings.asset` et créé `ProjectSettings/SceneTemplateSettings.json`.
- [Terminé] #009 — Corrections issues de la relecture croisée de #003/#005b/#006 par Codex — **Claude Code** — `claude/009-corrections-relecture`
- [Terminé] #008 — Suites de la relecture de #004 : renommer l'assembly et le namespace Editor en `RogueLikeGame.EditorTools` ; rendre le test d'architecture Gameplay réellement protecteur — **Codex**
  - Assembly et namespace renommés, `.meta` conservé à l'identique. Les tests EditMode lisent les asmdef pour vérifier les dépendances exactes et l'interdiction des références moteur de Gameplay. Vérifications statiques réussies. Compilation et exécution dans Unity à valider par Claude Code.
  - Validé et relu par Claude Code le 2026-12-11 : compilation OK, EditMode 6/6, PlayMode 1/1. Relecture : **OK pour fusion**. Le test lit les `.asmdef` (plus fiable que la classe marqueur) et vérifie les dépendances exactes des 5 assemblies.

- [Terminé] #013 — Équipe complète : 8 nouveaux agents Claude, 4 personas Codex (`docs/roles/`), règle de quota, conventions de déterminisme multiplateforme — **Claude Code** — `claude/013-equipe-complete`
  - Relecture Codex (2026-12-11), 1er passage **À corriger** : chevauchement game-designer / balance-designer, frontières outils / build / tests et dossier `Scenes/`, tâche #026 (GDD, tests séparés en #028), `float`/`double` interdits aussi dans l'économie. Tout corrigé ; 2e passage : #028 manquante et alignement `float`/`double` → corrigés, fusion.

## Phase 1 — Concept (le brainstorming avec Woody, nourri par les propositions des rôles)
- [Terminé] #010 — Brainstorming du concept avec Woody — **Claude + Woody**
  - 2026-12-12 : univers des JDR de Woody + touche FF10, combat hybride 2 rangs, coop duo, run de 45–60 min, art « Épopée 16 bits » 32×32 (voir `docs/DECISIONS.md`, `docs/sources/`).
- [Terminé] #011 — Rédiger `docs/GDD.md` (boucle de jeu, coop, progression roguelike) — **game-designer**
  - 2026-12-12 : GDD v1 écrit, relu par Claude Code (aucun nom emprunté) et complété avec les réponses de Woody (héros sur le plateau, Aurun + Peikko, Voile commun, Ordre du Dernier Rempart). Prochaines étapes : #020, #021, #029–#033.
- [À faire] #012 — Concepts visuels pixel art (palette, style, 3 unités d'exemple), sur brief de l'`art-director` (#015) — **ChatGPT (via Woody)**
- [Terminé] #014 — Premier `docs/PLANNING.md` : jalons (prototype solo → tranche verticale → alpha coop → démo → sortie PC → mobile), critères de « terminé », risques et parades — **producer**
- [Terminé] #015 — Proposer 3 directions artistiques (taille des sprites, palette, ambiance) pour le brainstorming ; brief #012 une fois le choix fait — **art-director**
- [Terminé] #016 — Proposer 3 pistes d'univers (ton, factions, conséquences sur les mécaniques) pour le brainstorming — **narrative-designer**
  - #014 : `docs/PLANNING.md` écrit (7 jalons S/M/L, chemin critique, 8 risques, décisions attendues de Woody). #015 : `docs/ART.md`, 3 directions (A « Figurines de poche » 24×24 recommandée, B « Épopée 16 bits », C « Arcade contrastée »). #016 : `docs/NARRATIVE.md`, 3 univers (A « Les Veilleurs du Brasier » recommandé, B « Sous la Souche », C « L'Arche de Ferraille ») — 2026-12-11, à présenter à Woody pour #010.
- [À faire] #017 — Proposer 3 identités sonores, après le choix d'univers et d'art — **audio-designer**
- [À faire] #018 — Positionnement et pitch (1 phrase, 1 paragraphe), après le GDD — **marketing-community**

## Phase 2 — Fondations (à détailler après le GDD)
- [Terminé] #036 — Sprites animés du prototype — **Codex (technical-artist)** sur `codex/036-sprites`. Générateur Editor, intégration Scripts/UI, tests EditMode et pipeline dans docs/ART.md.
  - Hors Unity, compilation des cinq assemblies réussie. Rendu des 24 UnitData référencés par GameDatabase et de Peikko, cinq poses distinctes chacun. Claude Code doit lancer `RogueLikeGame.EditorTools.PrototypeSpriteGenerator.Generate`, récupérer les PNG et .meta, lancer les tests EditMode et vérifier la boutique, le banc, le plateau et les combats aux trois vitesses.
- [Terminé] #020 — Modèle de données : unités, objets, synergies (ScriptableObjects) — **Codex** — `codex/020-data`
  - Codex a adapté le modèle, la validation et le générateur du prototype à #021 (9610a7c). Les écarts restants avec BALANCE, dont les effets et ciblages spéciaux décrits dans SkillData.Limitations, sont suivis en #035.
  - Compilation Roslyn avec DLL Unity 7 et NUnit réussie. 8/8 tests sous .NET avec substituts Unity, 24 unités converties, victoire au round 1 du Manoir et 85 objets conservés après régénération. Import et Test Runner à vérifier dans Unity.
- [Terminé] #021 — Moteur de combat au tour par tour en C# pur, déterministe (après #026) — **Claude (gameplay)**
  - 2026-12-12 : `CombatSimulator.Run(CombatSetup)` → résultat + journal d'événements + empreinte FNV-1a. Il gère 2 rangs, une frise en tics (120/V, Ultime 180/V), les compétences Offensif/Défensif/Ultime pilotées par les données, l'étourdissement en tics, le Silence par vagues à partir du tic 300 et la limite au tic 500. Relu par code-reviewer, corrections B1-B3 et I1-I6 faites. EditMode 46/46 sous Unity. Empreinte de référence `0x2bcc9e1e581e6830` (test `ReferenceScenario`).
- [Terminé] #035 — Combler les écarts moteur ↔ BALANCE : pénalité hors rang, bonus de départ (synergies, reliques, passif d'Aurun), modificateurs de stats en combat, déclencheurs spéciaux (allié adjacent, coup mortel, première Ultime ennemie, toutes les N actions, provocation, charme), effets à la mort, ciblages spéciaux — **gameplay-programmer**
  - 2026-12-12 : API additive (CombatStartModifier, buffs, Taunt/Stealth/Charm, NegateNextHit, déclencheurs LethalHit/EveryNthAction/FirstEnemyUltimate…, OnDeath, nouveaux ciblages, Roque) + dégât minimum 1 (bug trouvé par #022). Empreinte de référence et empreintes du Manoir inchangées. EditMode 120/120 sous Unity. Restent : Piège à ressort, bonus Dagslys+Dorchadas, soin doublé de Miguel, Silence sans Défensif.
- [Terminé] #022 — Tests EditMode du moteur de combat — **Codex**
  - Codex : 26 cas ajoutés. Hors Unity, compilation avec les DLL Unity réussie, 14 cas moteur réussis (200 graines), 11 cas prototype réussis avec le générateur en mémoire. Simulation 1 gagnée au tic 170 sans perte. Empreintes des 7 rounds figées avant #035. À vérifier par Claude Code en EditMode avec AssetDatabase. Un test ignoré reproduit un bug dans DealDamage : une attaque brute de 0 ne fait aucun dégât malgré le minimum de 1 (§1.2).
- [Terminé] #023 — Boutique et économie (après #026) — **Codex**
  - `codex/023-shop` — B1, I1–I3 et S1–S5 corrigés. Fournir `Round`, `ExpectedUnitId` pour acheter et le poids de chaque `RunEnemy` (gardien 0, serviteur 1). Appeler `ValidateLoad` après désérialisation.
  - Bonus #035 sur plateau commun, Broche du Faucon et une relique par joueur via `EquipRelic` (0 pour retirer).
  - Compilation DLL Unity 7 OK. Hors éditeur, 24/24 tests dont 48 combats ★★/★★★. Reste à vérifier en EditMode avec le vrai `JsonUtility`.
- [Terminé] #024 — Éditeur de données / outil d'équilibrage — **Codex** — `codex/024-balance-tool` — fenêtre et rapport du Manoir
  - Codex — Compilation hors Unity avec les DLL 7000.0.0a23 réussie. 13 cas réussis hors éditeur avec le prototype en mémoire, dont 7 empreintes conformes. Rapport docs/reports/balance-manoir.md généré sur 700 combats. À vérifier dans Unity par Claude Code avec les assets réels (IMGUI, EditMode et RogueLikeGame.EditorTools.BalanceReport.GenerateManorReport). Métadonnées à générer à l’import. Validé par Claude Code le 2026-12-12 : EditMode 133/133, rapport batch OK.
- [À faire] #025 — Choix de la solution réseau pour la coop — **Claude (réseau)** + validation Woody
- [Terminé] #026 — Générateur aléatoire déterministe maison (graine, sous-flux, état sérialisable), en C# pur dans Gameplay ; ne dépend pas du GDD — **Codex (réalisation confiée par Claude Code)** — `codex/026-rng`
  - Codex : PCG32 XSH-RR en C# pur, tirages bornés par rejet, sous-flux FNV-1a et état restaurable. Tests EditMode de référence ajoutés (six sorties publiées et quatre calculées depuis le code C officiel, restauration, indépendance et bornes). Compilation C# avec contrôle des débordements et essai autonome sous .NET réussis. Validation Unity et génération des `.meta` par Claude Code. La campagne multiplateforme reste en #028.
  - Validé par Claude Code le 2026-12-11 : compilation OK, EditMode 11/11. Relecture code-reviewer : **OK pour fusion** (PCG32 conforme à la référence, 10 valeurs recalculées indépendamment ; `NextInt` sans biais ; déterministe). Suggestions reportées en #028.
- [Terminé] #028 — Tests de reproductibilité du générateur (même graine ⇒ même suite, état sauvegardé puis restauré, sous-flux indépendants) (après #026), et suites de la relecture de #026 : `RngState` en champs publics (sinon `JsonUtility` produit `{}`), graine des sous-flux dérivée du hachage, documenter que `Fork` ne dépend pas de la position du parent (mettre round/combat dans la clé) — **Codex (tests)** — `codex/028-rng-tests`
  - Codex : champs publics sérialisables, validation de l'incrément impair conservée et graine enfant dérivée par XOR avec le hachage. Tests de reprise directe et via JSON, des sous-flux, du mélange et des bornes et fréquences de `NextInt`. Empreinte FNV-1a 64 `0x80a8c84f6e5a0061` sur 10 000 sorties (graine 42, flux 54, octets de poids faible en premier), vérifiée par un calcul indépendant qui retrouve les dix sorties de référence.
  - Compilation C# avec contrôle des débordements et neuf cas RNG exécutés avec succès sous .NET. Claude Code doit lancer la suite EditMode sous Unity pour valider notamment l'aller-retour `JsonUtility`.
  - Validé et relu par Claude Code le 2026-12-11 : EditMode 16/16 (dont aller-retour `JsonUtility`) ; `RngState` en champs, graine des sous-flux dérivée du hachage, doc de `Fork`. **OK pour fusion**.
- [À faire] #029 — Plateau et placement des unités (après #011, #021) — **gameplay-programmer**
- [Terminé] #030 — UI minimale du prototype : boutique, plateau, combat, fin de partie (après #029) — **Codex (ui-developer)** — `codex/030-ui`
  - UI Toolkit, graine initiale 17, choix et équipement de relique, relecture du journal et bilan. Compositions partagées entre Data et BalanceTeam, paliers de synergie exposés par RunEngine. Choix technique dans docs/DECISIONS.md.
  - Hors Unity, compilation séparée des 6 assemblies avec les DLL 7000.0.0a23 réussie. 5 tests de présentation et 24 tests de run réussis sous .NET avec substituts Unity et prototype en mémoire. Les 7 empreintes et les états finaux des unités concordent.
  - #031 — Après import, lancer `RogueLikeGame.EditorTools.PrototypeSceneBuilder.Create` (menu ou `-executeMethod`) avant PlayMode. Génère Prototype.unity en tête des Build Settings et PrototypePanel.asset. Claude Code doit vérifier les .meta, les tests Unity et l’affichage en 1280×720 et 1920×1080.
- [À faire] #031 — Scène de prototype jouable de bout en bout (après #030) — **Claude Code**
- [À faire] #032 — 8 à 10 unités de test en données (après #020 et #011) — **balance-designer**
- [À faire] #033 — Plan de playtest du prototype solo, puis compte rendu du playtest de Woody (après #031) — **qa-tester**
- [Terminé] #027 — Script de build PC Windows en une commande (tests + build) — **Codex (build)** — `codex/027-build-pc`
  - Codex : point d'entrée Windows x64 et script PowerShell 5.1 ajoutés. Version temporaire restaurée après la build. Succès, arrêt au premier échec et -SkipTests vérifiés avec Unity simulé. Validation Unity par Claude Code.
  - Validé par Claude Code le 2026-12-11 : `build.ps1 -Version 0.1.0` → tests EditMode/PlayMode OK, build Windows OK (`Builds\Windows\Rogue Like Game.exe`), `bundleVersion` restaurée. Relecture code-reviewer : **OK pour fusion** ; suggestions reportées en #034.
- [À relire] #034 — Améliorations de build.ps1 issues de la relecture : `$proc.Handle` (ExitCode PS 5.1), message clair si tests échoués (code 2) ou éditeur déjà ouvert, chemin de l'exe recalculé plutôt que lu dans le log, sous-dossiers de résultats horodatés — **Codex (build)**
  - Codex : lecture du code de sortie via Handle, diagnostics en français (projet ouvert détecté dans le journal), chemin calculé depuis productName et dossiers horodatés uniques. Syntaxe et cinq scénarios simulés validés sous PowerShell 5.1, sans lancer Unity.

- [Terminé] #037 — Refonte toon sur codex/036-sprites, Editor, Art, tests, docs/ART.md et planche — Codex (technical-artist).
  - 24 UnitData + Peikko, 9 variantes couronnées hors base, 170 PNG et [planche ×6](docs/sources/art/planche-prototype.png). Ysold et Varimas en 64×64. Pipeline hors Unity dans docs/ART.md.
  - Compilation Roslyn du générateur et de PrototypeSpriteTests avec leurs dépendances réussie. Cinq poses distinctes par série, dimensions et transparence vérifiées. Claude Code doit contrôler les imports et les .meta dans Unity, lancer les tests EditMode et vérifier les animations en combat. Aucun commit.
- [Terminé] #038 — Interface et effets du prototype — **Codex (ui-developer, technical-artist)** — `codex/038-ui-polish`
  - UI Toolkit, titre, préparation, frise et effets de relecture, sprites variables et mode réduit. 22 PNG reproductibles, import Editor, générateur et pipeline dans docs/ART.md. Gros coup à partir de 25 % des PV max ou critique, arrêt de 3 images sur critique ou mort.
  - Roslyn hors Unity OK pour UI, EditorTools et EditMode. 96 cas C# purs réussis par invocation directe avec assertions NUnit, dont 7 nouveaux. Aucun lancement Unity, commit ou .meta.
  - Claude Code doit contrôler les imports et .meta, lancer EditMode/PlayMode et vérifier à 720p, 1080p et sur écran avec encoche les cartes, info-bulles, boss, effets ×1/×4 et mode réduit. Police pixel OFL à fournir.

- [Terminé] #039 — Ergonomie et onboarding — **Codex (ui-developer)** — `codex/039-ergonomie`
  - UI Toolkit et Prototype.uss. Étapes, sélection après achat ou fusion, glisser-déposer, grisage et erreurs, vente différée de 3 s avec confirmation dès ★★, fiches, synergies, frise à portraits, paysage mobile. Actualisation par zones en préparation et par case modifiée en combat.
  - UiText, Peikko en 7 étapes (inspecter un allié puis un ennemi après placement, passer ou revoir au titre), PlayerPrefs Manor.Peikko.Done. Une réplique par camp à l’entrée. Miroir ennemi sauf tour et pion, à revoir avec les futurs PNG. Portraits ajustés aux cases en préparation et zone de 272 × 94 en combat avec nom en dessous.
  - Roslyn hors Unity OK pour UI, EditorTools et EditMode. 106 cas C# hors moteur réussis par invocation directe avec assertions NUnit, dont 10 nouveaux. Aucun lancement Unity, commit ou .meta. Aucun changement de Gameplay.
  - Claude Code doit contrôler les .meta à l’import, lancer EditMode/PlayMode et vérifier à 720p, 1080p et sur mobile les gestes, les bulles, la lisibilité, les reliques et les grands sprites. Après les captures du premier build, correction du démarrage trop précoce pendant le fondu Unity, de la boutique, du banc latéral, des synergies, des rangs, des noms et de la frise. Assombrissement limité aux zones hors cible pendant le tutoriel et à la confirmation de vente.
  - Nouvelle passe Roslyn UI, EditorTools et EditMode réussie, 106 cas hors moteur réussis. Vérification statique des hauteurs à 720p et 1080p. Rendu et suite Unity à revalider. En build avec rendu, `-autoshot "<dossier>"` attend la fin du splash et produit 7 PNG, dont `02a-peikko.png` (préférence restaurée) et `02b-info-unite.png`.

- [Terminé] #041 — Audio étape 1 et sprites ×2 — **Codex** — codex/041-audio
  - Correctif batchmode — réutilisation des enfants directs de Master, dont Music déjà enregistré avant le plantage. Aucun accès aux vues. Propriété children vérifiée dans les DLL 7000.0.0a23. Deux générations successives restent à valider dans Unity.
  - Editor et Audio — 108 WAV d’effets (30 noms P1 du §2 et 6 compléments pour le survol, le tick, les deux résultats et les deux états du verrou), boucles 84/112 BPM et deux jingles. Aucun téléchargement.
  - Premier import interactif prévu depuis les WAV fournis. Le menu « Rogue Like Game/Audio/Générer les sons du prototype » ou `-batchmode -executeMethod RogueLikeGame.EditorTools.PrototypeAudioGenerator.Generate -quit` régénère les WAV, le mixer et la banque Resources. Création des groupes par API interne de l’éditeur 7000.0.0a23 à vérifier dans Unity.
  - Scripts/UI et UI/Prototype.uss — le contrôleur de présentation possède déjà le curseur du journal et les commandes. 16 voix, plafond de 12 départs/s du journal en ×4, ducking sur la source musicale, passe-bas du Silence et 4 curseurs PlayerPrefs. Portraits ×2 si la case le permet, ×1 sur cartes et frise avec réduction si nécessaire.
  - Tests/EditMode — compilation Roslyn et 12 cas exécutés directement sous .NET 10 réussis. 112 WAV identiques au second rendu. À 1280×720, les 34 PNG tiennent dans le cadre de combat de 184×128, dont 27 à ×2 avant retrait des marges transparentes.
  - Unity non lancé sur demande. Restent à valider dans l’éditeur le premier import, l’écoute, le rendu des écrans et la suite EditMode. Aucun .meta ni commit créé.

- [À relire] #044 — Frise prévisionnelle en préparation, Gameplay, UI et tests EditMode — **Codex** — `codex/047-retours-071`
  - Six actions dans le bandeau, simulation limitée du vrai combat, glissement sur une copie du placement, halo au survol et aide au premier affichage. La vitesse est fixe et les effets sont déterministes.
  - Compilation Roslyn Gameplay, Data et UI réussie. Deux tests EditMode exécutés directement sous .NET 10 avec NUnit, dix scénarios réussis. Vérifier dans Unity le rendu à 1280×720 et 1920×1080 et la capture `-autoshot` `02h-frise-prevue.png`. Unity non lancé sur demande.

### #097 · Campement explorable — À relire (Codex)
- Branche `codex/097-campement-hub`. Déplacement d’Aurun, cinq destinations, panneaux, effets et mode réduit. Le Feu, sans achat propre, évolue au premier déblocage du camp. Les autres lieux suivent leur catégorie, même sans équipement actif.
- PNG rangés dans `Art/Decor/Campement/Resources/Campement`. Déclaration IA dans docs/ART.md. Aucun .meta créé.
- Compilation Roslyn Gameplay et UI réussie. Cinq cas NUnit réussis par appel direct hors Unity. Géométrie des cinq cibles vérifiée par calcul en 1280×720, 1920×1080, 640×360 et 800×360.
- À vérifier dans Unity après import des ressources, notamment le focus manette, le tactile et les autoshots `34a-campement-base`, `34b-campement-ameliore` et `34-campement` (atelier ouvert).

### #099 — Dette technique — Codex — À relire
- [Inventaire et suivi](docs/tech/dette-technique.md). Sept écrans imbriqués et état partagé, catalogue explicite des rencontres, constantes, nettoyage UI et avertissements audio.
- Roslyn hors Unity sans avertissement. Sur 77197c9 et le worktree, 109 cas NUnit et 10 caractérisations réussis (4 parties, 5 migrations en mémoire, règles des 35 rencontres).
- Claude Code — vérifier dans Unity les suites complètes, les sauvegardes JSON v7–v11, les autoshots et le focus. Les 16 partiels restent à découpler. Aucun nouveau .cs ni .meta.
