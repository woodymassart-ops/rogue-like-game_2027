# État du jeu 0.33 — analyse globale (15/12/2026)

Demandée par Woody. Dix agents (game design, équilibrage, interface, direction artistique, narration, audio, QA, réseau, marketing, production) ont relu le code, les documents et les 62 captures de la 0.33.0, en lecture seule. Comparaison avec [l'analyse 0.23](etat-du-jeu-0.23.md).

## 1. Ce qui marche bien

- **Le contenu a explosé dans le bon sens** : 10 → 33 recrues tirées des JDR, 9 familles, vrais sprites de toute l'équipe avec un style commun (contour épais, proportions trapues, couleur d'identité). Les recolorations de la 0.23 ont disparu.
- **Le ton et l'univers** : répliques courtes et drôles, univers des JDR repris sans emprunt, vocabulaire fixe (lueurs, Voile, étal, Éveil). Les règles de famille ont des noms qui se retiennent.
- **Décors et lieux** : salon prune, crypte verte, carte sur parchemin très lisible ; le Campement est devenu un vrai lieu (la plus belle image du jeu).
- **Technique solide** : moteur entièrement déterministe en entiers, 410 tests, 62 + 62 captures à chaque version, coop en ligne bien architecturée (somme de contrôle sur tout l'état, rejeu, roster tournant sans risque de désynchronisation).
- **Rythme** : dix versions depuis la 0.23, toutes testées.

## 2. Ce qui ne va pas (consensus des agents)

| # | Problème | Vu par | Gravité |
|---|---|---|---|
| 1 | **Aucun playtest humain depuis la 0.23**, et la coop en ligne jamais jouée à deux PC. On ajoute du contenu sans savoir si c'est fun. | Production, QA, Réseau, Marketing | Haute |
| 2 | **En ligne, l'hôte peut rester bloqué** si l'allié part pendant un Éveil, une relique ou un vote ; et le jeu **se met en pause quand on change de fenêtre** (alt-tab vers Discord pour envoyer le code). | Réseau, QA | Haute (bloquant pour le test en ligne) |
| 3 | **Les combinaisons ne se voient pas** : ni en préparation (aucune info « combine avec »), ni vraiment en combat (pas de bandeau d'Ultime, Assistance surtout dans le journal), ni à l'oreille (même son que l'Ultime). Le nom s'affiche parfois sans effet si toutes les cibles sont protégées. | Game design, Interface, Audio, QA | Haute |
| 4 | **Aurun pèse trop** : toujours sur le plateau et Céleste, il compte pour le Halo et sert de partenaire permanent d'Éclipse (Néant) et d'Aurore (Flamme). Toutes les recrues Néant et Flamme ont leur +50 % à coup sûr. | Équilibrage | Haute |
| 5 | **Des compétences annoncées ne font rien** : 7 Défensifs vides à ★ (Thierry, Ignaf, Haraald, Nox, Dorchadas, Crocs, Miguel) et l'Ultime de Brikk. Simple Paul et le Canon chargent leur Ultime trop lentement (120 de mana). | Équilibrage | Moyenne |
| 6 | **Familles peu lisibles et peu profondes** : 7 familles partagent la même icône, la fiche ne dit pas à quelle famille appartient une recrue, la plupart n'ont qu'un palier à 2 membres avec des effets faibles. | Game design, Équilibrage | Moyenne |
| 7 | **La défaite n'explique toujours rien** (priorité n°2 de la 0.23, non traitée). | Interface, Production | Moyenne |
| 8 | **Police** : le C majuscule ressemble à un O (« Oarte », « Orypte ») et la ligature « fi » est cassée (« Tenir le Al »). | Direction artistique, Narration | Moyenne (partout à l'écran) |
| 9 | **Sprites qui se chevauchent en combat** (boss, unités empilées) ; pas de palette commune entre les deux générateurs d'images. | Direction artistique | Moyenne |
| 10 | **Pas d'histoire racontée en jeu** (pas de prologue, pas de fin écrite) ; tu/vous mélangés ; beaucoup de texte en dur hors de la table de traduction. | Narration | Moyenne |
| 11 | **Documents de référence périmés** : GDD, BALANCE, ART, NARRATIVE, AUDIO, PLANNING ; statuts incohérents dans TASKS.md. | Tous | Basse (mais freine tout le monde) |
| 12 | Campement muet, pas de son de famille ; pas de nom de jeu ni de pitch ; IA non déclarée pour les sprites dans CREDITS.md. | Audio, Marketing | Basse |

## 3. Plan proposé, par lots

**Lot 1 — Prêt pour le test en ligne (petit, priorité absolue)**
- Jeu actif en arrière-plan ; Éveil, relique et votes choisis automatiquement pour l'allié absent ; test de non-régression.
- Puis **session à deux PC** avec Woody et un ami : 2 à 3 parties, une coupure volontaire, alt-tab pendant l'attente.

**Lot 2 — Rendre visibles les combinaisons et les familles (moyen)**
- Bandeau d'Ultime en combat avec « Assistance de X · +50 % » ; son propre pour l'Assistance et pour un palier de famille.
- Ne pas annoncer une combinaison sans effet.
- En préparation : une icône par famille, les familles sur la fiche, une info-bulle « combine avec ».

**Lot 3 — Équilibrage (moyen)**
- Retirer Aurun du Halo et des partenaires de combinaison (à valider par Woody : ça touche son idée Dorchadas + Aurun).
- Coder les 8 compétences vides, mana de Simple Paul et du Canon à 90, renforcer Crocs et Ignaf.
- Simulations sur 1 000 graines par recrue, famille et combinaison (Codex), puis BALANCE.md à jour.

**Lot 4 — Finitions visibles (petit à moyen)**
- Police (C et « fi »), Aurun hors du feu de camp, bilan de défaite avec un fait décisif.

**Ensuite** : prologue et fin écrite, règle tu/vous, deuxième palier pour les familles, coûts 4 et 5, guide de style et palette commune, documents de référence et PLANNING à jour, nom du jeu et pitch.

## 4. Questions pour Woody
1. Par quel lot commencer ? (Recommandation : lot 1, puis le test à deux PC.)
2. Aurun doit-il compter pour les combinaisons et le Halo ? (Recommandation : non pour le Halo ; pour les combinaisons, soit non, soit seulement quand c'est Aurun qui lance son Ultime.)
