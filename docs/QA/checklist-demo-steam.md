# Dernier Rempart · Recette de la démo Windows

#163 · 17 décembre 2026 · Codex · Validation finale par Woody

Cocher chaque point après essai. Consigner version, machine A ou B, résolution, graine, résultat et anomalie. La simulation ne valide ni le rendu ni la distribution.

## Préparer le candidat

- [ ] Woody confirme l’identité publique et l’éditeur. Les réglages actuels restent `DefaultCompany` et `Rogue Like Game`. Les changer peut déplacer les préférences et les sauvegardes. Le nom du produit détermine aussi le nom de l’exécutable. Avant tout renommage, sauvegarder un profil témoin, prévoir sa migration, vérifier le retour arrière et actualiser la commande de lancement Steam.
- [ ] Construire depuis une révision identifiée avec Unity 7000.0.0a23 et les tests activés. Utiliser `./build.ps1 -Demo -Version X.Y.Z` en remplaçant X.Y.Z par la version choisie. Vérifier le succès dans le journal et l’exécutable de `Builds/WindowsDemo`. Le symbole `MANOR_DEMO` vaut uniquement pour cette compilation. Sans `-Demo`, vérifier les 22 rounds dans `Builds/Windows`.
- [ ] Préparer un dossier de livraison propre, avec les fichiers nécessaires au lecteur Windows. Exclure les données de développement, journaux, captures, symboles de débogage, sauvegardes et secrets. Vérifier le contenu du dépôt Steam et la cible du raccourci avant diffusion.
- [ ] Annoncer Windows, solo et duo sur le même écran, deux actes et **français seul**. Contrôler dialogues, tutoriel, menus, textes d’erreur et crédits. Laisser la coop en ligne masquée. Sa réouverture dépend d’un essai de Woody sur deux PC avec création, jonction, déconnexion, reconnexion et fin de partie.
- [ ] Vérifier les crédits du jeu et de la fiche. Pour chaque lot de visuels, polices, sons, musiques et textes, conserver source, auteur, licence, droits de diffusion et mentions requises. Distinguer les éléments générés ou retouchés par IA, consigner outil, entrées autorisées et retouches humaines. Vérifier la déclaration Steam correspondante avec Woody.

## Refaire sur deux PC propres

- [ ] Sur A puis B, sans Unity ni outils de développement, installer le même candidat, lancer depuis Steam puis hors connexion, quitter et redémarrer. Vérifier que le titre annonce la démo et ne propose aucune connexion.
- [ ] Valider le minimum proposé de **1 280 × 720** et le 1 920 × 1 080, en fenêtre et plein écran. Vérifier le focus, les accents, la lisibilité et l’accès à tous les boutons du bilan. Relever les débordements avec la mise à l’échelle Windows utilisée.
- [ ] En solo puis en duo local, acheter, fusionner, déclencher un Éveil et, à deux, transférer une copie. Quitter en préparation, pendant un combat puis avant le gardien R14. Reprendre après redémarrage. Vérifier sièges, porte, Voile, XP, équipements, journal et absence de double gain.
- [ ] Perdre contre le gardien avec du Voile puis à zéro. Vérifier respectivement la revanche et la défaite avec journal. Gagner R14, vérifier le récapitulatif, les 6 Archives versées une seule fois, le texte de liste de souhaits et l’absence de R15. Revenir au Domaine, dépenser puis repartir.
- [ ] Coller « Copier version + graine » dans un éditeur local. Vérifier version, édition, nombre de joueurs, graine et variante, sans code de salon ni identifiant personnel.
- [ ] Alterner avec le jeu complet sur un compte témoin. Vérifier que `Manor.Demo.SoloRun` et `Manor.Demo.Camp` sont indépendants de `Manor.SoloRun` et `Manor.Camp`. Reprendre aussi une sauvegarde complète de la version précédente. Les options locales restent partagées.
- [ ] Contrôler la vue PrototypeShots `163-fin-demo` aux deux résolutions. En mode démo, `-autoshot <dossier>` s’arrête après le titre et cette victoire. Tester séparément la victoire réelle à deux.
