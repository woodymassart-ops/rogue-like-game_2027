# #058 — Gel intermittent de la capture Windows

## Historique et hypothèses

En #057, le gel systématique à 1080p a conduit à retirer le double découpage plein écran, sortir le redimensionnement du planificateur et limiter les passes. Woody a ensuite obtenu trois démarrages réussis. En #058, environ un lancement avec `-autoshot` sur trois se bloque sans exception. Les derniers jalons observés sont généralement « Attente de SplashScreen.isFinished » puis « Fin de Start », parfois « 05-resultat / mise en page ».

La coroutine rend la main pendant le splash. « Fin de Start » ne permet donc pas de conclure que le splash bloque. Une oscillation de géométrie, le rendu ou une attente native restent possibles. Le délai de 15 s de la coroutine ne peut expirer que si le moteur reprend son exécution.

## Inventaire de Scripts/UI

Un seul site d'inscription à GeometryChangedEvent, dans PrototypeTheme.OnSizeChanged, dessert deux cibles. Le filtre ignore les déplacements seuls et les variations de taille de 0,5 pixel physique ou moins depuis la dernière taille traitée. Chaque abonnement dispose de trois passes par trame, avec avertissement à la quatrième.

- PrototypeTheme — La taille de la bulle déclenche PositionTip, qui lit le propriétaire et écrit la position de la bulle. La largeur USS est fixe et la bulle est absolue. Un déplacement seul ne relance pas le calcul. Resize lit l'écran et la zone sûre au démarrage puis dans Update, avec cache et garde. Il ajuste le panneau, le viewport et le décor de PrototypeBoard sans relire leurs dimensions.
- PrototypePortraits — La boîte déclenche Draw, également appelé par les animations. Les dimensions du contenu déterminent les images et halos. La hauteur du libellé et le plafond du plateau déterminent son décalage vertical. Ce chemin parent → enfant est susceptible de réagir aux arrondis. Aucun rappel enfant → parent explicite trouvé.
- Les dimensions et positions issues de ces mesures, des glissements (Interaction, Relics, Shots) et des étoiles de Fusion utilisent le même arrondi physique avant conversion en unités du panneau. Les facteurs d'échelle restent sans unité. Aucun changement de police, marge ou remplissage dépendant d'un événement géométrique trouvé. Les dimensions initiales des cases et les trajectoires temporelles ne constituent pas des rappels de taille.
- Les quatre dessins generateVisualContent (lune, visée, frappe et guide de combat) ne redimensionnent pas leur conteneur.

### Les 14 opérations planifiées

| Fichier Prototype… | Exécution unique | Répétition limitée à trois passes par trame |
|---|---|---|
| Theme | Premier focus, ouverture de bulle sélectionnée | — |
| GameController | Réinitialisation de la confirmation | Opacité du bouton prêt |
| Fusion | Focus de la modale | Classe glow et animation des étoiles, garde locale pour les étoiles incluant le premier appel direct |
| Relics | Trois focus de modales | — |
| Synergies | Retrait de pulse | Animation d'échelle bornée dans le temps |
| Interaction | — | Décompte de vente, texte modifié au changement de seconde |
| Board | — | Assertions de position en lecture seule |

Les classes glow et pulse changent les couleurs. Le focus peut fermer une bulle par BlurEvent, sans replanifier son ouverture. Aucun cycle mutuel certain identifié dans ces chemins.

## Deuxième série et comparaison des démarrages

Sur huit lancements avec `-autoshot` à 720p et 1080p, quatre gels au même point, compteur à 1 et dernier jalon « Fin de Start ». Le premier Update du contrôleur a commencé, le deuxième n’a pas été observé. Cela ne prouve ni la fin du premier Update ni une présentation réussie. Six lancements ordinaires sans symptôme restaient sans instrumentation.

- Auparavant, StartCoroutine exécutait immédiatement la création du dossier et la première lecture de SplashScreen.isFinished. La boucle rendait la main à chaque tour, sans Stop ni Begin. Si le splash était terminé, la préparation pouvait commencer immédiatement. Un yield null précédait déjà WaitForEndOfFrame et ScreenCapture.
- Le diagnostic propre à la capture construisait des piles et écrivait dans le journal Unity dès le chargement. Aucun verrou partagé, Wait ou accès bloquant à Task.Result trouvé. Le thread appelait le journal moteur après 5 s.
- Les deux modes chargent la banque audio via Resources.Load, règlent le mixeur par SetFloat et démarrent la musique. Aucun AudioSettings.Reset ni chargement explicite de clip spécifique à la capture. Texture2D.Apply concerne les glyphes et les masques de frappe. Aucun ReadPixels ni RenderTexture explicite dans ce chemin.
- Aucun réglage de résolution, plein écran, cadence ou vSync trouvé dans les scripts de démarrage. La réorientation mobile en Start a été retirée. Vérifier le paysage sur mobile. Sous Windows, utiliser -screen-width et -screen-height. Aucun indice direct ne confirme un blocage D3D12.

## Mesure et vérification

Le dixième Update déclenche une seule lecture des arguments de capture. Avec un dossier valide, le mode capture, les traces détaillées, les piles, le dossier et l’attente du splash commencent alors. Le délai de 15 s du splash dépend toujours de la progression du moteur.

Dans les deux modes, le chien de garde démarre avant la scène. Il ajoute dans Application.persistentDataPath/Gel.log un relevé UTC à 5 s puis une alerte par arrêt de 10 s sans nouvel Update. Il utilise un compteur atomique et un jalon publié sans verrou, sans appel Unity depuis le thread. La pile éventuelle correspond au dernier jalon détaillé. Une pause prolongée peut déclencher une alerte.

Comparer 30 lancements par mode en alternant 720p et 1080p. Isoler Gel.log par lancement, garder le jeu ouvert au moins 12 s en mode normal et vérifier la progression du menu. En capture, utiliser un dossier distinct et contrôler les PNG. Si le compteur reste à 1, le travail différé n’a pas commencé. Relever deux piles natives du principal à quelques secondes d’intervalle et conserver Player.log.

Roslyn hors Unity avec UNITY_ASSERTIONS réussit avec deux CS0649 connus dans PrototypeSoundBank. Aucun lancement Unity pour cette révision.
