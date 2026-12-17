# Fiche et Bestiaire · #153

En préparation, survoler une offre, le banc ou le plateau ouvre la fiche. Cliquer pour l’épingler. Sur mobile, toucher **Fiche** dans l’achat rapide ou maintenir le doigt sur une unité. Survoler ou toucher une puce affiche son explication. Les familles reprennent le décompte du plateau, pierres comprises. Le dénominateur indique le prochain palier, puis le dernier atteint. Le vert et le gras signalent une famille active.

Au Domaine, entrer par la porte du manoir central. Le compteur couvre tout le catalogue. Chaque personnage a une seule case. Les héros proposés en boutique restent dans **Héros**, les invocations alliées rejoignent **Recrues**. Les autres adversaires figurent dans **Ennemis**. Ouvrir une case découverte pour lire la chronique. Retour ou Échap ramène à la grille.

Le profil local `Manor.Camp` v8 conserve les identifiants uniques des offres affichées, des unités possédées et des participants au combat, invocations comprises. La prévisualisation ennemie ne révèle rien. Les anciens profils commencent avec un registre vide, faute d’historique individuel. Les captures utilisent un profil de démonstration.

Les cinq notices de la partie longue reprennent les compétences et [le plan de partie](run-long.md). Woody doit encore valider leur formulation. Les icônes de poison, gravité, cristallisation et destruction réutilisent respectivement le statut Poison, la flèche vers le bas, le cristal de rareté et l’épée.

## Vérification dans Unity

Lancer les tests EditMode de `CampTests`, puis PrototypeShots en 720p, 1080p et avec `-mobileHud`. Vérifier la bourse et la croix sur `145-fiche`, les puces de Brok sur `153-fiche`, les silhouettes sur `153-bestiaire` et la chronique d’Auron sur `153-bestiaire-detail`. En jeu, vérifier le défilement, le survol des combinaisons, l’animation au repos et la conservation des découvertes après redémarrage.
