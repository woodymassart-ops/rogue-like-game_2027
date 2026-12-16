# Mini-scènes du manoir · #149

À la fin du combat précédent, le moteur résout la porte choisie. L’interface de Dernier Rempart affiche alors le lieu avant de construire le plateau. « Continuer » ouvre la carte si une bifurcation attend un choix et qu’aucune récompense prioritaire ne reste à traiter. Sinon, le jeu passe à la préparation du round. Le repos s’applique automatiquement. Le marchand reste accessible durant la préparation.

## Illustrations existantes

Les quatre scènes de 596 × 316 sont chargées depuis `Assets/_Project/Art/UI/Resources/Manor/`.

| Lieu | Illustration | À dessiner |
| --- | --- | --- |
| Mystère, PNJ, rencontres en duo | `SceneMystery` | Portraits des résidents et variantes de lieu |
| Taverne | `SceneRest` | Comptoir et recrues à la lumière du foyer |
| Repos | `SceneRest` | — |
| Veille | `SceneRest` | Porte du duc avant le dernier combat |
| Marchand | `SceneMerchant` | — |
| Trésor | `SceneTreasure` | — |
| Offrande du Seuil, Grande Halte | `SceneTreasure` | Autel du Seuil et halte entre deux actes |

En cas d’image absente, l’interface cherche `SceneMystery`, puis `PlanPaper`. Les icônes de ressources, objets et reliques proviennent du même catalogue que le HUD.

## Vérification dans Unity

- Lancer EditMode, puis les captures `149-scene-{taverne,mystere,repos,marchand,resultat}` et les séries 128, 135, 136 et 148 à 640 × 360, 1280 × 720 et 1920 × 1080. Vérifier le défilement tactile, les motifs de refus et le focus des choix.
- En duo local, vérifier la succession des deux sièges et le veto. En ligne, laisser l’invité sur le bilan du combat pendant que l’hôte résout un mystère, puis vérifier le bilan des deux côtés.
- Reprendre avec une rencontre ou une offre en attente. L’écran est reconstruit à partir de la partie existante. Les sélections non validées et le défilement restent locaux. Le format de sauvegarde ne mémorise pas le bilan déjà résolu.
