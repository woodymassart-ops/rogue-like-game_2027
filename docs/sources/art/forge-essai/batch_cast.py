"""Convertit en pixel art (pixel_look ask-cast / route_media / cast) chaque personnage dont le master est approuvé,
à côté du master pixel d'Auron v3 (.forge/auron/look3/master.png), pour que tout le roster partage la même grille.

Usage depuis la racine du projet : py -3.13 docs/sources/art/forge-essai/batch_cast.py [--only id1,id2]
Un personnage qui a déjà .forge/<id>/look/master.png est sauté. Les boss sont faits plus grands que le héros, les petits monstres plus petits.
"""
import argparse, json, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
SK = ROOT / ".claude/skills"
LOOK = SK / "generate2dsprite/scripts/pixel_look.py"
MEDIA = SK / "generate2dmedia/scripts/route_media.py"
RULER = ROOT / ".forge/auron/look3/master.png"
SIZE = {"boss": "about one and a half times as tall as the first figure, imposing",
        "petit-slime": "about a third as tall as the first figure",
        "slime": "about half as tall as the first figure",
        "rejeton": "about half as tall as the first figure",
        "objet-anime": "about half as tall as the first figure",
        "pion": "about two thirds as tall as the first figure"}

def run(cmd, cwd=None):
    r = subprocess.run([str(c) for c in cmd], capture_output=True, text=True, encoding="utf-8", errors="replace", cwd=cwd)
    if r.returncode != 0: raise RuntimeError((r.stderr or r.stdout).strip()[-400:])
    return json.loads(r.stdout.strip().splitlines()[-1])

def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--only", default=""); a = ap.parse_args()
    roster = json.loads((Path(__file__).parent / "roster.json").read_text(encoding="utf-8"))
    only = set(filter(None, a.only.split(",")))
    for u in roster["units"]:
        uid = u["id"]; base = ROOT / ".forge" / uid
        if only and uid not in only: continue
        if not (base / "master/master_rgba.png").exists() or (base / "look/master.png").exists(): continue
        try:
            for d in ("look-ask", "look-take1"):
                if (base / d).exists(): raise RuntimeError(f"{d} existe déjà : à nettoyer à la main")
            size = SIZE.get(uid) or SIZE.get(u["class"]) or "exactly as tall as the first figure"
            pose = "the same three-quarter side view and idle stance as the first figure, facing " + u["facing"]
            run([sys.executable, LOOK, "ask-cast", "--master", RULER, "--who", base / "master/master_rgba.png",
                 "--subject", u["subject"], "--pose", pose, "--size", size, "--output-dir", base / "look-ask"])
            req = json.loads((base / "look-ask/request.json").read_text(encoding="utf-8"))
            cmd = [sys.executable, MEDIA, "image", "--prompt-file", "prompt.txt", "--reference", "reference.png",
                   "--reference", base / "master/master_rgba.png"]
            cmd += ["--size", req.get("size", "1536x1024"), "--out-dir", "../look-take1"]
            run(cmd, cwd=base / "look-ask")
            res = run([sys.executable, LOOK, "cast", "--image", base / "look-take1/generated.png", "--request", base / "look-ask", "--output-dir", base / "look"])
            print(f"[ok] {uid} size={res.get('size')} warnings={res.get('warnings')}", flush=True)
        except Exception as e:
            print(f"[FAIL] {uid} {e}", flush=True)

if __name__ == "__main__":
    main()
