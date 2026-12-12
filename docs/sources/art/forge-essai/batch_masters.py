"""Génère les images maîtresses de tout le roster avec Agent Sprite Forge (master_still.py generate).

Usage depuis la racine du projet : py -3.13 docs/sources/art/forge-essai/batch_masters.py [--takes 2] [--only id1,id2]
La référence d'identité de chaque personnage est son sprite toon #037 (agrandi). La référence de style est le master approuvé d'Auron.
Les sorties vont dans .forge/<id>/master-run1 (ignoré par git). Un personnage dont le dossier existe déjà est sauté.
"""
import argparse, json, os, subprocess, sys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
SPRITES = Path(r"C:\Users\demol\Games\UnityProjects\RogueLikeGame-codex\Assets\_Project\Art\Sprites\Prototype\Resources\PrototypeUnits")
SKILL = ROOT / ".claude/skills/generate2dsprite/scripts/master_still.py"
STYLE = ROOT / ".forge/auron/refs/auron-style-master.png"

def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--takes", type=int, default=2); ap.add_argument("--only", default="")
    a = ap.parse_args()
    roster = json.loads((Path(__file__).parent / "roster.json").read_text(encoding="utf-8"))
    if not STYLE.exists():
        m = Image.open(ROOT / ".forge/auron/master3/master_rgba.png").convert("RGBA")
        bg = Image.new("RGB", m.size, (255, 255, 255)); bg.paste(m, mask=m.split()[3]); bg.save(STYLE)
    only = set(filter(None, a.only.split(",")))
    for u in roster["units"]:
        uid = u["id"]
        if only and uid not in only: continue
        out = ROOT / ".forge" / uid / "master-run1"
        if out.exists(): print(f"[skip] {uid}", flush=True); continue
        refs = ROOT / ".forge" / uid / "refs"; refs.mkdir(parents=True, exist_ok=True)
        src = Image.open(SPRITES / f"{uid}_0.png").convert("RGBA"); s = max(1, 512 // max(src.size))
        big = src.resize((src.width * s, src.height * s), Image.NEAREST)
        bg = Image.new("RGB", big.size, (255, 255, 255)); bg.paste(big, mask=big.split()[3]); ref = refs / "identity.png"; bg.save(ref)
        sexline = {"male": roster["male"], "female": roster["female"]}.get(u["sex"], "")
        identity = f'{roster["common"]} {sexline} {u["identity"]}'.strip()
        pron = {"male": "he", "female": "she"}.get(u["sex"], "it")
        cmd = [sys.executable, str(SKILL), "generate", "--name", uid, "--class", u["class"], "--facing", u["facing"],
               "--finish", "hibit", "--pronoun", pron, "--genre", "cute toon fantasy auto-battler, in the spirit of Celeste",
               "--subject", u["subject"], "--identity", identity,
               "--identity-ref", str(ref), "--identity-ref-what", "the character design, colours and held item (redraw it as a detailed toon illustration, not as pixel art)",
               "--style-ref", str(STYLE), "--style-ref-what", "the drawing style, chibi proportions, outline weight and colour treatment of an approved character from the same cast",
               "--ban", "text, letters, background scenery", "--takes", str(a.takes), "--output-dir", str(out)]
        print(f"[run] {uid}", flush=True)
        r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
        print(f"[{'ok' if r.returncode == 0 else 'FAIL ' + str(r.returncode)}] {uid} {r.stderr.strip()[-300:]}", flush=True)

if __name__ == "__main__":
    main()
