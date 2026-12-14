"""Assemble les poses retenues d'un heros (HERO=thierry|dagslys) en planches par animation, JSON de timings, planche de revue x3 et GIF.

Usage depuis la racine du projet : py -3.13 docs/sources/art/animations/auron/build_anim.py
Lit selection.json (animations, poses retenues, durees) ; ecrit dans ce dossier : auron_<anim>_sheet.png, auron_animations.json,
auron_revue_x3.png, gif/auron_<anim>.gif, qc.json. Les poses viennent de .forge/auron/anim2/<pose>/pose<N>/<pose>.png.
Toutes les images sont recalees sur le meme pied (ancre = milieu des pieds au sol) dans une toile commune.
"""
import json, subprocess, shutil, sys, tempfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
import os
HERO = os.environ["HERO"]
HERE = HERE / HERO
MASTER = ROOT / f".forge/{HERO}/look/master.png"
MASTER_ANCHOR = tuple(json.loads((ROOT / f".forge/{HERO}/look/master.json").read_text(encoding="utf-8"))["anchor"])
SEL = json.loads((HERE / "selection.json").read_text(encoding="utf-8-sig"))
FFMPEG = shutil.which("ffmpeg") or r"C:\Users\demol\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-9.0.2-full_build\bin\ffmpeg.exe"
SCALE_REVIEW, SCALE_GIF = 3, 4
BG = (88, 90, 104, 255)

def load(frame):
    """Retourne (image RGBA, ancre (x, y)) : l'ancre est le milieu des pieds, sur la ligne de sol (bord bas du pied)."""
    src = frame["src"]
    if src == "master":
        return Image.open(MASTER).convert("RGBA"), MASTER_ANCHOR
    folder = ROOT / f".forge/{HERO}/anim" / src / f"pose{frame['take']}"
    im = Image.open(folder / f"{src}.png").convert("RGBA")
    meta = json.loads((folder / f"{src}.json").read_text(encoding="utf-8"))
    ax, ay = meta["anchor"]
    return im, (ax, ay)

def feet_anchor(im, hint):
    """Ancre recalculee sur l'image : ligne de sol = rangee opaque la plus basse, x = milieu des pixels opaques des 4 dernieres rangees."""
    px = im.load(); w, h = im.size
    bottom = max(y for y in range(h) for x in range(w) if px[x, y][3] > 0)
    xs = [x for y in range(max(0, bottom - 3), bottom + 1) for x in range(w) if px[x, y][3] > 0]
    return (min(xs) + max(xs) + 1) / 2, bottom + 1

def main():
    anims = SEL["animations"]; frames = {}
    for an, spec in anims.items():
        for i, f in enumerate(spec["frames"]):
            im, anchor = load(f)
            ax, ay = (round(anchor[0] + 1e-6), round(anchor[1]))  # demi-pixels arrondis vers le haut (regle du skill)
            frames[(an, i)] = (im, ax, ay)
    # toile commune : ancre fixe, marges = maxima sur toutes les images
    L = max(ax for im, ax, ay in frames.values()); R = max(im.width - ax for im, ax, ay in frames.values())
    T = max(ay for im, ax, ay in frames.values()); B = max(im.height - ay for im, ax, ay in frames.values())
    W, H = L + R, T + B
    anchor = (L, T)
    out = {"character": HERO, "canvas": [W, H], "anchor": list(anchor), "pixelsPerUnit": 1, "facing": "right",
           "master": "Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits/" + HERO + "_0.png", "animations": {}}
    qc = {}
    reg = {}
    for an, spec in anims.items():
        strip = Image.new("RGBA", (W * len(spec["frames"]), H), (0, 0, 0, 0)); fr = []
        for i, f in enumerate(spec["frames"]):
            im, ax, ay = frames[(an, i)]
            canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0)); canvas.paste(im, (L - ax, T - ay))
            strip.paste(canvas, (W * i, 0)); reg[(an, i)] = canvas
            bb = canvas.getbbox()
            fr.append({"index": i, "pose": f["src"], "ms": spec["ms"][i] if isinstance(spec["ms"], list) else spec["ms"],
                       "bbox": list(bb)})
        strip.save(HERE / f"{HERO}_{an}_sheet.png")
        out["animations"][an] = {"sheet": f"{HERO}_{an}_sheet.png", "frameSize": [W, H], "frameCount": len(fr), "loop": spec["loop"],
                                 "events": spec.get("events", {}), "frames": fr}
        qc[an] = [{"frame": i, "bbox": f["bbox"], "feetBelowGround": f["bbox"][3] - T} for i, f in enumerate(fr)]
    (HERE / f"{HERO}_animations.json").write_text(json.dumps(out, indent=2), encoding="utf-8")
    (HERE / "qc.json").write_text(json.dumps(qc, indent=1), encoding="utf-8")

    # planche de revue x3 : une ligne par animation, images cote a cote, ligne de sol et ancre
    font = ImageFont.load_default()
    s = SCALE_REVIEW; pad = 6; lab = 14
    rows = []; maxw = 0
    for an, spec in anims.items():
        n = len(spec["frames"]); rw = n * (W * s + pad) + pad; maxw = max(maxw, rw); rows.append((an, n))
    sheet = Image.new("RGBA", (maxw, len(rows) * (H * s + lab + pad) + pad), BG); d = ImageDraw.Draw(sheet)
    y0 = pad
    for an, n in rows:
        ms = anims[an]["ms"]
        d.text((pad, y0), f"{an}  ({n} images, {'boucle' if anims[an]['loop'] else 'une fois'})", fill=(255, 255, 255, 255), font=font)
        for i in range(n):
            x0 = pad + i * (W * s + pad); tile = reg[(an, i)].resize((W * s, H * s), Image.NEAREST)
            d.rectangle([x0, y0 + lab, x0 + W * s - 1, y0 + lab + H * s - 1], fill=(70, 72, 86, 255))
            d.line([x0, y0 + lab + T * s, x0 + W * s, y0 + lab + T * s], fill=(255, 220, 90, 255))  # ligne de sol
            d.line([x0 + L * s, y0 + lab + (T - 3) * s, x0 + L * s, y0 + lab + (T + 3) * s], fill=(90, 220, 255, 255))  # ancre
            sheet.alpha_composite(tile, (x0, y0 + lab))
            t = ms[i] if isinstance(ms, list) else ms
            d.text((x0 + 3, y0 + lab + 2), f"{i + 1}  {t}ms", fill=(255, 255, 255, 255), font=font)
        y0 += H * s + lab + pad
    sheet.convert("RGB").save(HERE / f"{HERO}_revue_x3.png")

    # GIF animes par action (ffmpeg, palette dediee, fond gris, x4)
    (HERE / "gif").mkdir(exist_ok=True)
    for an, spec in anims.items():
        n = len(spec["frames"]); ms = spec["ms"]
        with tempfile.TemporaryDirectory() as td:
            td = Path(td); lines = []
            for i in range(n):
                bgi = Image.new("RGBA", (W, H), BG); bgi.alpha_composite(reg[(an, i)])
                bgi = bgi.resize((W * SCALE_GIF, H * SCALE_GIF), Image.NEAREST).convert("RGB")
                p = td / f"f{i}.png"; bgi.save(p)
                t = (ms[i] if isinstance(ms, list) else ms) / 1000
                lines += [f"file '{p.as_posix()}'", f"duration {t}"]
            lines.append(f"file '{(td / f'f{n - 1}.png').as_posix()}'")
            (td / "l.txt").write_text("\n".join(lines), encoding="utf-8")
            subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", str(td / "l.txt"), "-vf",
                            "split[a][b];[a]palettegen=max_colors=64[p];[b][p]paletteuse=dither=none", "-loop", "0",
                            str(HERE / "gif" / f"{HERO}_{an}.gif")], check=True)
    print("ok", W, H, "ancre", anchor)

if __name__ == "__main__":
    main()
