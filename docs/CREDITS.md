# Crédits

Ressources externes utilisées dans le jeu. Le détail fichier par fichier et les preuves de licence sont dans `docs/AUDIO.md` (§4.5 et §7) pour le son.

## Héros du lot #138

Art généré par IA via Antigravity, **à déclarer sur Steam**. Fab provient de `heros/fab.png`, Sœur Lysanne du cinquième personnage de `heros-planche-1.png` et Yunnah de la première pose de `yunnah-planche-1.png`. Les sources et le [script de découpe](sources/art/antigravity/decouper_heros.py) sont dans `docs/sources/art/antigravity/`. L’esprit des marées reprend le sprite du feu follet du projet.

## Typographie

- **Pixelify Sans** © 2021 [The Pixelify Sans Project Authors](https://github.com/eifetx/Pixelify-Sans), sous [licence SIL Open Font License 1.1](../Assets/_Project/UI/Fonts/OFL-PixelifySans.txt). Glyphe C majuscule retouché pour le jeu le 15/12 (modification permise par l’OFL, aucun nom réservé déclaré) ; ligatures liga et dlig désactivées (« fi » mal dessiné).
- **Manor Symbols** — six symboles pixel dessinés pour le jeu (→ ▲ ▼ ○ ● ★).

## Son

- **Kenney** (www.kenney.nl) : 134 effets sonores et jingles (98 intégrés en #046 + 36 ajoutés en #123) issus des packs Digital Audio, Impact Sounds, Interface Sounds, Music Jingles, RPG Audio et UI Audio. Licence CC0 1.0 (crédit facultatif). Fichiers dans `Assets/_Project/Audio/SFX/Kenney/`, licence dans `LICENSE-Kenney.txt`, correspondance fichier par fichier dans `docs/AUDIO.md` (§4.5 et §7).

## Musique
- Quatre musiques 8-bit générées par IA en local avec [ACE-Step 1.5](https://github.com/ACE-Music/ACE-Step-1.5) (code et poids sous licence MIT). Le dossier `Audio/Music/` contient `mus_titre.ogg`, `mus_preparation.ogg`, `mus_combat.ogg` et `mus_boss.ogg`. Depuis la 0.47.0 : versions « lumineuses » (titre, préparation, combat, boss) et une préparation et un combat par acte (`mus_preparation_acte2/3.ogg`, `mus_combat_acte2/3.ogg`), choisies à l'écoute par Woody. Prompts dans `docs/sources/audio/gen_music.py`. Contenu à déclarer sur Steam.

## Visuels générés par IA
- **Antigravity** (images générées par IA, **contenu à déclarer sur Steam**) :
  - **Icônes d'effets sur la durée et de cases de terrain** (#124) : planche source `docs/sources/art/antigravity/icones-effets-terrain.png`, découpée par `docs/sources/art/antigravity/decouper_planches.py` en 11 icônes 32×32 dans `Assets/_Project/Art/UI/Resources/Manor/Effects/` et 7 icônes 64×64 dans `Assets/_Project/Art/UI/Resources/Manor/Terrain/`.
  - **Marche d'Auron à 4 directions dans le Domaine** (#124) : planche source `docs/sources/art/antigravity/auron-marche-4dir.png`, découpée par `docs/sources/art/antigravity/decouper_planches.py` en 16 images 80×72 dans `Assets/_Project/Art/Decor/Domaine/Resources/Domaine/Auron/`.
  - **Icônes des 6 reliques d'expédition du lot 1** (#136) : planche source `docs/sources/art/antigravity/icones-reliques-1.png` (3×2, fond magenta détouré), découpée par `docs/sources/art/antigravity/decouper_reliques.py` en 6 icônes 64×64 dans `Assets/_Project/Art/UI/Resources/Manor/Relics/` (`soot_fuse.png`, `mad_pendulum.png`, `collector_purse.png`, `cracked_vial.png`, `gromvir_whistle.png`, `split_mirror.png`).

## Scènes des salles du manoir (#128)

Mystère, Repos, Marchand et Trésor sont des images générées par IA via Antigravity. **À déclarer sur Steam** comme contenu prégénéré par IA. La [planche originale](sources/art/antigravity/scenes-evenements.png) et le [script Pillow](sources/art/antigravity/decoupe-scenes.py) permettent de reproduire les quatre PNG de `Assets/_Project/Art/UI/Resources/Manor/Scene*.png`.
