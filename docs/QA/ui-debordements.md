# #062 — Débordements de l’interface

Examen des 31 PNG de `Builds/Captures/0111-720/` et des 29 PNG de `Builds/Captures/0110-1080/` sur planches-contact, avec agrandissement du bandeau et des deux derniers plateaux. Les captures précèdent les corrections. Seule la série 720p contient Orsolf et Orélie.

| Écran témoin | Problème observé | Correction apportée |
|---|---|---|
| 02, 02h-frise-prevue, 02j | Les emplacements d’équipement recouvrent le délai. Les étoiles mordent sur le portrait et le texte. | Chaque vignette réserve la gauche au portrait et aux deux objets, la droite au rang et au délai. Les icônes de prévision sont réduites. |
| 02 en 1080p, 02j | Le rappel de round ou d’aperçu touche la frise. Le rang arrive au bord droit en fin de partie. | Une ligne de 16 unités est réservée au-dessus des 44 unités des vignettes. Le bloc de progression peut revenir à la ligne. Le libellé de round central de la série 0110 est absent du code de prévision actuel. |
| 02, 02e | La consigne de vente et le rappel de place libre frôlent le cadre. | Marges intérieures, police réduite et retour à la ligne autorisé. |
| 02g | La fiche Terre sort à droite de l’écran et plusieurs phrases sont coupées. | La position tient compte de la largeur réelle de la fiche et des deux bords de la zone sûre. |
| 02, 02b2, 02b3 | Les rubans de rareté, les indications de famille et les boutons d’achat sont serrés. | Ruban plus haut avec largeur bornée et marges internes. Deux lignes de 17 unités et le ruban de 22 tiennent dans les 56 unités de l’en-tête. |
| 02 à 10, préparation | Le champ de graine blanc rend les chiffres pâles difficiles à lire. | Fond du kit, bord doré, texte clair et contour de focus contrasté. |
| 04 à 04d | Le nom actif est tronqué, notamment Crocs-de-Suie et Aurun Steinhart. | Le nom dispose de 186 unités. Les six tours partagent la largeur restante et le défilement suit leur pas. |
| 05c | Les noms d’Aurun et de Haraald se terminent par des points de suspension. | Deux lignes réservées au nom du porteur et portrait moins haut. |
| 07 à 10 | Les étoiles du dernier rang passent sur Relancer et les cartes. | Rang ancré au-dessus du centre de la case ennemie, sans déplacer les cases. |

## Vérification à la relecture

Relancer les mêmes vues en 1280 × 720, 1920 × 1080 et 2560 × 1440. Contrôler les deux objets avec trois étoiles et un Éveil, la saisie de 20 chiffres, le focus, les paliers, le choix du porteur et les six tours pendant le défilement. Vérifier particulièrement la lisibilité des étoiles devant les silhouettes et le bas des socles derrière Relancer. Les grands sprites se masquent partiellement sur les rangs chargés, surtout face à Orsolf. La géométrie et l’ordre de dessin du plateau restent inchangés.

Contrôles statiques uniquement. Unity n’a pas été lancé et aucune capture après correction n’est disponible.
