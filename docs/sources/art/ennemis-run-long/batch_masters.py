"""Étape 1 : masters hibit (3 prises max) des 5 ennemis du run long (#060). Sorties dans .forge/<id>/master-run1.
Usage : py -3.13 docs/sources/art/ennemis-run-long/batch_masters.py [--only id1,id2]"""
import argparse, json, subprocess, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[4]
SKILL = ROOT / ".claude/skills/generate2dsprite/scripts/master_still.py"
STYLE = ROOT / ".forge/auron/refs/auron-style-master.png"
ap = argparse.ArgumentParser(); ap.add_argument("--only", default=""); a = ap.parse_args()
cfg = json.loads((Path(__file__).parent / "units.json").read_text(encoding="utf-8"))
only = set(filter(None, a.only.split(",")))
for u in cfg["units"]:
    if only and u["id"] not in only: continue
    out = ROOT / ".forge" / u["id"] / "master-run1"
    if out.exists(): print("[skip]", u["id"], flush=True); continue
    cmd = [sys.executable, str(SKILL), "generate", "--name", u["id"], "--class", u["class"], "--facing", u["facing"],
           "--finish", "hibit", "--pronoun", u["pronoun"], "--genre", "cute toon dark-fantasy auto-battler, in the spirit of Celeste",
           "--subject", u["subject"], "--identity", cfg["common"] + " " + u["identity"],
           "--style-ref", str(STYLE), "--style-ref-what", "the drawing style, chibi proportions, outline weight and colour treatment of an approved character from the same cast (do not copy its design)",
           "--ban", "text, letters, background scenery, ground shadow", "--takes", "3", "--output-dir", str(out)]
    print("[run]", u["id"], flush=True)
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    print("[ok]" if r.returncode == 0 else f"[FAIL {r.returncode}]", u["id"], (r.stderr or r.stdout).strip()[-300:], flush=True)
