"""Génère les musiques provisoires du Manoir des Haukke avec ACE-Step 1.5 (MIT, local, RTX).

Lancer depuis le dossier d'ACE-Step :
  cd C:\\Users\\demol\\Tools\\ACE-Step-1.5
  ..\\uvenv\\Scripts\\uv.exe run python "<repo>\\docs\\sources\\audio\\gen_music.py" --out "<repo>\\.forge\\music"
Chaque piste est générée en 2 prises (graines fixes) ; on choisit à l'écoute.
"""
import argparse, json, os, sys

TRACKS = {
    "titre": dict(bpm=72, duration=75, keyscale="D minor",
        caption="melancholic gothic video game title theme, solo piano and cello, soft music box, moonlit manor at night, "
                "slow, intimate, mysterious, warm, instrumental, no vocals"),
    "preparation": dict(bpm=84, duration=100, keyscale="A minor", timesignature="3",
        caption="cozy dark gothic manor salon, harpsichord waltz, pipe organ pad, pizzicato strings, celesta, candlelight, "
                "mysterious but warm, playful, calm strategy game shop music, loopable, instrumental, no vocals"),
    "combat": dict(bpm=120, duration=100, keyscale="E minor",
        caption="tense gothic fantasy battle music, driving string ostinato, timpani, harpsichord arpeggios, low brass, "
                "choir pads, heroic and urgent, turn-based auto battler video game, loopable, instrumental, no vocals"),
    "boss": dict(bpm=132, duration=100, keyscale="C minor", timesignature="3",
        caption="dramatic vampire lord boss battle, grand pipe organ, dark choir, aggressive strings, chess-like menacing waltz, "
                "epic gothic video game boss theme, instrumental, no vocals"),
}

# 2e passe (retour de Woody, 0.7.1) : plus 8-bit et rythmé, énergie de survivor-like, sans copier aucune œuvre.
TRACKS_8BIT = {
    "preparation": dict(bpm=110, duration=100, keyscale="A minor",
        caption="8-bit chiptune, NES style square and triangle waves, noise drums, catchy gothic melody, upbeat groove, "
                "arpeggios, retro roguelike game shop theme, energetic but light, loopable, instrumental, no vocals"),
    "combat": dict(bpm=150, duration=100, keyscale="D minor",
        caption="fast driving 8-bit chiptune battle music, pulse wave lead, punchy noise drums, pumping bass, dark gothic "
                "horror melody with harpsichord-like arpeggios, relentless rhythm, retro action roguelike, loopable, "
                "instrumental, no vocals"),
    "boss": dict(bpm=160, duration=100, keyscale="C minor",
        caption="intense 8-bit chiptune boss battle, organ-like square leads, fast arpeggios, heavy noise drums, dramatic "
                "vampire castle theme, retro game, loopable, instrumental, no vocals"),
    "titre": dict(bpm=96, duration=75, keyscale="E minor",
        caption="8-bit chiptune gothic title theme, mysterious catchy melody, square wave lead, soft triangle bass, "
                "steady beat, retro castle at night, instrumental, no vocals"),
}


# 3e passe (retours des testeurs, 0.45.0) : la 8-bit est jugée monotone. Style visé : bande-son de plateformer
# indé moderne, mélodique et émouvante (piano + synthés chiptune, nappes, batterie dynamique qui monte), sans copier
# aucune œuvre : on décrit seulement des instruments et une ambiance.
TRACKS_LUMINEUX = {
    "titre": dict(bpm=90, duration=90, keyscale="D minor",
        caption="emotional indie game title theme, gentle felt piano melody, warm analog synth pads, soft chiptune arpeggios, "
                "bittersweet and hopeful, gothic manor at night, slowly building, instrumental, no vocals"),
    "preparation": dict(bpm=100, duration=110, keyscale="F major",
        caption="cozy reflective indie game hub music, lo-fi piano, plucked synth arpeggios, soft sub bass, light brushed drums, "
                "warm and curious, calm strategy planning, evolving melody with variations, loopable, instrumental, no vocals"),
    "combat": dict(bpm=140, duration=120, keyscale="D minor",
        caption="energetic emotional indie platformer battle music, driving breakbeat drums, punchy synth bass, fast piano arpeggios, "
                "soaring chiptune lead melody, dramatic builds and drops, sections that change every 16 bars, determined and uplifting "
                "with gothic darkness, loopable, instrumental, no vocals"),
    "boss": dict(bpm=150, duration=120, keyscale="C minor",
        caption="intense climactic indie game boss music, distorted synth bass, aggressive breakbeat, urgent piano ostinato, "
                "dark choir pads, chiptune lead with heroic counter-melody, key changes and rising tension, epic finale, "
                "loopable, instrumental, no vocals"),
}


# 4e passe (Woody, 15/12) : une musique par acte, dans l'esprit des bandes-son orchestrales romantiques modernes
# (piano, cordes, valse, Belle Époque mélancolique) mêlées au style « lumineux » retenu (versions B). Sans copier.
TRACKS_ACTES = {
    "preparation_acte2": dict(bpm=92, duration=110, keyscale="G minor", timesignature="3",
        caption="melancholic romantic waltz for an underground crypt, solo piano and cello, music box, soft analog synth pads, "
                "distant church bells, belle epoque elegance, bittersweet and intimate, calm strategy planning, loopable, "
                "instrumental, no vocals"),
    "combat_acte2": dict(bpm=144, duration=120, keyscale="G minor",
        caption="sweeping orchestral battle music in a crypt, urgent string ostinato, dramatic piano, breakbeat drums, "
                "synth bass, soaring violin melody, romantic and tragic, rising tension with key change, loopable, "
                "instrumental, no vocals"),
    "preparation_acte3": dict(bpm=96, duration=110, keyscale="E-flat major", timesignature="3",
        caption="grand bittersweet waltz in a duke's palace at dusk, lush strings, piano, harp, accordion, warm synth pads, "
                "nostalgic belle epoque Paris atmosphere, hopeful before the final battle, loopable, instrumental, no vocals"),
    "combat_acte3": dict(bpm=152, duration=120, keyscale="C minor",
        caption="epic emotional orchestral final act battle music, full strings and brass, choir pads, heroic piano runs, "
                "driving breakbeat and timpani, chiptune lead counter-melody, triumphant and desperate, building to a climax, "
                "loopable, instrumental, no vocals"),
}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--only", default="")
    ap.add_argument("--set", default="v1", choices=["v1", "8bit", "lumineux", "actes"])
    a = ap.parse_args()
    from acestep.handler import AceStepHandler
    from acestep.llm_inference import LLMHandler
    from acestep.inference import GenerationParams, GenerationConfig, generate_music

    root = os.getcwd()
    dit = AceStepHandler()
    dit.initialize_service(project_root=root, config_path="acestep-v15-turbo", device="cuda")
    llm = LLMHandler()
    llm.initialize(checkpoint_dir=os.path.join(root, "checkpoints"), lm_model_path="acestep-5Hz-lm-0.6B",
                   backend="pt", device="cuda")
    only = [x for x in a.only.split(",") if x]
    log = {}
    tracks = {"8bit": TRACKS_8BIT, "lumineux": TRACKS_LUMINEUX, "actes": TRACKS_ACTES}.get(a.set, TRACKS)
    for name, t in tracks.items():
        if only and name not in only:
            continue
        out = os.path.join(a.out, name)
        os.makedirs(out, exist_ok=True)
        params = GenerationParams(caption=t["caption"], instrumental=True, bpm=t["bpm"], duration=t["duration"],
                                  keyscale=t.get("keyscale", ""), timesignature=t.get("timesignature", ""), seed=1234)
        cfg = GenerationConfig(batch_size=2, audio_format="wav")
        res = generate_music(dit, llm, params, cfg, save_dir=out)
        log[name] = [x["path"] for x in res.audios] if res.success else ("ERREUR: " + str(res.error))
        print(name, log[name], flush=True)
    with open(os.path.join(a.out, "music-log.json"), "w", encoding="utf-8") as fh:
        json.dump({"tracks": tracks, "results": log, "model": "ACE-Step 1.5 turbo (MIT)"}, fh, indent=1)


if __name__ == "__main__":
    sys.exit(main())
