# AUDIO — Identité sonore, liste des sons, mixage

Responsable : agent `audio-designer`. Créé le 2026-12-12 (tâche #017).
Le cahier des charges initial reste une proposition. La section #164 décrit le comportement du prototype au 17 décembre 2026.
Sources lues : `AGENTS.md`, `docs/GDD.md`, `docs/DECISIONS.md` (DA « Celeste × NecroDancer », ton doux-amer), `docs/sources/INSPIRATIONS.md`, le skill `audio-design`, et `CombatEvent.cs` (types d'événements du journal de combat).

Règles de ce document : tout ce qui sonne est déclenché **dans la couche présentation** (`RogueLikeGame.UI` ou un futur assembly audio), jamais depuis `RogueLikeGame.Gameplay`. Le moteur n'émet que des événements ; l'audio y réagit. Le hasard des variations de sons (choix d'un clip, hauteur) utilise un générateur **non lié à la graine de la run** : il ne doit jamais influencer ni être confondu avec le déterminisme du moteur.

## #177 · Priorités en combat · 18 décembre 2026

Ces réglages complètent le mixage #164. `CombatReplay.Intensity` classe chaque événement. La salve prend le niveau le plus élevé. La mise en place et les mises à jour de compteurs restent silencieuses.

| Niveau | Lecture et mixage |
|---|---|
| 1 | Nombre local, flash limité et aucune secousse ordinaire. Le coup léger perd 4 dB et le petit soin 3 dB. La position stéréo suit le camp de la cible. |
| 2 | À partir de 25 % des PV max, le coup devient lourd. Critique, protection et contrôle ont leurs propres repères. Une salve joue une seule frappe principale. Le tintement grave du bouclier et « Bloc » signalent aussi les absorptions partielles. |
| 3 | Ultime, combinaison ou mort du héros ou du boss. L’annonce et l’accent passent devant les sons secondaires, abaissés de 7 dB pendant 480 ms, retour progressif compris. |
| 4 | Deuxième phase, victoire contre un gardien ou victoire après un passage à un contre au moins trois hors invocations. Annonce prolongée, musique atténuée et sons secondaires abaissés de 10 dB pendant 850 ms. |

Le bouton de retenue donne le signal du héros dès que son Ultime figure parmi les trois prochains tours. Le son `UltReady` est plus aigu et discret. La programmation utilise `RunReady`, la libération `FamilyTier` et la combinaison `CmbCombo` à la hauteur de son élément. Le bandeau allié regroupe les noms de l’Ultime et de la combinaison.

Le Voile au quart ou moins de son maximum ou un ennemi vivant en deuxième phase relève progressivement la musique de 2 dB. La sortie du danger ou le résultat ramène le gain à zéro. Les curseurs du joueur restent inchangés. Les limites de répétition et les atténuations suivent le temps réel à toutes les vitesses.

## #164 · Mixage du prototype

Le prototype réutilise la banque existante. Aucun nouveau son à produire pour cette passe. Les valeurs ci-dessous décrivent `PrototypeAudio` et priment sur les intentions de mixage plus bas. Voir aussi la [recette du ressenti](design/ressenti.md).

| Moment | Ce qu’on entend |
|---|---|
| Coup | Prises sans répétition immédiate. Variation de hauteur de ±6 % sur le coup lourd, ±5 % sur le critique. À vitesse normale, le critique baisse la musique de 2 dB pendant 160 ms, au plus une fois toutes les 800 ms. |
| Ultime | `UltCast` accompagne l’annonce. `UltImpact` baisse la musique de 3 dB pendant 280 ms. |
| Combat dense | 16 voix d’effets. Trois impacts simultanés, doublures incluses. Un impact principal plus prioritaire remplace le plus faible des trois. Deux soins et deux sons de statut au maximum par catégorie. À saturation, le survol et les doublures cèdent la place. |
| Boutique et fusion | `ShopBuy` varie de ±4 % avec une montée sur les achats rapides. À 405 ms, les deux étoiles font tinter `RunGlimmer` à ×1,33. Les trois étoiles commencent par `UltImpact` et une fusion grave, puis `BoardRankUp` à 405 ms et une lueur à 520 ms. |
| Éveil | `UltReady` grave puis `StsBoon` à ×1,26 après 110 ms. Baisse de musique de 3 dB sur 550 ms. |
| Carte et niveau | Le clic monte de 6 % par XP de la salle. Lors d’un passage de niveau au bilan ordinaire, `BoardRankUp` et `UltReady` se répondent à 620 et 760 ms. |
| Récompenses | Les lueurs suivent jusqu’à huit notes espacées de 90 ms à partir de 1,2 s. Les Archives suivent jusqu’à dix notes après le jingle final. Un clic sur le bilan final termine le décompte. |

Le générateur local de la banque part de 41729. Une même suite d’appels audio rejoue les mêmes tirages. Les survols et la disponibilité des voix peuvent changer cette suite. Aucune consommation du générateur de combat. Les baisses de musique utilisent la plus forte atténuation active et conservent les réglages du joueur.

---

## 1. Identité musicale

### 1.1 Trois pistes proposées (Woody choisit)

| Piste | Palette | Pour | Contre |
|---|---|---|---|
| **A. Hybride 16 bits chaleureux (recommandée)** | Synthés de style console 16 bits (pulse, triangle, bruit) **mêlés à des timbres acoustiques échantillonnés** : piano, luth ou guitare nylon, flûte, violoncelle, glockenspiel ; percussions sèches | Colle à *Celeste* (piano, nappes, émotion) et à *NecroDancer* (basse qui pulse, rythme marqué) ; doux-amer facile à écrire ; économique et très lisible sur haut-parleur de téléphone | Demande un compositeur qui maîtrise les deux mondes |
| **B. Chiptune pur** | Canaux type NES/Game Boy (2 pulses, triangle, bruit), tracker | Cohérent avec le pixel art, très peu coûteux, léger à stocker, génération possible en tracker (Furnace, FamiTracker) | Fatigue l'oreille sur 45 à 60 min ; la mélancolie « FF10 » passe moins bien |
| **C. Orchestral léger** | Cordes de chambre, piano, harpe, cor, chœur doux, sans synthé | Émotion maximale, ton « épopée » | Risque de décalage avec un pixel art trapu à gros contours ; bibliothèques coûteuses ; lourd sur mobile |

**Recommandation : A.** Le chiptune sert de **squelette rythmique** (basse, arpèges, percussions), l'acoustique porte **la mélodie et l'émotion**. Les timbres 16 bits parlent à l'œil pixel art ; le piano et la flûte portent le doux-amer.

### 1.2 Identité commune

- **Tonalité** : modes mineurs et dorien, avec des résolutions volontairement ouvertes (finir sur une quinte ou une sixte plutôt que sur la tonique). Un monde magnifique qui s'éteint : la douceur domine, jamais le sinistre pesant.
- **Instruments de l'équipe** (le « gentil ») : piano doux, luth, flûte, glockenspiel, basse triangle. **Instruments de la menace** (l'Église, le Silence, les boss) : orgue, clavecin désaccordé, cordes graves, chœur synthétique étouffé.
- **Deux motifs récurrents** (écrits en degrés pour rester indépendants de la tonalité) :
  - **Motif « Lueur »** (l'éther, l'espoir) : 4 notes ascendantes 1 – 2 – ♭3 – 5, joué au glockenspiel ou à la flûte, la dernière note tenue et ouverte. Revient à l'avant-poste, dans la victoire et dans la fin.
  - **Motif « Silence »** (la calamité) : 3 notes descendantes 5 – ♭3 – 1, la dernière **courte puis suivie d'un vrai silence**. Revient dans le combat et le boss, et sert de matière à l'écran de défaite.
- **Le Silence est un outil sonore** : plus les vagues du Silence avancent (`SilenceTick`), plus la musique **perd ses aigus** (filtre passe-bas progressif) et son volume de nappes. Si le Voile tombe, la musique s'éteint complètement. Aucune autre œuvre n'est citée : on reste à l'esprit, jamais à la mélodie (règle de `INSPIRATIONS.md`).
- **Référence NecroDancer, en esprit seulement** : une basse qui pulse régulièrement, des phrases en boucle courte, un battement qu'on sent. Le combat étant au tour par tour, la musique **n'est pas synchronisée** sur les actions ; elle donne seulement une pulsation de fond.
- **Sobriété** : 45 à 60 min de jeu. Boucles de 90 s à 2 min minimum, thèmes qui **se taisent** par moments (la phase de préparation peut descendre à une seule nappe), pas de mélodie principale constante.

### 1.3 Un thème par lieu

| Thème | Usage | Tempo / mesure | Instruments | Intention et motifs | Boucle | Durée |
|---|---|---|---|---|---|---|
| **M-MENU « Les lueurs »** | Menu principal | 72 BPM, 4/4 | Piano seul, glockenspiel, nappe douce | Présente le motif Lueur, très simple, pour entendre « le jeu » en 10 secondes | Oui | 1 min 30 |
| **M-HALTE « L'avant-poste »** | Phase de préparation (boutique, placement) : le thème le plus entendu | 84 BPM, 6/8 (balancé) | Luth ou guitare nylon, flûte, contrebasse douce, petit hochet ; fond de taverne discret | Chaleureux, un feu dans la nuit ; mélodie rare, beaucoup d'air ; **dérive** : 2 variantes A/B pour ne pas lasser | Oui | 2 min × 2 variantes |
| **M-MANOIR « Le Manoir des Haukke »** | Cartes du monde-épreuve 1 : intermèdes et carte de round (si l'écran existe) | 96 BPM, 3/4 lent | Clavecin légèrement désaccordé, orgue, violoncelle, piano à queue lointain | Le décor du duc : élégance dérangée, valse trop lente ; sert de base au boss | Oui | 1 min 30 |
| **M-COMBAT « Le choc des rangs »** | Tous les combats normaux et l'élite | 112 BPM, 4/4 | **4 couches** (voir §1.4) : basse triangle, arpèges pulse, percussions sèches, lead flûte/pulse | Motif Silence en sous-couche ; rythme porté par la basse sans devenir agressif ; **jamais** de mélodie qui monopolise | Oui, 32 mesures | 1 min 10 |
| **M-ELITE « Ysold »** | Round 6 (variante du combat) | 112 BPM | Mêmes stems que M-COMBAT + chant féminin synthétique charmeur sur la couche 3 | Annonce la menace du Charme ; même boucle que le combat pour économiser la production (seule la couche 3 change) | Oui | 1 min 10 |
| **M-VARIMAS « Échec et mat »** | Round 7, boss Varimas, duc des Haukke | 138 BPM, 3/4 (valse accélérée) | Clavecin, orgue, cordes graves, chœur étouffé, pulses saturés légers | Une partie d'échecs : thème en deux phases (voir ci-dessous). Motif Silence au chœur | Oui, 2 phases | 2 min |
| **M-VICTOIRE « La lueur tient »** | Fin de combat gagné (jingle) et victoire finale de run | 84 BPM | Piano, flûte, cordes | **Jingle de combat** : 4 s, motif Lueur résolu. **Victoire de run** : 45 s, doux-amer (ouverture lumineuse, derniers accords en retenue, la perte a un prix) | Non | 4 s / 45 s |
| **M-DEFAITE « Le Silence »** | Voile à zéro | 60 BPM | Piano très seul, nappe qui s'éteint | Le motif Silence, puis le **vrai silence** de 3 s avant l'écran de score. Tristesse tranquille, pas d'humiliation | Non | 20 s |

**Boss Varimas, en deux phases** (comptage sur la frise d'initiative, pas sur un chronomètre) :
- **Phase 1** (Varimas > 50 % PV) : valse élégante ; clavecin et basse seuls plus la couche percussion.
- **Phase 2** (≤ 50 % PV, ou après le premier « Coup du roi ») : l'orgue et le chœur entrent, la valse accélère par ajout de couches (pas de changement de tempo : on reste sur la même grille pour pouvoir enchaîner sans coupure).
- **Stingers** (courts, synchronisés sur la mesure) : « Coup du roi » (échange de deux unités) = 2 accords descendants de clavecin ; « Échec et mat » (Ultime de Varimas) = montée de cordes de 1,5 s puis arrêt net avant l'impact.

### 1.4 Comment la musique réagit au combat (couches adaptatives)

Principe : **un seul morceau découpé en stems** (4 couches de même durée et de même grille), joués ensemble et dont on **monte ou baisse les volumes**. Pas de changement de morceau en plein combat : seulement des couches et des stingers.

| Couche | Contenu | Entre quand (intensité) |
|---|---|---|
| **L0 — Pouls** | Basse triangle et nappe | Toujours, dès `CombatStarted` |
| **L1 — Arpèges** | Arpèges pulse, harmonie | Dès la première action (`TurnStarted`) |
| **L2 — Rythme** | Percussions sèches (kick, caisse claire légère, hochet) | Intensité ≥ 35 % |
| **L3 — Lead** | Mélodie flûte / pulse (motif Silence puis motif Lueur) | Intensité ≥ 65 % ou Ultime en cours |

**Valeur d'intensité (0 à 100)**, recalculée par la présentation à chaque événement et lissée sur 2 s :
- + part des PV perdus (alliés et ennemis confondus) : de 0 à 40 ;
- + nombre d'unités déjà tombées sur le total (`UnitDied`) : de 0 à 30 ;
- + 10 par Ultime lancé récemment (décroît en 6 s) ;
- + 20 dès qu'une `SilenceTick` a lieu, puis ajout progressif par vague ;
- **hystérésis** : une couche entre à son seuil et ne sort que 15 points plus bas, pour qu'elle ne clignote pas.

**Stingers** (une phrase courte, calée sur la mesure suivante) : `UnitDied` d'un allié (soupir bref, évite la répétition : une fois par 5 s au maximum), Ultime annoncé (montée de 1 s), `SilenceTick` (le motif Silence au piano, 3 notes).
**Fin de combat** : `CombatEnded` fait chuter les couches en 1 s, puis le jingle de victoire (4 s) ou la descente de défaite ; la musique de préparation reprend ensuite par un **fondu de 1,5 s** (pas de coupure).
**Silence (filtre)** : chaque `SilenceTick` baisse la coupure du passe-bas de la couche musique de ~20 %, jusqu'à 1,5 kHz ; remonte au prochain combat.

**Technique Unity** : les 4 stems sont des `AudioSource` démarrés au **même `AudioSettings.dspTime`** via `PlayScheduled`, avec des clips de longueur identique à l'échantillon près. Un `AudioMixerSnapshot` (« Combat », « Halte », « Boss », « Silence ») règle les volumes de couches ; les transitions se font en fondu de 0,5 à 2 s. Aucune couche n'est démarrée plus tard : elles tournent toutes, muettes ou audibles, pour éviter toute dérive.

---

## 2. Effets sonores

### 2.1 Conventions

- **Fichier** : `sfx_<famille>_<nom>_<nn>.ogg`, minuscules, sans accent. Famille : `shop`, `board`, `ui`, `cmb` (combat), `ult` (Ultime), `sts` (statut), `run`, `amb`. Exemple : `sfx_cmb_hit_light_01.ogg`. Musiques : `mus_<nom>[_<stem>].ogg`.
- **Format source** : WAV 44,1 kHz, 16 bits (mono pour les effets, stéréo pour musique et ambiances) ; import Unity en Vorbis (voir §3.4).
- **Priorité** : **P1** = indispensable au playtest ; **P2** = nécessaire à la version complète du prototype ; **P3** = confort ou plus tard.
- **Variations** : nombre de clips différents tirés au hasard (sans répéter le dernier). « 3 + hauteur ± 4 % » veut dire 3 clips avec une variation de hauteur aléatoire en plus.
- **Rattachement** : colonne « Déclencheur » = événement du journal de combat (`CombatEventType` ou drapeau de `CombatEvent`) ou action d'UI. Les actions de boutique, de placement et de run **ne sont pas dans le journal de combat** : la présentation les déclenche à la validation de la commande.
- **Hiérarchie** : le retour sonore d'une action du joueur (acheter, fusionner, critique) est **plus fort et plus net** que le bruit ambiant du combat.

### 2.2 Combat (déclenchés par le journal)

| Fichier suggéré | Déclencheur | Description | Prio | Var. |
|---|---|---|---|---|
| `sfx_cmb_start_01` | `CombatStarted` | Bref « vrombissement » ascendant de 0,8 s (le rideau se lève), suivi d'un silence | P1 | 1 |
| `sfx_cmb_unit_place_01..` | `UnitPlaced` (départ) | Petit « pop » doux ; en séquence rapide à intervalle de 60 ms pour les unités des 2 camps (cap à 6 par seconde) | P2 | 3 + hauteur |
| `sfx_cmb_turn_tick_01` | `TurnStarted` | **Quasi inaudible** (clic discret) ; seulement pour l'unité du joueur, sinon rien (le combat doit rester sobre) | P3 | 1 |
| `sfx_cmb_skill_cast_01..` | `SkillUsed` (emplacement Offensif, Défensif) | Souffle court de lancement (distinct de l'impact) : léger, 0,2 s ; on privilégie le son d'**impact** | P2 | 3 |
| `sfx_cmb_swing_light_01..` | `SkillUsed`, attaque physique légère | Fouet d'arme, courte | P1 | 4 + hauteur |
| `sfx_cmb_swing_heavy_01..` | `SkillUsed`, attaque physique lourde (Ignaf, Raider Brok) | Mouvement ample et grave | P2 | 3 |
| `sfx_cmb_shot_01..` | `SkillUsed`, attaque à distance (lance, bombe, clé lancée) | Sifflement bref | P2 | 3 |
| `sfx_cmb_magic_cast_01..` | `SkillUsed`, attaque magique (Dorchadas, Dagslys, Karolos) | Note douce montante + scintillement | P2 | 3 |
| `sfx_cmb_hit_light_01..` | `Damage` normal, dégâts < ~15 % PV max de la cible | Impact sec et net | **P1** | 4 + hauteur |
| `sfx_cmb_hit_heavy_01..` | `Damage` normal, dégâts ≥ ~15 % PV max | Impact plus grave, avec léger souffle | **P1** | 4 + hauteur |
| `sfx_cmb_hit_crit_01..` | `Damage` + drapeau `Critical` | Impact **brillant** : coup + éclat métallique + petite montée ; clairement distinct de l'impact normal (retour demandé par le rôle) | **P1** | 3 |
| `sfx_cmb_hit_shield_01..` | `Damage` avec `Absorbed` > 0 | Choc sourd + cliquetis de bouclier ; si tout est absorbé (Amount = 0) : seulement le son de bouclier | **P1** | 3 |
| `sfx_cmb_hit_silence_01` | `Damage` + drapeau `Silence` (vague du Silence) | Pas un coup : un « souffle sans écho », mat, très peu d'aigus, long de 1 s ; accompagne le stinger Silence | P1 | 1 |
| `sfx_cmb_heal_01..` | `Heal` | Carillon doux et ascendant (glockenspiel), 0,5 s | **P1** | 3 |
| `sfx_cmb_shield_gain_01..` | `ShieldGained` | Tintement sourd, « bouclier qui se ferme » | P1 | 3 |
| `sfx_cmb_mana_gain_01` | `ManaChanged` positif | Petit blip très discret ; **désactivé** en lecture rapide (trop fréquent) | P3 | 1 |
| `sfx_cmb_mana_drain_01` | `ManaChanged` négatif (vol, vidage : Nox, Dorchadas) | Aspiration brève descendante | P2 | 2 |
| `sfx_cmb_stun_01` | `Stunned` | Choc + tintement étourdi (« ding » étouffé) | P1 | 2 |
| `sfx_cmb_move_swap_01` | `PositionChanged` | Glissement bref (pièce d'échecs qui glisse, pour le Coup du roi : plus marqué) | P2 | 2 |
| `sfx_cmb_summon_01` | `Summoned` | Apparition : « pouf » de fumée + scintillement | P1 | 2 |
| `sfx_cmb_death_unit_01..` | `UnitDied` (unité alliée) | Chute courte + petite lueur qui s'élève (clin d'œil aux lueurs d'éther) | **P1** | 3 |
| `sfx_cmb_death_enemy_01..` | `UnitDied` (unité ennemie) | Disparition plus sèche + tintement de récolte (ses lueurs) | **P1** | 3 |
| `sfx_cmb_death_boss_01` | `UnitDied` (boss Varimas) | Long : cordes qui retombent, vitre qui se brise, silence | P2 | 1 |
| `sfx_cmb_stat_up_01` | `StatChanged` positif | Montée courte (arpège 3 notes) | P2 | 2 |
| `sfx_cmb_stat_down_01` | `StatChanged` négatif (chanson moqueuse, etc.) | Descente courte | P2 | 2 |
| `sfx_cmb_defensive_fail_01` | `DefensiveFailed` | « Pff » d'échec, léger, une seule fois par combat | P2 | 1 |
| `sfx_cmb_end_01` | `CombatEnded` | Roulement bref avant le jingle de fin (voir musique) | P1 | 1 |
| `mus_victory_jingle` | `CombatEnded`, Outcome = Victory | Jingle de victoire (4 s, voir §1.3) | **P1** | 1 |
| `mus_draw_jingle` | `CombatEnded`, Outcome = Draw | Jingle neutre (2 s), ni victoire ni défaite : « défaite atténuée » | P2 | 1 |
| `mus_defeat_jingle` | `CombatEnded`, Outcome = Defeat | Descente courte (3 s) puis silence ; liaison avec M-DEFAITE | **P1** | 1 |

### 2.3 Statuts et immunités

| Fichier suggéré | Déclencheur | Description | Prio | Var. |
|---|---|---|---|---|
| `sfx_sts_taunt_01` | `StatusApplied` (Taunt) | Cri / cor court, « regarde-moi » | P2 | 2 |
| `sfx_sts_stealth_01` | `StatusApplied` (Stealth) | Souffle de fumée inversé, disparition | P2 | 2 |
| `sfx_sts_charm_01` | `StatusApplied` (Charm) | Chant sirène-synthé, trois notes descendantes séductrices, 1 s (clé du round 6) | **P1** | 1 |
| `sfx_sts_negate_up_01` | `StatusApplied` (HitNegation, UltimateWard) | Voile qui se pose : « shing » léger | P2 | 2 |
| `sfx_sts_negated_01` | `EffectNegated` | **Parade** : tintement clair de métal, très distinct d'un impact ; l'effet n'a pas eu lieu | **P1** | 3 |

### 2.4 Ultimes (annonce et impact)

Les Ultimes sont **les** moments forts : annonce sonore sur la frise, puis effet. Le son de l'annonce se déclenche quand l'icône d'Ultime s'allume sur la frise (jauge pleine) ; l'effet quand `SkillUsed` porte l'emplacement Ultime.

| Fichier suggéré | Déclencheur | Description | Prio | Var. |
|---|---|---|---|---|
| `sfx_ult_ready_01` | Jauge d'Ultime pleine (frise) | Montée de 0,7 s, claire ; **annonce** : on entend que ça arrive | **P1** | 1 |
| `sfx_ult_cast_01..` | `SkillUsed`, emplacement Ultime | Whoosh lourd + note tenue qui monte ; déclenche le **ducking** de la musique | **P1** | 2 |
| `sfx_ult_impact_01..` | `Damage` juste après l'Ultime | Gros impact : sub-bass + éclat ; remplace ou s'ajoute à l'impact normal | P1 | 2 |
| `sfx_ult_brok_whirl_01` | Ultime Raider Brok (Tourbillon enragé) | Rotation de hache, souffle tournant | P3 | 1 |
| `sfx_ult_ignaf_quake_01` | Ultime Ignaf (Éboulement) | Grondement de roche + chute de blocs | P3 | 1 |
| `sfx_ult_nox_teleport_01` | Ultime Nox | Disparition + réapparition + coup (3 temps rapides) | P3 | 1 |
| `sfx_ult_dagslys_dawn_01` | Ultime Dagslys (Aube) | Accord montant de glockenspiel + chœur doux | P3 | 1 |
| `sfx_ult_karolos_call_01` | Ultime Miguel Karolos | Grave sous-marin, profondeurs, + bulles | P3 | 1 |
| `sfx_ult_varimas_checkmate_01` | Ultime Varimas (Échec et mat) | Montée de cordes de 1,5 s, **arrêt net**, impact sec de pièce posée | P2 | 1 |
| `sfx_ult_varimas_king_01` | « Coup du roi » (échange de deux unités) | Pièce d'échecs qui claque deux fois ; couplé au stinger musical | P2 | 1 |

Les sons spécifiques aux 10 unités (Ultimes en P3) ne sont **pas nécessaires** au playtest : les Ultimes utilisent d'abord le jeu générique `sfx_ult_cast` + `sfx_ult_impact`.

### 2.5 Boutique, plateau et run (hors journal, déclenchés par les commandes)

| Fichier suggéré | Déclencheur (action) | Description | Prio | Var. |
|---|---|---|---|---|
| `sfx_shop_buy_01..` | Achat réussi | Pièce qui tombe + tintement ; **plus satisfaisant** que le reste de la boutique | **P1** | 3 |
| `sfx_shop_sell_01..` | Vente | Pièces qui s'échangent, ton plus léger | **P1** | 3 |
| `sfx_shop_reroll_01..` | Relance | Roulement de cartes ou de dés, 0,4 s | **P1** | 3 |
| `sfx_shop_lock_01`, `sfx_shop_unlock_01` | Verrouillage et déverrouillage | Cadenas qui se ferme (grave) / s'ouvre (aigu) | P2 | 1 chacun |
| `sfx_shop_denied_01` | Lueurs insuffisantes, banc plein, rang de l'avant-poste atteint | Buzz doux de refus (jamais agressif), 0,2 s ; joue **avec** un retour visuel | **P1** | 1 |
| `sfx_shop_refresh_01` | Nouvelle boutique à la phase de préparation | Rideau qui s'ouvre, discret | P2 | 1 |
| `sfx_shop_income_01` | Revenu de lueurs en début de préparation | Montée de petits tintements proportionnelle au gain (le décompte se lit à l'oreille) | P2 | 2 |
| `sfx_shop_interest_01` | Intérêts | Tintement plus aigu à la fin du décompte | P3 | 1 |
| `sfx_board_pickup_01` | Prise d'une unité (glisser) | Petit « clic » doux | **P1** | 2 |
| `sfx_board_drop_01..` | Pose valide d'une unité sur une case | « Toc » de pion sur une planche | **P1** | 3 |
| `sfx_board_drop_invalid_01` | Pose impossible | Retour élastique + refus léger | P2 | 1 |
| `sfx_board_fusion_01` | Fusion de 3 exemplaires (★ → ★★) | **Très marqué** : montée en 3 temps, éclat, brève fanfare de 1,2 s ; on doit entendre qu'une fusion a eu lieu | **P1** | 1 |
| `sfx_board_fusion3_01` | Fusion ★★ → ★★★ | Même signature, plus ample (accord complet) | P2 | 1 |
| `sfx_board_rank_up_01` | Montée du rang de l'avant-poste | Fanfare courte + bois qui s'agrandit | P2 | 1 |
| `sfx_board_synergy_01` | Palier de synergie activé | Accord scintillant, une couleur par élément si possible (P3) | P2 | 1 |
| `sfx_board_item_equip_01` | Équipement d'un objet | « Clic » métallique + lueur | P2 | 2 |
| `sfx_run_hero_power_01` | Pouvoir de héros utilisé | Note chaude + souffle, propre au héros (Aurun : éther) | P2 | 1 |
| `sfx_run_ready_01` | Bouton « Prêt » validé | Cloche ou gong très bref ; **c'est la clé qui lance le combat** | **P1** | 1 |
| `sfx_run_round_start_01` | Début de round (bannière) | Cor bref + roulement ; une version « élite » et « boss » plus longues | P2 | 3 (normal, élite, boss) |
| `sfx_run_loot_01` | Choix de butin (3 objets) et sélection | Apparition de 3 lueurs, puis confirmation | P2 | 2 |
| `sfx_run_glimmer_01..` | Récolte de lueurs de fin de combat (une par ennemi tombé) | Tintements ascendants rapprochés ; cap à 8 par seconde | **P1** | 3 + hauteur |
| `sfx_run_veil_loss_01` | Perte de Voile | Cloche étouffée et déchirure de voile, grave ; **ressenti = perte** | **P1** | 2 |
| `sfx_run_veil_low_01` | Voile en danger (≤ 25 %) | Battement lent, discret, à chaque début de préparation | P3 | 1 |
| `sfx_run_victory_01` | Victoire de run | Voir `M-VICTOIRE` (musique) | P2 | 1 |
| `sfx_run_save_01` | Sauvegarde automatique de la préparation | Petit « tic » presque inaudible (confirmer sans interrompre) | P3 | 1 |

### 2.6 Interface

| Fichier suggéré | Déclencheur | Description | Prio | Var. |
|---|---|---|---|---|
| `sfx_ui_click_01` | Clic ou toucher sur un bouton | Clic net, doux, grave moyen ; **un seul** son de clic pour tout le jeu | **P1** | 2 + hauteur |
| `sfx_ui_hover_01` | Survol souris (PC uniquement) | Très discret ; désactivé sur mobile | P3 | 1 |
| `sfx_ui_back_01` | Retour, annulation | Clic plus bas que le clic normal | P2 | 1 |
| `sfx_ui_confirm_01` | Confirmation d'un choix important | Deux notes montantes | P2 | 1 |
| `sfx_ui_open_01`, `sfx_ui_close_01` | Ouverture et fermeture de panneau (aperçu ennemi, infobulle d'unité) | Papier qui se déplie / se replie, 0,2 s | P2 | 1 chacun |
| `sfx_ui_tooltip_01` | Appui long ou survol prolongé d'une unité | Petit « pip » | P3 | 1 |
| `sfx_ui_tab_01` | Changement d'onglet (synergies, objets) | Clic léger | P3 | 1 |
| `sfx_ui_slider_tick_01` | Réglage de volume (retour immédiat) | Tick régulier à chaque palier ; sur le curseur d'effets : joue le son lui-même | P2 | 1 |
| `sfx_ui_pause_01` | Pause | Filtre passe-bas progressif sur la musique + petit son | P3 | 1 |
| `sfx_ui_speed_01` | Vitesse de lecture du combat | Tick dont la hauteur monte avec la vitesse | P3 | 1 |

### 2.7 Ambiances (lit sous la musique, très bas)

| Fichier suggéré | Lieu | Description | Prio | Boucle |
|---|---|---|---|---|
| `amb_halte_01` | Avant-poste | Crépitement de feu, bois qui travaille, murmures lointains et vent, **sans mélodie** ; durée 45 s sans coupure audible | P2 | Oui |
| `amb_manoir_01` | Manoir des Haukke | Horloge lointaine, courant d'air, boiseries ; parfois une note de piano seule (hasardeuse, 1 fois toutes les 40 s) | P3 | Oui |
| `amb_combat_01` | Combat | Pas d'ambiance : le combat est porté par la musique et les effets (sobriété) | — | — |

### 2.8 Total

| Priorité | Entrées | Remarque |
|---|---|---|
| **P1** | **36** (dont 3 musiques ou jingles) | Seuls ces sons sont nécessaires pour le playtest |
| P2 | ~38 | Version complète du prototype (7 rounds, boss) |
| P3 | ~16 | Confort, signature des 10 unités, ambiances |

Avec les variations, la liste P1 représente **environ 90 à 100 clips courts** (1 à 8 par entrée). En génération rapide (jsfxr) ou depuis des packs, c'est faisable en une demi-journée.

### 2.9 Anti-fatigue : règles de sobriété en combat

Un combat automatique peut produire 30 à 80 événements par round ; il ne doit pas devenir une bouillie.
- **Limite de polyphonie** : 16 voix pour les effets de combat ; au-delà, les plus faibles (priorité la plus basse, puis les plus anciennes) sont coupées.
- **Plafond par type** : pas plus de 3 `hit_*` simultanés ; 2 `heal` ; 2 voix d'effet (`StsAfflict`, `StsBoon`, `StsFreeze`) simultanées et 1 son d'effet par étape de `Replay` ; 1 `death` ordinaire toutes les 80 ms (les morts simultanées se fondent en une ; `CmbDeathBoss` contourne la fenêtre) ; 1 tick d'effet toutes les 0,25 s en x1 (0,5 s en x2, aucun en x4) sans jamais voler de voix.
- **Priorité de voix** : définie explicitement par son dans `PrototypeAudio.Spec(Sound)` (1 à 10) : boss / fin de run (10) > retours du joueur, Ultime, perte de Voile (9) > critique, combinaison (8) > morts (7) > parade, gel, Silence (6) > impact lourd (5) > impact léger, bouclier (4) > soin, étourdissement, invocation, jauge pleine (3) > effets posés, stats, déplacements, Ronces (2) > ticks, pas (1).
- **Variation** : tirage sans répéter le dernier clip ; hauteur ± 4 % (± 6 % pour les impacts, ± 5 % sur la couche métal du critique, ± 3 % pour les effets, ± 10 % pour les pas, 0 % pour les combinaisons et lueurs) ; volume ± 0,75 dB (± 1 dB sur les combinaisons).
- **Fenêtre de fusion** : si plusieurs `Damage` d'une même zone (`TargetCount` > 1) tombent dans le même instant, on joue **un** impact de zone, pas N impacts (les Ronces `ThornHit` ne fusionnent pas avec l'impact principal).
- **Vitesse x2 ou x4** (`CueGate`) : en x2, impacts légers/lourds/bouclier à -3 dB, bouclier gagné/stats/déplacements à -3 dB, ticks à 1 / 0,5 s, jauge pleine joueur seulement ; en x4, impacts légers/lourds/bouclier à -5 dB (1 / 0,12 s au plus), soin seulement si > 15 % PV max, aucun effet posé sauf Gel et Charme, aucun tick ni bouclier gagné ni stat ni déplacement, jauge pleine joueur seulement. Budget en x4 : 10 départs/s dont 4 réservés aux priorités ≥ 7 ; **critique, mort, Ultime, combinaison, deuxième phase, mort de boss et Silence ne sont jamais coupés ni atténués**.
- **Régulateur de densité** (`CueGate`) : compte les départs de combat sur les 3 dernières secondes ; au-delà de 18, -2 dB sur les priorités ≤ 3 et un impact léger sur deux ignoré ; retour à la normale sous 12.
- **Ducking non cumulatif** : le ducking le plus profond en cours gagne (Ultime -4 dB, fusion ★★ -4, ★★★ -5, rang -3, combinaison -3, deuxième phase -6, mort de boss -8 ; attaque ~80 ms, relâche ~0,5 s).
- **Pas de son pour** les effets déjà actifs sur une cible (cumul/rafraîchissement), les effets/statuts/boucliers/stats de mise en place (`ActionIndex == 0`), l'événement miroir du Lien d'âme, les ticks de mana ordinaires, l'étourdissement répété sur une même cible (1 s) ni les `UnitPlaced`.

---

## 3. Architecture du mixage (Unity)

### 3.1 Bus (groupes de l'Audio Mixer)

```
Master  (limiteur de sécurité en sortie)
 ├─ Music            ← réglage « Musique »
 │    ├─ MusicLayers   (4 stems, pilotés par snapshots)
 │    └─ MusicStingers (jingles, stingers)
 ├─ SFX              ← réglage « Effets »
 │    ├─ SFX_Combat    (impacts, soins, morts, Ultimes)
 │    ├─ SFX_Feedback  (boutique, plateau, fusion, run : retour des actions du joueur)
 │    └─ SFX_Status    (statuts, parades)
 ├─ UI               ← réglage « Interface »
 └─ Ambience         ← réglage « Ambiances »
```

Chaque `AudioSource` a une **sortie** explicite vers un de ces groupes : une source sans groupe contourne les curseurs et les snapshots. Aucun volume n'est réglé « à la main » clip par clip : on joue sur les groupes.

### 3.2 Niveaux de départ (réglés à l'oreille, puis mesurés)

| Groupe | Niveau relatif | Note |
|---|---|---|
| Master | 0 dB, limiteur à -1 dBTP | Marge de sécurité, pas un mixeur |
| Music | -10 dB | Musique en retrait ; elle accompagne, ne couvre pas |
| MusicLayers (L0 à L3) | L0 0, L1 -2, L2 -3, L3 -4 dB | Entrent par snapshots |
| MusicStingers | -6 dB | Jingles de victoire, défaite, stingers de boss |
| SFX_Combat | -6 dB | Les impacts fréquents restent sous le jeu d'actions |
| SFX_Feedback | -3 dB | **Plus fort** que le combat : la réponse à une action du joueur doit toujours s'entendre |
| SFX_Status | -6 dB | |
| UI | -8 dB | |
| Ambience | -20 dB | À peine perceptible ; on la sent en la retirant |

Fichiers sources normalisés à -3 dBFS de crête (le niveau relatif des sons se fait par groupes). Les jingles de victoire et d'Ultime sont mixés plus hauts (+3 dB par rapport aux effets ordinaires).

**Cible de loudness** (skill `audio-design`, Sony ASWG-R001) : intégré **-24 LUFS (±2) sur PC**, **-18 LUFS (±2) sur mobile**, crête vraie ≤ -1 dBTP. À mesurer sur un enregistrement de 2 à 5 minutes (combat complet) avec `ffmpeg ... ebur128=peak=true`.

### 3.3 Ducking

Le ducking utilise un groupe **MusicDuck** inséré entre `Music` et `Master` (on ne touche jamais au volume `Music` réglé par le joueur) : un effet **Duck Volume** sur `MusicDuck`, déclenché par des **Send** depuis `SFX_Combat` (Ultimes), `MusicStingers` et `SFX_Feedback` (fusion).

| Source du ducking | Baisse de la musique | Attaque | Relâche |
|---|---|---|---|
| Annonce / lancement d'Ultime (`sfx_ult_cast_*`) | -4 dB | 10 ms | 400 ms |
| Fusion (`sfx_board_fusion_*`) | -4 dB | 10 ms | 500 ms |
| Jingle de victoire ou défaite | -10 dB (la musique de combat tombe) | 20 ms | 600 ms |
| Stingers du boss (Coup du roi, Échec et mat) | -3 dB | 10 ms | 300 ms |
| Coup critique à ×1 (#164) | −2 dB sur 160 ms, intervalle minimum de 800 ms | 20 ms | 125 ms |

Seuil du Duck Volume à -25 dB, ratio fort, **relâche de 300 à 500 ms** pour éviter l'effet de pompe (le défaut le plus fréquent).

### 3.4 Réglages de volume (joueur)

- **4 curseurs** dans les options : **Principal** (Master), **Musique**, **Effets** (SFX), **Interface** (UI) ; ambiances sous le curseur Effets au départ. Valeur 0 à 1 par pas de 0,05, **réglage par défaut : 0,8** ; **coupure** réelle à 0.
- **Conversion** (règle du skill) : `dB = 20 × log10(valeur²)` (on élève la valeur au carré pour répartir le changement audible sur toute la course). À 0, on coupe franchement (-80 dB). Les noms de paramètres exposés du mixer : `MasterVol`, `MusicVol`, `SfxVol`, `UiVol`.
- **Valeurs conservées** dans les préférences du joueur (PlayerPrefs ou fichier de réglages, pas dans la sauvegarde de run).
- **Prévisualisation** : bouger le curseur Effets joue un son d'impact ; le curseur Interface joue un clic ; le curseur Musique lance un extrait de la musique de la halte.
- **Accessibilité** : option « **Réduire les sons répétitifs** » (limite plus stricte du §2.9) et « **Sons forts atténués** » ; tous les effets ont un équivalent visuel (jamais seulement sonore).
- Autres réglages utiles : « Muet quand la fenêtre n'est pas active » (PC) ; coupure du son quand l'appareil bascule en arrière-plan (mobile).

### 3.5 Le cas du mobile

- **Cible -18 LUFS** : un **snapshot « Mobile »** applique +4 dB au Master (par rapport au PC) et +3 dB de `SFX_Feedback`, et le limiteur de Master reste à -1 dBTP.
- **Petits haut-parleurs** : peu de basses. Ne pas mettre d'information musicale ou d'effet en dessous de 150 Hz ; filtre passe-haut doux à 120 Hz sur `SFX_Combat` et `Music` en snapshot « Mobile ». Le `sub-bass` des Ultimes est doublé d'une harmonique plus haute.
- **Casque / enceinte** : on **ne** fait pas de réglage différent selon la sortie, mais le son stéréo des musiques reste compatible mono (les effets sont mono).
- **Poids** : effets mono Vorbis qualité 0,4 (≈ 70 kbit/s) ; chargés en mémoire, **décompressés au chargement** pour les très courts (< 0,5 s), **compressés en mémoire** pour les autres ; musique stéréo Vorbis qualité 0,5 (≈ 128 kbit/s), **en streaming**. Budget du prototype : **≤ 25 Mo** d'audio au total.
- **Voix** : maximum **16 voix réelles** sur mobile (24 sur PC) ; musique en 4 stems = 4 voix en streaming (c'est le coût fixe).
- **Cycle de vie** : pause (mise en arrière-plan, appel téléphonique) = pause du mixeur et des stems ; reprise = remise en phase de tous les stems au même `dspTime`, pas de démarrage progressif couche par couche.
- **Toucher** : les actions tactiles ont **un son par action**, pas de son de survol (il n'existe pas).
- **Latence** : activer le mode audio « faible latence » où disponible ; les sons de commande (achat, pose) doivent partir **au moment du toucher**, pas à la fin d'une animation.

### 3.6 Architecture logicielle proposée (à valider par Claude Code)

- Dossiers : `Assets/_Project/Audio/{Mixer,Music,SFX,Ambience,Cues}/` ; `Cues` contient des **ScriptableObjects** `AudioCue` (liste de clips, groupe de sortie, hauteur et volume aléatoires, priorité, plafond). Aucun nom de fichier n'est écrit dans le code.
- Code : un composant `AudioDirector` (musique, snapshots, ducking, curseurs) et un `CombatAudioReactor` qui **lit le journal** (`CombatEvent`, via `CombatReplay`) et appelle des `AudioCue`. Ces deux composants vivent côté présentation.
- **Dépendances** : `DECISIONS.md` fige les assemblies (Gameplay → rien ; UI → Gameplay + Data). Si on crée `RogueLikeGame.Audio` (dépend de Gameplay), il faut une décision du coordinateur ; sinon le code audio reste dans `RogueLikeGame.UI`. Recommandation : **assembly `RogueLikeGame.Audio` séparé**, pour que l'UI ne l'appelle que par des « cues » abstraites.
- Le moteur reste muet. Le combat étant rejoué à partir du journal, **le son suit exactement la lecture visuelle** (même vitesse, même pause), jamais le calcul du moteur.

---

## 4. Sources possibles, droits et commande

### 4.1 Règles de licence

- Seuls sont utilisés : **CC0 / domaine public**, **licences libres avec attribution explicite** (CC BY, à noter ci-dessous), ou **sons créés pour le jeu** (générateurs, enregistrements, commande).
- **Exclus** : CC BY-NC (l'usage commercial est interdit), CC BY-SA sauf accord (copyleft), sons ou extraits d'œuvres existantes (*Celeste*, *NecroDancer*, *FF10*…), « royalty-free » sans texte de licence lisible, samples d'IA dont la licence est floue.
- **Chaque son externe** est inscrit dans le registre ci-dessous **avant** d'entrer dans le dépôt : auteur, URL, licence, date de récupération, copie de la page de licence si possible (capture dans `docs/sources/audio/`).
- Les liens ci-dessous sont **donnés de mémoire et n'ont pas été vérifiés** pendant cette tâche : le téléchargement demande l'accord explicite de Woody et une vérification de la licence sur la page elle-même.

### 4.2 Packs CC0 précis (à vérifier à la récupération)

| Pack | Auteur | Contenu | Licence | Lien (à vérifier) |
|---|---|---|---|---|
| **Interface Sounds** | Kenney | Clics, confirmations, refus pour l'UI | CC0 | https://kenney.nl/assets/interface-sounds |
| **Impact Sounds** | Kenney | Impacts de métal, bois, pierre ; base des `hit_*` | CC0 | https://kenney.nl/assets/impact-sounds |
| **RPG Audio** | Kenney | Pas, cuir, pièces, tissus, armes ; achats et ventes | CC0 | https://kenney.nl/assets/rpg-audio |
| **Digital Audio** | Kenney | Blips et lasers de synthèse (ambiance chiptune) | CC0 | https://kenney.nl/assets/digital-audio |
| **Casino Audio** | Kenney | Jetons, cartes, dés ; base de la relance | CC0 | https://kenney.nl/assets/casino-audio |
| **The Essential Retro Video Game Sound Effects Collection (512 sounds)** | Juhani Junkala | Effets 8 bits : pièces, power-ups, explosions, sauts | CC0 | OpenGameArt, rechercher le titre et l'auteur |
| **Five Free Chiptune Tracks** / « Boss Fight » et séries chiptune | Juhani Junkala | Musiques chiptune de base (références et marquage de position, pas version finale) | CC0 | OpenGameArt, rechercher l'auteur |
| **Freesound** (filtre « Creative Commons 0 ») | divers | Ambiances (feu, vent), foley (tissu, bois) | CC0 par fichier | https://freesound.org, vérifier la licence **de chaque fichier** |
| **Musique libre CC0 d'OpenGameArt** | divers | Boucles de piano, cordes, ambiances (doux-amer) | CC0 par fichier | https://opengameart.org (filtre licence CC0) |

Remarque : les packs CC0 donnent un excellent matériau pour l'UI et les impacts, mais **la musique CC0 sera générique** ; l'identité (motifs Lueur et Silence) demande une composition originale (§4.4).

### 4.3 Générateurs et outils de création (sans problème de droits)

| Outil | Usage | Droits |
|---|---|---|
| **jsfxr** (version web de sfxr) — https://sfxr.me | Bruitages 8 bits : pièces, impacts légers, refus, soins, montées | Les sons produits appartiennent à l'auteur du projet |
| **Bfxr** / **ChipTone** (https://sfbgames.itch.io/chiptone) / **LabChirp** | Mêmes usages, plus de contrôle | Idem |
| **Audacity** | Découpe, normalisation (-3 dBFS), fondus, boucles propres | Gratuit, sans restriction sur les sons produits |
| **BeepBox** (https://www.beepbox.co) / **Furnace Tracker** / **FamiTracker** | Maquettes de musique chiptune et petites boucles | Les morceaux créés appartiennent à l'auteur |
| **LMMS**, **Cakewalk** (gratuit), **Reaper** (licence d'évaluation) | Maquette hybride avec échantillons | Vérifier la licence des instruments utilisés |
| **Enregistrements maison** (cliquetis, papier, pièces, cartes) | Fondation du « son réel » du jeu ; très sûr juridiquement | Aucune |

La génération par **IA** pour la musique ou les effets reste possible **seulement après décision de Woody** : de nombreux services interdisent ou limitent l'usage commercial, et Steam demande de déclarer le contenu généré par IA. À ne pas utiliser sans lire les conditions du service à la date d'utilisation.

### 4.4 Brief de commande pour un compositeur

> **Projet** : *Rogue Like Game* (titre provisoire), auto-battler roguelike coopératif au tour par tour, pixel art, PC (Windows) puis Android et iOS. Durée d'une run : 45 à 60 minutes.
>
> **Ton** : doux-amer. Un monde magnifique qui s'éteint, des héros attachants et drôles, une fin qui demande un prix. Direction visuelle dans l'esprit de *Celeste* (émotion, piano, nappes) et de *Crypt of the NecroDancer* (basse qui pulse, rythme marqué), **en inspiration seulement : aucune citation, aucune mélodie reconnaissable**.
>
> **Palette sonore** : hybride 16 bits. Synthés de style console (pulse, triangle, bruit) mêlés à des timbres acoustiques : piano, luth ou guitare nylon, flûte, violoncelle, glockenspiel, percussions sèches. Menace : orgue, clavecin désaccordé, cordes graves, chœur étouffé.
>
> **Deux motifs à utiliser** (fournis en degrés ; libre sur la tonalité, de préférence mineur ou dorien) : « Lueur » = 1 – 2 – ♭3 – 5 ascendant, dernière note tenue ; « Silence » = 5 – ♭3 – 1 descendant, dernière note courte puis un vrai silence.
>
> **Livrables, phase 1 (prototype)** :
> 1. Thème **avant-poste** : 84 BPM, 6/8, 2 variantes de 2 min, boucle parfaite.
> 2. Thème **combat** : 112 BPM, 4/4, 32 mesures, **4 stems synchronisés** (Pouls / Arpèges / Rythme / Lead) de même durée, boucle parfaite ; chaque stem doit **sonner seul et en combinaison**.
> 3. **Jingles** : victoire de combat (4 s), défaite (3 s), égalité (2 s).
>
> **Phase 2 (jeu complet du prototype)** : thème de menu (72 BPM, 1 min 30), thème du Manoir (96 BPM, 3/4, 1 min 30), **boss Varimas** (138 BPM, 3/4, 2 phases par couches, 2 min), variante élite (même base que le combat avec une autre couche lead), victoire de run (45 s), défaite (20 s), 2 stingers de boss (Coup du roi, Échec et mat).
>
> **Contraintes techniques** : fichiers WAV 44,1 kHz / 24 bits, stéréo ; stems alignés à l'échantillon près ; **queues de réverbération incluses dans la boucle** (aucune coupure audible) ; niveau d'écoute équivalent à -16 LUFS par morceau avec marge de 3 dB (le mixage final se fait dans le jeu) ; compatible mono (les petits haut-parleurs de téléphone comptent).
>
> **Sobriété** : le combat est répétitif. Éviter les mélodies envahissantes ; préférer des textures, des silences, une pulsation. Ne pas utiliser de sons échantillonnés protégés ; fournir la liste des échantillons et des banques utilisés avec leur licence.
>
> **Droits** : achat de tous les droits (buy-out) ou licence mondiale perpétuelle, exclusive, pour le jeu, ses suites, sa bande-annonce et sa promotion ; crédit au générique ; fichiers de projet (ou MIDI) livrés pour ajustements.
>
> **Planning et budget** : à discuter avec Woody. **Prototype** : fournir d'abord une **maquette de 30 s** de l'avant-poste et du combat avant la production complète.

### 4.5 Registre des licences (à tenir à jour)

| Fichier | Source / auteur | Licence | Date | Preuve | Attribution requise ? |
|---|---|---|---|---|---|
| `Assets/_Project/Audio/SFX/Kenney/*.ogg` (134 fichiers : 98 en #046 + 36 en #123, détail au §7) | Kenney (www.kenney.nl), packs Digital Audio, Impact Sounds, Interface Sounds, Music Jingles, RPG Audio, UI Audio | CC0 1.0 | 2026-12-12, 2026-12-15 | `Assets/_Project/Audio/SFX/Kenney/LICENSE-Kenney.txt` | Non (crédit de courtoisie dans `docs/CREDITS.md`) |

---

## 5. Plan d'intégration en 3 étapes

### Étape 1 — **Pour le prochain playtest** (objectif : on entend chaque action)
Périmètre : les **36 entrées P1** (§2.8) et **2 musiques**.
1. **Mixeur** : créer `MainMixer` avec les groupes du §3.1, les paramètres exposés, les niveaux du §3.2 et un snapshot « Halte » et « Combat » (sans couches, sans ducking).
2. **Sons P1** : **jsfxr** et **Kenney** (clics, impacts, pièces) ; retours d'achat, de vente, de relance, de fusion, de refus et de « Prêt » ; impacts (léger, lourd, critique, bouclier), soin, mort, parade, étourdissement, charme, Ultime (annonce + lancement), gain de lueurs, perte de Voile.
3. **Musique provisoire** : **un seul morceau** pour la préparation et **un** pour le combat, deux boucles issues de packs CC0 ou de BeepBox (non définitives) ; **deux jingles** (victoire, défaite).
4. **Déclenchement** : un `AudioDirector` minimal et un `CombatAudioReactor` qui lit le journal pendant `CombatReplay` ; sons de boutique branchés sur les commandes du joueur ; limite de polyphonie du §2.9.
5. **Réglages** : 4 curseurs (Principal, Musique, Effets, Interface) dans les options, valeur par défaut 0,8.
6. **Preuve** : enregistrement de 3 min, mesure du loudness (-24 LUFS) ; liste des clips et de leur licence dans le registre du §4.5.
**Demande à Woody** : valider la piste A (hybride) ; autoriser le téléchargement des packs CC0 nommés (fichier, source et taille indiqués avant téléchargement).
**Dépendances** : `ui-developer` pour les points de déclenchement (boutique, plateau), `technical-artist` pour caler les sons sur les flashs de coup, Claude Code pour l'assembly et la scène.

### Étape 2 — **Version complète du prototype** (musique vivante, mix propre)
1. **Maquettes** du compositeur puis stems du combat : les 4 couches, snapshots, intensité avec hystérésis, stingers, filtre « Silence ».
2. **Thèmes** : menu, Manoir, boss Varimas en deux phases, élite d'Ysold ; fin de run et défaite.
3. **Sons P2** : Ultimes génériques et de Varimas, statuts, ambiances de l'avant-poste, bannières de round, rang et synergies.
4. **Ducking** (§3.3) et passage à des `AudioCue` en ScriptableObjects ; réglages d'accessibilité (sons répétitifs, sons forts).
5. **Mesure** : -24 LUFS PC, vérification des crêtes, écoute au casque et sur haut-parleur de téléphone.

### Étape 3 — **Finition, mobile et production finale**
1. **Mobile** : snapshot « Mobile », -18 LUFS, filtre passe-haut, budget ≤ 25 Mo, test sur appareils réels, pause et reprise des stems.
2. **Remplacement** des sons provisoires par des sons originaux (jsfxr retravaillé, enregistrements maison) ; sons P3 : signature des 10 unités, survol, tooltip.
3. **Mastering** des musiques livrées, version finale des jingles et du stinger de défaite.
4. **Audit des licences** : le registre du §4.5 est complet, les attributions sont dans les crédits, rien de non vérifié ne reste dans le dépôt.
5. **Variation longue durée** : session de 60 min pour traquer la fatigue (répétitions, coupures de voix, niveaux).

---

## 6. Questions pour Woody

1. **Piste A (hybride), B (chiptune) ou C (orchestral) ?** Recommandation : A.
2. **Compositeur** : budget et délai (humain, ou création maison par Woody avec BeepBox et Furnace) ?
3. **Voix** : aucune voix parlée prévue ; seulement des « cris » très courts pour les héros (P3) ? Recommandation : pas de voix au prototype.
4. **Autorisation de téléchargement** des packs CC0 du §4.2 (un par un, avec fichier, source et taille indiqués avant).
5. **Autorisation d'un assembly `RogueLikeGame.Audio`** (à décider par Claude Code, §3.6).

## 7. Sons Kenney intégrés (tâche #046)

Woody a autorisé les packs **Kenney sous licence CC0** (2026-12-12) : `digital-audio`, `impact-sounds`, `interface-sounds`, `music-jingles`, `rpg-audio`, `ui-audio`. Ils ont été téléchargés dans `.forge/audio-dl/<pack>/x/` (dossier ignoré par git) ; seuls les fichiers retenus sont copiés dans `Assets/_Project/Audio/SFX/Kenney/`, avec `LICENSE-Kenney.txt` (copie des six licences).

**Branchement** : `PrototypeAudioGenerator` remplit la banque en prenant pour chaque prise `SFX/Kenney/<nom du synthé sans sfx_>_<nn>.ogg` s'il existe (`mus_victory_jingle.ogg` et `mus_defeat_jingle.ogg` pour les jingles), sinon le son de synthé. Un effet à deux fichiers Kenney réutilise le premier pour sa troisième prise. La banque se relie toute seule à l'ouverture de Unity (le générateur détecte qu'elle ne pointe pas vers les fichiers Kenney présents), ou par le menu *Rogue Like Game > Audio > Générer les sons du prototype*. Le code de lecture (`PrototypeAudio`) et les règles anti-fatigue du §2.9 sont inchangés.

**Choix sans écoute** : d'après les noms, la durée, la crête et le RMS (mesurés avec ffmpeg), et le contour de hauteur (montant ou descendant, par FFT) pour les jingles et les sons de synthèse. **À valider à l'oreille par Woody** ; tout effet qui sonne mal se remplace en changeant un fichier, sans code.

**Niveaux** : gain linéaire seulement (aucune compression, aucun filtre, canaux et fréquence conservés, réencodage Vorbis q6), calculé par famille pour viser un RMS cible avec une crête plafonnée à -1 dBFS et un gain limité à ±12 dB : impacts et combat -18 dBFS, retours du joueur (boutique, plateau, run) -16, interface -20, jingles -16. Les sons très percussifs restent sous la cible (plafond de crête). Le `loudnorm` d'ffmpeg n'a pas été utilisé : il est peu fiable sur des sons de moins de 0,4 s et passe en mode dynamique, ce qui modifie le son.

**Restent en synthé** les effets `CmbSwingLight` et `CmbEnd` (tous les autres effets et les jingles ont des fichiers Kenney CC0, soit 47 effets + 2 jingles = 134 fichiers `.ogg` depuis la tâche #123).

**Évolution #123 (audit 0.47.0, 2026-12-15)** : 13 nouveaux effets ajoutés dans la banque (`StsAfflict`, `StsBoon`, `StsFreeze`, `CmbBossPhase`, `CmbDeathBoss`, `CmbCombo`, `BoardRankUp`, `ItemEquip`, `ItemDrop`, `MetaStep`, `MetaDoorOpen`, `MetaDoorClose`, `MetaPage`, soit 35 nouveaux fichiers), 1 prise ajoutée (`shop_buy_03.ogg`) et 2 prises faibles remplacées (`shop_buy_01.ogg` et `shop_reroll_01.ogg`, coupées avec fondu de 40 ms et normalisées). 10 variantes sans fichier ajoutées après `FamilyTier` (`RegenTick`, `ThornHit`, `AwakeningChosen`, `StarThree`, `ThreatSet`, `PartnerReady`, `GiftReceived`, `StatUp`, `StatDown`, `Shift`). Les remplacements P2-14 (`cmb_start`, `cmb_heal`, `cmb_summon`, `cmb_death_unit`, `ult_ready`, `ult_cast`) restent en attente de validation à l'oreille par Woody.

## 8. Musiques intégrées (#051)

Les quatre boucles 8-bit ont été générées par IA en local avec ACE-Step 1.5 (code et poids sous licence MIT). Contenu à déclarer sur Steam.
Dans `Audio/Music/`, le titre utilise `mus_titre.ogg`, la préparation `mus_preparation.ogg` (et `_acte2/3.ogg`) et le combat `mus_combat.ogg` (et `_acte2/3.ogg`). Au dernier round (et aux mini-boss/boss), `mus_boss.ogg` remplace le thème de combat dès le début du replay.
Deux sources du bus Music assurent un fondu enchaîné de 1,5 s sous le même ducking. Depuis la #123, `PrototypeAudio.ThemeTrimDb` ramène chaque thème à -16 LUFS par code (sans modifier les fichiers : boss -3,9 dB ; combat acte 1 -1,4, acte 2 -2,8, acte 3 -2,6 ; préparation acte 1 +0,8, acte 2 +0,9, acte 3 +0,4 ; titre 0) avant le gain de -10 dB. Au résultat, la boucle s’éteint en 1 s sous le jingle éventuel (-4 dB).

| Effet (`Sound`) | Fichiers (`SFX/Kenney/`) | Sources Kenney | Pack | Famille, gain |
|---|---|---|---|---|
| `CmbStart` | cmb_start_01.ogg, cmb_start_02.ogg | lowThreeTone.ogg, phaserUp1.ogg | digital-audio | combat, -7.1, -0.5 dB |
| `CmbHitLight` | cmb_hit_light_01.ogg, cmb_hit_light_02.ogg, cmb_hit_light_03.ogg | impactPunch_medium_000.ogg, impactPunch_medium_001.ogg, impactPunch_medium_003.ogg | impact-sounds | impact, -0.8, -1.1, -0.1 dB |
| `CmbHitHeavy` | cmb_hit_heavy_01.ogg, cmb_hit_heavy_02.ogg, cmb_hit_heavy_03.ogg | impactPunch_heavy_001.ogg, impactPunch_heavy_002.ogg, impactPunch_heavy_003.ogg | impact-sounds | impact, -0.5, -1.4, -0.8 dB |
| `CmbHitCrit` | cmb_hit_crit_01.ogg, cmb_hit_crit_02.ogg, cmb_hit_crit_03.ogg | impactMetal_heavy_000.ogg, impactMetal_heavy_002.ogg, impactMetal_heavy_004.ogg | impact-sounds | impact, -0.1, 0.2, 0.3 dB |
| `CmbHitShield` | cmb_hit_shield_01.ogg, cmb_hit_shield_02.ogg, cmb_hit_shield_03.ogg | impactPlate_heavy_000.ogg, impactPlate_heavy_001.ogg, impactPlate_heavy_003.ogg | impact-sounds | impact, -0.0, -0.6, -0.2 dB |
| `CmbHitSilence` | cmb_hit_silence_01.ogg, cmb_hit_silence_02.ogg, cmb_hit_silence_03.ogg | impactSoft_heavy_000.ogg, impactSoft_heavy_002.ogg, impactSoft_heavy_004.ogg | impact-sounds | impact, -0.6, -0.9, -1.2 dB |
| `CmbHeal` | cmb_heal_01.ogg, cmb_heal_02.ogg, cmb_heal_03.ogg | powerUp7.ogg, powerUp8.ogg, powerUp9.ogg | digital-audio | combat, -3.2, -2.1, -1.9 dB |
| `CmbShieldGain` | cmb_shield_gain_01.ogg, cmb_shield_gain_02.ogg, cmb_shield_gain_03.ogg | impactPlate_medium_002.ogg, impactPlate_medium_004.ogg, impactPlate_medium_001.ogg | impact-sounds | combat, 0.1, 0.0, 0.1 dB |
| `CmbStun` | cmb_stun_01.ogg, cmb_stun_02.ogg | impactBell_heavy_004.ogg, bong_001.ogg | impact-sounds, interface-sounds | combat, 0.1, -1.8 dB |
| `CmbSummon` | cmb_summon_01.ogg, cmb_summon_02.ogg, cmb_summon_03.ogg | phaserUp3.ogg, phaserUp6.ogg, phaserUp7.ogg | digital-audio | combat, -0.0, -0.2, -2.1 dB |
| `CmbDeathUnit` | cmb_death_unit_01.ogg, cmb_death_unit_02.ogg, cmb_death_unit_03.ogg | phaserDown1.ogg, phaserDown3.ogg, lowDown.ogg | digital-audio | combat, -3.0, -1.9, -7.9 dB |
| `CmbDeathEnemy` | cmb_death_enemy_01.ogg, cmb_death_enemy_02.ogg, cmb_death_enemy_03.ogg | impactGlass_heavy_000.ogg, impactGlass_heavy_002.ogg, impactGlass_heavy_003.ogg | impact-sounds | combat, 0.1, -0.1, -0.1 dB |
| `StsCharm` | sts_charm_01.ogg, sts_charm_02.ogg, sts_charm_03.ogg | jingles_SAX01.ogg, jingles_SAX14.ogg, jingles_SAX05.ogg | music-jingles | combat, 1.6, 1.6, 3.9 dB |
| `StsNegated` | sts_negated_01.ogg, sts_negated_02.ogg, sts_negated_03.ogg | impactMetal_light_000.ogg, impactMetal_light_003.ogg, impactMetal_light_001.ogg | impact-sounds | combat, -0.0, 0.5, -0.1 dB |
| `UltReady` | ult_ready_01.ogg, ult_ready_02.ogg, ult_ready_03.ogg | highUp.ogg, pepSound3.ogg, phaserUp2.ogg | digital-audio | combat, -6.3, -6.8, -0.2 dB |
| `UltCast` | ult_cast_01.ogg, ult_cast_02.ogg, ult_cast_03.ogg | zap1.ogg, zap2.ogg, zapTwoTone.ogg | digital-audio | combat, -5.8, -7.4, -7.8 dB |
| `UltImpact` | ult_impact_01.ogg, ult_impact_02.ogg, ult_impact_03.ogg | impactMining_000.ogg, impactMining_001.ogg, impactMining_004.ogg | impact-sounds | impact, 0.1, -0.0, -0.1 dB |
| `ShopBuy` | shop_buy_01.ogg, shop_buy_02.ogg, shop_buy_03.ogg | handleCoins.ogg (0–0,35 s), handleCoins2.ogg, handleCoins2.ogg (0–0,35 s) | rpg-audio | feedback, -1.3, 9.7, 9.7 dB |
| `ShopSell` | shop_sell_01.ogg, shop_sell_02.ogg, shop_sell_03.ogg | impactTin_medium_000.ogg, impactTin_medium_002.ogg, impactTin_medium_004.ogg | impact-sounds | feedback, -0.0, 0.1, 0.2 dB |
| `ShopReroll` | shop_reroll_01.ogg, shop_reroll_02.ogg, shop_reroll_03.ogg | bookFlip3.ogg (0–0,30 s), bookFlip3.ogg, bookFlip2.ogg | rpg-audio | feedback, 3.6, 3.6, 7.3 dB |
| `ShopDenied` | shop_denied_01.ogg, shop_denied_02.ogg, shop_denied_03.ogg | error_001.ogg, error_004.ogg, error_008.ogg | interface-sounds | feedback, -0.2, 0.3, -0.0 dB |
| `BoardPickup` | board_pickup_01.ogg, board_pickup_02.ogg | pluck_001.ogg, pluck_002.ogg | interface-sounds | feedback, -1.4, -0.5 dB |
| `BoardDrop` | board_drop_01.ogg, board_drop_02.ogg, board_drop_03.ogg | impactWood_light_000.ogg, impactWood_light_002.ogg, impactWood_light_004.ogg | impact-sounds | feedback, 0.1, 0.1, 0.2 dB |
| `BoardFusion` | board_fusion_01.ogg, board_fusion_02.ogg | jingles_STEEL02.ogg, jingles_STEEL10.ogg | music-jingles | feedback, -0.2, -0.6 dB |
| `RunReady` | run_ready_01.ogg, run_ready_02.ogg, run_ready_03.ogg | confirmation_001.ogg, confirmation_004.ogg, confirmation_003.ogg | interface-sounds | feedback, -4.7, -4.2, -0.8 dB |
| `RunGlimmer` | run_glimmer_01.ogg, run_glimmer_02.ogg, run_glimmer_03.ogg | glass_002.ogg, glass_003.ogg, glass_005.ogg | interface-sounds | feedback, 0.0, -0.1, -0.1 dB |
| `RunVeilLoss` | run_veil_loss_01.ogg, run_veil_loss_02.ogg | impactBell_heavy_002.ogg, impactBell_heavy_003.ogg | impact-sounds | feedback, -0.2, 0.0 dB |
| `UiClick` | ui_click_01.ogg, ui_click_02.ogg, ui_click_03.ogg | click1.ogg, click2.ogg, click3.ogg | ui-audio | ui, 0.5, -3.2, -0.2 dB |
| `UiHover` | ui_hover_01.ogg, ui_hover_02.ogg, ui_hover_03.ogg | rollover2.ogg, rollover3.ogg, rollover4.ogg | ui-audio | ui, 0.8, -3.6, 0.5 dB |
| `CmbSilenceTick` | cmb_silence_tick_01.ogg, cmb_silence_tick_02.ogg, cmb_silence_tick_03.ogg | jingles_PIZZI11.ogg, jingles_PIZZI14.ogg, jingles_PIZZI05.ogg | music-jingles | combat, -2.6, -3.0, -2.0 dB |
| `RunRoundWin` | run_round_win_01.ogg, run_round_win_02.ogg, run_round_win_03.ogg | jingles_NES09.ogg, jingles_NES14.ogg, jingles_NES03.ogg | music-jingles | feedback, -0.3, -1.1, -2.2 dB |
| `RunRoundLoss` | run_round_loss_01.ogg, run_round_loss_02.ogg, run_round_loss_03.ogg | jingles_NES10.ogg, jingles_NES15.ogg, jingles_NES04.ogg | music-jingles | feedback, -0.7, -0.6, -2.2 dB |
| `ShopLock` | shop_lock_01.ogg, shop_lock_02.ogg, shop_lock_03.ogg | close_001.ogg, close_002.ogg, close_003.ogg | interface-sounds | feedback, -1.2, 0.0, -0.9 dB |
| `ShopUnlock` | shop_unlock_01.ogg, shop_unlock_02.ogg, shop_unlock_03.ogg | open_001.ogg, open_002.ogg, open_003.ogg | interface-sounds | feedback, -1.2, -0.1, -0.8 dB |
| `StsAfflict` | sts_afflict_01.ogg, sts_afflict_02.ogg, sts_afflict_03.ogg | impactSoft_medium_000.ogg, impactSoft_medium_001.ogg, impactSoft_medium_002.ogg | impact-sounds | combat, -3.8, -3.2, -3.9 dB |
| `StsBoon` | sts_boon_01.ogg, sts_boon_02.ogg, sts_boon_03.ogg | maximize_001.ogg, maximize_002.ogg, maximize_003.ogg | interface-sounds | combat, -5.0, -7.7, -0.1 dB |
| `StsFreeze` | sts_freeze_01.ogg, sts_freeze_02.ogg, sts_freeze_03.ogg | impactGlass_medium_000.ogg, impactGlass_medium_002.ogg, impactGlass_medium_004.ogg | impact-sounds | combat, 0.0, -0.2, 0.2 dB |
| `CmbBossPhase` | cmb_boss_phase_01.ogg, cmb_boss_phase_02.ogg, cmb_boss_phase_03.ogg | jingles_HIT03.ogg, jingles_HIT09.ogg, jingles_HIT10.ogg | music-jingles | combat, -2.1, -2.3, -2.2 dB |
| `CmbDeathBoss` | cmb_death_boss_01.ogg, cmb_death_boss_02.ogg | jingles_HIT15.ogg, jingles_HIT11.ogg | music-jingles | combat, 0.4, -2.2 dB |
| `CmbCombo` | cmb_combo_01.ogg, cmb_combo_02.ogg, cmb_combo_03.ogg | jingles_HIT00.ogg, jingles_HIT07.ogg, jingles_HIT08.ogg | music-jingles | combat, -2.2, -1.5, -1.5 dB |
| `BoardRankUp` | board_rank_up_01.ogg, board_rank_up_02.ogg | confirmation_002.ogg, jingles_HIT14.ogg | interface-sounds, music-jingles | feedback, -1.1, -0.6 dB |
| `ItemEquip` | item_equip_01.ogg, item_equip_02.ogg, item_equip_03.ogg | metalClick.ogg, metalLatch.ogg, beltHandle1.ogg | rpg-audio | feedback, 5.9, -2.1, 2.3 dB |
| `ItemDrop` | item_drop_01.ogg, item_drop_02.ogg, item_drop_03.ogg | dropLeather.ogg, handleSmallLeather.ogg, handleSmallLeather2.ogg | rpg-audio | feedback, -0.9, 10.6, 12.0 dB |
| `MetaStep` | meta_step_01.ogg, meta_step_02.ogg, meta_step_03.ogg | footstep_wood_000.ogg, footstep_wood_001.ogg, footstep_wood_002.ogg | impact-sounds | interface, -0.1, 0.0, -0.6 dB |
| `MetaDoorOpen` | meta_door_open_01.ogg, meta_door_open_02.ogg | doorOpen_1.ogg, doorOpen_2.ogg | rpg-audio | feedback, -1.6, -2.1 dB |
| `MetaDoorClose` | meta_door_close_01.ogg, meta_door_close_02.ogg | doorClose_1.ogg, doorClose_2.ogg | rpg-audio | feedback, -2.1, 1.4 dB |
| `MetaPage` | meta_page_01.ogg, meta_page_02.ogg, meta_page_03.ogg | bookOpen.ogg, bookClose.ogg, question_001.ogg | rpg-audio, interface-sounds | feedback, 10.5, -1.9, -4.2 dB |
| `Victory` | mus_victory_jingle.ogg | jingles_PIZZI02.ogg | music-jingles | jingle, -1.2 dB |
| `Defeat` | mus_defeat_jingle.ogg | jingles_PIZZI01.ogg | music-jingles | jingle, -0.9 dB |

## Journal des modifications
- 2026-12-12 — Création du document (tâche #017) — audio-designer.
- 2026-12-12 — Sons Kenney CC0 pour 34 des 36 effets et les jingles de victoire et de défaite (§7, registre §4.5) (tâche #046) — audio-designer.
- 2026-12-15 — Application du plan d'audit 0.47.0 : 13 nouveaux effets Kenney (+36 fichiers, 134 au total), 10 variantes sans fichier, table `Spec`, `CueGate`, règles x2/x4 et densité, `ThemeTrimDb`, fin de combat/run ordonnée, Domaine/carte/mystères/objets/coop (tâche #123) — Antigravity.
