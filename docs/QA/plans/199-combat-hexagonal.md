# #199 · Vérification du combat hexagonal

## Parcours manuel

1. Relancer le tutoriel en 1280 × 720, puis en 1920 × 1080. Acheter et poser une recrue. Vérifier que la consigne Avant/Arrière tient sur deux lignes et que la sélection d’un allié passe à l’aperçu.
2. Inspecter un ennemi par clic droit ou avec I. Sur écran tactile, maintenir le doigt sur le combattant. Vérifier la progression vers Prêt. Comparer les portées de la bulle courte et de la fiche détaillée pour un combattant de mêlée (1), une lance (2) et le Squelette archer (4).
3. En solo puis en duo, observer une dalle favorable et une dalle nocive. Vérifier que les porteurs des bonus de départ gardent leur case et qu’un avant libre du siège concerné privilégie la dalle favorable. En revanche, vérifier que la dalle reste au même endroit.
4. Rejouer une mêlée dense à 1× puis à 4×. La grille de combat reste invisible, les combattants adjacents entrent en contact sans se recouvrir et la simulation progresse. Sur deux appareils, comparer le résultat et les positions finales avec la même révision.

## Contrôles automatisés

Lancer EditMode, notamment `RivalTests`, `PrototypeCombatTests` et `RunSimulation.HexCampaignsKeepFighting`. Exécuter séparément le test explicite `RunSimulation.HexArenaWinRates` et comparer les sorties à [BALANCE](../../BALANCE.md). Vérifier que la graine 101 en duo M2 ne reproduit plus les va-et-vient de Haraald en R22.

Dans chaque série d’autoshots PC et `-mobileHud`, vérifier les deux fichiers `199-tutoriel-*.png`, les captures de contact `197-*.png` et les terrains `198-*.png`. Contrôler aussi les bulles de préparation et de combat sur PC. Le HUD simulé ne valide pas le geste tactile sur appareil.
