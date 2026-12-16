# Lisibilité du plateau et du HUD — #146

L’ordre de profondeur existant place déjà les cases les plus basses devant. Chaque unité conserve une échelle commune à ses poses de repos, calculée sur la silhouette visible et l’espace entre les runes. Les étoiles, objets et Éveils du plateau apparaissent au survol ou au focus.

La frise, le bouton Rival et les synergies passent à 78 % d’opacité au repos. Les lueurs, Prêt et Équipe gardent leur contraste. Le survol ou le toucher d’un terme affiche sa définition. Les douze termes sont aussi réunis en bas de la fiche défilante.

Dans PrototypeShots, vérifier `146-plateau` (dix cases alliées remplies artificiellement, contrôle des silhouettes des deux camps) et `146-glossaire` (Mana sur PC, Rival sur mobile). Comparer en 1280×720 et 1920×1080, puis vérifier le toucher et le défilement dans Unity.
