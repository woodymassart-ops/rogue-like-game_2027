# Dette technique — #099

Référence de comparaison `77197c9`. Priorités classées par risque de régression.

## P0 — Rejouabilité et sauvegardes

- **Traité.** Dans `Mysteries.cs`, chaque fiche déclare sa catégorie, son résident, le partage du choix et le nombre d’options. Le tirage des visites conserve l’ordre des indices, celui des autres cartes le tri ordinal des clés. Les trois identifiants duo sont nommés. Garder les indices existants et ajouter les fiches en fin de tableau.
- **Couvert partiellement.** Dans `RivalTests.cs`, quatre parties de 22 rounds (17 et 42, solo et duo) privilégient les portes mystère et quittent les rencontres. L’empreinte couvre événements en attente, Voile, phase, lueurs et itinéraire. Un autre test fixe les règles des 35 fiches. Il reste à couvrir les choix payants, les vétos et les effets différés dans ces parcours.
- **À vérifier.** Les cinq tests v7 à v11 appellent deux fois la validation sur des états initiaux construits en mémoire. Archiver de vrais JSON de chaque version, dont une rencontre en attente, puis comparer la reprise au round suivant. Conserver les alias Auron/Aurun du calcul d’empreinte et les clés de ressources.

## P1 — Interface et stabilité

- **Première étape réalisée.** Les sept classes imbriquées TitleScreen, PreparationScreen, CombatScreen, MapScreen, EventScreen, CampScreen et EndScreen construisent les écrans. ScreenState regroupe la partie active, la page, la sélection et le dernier achat. Les callbacks retrouvent la partie courante après redémarrage.
- **Reste à isoler.** Les 16 fichiers partiels de PrototypeGameController subsistent. Les écrans reçoivent encore le contrôleur entier. Commencer par EventScreen, qui interroge directement RunEngine et indexe Stories par numéro. Tester la correspondance des textes et des options avant de séparer la lecture de l’état et l’envoi des commandes.
- **À vérifier dans Unity.** Rejouer EditMode et PlayMode, comparer les autoshots à résolution identique, notamment le Campement et le retour au titre. Refaire le parcours avec perte et reprise du focus pour le [gel intermittent](../QA/gel-intermittent.md). Aucun diagnostic du gel dans cette tâche.

## P2 — Maintenance

- **Classes longues.** Séparer progressivement la validation des migrations dans RunEngine, les effets dans Mysteries et les scénarios dans PrototypeShots. Pour CombatSimulator, figer les traces de combat avant de déplacer les phases.
- **Doublons et code mort.** Suppression du test redondant sur le premier choix de la clé et des listes de règles dupliquées. Les méthodes isolées BeforeScene, OnApplicationFocus et OnDestroy sont des points d’entrée Unity à conserver. La présentation des choix répète encore des conditions du moteur.
- **Noms et constantes.** Graine de référence, limite des rencontres et nombre d’options des visites nommés. Aurun harmonisé localement. Garder les noms Prototype* liés aux scripts Unity jusqu’à une migration contrôlée des références. Les numéros d’effets individuels restent à nommer.
- **Compilation.** Initialisation explicite des deux tableaux sérialisés de PrototypeSoundBank. Aucun avertissement Roslyn sur les compilations contrôlées hors Unity. Vérifier la console après import.

## Vérification hors Unity

Sur la référence et le code modifié, 109 cas NUnit de gameplay et 10 cas de caractérisation appelés directement passent sous Mono. Compilation Roslyn de Gameplay, Data, UI et, avec UNITY_EDITOR, des outils Editor et tests EditMode. Les assemblages regroupés pour ce contrôle ne reproduisent pas tout le pipeline Unity.
