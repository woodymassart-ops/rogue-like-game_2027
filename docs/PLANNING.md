# PLANNING — Jalons, chemin critique, risques

Tenu par l'agent `producer`. Première version : 2026-12-11 (tâche #014).
Pas de dates : l'équipe avance au rythme de Woody. Tailles relatives : **S** (quelques tâches, une session), **M** (une à deux dizaines de tâches), **L** (plusieurs dizaines de tâches, plusieurs cycles de playtest).
Le GDD n'existe pas encore : les quantités ci-dessous sont des **cibles provisoires**, à confirmer par le `game-designer` après #011.

## Vue d'ensemble
| # | Jalon | Taille | Prérequis | Question à laquelle il répond |
|---|---|---|---|---|
| 0 | Fondations (fait) | S | — | L'outillage tourne-t-il ? (Unity, git, asmdef, tests, Codex) |
| 1 | Prototype solo | M | GDD v1 | Le cœur du jeu est-il amusant ? |
| 2 | Tranche verticale | L | Prototype validé par Woody | Le jeu final ressemblera-t-il à ça ? |
| 3 | Alpha coop | M | Tranche verticale | La coop marche-t-elle sans désynchronisation, et apporte-t-elle du fun ? |
| 4 | Démo publique | M | Alpha coop | Des inconnus veulent-ils y jouer ? |
| 5 | Sortie PC | L | Démo + retours | Le jeu est-il complet et stable ? |
| 6 | Portage mobile | M | Sortie PC | Le jeu se joue-t-il bien au doigt sur Android puis iOS ? |

## 1. Prototype solo — M
**Objectif** : prouver que la boucle boutique → placement → combat auto → résultat est amusante, avec des graphismes provisoires.
**Contenu**
- Moteur de combat au tour par tour en C# pur, déterministe ; générateur aléatoire maison.
- Boutique (achat, vente, relance), économie de base, placement sur le plateau.
- **8 à 10 unités**, **2 synergies**, **0 à 3 objets** ; **5 à 7 rounds** contre des vagues ennemies fixes ; victoire ou défaite en fin de run.
- UI fonctionnelle minimale (PC, souris) ; formes ou pack d'assets gratuit en guise d'art. Pas de son, pas de méta-progression, pas de coop.
**Terminé quand**
- [ ] Une run complète se joue dans l'éditeur, du premier achat à l'écran de fin, sans erreur dans la console.
- [ ] Même graine + mêmes actions ⇒ même résultat, vérifié par un test EditMode (#022, #028).
- [ ] Tous les tests EditMode et PlayMode passent ; aucune référence moteur dans `Gameplay` (test d'architecture).
- [ ] Une unité se crée sans code (ScriptableObject seulement).
- [ ] Woody a joué au moins 3 runs et donné un verdict écrit : **on continue / on ajuste / on pivote**.
**Rôles** : game-designer, gameplay-programmer, balance-designer, ui-developer, Codex (données, tests), qa-tester, Claude Code (scène).
**Tâches rattachées** : #010, #011, #020, #021, #022, #023, #026, #028 ; #024 en version légère.

## 2. Tranche verticale — L
**Objectif** : une portion courte du jeu au niveau de qualité final (art, son, UI, ressenti).
**Contenu**
- Direction artistique validée, art définitif pour tout le contenu de la tranche ; animations d'attaque et de mort, VFX de base.
- **16 à 20 unités**, **4 à 6 synergies**, **8 à 12 objets**, **1 boss** ; une run complète de **10 à 15 rounds**.
- Son : musique de boutique et de combat, un son par action ; univers et textes courts en place.
- UI PC finale (infobulles, lisibilité du combat) ; outil d'équilibrage par simulation (#024) ; build Windows en une commande (#027).
**Terminé quand**
- [ ] Une build Windows se produit en une commande, tests compris, et se lance hors de l'éditeur.
- [ ] Aucun sprite provisoire visible ; l'`art-director` valide la cohérence.
- [ ] Le simulateur joue 1 000 runs sans erreur et ne montre aucune stratégie gagnante à plus de X % (seuil fixé par le `balance-designer`).
- [ ] Playtest QA écrit (`docs/QA/`) sans bug bloquant ; Woody juge la tranche « montrable ».
**Rôles** : art-director, technical-artist, audio-designer, narrative-designer, balance-designer, ui-developer, Codex (outils, build).
**Tâches rattachées** : #012, #015, #016, #017, #024, #027.

## 3. Alpha coop — M
**Objectif** : deux joueurs en ligne finissent une run ensemble sans désynchronisation.
**Contenu** : solution réseau choisie (#025) ; échange des commandes joueurs + simulation déterministe locale ; lobby minimal (créer, rejoindre par code) ; détection de désynchronisation (somme de contrôle de l'état à chaque round) ; reconnexion simple ; règles coop du GDD.
**Terminé quand**
- [ ] 10 runs coop complètes entre deux PC, zéro désynchronisation détectée.
- [ ] Test automatisé : la même liste de commandes rejouée donne la même somme de contrôle.
- [ ] Une déconnexion n'empêche pas le joueur restant de finir ou de quitter proprement.
- [ ] Woody et un second joueur jugent la coop plus amusante que le solo.
**Rôles** : network-programmer, gameplay-programmer, game-designer, qa-tester, Codex (tests).
**Tâches rattachées** : #025.

## 4. Démo publique — M
**Objectif** : une démo PC gratuite qui donne envie et récolte des retours (et des listes de souhaits).
**Contenu** : 20 à 40 minutes de jeu (la tranche verticale + coop) ; tutoriel ou premières runs guidées ; options (son, résolution, langue) ; page boutique, bande-annonce, captures ; canal de retours.
**Terminé quand**
- [ ] Build signée et publiée sur la plateforme choisie ; installation propre sur un PC tiers.
- [ ] Zéro bug bloquant connu ; plan de test QA passé en entier.
- [ ] Un joueur qui ne connaît pas le jeu finit une run sans aide.
- [ ] Page boutique et pitch (#018) en ligne.
**Rôles** : marketing-community, qa-tester, Codex (build), ui-developer, narrative-designer.
**Tâches rattachées** : #018.

## 5. Sortie PC — L
**Objectif** : la version 1.0 Windows, complète et stable.
**Contenu** : **40 à 60 unités**, **8 à 10 synergies**, **25 à 40 objets**, 3 à 5 boss ; méta-progression légère ; sauvegarde ; succès ; localisation FR + EN au minimum ; correctifs des retours de la démo.
**Terminé quand** : zéro bug bloquant ou majeur ouvert ; 50 runs QA sans crash ; équilibrage validé par simulation et par Woody ; `CHANGELOG.md` et build de release reproductibles.
**Rôles** : toute l'équipe.

## 6. Portage mobile — M
**Objectif** : le même jeu sur Android, puis iOS, jouable au doigt et en coop croisée PC/mobile.
**Contenu** : UI tactile et écrans portrait ou paysage (choix Woody) ; performances et batterie ; builds Android puis iOS ; coop PC ↔ mobile.
**Terminé quand** : run complète sur un Android milieu de gamme à 60 images/s ; coop PC ↔ Android sans désynchronisation ; build iOS compilée sur Mac et testée sur un appareil.
**Rôles** : ui-developer, technical-artist, Codex (build), network-programmer, qa-tester.

## Chemin critique jusqu'au prototype solo
```
#026 Générateur aléatoire ──► #028 Tests du générateur
        │   (#026 n'attend pas le GDD : à lancer tout de suite)
#010 Brainstorming ──► #011 GDD v1 ──► #020 Modèle de données ──┬──► #021 Combat ──► #022 Tests combat
                                                                 └──► #023 Boutique et économie
#021 + #023 ──► [à créer] Plateau et placement ──► [à créer] UI minimale + scène de prototype
            ──► [à créer] 8-10 unités de test en données ──► [à créer] Playtest Woody + verdict
```
1. **En parallèle, sans attendre le GDD** : #026 puis #028 ; #007 (vérification des agents) ; #014, #015, #016 (préparation du brainstorming).
2. **Bloquant** : #010 puis #011. Rien de spécifique au gameplay ne démarre avant le GDD v1.
3. #020 (Codex), puis #021 et #023 en parallèle, #022 dès que #021 a une interface stable.
4. Tâches à créer par le coordinateur après le GDD : plateau et placement (gameplay-programmer), UI minimale du prototype (ui-developer), scène de prototype (Claude Code), données des unités de test (Codex), plan de playtest (qa-tester).
5. Fin du jalon : playtest de Woody et verdict écrit dans `docs/DECISIONS.md`.

Hors chemin critique (à ne pas laisser bloquer) : #012, #017, #018, #024 complet, #025, #027 — tous rattachés aux jalons 2 à 4.

## Risques
| Risque | Proba. | Impact | Parade |
|---|---|---|---|
| **Unity 7 Alpha** : bug bloquant, paquet incompatible, régression d'une alpha à l'autre | Moyenne | Fort | Logique en C# pur (indépendante du moteur) ; version de l'éditeur figée, pas de mise à jour pendant un jalon ; critère de repli sur 6.7 LTS : un bloquant sans contournement en plus de ~2 sessions. |
| **Cohérence du pixel art** produit par IA | Forte | Fort | Pack d'assets comme base ; palette et grille de taille fixées dans `docs/ART.md` ; validation par l'`art-director` avant intégration ; art provisoire jusqu'à la tranche verticale. |
| **Fun non prouvé** | Moyenne | Très fort | Prototype volontairement pauvre et rapide ; verdict de Woody obligatoire avant tout investissement art/son ; seuil de pivot assumé. |
| **Déterminisme multiplateforme** (PC x64 / mobile ARM) | Moyenne | Fort (coop cassée) | Pas de `float`/`double` dans la logique, générateur maison (déjà décidé) ; tests de reproductibilité dès #028 ; somme de contrôle par round ; test croisé PC/Android dès que possible, avant le jalon 6. |
| **Quotas des IA** (Claude Pro, Codex) | Forte | Moyen | Réalisation lourde chez Codex ; notes de relais dans `TASKS.md` ; petites tâches qui tiennent dans une session ; tout l'état utile dans les fichiers. |
| **iOS exige un Mac** | Certaine | Moyen | iOS reporté en fin de jalon 6 ; Android d'abord ; options : Mac d'occasion, Mac en location dans le cloud, service de build dans le cloud. Décision à prendre avant le jalon 6 seulement. |
| **Périmètre** qui gonfle (contenu, méta-progression, coop à 4…) | Forte | Fort | Contenu chiffré par jalon (ci-dessus) ; toute idée hors jalon va dans une liste « plus tard » ; coop limitée à 2 joueurs jusqu'à la sortie PC sauf décision de Woody. |
| **Pas de dépôt distant** (perte du PC = perte du projet) | Faible | Très fort | Créer un dépôt privé distant (décision Woody) avant le début du prototype. |

## Décisions attendues de Woody (bloquent le prototype solo)
1. **Le concept (#010)**, au minimum ces points, nécessaires au GDD v1 :
   - Forme du combat : **plateau en grille à la TFT** / **rangée ou ligne de temps à la The Bazaar** / hybride.
   - Forme de la coop (elle influence le modèle de données dès le prototype) : **plateau partagé** / **deux plateaux côte à côte contre un ennemi commun** / **économie partagée, plateaux séparés**.
   - Durée cible d'une run : **~15 min** / **~30 min** / **45 min et plus**.
2. **Art du prototype** : **formes géométriques** / **pack d'assets gratuit** / **pack payant qui servira aussi de base à l'art final**.
3. **Contenu du prototype** : valider les cibles (8-10 unités, 2 synergies, 5-7 rounds) ou les réduire.
4. **Dépôt distant** : **GitHub privé** / **GitLab privé** / sauvegarde locale seulement (déconseillé).
5. **Règle de repli Unity** : accepter le critère « un bloquant sans contournement en plus de ~2 sessions ⇒ passage à 6.7 LTS », ou en fixer un autre.

Décisions qui pourront attendre : solution réseau (#025, avant le jalon 3), plateforme de la démo (avant le jalon 4), langues, Mac pour iOS (avant le jalon 6).
