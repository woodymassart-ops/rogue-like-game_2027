# Interface de préparation et de combat · #167

En préparation, le plateau montre les combattants, les terrains et les marqueurs utiles. Les destinations apparaissent quand le joueur choisit qui déplacer. En combat, l’acteur courant conserve ses jauges et le joueur peut afficher la prochaine action.

## Inventaire avant et après

| Zone | Avant · 0.88 | Après · #167 |
|---|---|---|
| Plateau et Banc | Le survol prolongé ou le clic de sélection pouvait ouvrir les statistiques. | Le clic gauche sélectionne ou déplace. Le clic droit, un appui long ou **I** ouvre la fiche. **Détails** donne accès aux compétences, à l’équipement et à la vente des recrues en préparation. |
| Sol | Anneaux de repos sur les cases vides, puis fondu au début du combat. | Les cases vides du joueur apparaissent pendant la sélection ou le glissement. Les destinations autorisées s’éclairent. Aucun anneau vide en combat. Les sols de terrain, pictogrammes et effets restent visibles. |
| Ordre en préparation | Jusqu’à six portraits en permanence. | **+ Ordre** déplie la prévision. Six portraits au maximum, quatre avec une alerte de contre sur PC et trois avec cette alerte en mode compact. Le contre reste accessible même replié. |
| Ordre en combat | File de six actions avec défilement. | L’onglet affiche au plus le prochain acteur, avec son éventuelle mention Spécial ou Ultime. Replié, il ne montre aucun portrait. |
| Banc et Malle | Deux listes ouvertes, y compris à vide. | Chaque titre est un bouton avec compteur. La Malle vide démarre repliée. Le Banc se rouvre pour placer une recrue achetée. Sur petit écran, les deux titres partagent une ligne. |
| Boutique | Clic sur une offre pour épingler sa fiche sur PC. Relancer, Rang et cadenas à l’étal. | Le clic présente les actions d’achat et de verrouillage. Le double-clic PC achète directement. Les fiches suivent les mêmes gestes que sur le plateau. Relancer, Rang et cadenas restent à l’étal. |
| Rival et Carte | Le Rival se dépliait au premier round de chaque acte. | Le volet Rival démarre fermé. Son bouton et Carte restent directement accessibles quand ils sont disponibles. |
| Ressources et équipe | Manche, progression du héros, Voile, lueurs, entretien, reliques, synergies, capacité et Prêt. | Accès direct conservé. Relais en duo, Éveil, Butin, Marchand et rappel des places libres selon la situation. La zone de vente apparaît pendant le glissement d’une recrue. |
| Lecture du combat | Jauges de l’acteur, journal, vitesse et Passer pendant la lecture. | Accès direct conservé en combat uniquement. En solo, vitesses ×1, ×2 et ×4. En ligne, commandes de vote existantes. |
| Menu ☰ | Reprendre, options, état de la partie, billet, graine, redémarrage, retour et sortie PC. | Les commandes secondaires restent groupées. **État de la partie** rappelle les gestes d’inspection et donne accès au journal disponible. |

## Gestes et mémorisation

- **Souris** — Sélectionner une unité puis une destination vide, ou glisser pour déplacer ou échanger. Cliquer à nouveau sur la sélection la retire. Un clic hors fiche ferme l’inspection.
- **Tactile** — Toucher l’unité puis sa destination, ou glisser. Un appui immobile de 450 ms ouvre la fiche. Un déplacement de 8 unités d’interface annule l’appui long. Relâcher après inspection ne sélectionne ni n’achète.
- **Clavier** — Naviguer avec Tab, valider avec Entrée, inspecter l’unité ciblée avec I, fermer avec Échap. Les titres Banc et Malle, Ordre et Détails sont des boutons.
- **Options locales** — Ordre démarre replié. Le bouton enregistre immédiatement le choix dans `Options.ShowOrder`, commun aux deux phases. Les replis des stocks restent locaux à la session. Les captures n’écrivent pas cette préférence.

## Contrôle dans PrototypeShots

| Scénario | Résultat attendu |
|---|---|
| `167-preparation-allegee` | Après placement, aucun anneau vide, aucune fiche et aucun portrait d’ordre. |
| `167-glisser-cases` | Fantôme de la recrue, repères de rang, cases alliées et destinations valides éclairées. Le camp adverse reste dégagé. |
| `167-fiche-clic-droit` | Inspection ouverte sur une unité par le traitement du clic droit. Le bouton Détails reste lisible et la bulle tient dans la zone sûre. |
| `02h-frise-prevue`, `31a-frise-contres` | Prévision explicitement ouverte pour la première, alerte de contre accessible pour la seconde. |
| `04-combat`, `156-combat-terrain` | Ordre fermé puis ouvert à mi-combat, au plus une prochaine action. Les deux camps gardent leurs terrains. |

Pour le contrôle manuel dans Unity, vérifier aussi le passage de la sélection au glissement, l’annulation du geste, l’appui long sur un combattant animé, Échap depuis Détails et la conservation d’Ordre après redémarrage. Vérifier les libellés en mode compact et en duo.
