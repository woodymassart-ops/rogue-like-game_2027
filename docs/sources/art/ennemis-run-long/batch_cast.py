"""Étape 2 : pixel art hi-bit de chaque master approuvé (#060), à côté du master pixel d'Auron (même grille).
Usage : py -3.13 docs/sources/art/ennemis-run-long/batch_cast.py [--only id1,id2]  (sauté si .forge/<id>/look/master.png existe)"""
import argparse, json, subprocess, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[4]
SK = ROOT / ".claude/skills"
LOOK = SK / "generate2dsprite/scripts/pixel_look.py"
MEDIA = SK / "generate2dmedia/scripts/route_media.py"
RULER = ROOT / ".forge/auron/look3/master.png"
def run(cmd, cwd=None):
    r = subprocess.run([str(c) for c in cmd], capture_output=True, text=True, encoding="utf-8", errors="replace", cwd=cwd)
    if r.returncode != 0: raise RuntimeError((r.stderr or r.stdout).strip()[-400:])
    return json.loads(r.stdout.strip().splitlines()[-1])
ap = argparse.ArgumentParser(); ap.add_argument("--only", default=""); a = ap.parse_args()
cfg = json.loads((Path(__file__).parent / "units.json").read_text(encoding="utf-8"))
only = set(filter(None, a.only.split(",")))
for u in cfg["units"]:
    uid = u["id"]; base = ROOT / ".forge" / uid
    if only and uid not in only: continue
    if not (base / "master/master_rgba.png").exists() or (base / "look/master.png").exists(): continue
    try:
        pose = "the same three-quarter side view and idle stance as the first figure, facing left"
        run([sys.executable, LOOK, "ask-cast", "--master", RULER, "--who", base / "master/master_rgba.png", "--subject", u["subject"],
             "--pose", pose, "--size", u["size"], "--output-dir", base / "look-ask"])
        req = json.loads((base / "look-ask/request.json").read_text(encoding="utf-8"))
        run([sys.executable, MEDIA, "image", "--prompt-file", "prompt.txt", "--reference", "reference.png",
             "--reference", base / "master/master_rgba.png", "--size", req.get("size", "1536x1024"), "--out-dir", "../look-take1"], cwd=base / "look-ask")
        res = run([sys.executable, LOOK, "cast", "--image", base / "look-take1/generated.png", "--request", base / "look-ask", "--output-dir", base / "look"])
        print(f"[ok] {uid} size={res.get('size')} warnings={res.get('warnings')}", flush=True)
    except Exception as e:
        print(f"[FAIL] {uid} {e}", flush=True)
