"""Assemble le décor du Manoir (fond + plateau 2x5 par camp) à partir des générations Forge.

Entrées (.forge/decor, ignoré par git) : plate-fond/plate.png, tiles/<camp>-<ton>/plate.png.
Sorties (--out) : fond-salon.png (640x360), plateau-manoir.png, plateau-grille.json,
et maquette.png (aperçu x2 avec des unités) si --preview.
Usage : py -3.13 docs/sources/art/decor-manoir/build_decor.py --out <dossier> [--preview]
"""
import argparse, json, os
from PIL import Image, ImageDraw

F = ".forge"
COLS, ROWS_PER_SIDE = 5, 2
TW, TH = 96, 44
RIBBON = 12
FRAME = 6
OUTLINE = (27, 16, 40)
GOLD, GOLD_HI = (184, 138, 46), (255, 224, 138)
IVORY, NIGHT = (233, 220, 195), (42, 26, 61)
WOOD_D, WOOD = (59, 36, 48), (90, 58, 60)


def tile(side, tone):
    return Image.open(f"{F}/decor/tiles/{side}-{tone}/plate.png").convert("RGB")


def build_board():
    w = COLS * TW + 2 * FRAME
    h = 2 * ROWS_PER_SIDE * TH + RIBBON + 2 * FRAME + 4  # +4 : tranche avant
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # cadre de bois sculpté + filet d'or
    d.rectangle((0, 0, w - 1, h - 5), fill=WOOD, outline=OUTLINE)
    d.rectangle((2, 2, w - 3, h - 7), outline=GOLD)
    d.rectangle((0, h - 5, w - 1, h - 1), fill=WOOD_D, outline=OUTLINE)  # tranche avant
    cells = []
    for r in range(2 * ROWS_PER_SIDE):
        enemy = r < ROWS_PER_SIDE
        y = FRAME + r * TH + (0 if enemy else RIBBON)
        for c in range(COLS):
            x = FRAME + c * TW
            t = tile("ennemi" if enemy else "allie", "claire" if (r + c) % 2 == 0 else "sombre")
            im.paste(t, (x, y))
            # relief : liseré clair en haut et à gauche, joint sombre
            hi = (140, 58, 92) if enemy else (143, 180, 232)
            d.line((x + 1, y, x + TW - 2, y), fill=hi)
            d.line((x, y + 1, x, y + TH - 2), fill=hi)
            d.rectangle((x, y, x + TW - 1, y + TH - 1), outline=OUTLINE)
            side = "enemy" if enemy else "player"
            row = ("back" if r == 0 else "front") if enemy else ("front" if r == ROWS_PER_SIDE else "back")
            cells.append({"side": side, "row": row, "column": c, "x": x, "y": y, "w": TW, "h": TH})
    # ruban de frontière en damier
    ry = FRAME + ROWS_PER_SIDE * TH
    sq = 4
    for i in range((COLS * TW) // sq):
        for j in range(2):
            col = IVORY if (i + j) % 2 else NIGHT
            d.rectangle((FRAME + i * sq, ry + 2 + j * sq, FRAME + i * sq + sq - 1, ry + 2 + j * sq + sq - 1), fill=col)
    d.line((FRAME, ry + 1, FRAME + COLS * TW - 1, ry + 1), fill=GOLD_HI)
    d.line((FRAME, ry + RIBBON - 2, FRAME + COLS * TW - 1, ry + RIBBON - 2), fill=GOLD)
    d.line((FRAME, ry, FRAME + COLS * TW - 1, ry), fill=OUTLINE)
    d.line((FRAME, ry + RIBBON - 1, FRAME + COLS * TW - 1, ry + RIBBON - 1), fill=OUTLINE)
    grid = {"logical_px": 1, "size": [w, h], "tile": [TW, TH], "columns": COLS, "ribbon_y": ry, "cells": cells}
    return im, grid


def unit(uid):
    p = f"{F}/{uid}/look3/master.png" if uid == "auron" else f"{F}/{uid}/look/master.png"
    return Image.open(p).convert("RGBA")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--preview", action="store_true")
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    bg = Image.open(f"{F}/decor/plate-fond/plate.png").convert("RGB")
    bg.save(f"{a.out}/fond-salon.png")
    board, grid = build_board()
    board.save(f"{a.out}/plateau-manoir.png")
    with open(f"{a.out}/plateau-grille.json", "w", encoding="utf-8") as fh:
        json.dump(grid, fh, indent=1)
    if a.preview:
        scene = bg.convert("RGBA")
        bx, by = (640 - board.width) // 2, 360 - board.height - 34
        scene.alpha_composite(board, (bx, by))
        lineup = {("enemy", "back"): ["alchimiste", None, "spectre", None, "archer"],
                  ("enemy", "front"): ["guerrier", "guerrier", None, "pion", None],
                  ("player", "front"): ["brok", "auron", "haraald", None, "thierry"],
                  ("player", "back"): [None, "crocs", None, "dagslys", "peikko"]}
        for cell in sorted(grid["cells"], key=lambda c: c["y"]):
            uid = lineup[(cell["side"], cell["row"])][cell["column"]]
            if not uid:
                continue
            u = unit(uid)
            if cell["side"] == "enemy":
                pass  # les sprites ennemis Forge regardent déjà à gauche
            x = bx + cell["x"] + (TW - u.width) // 2
            y = by + cell["y"] + TH - 6 - u.height
            scene.alpha_composite(u, (x, y))
        scene.resize((1280, 720), Image.NEAREST).save(f"{a.out}/maquette.png")
    print(json.dumps({"board": grid["size"], "out": a.out}))


if __name__ == "__main__":
    main()
