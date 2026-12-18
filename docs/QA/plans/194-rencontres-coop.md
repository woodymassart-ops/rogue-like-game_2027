# #194 · Choix de rencontre en ligne

**Incident bloquant signalé par Woody en 1.07 à 1.09.** Entrer dans un Mystère en tant qu’invité. L’ancienne interface affichait « Retour au menu » et laissait l’hôte choisir pour les deux sièges.

## Vérification sur deux postes avec Relay

1. Utiliser deux jeux de même version, protocole 16. Laisser un joueur sur le bilan du combat pendant que l’autre vote. Inverser les rôles. À l’ouverture du Mystère, chacun voit ses ressources, ses choix et le vote déjà envoyé. Le premier joueur peut le modifier.
2. À l’échiquier, voter tous les deux pour le pion. Vérifier les gains et la suite de la partie. Rejouer avec la Dame et un Serment de Mèchambre déjà ouvert. Vérifier le même résultat des deux côtés. Les Pitons Chantants et les autres Serments légendaires ne créent pas de salle supplémentaire.
3. À la taverne sans lueurs ou chez Pinchon sans prêt, choisir « Continuer ». Le partenaire peut faire son propre achat s’il en a les moyens. Les deux bilans doivent proposer « Continuer ».
4. Dans la chambre froide, choisir deux dormeurs. Vérifier que les deux joueurs peuvent revoter sans dépense. Dans une visite à secret, observer après le premier vote. Vérifier une seule lueur débitée et le secret révélé à l’allié.
5. Fermer l’invité après la confirmation du premier vote. Rejoindre à nouveau, changer le vote, puis résoudre la rencontre une seule fois. Refaire le test en choisissant « Continuer seul » chez l’hôte à l’expiration du délai.
6. Vérifier Repos, Veille, Mystère vide, Trésor avec malle pleine et Marchand sans lueurs. « Continuer » ou « Plus tard » doit mener à la carte ou à la préparation. À l’Offrande, chacun doit pouvoir prendre sa relique.
7. Essayer un pair de protocole 15. Le refus doit survenir au salon avant le chargement de la partie.

## Contrôle automatisé

Les tests EditMode de `LockstepPeerTests` simulent les deux postes. L’autoshot vérifie les boutons en solo, hôte et invité, puis joue le premier coup de l’échiquier sur les deux sièges. Comparer les captures `194-hote`, `194-invite` et `194-bilan`.
