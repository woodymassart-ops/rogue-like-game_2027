"""Découpe les planches d'animation Antigravity (5 rangées, fond magenta) au format du jeu.

Usage : py -3.13 decouper_animations.py <planche.png> <id> <dossier Anim>
Rangées : idle 4, attack 5, hit 2, death 4, ultimate 4 ; personnage tourné vers la droite.
Écrit <id>_{idle,attack,hit,death,ultimate}_sheet.png et <id>_animations.json (format de dagslys).
"""
import json, sys, uuid, shutil
from pathlib import Path
import os
from PIL import Image

CLIPS = [("idle", 4), ("attack", 5), ("hit", 2), ("death", 4), ("ultimate", 4)]
TIMING = {
    "idle": ([260, 240, 260, 240], True, {}),
    "attack": ([120, 100, 90, 150, 160], False, {"release": 220}),
    "hit": ([90, 150], False, {}),
    "death": ([120, 140, 160, 700], False, {}),
    "ultimate": ([160, 140, 160, 280], False, {"burst": 460}),
}
TARGET_H = 64  # hauteur du corps au repos, comme les recrues


def is_key(p):
    r, g, b, a = p
    # proche du magenta pur seulement : les violets vifs (Dorchadas) restent opaques
    # ou vert pur, pour les personnages roses (Ysold) générés sur fond vert
    return a < 10 or (r > 200 and b > 200 and g < 90 and abs(r - b) < 50) or (g > 200 and r < 90 and b < 90)


def keyed(im):
    im = im.convert("RGBA")
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            if is_key(px[x, y]):
                px[x, y] = (0, 0, 0, 0)
    return im


def segments(band, count):
    """Coupe une rangée en `count` images aux plus grands espaces vides verticaux."""
    w, h = band.size
    alpha = band.getchannel("A").load()
    filled = [any(alpha[x, y] > 0 for y in range(h)) for x in range(w)]
    runs, start = [], None
    for x, f in enumerate(filled + [False]):
        if f and start is None:
            start = x
        elif not f and start is not None:
            runs.append([start, x])
            start = None
    runs = [r for r in runs if r[1] - r[0] > 3]
    while len(runs) > count:  # fusionne le plus petit écart
        gaps = [runs[i + 1][0] - runs[i][1] for i in range(len(runs) - 1)]
        i = gaps.index(min(gaps))
        runs[i:i + 2] = [[runs[i][0], runs[i + 1][1]]]
    if 0 < len(runs) < count:  # un effet (rayon, flamme) relie deux images : découpe régulière sur l'étendue
        left, right = runs[0][0], runs[-1][1]
        step = (right - left) / count
        runs = [[round(left + i * step), round(left + (i + 1) * step)] for i in range(count)]
    if len(runs) != count:
        raise SystemExit(f"{len(runs)} images trouvées au lieu de {count}")
    return runs


OUTLINE = (17, 12, 38, 255)  # contour sombre des sprites du jeu (PrototypeGlyphs.Outline)
COLORS = 40  # les sprites nets du jeu ont ~48 couleurs, contour compris


def pixel_finish(frames, reference=None):
    """Finition pixel art, en place : alpha binaire, palette commune limitée, contour sombre d'1 px.
    Sans elle, la réduction d'une grande image donne ~1 800 couleurs fondues : le sprite paraît flou."""
    for f in frames:
        px = f.load()
        for y in range(f.height):
            for x in range(f.width):
                p = px[x, y]
                px[x, y] = (p[0], p[1], p[2], 255) if p[3] >= 128 else (0, 0, 0, 0)
    strip = Image.new("RGB", (sum(f.width for f in frames), max(f.height for f in frames)))
    x = 0
    for f in frames:
        strip.paste(f.convert("RGB"), (x, 0), f)
        x += f.width
    # Palette du sprite fixe d'origine quand il existe (Woody, 17/12 : « flou, pas cartoon ») : mêmes couleurs franches.
    palette = (reference.convert("RGB").quantize(colors=64, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
               if reference is not None else
               strip.quantize(colors=COLORS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE))
    for f in frames:
        q = f.convert("RGB").quantize(palette=palette, dither=Image.Dither.NONE).convert("RGBA")
        src, dst = f.load(), q.load()
        for y in range(f.height):
            for x in range(f.width):
                if src[x, y][3] == 0:
                    dst[x, y] = (0, 0, 0, 0)
        # contour extérieur : tout pixel opaque qui touche le vide devient la couleur de contour
        edge = []
        for y in range(f.height):
            for x in range(f.width):
                if dst[x, y][3] == 0:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if not (0 <= nx < f.width and 0 <= ny < f.height) or dst[nx, ny][3] == 0:
                        edge.append((x, y))
                        break
        for x, y in edge:
            dst[x, y] = OUTLINE
        f.paste(q, (0, 0))


def main(sheet, uid, out_dir):
    src = keyed(Image.open(sheet))
    rows = len(CLIPS)
    band_h = src.height / rows
    # Rangées serrées (grands sprites) : couper au milieu de la ligne vide la plus proche de la limite régulière.
    alpha = src.getchannel("A")
    empty = [alpha.crop((0, y, src.width, y + 1)).getbbox() is None for y in range(src.height)]
    cuts = [0]
    for r in range(1, rows):
        ideal = round(r * band_h)
        near = [y for y in range(max(0, ideal - round(band_h / 3)), min(src.height, ideal + round(band_h / 3))) if empty[y]]
        cuts.append(min(near, key=lambda y: abs(y - ideal)) if near else ideal)
    cuts.append(src.height)
    frames = {}
    for r, (clip, count) in enumerate(CLIPS):
        band = src.crop((0, cuts[r], src.width, cuts[r + 1]))
        frames[clip] = [band.crop((a, 0, b, band.height)) for a, b in segments(band, count)]
    # échelle : hauteur du corps au repos -> TARGET_H
    idle_bbox = frames["idle"][0].getbbox()
    # Hauteur du sprite fixe d'origine (plus de détail pour les grands boss) ; 64 px à défaut.
    ref_path = os.path.join(os.path.dirname(os.path.normpath(out_dir)), f"{uid}_0.png")
    reference = Image.open(ref_path).convert("RGBA") if os.path.exists(ref_path) else None
    target = TARGET_H if reference is None else reference.getbbox()[3] - reference.getbbox()[1]  # petites créatures : garder leur taille
    scale = target / (idle_bbox[3] - idle_bbox[1])
    ground = max(f.getbbox()[3] for f in frames["idle"])  # ligne des pieds dans la rangée
    scaled = {}
    for clip, fs in frames.items():
        out = []
        for f in fs:
            w, h = round(f.width * scale), round(f.height * scale)
            out.append(f.resize((w, h), Image.BOX))
        scaled[clip] = out
    pixel_finish([f for fs in scaled.values() for f in fs], reference)
    # centre horizontal de référence : milieu du corps au repos
    ref = scaled["idle"][0].getbbox()
    cx_ref = (ref[0] + ref[2]) // 2
    ground_px = round(ground * scale)
    left = max(max(cx_ref - f.getbbox()[0], 0) for fs in scaled.values() for f in fs) + 2
    right = max(max(f.getbbox()[2] - cx_ref, 0) for fs in scaled.values() for f in fs) + 2
    top = max(max(ground_px - f.getbbox()[1], 0) for fs in scaled.values() for f in fs) + 1
    cw, ch = left + right, top + 2
    anchor = [left, top]
    out_dir = Path(out_dir) / uid
    out_dir.mkdir(parents=True, exist_ok=True)
    manifest = {"character": uid, "canvas": [cw, ch], "anchor": anchor, "pixelsPerUnit": 1,
                "facing": "right",
                "master": f"Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits/{uid}_0.png",
                "animations": {}}
    for clip, fs in scaled.items():
        strip = Image.new("RGBA", (cw * len(fs), ch), (0, 0, 0, 0))
        meta_frames = []
        ms, loop, events = TIMING[clip]
        for i, f in enumerate(fs):
            x = i * cw + left - cx_ref
            y = top - ground_px
            strip.alpha_composite(f, (x, y))
            cell = strip.crop((i * cw, 0, (i + 1) * cw, ch)).getbbox() or (0, 0, 1, 1)
            meta_frames.append({"index": i, "pose": f"{clip}_{i}", "ms": ms[i], "bbox": list(cell)})
        name = f"{uid}_{clip}_sheet.png"
        strip.save(out_dir / name)
        manifest["animations"][clip] = {"sheet": name, "frameSize": [cw, ch], "frameCount": len(fs),
                                        "loop": loop, "events": events, "frames": meta_frames}
    (out_dir / f"{uid}_animations.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(uid, "canvas", cw, ch, "anchor", anchor)


if __name__ == "__main__":
    main(*sys.argv[1:4])
