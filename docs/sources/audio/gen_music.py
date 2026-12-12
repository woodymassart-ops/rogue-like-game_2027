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


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--only", default="")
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
    for name, t in TRACKS.items():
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
        json.dump({"tracks": TRACKS, "results": log, "model": "ACE-Step 1.5 turbo (MIT)"}, fh, indent=1)


if __name__ == "__main__":
    sys.exit(main())
