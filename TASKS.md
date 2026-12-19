> #193 · Codex · relu par Claude · Fait (1.12.0)
>
> 18/12 · codex/193-combat-vivant · [Combat vivant](docs/design/combat-vivant.md) · Scripts/UI et Tests/EditMode. Horloge continue, gestes simultanés, marche, contact, retour, jauges et retenue d’Ultime. Simulation, protocole, équilibrage et assets graphiques inchangés. Inventaire des 17 kits et 87 cycles de marche manquants dans le plan.
>
> 790/790 EditMode hors Unity, sept empreintes de référence inchangées à 1×/2×/4×. Compilation UI Roslyn avec UNITY_ASSERTIONS réussie. Quatre autoshots complets hors écran sur copie du lecteur Windows, sorties 0. Builds/verify193/final1280 et final1920, puis variantes -mobileHud · 255/245/242/242 captures. R1 à 1× · 31,60 s contre 40,14 s de temporisations historiques hors hit-stop. Revoir en particulier les engagements denses et la retenue en duo. Appareil mobile et Relay réel non testés.

> #194 · Codex · relu par Claude · Fait (1.11.0)
>
> 18/12 · codex/192-194 · Gameplay, Network, UI, EditMode, [décision](docs/DECISIONS.md) et [plan QA](docs/QA/plans/194-rencontres-coop.md). L’écran invité des Mystères et de la taverne ne proposait que le retour au menu. Chaque siège envoie désormais son vote. Repli « Continuer » sans offre, nouveau vote si désaccord invalide, reprise du premier vote après coupure. Protocole 16 · même version requise, journaux coop 15 incompatibles.
>
> 788/788 EditMode hors Unity, dont 32 graines × 36 rencontres et un identifiant inconnu, solo et deux pairs en mémoire. Compilation Roslyn Gameplay, Network et UI réussie. Autoshot ciblé sur copie du lecteur Windows en 1280 × 720, PC et HUD mobile simulé, sorties 0. Captures hôte, invité et bilan dans Builds/verify194/{second,mobile}. Relay réel et appareil tactile à vérifier.

> #192 · Codex · relu par Claude · Fait (1.11.0)
>
> 18/12 · Branche codex/192-194 · Scripts/UI. Hauteurs tête-pieds sur les quatre poses de repos, mesurées entre le pivot et le haut opaque des 13 colonnes centrales, hors armes et effets. Projection solo PC 1080p avant correction · Aurun et Dagslys 141 px, Peikko 143–153, Dorchadas 141–148, Fab 150–153, Lysanne 148–155, Yunnah 150–155. Facteurs individuels respectifs ×1,08, ×1,08, ×1,04, ×1,05, puis ×1 pour les trois derniers. Gabarit d’Aurun ajusté en duo. Échelle globale et grands légendaires conservés. Domaine, banc, portraits et survol inclus.
>
> 192-corps · Primas, Kelemis, Gileon, Thierry, Herdoick, Tavernier et Elise (coûts 1 à 4). Sur les poses capturées, Aurun 101,5 px contre 98,7 de médiane à 720p et 152,2 contre 145,6 à 1080p. Échec sous 100 %. Référence #184 actualisée. Jauges au-dessus des poses, bouclier chiffré et altérations sur le flanc. Combat en quinconce, charge de Don Gabriel le long du rang. Pièces du Chandelier resserrées. Boîtes ennemies visibles PC 1080p en unités de panneau · 182-plateau 310,5 × 335,0 → 273,6 × 342,2 (−10,0 % de surface), 190-plateau 310,4 × 421,2 → 273,6 × 420,1 (−12,1 %).
>
> 782/782 EditMode hors Unity, compilation UI Roslyn OK. Copie du lecteur Windows, UI recompilée et rendu hors écran. Autoshot complet jusqu’à 160-carte-xp, quatre sorties 0. Journaux et JPEG de contrôle dans Builds/full192/{suite1280,suite1920,suite1280-mobileHud,final1920-mobileHud} · 235/225/222/222 captures. Sur 4 814 silhouettes, maxima 12,89 % au total et 23,76 % en bas, seuils inchangés à 25 %. HUD mobile simulé, appareil tactile non testé. #191 conservé.

> #191 · Claude · relu · Fait (1.10.0) — Domaine Steinhart : plus de socle sous les pieds du héros (demande de Woody).
> #190 · Codex · relu par Claude · Fait (1.09.0)
>
> Suite 1.09 · En préparation solo PC, les poses de Don Gabriel et du Maître des brumes au premier plan empiétaient sur le bas de Dalleva. Pas vertical de 46 à 50 autour du même centre (204), échelle et deux seuils de 25 % inchangés. Les textures découpées à l’exécution par Motion.Load n’ont pas de nom. Le diagnostic utilise désormais l’identifiant du portrait (dalleva). Sur 182-serments PC 1080p, 1 235/7 649 en bas, puis maximum de 22,65 % en 90 prises supplémentaires.
>
> L’autoshot initialise le premier achat sans écrire dans PlayerPrefs. HUD mobile · espace pour soulever une offre, frise et alerte de Voile repositionnées ou compactées, deux commandes du menu sur une ligne, salles de 45 px minimum avant pulsation.
>
> 782/782 EditMode hors Unity. Autoshot complet sur copie du lecteur Windows avec UI recompilée, rendu hors écran en mémoire, sans export d’images. Sorties 0 jusqu’à 160-carte-xp. PC 720p/1080p · 234/224 captures, HUD mobile · 221/221. Sur 4 770 silhouettes, maximum de 12,50 % au total et 23,76 % en bas. Journaux Builds/full190/{suite1280,suite1920,suite1280-mobileHud,mob81920-mobileHud}. Reste à vérifier sur appareil tactile.
>
> Branche codex/189-190 · 18/12 · Primas, Kelemis et Gileon Aebald à 4 lueurs. Générateur et 12 assets avec métadonnées, base, familles existantes, six Éveils proposés, Serments, rotation, textes, portraits, effets et sons. Tests des deux touches conditionnelles, de la fracture et du ralentissement. Visuels fournis conservés.
>
> [Banc #180 face à la 1.08.0](docs/BALANCE.md) · 8 000 parties par version, graines 2001 à 4000. M0 solo +0,30 pt, duo +1,25 pt. M3 solo −0,15 pt, duo stable. Rotation visant quatre épiques au plus sous réserve des autres garanties. Aucun changement adverse. Vérifier l’accès de Kelemis sans Fab en duo.
>
> Suite de #189 · Contrôle des deux camps dès qu’un plateau est monté, y compris les poses d’impact et les invocations. Quinconce solo, échelles de préparation en duo et des rangs ennemis denses, passage de Don Gabriel à côté de ses cibles. Sur 184-duo PC 1080p, guerrier à 4,74 % au total et 9,02 % en bas. 4 674 silhouettes sur 585 captures avec unités, toutes sous 25 % sur les deux mesures. Hauteur d’Aurun validée.
>
> Passe initiale · 782/782 EditMode hors Unity, compilations Roslyn standard et MANOR_DEMO réussies. 20 icônes Manor distinctes. 16 JPEG 190-plateau, 190-primas, 190-kelemis et 190-gileon dans Builds/verify190/final* (720p et 1080p, HUD PC et mobile). Lecteur local avec données en mémoire et clips sur disque. Passe ciblée sur le plateau, les trois Ultimes et la boutique #190. Import, écoute et coop réelle à revoir dans Unity.

> #189 · Codex · relu par Claude · Fait (1.09.0)
>
> Branche codex/189-190 · Scripts/UI · PrototypeShots mesure les pixels opaques masqués par l’ensemble des unités devant chaque case occupée, deux camps compris, sur 182/186/187/188-plateau. Seuil de 25 % sur la silhouette entière et sur sa moitié inférieure. Échec reproduit avant modification du rendu en 1.08 sur 188-plateau PC 1080p, Nerath à 14,63 % au total et 28,99 % en bas. Après correction, 4,97 % et 9,73 %. PrototypeBoard applique le quinconce existant à toutes les rotations solo en préparation. Cases et terrains partagent toujours CaseFeet. Échelles inchangées.
>
> 775/775 EditMode hors Unity. Roslyn complète et MANOR_DEMO OK. Lecteur local avec données en mémoire et visuels sur disque, 720p et 1080p, HUD PC et mobile, 156 silhouettes contrôlées sur 16 plateaux. Hauteur d’Aurun validée. JPEG et journaux dans Builds/verify189/final*. Hors périmètre, un essai du contrôle ennemi en duo a relevé 26,73 % sur un guerrier de 184-duo PC 1080p. Les contrôles #184 en duo restent centrés sur les alliés. À revoir sur appareil tactile.

> #188 · Codex · relu par Claude · Fait (1.08.0)
>
> Branche codex/188-epiques · 18/12 · [Neuf fiches JDR et neuf anciennes en réserve](docs/design/roster-legendaires-epiques.md). E1 à E3 jouables pour 4 lueurs. Générateur, 12 assets et métadonnées, base, Reflets, six Éveils, Serments, rotation, textes, portraits de repli, effets, son, captures et tests. Sans Toltaak ni Seredon, la première nouvelle épique par identifiant est libre. Nom court d’Eldrichter sur le ruban de boutique.
>
> [Banc #180 contre 1.07.0](docs/BALANCE.md) · 8 000 parties par version. M0 solo +1,80 pt, duo +1,15 pt. M3 solo +0,70 pt, duo +1,60 pt. Ennemis inchangés. Peu de déploiements en duo.
>
> 775/775 tests EditMode hors Unity. Compilation Roslyn normale et MANOR_DEMO réussie. 20 icônes Manor distinctes sur disque. 16 JPEG 188-plateau, 188-nerath, 188-ryujin et 188-eldrichter dans Builds/verify188/new* (720p et 1080p, deux HUD). Copie du lecteur local, données en mémoire, portraits et clips fournis lus sur disque. Contrôle des trois clips d’Ultime réussi. À vérifier dans l’éditeur après import, notamment les tests de sprites, l’écoute des impacts et la coop réelle sur catalogue identique.

> #187 · Codex · relu par Claude · Fait (1.07.0)
>
> Branche codex/187-legendaires3 · [L3 et L6](docs/design/roster-legendaires-epiques.md). Sourdent et L’Enversière au coût 5. Générateur, dix assets et métadonnées, Gameplay, Serments, UI et tests. Néant et Reflets existants, deux traits personnels, quatre Éveils proposés. Portraits fournis, repli Nox et Idole.
>
> [Banc #180 contre 1.06.0](docs/BALANCE.md) · 8 000 parties par version. M0 solo −0,50 pt, duo −0,30 pt. M3 solo +0,85 pt, duo +0,05 pt. Ennemis inchangés. Peu de déploiements en duo.
>
> 771/771 tests EditMode hors Unity. Compilation Roslyn complète et démo réussie. Relecture adaptative sur 1211 car 1210 s’arrête au round 14. Douze JPEG 187-plateau, 187-sourdent et 187-enversiere dans Builds/verify187/new* sur copie du lecteur local, données en mémoire, portraits et animations fournis lus sur disque. Les deux Ultimes utilisent bien leurs clips. 720p et 1080p avec les deux HUD. 20 icônes Manor distinctes sur disque. À vérifier dans Unity après import, notamment EveryFamilyHasADistinctManorIcon, les animations, le son et la coop réelle avec la même version du catalogue.

> #186 · Codex · relu par Claude · Fait (1.06.0)
>
> Branche codex/186-legendaires2 · [L2, L4 et L5](docs/design/roster-legendaires-epiques.md). Mèchambre, Mère Braisière et Virecric au coût 5. Générateur, 15 assets et métadonnées, Gameplay, Serments, UI, tests. Échiquier existant, choix 2 ou sept victoires pour Mèchambre. Six Éveils proposés et trois traits personnels, aucune nouvelle famille collective.
>
> [Banc #180 contre 1.05](docs/BALANCE.md) · 8 000 parties par version. M0 solo −0,30 pt, duo +1,45 pt. M3 solo +0,70 pt, duo +0,45 pt. Rotation visant quatre légendaires maximum sous réserve des garanties de familles. Aucun ennemi affaibli. Peu de déploiements en duo.
>
> 762/762 tests EditMode hors Unity, démo de victoire sur la graine 2002. Compilation Roslyn complète et démo réussie. 16 JPEG dans Builds/verify186/new* sur copie du lecteur local, données générées en mémoire et sprites fournis chargés sur disque, 720p et 1080p avec les deux HUD. 18 icônes Manor distinctes vérifiées sur disque. À contrôler dans Unity après import, notamment EveryFamilyHasADistinctManorIcon, puis sur appareil tactile et en coop réelle. Catalogue modifié, utiliser la même version entre partenaires.

> #185 · Codex · relu par Claude · Fait (1.05.0)
>
> Branche codex/185-socles · Scripts/UI et Prototype.uss. Placement et combat solo/duo sans rune de repos, socle ni ombre de contact. Terrain conservé. Contour de silhouette pour sélection, survol, focus, synergies et acteur. Étoiles, jauges et alertes inchangées. Légende des couleurs J1/J2 retirée. Repères au sol pendant le déplacement ou l’équipement uniquement.
>
> EditMode hors Unity 753/753. Roslyn complète et démo OK. Autoshots ciblés sur lecteur local à 720p et 1080p, HUD PC et mobile, dont glisser simulé et retour au repos. 185-pieds-libres détecte aussi la réintroduction expérimentale de la rune dans une copie de test. JPEG et journaux dans Builds/verify185/new*. À relire dans Unity avec la feuille USS réimportée et sur écran tactile.

> #184 · Codex · relu par Claude · Fait (1.04.0)
>
> Branche codex/184-overlap · Scripts/UI · Échelles 1.03 rétablies. Seuls Don Gabriel et le Maître des brumes passent de 95 à 82 px pour 63 px de référence sur le terrain. Tri existant par profondeur, quinconce étendu aux ennemis en préparation solo et huit files ajustées en duo mobile. Banc et fiches inchangés.
>
> Autoshots · Échec si Aurun perd plus de 10 % par rapport à la pose de repos 1.03 ou si les alliés masquent plus de 25 % d’une silhouette alliée. Régression reproduite à 92 px, puis 141 à 148 px selon la pose en préparation solo PC 1080p. Maximum masqué de 15,24 % sur les poses échantillonnées des scènes légendaires, hors effets et fantôme. Solo et duo, préparation et combat, deux HUD à 720p et 1080p. JPEG et journaux du lecteur local dans Builds/verify184/new*. Plateau plein, combat dense et glisser-déposer simulé vérifiés sur PC. EditMode hors Unity 753/753. Compilations Roslyn complète et démo réussies.

> #183 · Codex · relu par Claude · Fait (1.03.0)
>
> Branche codex/183-fix · Scripts/UI · Don Gabriel et le Maître des brumes à 95/63 de la hauteur d’Aurun, Dalleva à parité. Échelle commune au repos et en animation, au banc et sur la fiche. Cases alliées en quinconce en préparation solo si la rotation contient un des deux grands. Noms ajustés à la largeur utile entre les embouts du ruban.
>
> 753/753 tests EditMode hors Unity. Compilation complète et démo réussie. Autoshots JPEG ciblés dans Builds/verify183 à 720p et 1080p avec les deux HUD, lecteur local et visuels existants chargés sur disque. Rapports des silhouettes contrôlés au banc, sur le plateau et en combat, cinq raretés vérifiées sur les cartes avec bandeau. Survol réel et placement en duo à relire dans Unity.

> #182 · Codex · relu par Claude · Fait (1.02.0)
>
> Branche codex/182-legendaires · [Fiches L1, L7, L8](docs/design/roster-legendaires-epiques.md), générateur et 15 assets avec métadonnées, familles, traits personnels, Éveils, rotation, Serments, moteur, aperçu duo et présentation #177. Secret des Pitons par victoire avec la Harpie ou huit victoires cumulées. Aucune nouvelle salle. Compatibilité limitée au même catalogue pour les sauvegardes de run et les partenaires.
>
> [Bilan des 8 000 parties et sélections](docs/BALANCE.md#182--premier-lot-de-légendaires) · M0 solo +0,90 pt et duo −1,75 pt. M3 solo −1,35 pt et duo −0,35 pt. Pondération solo ajustée, aucun ennemi affaibli. Dalleva en duo M3 à surveiller, 0/4 en sélection naturelle mais 228 victoires contre 220 sur 315 combats rejoués à l’avant.
>
> 753/753 tests EditMode hors Unity, compilation UI complète et démo. Builds/verify182 contient cinq vues JPEG 182-… à 720p et 1080p avec les deux HUD et un contrôle de repli à 720p. Lecteur de vérification avec données générées en mémoire et visuels fournis chargés sur disque. Import dans l’éditeur, tactile réel et coop entre machines à vérifier par Claude. Aucun dessin produit par Codex.

> #181 · Codex · relu par Claude · Fait (1.02.0)
>
> [Six légendaires et neuf épiques](docs/design/roster-legendaires-epiques.md) · Deux pages secrètes et cinq lots de trois. Fiches, totaux des dix familles et liens vérifiés. Équilibrage à tester après intégration. Noms et apparences soumis à Woody avant tout dessin.

> #180 · Codex · relu par Claude · Fait (1.01.0)
>
> Branche codex/180-serments · Gameplay, Network, UI, Tests/EditMode et docs. 15 conditions, affinités partagées, déblocages temporaires et annonce de niveau 3. Grimoire existant. Une relance par joueur à la première rare libérée. Valeurs proposées dans BALANCE.
>
> 747/747 tests EditMode hors Unity, pairs simulés et reprise compris. Démo de victoire sur la graine 2005. UI complète et démo compilées. 16 JPEG 180-codex, 180-progression, 180-deblocage et 180-secret dans Builds/verify180 (720p, 1080p, HUD standard et mobile).
>
> Comparatif #179 sur 2001–4000. M0 solo −0,15 pt et duo +0,75 pt. M3 solo +1,50 pt et duo −1,40 pt. Aucun ennemi affaibli. Protocole coop 15 incompatible avec les journaux 14. À vérifier entre deux machines et sur écran tactile.

> #179 · Codex · relu par Claude · Fait (1.00.0)
>
> Branche codex/179-rotation · Gameplay, Data, UI, Network, Tests/EditMode et docs. Socle de 20 et 12 recrues tirées. Les 10 familles atteignent 4 avec les recrues seules. Cinq affiliations secondaires proposées dans DECISIONS pour les familles trop courtes. Les monstres du Rival restent inchangés. Ses Revenants viennent des recrues de l’expédition.
>
> Portail et fiche en préparation. Le héros du profil reste proposé parmi trois. Le tirage dépend de la graine et des titulaires, y compris en défi. Sélection libre pour l’invité avant réception de la graine. Ancien état local sans roster repris avec catalogue complet. Ancien journal coop rejoué avec la rotation historique, sous réserve de compatibilité de version et de somme.
>
> 742/742 tests EditMode hors Unity, dont reprise et pairs simulés. Le scénario de victoire démo utilise la graine 2004. UI complète et démo compilées. Captures JPEG 179-portail et 179-roster dans Builds/verify179, 720p et 1080p avec et sans -mobileHud. Réseau réel, anciens journaux sur lecteur et appareil tactile à vérifier.
>
> Comparatif 0.99.0 sur 2001–4000 dans BALANCE. M0 solo +1,15 pt et duo −0,70 pt. M3 solo +0,10 pt et duo +1,10 pt. Dispersion sur huit tirages fixes de 1,20 à 2,29 pts. Pondération des doublons en solo, aucun ennemi affaibli.

> #178 · Codex · relu par Claude · Fait (0.99.0)
>
> Rythme et bilan de partie · Scripts/UI, Scripts/Gameplay/Run et Tests/EditMode. Vitesse mémorisée localement, minimum des deux choix en ligne. Décompte ordinaire déjà vu écourtable au toucher. Équipement et Malle dans le même choix, sans reçu intermédiaire pour les trésors et offrandes. Animations préservées pour les élites, gardiens, niveaux et nouvelles Menaces.
>
> Historique dans RunState à la résolution de chaque combat et visite. Une ancienne sauvegarde solo commence son historique à la reprise. Difficulté par perte de Voile, puis alliés tombés et nombre d’actions. MVP par dégâts effectifs cumulés par instance. Combinaison par déclenchements en combat gagné, puis total. Retournement par plus grand écart numérique surmonté, hors invocations. Seules les Ultimes effectivement retenues comptent.
>
> 739/739 tests EditMode hors Unity, dont reprise et coop simulée. UI complète et démo compilées avec assertions. Autoshots 178-bilan-victoire (démo), 178-bilan-defaite et 178-vitesse-conservee validés sur copie du lecteur Windows en 720p et 1080p avec et sans -mobileHud. Historique antérieur au boss préparé pour les captures. À vérifier sur appareil tactile et en réseau réel. Section 14.2 lue dans la copie principale voisine.

> #177 · Codex · relu par Claude · Fait (0.98.0)
>
> Scripts/UI, Tests/EditMode et [mixage](docs/AUDIO.md). Quatre niveaux dans CombatReplay, priorité aux protections et Ultimes, regroupement des impacts et atténuation des effets secondaires. Seuils proposés pour le Voile bas (≤ 25 %) et le retournement (victoire après un contre trois ou plus, hors invocations). Banque existante, simulation inchangée.
>
> 735/735 tests EditMode hors Unity. UI complète et démo compilées avec assertions. Sur copie du lecteur Windows recompilée, les autoshots 177-impact-local, 177-imminente-x2, 177-liberee-x4 et 177-voile-bas passent en 720p et 1080p avec et sans -mobileHud. À écouter en partie dense à ×1, ×2 et ×4, notamment sur haut-parleurs mobiles. Section 15 consultée dans la copie principale voisine.

> #176 · Codex · relu par Claude · Fait (0.97.0)
>
> [Mesures par round](docs/QA/difficulte-par-round.md) et réglage documenté dans docs/BALANCE.md. Référence #175, 2 000 graines par série. M0 solo 34,20 %, duo 32,95 %, Voile moyen des gagnants 15,32 et 16,95. M3 solo 17,15 %, duo 16,40 %. Le duo Archétype dépasse encore le solo de 12,10 points à M0. Vérifier les affinités de recrutement et le ressenti du premier essai contre le duc.
>
> Gameplay/Run et Tests/EditMode. Empreintes R7 du parcours long actualisées. 731 tests réussis hors Unity. R1–5, économie et aides après défaite inchangés. R21 reste une Veillée.

> #175 · Codex · relu par Claude · Fait (0.96.0)
>
> Option B choisie par Woody. En combat, toucher le portrait ou appuyer sur U (J2 local sur O) programme une attaque ordinaire à la place de la prochaine Ultime éligible. Annulation possible avant consommation. La jauge reste soumise aux pertes de mana et aux contrôles. Assistance recalculée au lancement. Le mode automatique reste le défaut.
>
> La commande identifie le siège, le round, la tentative et la première action modifiable. Recalcul depuis la graine avec contrôle du préfixe, remplacement du futur sans rejouer les effets. Sauvegarde locale de l’ordre par siège. Protocole 14, pause commune, accord sur l’action la plus avancée, empreinte du combat et rattrapage du journal. Les deux postes doivent être à jour. Les anciennes sauvegardes locales restent automatiques, les journaux réseau v13 sont incompatibles.
>
> Le panneau FRISE accueille les commandes des héros. Jauges alignées sur le bord visible des poses de repos. Six scénarios 175 dans PrototypeShots, vérifiés en 1280×720 et 1920×1080 avec et sans -mobileHud. 24 JPEG locaux sous Builds/verify175, par rendu du panneau hors écran sur copie du lecteur Windows. Aucun PNG.
>
> M0 R22 · HeroHoldBalance, graines 2001–4000, bot raisonnable, Rival 1, E0R3, 3/10 reliques, hors Découverte. Première Ultime retenue à chaque combat pour chaque héros. Solo 717 → 709 sur 2 000 (35,85 % → 35,45 %, −0,40 point), duo 594 → 579 (29,70 % → 28,95 %, −0,75 point). Aucun ennemi modifié.
>
> 729/729 tests EditMode hors Unity, compilations complète et démo avec assertions. Reconnexion et redémarrage de l’hôte testés en mémoire. Restent à vérifier sur deux postes Relay et écran tactile physique. Étude consultée dans la copie main.

> #174 · Codex · relu par Claude · Fait (0.95.0)
>
> Lisibilité du combat, lot 1 · C01–C06 et C10–C12. Zones fixes solo et duo, jauges latérales séparées, frise de 3 à 6 tours (2 à 4 en tactile), alerte prioritaire et Ultimes annoncées depuis le journal. Deux effets principaux, surplus et détail des compteurs en inspection. Le journal distingue pose, renouvellement, renforcement, déclenchement et fin. Option B différée, moteur et réseau inchangés.
>
> 725/725 tests EditMode hors Unity, compilation UI complète et démo avec assertions. Les 8 scénarios 174 de PrototypeShots passent en 1280×720 et 1920×1080, avec et sans -mobileHud, sur copie du lecteur Windows en batch sans écriture PNG. Restent à vérifier à l’œil dans le build standard, sur écran tactile physique et en partie en ligne.
>
> Branche courante codex/171-yunnah. Étude lue dans la copie main. Isoler avec #171 la seule attente « Reflets » de PrototypeCombatTests, alignée sur les modifications déjà présentes de Race.cs et Camp.cs.

> #173 · Codex · relu par Claude · Fait (0.95.0)
>
> AGENTS.md référence les 13 rôles et les 29 skills. Codex CLI 0.177.1 a détecté les 29 skills par `skills/list` avec une jonction en test isolé. Dans ce dépôt, le bac à sable protège `.agents` et la demande d’autorisation a échoué. Pour activer le menu natif, créer la jonction locale ignorée par Git selon [la procédure](docs/tech/codex-outillage.md).

> #169.4 · Codex · relu par Claude · Fait (0.93.0)
>
> Correctif du 18/12/2026 · Le champ du salon ignore les événements de son libellé, qui remplaçaient la saisie par « CODE 8/6 ». Le zoom au survol respecte les marges, notamment pour « Revenir au Domaine ». Chaque scénario reconstruit sa vue et ses données. Contrôles de saisie et de statut renforcés.
>
> 724/724 tests EditMode hors Unity, compilation UI complète et démo avec assertions. Les 13 variantes du lot 4 passent sur une copie du lecteur Windows en batch avec UI recompilée, sans capture ni écriture PNG, en 720p, 1080p et -mobileHud au total. Survol forcé en 1080p et ordre inverse en 720p vérifiés. Rendu visuel final à contrôler dans le build standard.
>
> [Audit UI 0.88 · lot 4](docs/QA/audit-ui-0.88.md) · Portail solo et duo avec départ fixe, conditions individuelles et règles de Menace dépliables. Domaine avec aides adaptées et aperçu des bâtiments. Talents avec aperçu distinct et confirmation du remboursement. La remise à zéro efface les choix de tous les héros. Salon coop avec progression du code, retour de copie, création et connexion annulables. État de l’allié dans le Relais. Accord sur la carte déjà traité au lot 3.
>
> 724 tests EditMode hors Unity réussis dont 3 nouveaux. Compilations avec assertions réussies en version complète et démo. Les 13 scénarios PrototypeShots `169-4-` sont ajoutés. À vérifier dans Unity à 720p et 1080p, texte 125 %, clavier, `-mobileHud`, tactile et coop sur deux postes. Aucun PNG généré ou modifié. Simulation, empreintes, réseau, déplacements, échelle des sprites et DrawTerrain inchangés.

> #169.3 · Codex · relu par Claude · Fait (0.92.0)
>
> Correctif PrototypeShots · Les contrôles de l’Ultime et des jauges en combat dense interrogent désormais `_stage`, qui contient les cases. `_field` est son frère. Pose et rendu inchangés. 721 tests réussis hors Unity. À revérifier dans le build à 720p et 1080p.
>
> [Audit UI 0.88 · lot 3](docs/QA/audit-ui-0.88.md) · Aperçu commun des portes, accord et achat prévu sur la carte. Jauges décalées, résumé de combat et journal complet. Bilan avec focus sur la suite, butin et porteur, score et Archives avant le calcul dépliable. Les trois offres modernes restent achetées sur place. Seules les anciennes parties permettent une commande sur la carte.
>
> 721 tests EditMode hors Unity réussis. Compilations avec assertions réussies en version complète et démo. Douze scénarios PrototypeShots `169-3-` ajoutés. À contrôler dans Unity à 720p et 1080p, au clavier, en tactile et en coop sur deux postes. Aucun PNG généré ou modifié. Simulation, empreintes, échelle des sprites et DrawTerrain inchangés.

> #169.2 · Codex · relu par Claude · Fait (0.91.0)
>
> [Audit UI 0.88 · lot 2](docs/QA/audit-ui-0.88.md) · Préparation, offres, synergies, fiche et tutoriel. Prix réel, refus près de la carte, verrouillage séparé, capacité de recrues et confirmation commune avant combat. Le rang indique le gain réel de places ou la rareté en duo au plafond. Conseils de découverte mémorisés localement. Commandes de #167 et réseau de #168 conservés.
>
> 721 tests EditMode hors Unity réussis dont 4 nouveaux. Compilations avec assertions réussies en version complète et démo. Dix scénarios PrototypeShots `169-2-` ajoutés. Vérifier dans Unity le rendu à 1280 × 720 et 1920 × 1080, `-mobileHud`, le clavier, les gestes tactiles et le défilement. Aucun PNG généré ni modifié. Simulation, empreintes, échelle des sprites et DrawTerrain inchangés.

> #169.1 · Codex · relu par Claude · Fait (0.90.0)
>
> [Audit UI 0.88 · lot 1](docs/QA/audit-ui-0.88.md) · Hiérarchie des commandes, lisibilité, titre et options. Variantes repliables, aperçu du texte, défilement au focus et avertissement avant abandon des réglages. Le plafond de zoom du plateau est expliqué pour conserver le cadrage.
>
> 717 tests EditMode hors Unity réussis. Compilations avec assertions réussies en version complète et démo. Sept scénarios PrototypeShots `169-1-` ajoutés, répartis entre 1920 × 1080, 1280 × 720 et `-mobileHud`. Aucun PNG généré. Rendu, navigation clavier et tactile, confirmations de sauvegarde et retour vidéo à vérifier dans Unity.

> #168 · Codex · relu par Claude · Fait (0.89.0)
>
> [Coop en ligne · protocole 13](docs/tech/coop-en-ligne.md) · Network, UI, Gameplay et tests EditMode. Déplacements ordonnés, refus des gestes périmés et expiration des offres de relais. Pause de 5 min configurable, reprise avec le même code tant que l’hôte reste connecté, sauvegarde coop séparée et nouveau code après relance de l’hôte.
>
> 716 tests EditMode hors Unity réussis, dont 18 nouveaux cas. Compilation C# avec assertions réussie en version complète et démo. À contrôler par Claude Code dans Unity sur deux postes suivant le protocole du document réseau, en particulier le pointeur, les écrans de reprise et les coupures Relay réelles. Aucun PNG généré.

> #167 · Codex · relu par Claude · Fait (0.89.0)
>
> [Inventaire et avant/après](docs/design/interface-allegee.md) · Inspection au clic droit, appui long ou I. Anneaux vides uniquement pendant le placement. Ordre replié et mémorisé, une seule prochaine action en combat. Banc et Malle repliables, Rival fermé par défaut.
>
> 698 tests EditMode hors Unity réussis. Compilation C# avec assertions réussie. Scénarios PrototypeShots 167-preparation-allegee, 167-glisser-cases et 167-fiche-clic-droit ajoutés. Rendu et gestes à contrôler dans Unity par Claude Code. Aucun PNG généré.

> #166 · Codex · relu par Claude · Fait (0.88.0)
>
> Peikko héros déploie une tourelle de poison ou de feu. Chope de base, Atelier ou Prismatiques au palier 3. Ultimes Poste double et Obus explosif. [Règles et compatibilité](docs/DECISIONS.md) · [Brief des huit icônes](docs/design/icones-talents.md). Choix conservés, journal 5 et protocole coop 12. Repli visuel sur canon et objet animé.
>
> M0 R22, graines 2001–4000, bot raisonnable, Rival 1, E0R3, 3/10 reliques, hors Découverte. Référence inchangée en solo 709/2 000 (35,45 %) et duo 591/2 000 (29,55 %). Avec Peikko titulaire sans talent, solo 678 → 673 (−0,25 pt), duo avec Aurun 602 → 602. Aucune empreinte modifiée.
>
> 698 tests EditMode hors Unity réussis. Compilation C# de l’interface réussie. Duel feu contre poison testé dans le moteur. Scénario PrototypeShots 166-peikko-tourelles à rendre et contrôler dans Unity par Claude. Aucun PNG écrit par Codex.

> #165 · Codex · relu par Claude · Fait (0.87.0)
>
> Sept héros avec une ou deux familles de base et une famille au choix au palier 3. Fiche, rail des synergies et arbre vertical du Domaine avec aperçu au survol, au focus et avant confirmation tactile. [Brief des 56 icônes](docs/design/icones-talents.md) et [règles](docs/DECISIONS.md). Pas de modification des recrues, de l’échelle des sprites ni de DrawTerrain.
>
> Contrôle M0 R22, graines 2001–4000, bot raisonnable, Rival 1, E0R3, 3/10 reliques, hors Découverte. Solo 662 → 709 sur 2 000 (33,10 → 35,45 %, +2,35 pts), duo 594 → 591 (29,70 → 29,55 %, −0,15 pt). Pas de compensation. Empreintes des formations fixes actualisées pour les boucliers de Relève d’Aurun avec Haraald. Les sept issues de référence restent identiques, durées modifiées en R5 et R7.
>
> 694 tests EditMode hors Unity réussis. Compilation C# jeu et démo réussie. Protocole coop 11 et journal 4, chargement des anciens combats concernés au début du replay. Scénarios PrototypeShots `165-arbre-talents` et `165-familles-heros` ajoutés. À contrôler dans Unity en 720p et 1080p, au tactile et avec les icônes finales. Aucun PNG généré par Codex.

> #164b · Codex · relu par Claude · Fait (0.86.0)
>
> Le bouton et le HUD distinguent la salle actuelle de la destination. Après une visite, la carte s’ouvre même pour une sortie unique. Confirmer laisse le pion sur place et rend la main pour préparer l’équipe. Aucun envoi automatique de Prêt. Moteur et sauvegardes inchangés.
>
> 686 tests EditMode hors Unity réussis, dont le trajet Combat → Repos → Combat → Marchand en solo et duo local (graine 3, R3 à R6, libellés, combats et XP). Compilation C# du jeu et de la démo réussie. Scénarios PrototypeShots `164b-bouton-continuer` et `164b-bouton-combattre` ajoutés. Rendu à vérifier dans Unity, aucun PNG généré.

> #164 · Codex · relu par Claude · Fait (0.86.0)
>
> [Audit et recette](docs/design/ressenti.md) · [Mixage](docs/AUDIO.md). Impacts et morts, hiérarchie des chiffres, limite des voix, survol, achats, fusion, Éveil, prévision de niveau sur la carte, XP, lueurs, Archives et titres de fin. Présentation uniquement. Banque existante, échelle des sprites et DrawTerrain conservés.
>
> 684 tests EditMode hors Unity réussis dont quatre nouveaux, empreintes inchangées. Compilation C# du jeu complet et de la démo réussie. À contrôler dans Unity en 720p et 1080p avec écoute et options d’accessibilité. Scénarios PrototypeShots `164-coup-critique` (marqueur visuel forcé sur un coup du replay), `164-fusion-celebree` et `164-victoire` (démo R14) ajoutés. Aucun PNG produit par cette tâche.

> #163 · Codex · relu par Claude · Fait (0.85.0)
>
> Démo Windows via `./build.ps1 -Demo`, solo et duo local jusqu’au gardien R14. Profil et reprise séparés du jeu complet, bilan, Archives, invitation Steam et copie version + graine. Sur 2 000 graines par mode, Éveil déclenché dans 81,15 % des parties solo et 96,90 % des duos de contrôle. [Aurun](docs/design/heros-et-progression.md) atteint 180 PV / 15 ATQ au niveau 5. [Mesures par acte et reventes](docs/BALANCE.md) · victoire M0 complète +1,50 point solo et +0,80 duo. Revente des quatre communes plafonnée à 4. Protocole 10, lecture des journaux v3, deux empreintes R7 ajustées pour la courbe.
>
> 680 tests EditMode hors Unity réussis. Compilation C# des deux configurations réussie. Scénario PrototypeShots `163-fin-demo` ajouté, victoire vérifiée hors Unity. [Recette à faire](docs/QA/checklist-demo-steam.md) dans Unity et sur deux PC, dont rendu 720p/1080p, presse-papiers et reprise. Aucun PNG généré ou modifié. Identité, sprites, animations et terrain inchangés.

> #160 · Codex · relu par Claude · Fait (0.82.0) — sauf l’échelle entière des sprites, retirée (chevauchements, plus d’écrasement/étirement)
>
> XP des portes, paliers et gains d’Aurun, compteurs de fusion et réserve, rappel R8 et copies alliées. Éveil reporté après charme, purification unique, protocole 9 et reprise des anciens journaux concernés au début du combat. [Contrôle sur 4 000 parties](docs/BALANCE.md) avec alternance A/B. 673 tests hors Unity réussis, empreintes conservées. Compilation UI et réseau hors Unity réussie. Dans Unity, vérifier en 720p, 1080p et duo les scénarios PrototypeShots `160-carte-xp`, `160-fusion-compteur`, `160-echelle-entiere` et `03d-camera-duo`. Aucun PNG généré ou modifié, DrawTerrain intact.

> #159 · Codex · relu par Claude · Fait (0.81.0)
>
> Sauvegarde indépendante préservée, retour au salon, reconnexion, validation du plateau, bilan à 0 Voile, Éveils et progression d’Aurun. [Mesures M0](docs/BALANCE.md) sur 2 000 graines par mode, +1,25 point en solo et +0,80 en duo. Protocole 8 pour éviter de mélanger les deux règles de combat. Les anciens journaux concernés reprennent au début du combat. Trois empreintes de référence ajustées en R5–R7. Compilation UI et réseau hors Unity réussie, 669 tests réussis. À vérifier dans Unity à deux postes, départ pendant le bilan, reconnexion Relay après coupure et lisibilité des annotations. Aucun PNG ni rendu de terrain modifié.

> **#157 · Codex · relu par Claude · Fait (0.80.0)** — Visites sans combat, Éveils à 3★, XP d’Aurun en solo et duo, sauvegardes v13, Domaine et offres. [Mesures](docs/BALANCE.md) et [tableau des Éveils](docs/design/lot-b-profondeur.md). Hors Unity, compilation UI réussie et 644 tests réussis, dont FullRun_Reproducible et la reprise duo v13. Dans Unity, vérifier le parcours des visites et produire les captures PrototypeShots `157-eveil-3etoiles`, `157-heros-niveau`, `157-domaine-badges` et `157-offres-cartes`. Aucun PNG modifié ou généré.

> **#156 · Lisibilité et Aurun Steinhart · Codex · relu par Claude · Fait (0.78.0)** — Combat et bilan, carte, préparation, Taverne, Domaine, Bestiaire, coop, textes et règles documentées. Compilation C# hors Unity réussie. 461 tests réussis, dont les trois nouveaux, et 7 échecs ManorReferenceTeam identiques à la référence avec substituts. Empreintes conservées. À vérifier dans Unity en 720p, 1080p et mobile avec 156-combat-terrain, 156-resultat-recap, 156-carte-types, 156-fin-domaine et 156-code-coop, puis tester le presse-papiers Relay à deux. Aucun PNG généré. La Taverne est prévue selon l’état actuel des événements.

> **#155 · Étoiles et rattrapage · Codex · relu par Claude · Fait (0.77.0)** — [Comparatif de 280 000 parties](docs/design/etoiles-et-rattrapage.md). E0R3 par défaut, victoire M0 52,66 % (+4,47 points), sorties 67,35 %. Protocole 7. Compilation hors Unity réussie, 458 tests réussis, 7 échecs ManorReferenceTeam identiques à la branche de départ avec substituts. Vérifier dans Unity les scénarios 155-determination et 155-apercu-ennemi sur PC et mobile. Aucun PNG généré.

> **#154 · Gobelins et mini-scènes · Codex · relu par Claude · Fait (0.76.0)** — [Mesures](docs/BALANCE.md) · Gobelins à 53,09 % (+4,90 points sur #151, +6,34 sur les graines de contrôle), 16 profils dans la marge. Hors Unity, 443 tests réussis et 7 échecs préexistants de ManorReferenceTeam avec substituts. Interface compilée. Vérifier les captures 149-scene-* en 720p et 1080p et le défilement mobile dans Unity.

> **#153 · Fiche et Bestiaire · Codex · relu par Claude · Fait (0.75.0)** — [Fiche, porte du manoir et profil v8](docs/design/fiche-et-bestiaire.md). Compilation C# avec CampTests et contrôle JSON hors Unity réussis. 71 notices dont 5 nouvelles à valider par Woody. Tests EditMode et captures 145/153 à exécuter dans Unity en 720p, 1080p et mobile.

> **Note de reprise (17/12, 1 h 30) · Claude** — 0.74.0 livrée (4b3b77e) : 30 personnages animés, toutes les recrues de boutique faites. Suite : (1) animations des ennemis, élites et boss par paquets de 3 (masters = `_0.png` ×8 sur fond magenta, ou vert si rose ; prompts `anim-<id>.txt` dans le scratchpad ; découpe `docs/sources/art/antigravity/decouper_animations.py`, métas copiées de dagslys) ; (2) playtest 1 (kit `docs/QA/playtest-1-*.md`) ; (3) surveiller les Gobelins (61 % de victoires dominants) ; (4) mystères à 3 choix : dernier choix sous la ligne de flottaison en 1080p.

> **#151 · Lot B profondeur · Codex · relu par Claude · Fait (0.73.0)** — Familles 2/4/6/8 de plus en plus puissantes ; arbres des héros et éveils 2★/3★ : vrais choix de mécanique ou suppression. Idées de Woody (16/12) : (1) une famille « Arlequins » / prismatique dont le bonus grandit avec le nombre d’AUTRES familles actives sur le plateau (récompense le jeu varié) ; (2) chaque unité légendaire a un trait de famille unique qui lui est propre (famille d’un seul membre, activée dès 1, effet spectaculaire).
> [Décisions et audit](docs/design/lot-b-profondeur.md) · [Mesures](docs/BALANCE.md) · 306 tests hors Unity réussis, 16 profils sur 16 dans la marge. Gobelins à surveiller. Trois scénarios PrototypeShots prêts, captures à produire dans Unity.

> **#149 · Mini-scènes d’événements · Codex · relu par Claude · Fait (0.72.0)**
> - Branche `codex/149-scenes` · [Flux et illustrations](docs/design/mini-scenes.md). Scènes plein cadre avant préparation, bilan, retour carte et parcours duo. Règles et format de sauvegarde inchangés.
> - Compilation UI Roslyn C# 9 et 16 cas NUnit réussis hors Unity (VisitFlowTests et EngineItemsAndRoomsTests, substitut .NET à JsonUtility).
> - Claude doit vérifier EditMode, reprise et duo dans Unity, puis les cinq captures 149 et les séries 128, 135, 136, 148 en 640 × 360, 720p et 1080p. Aucun PNG produit.

> **#148 · Lot A économie et contenu · Codex · relu par Claude · Fait (0.71.0)**
> - Branche `codex/147-recrues-3` · Fab dès le départ, boutique à cinq raretés, fusion des communes par deux dès le R8, Taverne, Sceau et deux bannières. Voir [règles du lot A](docs/design/lot-a-economie.md) et [mesures](docs/BALANCE.md).
> - Roslyn C# 9 hors Unity, scripts, éditeur et EditMode compilés. 386 cas réussis avec substituts .NET, dont LongRunTests et les rencontres. RunSimulation sur 16 000 parties, écart maximal de 3,7 points face à #138. Contrôle du catalogue réduit sur 10 000 parties supplémentaires.
> - Claude doit vérifier EditMode dans Unity et générer `148-marchand-relique`, `148-taverne-etoiles` et `148-boutique-legendaire` à 720p et 1080p. Tester la cible du Sceau sur banc et plateau, les bannières en duo et la lisibilité des raretés. Le changement de catalogue invalide les anciennes expéditions en cours, les indices des héros du profil restent stables.

> **#147 · Terrain et objets des ennemis · Codex · relu par Claude · Fait (0.71.0)**
> - Branche `codex/147-recrues-3` · En préparation, la grande barre jaune est celle de l’Autel. Terrain et objets ont chacun une icône au repos. Le survol ou le focus rétablit les détails.
> - Compilation Roslyn C# 9 de l’UI réussie hors Unity. Simulation géométrique solo et duo sans chevauchement. À vérifier dans Unity en 720p et 1080p avec `146-plateau` et `147-focus`, puis au survol d’un ennemi équipé sur un Autel.

> **#146 · Lisibilité du plateau, du HUD et du vocabulaire · Codex, relu par Claude · Fait (0.70.0)**
> - Branche `codex/146-lisibilite-plateau-hud` · UI, styles, PrototypeShots, tests EditMode et documentation design et narrative.
> - Roslyn C# 9 hors Unity, UI et Tests.EditMode compilés. Douze cas du glossaire, durées et portée réussis. Claude doit lancer EditMode et vérifier `146-plateau` et `146-glossaire` en 720p et 1080p, ainsi que le survol, le tactile et le duo. Voir docs/design/lisibilite.md.

> **#145 · Fiche d’unité, portée et portraits en boutique · Codex + Claude (netteté des sprites), relu par Claude · Fait (0.69.0)**
> - Branche `codex/145-fiche-nettete`. Fiche épinglée sur PC, achat par bouton, échange par glissement, portée selon l’attaque, portraits centrés par code. Durées en temps dans UI, Gameplay/Run et Data. Voir docs/design/fiche-unite.md et docs/narrative/textes-prototype.md.
> - Roslyn C# 9 hors Unity, six assemblies compilées et deux nouveaux tests réussis. Claude doit vérifier EditMode natif, captures `145-fiche` et `145-boutique`, clics, défilement, glisser-déposer et tactile. Aucun changement de Codex dans Art, aucun commit ni push.

> **#139 · Menu Options (son, vidéo, jeu, accessibilité, données) · Codex, relu par Claude · Fait (0.64.0)**
> - Branche `codex/139-menu-options`. UI, styles, préférences locales, six vues PrototypeShots, tests EditMode et docs/design/options.md. Le zoom du plateau fixe et du titre est plafonné à la place disponible.
> - Roslyn C# 9 hors Unity, six assemblies compilées. Six cas LocalOptionsTests réussis hors Unity avec System.Text.Json en remplacement de JsonUtility pour les empreintes. Claude doit vérifier EditMode natif, navigation, mixage, retour vidéo, duo et captures 139-* en 720p et 1080p. Aucun lancement d’Unity, du jeu ou de build.ps1, aucun commit ni push.

> **#138 · Héros Fab, Sœur Lysanne et Yunnah · Codex, relu par Claude · Fait (0.63.0)**
> - Branche `codex/138-heros-fab-lysanne-yunnah`. Sept héros, profil v7 étendu, arbres, affinités, Portail, recrues, Éveils, données et sprites. Fab coûte 3, Lysanne et Yunnah 2. Eau rattachée à Abyssal. L’esprit reprend le feu follet. Voir docs/BALANCE.md, docs/design/heros-et-progression.md et docs/CREDITS.md (IA à déclarer sur Steam).
> - Roslyn C# 9 hors Unity, sept assemblies compilées, 341 tests EditMode réussis avec substituts. Simulations hors Unity parallélisées par graine, 16 000 parties #138 et 10 000 de contrôle #137. Écart maximal à Auron de 1,6 point en témoin et 3,9 en expédition. Ancien catalogue reproduit à l’identique.
> - Claude : vérifier EditMode sous Unity, le duo et les captures PrototypeShots `138-portail`, `138-arbre-{fab,lysanne,yunnah}`, `138-recrues` en 720p et 1080p. Profil conservé, empreinte du catalogue modifiée pour les parties en cours. Python 3.13 bloqué dans le bac à sable, PNG produits avec le même découpage en C# local, script Pillow fourni mais non exécuté. Aucun lancement d’Unity, du jeu ou de build.ps1, aucun commit ni push.

> **#137 · Choix du héros principal : Auron, Dagslys, Peikko, Dorchadas · Codex, relu par Claude · Fait (0.62.0)**
> - Branche `codex/137-choix-heros`. Tente et Portail, choix par siège, profil v7 (migration v1–v6 vers Auron), arbres distincts à paliers partagés, boutique de coût 2 hors titulaires, Offrande du Seuil et sauvegardes. Protocole 6 en ligne. Modifications Gameplay, Data, UI, Network, Editor, tests et documentation.
> - Roslyn C# 9 hors Unity, 7 assemblies compilées. 339 tests EditMode exécutés hors Unity avec substituts, 339 réussis. Test explicite supplémentaire RunSimulation.PrincipalWinRates réussi sur 10 000 parties. Témoin complet M0 dans l’ordre du titre 46,6 / 46,4 / 45,2 / 49,8 %. Expédition 53,6 / 50,7 / 57,1 / 54,9 %. Auron neuf et mi-parcours inchangés (86 / 274). Détails dans docs/BALANCE.md et docs/design/heros-et-progression.md.
> - Pour Claude lors de la relecture, vérifier le rendu PC/mobile et le duo Relay, lancer EditMode sous Unity et générer les captures PrototypeShots 137-choix-heros et 137-arbre-{auron,dagslys,peikko,dorchadas}. Aucun lancement d’Unity, du jeu ou de build.ps1 par Codex. Aucun commit ni push.

> **#136 · Builds cassés lot 2 : 10 objets moteurs, Trésor/Marchand 1 parmi 3, 4 reliques, icônes · Antigravity, relu par Claude · Fait (0.61.0)** — `codex/136-builds-casses-lot2` (depuis `main` après 0.60.0, sans commit ni push).
> - **10 objets moteurs & 4 dernières reliques d’expédition (`Items.cs`, `ExpeditionRelics.cs`, `RelicReactions.cs`, `CombatSimulator.cs`, `LastingEffect.cs`, `Encounter.cs`, `UltimateCombo.cs`, `RunCombat.cs`, `RunEngine.cs`, `PrototypeManor.cs`)** — Ajout des raretés `CommonEngine` (4 : `dard`, `clochette`, `marteau_egide`, `botte_roque`) et `RareEngine` (6 : `cendre_vive`, `rouage`, `prisme_echo`, `balance_doree`, `siphon_encre`, `cachet_cameleon`) via `ItemRule`, et des 4 dernières reliques d’expédition (`CoffinNail`, `SurveyorCompass`, `ClockworkFrost`, `RevenantBell`, total 10 reliques). Déblocage progressif dans `CampProfile` v6 (migration v1–v5 → v6 : `KnownRelics` 3→10 et `KnownEngineItems` 2→10 selon runs/Archives et Menace 1–5), `RunState` v13 (migration v11/v12 → v13, empreinte v4 non-rival préservée), `LockstepPeer.Protocol = 5` (`BuyMerchantSlot`).
> - **Salles Trésor / Marchand 1 parmi 3 & choix disjoints en duo (`RunTicket.cs`, `RunItems.cs`, `Mysteries.cs`, `AbsentPartner.cs`)** — Quand `RelicPool > 0` : Trésor offre 1 choix parmi 3 (Acte 1 : 2 Communs moteurs + 1 Rare moteur ; Actes 2–3 : 1 Commun moteur + 1 Rare moteur + 1 Relique d’expédition), Marchand ouvre un étal de 3 offres à prix distincts (`4 / 7 / 12` lueurs, max 1 relique/acte, achat individuel via `BuyMerchantSlot`), Élites de carte donnent 1 parmi 3, fenêtres/élites fixes intègrent les moteurs et Mystères replient sur `RareEngine` ; tirages disjoints en duo. Témoin `RelicPool == 0` strictement inchangé.
> - **Icônes réelles des 6 reliques du lot 1, UI, audio & captures (`decouper_reliques.py`, `Resources/Manor/Relics/*.png`, `PrototypeGlyphs.cs`, `PrototypeRelics.cs`, `PrototypeCamp.cs`, `PrototypeMap.cs`, `PrototypeAudio.cs`, `PrototypeShots.cs`, `Prototype.uss`, `docs/CREDITS.md`)** — Découpe Pillow de `docs/sources/art/antigravity/icones-reliques-1.png` (3×2, fond magenta `#FF00FF` détouré sans halo, 64×64 net) en 6 PNG + `.meta` à GUID uniques dans `Assets/_Project/Art/UI/Resources/Manor/Relics/` (`soot_fuse`, `mad_pendulum`, `collector_purse`, `cracked_vial`, `gromvir_whistle`, `split_mirror`), intégrées dans les fenêtres de choix, pastilles HUD et Bibliothèque du Domaine (10 reliques + compteur `EngineItemPool/10`). Fenêtre Marchand 3 offres, badges de rareté moteur, prévisualisation `Balance dorée` / `Cachet caméléon`, son `BuyMerchantSlot`, captures `136a-tresor-choix3`, `136b-marchand-3offres` et `136c-reliques-icones-hud`.
> - **Tests EditMode & mesures 1 000 graines (`EngineItemsAndRoomsTests.cs`, `ExpeditionRelicTests.cs`, `PrototypeSpriteTests.cs`, `PrototypeAudioTests.cs`, `RunSimulation.cs`, `BalanceReport.cs`, `docs/BALANCE.md`)** — Compilation Roslyn C# 9 des 7 assemblies Unity : 0 erreur, 0 avertissement. 458/458 tests EditMode hors Unity réussis (déterminisme, déblocage progressif, Trésor/Marchand 1 parmi 3 et duo disjoint, règle prouvée pour chacune des 4 nouvelles reliques et des 10 objets moteurs, icônes/meta vérifiés ; tous les échecs affichent l’ensemble des valeurs attendues et obtenues d’un coup). Témoin sans relique ni moteur strictement inchangé (`86 / 274 / 466` solo M0, `90` M4, `75` M5, `238` duo M0). Lot 2 complet (1 000 graines) : moyenne 10 reliques M0 **59,5 %** (50,7–67,7 %, toutes dans ±12 pts de la moyenne), M4 **21,6 %**, M5 **19,8 %**, R14 méd. **236 tics**, R22 méd. **278 tics**, `N_eff` global **4 402,2**, duo M0 **41,4 %** ; objets moteurs isolés au R1 : moyenne **51,1 %** (+4,5 pts), points hors bornes détaillés dans `docs/BALANCE.md`. À faire par Claude sous Unity : relire, lancer EditMode complet et `PrototypeShots` (`136a-tresor-choix3`, `136b-marchand-3offres`, `136c-reliques-icones-hud` + `135a/135b/135c`), puis commiter.

> **#135 · Reliques d'expédition, Offrande du Seuil, 6 moteurs (lot 1 des builds cassés) · Codex + Antigravity · relu par Claude · Fait (0.60.0)** — `codex/135-reliques-seuil`.
> - **Moteur, sauvegarde v12 et déblocage (`ExpeditionRelics.cs`, `RelicReactions.cs`, `CombatSimulator.cs`, `CampProfile.cs`, `RunEngine.cs`, `RunCombat.cs`, `RunState.cs`, `LockstepPeer.cs`)** — 6 reliques d’expédition déterministes en entiers (`SootFuse`, `MadPendulum`, `CollectorPurse`, `CrackedVial`, `GromvirWhistle`, `SplitMirror`), Offrande du Seuil au R1 (filtrée sur la rotation, 3 axes, trios disjoints en duo via prêt de la Bibliothèque, désactivée en mode Découverte) et Grandes Haltes R8/R15, synergies dédiées avec Auron et son arbre (#130/#131) sur 5 des 6 reliques, garde-fous (`MaxChainDepth = 16`, plafond 15 % PV max sur boss, plancher 5 tics). Profil `CampProfile` v5 (migration v1–v4 → v5, pool progressif 3 → 4 à 3 parties / 12 Archives → 5 à M1 → 6 à M2), `RunState` v12 (migration v11 → v12), `LockstepPeer.Protocol = 4` (`ChooseExpeditionRelic` dans le journal).
> - **Interface, audio et captures (`PrototypeRelics.cs`, `PrototypeCamp.cs`, `PrototypeGameController.cs`, `PrototypeAudio.cs`, `Prototype.uss`, `CombatReplay.cs`, `PrototypeShots.cs`)** — Fenêtre de l’Offrande du Seuil / Grande Halte à 3 cartes (icône, titre, effet en 1 phrase, synergie), pastilles compactes `.expeditionChip` dans le bandeau haut avec infobulle sans chevaucher la frise, écran Bibliothèque du Domaine listant reliques connues et verrouillées avec condition de déblocage, son explicite `CommandKind.ChooseExpeditionRelic` ajouté dans `PrototypeAudio.CommandCue` et `PrototypeAudioTests`, captures `135a-offrande-seuil`, `135b-reliques-hud` et `135c-reliques-domaine` (corrigées pour forcer `forceDiscovery: false` sur profil neuf). 3 fichiers `.meta` à GUID uniques vérifiés.
> - **Mesures et tests hors Unity (`ExpeditionRelicTests.cs`, `BalanceReport.cs`, `RunSimulation.cs`, `docs/BALANCE.md`)** — Compilation Roslyn C# 9 des 7 assemblies contre Unity 7000.0.0a23 réussie (0 erreur, 0 avertissement). 406/406 tests EditMode hors Unity réussis sous .NET 11 (dont `ExpeditionRelicTests`, `LockstepPeerTests`, `CampTests`, `RivalTests`, `PrototypeAudioTests`). Témoins sans relique #134 strictement inchangés (solo M0 **86 / 274 / 466**). Profil complet 1 000 graines : M0 **48,5–61,1 %** (moyenne 54,1 %, écart 12,6 pts, toutes dans `45–62 %`), M5 **13,3–21,4 %** (toutes dans `12–22 %`), M4 **16,1–22,9 %** (moyenne 19,1 %, deux reliques légèrement sous 18 % signalées : `MadPendulum` 17,8 % et `SplitMirror` 16,1 %), duo M0 (1 201–2 200) **23,8 % → 36,6 %**. À faire par Claude sous Unity : relire, lancer EditMode complet et `PrototypeShots` (`135a-offrande-seuil`, `135b-reliques-hud`, `135c-reliques-domaine` en 720p, 1080p et mobile), puis commiter.

> **#134 · Adversaire intelligent : cases de terrain et contre-placement · Codex, relu par Claude · Fait (0.59.0)** — `codex/134-ia-terrain`.
> - Placement partagé par les vagues, le Rival et le bot raisonnable. Aperçu du terrain par porte, réaction au plateau visible, priorité aux combinaisons dès M3 et infobulles en préparation.
> - R1–5 à 116 %, R6 à 78 %. Sur 1 000 graines par profil à M0, solo 8,6 / 27,4 / 46,6 %, duo 8,0 / 15,1 / 20,5 %. Menaces décroissantes en victoires dans les deux modes. Détail dans `docs/BALANCE.md`.
> - 295 cas ciblés réussis hors Unity, empreintes #134 mises à jour. Compilation Roslyn des scripts réussie avec cinq avertissements CS1701 (.NET 10/11). Claude pourra lancer EditMode complet et vérifier les infobulles, les aperçus et les déplacements en duo sous Unity. Aucun commit.

> **#133 · Courbe roguelite : dur au début, déblocages qui font avancer · Codex, relu par Claude · Fait (0.58.0)** — `codex/133-courbe-roguelite`.
> - Solo M0, 1 000 graines par profil, 9,2 % (R11,21), 26,0 %, 45,7 %. Duo libre sans relais, 9,2 %, 13,8 %, 20,2 %. Menaces 1–5 en ordre. Sur 100 parcours avec Découverte, 14,78 parties pour les 82 Archives (12 à 19).
> - RunPlan, bonus de PV par siège, achats du Domaine en Salle d’armes, score et départ solo/coop, tests et docs. Voir `RunSimulation.RogueliteCurve` et `docs/BALANCE.md`.
> - Hors Unity, 196 tests ciblés réussis. Les simulations explicites `Simulate` et `ValidateDuo` butent sur `CheckDoors` (écart de force des portes, seuil conservé, également en échec avec les anciens coefficients). Claude pourra vérifier dans Unity les tests EditMode, le bilan, les achats, la coop et le ressenti R6–7/R14. Aucun commit.

> **#132 · Plan du manoir organique · Antigravity, relu par Claude · Fait (0.57.0)** — `codex/132-plan-organique`. Présentation seule : moteur `ManorMap`, brouillard, accord duo (#126) et empreintes de simulation inchangés.
> - **Mise en page organique (`PrototypeMap.cs`, `Prototype.uss`)** — `ManorPlan.Build(ManorMap, int)` remplace les rangées régulières (`.mapLane`) par un vrai plan d’étage déterministe (`Pcg32`) : pièces aux proportions variées selon leur nature et la graine (salons larges, couloirs étroits verticaux, Trésor compact, boss/escalier vaste), décalage asymétrique d’une aile à l’autre et décalage vertical marqué entre salles d’une même colonne (fini l’aspect pyramide/arbre).
> - **Couloirs coudés, portes et décor (`PrototypeMap.cs`, `Prototype.uss`)** — Routage orthogonal en couloirs coudés (en L sur les murs latéraux de l’Entrée et du Boss quand l’espace s’y prête, en Z ordonnés en rivière ailleurs) sans aucun chevauchement de pièces ni de couloirs (`ManorPlan.ValidateLayout`). Portes orientées (`.planDoorH`/`.planDoorV`) posées sur les murs exacts de chaque pièce, trajet du pion calé sur la polyligne coudée. Fond architectural dessiné en code (`Painter2D`) : murs extérieurs épais et pilastres, sol en parquet (Salon), dalles marquetées (Bibliothèque) ou dalles de pierre (Crypte), fenêtres sur les quatre murs extérieurs, perron d’entrée, escalier dessiné dans la salle du Gardien et décors intérieurs discrets. Repères de rounds (`R1…R22`) ramenés à de petits marqueurs discrets sur le bord gauche (`.mapRoundEdge`). Tailles minimales garanties en 1280×720, 1920×1080 et mobile (`≥ 44 px`).
> - **Tests et captures (`ManorPlanTests.cs`, `PrototypeShots.cs`)** — 5 tests `ManorPlanTests` hors chargement d’assets (déterminisme, 0 chevauchement de pièces/couloirs et respect du cadre sur 200 graines × 3 actes + contrôle PC/mobile, proportions/asymétrie/décalage vertical, trajet du pion, brouillard inchangé) + 6 `ManorMapTests` + stress sur 1 000 graines × 3 actes (3 000 plans, 0 erreur) réussis hors Unity (.NET 10, Roslyn 0 erreur / 0 avertissement sur `RogueLikeGame.UI` et `RogueLikeGame.Tests.EditMode`). Captures `132-plan-acte1` et `132-plan-acte2` ajoutées dans `PrototypeShots.cs` (et contrôle `22b-deplacement` aligné sur la polyligne coudée). À faire par Claude sous Unity : relire, lancer EditMode (dont `SceneLoadsWithoutCompression`) et `PrototypeShots` pour contrôler à l’œil `132-plan-acte1`, `132-plan-acte2`, `22-carte`, `22b-deplacement`, `22c-itineraire`, `23-veto`, `29-double-suite` et `128-acte2-*` en 1280×720, 1920×1080 et mobile.

> **#131 · Arbre d'Auron équilibré · Codex, relu par Claude · Fait (0.56.0)** — `codex/131-arbre-equilibre`. Flamme +25 mana initial (+40 avec Élan), Portée +4 dégâts (+2 avec Néant), Rempart 14 bouclier, Jugement 14 dégâts. Coûts et migration inchangés.
> - Sur les graines 1 à 1 000 en solo Menace 0, témoin 42,6 %, écart maximal en isolé 12,0 → 2,0 points, 16 builds complets 33,4–48,3 % → 44,8–48,8 %. Détail dans `docs/BALANCE.md` et `docs/design/heros-et-progression.md`.
> - Hors Unity (.NET 11, substituts Unity) · 24/24 CampTests, 16/16 LockstepPeerTests et test explicite RunSimulation.AuronTreePowerBounds réussis. À valider par Claude en EditMode et dans la Salle d’armes.

> **#130 · Arbre d'Auron en choix exclusifs · Antigravity, relu par Claude · Fait (0.55.0) — écart 37,5–52 % selon les builds, à resserrer si les joueurs le sentent** — `codex/130-arbre-choix` (proposition 3 de `docs/QA/avis-antigravity-0.47.md`, cohérent avec `docs/design/heros-et-progression.md`).
> - **Moteur et données (`CampProfile.cs`, `Camp.cs`, `RunCombat.cs`, `RunEngine.cs`, `RunBoard.cs`)** — Remplacement des 12 bonus cumulables `Lame/Égide/Voile` (#120) par 4 paliers de choix exclusifs (`HeroTree`, `HeroTreeCatalog`) aux mêmes coûts séquentiels (4, 8, 12, 16 Archives ; 40 Archives au total, réinitialisation gratuite) : Palier 1 Élément (Flamme / Néant vs Céleste de base), Palier 2 Lances (Lances de portée en arrière-ligne / Lances de braise Brûlure 1×2 et −1 ATQ), Palier 3 Garde (Rempart du Domaine bouclier voisins 12 + Provocation 20 tics / Élan tactique +15 mana et Défensif à 10 bouclier), Palier 4 Ultime (Jugement en ligne 12 dégâts + Marque 2 actions en colonne / Lien d’essence 6 dégâts + Objet animé 18 PV / 4 ATQ). Une seule option active par palier (modifiable gratuitement au Domaine, désactivable pour revenir au trait de base). Aucun bonus de PV/ATQ/armure/critique/Lueurs/relance cumulable ; empreintes des modes sans arbre inchangées (`BalanceReport` n’utilise pas l’arbre et garde exactement 426/1 000 victoires solo).
> - **Migration et validation (`CampProfile.cs`, `RunEngine.cs`)** — `CampProfile.CurrentVersion = 4` et `CampProfile.Validate()`. Migration v3 → v4 idempotente sans perte d’Archives : les anciens rangs `Blade/Guard/Veil` débloquent les paliers couverts (au moins le rang maximal acheté) avec l’option 1 sélectionnée par défaut, et tout surplus d’Archives est reversé au portefeuille ; les profils v1/v2 et les sauvegardes de partie en cours avec arbre v3 migrent proprement, les profils invalides sont refusés sans planter.
> - **Interface et captures (`PrototypeCamp.cs`, `Prototype.uss`, `PrototypeShots.cs`, `PrototypeSynergies.cs`, `PrototypeTheme.cs`, `PrototypeRoles.cs`)** — Salle d’armes refondue avec 4 paliers présentant chacun leurs 2 options côte à côte et une phrase claire en français ; option active surlignée (`.primary.treeActive`), changement gratuit entre runs, bandeau du Domaine actualisé, synergies/aperçus alignés sur `PreparedDefinition`. Capture `34c-arbre` dans `PrototypeShots.cs` mise à jour avec contrôles de mise en page (4 paliers, 2 options côte à côte, exclusivité et surlignage actif).
> - **Tests et mesures hors Unity (`CampTests.cs`, `LockstepPeerTests.cs`, `RunSimulation.cs`)** — Compilation Roslyn des 6 assemblies (`Gameplay`, `Data`, `Network`, `UI`, `EditorTools`, `Tests.EditMode`) réussie (0 erreur, 0 avertissement). 139/139 tests hors Unity réussis sous .NET 11 (`CampTests` dont exclusivité, migration v3→v4, coûts 4/8/12/16, bornes de puissance sur les 81 combinaisons, empreintes de base ; `LockstepPeerTests`, `DiscoveryTests`, `RunTests`, `LongRunTests`, `CombatFamiliesTests`, `TerrainTests`). Simulation solo Menace 0 sur 200 graines : base 42,5 % (426/1 000 sur 1 000 graines, identique à #129), options isolées de 34,0 % à 49,0 %, builds complets de 37,5 % à 52,0 %. Documentation mise à jour dans `docs/design/heros-et-progression.md`. À faire par Claude sous Unity : relire, lancer EditMode et `PrototypeShots` (vérifier `34c-arbre`, `34b-campement-ameliore`, `34d-menace` en 1280×720, 1920×1080 et mobile).

> **#129 · Murs R6 et R14 lissés · Codex, relu par Claude · Fait (0.54.0)** — `codex/129-murs-r6-r14`
> - PV et ATQ des vagues R6/R7/R14/R22 à 80/135/95/109 %. Hors Unity sur 1 000 graines par mode, solo 423 → 426 victoires, duo 174 → 159. 41 cas ciblés réussis. Presets et équipe de référence inchangés.
> - Claude, lancer EditMode et BalanceReport (406–446 victoires solo). Comparer R6/R14 et R7/R22, vérifier R15 ordinaire et le report au R17 en duo #126. Voir docs/BALANCE.md.

> **#128 · Carte : Plan du manoir et scènes des salles · Codex, relu par Claude · Fait (0.53.0, + ligature « fi » de la police désactivée)** — `codex/128-plan-manoir`, décision de Woody du 15/12.
> - Plan par étage, brouillard, parcours coudé, quatre scènes Antigravity et script Pillow. Marchand, Repos et Trésor sont illustrés avant confirmation sur le plan. Mystère est aussi illustré dans la rencontre. Moteur et accord #126 inchangés. Voir GDD et CREDITS (déclaration Steam).
> - Roslyn hors Unity et 9 tests .NET réussis (brouillard, placement, empreintes duo, 6 tests ManorMap). Pour Claude, lancer EditMode dont les quatre chargements de textures, puis PrototypeShots en 1280×720 et 1920×1080. Vérifier `22-carte`, `22b-deplacement`, `22c-itineraire`, `23-veto`, `128-acte2-*`, `24-promesse`, `32-pnj` et `29-double-suite`. Contrôler le focus, le défilement, le trajet et l’accord en ligne. Aucune capture produite ici (Unity et jeu exclus).

> **Où on en est (14/12, 16 h 30)** — Livrées aujourd'hui : 0.21.0 (Contres et Pactes), 0.22.0 (PNJ), 0.23.0 (Campement), 0.23.1 (animations de Thierry et Dagslys), 0.24.0 (Campement-hub), 0.24.1 (bouton « À deux · même écran », graine aléatoire). **Codex a atteint sa limite hebdomadaire jusqu'au 19/12 à 15 h 03** : Claude reprend la file lui-même.
> **File de Codex (départ à 17 h 23)** : #099 dette technique (0.24.2), puis #101 lot A, #106 coop en ligne, puis #102 à #105 (lots B à E). Les consignes sont prêtes.
> **Validé par Woody** : le [roster JDR](docs/design/roster-jdr.md) (9 familles, 33 recrues, avec le Labyrinthe) ; les éléments FF et WoW sont repris en ajustant leurs noms ; Unity Gaming Services est lié au projet (Lobby, Relay, Authentication) ; les paquets réseau sont installés.
> **En attente de Woody** : l'accès Discord ; la démo en coop locale ou en ligne ; 5 parties en duo avec de vraies paires.

> **#127 · Lisibilité : clic droit au-dessus de la tête, caméra plus large, police · Antigravity, relu par Claude · Fait (0.52.0)** — `codex/127-lisibilite` depuis 0.51.0 (retours de Woody après le test duo du 15/12).
> - **Bulle de clic droit (`PrototypeUnitBubble.cs`, `PrototypeTheme.cs`, `PrototypeGameController.cs`, `PrototypeCombatView.cs`, `PresentationMath.cs`, `Prototype.uss`)** — Clic droit sur une unité (alliée, partenaire ou ennemie, en préparation comme en combat) ouvre une bulle compacte ancrée au-dessus de la tête (nom, PV/ATQ, famille/élément, capacité en une phrase, effets actifs avec icônes pixel art et terrain occupé) avec bouton « Détails » vers la fiche complète actuelle. Suivi en temps réel en combat (y compris ruées et changements de PV/effets), bascule sous l'unité si la bulle touche le haut de l'écran, fermeture au clic droit ailleurs ou à Échap (sans ouvrir le menu pause), un seul clic droit à la fois. Le clic gauche garde la sélection/déplacement, le survol ne déclenche plus le grand panneau sur les unités du plateau, et la manette/clavier garde l'accès existant à la fiche (`NavigationSubmitEvent`).
> - **Caméra plateau (`PrototypeBoard.cs`, `PrototypeStrikes.cs`, `PrototypeInteraction.cs`, `PresentationMath.cs`)** — Recul PC via `PresentationMath.DesktopBoardScale = 0.87f` (+14,9 % de champ autour du centre du plateau) tout en conservant le décor (`_decor`) et le premier plan (`_foregroundLayer`) plein cadre sans découpe. Aucune case solo ni duo ne chevauche le HUD (boutique, réserve, Prêt, bandeau, frise, rail) en 1280×720.
> - **Police (`Assets/_Project/UI/Fonts/PixelifySans.ttf`)** — Correction du glyphe `C` majuscule (et de `Ç` par composition) dont l'ouverture droite n'était que de 80 unités sur 1 000 et se fermait complètement en gras SDF (confondu avec `O`) : ouverture portée à 261 unités sur la grille exacte de Pixelify Sans (`y = 440` et `y = 179`, identique à `E`), plus ouverture du haut de `G` (`y = 440`). Tables `glyf`, `loca` et sommes de contrôle TrueType recomputées et vérifiées (compatibles avec `gvar` et `PixelifySans.asset` dynamique).
> - **Tests et captures** — `ReadabilityTests.cs` (4 cas : 26 majuscules A–Z toutes distinctes en normal et en gras simulé + ouverture du `C` ≥ 200 unités + somme de contrôle TTF, recul caméra 10–15 % sans chevauchement HUD en solo/duo/combat 720p, placement et bascule sous l'unité de la bulle, extraction en une phrase) et 4 captures ajoutées dans `PrototypeShots.cs` (`03b-bulle-allie`, `03c-bulle-ennemi`, `03d-camera-duo`, `04g-bulle-combat`) + vérification anti-chevauchement des cases sur PC. 2 `.meta` créés (GUID uniques vérifiés). Compilation Roslyn hors Unity de `RogueLikeGame.UI` et `RogueLikeGame.Tests.EditMode` réussie (0 erreur, 0 avertissement) et 24/24 tests réussis sous .NET 11 (`ReadabilityTests`, `PresentationMathTests`, `ManorSceneTests`). À faire par Claude sous Unity : lancer EditMode et PlayMode (`PrototypeSceneTests`), produire et vérifier à l'œil `03b-bulle-allie`, `03c-bulle-ennemi`, `03d-camera-duo`, `04g-bulle-combat`, `03-placement`, `04-combat` et les libellés avec « C » majuscule en 1280×720 et 1920×1080.

> **#126 · Duo : 5 unités, vitesse, Passer et chemin d'un commun accord · Codex, relu par Claude · Fait (0.51.0)** — `codex/126-duo-accord` depuis 0.50.0.
> - **Gameplay et équilibre** — Quatre recrues et le héros par joueur. Entretien inchangé. PV duo hors boss ajustés dès l’acte 2 après simulation sur 1 000 graines (174 victoires contre 186 avant #126, voir `docs/BALANCE.md`).
> - **Réseau et interface** — Protocole 3. Vitesse minimale et deux accords révocables pour Passer via messages de lecture liés à la position du journal. À chaque bifurcation en ligne, deux confirmations identiques par `ChooseDoor` avant Prêt, sans veto. Départage local conservé.
> - **Vérifications** — Compilation Roslyn hors Unity réussie avec avertissements CS1701 (.NET 10/11). 48 cas ciblés réussis sous .NET avec substituts Unity, dont `LockstepPeerTests`, `LongRunTests`, entretien, déterminisme et campagnes solo/duo. Claude doit relire et lancer EditMode sous Unity. À deux PC de même version, vérifier les libellés, les clics rapprochés avec latence, le désaccord puis l’accord sur la carte, le marchand, la reconnexion et les sommes de contrôle.

> **#125 · Dévoilement progressif · Antigravity, relu par Claude · Fait (0.50.0)** — Option moteur « Découverte », case à cocher dans le Portail / Options et bandeaux « Nouveau » mémorisés sur `codex/125-devoilement`.
> - **Moteur (`Gameplay`)** — `RunState.Discovery` (désactivé par défaut, ignoré hors solo / Menace 0 / sans Contres), `RunEngine.Create(..., bool discovery = false)`, `RunEngine.DiscoveryFamilies` (`terre`, `celeste`, `neant`, `gobelins`), `RunEngine.IsDiscoveryUnit`, `RunEngine.IsDiscoveryAct`, `RunEngine.ShopPool`, `TerrainCell.DiscoveryTerrains` (`Altar`, `Spring`), filtrage déterministe en entiers de la boutique (`RunEngine.Rotate`/`Fill`/`Draw` et `Mysteries.Recruit`) et des terrains (`RunCombat.TerrainFor` / `TerrainCell.Draw`) pendant l'Acte 1 (rounds 1–7), puis retour exact à la rotation et aux terrains normaux dès l'Acte 2 (round 8+). Empreintes de catalogue et de combat inchangées quand Découverte est désactivée.
> - **Profil et interface (`UI`)** — `DiscoveryTopic` et champs rétrocompatibles `CampProfile.DiscoveryDisabled` / `SeenTopicsMask` (`UseDiscovery`, `HasSeen`, `MarkSeen`) : activation automatique en solo pour les 2 premières runs à Menace 0, toujours désactivée en duo et sur la graine du jour. Case à cocher `Toggle` ajoutée dans l'écran de Menace (`PrototypeCamp.cs`) et dans les Options en partie (`PrototypeTheme.cs`). `DiscoveryBanners.cs`, `PrototypeDiscovery.cs` et `Prototype.uss` : bandeau « Nouveau » court avec explication en français (Combinaison d'éléments, Case de terrain, Effet sur la durée, Ultime), file d'attente anti-collision et persistance dans le profil. 3 `.meta` créés (GUID uniques vérifiés). Documentation ajoutée dans `docs/GDD.md` (§3.4).
> - **Tests et captures** — `DiscoveryTests.cs` (7 cas : mode désactivé identique à la référence, Acte 1 limité à 4 familles et 2 terrains, retour à la normale en Acte 2 + sauvegarde/vente, règles profil/duo/Menace, bandeaux affichés une seule fois et persistés, détection en préparation et combat) et capture `02m-nouveau-bandeau` dans `PrototypeShots.cs` avec vérifications de mise en page. Compilation Roslyn hors Unity des 6 assemblies (`Gameplay`, `Data`, `Network`, `UI`, `EditorTools`, `Tests.EditMode`) réussie (0 erreur, 0 avertissement) et 109/109 tests hors Unity réussis sous .NET 10 (`DiscoveryTests`, `CampTests`, `TerrainTests`, `LongRunTests`, `ManorMapTests`, `PrototypePresentationTests`, `RunSimulation`, `RunTests`). À faire par Claude sous Unity : lancer la suite EditMode, produire et contrôler à l'œil `02m-nouveau-bandeau` et `34d-menace` (720p, 1080p et mobile).

> **#124 · Icônes et marche d'Auron · Antigravity, relu par Claude · Fait (0.49.0)** — Intégration sur `codex/124-icones-marche` des deux planches Antigravity (`docs/sources/art/antigravity/icones-effets-terrain.png` et `auron-marche-4dir.png`), découpées et détourées du magenta `#FF00FF` par `docs/sources/art/antigravity/decouper_planches.py`.
> - **Assets et `.meta`** — 11 icônes d'effets durables 32×32 dans `Assets/_Project/Art/UI/Resources/Manor/Effects/` (`FrostWard` réutilise `freeze` avec teinte atténuée), 7 icônes de terrain 64×64 dans `Assets/_Project/Art/UI/Resources/Manor/Terrain/`, et 16 images de marche d'Auron 80×72 (ancre pieds `(40, 71)`, échelle alignée sur `auron_0.png`) dans `Assets/_Project/Art/Decor/Domaine/Resources/Domaine/Auron/`. 37 `.meta` créés (Point filter, sans compression, sans mipmaps, GUID uniques vérifiés). `docs/CREDITS.md` mis à jour (contenu généré par IA via Antigravity à déclarer sur Steam).
> - **Interface et Domaine** — `PrototypeGlyphs.cs` (chemins, cache et chargement avec repli sur les anciens glyphes si une icône manque), `PrototypeCombatView.cs` (icônes 16×16 + compteur au-dessus des unités), `PrototypeBoard.cs` (icônes 30×30 sur les cases de terrain du plateau), `PrototypeTheme.cs` et `CombatReplay.cs` (icônes dans les fiches d'unités, infobulles de terrain et lignes d'effets du journal), `PrototypeCamp.cs`, `DomainPaths.cs` et `Prototype.uss` (marche d'Auron 4 directions à 8 images/s, pose neutre à l'arrêt, pas synchronisés, arrêt devant la forge décalé hors enclume à `(446, 760)`, libellé « Entrer » contrasté et masqué quand un tiroir est ouvert).
> - **Tests et captures** — `PrototypeSpriteTests.cs` (`EveryLastingEffectAndTerrainKindHasLoadablePixelArtIcon`, `AuronWalkHasSixteenUniformPixelArtFrames`), `DomainPathsTests.cs` (`ForgeDoorStandsClearOfTheAnvil`), `PrototypeShots.cs` (`04f-effets` pour les icônes d'effets en combat, `34e-domaine-marche` pour Auron en marche devant la forge avec libellé « Entrer »). Compilation Roslyn hors Unity de `RogueLikeGame.UI` et `RogueLikeGame.Tests.EditMode` réussie (0 erreur, 0 avertissement) et 9/9 tests hors Unity réussis sous .NET 10. À faire par Claude sous Unity : lancer la suite EditMode, produire et contrôler à l'œil `04f-effets`, `31b-terrain`, `03-placement`, `04-combat`, `04-journal`, `34a`, `34b`, `34-campement` et `34e-domaine-marche`.

> **#123 · Sound design (audit 0.47) · Antigravity, relu par Claude · Fait (0.48.0)** — Plan de [audit-son-0.47.md](docs/QA/audit-son-0.47.md) appliqué sur `codex/123-son` : les 10 changements P1 et 12 P2 (P2-11 à P2-23, hors remplacements de timbres P2-14 reportés après écoute de Woody).
> - **Assets** — 36 nouveaux `.ogg` Kenney CC0 copiés depuis `.forge/audio-dl/` et normalisés (gain linéaire, crête ≤ -1 dBFS, Vorbis q6) dans `Assets/_Project/Audio/SFX/Kenney/` (134 fichiers au total), plus remplacements coupés de `shop_buy_01.ogg` et `shop_reroll_01.ogg` ; musiques `Audio/Music/` intactes. `docs/AUDIO.md` et `docs/CREDITS.md` mis à jour.
> - **Code** — `Sound.cs` (+13 sons banque avant `Preparation`, +10 variantes après `FamilyTier`), `PrototypeSoundBank.cs`, `PrototypeAudioGenerator.cs` (`Stale()` vérifie la taille et toutes les prises, prises 1–3 d'acte préservées), `PrototypeSynth.cs` (+13 patchs de secours), `PrototypeAudio.cs` (`Spec`, `Variation`, `EffectCue`, `ComboPitch`, `Layers`, `CommandCue`, `ResultCues`, `ThemeTrimDb`, `CueGate`, ducking non cumulatif, file datée, `PartnerSound`) et branchements UI (`PrototypeGameController`, `PrototypeInteraction`, `PrototypeFusion`, `PrototypeRelics`, `PrototypeMap`, `PrototypeMystery`, `PrototypeCombatView`, `PrototypeCamp`, `PrototypeOnline`, `PrototypeTheme`).
> - **Tests et suite Claude** — `PrototypeAudioTests.cs` mis à jour (147 prises de synthèse, chaque `CombatEventType`, chaque `CommandKind`, chaque `Sound` dans `Spec`, `EffectCue`, `CueGate`, `ComboPitch`, `ResultCues`, `ThemeTrimDb`). Compilation C# hors Unity de `Scripts/UI`, `PrototypeAudioGenerator`, `PrototypeSynth` et `PrototypeAudioTests` réussie (0 erreur) et 29/29 cas `PrototypeAudioTests` réussis sous .NET. À faire par Claude sous Unity : ouvrir l'éditeur pour générer les `.meta` des nouveaux `.ogg` et régénérer la banque (`PrototypeAudioGenerator.Generate`), lancer EditMode, ajouter le `Compressor` en fin de `Master` dans `Prototype.mixer` (audit §3.2), puis séance d'écoute avec Woody (dont décision P2-14).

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
| #140 | Animations de Fab, Lysanne et Yunnah (repos, attaque, coup, mort, Ultime) ; marche du Domaine +55 % ; portraits du Portail à hauteur égale | Antigravity (art), Claude · Fait (0.65.0) |
| #141 | Marche 4 directions de Fab dans le Domaine (profil redessiné sans rotation) ; animations de combat de Peikko et Dorchadas ; tout héros avec une planche Domaine/<id>/ marche | Antigravity (art), Claude · Fait (0.66.0) |
| #142 | Animations de combat des recrues, paquet 1 : Raider Brok, Crocs-de-Suie, L'Invité, Tavernier | Antigravity (art), Claude · Fait (0.67.0) |
| #143 | Animations de combat des recrues, paquet 2 : Elena, Miguel, Haraald (Toltaak reporté : quota d'images Antigravity épuisé) | Antigravity (art), Claude · Fait (0.68.0) |
| #144 | Kit du premier playtest Windows et feuille de route vers la démo Steam | Codex, relu par Claude · Fait |

18/12 · codex/195-hex · Combat phase 2, lot 1. Gameplay, UI, Network, Tests/EditMode, docs/DECISIONS.md, docs/BALANCE.md et [étude complétée](docs/design/combat-phase-2.md). Grilles 6×5 et 8×6, BFS entier, projection des sièges, portée et journal UnitMoved, terrains figés. Coop 17, sauvegarde 15. Les parties v14 migrent hors combat.

798/798 EditMode hors Unity, dont préfixe et retenue. RunSimulation M0–M5, 1 000 graines par mode et niveau, profil complet. Bonus ennemi R22 permanent, soutien solo dès R8 et renfort sur revanche R22. Quatre passages ciblés hors écran sur copie du lecteur Windows, sorties 0. Builds/verify195/Captures195.zip contient 32 PNG solo et duo, PC et HUD mobile à 720p et 1080p. Aucun pixel masqué entre sprites sur les poses de repos contrôlées. Appareil mobile et Relay réel non testés.

Pour l’intégration, inclure docs/design/combat-phase-2.md dans le commit. Le bac à sable a bloqué git add et la demande d’autorisation a échoué. Les approximations du lot 1 sont listées au début de l’étude.

#195 · Codex · relu par Claude · Fait (1.13.0)

18/12 · codex/196-grille · Grille retirée en combat, résultat sans grille. Terrain, placement et simulation inchangés. Les autoshots 195-* rejettent le dessin de grille et les surbrillances (échec confirmé sur l’ancien rendu).

798/798 EditMode hors Unity. 4 passages Windows réussis en 720p et 1080p, HUD PC et mobile simulé. 32 captures solo/duo au repos, en avance, au contact et au tir, plus placement, victoire et défaite. Aperçu dans Builds/verify196/apercu.png.

#196 · Codex · relu par Claude · Fait (1.14.0)

18/12 · codex/197-contact · Scripts/UI et Tests/EditMode. Contact sur les boîtes opaques des poses de portée 1 sur hexagones voisins, garde, partage de l’approche en duel, encerclement, recul, étincelle et micro-arrêt. Synchronisation sur les marqueurs release/burst, jauges et profondeur solidaires des sprites. Simulation, empreintes, réseau et équilibrage inchangés.

799/799 EditMode hors Unity. Quatre parcours complets sur copie du lecteur Windows hors écran, sorties 0. Dans Builds/verify197/shots{1280,1920}[-mobileHud], voir 197-duel, 197-encerclement, 197-mort, 197-duo et 197-contact.txt. Sur les 28 mesures attaquant/cible, écart maximal 3,27 px, aucun chevauchement. Contrôle séparé des attaquants entre eux à 25 %. À revoir en mêlée dense à 4×. HUD mobile simulé, aucun appareil physique ni Relay distant testé.

#197 · Codex · relu par Claude · Fait (1.15.0)

18/12 · codex/198-hex-competences · [Lot 2 hex](docs/design/combat-phase-2.md) et [équilibrage](docs/BALANCE.md). Gameplay, données, générateur, UI, EditMode et docs. Rangs physiques, six voisins, ligne, arc, mouvements forcés, invocations et terrain contesté. À relire en particulier les échanges en duo et les paliers de rune. Protocole 17 inchangé, utiliser la même révision des deux côtés.

853/853 EditMode hors Unity. Panel de 12 000 parties M0–M5 reproduit à l’identique, quatre bornes respectées. Renfort allié sur la revanche R22, ennemis inchangés. Quatre parcours Windows hors écran réussis dans Builds/verify198/lot2-{1280,1920}[-mobileHud], dont 198-conquete et 198-poussee. HUD mobile simulé, aucun appareil physique ni Relay distant testé.

Suite #198 · PrototypeCombatTests complète désormais la base sérialisée avec PrototypeManor.WithLongEntries comme le jeu, puis libère les objets temporaires. Assertions inchangées. L’exécuteur local (Builds/stub159.cs, ignoré par Git) suit les GUID de GameDatabase.asset via les .meta pour sélectionner les entrées initiales. Il génère encore les définitions en mémoire. Les trois échecs Unity ont été reproduits avant correction (850/853), puis 853/853 réussis. Compilation de la classe avec les assemblies Unity réussie. EditMode à revalider dans Unity, arrêt avant les tests faute de connexion au serveur UPM local (Builds/verify198/EditMode.log).

#198 · Codex · relu par Claude · Fait (1.16.0)

18/12 · codex/199-ia-tuto · [Lot 3](docs/design/combat-phase-2.md) · Gameplay/Combat, Run/Rival, UI, Tests/EditMode. Placement selon les portées et la dalle, correction des allers-retours de Haraald en duo R22 (graine 101), leçons et infobulles. Revoir les départages au centre et les deux empreintes mises à jour dans RivalTests.

12 000 parties M0–M5, 169 651 combats. M0 à 53,1 % solo et 52,2 % duo après renfort allié sur la revanche finale. [Mesures et limites](docs/BALANCE.md). 857/857 EditMode hors Unity, dont 512 graines de progression. Base du Manoir lue depuis les .asset selon leurs GUID puis complétée par WithLongEntries. Sept empreintes du Manoir inchangées. Compilation EditMode avec les références Unity réussie. Exécution dans l’éditeur, tactile physique et réseau réel à confirmer selon le [plan QA](docs/QA/plans/199-combat-hexagonal.md).

Quatre autoshots complets hors écran sur copie du lecteur Windows, sorties 0. Contrôles #196 et #197 verts, 28 contacts sans chevauchement. Captures 199-tutoriel-rangs et 199-tutoriel-apercu dans Builds/verify199/lot3-{1280,1920}[-mobileHud].

#199 · Codex · relu par Claude · Fait (1.17.0)

18/12 · codex/200-barres · Lot 4, Maquette 1, Q6–Q8. Scripts/UI et Tests/EditMode. Plaques tactiques, PV et bouclier, mana et action, altérations, inspection, boss épinglé, placement après contact #197 et option locale des PV désactivée par défaut. Simulation inchangée.

862/862 EditMode hors éditeur, base .asset par GUID puis WithLongEntries. Compilation UI et EditMode avec références Unity réussie. Quatre autoshots complets hors écran sur copie du lecteur Windows, sorties 0. 900 captures dont les 884 précédentes et 16 nouvelles dans Builds/verify200/lot4-{1280,1920}[-mobileHud]. Aucun chevauchement stationnaire de plaques mesuré en solo et duo 10v10 ni face au boss. 200-boss utilise six effets et un bouclier sur la projection du journal. 200-survol active les chiffres. À confirmer dans Unity et sur écran tactile physique.

#200 · Codex · relu par Claude · Fait (1.18.0)

> #201 · Claude + Codex · relu · Fait (1.19.0) — Animations de combat, paquet 1 (lot 5) : squelette guerrier, petit slime, rats, pion (idle, attaque, coup reçu, mort, ultime).
>
> #201 · Codex · relu par Claude · Fait (1.19.0) — Scripts/UI (PrototypePortraits, PresentationMath) et Tests/EditMode. Gabarit du sprite fixe et rapport des hauteurs opaques au premier repos. Échelle constante en combat. En préparation, les pièces à hauteur imposée restent entre le corps d’Aurun et leur plafond. Pion de 47 px au repos, cycle de 46 à 51 px. Contrôles inchangés.
>
> 868/868 EditMode hors éditeur, base .asset par GUID puis WithLongEntries. Compilation UI et tests avec références Unity réussie. Quatre autoshots complets hors écran sur copie du lecteur Windows, sorties 0. Builds/verify201/validated{1280,1920}[-mobileHud], 1 064 captures. Contrôle 182-plateau répété sur 150 trames mobiles à 720p. Repos, attaque et mort des quatre ennemis vus dans Builds/verify201/visual1920. Surveiller 198-poussee sur mobile, masquage de Nalthevos légèrement supérieur au seuil sur des essais intermédiaires. Pas de test sur téléphone physique.

> #202 · Claude · relu · Fait (1.20.0) — Animations de combat, paquet 2 (lot 5) : tour, majordome, araignée des tombes, veilleur.

> #203 · Claude · relu · Fait (1.21.0) — Animations de combat, paquet 3 (lot 5) : rejeton, objet animé, esprit des marées.

## Plan issu du rapport QA d'Antigravity sur la 1.20 (docs/QA/qa-antigravity-1.20.md), validé par Woody le 19/12
> #205 · Codex · À faire — Impacts : écrasement/étirement à l'impact gradué par palier (crit plus fort), chiffres flottants vivants (crit doré, soin vert, bouclier, DoT, anti-empilement), traînée de dégâts nerveuse et micro-retours sur les plaques (bouclier cassé, mana pleine), ombres douces au sol sous chaque unité (QA game feel 3, 4, 5, 9).
> #206 · Codex · À faire — Mise en scène : vrais effets de compétences à la place des traits/bulles grises (Painter2D), Ultime non bloquante (aura au sol, vignette légère, plus de gros bandeau noir), morts et passage en phase 2 des boss spectaculaires, retours de terrain conquis / poussées / passifs (QA game feel 2, 6, 7, 8).
> #207 · Claude · À faire — Cycles de marche dessinés pour les ~20 mêlées les plus vues (auron, fab, thierry, brok, haraald, invite, tavernier, kobold, tronc, elena, guerrier, slime, goule…) (QA game feel 1).
> #208 · Claude · À faire — Derniers kits d'animation (fou, grimoire, feu-follet, heraut, tourelle-feu, tourelle-poison), correction des 3 images « hit » cassées (invite, kobold, orsolf), pose de victoire courte (QA game feel 10).
> #209 · Codex · À faire — Finitions d'interface : bandeaux d'annonce qui masquent HUD/boss/bilan (P1), icône de famille manquante « ? » et barres de défilement blanches (P5), textes et chevauchements Domaine / Plan du manoir / bilan / accords (P6), préparation duo tassée et banc vide ouvert (P8), tutoriel et boutons boutique (P9), artefacts de combat (P10).
> #210 · Codex · À faire — Hiérarchie des tailles : mini-boss (chandelier-mère, Orélie) et Orsolf plus imposants, Ysold ramenée à l'échelle élite, veilleur et gargouille agrandis, tourelles à ~75 % de Peikko ; arbitrer avec la règle « jamais plus petit qu'Aurun » (#192) pour les pièces d'échecs (QA art priorité 2).
> #211 · Woody · En attente — Harmonisation du style visuel (deux écoles : pixel fin sombre des épiques/légendaires JDR vs chibi à gros contours des recrues ; proportions des 7 héros ; pièces d'échecs hors style). Décision artistique de Woody avant tout travail (QA art priorités 1 et 3).
> #212 · Codex · relu par Claude · Fait (1.24.0) — Mode « joueur automatique » : une IA simple joue des expéditions complètes (boutique, placement, combats, événements, boss) avec journal détaillé et captures à chaque manche ; Antigravity analyse chaque livraison, plusieurs parties par version, et propose de nouvelles tâches (boucle QA itérative demandée par Woody).
> Pilote solo et duo local, profil isolé, journal JSONL, bilans et PNG. Voir Tests/Autoplay.ps1 et docs/QA/autoplay.md. 876/876 EditMode hors éditeur, compilation UI sur références du lecteur Windows, 4 autoshots hors écran réussis (960 PNG). Solo à 4× terminé en défaite M17 sur une première version. Sur copie à horloge accélérée, index solo 17/18 validé et duo 19 victorieux M22, 13 combats avec captures milieu et fin, choix et résultats reproduits. Assertions de position des sprites observées avec le pas de temps forcé. Revalider sur build Unity de livraison.
> #213 · Codex (balance-designer) · À faire — Étudier les points de design et d'équilibrage soulevés en section 4 du rapport QA 1.20 et proposer des corrections chiffrées.

> #204 · Codex · relu par Claude · Fait (1.22.0)
>
> 19/12 · codex/204-fluidite · Scripts/UI et Tests/EditMode. Projection des trois salles en préparation et combat, horizon remonté et premier plan élargi pour dégager les chandeliers. Trajectoires lissées par distance, marche procédurale (aucune planche walk présente), évitement, miroir et respiration. QA P2/P3/P4/P7. Simulation, données, réseau et équilibrage inchangés.
>
> 871/871 EditMode hors éditeur sur les données du projet. Lecteur Windows local hors écran, UI recompilée avec assertions. Quatre parcours complets, sorties 0. Builds/verify204/validated1280 et validated1920, puis variantes -mobileHud. Captures 204-arene-haut et 204-marche-1 à 4. Pieds contrôlés dans les six configurations. Thierry à 1× sur 0,5 s à 60 i/s, aucun palier, maximum 3,34/5,00 px sur PC et 3,83/5,75 px avec HUD mobile. À apprécier en jeu sur appareil réel, notamment les croisements en duo et la retenue en ligne.
> #215 · Woody · En attente — Repenser les arrière-plans des salles pour l arène hexagonale (sol dégagé et lisible, perspective cohérente) : décision artistique de Woody avant production.

> #214 · Codex · relu par Claude · Fait (1.23.0)
>
> 19/12 · codex/214-terrains · Scripts/UI, UI/Prototype.uss et Tests/EditMode. Les sept textures -sol existantes sont projetées sous les unités avec masque radial, teinte, animation par type et onde de 0,42 s à l’arrivée. Icônes réservées aux infobulles et fiches, effets rappelés dans le journal. Simulation et assets inchangés.
>
> 872/872 tests EditMode hors éditeur sur les données du projet. Le contrôle Unity de chargement des sprites reste à lancer dans l’éditeur. Lecteur Windows local hors écran, UI recompilée avec assertions. Quatre parcours terminés avec code 0, contrôles #196, #197, #200 et #204 verts, aucun arrêt sur les 30 intervalles mesurés. Les 16 captures 214-* sont dans Builds/verify214/final1280 et final1920 et leurs variantes -mobileHud. HUD mobile simulé sur PC.
