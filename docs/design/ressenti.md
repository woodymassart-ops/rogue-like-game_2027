# Ressenti de Dernier Rempart

17 décembre 2026 · #164 · Codex

## Audit et choix

| Écran | Constat initial | Réponse |
|---|---|---|
| Combat | Le flash durait une trame. La secousse avait toujours la même amplitude. Le critique ajoutait un simple « ! ». | Flash local, amplitude selon les PV perdus et chiffres hiérarchisés. Les morts ponctuent aussi la lecture. |
| Boutique | Une recrue achetée apparaissait directement sur le banc. | Après validation de l’achat, une étoile part de l’offre et rejoint la case de la recrue en 340 ms. Aucun vol en cas de refus. |
| Fusion | Les copies convergeaient déjà, avec le même éclat pour les deux rangs. | Huit étoiles pour le rang 2, douze pour le rang 3 avec une portée supérieure. Le bandeau se soulève au moment du second accent sonore. Le clic reste disponible pour passer. |
| Carte | Le coût restant en XP et le gain de la porte étaient séparés. | Le cadre signale « après ce combat » quand le choix atteint le prochain niveau. La pastille XP de la salle sélectionnée devient dorée. |
| Domaine | Les destinations se distinguaient peu au clic. Les Archives étaient déjà au total pendant le décompte sonore. | Clic discret sur les destinations et décompte du gain avec le solde. Une récompense déjà versée reste fixe. |
| Bilan et fin | Les jingles accompagnaient des titres et des gains fixes. | Jauge d’XP du héros au bilan, bandeau avec gains de PV et d’ATQ, compteur de lueurs. La victoire monte entre deux étoiles sur PC. La défaite descend en rouge. |

## Lecture des impacts

Le replay lit les dégâts du journal. À partir de 25 % des PV maximum, le nombre devient orange et les étincelles vont plus loin. La secousse passe de 2,5 à 7 unités d’interface, avec un minimum de 4 sur critique et de 5 sur mort. Seul le maximum de la volée s’applique. Le critique conserve « ! » et passe en or à 41 px. Les soins restent verts, les boucliers bleus et les effets périodiques gardent leur teinte.

À ×1, la lecture se suspend 50 ms pour un critique, 65 ms pour une mort ou 75 ms pour le premier impact d’Ultime. Les durées se divisent par la vitesse et la plus longue l’emporte. Le flash blanc dure 60 ms de replay, avec au moins 340 ms réelles entre deux déclenchements. L’annonce d’Ultime et le fondu de mort existants restent en place. Aucun changement de simulation, de journal, de terrain ou d’échelle des personnages.

Les boutons de texte sans illustration grossissent de 2,5 % au survol. Les boutons illustrés gardent leur taille. Les actions avec un son dédié conservent ce son. Le mouvement réduit coupe les secousses, arrêts, flashs d’impact, vols, agrandissements et entrées animées. Les compteurs montrent aussitôt leur total. L’option de secousses reste indépendante. [Détail du mixage](../AUDIO.md).

## Recette Unity

Scénarios PrototypeShots du jeu complet, à vérifier en 720p et 1080p. Le lanceur écrit des PNG et n’a donc pas été exécuté pour cette tâche.

- `164-coup-critique` utilise le premier coup non fatal de la scène de frappe. Les unités ont 0 % de critique de base. La capture force le marqueur sur la copie visuelle uniquement et vérifie la présence du chiffre. Elle ne démontre pas la fréquence de critiques en partie.
- `164-fusion-celebree` tient la pose à 59 % de l’animation, puis laisse apparaître l’Éveil.
- `164-victoire` reprend la victoire de démo R14 et contrôle le bilan du Domaine.

Rejouer en solo et en duo, à ×1 et ×4. Vérifier le cadrage des chiffres en bord de plateau, le passage de niveau sur une porte élite, les achats rapides, le saut du bilan, la défaite et le retour au Domaine. Répéter avec mouvements réduits, puis avec les secousses seules coupées. Écouter séparément musique, effets et interface au volume nul. Les tests hors Unity couvrent les calculs et les séquences sonores, le rendu et l’écoute restent à valider en jeu.
