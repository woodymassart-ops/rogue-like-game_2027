# Équipements phase 1 — API de préparation (#052)

## Lecture

Dans `RogueLikeGame.Gameplay.Run`, lire `state.Players[playerId]`. Les listes sont publiques pour la sérialisation Unity. L’interface ne les modifie jamais.

| Accès | Usage |
|---|---|
| `player.Chest`, `RunEngine.ChestSize` | Malle personnelle de six objets, également consultable chez l’allié |
| `unit.Items`, `unit.Equipped(ItemSlot.Weapon)`, `unit.Equipped(ItemSlot.Adornment)` | Arme et Parure, y compris héros et banc. Un emplacement libre renvoie `null` |
| `player.Inventory` | Tous les objets du joueur, Malle puis porteurs |
| `item.InstanceId`, `item.Id` | Identifiant entier unique de l’exemplaire dans la run et clé stable de sa définition |
| `engine.ItemById(item.Id)` | Définition effective, avec `Name`, `Description`, `Slot`, `Rarity` et `Effects` |
| `engine.PreviewLoot(state, playerId)` | Zéro ou trois définitions à annoncer pour la vague actuelle, sans consommer le hasard de la boutique |
| `player.Loot` | Identifiants des trois choix après victoire, dans l’ordre annoncé, ou liste vide |
| `player.RelicPending` | Choix d’élite obligatoire avant Prêt |

Le catalogue français du Manoir est dans `Gameplay/Run/Items.cs`. `ItemData.Configure`, `Validate` et `ToDefinition` permettent de configurer et convertir les données Unity. `PrototypeManor.CreateEngine` charge les entrées présentes dans la base, dont les anciens assets `RelicData`, et conserve les valeurs du catalogue pour les entrées absentes. Le type et la rareté doivent correspondre au catalogue. `item.Definition` donne le modèle par défaut. Utiliser `engine.ItemById` pour la fiche et les valeurs effectives.

## Commandes

Envoyer via le flux normal de la run. Dans le tableau, `p` désigne le joueur, `r` le round, `i` l’identifiant d’instance de l’objet et `u` celui du porteur. Seule la préparation avant Prêt accepte ces commandes.

| Fabrique sur `Command` | Effet |
|---|---|
| `ChooseLoot(p, r, index)` | Prend une carte de 0 à 2 dans la Malle |
| `EquipItem(p, r, i, u, slot)` | Équipe depuis la Malle. Le dernier argument est facultatif et vérifié si fourni |
| `MoveItem(p, r, i, u)` | Déplace depuis la Malle ou un autre porteur. Avec `u = 0`, renvoie à la Malle |
| `UnequipItem(p, r, i)` | Ôte un objet équipé |
| `DiscardItem(p, r, i)` | Abandon définitif depuis la Malle sans remboursement. La broche de départ est protégée |
| `GiveItem(p, r, i)` | Don de Malle à Malle si l’allié est disponible et non prêt |

Afficher une confirmation avant remplacement. L’ancien objet revient à la Malle, en utilisant la place libérée si possible. Un doublon sur le même porteur est refusé. Présenter `CommandResult.Error` en cas d’échec et distinguer notamment `ChestFull`, `ItemSlot`, `Item`, `AlreadyReady` et `Ally`. Une vente ou une fusion sans place suffisante échoue avant mutation. Le survivant garde ses objets, puis reçoit les objets compatibles par emplacement et identifiant croissant. Un relais d’unité conserve son équipement.

## Prévision et combat

`engine.ForecastTurnOrder(state, enemies, count, commande)` accepte une pose par `Move` ou un changement par `EquipItem`, `MoveItem` ou `UnequipItem`. Une commande refusée donne une liste vide. Le survol travaille sur une copie. Les tics proviennent du même simulateur que le combat.

Les étoiles et l’Éveil précèdent les objets, puis les synergies. La pile est reconstruite depuis les objets équipés, avec leurs identifiants dans `CombatStartModifier.Sources`. Aucun PV courant ne persiste entre combats. Le mana initial effectif est borné à max(0, maximum − 10). Le plancher de la run est de 8 tics. Le Sceau départage les camps, le Pion départage aussi les alliés. La Mantille réduit les étourdissements, le charme reste un statut distinct.

## Choix provisoires et migration

- Un round commun entre 2 et 4 puis, en run prolongée, un par bloc de trois dès le round 8. Élite au round 6, gardien dès `FinalRound`. En coop, les offres sont disjointes et les objets communs complètent les cartes de reliques.
- Sans interface de Malle, Prêt prend la première carte commune encore en attente. L’élite garde son écran de choix. Le gardien termine la run et attribue automatiquement la première carte après victoire. Si la Malle est pleine, Prêt reste possible. La prochaine victoire remplace le butin en attente. En fin de run, la récompense du gardien reste alors dans Loot, hors de la Malle.
- `ValidateLoad` migre les sauvegardes v2 compatibles vers v3. La broche d’Aurun rejoint la Malle si une Parure était équipée. Si les deux joueurs possédaient la même relique, le second reçoit l’autre relique du même emplacement sur son porteur. Une relique abandonnée reste exclue du butin.
- `Relics` et `RelicBearerId` sont des projections pour l’écran historique. Les anciennes commandes restent lisibles. Les nouvelles interfaces utilisent les instances.
- Razolnilas donne +3 Atq ou +5 à Thierry. La frappe de colonne reste une piste sans chiffrage validé. Le Sceau et l’Orbe incluent les effets proposés au §3.2.
