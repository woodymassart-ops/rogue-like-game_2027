# Audit du sound design — version 0.47.0

Auteur : agent `audio-designer`. Date : 2026-12-15. Demande de Woody : « revoir l'ensemble du sound design du jeu avec des bons feedbacks, mais on est sur la bonne voie ».
Statut : **audit et plan**, rien n'est implémenté. Aucun fichier de code ni d'asset modifié. Les musiques ACE-Step (une par acte) sont **hors périmètre** : aucun fichier musical n'est touché ; seuls leur niveau de lecture et le ducking sont discutés au §3.

**Méthode.** Lecture de `docs/AUDIO.md`, `Scripts/UI/Sound.cs`, `PrototypeAudio.cs`, `PrototypeSoundBank.cs`, `Editor/PrototypeAudioGenerator.cs`, `Editor/PrototypeSynth.cs`, `Audio/Prototype.mixer`, de tous les appels `_audio.*` dans `Scripts/UI`, et des émetteurs d'événements du moteur (`CombatSimulator.cs`, `LastingEffect.cs`, `Encounter.cs`, `UltimateCombo.cs`). Mesures **sans écoute** avec ffprobe et ffmpeg (`volumedetect`, `ebur128`) sur les fichiers du dépôt. Tout choix de timbre ci-dessous est **à valider à l'oreille par Woody**.

**Sources réutilisables sans téléchargement.**
- `Assets/_Project/Audio/SFX/Kenney/` : 98 fichiers CC0 déjà branchés (liste au §7 d'`AUDIO.md`).
- `.forge/audio-dl/<pack>/` (ignoré par git) : les six packs Kenney CC0 complets déjà récupérés le 2026-12-12 avec l'accord de Woody (`digital-audio`, `impact-sounds`, `interface-sounds`, `music-jingles`, `rpg-audio`, `ui-audio`), soit environ 480 fichiers. Les copier dans `SFX/Kenney/` n'est pas un téléchargement ; la licence est déjà dans `LICENSE-Kenney.txt`. Fichiers utiles repérés : `jingles_HIT00..16` (coups d'orchestre de 0,28 à 1,16 s), `impactSoft_medium_*`, `impactGlass_medium_*`, `maximize_*`, `minimize_*`, `confirmation_002`, `metalClick`, `metalLatch`, `beltHandle1`, `dropLeather`, `handleSmallLeather*`, `footstep_wood_*`, `footstep00..09`, `doorOpen_1/2`, `doorClose_1..4`, `bookOpen`, `bookClose`, `bookFlip*`, `question_001..004`, `back_001..004`.

---

## 0. Constat général

**Ce qui est bon (à garder).** La banque Kenney et le générateur de secours, les 16 voix avec priorité et vol de la voix la plus faible, le tirage sans répéter la dernière prise, la fusion des impacts d'une même étape en un seul son (`Replay`), le plafond de 3 impacts et 2 soins simultanés, l'anti-répétition de l'étourdissement (1 s par cible), le filtre passe-bas du Silence, le fondu enchaîné des musiques, le ducking de l'Ultime et de la fusion, et la décision 0.7.1 (aucun son à chaque attaque ordinaire).

**Les sept problèmes qui pèsent le plus sur le ressenti.**
1. **Le défaut des effets sur la durée est un jingle de saxophone.** Dans `PrototypeAudio.Cue`, `EffectApplied` renvoie `StsCharm` (jingles_SAX, 0,46 à 0,89 s) pour Poison, Brûlure, Corruption, Saignement, Ralentissement, Marque et Mutisme. Or `LastingEffect.ApplyLasting` réémet `EffectApplied` **à chaque cumul ou rafraîchissement**, et les Braises (`TerrainKind.Embers`) posent une Brûlure **à chaque coup reçu**. Résultat : un motif de saxophone tonal, sans rapport avec l'effet, rejoué plusieurs fois par seconde, sans plafond de voix. C'est le son le plus répétitif et le plus hors sujet du jeu.
2. **Les actions de boutique sont doublées par un clic.** Le helper `Click()` (`PrototypeGameController.cs`, ligne 237) joue `UiClick` avant l'action, puis `AfterSend` joue le son de la commande. Acheter, Relancer, Verrouiller et Prêt sonnent donc « clic + action » : le clic masque l'attaque du son qui compte.
3. **Achat et relance ont une prise presque inaudible.** `shop_buy_01.ogg` (handleCoins) mesure -30,1 dB RMS et `shop_reroll_01.ogg` (bookFlip1) -31,4 dB, contre -16 dB pour les autres retours du joueur ; la crête est déjà à -1 dBFS, donc un gain ne suffit pas : le son est long et clairsemé. Un achat sur trois sonne « vide ».
4. **La fin de combat empile 4 à 5 sons en 0,4 s.** `Result()` joue `CmbEnd`, `RunVeilLoss`, `RunRoundWin` ou `RunRoundLoss` (jingle NES), puis 0,4 s plus tard le jingle `Victory` ou `Defeat` (jingle PIZZI), et les tintements de lueurs. Deux jingles d'instruments différents se chevauchent ; la perte de Voile est noyée. La victoire ou la défaite **de la run** sonne exactement comme celle d'un round.
5. **Le coup critique sonne plus petit qu'un coup normal.** Les prises `cmb_hit_crit_*` (impactMetal_heavy) durent 0,12 à 0,17 s, contre 0,40 à 0,46 s pour `cmb_hit_light_*`. L'arrêt sur image du critique (`_freeze`) existe à l'image, mais pas à l'oreille.
6. **Une partie des sons détonne avec la nouvelle musique.** Huit effets viennent du pack `digital-audio` (phaser, zap, powerUp, pepSound) : début de combat, soin, invocation, mort alliée, Ultime prête, Ultime lancée, assistance. Ils allaient avec les boucles 8 bits ; ils sonnent « arcade spatiale » sous une musique indé mélodique et orchestrale romantique.
7. **Des moments forts sont muets ou génériques.** Monter le rang de l'avant-poste (aucun son de commande), choix d'Éveil, relique, deuxième phase des mini-boss (le zap de l'Ultime), mort d'un boss (celle d'un ennemi ordinaire), les 10 combinaisons élémentaires (un seul son), les ticks de dégâts sur la durée (muets : les PV baissent sans qu'on entende pourquoi), toute la méta (Domaine, Salle d'armes, Menace, bilan, Archives), la carte et la coop.

**Dette technique qui bloque les corrections.** Le bus, le gain et la priorité de chaque son se déduisent de l'**ordre de l'enum** (`s >= ShopBuy ? .708f`, `Priority` par défaut à 8 pour `s >= ShopBuy`). `CmbSilenceTick`, `RunRoundWin`, `Assistance` et `FamilyTier` héritent ainsi du niveau « retour du joueur » (-3 dB, priorité 8) par accident, et tout nouveau son ajouté en fin d'enum héritera du même niveau. Le mixeur n'a que quatre groupes à 0 dB, sans limiteur.

---

## 1. Tableau de tous les moments de jeu

Verdicts : **bon**, **générique** (fonctionne mais ne dit pas ce qui se passe, ou détonne), **manquant**, **trop fort**, **répétitif**. « + clic » signale le doublon `UiClick` du point 0.2.

### 1.1 Interface

| Moment | Déclencheur (code) | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Survol d'un bouton (PC) | `Click()` → `MouseEnterEvent` | `ui_hover` (rollover2-4), -20 dB, 1 toutes les 0,12 s | bon | Présence discrète du curseur |
| Clic d'un bouton de navigation | `Click()` | `ui_click` (click1-3), -8 dB | bon | « Mon clic est pris » |
| Clic d'un bouton qui lance une commande sonore | `Click()` puis `AfterSend` | `ui_click` + son de l'action | trop fort (doublon, masque) | Un seul son : celui de l'action |
| Retour, fermer un panneau | `Click(…, "Retour…")`, `_menuBack` | `ui_click` | générique | Clic plus grave que l'entrée (aller / retour) |
| Ouvrir une fiche, la Malle, une infobulle | divers | aucun | manquant (P3) | Papier qui se déplie, très bas |
| Vitesse x1 / x2 / x4 | `CombatScreen.Show`, boutons `segment` | `ui_click` | générique | Clic dont la hauteur monte avec la vitesse |
| Passer le combat | bouton `battleSkip` | `ui_click` | bon | — |
| Curseurs de volume | `PrototypeTheme.Options` | aucun aperçu | manquant | Le curseur Effets joue un impact, Interface un clic, au relâchement |
| Bascule « effets réduits » | `Options` | `ui_click` | bon | — |

### 1.2 Boutique et économie

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Achat d'une unité | `AfterSend` → `CommandSound(BuyUnit)` | `shop_buy` (handleCoins : prise 01 à -30 dB RMS, prise 02 à +9,7 dB de gain) + clic | générique et irrégulier | « Ching » net et satisfaisant à chaque fois : pièces + tintement |
| Achat refusé (lueurs, banc plein) | `AfterSend` échec, `Purchase` | `shop_denied` (error_*) (+ clic selon le chemin) | bon (doublon) | Refus doux, jamais agressif |
| Vente | `CommandSound(SellUnit)` | `shop_sell` (impactTin) | générique | « Je récupère des lueurs » : tôle + petit tintement montant |
| Relance | `CommandSound(Reroll)` | `shop_reroll` (bookFlip : prise 01 à -31 dB RMS) + clic | générique et irrégulier | Cartes battues, court et franc |
| Relance gratuite | idem (`Player.FreeRoll`) | même son | manquant (P3) | Même son + tintement léger « offert » |
| Verrouiller, déverrouiller une offre | `AfterSend` → `ShopLock` / `ShopUnlock` | close_* / open_* + clic | bon (doublon) | — |
| Monter le rang de l'avant-poste | `Command.LevelUpOutpost`, `CommandSound` → `None` | clic seulement | **manquant** | Petite fanfare de progression, le motif Lueur |
| Palier de famille (synergie) atteint | `PrototypeSynergies.Celebrate` | `FamilyTier` (glass ×0,76) | bon, un peu discret | Accord scintillant, +2 dB |
| Revenu et intérêts en début de préparation | — | aucun (le revenu est joué en fin de combat par les lueurs) | bon | — |

### 1.3 Plateau, unités et objets

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Prise d'une unité | `PrototypeInteraction` l. 105, `PrototypeGameController` l. 643 | `board_pickup` (pluck) | bon | — |
| Pose valide | `CommandSound(PlaceUnit / MoveUnit)` | `board_drop` (impactWood light) | bon | — |
| Pose impossible | `AfterSend` échec | `shop_denied` | générique | Accepté tel quel (même famille que les refus) |
| Fusion ★★ | `CommandSound(…, fusion: true)` | `board_fusion` (STEEL02, STEEL10) + ducking | bon | — |
| Fusion ★★★ | idem | **le même son** que ★★ | manquant | Plus ample, plus grave, plus long : « transcendance » |
| Choix d'Éveil | `PrototypeFusion.ShowAwakening`, `ChooseAwakening` | clic | manquant | Petite montée de pouvoir |
| Équiper, déplacer un objet | `CommandSound(EquipItem / MoveItem)` | `board_drop` (bois) | générique | Clic métallique (boucle, fermoir) |
| Retirer un objet | `CommandSound(UnequipItem)` | `board_pickup` | générique | Cuir qu'on défait |
| Jeter un objet, donner un objet | `DiscardItem`, `GiveItem` | clic | manquant | Cuir lâché / tendu |
| Choisir un butin (objet) | `CommandSound(ChooseLoot)` | `shop_buy` (pièces) | générique (faux sens : on ne paie pas) | Sac qu'on referme |
| Choisir une relique (Grande halte, élite) | `ChooseRelic`, `EquipRelic` | clic | manquant | Objet rare : fermoir + éclat |
| Choisir un pacte | `ChoosePact` | clic | manquant (P3) | Cloche grave, solennelle |
| Prêt | `CommandSound(Ready)` | `run_ready` (confirmation) + clic | bon (doublon) | — |
| Annuler Prêt | `Unready` | clic | bon | — |

### 1.4 Combat

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Début du combat | `CombatStarted` | `cmb_start` (lowThreeTone, phaserUp1) + fondu musical | générique (digital) | Rideau qui se lève, ton de la nouvelle musique |
| Placement, tour d'une unité, attaque ordinaire | `UnitPlaced`, `TurnStarted`, `SkillUsed` hors Ultime | aucun | bon (choix 0.7.1) | Sobriété |
| Coup léger (< 15 % PV max) | `Damage` | `cmb_hit_light` (impactPunch_medium) | bon | — |
| Coup lourd (≥ 15 %) | `Damage` | `cmb_hit_heavy` (impactPunch_heavy) | bon | — |
| Coup critique | `Damage` + `Critical` | `cmb_hit_crit` (0,12 à 0,17 s) ; × 0,6 en x2 et x4 | **trop faible** | Le son le plus brillant et le plus « gros » des coups ordinaires |
| Coup absorbé par un bouclier | `Damage` avec `Absorbed` | `cmb_hit_shield` (impactPlate) | bon | — |
| Coup de zone | `SkillUsed.TargetCount > 1` | un seul impact par étape | bon | — |
| Soin | `Heal` | `cmb_heal` (powerUp7-9), 2 voix au plus | générique (8 bits) | Carillon doux qui monte |
| Gain de bouclier | `ShieldGained` | `cmb_shield_gain` (impactPlate_medium) | répétitif au départ (bonus de famille, Relève) | Fermeture de bouclier ; muet pendant la mise en place |
| Jauge d'Ultime pleine | `ManaChanged` jusqu'au maximum | `ult_ready` (highUp, pepSound3, phaserUp2), les deux camps | générique et répétitif | Annonce claire pour mes unités, plus bas pour l'ennemi |
| Ultime lancée | `SkillUsed` emplacement Ultime | `ult_cast` (zap1, zap2, zapTwoTone) + ducking | générique (hors ton) | Souffle qui monte, solennel |
| Impact d'Ultime | `Damage` du lanceur | `ult_impact` (impactMining) | bon | — |
| Étourdissement | `Stunned` | `cmb_stun` (impactBell, bong), 1 par seconde et par cible | bon | — |
| Invocation | `Summoned` | `cmb_summon` (phaserUp) | générique | Apparition : souffle + éclat |
| Mort d'une unité alliée | `UnitDied`, camp joueur | `cmb_death_unit` (phaserDown, lowDown) | générique (« game over » arcade) | Chute + lueur qui s'élève, doux-amer |
| Mort d'un ennemi | `UnitDied`, camp ennemi | `cmb_death_enemy` (impactGlass_heavy) | bon | — |
| Mort d'un mini-boss ou du boss | `UnitDied`, définition avec `PhaseTwo` | le même que l'ennemi ordinaire | **manquant** | Moment de délivrance : coup d'orchestre long, ducking |
| Deuxième phase d'un mini-boss | `PhaseChanged` | `ult_cast` (zap) | **générique** | Menace qui monte d'un cran : coup d'orchestre grave, musique étouffée un instant |
| Vague du Silence | `SilenceTick` + `Damage` drapeau `Silence` | `cmb_silence_tick` (PIZZI) à -3 dB + `cmb_hit_silence` + passe-bas | bon, mais trop fort et répétitif après 3 vagues | Le Silence avance : de plus en plus étouffé, pas de plus en plus fort |
| Parade (coup annulé) | `EffectNegated` | `sts_negated` (impactMetal_light) | bon | — |
| Charme | `StatusApplied` Charm | `sts_charm` (SAX) | bon (rare, signature d'Ysold) | — |
| Provocation, furtivité, voile, garde d'Ultime | `StatusApplied` autres | aucun | manquant (P3) | — |
| Défensif raté faute de mana | `DefensiveFailed` | aucun | bon (P3 au mieux) | — |
| Bonus ou malus de stat en combat | `StatChanged` (`ActionIndex > 0`) | aucun | manquant (P2) | Montée / descente courte, très basse |
| Déplacement (Roque, échange, Détour) | `PositionChanged` | aucun | manquant (P2) | Glissement bref |
| Combinaison élémentaire (Éclipse, Brasier, Fonte…) | `Combo` (`Value` = `UltimateCombo`) | `Assistance` (phaserUp ×1,32) au niveau des retours du joueur | **générique** (10 combinaisons, 1 son) | Signature commune + couleur par combinaison |
| Fin de combat | `CombatEnded` | `cmb_end` (synthé, roulement de bruit) | générique | Coupure nette avant le résultat |

### 1.5 Effets sur la durée

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Poison posé ou cumulé | `EffectApplied` Poison (réémis à chaque cumul) | `sts_charm` (SAX) | **répétitif, hors sens** | Bulle sourde, une fois par cible ; le cumul est muet |
| Brûlure posée | `EffectApplied` Burn (aussi par les Braises à chaque coup) | SAX | **répétitif** | Petit souffle sec, une fois |
| Corruption | `EffectApplied` Corruption | SAX | générique | Bruit sourd et grave, un peu étouffé |
| Saignement | `EffectApplied` Bleed | SAX | générique | Coupure sèche |
| Ralentissement (dont Givre au départ) | `EffectApplied` Slow | SAX | générique, trop au départ | Son qui « retombe » |
| Accélération | `EffectApplied` Haste | `cmb_heal` | générique (confondu avec un soin) | Souffle qui monte |
| Régénération posée (dont Source) | `EffectApplied` Regeneration | `cmb_heal` (rejoué à chaque action par la Source) | répétitif | Soin plus léger, une fois |
| Marque | `EffectApplied` Mark | SAX | générique | Cible verrouillée : clic métallique |
| Lien d'âme | `EffectApplied` SoulLink (émis deux fois : lanceur et cible) | `cmb_shield_gain` ×2 | générique et doublé | Un seul tintement de lien |
| Mutisme | `EffectApplied` Mute | SAX | générique | Son étouffé (même famille que le Silence) |
| Gel | `EffectApplied` Freeze | `cmb_stun` | générique (confondu avec l'étourdissement) | Glace qui prend |
| Garde de givre | `EffectApplied` FrostWard | aucun | bon | — |
| Tick de dégâts (Poison, Brûlure, Corruption, Saignement) | `EffectTick`, `Value2 < 0` | aucun | **manquant** | On comprend pourquoi les PV baissent, sans fatigue |
| Tick de régénération | `EffectTick`, `Value2 > 0` | aucun | manquant | Petit tintement très bas |
| Compteur mis à jour | `EffectUpdated` | aucun | bon (muet) | — |
| Fin d'effet | `EffectEnded` | aucun | bon, sauf Gel brisé (P3) | — |

### 1.6 Cases de terrain

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Autel, Rune (passifs) | — | aucun | bon | — |
| Ronces : dégâts au début de l'action | `Damage` avec `Actor = -1`, sans drapeau | `cmb_hit_light` | générique | Piqûre légère, distincte d'un coup |
| Brume : voile posé au départ | `StatusApplied` HitNegation | aucun, puis parade | bon | — |
| Source : régénération réappliquée | `EffectApplied` Regeneration à chaque action | `cmb_heal` | répétitif | Muet au rafraîchissement, tick très bas |
| Givre : ralentissement au départ | `EffectApplied` Slow à `ActionIndex 0` | SAX par unité concernée | trop fort | Muet au départ (le début de combat suffit) |
| Braises : brûlure à chaque coup reçu | `EffectApplied` Burn | SAX à chaque coup | **répétitif** | Muet si la brûlure est déjà active |

### 1.7 Fin de combat et fin de run

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Victoire de round | `PrototypeAudio.Result` depuis `FinishReplay` | `cmb_end` + `run_round_win` (NES) + 0,4 s `Victory` (PIZZI) + lueurs | **trop fort** (deux jingles) | Une seule phrase de victoire, puis le gain |
| Défaite de round | idem | `cmb_end` + `run_veil_loss` + `run_round_loss` + `Defeat` + lueurs | **trop fort** (perte de Voile noyée) | Phrase de défaite, puis la perte de Voile seule, bien audible |
| Égalité | `Outcome == Draw` | `cmb_end` + lueurs | manquant | Phrase neutre courte |
| Gain de lueurs | `_coins` dans `Update`, 8 par seconde | `run_glimmer` × revenu, hauteur fixe | répétitif si le revenu est élevé (2 s et plus) | Décompte qui monte, plafonné |
| Bilan de round (panneau) | `EndScreen.Show` | aucun | bon (les sons précédents suffisent) | — |
| Victoire de la run | `State.Phase == RunPhase.Won` | identique à un round | **manquant** | Moment unique, plus long, motif Lueur |
| Défaite de la run (Voile à 0) | phase de fin perdue | identique à un round | **manquant** | Le Silence gagne : défaite étirée, puis vrai silence |

### 1.8 Carte, reliques et mystères

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Ouvrir la carte à embranchements | `OpenMap` | clic | générique | Parchemin qu'on déroule |
| Choisir une porte (vote en duo) | `ChooseDoor` (`PrototypeMap`, `RivalPreview`) | clic | générique | Porte qui s'entrouvre, court |
| Marchand (activer, désactiver) | `ToggleMerchant` | clic | générique | Bourse (pièces très bas) |
| Mystère : ouvrir, résoudre | `ObserveMystery`, `ResolveMystery` | clic | manquant | « Question » à l'ouverture, cloche grave au choix |
| Annonce du round (élite, boss) | `Banner()` | aucun (seul le thème du boss change) | manquant (P3) | Stinger court à l'élite et au boss |

### 1.9 Méta : titre, Domaine, Salle d'armes, Menace, bilan, Archives

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Écran titre | `Theme(Titre)` | `mus_titre` | bon (hors périmètre) | — |
| Domaine : marche d'Aurun | `CampScreen.Tick` (`wasMoving`) | aucun | **manquant** | Pas sur bois ou gravier, très bas, au rythme du rebond |
| Domaine : arrivée devant une porte | `Draw` (`nearby` change) | aucun | manquant (P3) | Petit « pip » |
| Domaine : entrer dans un bâtiment | `Enter()` (clavier, manette, clic sur `prompt` qui n'est pas un bouton) | **aucun** (clic seulement par la souris sur la zone) | manquant | Porte qui s'ouvre |
| Domaine : sortir | `Close()` | clic | générique | Porte qui se ferme |
| Salle d'armes : acheter un talent | `CampOffers` → `p.Buy(branch)` | clic | **manquant** | Forge : métal + lueur |
| Salle d'armes : réinitialiser | `p.ResetTree()` | clic | générique | Livre qu'on referme, tintements qui reviennent |
| Portail : choisir la Menace | `p.ChooseThreat(level)` | clic | manquant | Cloche de plus en plus grave avec le niveau |
| Partir (lancer la run) | `depart` | clic | manquant | Porte + cloche « Prêt » |
| Bilan de fin : score, Menace, Archives versées | `PrototypeCamp` l. 56-68 | aucun | **manquant** | Décompte des Archives, tintement final |

### 1.10 Coop en ligne

| Moment | Déclencheur | Son actuel | Verdict | Feedback souhaité |
|---|---|---|---|---|
| Mes actions | `OnNetApplied` → `AfterSend` | comme en solo | bon | — |
| Actions de l'allié (achat, vente, pose) | `OnNetApplied`, branche « allié » | aucun | bon (évite le bruit) | — |
| L'allié est Prêt | `OnNetApplied` `Ready` d'un autre joueur | aucun | manquant | « Il est prêt » : cloche plus basse que la mienne |
| Don reçu (unité, lueurs, objet) | `GiveUnit`, `GiveLueurs`, `GiveItem` de l'allié | aucun | manquant | Tintement « cadeau » |
| Demande de copie ou de relais | `RequestCopy`, `AcceptRelay`, `DeclineRelay` | clic de mon côté, rien chez l'allié | manquant | « Question » chez celui qui reçoit |
| Allié connecté, déconnecté, désynchronisation | `PartnerJoined`, `Disconnected`, `Desync` | aucun | manquant | Confirmation / refus grave, une fois |

---

## 2. Changements prioritaires (23), classés par impact sur le ressenti

Conventions : « ×1,19 » = hauteur de lecture (1,19 ≈ +3 demi-tons) ; « -9 dB » = gain du son avant le bus (voir la table du §3.2) ; « prio » = priorité de voix sur 10 (§3.2). Tous les sons restent déclenchés dans `RogueLikeGame.UI`, jamais dans `Gameplay`. Les sources marquées `.forge` sont à copier depuis `.forge/audio-dl/` vers `Audio/SFX/Kenney/` sous le nom indiqué (§5).

### P1 — à faire en premier

**P1-1. Effets sur la durée : une table par effet, et le cumul devient muet.**
- Déclencheur : `CombatEventType.EffectApplied` dans `PrototypeAudio.Cue` et `Replay` (`e.Effect`, `e.Target`, `e.ActionIndex`).
- Son : nouveau son `StsAfflict` (`.forge` impact-sounds `impactSoft_medium_000/001/002` → `sts_afflict_01..03.ogg`), nouveau `StsBoon` (`.forge` interface-sounds `maximize_001/002/003` → `sts_boon_01..03.ogg`), nouveau `StsFreeze` (`.forge` impact-sounds `impactGlass_medium_000/002/004` → `sts_freeze_01..03.ogg`), et sons existants transposés :

| Effet | Son, hauteur, gain | Prio |
|---|---|---|
| Poison | `StsAfflict` ×1,19, -9 dB | 2 |
| Brûlure | `StsAfflict` ×1,06, -9 dB | 2 |
| Corruption | `StsAfflict` ×0,79, -9 dB, + `CmbHitSilence` ×1,5 à -16 dB en couche | 2 |
| Saignement | `StsAfflict` ×0,94, -9 dB | 2 |
| Ralentissement | `StsAfflict` ×0,67, -10 dB | 2 |
| Accélération | `StsBoon` ×1,19, -9 dB | 2 |
| Régénération | `CmbHeal` ×1,12, -9 dB | 2 |
| Marque | `ItemEquip` (P2-19) ×0,8, -8 dB ; d'ici là `StsNegated` ×0,75 | 3 |
| Lien d'âme | `StsBoon` ×0,89, -8 dB, **une seule fois** (ignorer l'événement miroir : `e.Target == e.Actor`) | 3 |
| Mutisme | `CmbHitSilence` ×1,33, -10 dB | 3 |
| Gel | `StsFreeze` ×1,0, -6 dB | 5 |
| Garde de givre | aucun | — |
| Autres valeurs (`Damage`… `SwapWithCaster`) | aucun | — |

- Règles : (a) **muet si l'effet est déjà actif sur la cible** : `PrototypeAudio` tient un ensemble `(cible, EffectKind)` alimenté par `EffectApplied` et vidé par `EffectEnded` et `Theme()` ; un cumul ou un rafraîchissement ne joue rien. Cela règle les Braises, la Source et le Poison qui se cumule. (b) **muet pendant la mise en place** : `e.ActionIndex == 0` (Givre, Brume, bonus de famille). (c) 1 son d'effet par étape de `Replay` au plus (le plus prioritaire, comme les impacts), 2 voix d'effet simultanées au plus. (d) Hauteur aléatoire ±3 %. (e) Pas de ducking.

**P1-2. Un seul son par action du joueur (supprimer le clic en doublon).**
- Déclencheur : `PrototypeGameController.Click()` (l. 235-242).
- Changement : ajouter un paramètre `bool quiet = false` (ou un helper `Command(...)`) qui n'appelle pas `_audio.Play(UiClick)`. L'utiliser pour : Acheter, cartes de boutique (`buySurface`), Relancer, Monter le rang, Verrouiller (bouton et cadenas), Prêt, cartes d'Éveil (`PrototypeFusion` l. 190), choix de butin et de relique (`PrototypeRelics`), portes (`PrototypeCombatView` l. 275, `PrototypeMap`). Si la commande échoue, `ShopDenied` joue seul (déjà le cas dans `AfterSend`).
- Règles : le survol reste ; sur mobile, le son d'action part au toucher (pas de délai).

**P1-3. Achat et relance : un retour net à chaque prise.**
- Déclencheur : `CommandSound(CommandKind.BuyUnit)` et `(Reroll)`.
- Son : remplacer `shop_buy_01.ogg` par handleCoins coupé aux 0,35 premières secondes avec fondu de 40 ms (ffmpeg `atrim=0:0.35,afade=t=out:st=0.31:d=0.04`), puis normalisé comme au #046 (RMS -16 dB, crête -1 dBFS) ; ajouter `shop_buy_03.ogg` à partir de handleCoins2 coupé pareil. Superposer à chaque achat `RunGlimmer` ×1,26, -8 dB, **décalé de 50 ms** (le « ching »). Relance : remplacer `shop_reroll_01.ogg` par bookFlip2 (déjà en prise 03) coupé à 0,3 s, ou par `.forge` `bookFlip3` coupé.
- Règles : prio 9 (jamais volé) ; hauteur ±4 % ; achats rapides successifs : si le dernier achat date de moins de 0,4 s, la hauteur monte de +2 demi-tons (×1,12) jusqu'à 3 paliers, pour donner de l'élan (remise à zéro après 1 s sans achat). Vente : superposer `RunGlimmer` ×0,89, -10 dB, 30 ms après `shop_sell`.

**P1-4. Fin de combat : une séquence ordonnée, une seule phrase musicale.**
- Déclencheur : `PrototypeAudio.Result(outcome, loss, coins)`, appelé depuis `PrototypeCombatView.FinishReplay` (l. 626). Ajouter un argument `RunPhase phase` (lu après `_session.Run.Finish()`).
- Séquence (file d'attente de sons datés, vidée dans `Update`) :

| t | Victoire de round | Défaite de round | Égalité |
|---|---|---|---|
| 0 | `CmbEnd` (si pas déjà joué) | `CmbEnd` | `CmbEnd` |
| 0,25 s | jingle `Victory` | jingle `Defeat` | `RunRoundWin` ×0,89, -6 dB (phrase neutre) |
| 0,9 s | — | `RunVeilLoss` à -2 dB, prio 9 (si `loss > 0`) | `RunVeilLoss` si `loss > 0` |
| 1,2 s | lueurs | lueurs (après la perte de Voile) | lueurs |

- `RunRoundWin` et `RunRoundLoss` ne jouent plus en même temps que le jingle (ils restent dans la banque pour l'égalité et la coop).
- Lueurs : `n = min(coins, 8)` tintements espacés de 90 ms, hauteur de ×1,0 à ×1,5 en montant (pas de hasard), le dernier à +3 dB. Si le revenu dépasse 8, chaque tintement représente plusieurs lueurs (le chiffre affiché fait foi).
- Fin de run : voir P2-15 ; dans ce lot, au minimum, `phase == RunPhase.Won` joue `Victory` puis `BoardRankUp` (P1-6) à 1,2 s, et `phase == RunPhase.Lost` joue `Defeat` ×0,89 puis rien pendant 1,5 s (pas de lueurs).
- Règles : la musique s'éteint déjà en 1 s (`_result`) ; jingle à -4 dB sur le bus Music (au lieu de -6).

**P1-5. Le coup critique devient le plus gros des coups ordinaires.**
- Déclencheur : `Damage` avec `CombatEventFlags.Critical` (`Cue` → `CmbHitCrit`).
- Son : couche de deux sons existants, lancés ensemble : `cmb_hit_crit` (impactMetal_heavy) ×0,95 à -4 dB + `cmb_hit_heavy` ×0,85 à -7 dB (corps). Optionnel : `sts_negated` ×1,5 à -14 dB, 30 ms après (éclat).
- Règles : prio 8 ; **jamais atténué en x2 et x4** (aujourd'hui × 0,6) ; hauteur ±5 % sur la couche métal seulement ; 2 critiques au plus par seconde (au-delà, le critique suivant joue sa seule couche métal).

**P1-6. Monter le rang de l'avant-poste a enfin un son.**
- Déclencheur : `CommandSound(CommandKind.LevelUpOutpost)` dans `AfterSend` (aujourd'hui `None`).
- Son : nouveau `BoardRankUp` (`.forge` interface-sounds `confirmation_002` → `board_rank_up_01.ogg`, et `.forge` music-jingles `jingles_HIT14` → `board_rank_up_02.ogg`) + 3 `RunGlimmer` à ×1,0 / ×1,12 / ×1,19 / espacés de 70 ms (degrés 1, 2, ♭3 : le début du motif Lueur). Secours de synthèse : cloches 523, 587, 622, 784 Hz (motif Lueur complet, §5).
- Règles : prio 9 ; ducking musique -3 dB pendant 0,8 s.

**P1-7. Fusion ★★★ et Éveil distincts.**
- Déclencheur : `CommandSound(kind, fusion)` → remplacer `bool fusion` par `int fusionStars` (`result.Fusions.Max(f => f.Stars)`, 0 sans fusion) dans `AfterSend` et `PrototypeInteraction.Act`. Éveil : `CommandSound(ChooseAwakening)`.
- Son : ★★ inchangé (`BoardFusion`). ★★★ : `BoardFusion` ×0,84 à 0 dB + `UltImpact` ×1,12 à -8 dB, ducking -5 dB pendant la durée du clip + 0,5 s. Éveil choisi : `UltReady` ×0,89 à -4 dB (variante `AwakeningChosen`, P2-14 remplacera la source).
- Règles : prio 9 ; pas de son d'achat en plus d'une fusion ★★★ (la fusion couvre l'achat).

**P1-8. Deuxième phase des mini-boss : un vrai signal.**
- Déclencheur : `CombatEventType.PhaseChanged` (aujourd'hui `UltCast`).
- Son : nouveau `CmbBossPhase` (`.forge` music-jingles `jingles_HIT03`, `HIT09`, `HIT10`, 0,75 s → `cmb_boss_phase_01..03.ogg`) joué ×0,89, -3 dB.
- Règles : prio 10 ; ducking musique -6 dB pendant 1,5 s ; le passe-bas de la musique descend à 2 kHz pendant 1,2 s puis remonte à sa valeur (Silence compris) ; les autres sons de l'étape sont joués (l'impact reste audible).

**P1-9. Une table explicite par son (bus, gain, priorité) au lieu de l'ordre de l'enum.**
- Déclencheur : `PrototypeAudio.Play` (calcul de `gain`, `ui`, `Priority`).
- Changement : une fonction pure `PrototypeAudio.Spec(Sound) => (int Bus, float GainDb, int Priority, float Jitter, float Cooldown)` couvrant **chaque** valeur de `Sound` (table du §3.2), et `Variation(Sound) => (Sound Clip, float Pitch, float GainDb)`. Supprimer les comparaisons `s >= ShopBuy`. Corrige par effet de bord : `CmbSilenceTick` (passe de -3 à -8 dB), `Assistance` (de -3 à -5 dB, prio 8), `RunRoundWin` et `RunRoundLoss`.
- Règles : la table est testée (§5) ; tout nouveau son sans entrée fait échouer les tests.

**P1-10. Combat en x2 et x4 : on garde l'essentiel, on enlève le bruit.**
- Déclencheur : `Replay(…, speed)` et `Play(s, speed)`.
- Règles détaillées au §3.3 : en x4, plus de ticks, plus de sons d'effet (sauf Gel et Charme), plus de gain de bouclier ni de jauge pleine ennemie ; critique, mort, Ultime, deuxième phase et combinaison jamais coupés ni atténués.

### P2 — dans le même lot si possible, sinon juste après

**P2-11. Ticks de dégâts et de soin sur la durée, très discrets.**
- Déclencheur : `CombatEventType.EffectTick` ; `e.Effect` = type, `e.Value2` = variation signée de PV, `e.Value3` = bouclier consommé.
- Son : dégâts (`Value2 < 0`) : `StsAfflict` à la hauteur de l'effet du tableau P1-1 × 1,12, -15 dB ; si `Value3 > 0` et `Value2 == 0`, `CmbHitShield` ×1,3 à -15 dB. Soin (`Value2 > 0`) : variante `RegenTick` = `CmbHeal` ×1,26 à -15 dB. `Value2 == 0` : rien.
- Règles : prio 1 ; un tick par étape au plus ; 0,25 s entre deux ticks (toutes cibles confondues) en x1, 0,5 s en x2, aucun en x4 ; ne coupe jamais une autre voix (`free < 0` → abandon).

**P2-12. Combinaisons élémentaires : une signature, dix couleurs.**
- Déclencheur : `CombatEventType.Combo`, `(UltimateCombo)e.Value`.
- Son : nouveau `CmbCombo` (`.forge` music-jingles `jingles_HIT00`, `HIT07`, `HIT08`, 0,28 s → `cmb_combo_01..03.ogg`), -5 dB, hauteur par combinaison (gamme mineure, aucune paire identique) :

| Brasier | Vapeurs | Éboulement | Éclipse | Gouffre | Éclats | Fonte | Racines | Aurore | Corruption |
|---|---|---|---|---|---|---|---|---|---|
| ×1,00 | ×1,19 | ×0,75 | ×0,67 + `CmbHitSilence` ×1,2 à -12 dB | ×0,79 | ×1,33 | ×0,89 | ×0,84 | ×1,26 | ×0,94 |

- Règles : prio 8 ; ducking -3 dB pendant 0,6 s ; pas de variation aléatoire de hauteur (la hauteur porte l'information) ; volume ±1 dB.

**P2-13. Mort d'un mini-boss ou du boss.**
- Déclencheur : `UnitDied` dont la cible ennemie a `Definition.PhaseTwo != null`, ou l'unité ennemie aux PV max les plus élevés quand `CombatTheme == Sound.Boss`.
- Son : nouveau `CmbDeathBoss` (`.forge` music-jingles `jingles_HIT15` (1,16 s) et `HIT11` (0,96 s) → `cmb_death_boss_01..02.ogg`) à -3 dB + `CmbDeathEnemy` ×0,8 à -6 dB en couche.
- Règles : prio 10 ; ducking -8 dB pendant 1,5 s ; contourne la fenêtre de 80 ms des morts.

**P2-14. Remplacer les sons « arcade spatiale » par des timbres accordés à la musique.**
- Déclencheurs et sources (sans nouveau téléchargement) :

| Son | Aujourd'hui | Proposition |
|---|---|---|
| `CmbStart` | lowThreeTone, phaserUp1 | `.forge` `jingles_HIT05` (0,61 s) et `HIT04` (0,64 s), -6 dB |
| `CmbHeal` | powerUp7-9 | `.forge` `glass_001`, `glass_004`, `glass_006` (interface-sounds) ×0,89, -9 dB, en attendant un vrai carillon (§4) |
| `CmbSummon` | phaserUp3/6/7 | `.forge` `maximize_004/005/006` + `CmbHitSilence` ×1,4 à -14 dB (souffle) |
| `CmbDeathUnit` | phaserDown1/3, lowDown | `.forge` `jingles_PIZZI00` (0,49 s), `PIZZI04` (0,56 s), `PIZZI08` (0,57 s), ×0,94, -6 dB (cordes pincées qui descendent : doux-amer) |
| `UltReady` | highUp, pepSound3, phaserUp2 | `.forge` `jingles_HIT00`, `HIT12`, `HIT16` (0,28 s) ×1,19, -9 dB — **à départager avec P2-12** si l'écoute les confond ; sinon synthé (§5) |
| `UltCast` | zap1, zap2, zapTwoTone | synthé `PrototypeSynth` : `Patch("ult_cast", 900, 110, 660, .25, 392, 587)` (souffle montant + quinte), ou `.forge` `doorOpen_2` ×1,5 superposé à `maximize_001` ×0,7 |
| `Assistance` | `CmbSummon` ×1,32 | remplacé par `CmbCombo` (P2-12) |

- Règles : remplacement fichier par fichier, sans code (la banque reprend le fichier Kenney du même nom) ; une écoute de Woody valide chaque ligne avant fusion.

**P2-15. Victoire et défaite de la run.**
- Déclencheur : `Result(…, phase)` avec `RunPhase.Won` ou `RunPhase.Lost` (P1-4), puis `EndScreen.Show` (l. 650, `won`).
- Son provisoire : victoire = `Victory` + `CmbDeathBoss` ×1,12 à -6 dB à 0,1 s + `BoardRankUp` à 1,2 s ; défaite = `Defeat` ×0,84 + `CmbHitSilence` ×0,7 à -6 dB, puis 2 s sans aucun son, filtre passe-bas de la musique à 800 Hz si elle reprend. Version définitive : nouveaux jingles longs (§4).
- Règles : prio 10, ducking total (la musique est déjà éteinte).

**P2-16. Le Domaine : marche, portes, Salle d'armes, Menace, départ.**
- Déclencheurs dans `PrototypeCamp.cs` (`CampScreen`) :
  - Pas : dans `Tick()`, quand `wasMoving` ; un pas à chaque passage du rebond par zéro (`Mathf.Sin(Time.unscaledTime * 12)` change de signe, soit environ 0,26 s). Son : nouveau `MetaStep` (`.forge` `footstep_wood_000/001/002` → `meta_step_01..03.ogg`), -18 dB, ×0,9 à ×1,1 aléatoire, pied gauche et pied droit à ±2 %. Avec `_reduced`, garder les pas (ce sont des sons, pas des effets visuels).
  - Entrer : `Enter()` → nouveau `MetaDoorOpen` (`.forge` `doorOpen_1`, `doorOpen_2` → `meta_door_open_01..02.ogg`), -9 dB. Sortir : `Close()` → `MetaDoorClose` (`.forge` `doorClose_1`, `doorClose_2`), -10 dB, sans `UiClick`.
  - Approche d'une porte (`nearby` passe à une porte) : `UiHover` ×0,8 à -14 dB (P3, peu coûteux).
  - Talent acheté (`p.Buy(branch)` réussi) : `ItemEquip` (P2-19) + `RunGlimmer` ×1,19 à 60 ms, -4 dB. Talent indisponible (bouton désactivé) : rien. Réinitialiser : nouveau `MetaPage` (`.forge` `bookClose`) puis `n` tintements `RunGlimmer` descendants (n = rangs rendus, 6 au plus).
  - Menace choisie (`p.ChooseThreat(level)` réussi) : variante `ThreatSet` = `RunVeilLoss` à la hauteur ×(1 - 0,04 × niveau), -8 dB : plus la Menace monte, plus la cloche est grave.
  - Partir : `MetaDoorOpen` ×0,9 + `RunReady` à 0,2 s.
- Règles : bus SFX ; prio 9 pour les achats et choix, 1 pour les pas.

**P2-17. Bilan de fin et Archives.**
- Déclencheur : écran de bilan du Domaine (`PrototypeCamp`, l. 56-68 : `scoreTotal`, `campReceipt`).
- Son : à l'affichage, `MetaPage` (`.forge` `bookOpen`) ; puis décompte des Archives : variante `FamilyTier` (glass ×0,76), 1 tintement par tranche de `max(1, gain / 10)` Archives, 10 au plus, hauteur montante ×0,76 → ×1,0, puis `BoardRankUp` si une nouvelle Menace est débloquée, sinon `RunGlimmer` ×1,26 à +2 dB en point final. « Archives déjà versées » : un seul tintement.
- Règles : décompte interrompu par un clic (le dernier tintement joue tout de suite).

**P2-18. Carte, portes, mystères, reliques.**
- Déclencheurs et sons : `OpenMap` → `MetaPage` (`.forge` `bookFlip3` ou `scroll_001` coupé à 0,4 s) ; `ChooseDoor` réussi → `MetaDoorOpen` ×1,12 à -10 dB ; `ToggleMerchant` → `ShopSell` ×1,2 à -10 dB ; `ObserveMystery` → nouveau son `.forge` `question_001` (fichier `meta_page_03.ogg` ou variante dédiée) ; `ResolveMystery` → `RunVeilLoss` ×1,26 à -8 dB (cloche du choix) ; `ChooseRelic` et `EquipRelic` → `ItemEquip` + `UltReady` ×0,84 à -6 dB ; `ChoosePact` → `RunVeilLoss` ×0,84 à -6 dB.
- Règles : prio 9, sans `UiClick` (P1-2).

**P2-19. Objets : le métal et le cuir plutôt que le bois.**
- Déclencheurs : `CommandSound(EquipItem / MoveItem)`, `(UnequipItem)`, `(DiscardItem)`, `(GiveItem)`, `(ChooseLoot)`.
- Son : nouveau `ItemEquip` (`.forge` rpg-audio `metalClick`, `metalLatch`, `beltHandle1` → `item_equip_01..03.ogg`), -6 dB ; nouveau `ItemDrop` (`.forge` `dropLeather`, `handleSmallLeather`, `handleSmallLeather2` → `item_drop_01..03.ogg`), -7 dB. Équiper, déplacer → `ItemEquip` ; retirer, jeter, choisir un butin → `ItemDrop` ; donner → `ItemDrop` ×1,12.
- Règles : prio 9, hauteur ±4 %.

**P2-20. Coop : entendre l'allié aux moments utiles.**
- Déclencheurs : `PrototypeOnline.OnNetApplied`, branche `command.PlayerId != Me` (l. 232) ; `peer.PartnerJoined` (l. 190) ; `peer.Disconnected` (l. 198) ; désynchronisation (l. 195).
- Son : nouvelle méthode `PrototypeAudio.PartnerSound(CommandKind)` : `Ready` → variante `PartnerReady` = `RunReady` ×0,84 à -6 dB ; `GiveUnit`, `GiveLueurs`, `GiveItem` vers moi → variante `GiftReceived` = `RunGlimmer` ×1,19 puis ×1,5 à 80 ms, -4 dB ; `RequestCopy` → `question_001` ; le reste → rien. Connexion → `RunReady` ×1,12 ; déconnexion et désynchronisation → `RunVeilLoss` ×1,26 à -8 dB, une fois.
- Règles : prio 9 ; un son d'allié au plus par seconde.

**P2-21. Cases de terrain.**
- Déclencheurs : Ronces = `Damage` avec `e.Actor == -1` et sans drapeau `Silence` ; Source et Braises sont réglées par P1-1 (a).
- Son : variante `ThornHit` = `CmbHitLight` ×1,35 à -9 dB (piqûre), prio 2, sans fusion avec l'impact principal de l'étape.

**P2-22. Statistiques et déplacements en combat.**
- Déclencheurs : `StatChanged` avec `ActionIndex > 0` (`Amount > 0` → variante `StatUp` = `StsBoon` ×1,12 à -11 dB ; `Amount < 0` → `StatDown` = `StsAfflict` ×0,84 à -11 dB) ; `PositionChanged` avec `ActionIndex > 0` → variante `Shift` = `ItemDrop` ×1,2 à -10 dB (Roque : `Actor != Target`, ×0,9).
- Règles : prio 2 ; 0,5 s entre deux sons du même type ; muets en x4.

**P2-23. Silence et jauge pleine : moins forts au fil du combat.**
- Déclencheurs : `SilenceTick` (`WaveNumber`) et `ManaChanged` jusqu'au maximum (`UltReady`).
- Règles : `CmbSilenceTick` à -8 dB pour les 3 premières vagues, puis -2 dB de moins par vague jusqu'à -14 dB (le passe-bas de la musique fait déjà monter la tension) ; `UltReady` : camp ennemi -4 dB sous le camp joueur, 1,5 s minimum entre deux annonces (toutes unités), muet en x4 pour l'ennemi.

---

## 3. Règles de mixage à corriger

### 3.1 État mesuré

- **Mixeur** (`Prototype.mixer`) : Master, Music, SFX, UI, tous à 0 dB, effet `Attenuation` seulement ; aucun limiteur, aucun sous-groupe, aucun Duck Volume ; quatre paramètres exposés. Curseurs à 0,8 par défaut (-3,9 dB chacun : -7,8 dB cumulés pour un effet à la valeur par défaut).
- **Gains dans le code** (`PrototypeAudio`) : musique 0,316 (-10 dB), descendue à 0,2 (-14 dB) pendant l'Ultime et la fusion ; jingles 0,5 (-6 dB) sur le bus Music ; effets de combat 0,5 (-6 dB) ; tout son `>= ShopBuy` 0,708 (-3 dB) ; clic 0,398 (-8 dB) ; survol 0,1 (-20 dB) ; volume ±0,75 dB aléatoire ; impacts × 0,6 (-4,4 dB) dès x2.
- **Loudness des musiques** (ebur128, intégré) : titre -16,0 LUFS ; préparation acte 1 -16,8, acte 2 -16,9, acte 3 -16,4 ; combat acte 1 -14,6, acte 2 -13,2, acte 3 -13,4 ; **boss -12,1**. L'écart atteint 4,7 dB : le boss et les combats des actes 2 et 3 couvrent les impacts plus que le combat de l'acte 1.
- **Effets** : la plupart à -16 à -22 dB RMS comme prévu au #046 ; exceptions faibles : `shop_buy_01` -30,1, `shop_reroll_01` -31,4, `run_veil_loss_01` -24,0, `cmb_shield_gain_01` -24,1, `cmb_hit_shield_01` -22,6.

### 3.2 Niveaux cibles (table `Spec` de P1-9)

Gain appliqué au son avant le bus ; les curseurs du joueur s'ajoutent. Priorité : 10 garde toujours sa voix, 1 cède toujours.

| Famille | Sons | Gain | Prio |
|---|---|---|---|
| Musique | thèmes, après correction par thème (ci-dessous) | -10 dB, ducking jusqu'à -18 dB | — |
| Jingles | `Victory`, `Defeat` | -4 dB (bus Music) | — |
| Moments majeurs | `CmbBossPhase`, `CmbDeathBoss`, fin de run | -3 dB | 10 |
| Retours du joueur | achat, vente, relance, fusion, Prêt, rang, Éveil, objets, Domaine (achats, choix) | -3 dB (verrou -6, prise et pose -5, refus -6) | 9 |
| Perte de Voile | `RunVeilLoss` (dans la séquence de fin) | -2 dB | 9 |
| Ultime | `UltCast` -5, `UltImpact` -4 | | 9 |
| Critique, combinaison | `CmbHitCrit` (couches P1-5), `CmbCombo` -5 | -4 dB | 8 |
| Morts | `CmbDeathEnemy`, `CmbDeathUnit` | -6 dB | 7 |
| Parade, gel | `StsNegated`, `StsFreeze` | -7, -6 dB | 6 |
| Impacts | lourd -6, léger -6, bouclier -7 | | 5 / 4 |
| Soin, étourdissement, invocation | -8, -7, -7 dB | | 3 |
| Bouclier gagné, jauge pleine | -10, -9 dB (ennemi -13) | | 3 |
| Effets posés, stats, déplacements | -8 à -11 dB | | 2 |
| Ticks, pas | -15, -18 dB | | 1 |
| Silence | `CmbSilenceTick` -8 → -14 dB, `CmbHitSilence` -8 dB | | 6 |
| Lueurs | `RunGlimmer` -9 dB (dernier +3 dB), `FamilyTier` -6 dB | | 9 |
| Interface | clic -8, survol -20 | | 9 |

**Correction par thème (dans le code, sans toucher aux fichiers)** : ramener chaque thème à -16 LUFS avant le gain de -10 dB, par une table `ThemeTrimDb(Sound, act)` : boss -3,9 dB ; combat acte 1 -1,4, acte 2 -2,8, acte 3 -2,6 ; préparation acte 1 +0,8, acte 2 +0,9, acte 3 +0,4 ; titre 0. À mesurer de nouveau si une musique est régénérée.

**Limiteur** : ajouter dans Unity (une fois, à la main, par Claude Code à l'intégration, car le générateur ne crée que les groupes et les paramètres) un effet `Compressor` en fin de Master : seuil -6 dB, ratio 10, attaque 2 ms, relâche 60 ms, gain de sortie 0 dB. Vérifier ensuite que `PrototypeAudioGenerator.MixerGroups()` ne l'efface pas (il ne réécrit que `exposedParameters`).

### 3.3 Sons qui se masquent

- **Clic + action** (P1-2) : supprimer le clic sur les boutons de commande.
- **Fin de combat** (P1-4) : un seul jingle, perte de Voile après le jingle, lueurs en dernier.
- **Impacts sous la musique du boss** : corrigé par la table de correction par thème (-3,9 dB sur le boss).
- **Effets posés en zone** : aujourd'hui sans plafond (une zone de Poison sur 5 ennemis = 5 jingles). Plafond : 1 son d'effet par étape, 2 voix d'effet simultanées.
- **Ultime prête des deux camps** : le camp ennemi passe sous le joueur (P2-23).
- **Silence** : le jingle PIZZI du Silence est tonal et peut frotter avec la tonalité de la musique ; le garder court et bas (P2-23).

### 3.4 Combat en x2 et x4

| Catégorie | x1 | x2 | x4 |
|---|---|---|---|
| Impacts légers et lourds | normal | -3 dB | -5 dB, 1 impact toutes les 0,12 s au plus |
| Critique, mort, Ultime, combinaison, deuxième phase, mort de boss | normal | normal | normal, jamais retirés du budget |
| Soin | normal | normal | seulement si le soin dépasse 15 % des PV max |
| Effets posés (P1-1) | normal | première pose seulement | aucun, sauf Gel et Charme |
| Ticks (P2-11) | 1 / 0,25 s | 1 / 0,5 s | aucun |
| Bouclier gagné, stats, déplacements | normal | -3 dB | aucun |
| Jauge pleine | normal | joueur seulement | joueur seulement |
| Silence | normal | normal | normal (c'est une information de rythme du combat) |

Budget de départs en x4 : 10 par seconde, dont 4 réservés aux priorités ≥ 7 (aujourd'hui 8 et 12 sans distinction de catégorie). Aucune accélération de hauteur avec la vitesse (le timbre doit rester reconnaissable).

### 3.5 Fatigue auditive en combat long

- **Régulateur de densité** : compter les départs d'effets de combat sur les 3 dernières secondes ; au-delà de 18, -2 dB sur les priorités ≤ 3 et un impact léger sur deux est ignoré ; retour à la normale sous 12.
- **Anti-répétition** : garder le tirage sans répéter la dernière prise ; passer la variation de hauteur des impacts de ±8 % à ±6 % (au-delà, les punchs Kenney sonnent « dessin animé ») et garder ±1,5 dB de volume.
- **Silence** : décroissance du niveau par vague (P2-23), le passe-bas de la musique porte l'escalade.
- **Ducking** : ne pas cumuler ; le ducking le plus profond en cours gagne, sans additionner. Profondeurs : Ultime -4 dB, fusion ★★ -4, ★★★ -5, rang -3, combinaison -3, deuxième phase -6, mort de boss -8. Attaque 80 ms (aujourd'hui la descente à 12 par seconde prend environ 10 ms), relâche 0,5 s.
- **Session de contrôle** : après le lot, une partie de 45 minutes enregistrée (capture système), loudness intégrée visée -24 LUFS ±2 sur PC, aucune crête au-dessus de -1 dBTP.

---

## 4. Ce qui demanderait de nouveaux sons (liste courte)

Rien n'est téléchargé. Chaque récupération demande l'accord explicite de Woody (fichier, source et taille annoncés avant), puis une ligne au registre de licences d'`AUDIO.md` §4.5. Licence visée : **CC0 1.0** (Freesound filtré « Creative Commons 0 », OpenGameArt filtré CC0), ou création maison avec `PrototypeSynth`, ou ACE-Step pour les jingles (déjà utilisé pour la musique, à déclarer sur Steam).

| Besoin | Pourquoi Kenney ne suffit pas | Piste |
|---|---|---|
| Carillon de soin doux (glockenspiel, 3 notes montantes) | Les sons de glass et powerUp sont soit trop secs, soit 8 bits | Freesound CC0 « glockenspiel » ou « celesta », ou synthé (cloches 523, 659, 784 Hz déjà dans `PrototypeSynth`) |
| Lancement d'Ultime (souffle + cordes ou chœur qui montent, 1 s) | Aucun souffle « solennel » dans les packs | Freesound CC0 « whoosh » + « string swell », ou synthé |
| Textures d'effets : bulle (Poison), crépitement (Brûlure), murmure (Corruption), goutte (Saignement), craquement de glace (Gel) | `impactSoft` transposé reste neutre | Freesound CC0, 5 fichiers de moins de 0,4 s |
| Jingle de victoire de run (8 à 15 s) et de défaite de run (6 à 10 s) | Les jingles Kenney durent environ 1 s | ACE-Step dans le style des musiques par acte, ou compositeur ; motifs Lueur et Silence d'`AUDIO.md` §1.2 |
| Ambiance du Domaine (vent, feu, oiseaux de nuit, 45 s en boucle) | Aucune ambiance dans les packs | Freesound CC0 |
| Stinger d'annonce d'élite et de boss (1 à 2 s) | `jingles_HIT` est trop court pour une annonce | ACE-Step ou synthé |

---

## 5. Découpage en un seul lot de code

**Branche** : `claude/<id>-audit-son` ou `codex/<id>-audit-son` (identifiant à attribuer dans `TASKS.md` par le coordinateur). Aucun fichier de `Scripts/Gameplay` n'est touché. Aucun fichier musical n'est touché.

### 5.1 Assets (copies de fichiers Kenney déjà présents dans `.forge`)

Copier dans `Assets/_Project/Audio/SFX/Kenney/`, avec le même traitement qu'au #046 (gain linéaire par famille : combat -18 dB RMS, retours -16, interface -20 ; crête ≤ -1 dBFS ; Vorbis q6 ; aucun filtre) :

| Nouveau `Sound` | Fichiers | Sources `.forge` |
|---|---|---|
| `StsAfflict` | `sts_afflict_01..03.ogg` | impact-sounds `impactSoft_medium_000/001/002` |
| `StsBoon` | `sts_boon_01..03.ogg` | interface-sounds `maximize_001/002/003` |
| `StsFreeze` | `sts_freeze_01..03.ogg` | impact-sounds `impactGlass_medium_000/002/004` |
| `CmbBossPhase` | `cmb_boss_phase_01..03.ogg` | music-jingles `jingles_HIT03/09/10` |
| `CmbDeathBoss` | `cmb_death_boss_01..02.ogg` | music-jingles `jingles_HIT15/11` |
| `CmbCombo` | `cmb_combo_01..03.ogg` | music-jingles `jingles_HIT00/07/08` |
| `BoardRankUp` | `board_rank_up_01..02.ogg` | interface-sounds `confirmation_002`, music-jingles `jingles_HIT14` |
| `ItemEquip` | `item_equip_01..03.ogg` | rpg-audio `metalClick`, `metalLatch`, `beltHandle1` |
| `ItemDrop` | `item_drop_01..03.ogg` | rpg-audio `dropLeather`, `handleSmallLeather`, `handleSmallLeather2` |
| `MetaStep` | `meta_step_01..03.ogg` | impact-sounds `footstep_wood_000/001/002` |
| `MetaDoorOpen` | `meta_door_open_01..02.ogg` | rpg-audio `doorOpen_1`, `doorOpen_2` |
| `MetaDoorClose` | `meta_door_close_01..02.ogg` | rpg-audio `doorClose_1`, `doorClose_2` |
| `MetaPage` | `meta_page_01..03.ogg` | rpg-audio `bookOpen`, `bookClose`, interface-sounds `question_001` |

Remplacements : `shop_buy_01.ogg` (handleCoins coupé à 0,35 s), nouveau `shop_buy_03.ogg` (handleCoins2 coupé), `shop_reroll_01.ogg` (bookFlip2 ou bookFlip3 coupé à 0,3 s). Les remplacements P2-14 (`cmb_start`, `cmb_heal`, `cmb_summon`, `cmb_death_unit`, `ult_ready`, `ult_cast`) sont **à faire après écoute de Woody**, dans le même lot si l'écoute a lieu avant la fusion, sinon dans un lot séparé sans code.
Les `.meta` sont créés par Unity à l'ouverture (Claude Code) ; la banque se régénère seule (`PrototypeAudioGenerator.Stale`) ou par le menu « Rogue Like Game/Audio/Générer les sons du prototype ».

### 5.2 Fichiers de code à modifier

| Fichier | Changements |
|---|---|
| `Scripts/UI/Sound.cs` | Insérer les 13 nouveaux sons **après `ShopUnlock` et avant `Preparation`** (ils ont des fichiers et doivent être dans la banque). Ajouter après `FamilyTier` les variantes sans fichier : `RegenTick`, `ThornHit`, `AwakeningChosen`, `StarThree`, `ThreatSet`, `PartnerReady`, `GiftReceived`, `StatUp`, `StatDown`, `Shift`. |
| `Scripts/UI/PrototypeAudio.cs` | `Spec(Sound)` (§3.2) et `Variation(Sound)` avec gain ; `EffectCue(EffectKind)` (P1-1) ; `ComboPitch(UltimateCombo)` (P2-12) ; `Cue` mis à jour (`EffectApplied`, `EffectTick`, `PhaseChanged`, `Combo`, `StatChanged`, `PositionChanged`, `UnitDied` boss, `Damage` avec `Actor == -1`) ; état `(cible, effet)` actif et règle `ActionIndex == 0` ; extraire les règles de filtrage dans une classe pure testable `CueGate` (cooldowns, vitesse, densité, ticks) ; `Play(Sound, int speed, float pitch = 1, float gainDb = 0)` ; couches (critique, achat, vente) via une table `Layers(Sound)` ; file de sons datés (`Schedule(Sound, float delay, float pitch, float gainDb)`) vidée dans `Update` ; `Result(outcome, loss, coins, RunPhase phase)` et fonction pure `ResultCues(…)` ; `CommandSound(CommandKind, int fusionStars)` et fonction pure `CommandCue(CommandKind, int fusionStars)` couvrant chaque `CommandKind` ; `PartnerSound(CommandKind)` ; `Duck(float db, float seconds)` (le plus profond gagne) ; `ThemeTrimDb(Sound, int act)` appliqué dans `Theme()` et `Update()`. |
| `Editor/PrototypeSynth.cs` | Une entrée de secours par nouveau son : `StsAfflict` `("sts_afflict", 220, 300, 140, .35)` ; `StsBoon` `("sts_boon", 260, 420, 880, .1, 1046)` ; `StsFreeze` `("sts_freeze", 300, 2400, 1800, .55, 3136)` ; `CmbBossPhase` `("cmb_boss_phase", 1200, 70, 45, .5, 220, 233)` ; `CmbDeathBoss` `("cmb_death_boss", 1500, 180, 40, .45, 392, 311, 262)` (motif Silence) ; `CmbCombo` `("cmb_combo", 450, 260, 520, .2, 784, 1175)` ; `BoardRankUp` `("board_rank_up", 700, 392, 784, .05, 523, 587, 622, 784)` (motif Lueur) ; `ItemEquip` `("item_equip", 150, 1800, 900, .3, 2637)` ; `ItemDrop` `("item_drop", 180, 260, 120, .5)` ; `MetaStep` `("meta_step", 90, 140, 70, .8)` ; `MetaDoorOpen` `("meta_door_open", 600, 110, 160, .6)` ; `MetaDoorClose` `("meta_door_close", 350, 160, 60, .55)` ; `MetaPage` `("meta_page", 250, 900, 400, .9)`. |
| `Editor/PrototypeAudioGenerator.cs` | Aucun changement structurel attendu (la boucle `CmbStart..Defeat` couvre les nouveaux sons) ; vérifier que `Stale()` détecte le décalage des indices de musique. |
| `Scripts/UI/PrototypeGameController.cs` | `Click(…, quiet)` (P1-2) ; boutons de commande en mode silencieux ; `AfterSend` : `fusionStars`, `LevelUpOutpost`. |
| `Scripts/UI/PrototypeInteraction.cs` | `CommandSound(command.Kind, stars)` (l. 169). |
| `Scripts/UI/PrototypeFusion.cs` | Carte d'Éveil sans `UiClick` (l. 190) ; le son part par `CommandSound(ChooseAwakening)`. |
| `Scripts/UI/PrototypeRelics.cs` | Butin et relique sans clic ; `ItemEquip` / `ItemDrop`. |
| `Scripts/UI/PrototypeMap.cs`, `PrototypeMystery.cs` | Ouverture de carte, portes, marchand, mystères (P2-18). |
| `Scripts/UI/PrototypeCombatView.cs` | `Result(…, State.Phase)` (l. 626) ; portes de `RivalPreview` (l. 275) sans clic doublé. |
| `Scripts/UI/PrototypeCamp.cs` | Pas, portes, talents, réinitialisation, Menace, départ, bilan et décompte des Archives (P2-16, P2-17). |
| `Scripts/UI/PrototypeOnline.cs` | `PartnerSound` dans `OnNetApplied` ; connexion, déconnexion, désynchronisation (P2-20). |
| `Scripts/UI/PrototypeTheme.cs` | Aperçu sonore au relâchement des curseurs de volume (Effets → `CmbHitHeavy`, Interface → `UiClick`). |
| `docs/AUDIO.md` | §7 : nouvelles lignes (fichiers, sources, gains) ; §4.5 : nombre de fichiers ; §2.9 : règles de vitesse et de densité ; journal. |

### 5.3 Tests EditMode (`Tests/EditMode/PrototypeAudioTests.cs`)

À **mettre à jour** :
- `EveryEventHasAnExplicitDefaultIncludingSilentEvents` : garder une entrée explicite pour **chaque** `CombatEventType`. Nouvelles valeurs attendues avec l'événement neutre du test (`Event(type)`, `ActionIndex = 1`, valeurs à 0) : `EffectApplied` → `None` (la valeur 0 n'est pas un effet sur la durée), `EffectTick` → `None` (`Value2 = 0`), `PhaseChanged` → `CmbBossPhase`, `Combo` → `CmbCombo`, `StatChanged` → `None` (`Amount = 0`), `PositionChanged` → `Shift`, `Damage` → `CmbHitLight` si `Actor >= 0` ; les autres inchangées. Remplacer les assertions d'`EffectApplied` par celles du nouveau test ci-dessous.
- `EffectsAreRepeatablePcmAndTakesDiffer` : `108` devient `147` (49 effets × 3 prises).
- `DistinctCuesReuseKenneyTakes` : nouvelle signature `(Clip, Pitch, GainDb)` et un cas par variante sans fichier (`RegenTick`, `ThornHit`, `AwakeningChosen`, `StarThree`, `ThreatSet`, `PartnerReady`, `GiftReceived`, `StatUp`, `StatDown`, `Shift`, `Assistance`, `FamilyTier`).
- `KenneyFilesFollowSynthNamesAndComeFirst` : inchangé, il doit passer avec les nouveaux fichiers (il échoue si un fichier copié ne suit pas le nom du patch).

À **ajouter** :
- `EffectCuesCoverEveryLastingEffect` : pour chaque `EffectKind` de `Poison` à `FrostWard`, le son, la hauteur et le gain du tableau P1-1 ; pour `Damage` à `SwapWithCaster`, `None`.
- `RefreshedOrSetupEffectsAreSilent` : via `CueGate`, une deuxième pose du même effet sur la même cible est muette, une pose sur une autre cible ne l'est pas, une pose après `EffectEnded` rejoue ; tout `EffectApplied`, `StatusApplied`, `ShieldGained` et `StatChanged` avec `ActionIndex == 0` est muet ; l'événement miroir du Lien d'âme est muet.
- `ComboPitchesAreDistinctAndInRange` : pour chaque `UltimateCombo` sauf `None`, hauteurs toutes différentes, entre 0,66 et 1,34.
- `EveryCommandKindHasAnExplicitCue` : dictionnaire explicite pour **chaque** `CommandKind` (même principe que les événements de combat), dont `LevelUpOutpost` → `BoardRankUp`, `ChooseLoot` → `ItemDrop`, `ChooseAwakening` → `AwakeningChosen`, fusion ★★ → `BoardFusion`, ★★★ → `StarThree`.
- `SpecCoversEverySound` : chaque valeur de `Sound` hors musiques a une entrée `Spec` ; gain ≤ 0 dB ; priorité de 1 à 10 ; les retours du joueur ont une priorité ≥ 9.
- `FastSpeedKeepsKeyFeedback` : via `CueGate`, en x4, `StsAfflict`, `RegenTick`, `CmbShieldGain` et les ticks sont filtrés ; `CmbHitCrit`, `UltImpact`, `CmbBossPhase`, `CmbDeathBoss`, `CmbCombo` et les morts ne le sont jamais, même budget épuisé.
- `ResultSequenceHasOneJingleAndVeilAfterIt` : `ResultCues` contient un seul jingle, `RunRoundWin` et `RunRoundLoss` seulement pour l'égalité, `RunVeilLoss` après le jingle, au plus 8 lueurs à hauteur strictement croissante, aucune lueur en défaite de run.
- `ThemeTrimMatchesMeasuredLoudness` : valeurs de la table du §3.2 (boss -3,9 dB, etc.).

### 5.4 Ordre de travail conseillé et vérification

1. P1-9 (table `Spec`) et les tests de table, sans changer les sons : le comportement reste identique sauf les niveaux corrigés.
2. P1-1, P1-10, P2-11, P2-21, P2-22, P2-23 (tout ce qui passe par `Replay`), avec `CueGate`.
3. P1-2 à P1-8 (commandes, fin de combat, critique, rang, fusion, deuxième phase).
4. P2-12 à P2-20 (combinaisons, boss, fin de run, méta, carte, objets, coop).
5. Vérification par Claude Code dans Unity : une seule ouverture de l'éditeur pour les `.meta` et la banque, les tests EditMode, puis **une seule** partie d'écoute avec Woody (pas de builds à répétition pendant qu'il joue). Les choix de timbre « à valider à l'oreille » se règlent en changeant un fichier, sans code.

---

## Résumé des changements P1

1. Effets sur la durée : fin du jingle de saxophone par défaut ; un son par effet (bulle, souffle, glace…), muet au cumul, au rafraîchissement et pendant la mise en place (Braises, Source, Givre réglés).
2. Un seul son par action du joueur : plus de clic par-dessus Acheter, Relancer, Verrouiller, Prêt, Éveil, butin et portes.
3. Achat et relance nets à chaque prise (prises vides remplacées) ; « ching » de lueur sur l'achat, élan sur les achats enchaînés.
4. Fin de combat ordonnée : un seul jingle, la perte de Voile ensuite et bien audible, des lueurs qui montent (8 au plus) ; fin de run distincte.
5. Coup critique en deux couches, jamais atténué en x2 et x4.
6. Monter le rang de l'avant-poste joue le motif Lueur.
7. Fusion ★★★ et choix d'Éveil reconnaissables.
8. Deuxième phase des mini-boss : coup d'orchestre, musique étouffée 1,5 s.
9. Table explicite bus, gain et priorité par son (fin des niveaux hérités de l'ordre de l'enum) ; musiques ramenées au même niveau par thème, sans toucher aux fichiers.
10. Règles x2 et x4 : l'essentiel reste, le bruit secondaire disparaît.
