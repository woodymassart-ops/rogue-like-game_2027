# #115 et #116 — Effets sur la durée et bestiaire élargi

Claude, 15 décembre 2026. Demandes de Woody : « penser des mécaniques de dots et hots, genre poison, brûlure, corruption » et « augmenter le bestiaire des adversaires et leurs effets ».

## 1. Aujourd'hui

- Le moteur connaît 16 effets instantanés (dégâts, soin, bouclier, étourdissement, mana, provocation, charme…) mais **aucun effet qui dure** : Brasier et Vapeurs ont été simplifiés en coups uniques pour cette raison.
- Le bestiaire tient en **une dizaine d'adversaires** (squelettes, slimes, Spectre, Alchimiste, Ysold, le duc Varimas, les pièces d'ébène). Les rounds se ressemblent entre deux boss.

## 2. #115 — Effets sur la durée (moteur)

Un état par unité, appliqué **à chaque action de l'unité qui le porte** (même rythme que la mana), en entiers, déterministe.

| Effet | Ce qu'il fait | Cumul | Contre |
|---|---|---|---|
| **Poison** | X dégâts par action, **ignore l'armure** | Les doses s'additionnent (jusqu'à 10), durée commune rafraîchie | Soin : retire 1 dose par soin reçu |
| **Brûlure** | X dégâts par action, **réduit les soins reçus de 50 %** | Ne se cumule pas : la plus forte reste | Bouclier : absorbe la brûlure |
| **Corruption** | X dégâts par action ; à la fin, **le total infligé est volé en mana** par celui qui l'a posée | Une seule par lanceur | Éveil ou purification |
| **Régénération** | X PV rendus par action | La plus forte reste | Brûlure (soins réduits) |
| **Saignement** (adversaires) | X dégâts à chaque **attaque** de la cible | Doses jusqu'à 5 | Bouclier |

| **Accélération** (demande de Woody) | L'unité agit plus souvent : +30 % de vitesse (VIT) pendant X actions | La plus forte reste | Ralentissement (s'annulent) |
| **Ralentissement** (demande de Woody) | L'unité agit moins souvent : −30 % de vitesse pendant X actions ; jamais en dessous de la moitié de sa vitesse de base | La plus forte reste | Accélération |

Accélération et Ralentissement passent par la vitesse que le moteur utilise déjà pour l'ordre des actions (tics) : pas de nouveau calendrier, et l'aperçu de l'ordre des tours se met à jour. Exemples : Givre (case de terrain) ralentit ; la Taverne ou un Éveil peuvent accélérer ; Racines (Terre + Nature) peut devenir un ralentissement de zone au lieu d'un étourdissement court.

- **Lisibilité** : une petite icône et un chiffre sous la barre de vie (dose ou durée), une couleur par effet (vert poison, orange brûlure, violet corruption, rose régénération), et des chiffres flottants de la même couleur.
- **Combinaisons rendues complètes** : Brasier (Flamme + Poison) pose Brûlure + Poison ; Vapeurs (Flamme + Abyssal) pose une Brûlure de zone ; Corruption (Néant + Poison) devient la vraie Corruption.
- **Recrues** : 4 à 6 compétences existantes passent sur ces effets, sans nouvelle recrue (Fée → Régénération, recrues Poison et Flamme → Poison et Brûlure, Néant → Corruption).
- **Familles** : un deuxième palier peut s'appuyer dessus (Poison 4 : les doses durent 2 actions de plus).
- Base des talents futurs (dégâts et soins sur la durée dans l'arbre du héros) et des cases de terrain (Braises, Source).

### Pistes supplémentaires · mise à jour #121 (Codex, 15 décembre 2026)

Les quatre premiers effets sont intégrés aux Ultimes. Les durées comptent les tours de la cible, y compris le tour perdu. Les autres lignes restent des pistes.

| Effet | Idée | Pourquoi |
|---|---|---|
| **Marque** | Peikko marque la zone après les dégâts, +25 % reçus pendant 2 actions. La nouvelle Marque remplace la précédente. | Crée du focus : en duo, un joueur marque, l'autre frappe |
| **Lien d'âme** | Le Golem et son adversaire partagent les dégâts 50/50 pendant 2 actions de la cible | Le lien cesse à la première mort ou au prochain lien de l’un des deux |
| **Mutisme** | La Charge du Chevalier noir bloque les gains de mana et les Ultimes de la colonne pendant 1 action | Le mana acquis reste disponible. Le Silence de fin de combat garde son nom. |
| **Gel** | Ipapip fait perdre sa prochaine action à une cible à distance | Immunité pendant les 3 actions suivantes. Un Gel déjà actif ne se prolonge pas. |
| **Peur** | La cible recule d'un rang et n'attaque pas à sa prochaine action | Joue avec le placement et le terrain |
| **Vol de vie** | Une part des dégâts infligés revient en PV | Simple, utile aux recrues de mêlée isolées |
| **Épines** | Renvoie X dégâts à chaque attaque reçue au corps à corps | Punit les compositions de mêlée, déjà prévu pour le Golem |
| **Exécution** | Achève une cible sous 15 % de PV | Fin de combat plus nette, récompense le focus |
| **Contagion** | À la mort d'une unité empoisonnée, ses doses passent à sa voisine | Rend le Poison stratégique contre les groupes (rats, slimes) |
| **Fureur** | +ATQ à chaque tranche de 25 % de PV perdus | Personnages « dos au mur », lisible |
| **Relais de mana** | Quand une recrue lance son Ultime, une recrue alliée de l'autre joueur gagne 15 mana | Enchaînements d'Ultimes en coop, va avec l'Assistance |

À évaluer en duo, le partage avec un allié. Contagion et Épines restent à étudier.

## 3. #116 — Bestiaire élargi

Objectif : **6 à 8 adversaires par acte**, chacun avec une idée simple qui oblige à adapter sa composition ou son placement.

### Acte 1 — Le Manoir des Haukke (morts-vivants, serviteurs)
| Adversaire | Idée |
|---|---|
| Squelette guerrier / archer (existants) | Base |
| **Goule** | Ses attaques posent Saignement |
| **Chandelier hanté** | Rang arrière, Brûlure de zone faible |
| **Majordome spectral** | Provoque et protège l'allié le plus faible (bouclier) |
| **Nuée de rats** | 3 petites unités rapides, meurent vite, se multiplient si on tarde |

### Acte 2 — La Crypte (poisons, corruption)
| Adversaire | Idée |
|---|---|
| Slime / petit slime (existants) | Se divise |
| **Araignée des tombes** | Poison qui se cumule vite |
| **Prêtre corrompu** | Corruption sur ta recrue la plus chargée en mana |
| **Golem d'ossements** | Gros PV, armure, Éclats d’os puis Lien d’âme bidirectionnel (#121) |
| **Feu follet** | Esquive, Régénération des alliés |

### Acte 3 — Les Hauteurs du duc (élites, magie)
| Adversaire | Idée |
|---|---|
| Pièces d'ébène (existantes) | Déplacements |
| **Chevalier noir** | Charge la colonne en face et inflige Mutisme. Reste sensible aux étourdissements (#121) |
| **Sorcière de sang** | Se soigne de ses Saignements, sacrifie un allié pour son Ultime |
| **Gargouille** | Pierre la première fois qu'elle tomberait (Détour ennemi) |
| **Héraut du duc** | Renforce tous les ennemis tant qu'il est en vie (à tuer en priorité) |

### Mini-boss (rounds 7 et 14)
Chaque mini-boss a **deux phases** : à 50 % de PV, il change de compétence et révèle une case de terrain. Exemple : le Chandelier-mère (acte 1) passe de Brûlure en ligne à un incendie qui embrase deux cases.

## 4. Production

1. #115 Moteur des effets sur la durée, affichage, Brasier/Vapeurs/Corruption complets, 4 à 6 compétences converties, tests (empreintes des combats de référence à mettre à jour, issues inchangées ou justifiées).
2. #116 Sprites des 13 nouveaux adversaires (même pipeline que les recrues : route_media, Codex puis Antigravity ; IA à déclarer sur Steam), puis leurs données et compositions de rounds, simulation 1 000 parties pour garder 35 à 45 % de victoires du bot.
