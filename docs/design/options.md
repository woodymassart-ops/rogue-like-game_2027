# Options locales · #139

Le titre et le menu ☰ ouvrent la même fenêtre. Le premier focus va à l’onglet actif. Souris, tabulation, flèches et croix directionnelle permettent de choisir un contrôle. Valider fait défiler les choix. Gauche et droite permettent aussi de revenir à la valeur précédente ou de modifier un curseur. Échap ou Annuler revient au menu précédent.

**Appliquer** enregistre tous les onglets. **Retour** abandonne le brouillon et rétablit le mix enregistré. **Par défaut** prépare un nouveau brouillon, avec le mode sans bordure à la résolution du bureau. Les actions sur le tutoriel et les données ont leur propre effet immédiat.

| Onglet | Valeurs et comportement |
| --- | --- |
| Son | Les quatre bus de PrototypeAudio démarrent à 80 %. L’aperçu utilise le mixeur existant. La coupure en arrière-plan est désactivée par défaut. |
| Vidéo | Au premier lancement, conserver le mode et la taille courants. Les résolutions signalées par le moniteur sont regroupées par dimensions. La synchro verticale, désactivée par défaut, prime sur le plafond de 30, 60, 120, 144 images/s ou illimité. |
| Jeu | Lecture solo ×1, ×2 ou ×4. Confirmation de vente, dégâts, détails et secousses actifs par défaut. Le titre propose le tutoriel existant. En partie, la commande le réactive pour la prochaine partie solo. Le Domaine reste responsable du mode Découverte. |
| Accessibilité | Mouvements réduits et contraste renforcé désactivés au départ. Texte à 100, 110 ou 125 %. Les infobulles de survol peuvent disparaître après 3, 5 ou 10 secondes. Par défaut elles restent visibles au survol. Les fiches épinglées ou interactives restent disponibles. |
| Données | Version du jeu et deux actions distinctes. Depuis le titre, deux confirmations sont nécessaires pour supprimer uniquement le profil du Domaine. La suppression de partie demande une confirmation. En solo, elle abandonne aussi la partie active. En duo, elle est indisponible en session. |

Le zoom demandé va de 90 à 125 %. La fenêtre Options se redimensionne et son contenu central peut défiler. Le plateau PC de 1 256 × 704 et le titre plafonnent leur agrandissement pour tenir à l’écran. La taille du texte agit sur les variables typographiques du thème. Les mouvements réduits priment sur les secousses.

Un changement de mode ou de résolution reste provisoire pendant 10 secondes de temps réel. Seul **Conserver** valide le brouillon. Annuler ou laisser expirer le délai restaure la taille et le mode précédents. Les autres modifications restent dans le brouillon.

## Stockage et coopération

Les préférences utilisent le préfixe `Options.` dans PlayerPrefs. Les anciens noms de bus, `Manor.ReducedEffects` et `Manor.Peikko.Done` servent à la reprise des préférences. Le profil `Manor.Camp` et la sauvegarde `Manor.SoloRun` gardent leur format et leurs clés. Les options ne sont ni sérialisées dans RunState ni envoyées au partenaire. En ligne, la vitesse reste négociée par les deux joueurs.

## Vérification dans Unity

- Lancer LocalOptionsTests en EditMode. Vérifier la parité des empreintes natives pour un et deux sièges.
- Générer PrototypeShots en 1 280 × 720 et 1 920 × 1 080. Les six vues sont `139-son`, `139-video`, `139-jeu`, `139-accessibilite`, `139-donnees` et `139-confirmation`. La dernière ouvre la seconde confirmation sans effacer le profil.
- Parcourir chaque onglet depuis les deux entrées au clavier puis à la manette, avec zoom minimal et maximal et texte à 125 %. Vérifier le retour du focus, les libellés, les cibles de 44 px et les aperçus audio.
- Tester le refus, le délai de 10 s et la validation vidéo, puis relancer. Vérifier la perte de focus, la vente annulée et le maintien de la vitesse négociée en duo.
