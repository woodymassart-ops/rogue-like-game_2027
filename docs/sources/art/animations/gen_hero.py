"""Animation par poses cles d'un heros (HERO=thierry|dagslys), methode du pilote d'Auron : ask-pose -> route_media (Codex image) -> pose, en parallele.

Usage depuis la racine du projet :
  py -3.13 docs/sources/art/animations/auron/gen_poses.py --only attack_3,hit_1 [--take 1] [--jobs 3]
Les travaux vont dans .forge/auron/anim2/<pose>/ (ignore par git) : ask/, take<N>/, pose<N>/.
"""
import argparse, json, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
SK = ROOT / ".claude/skills"
LOOK = SK / "generate2dsprite/scripts/pixel_look.py"
MEDIA = SK / "generate2dmedia/scripts/route_media.py"
HERO = os.environ["HERO"]
MASTER = ROOT / f".forge/{HERO}/look/master.png"
WORK = ROOT / f".forge/{HERO}/anim"
POSES = json.loads((Path(__file__).parent / HERO / "poses.json").read_text(encoding="utf-8"))

def run(cmd):
    env = dict(os.environ, PYTHONIOENCODING="utf-8")
    r = subprocess.run([sys.executable, *[str(c) for c in cmd]], capture_output=True, text=True, encoding="utf-8", errors="replace", env=env)
    return r.returncode, (r.stdout or "") + (r.stderr or "")

def do(name, take):
    spec = POSES[name]; d = WORK / name; ask = d / "ask"
    t0 = time.time()
    if not ask.exists():
        cmd = [LOOK, "ask-view", "--master", MASTER, "--view-words", "the same character in the same side view, same size, but in a different pose: " + spec["change"], "--cell", spec.get("cell", "10"), "--output-dir", ask]
        rc, out = run(cmd)
        if rc: return name, "ASK FAIL " + out[-300:]
    tk = d / f"take{take}"
    rc, out = run([MEDIA, "image", "--prompt-file", ask / "prompt.txt", "--reference", ask / "reference.png", "--size", "1536x1024", "--out-dir", tk])
    if rc: return name, "GEN FAIL " + out[-300:]
    po = d / f"pose{take}"
    rc, out = run([LOOK, "view", "--image", tk / "generated.png", "--request", ask, "--name", name, "--output-dir", po])
    if rc: return name, "POSE FAIL " + out[-300:]
    return name, f"ok {time.time() - t0:.0f}s " + out.strip().splitlines()[-1][:200]

if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("--only", required=True); ap.add_argument("--take", type=int, default=1); ap.add_argument("--jobs", type=int, default=3)
    a = ap.parse_args()
    names = [n for n in a.only.split(",") if n]
    with ThreadPoolExecutor(a.jobs) as ex:
        for name, msg in ex.map(lambda n: do(n, a.take), names):
            print(f"[{name}] {msg}", flush=True)
