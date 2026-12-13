#!/usr/bin/env python3
"""Géométrie de la scène du plateau (toile logique 640x360, x2 = 1280x720).

Écrit positions.json (20 emplacements, pieds des sprites) et plan/stage.json
(generate2dmap.stage.v1 exprimé dans l'image source 1536x1024 recadrée 16:9, focus 0.5).
"""
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 640, 360
CX = 320
BASEBOARD_Y = 117          # pied du mur : le sol visible commence ici
VP_Y = -260                # point de fuite des lames de parquet (au-dessus du cadre : perspective douce)
FEET_Y0, PITCH = 136, 40   # pieds de la rangée 0, pas vertical
FRONT, BACK = 64, 150      # décalage horizontal (centre -> pieds) des colonnes avant / arrière, rang 4
STAGGER = 7                # rangées 1 et 3 décalées vers le centre


def k(row):
    return 0.88 + 0.12 * row / 4.0


def feet(side, col, row):
    """col 1 = rang avant (près du centre), col 0 = rang arrière (bord)."""
    off = (FRONT if col == 1 else BACK) * k(row)
    if row % 2:
        off -= STAGGER
    sgn = -1 if side == "ally" else 1
    return round(CX + sgn * off), FEET_Y0 + PITCH * row


def carpet_half(y):
    """Demi-largeur du chemin de tapis central à la hauteur y (convergence vers le point de fuite)."""
    return 26.0 * (y - VP_Y) / (BASEBOARD_Y - VP_Y)


def positions():
    out = {}
    for side in ("ally", "enemy"):
        out[side] = []
        for col in (1, 0):
            for row in range(5):
                x, y = feet(side, col, row)
                out[side].append({"id": f"{side[0].upper()}{'F' if col == 1 else 'B'}{row}", "col": col, "row": row,
                                  "rank": "avant" if col == 1 else "arriere", "x": x, "y": y})
    return out


def src_uv(x, y):
    """Toile logique -> UV de l'image source 1536x1024 (recadrage 16:9 : 864 px de haut, décalé de 48 (focus 0.3))."""
    return [round(x / W, 4), round((48 + y * 864 / 360) / 1024, 4)]


def stage():
    pos = positions()
    top = BASEBOARD_Y
    ground = [src_uv(0, top), src_uv(640, top), src_uv(640, 360), src_uv(0, 360)]
    return {
        "schema": "generate2dmap.stage.v1",
        "plate": "plate-source.png",
        "sourceSize": [1536, 1024],
        "fit": "cover",
        "objectPosition": [0.5, 0.5],
        "reviewedAspectRange": [1.7777, 1.7777],
        "groundPolygons": [ground],
        "playableBand": [src_uv(0, 124)[1], src_uv(0, 305)[1]],
        "slots": {"hero": [src_uv(p["x"], p["y"]) for p in pos["ally"]],
                  "enemy": [src_uv(p["x"], p["y"]) for p in pos["enemy"]]},
        "protectedRegions": [
            {"id": "central-runner", "box": [src_uv(300, 124)[0], src_uv(0, 124)[1], src_uv(340, 0)[0], src_uv(0, 360)[1]],
             "appliesTo": ["motion"]}],
        "bakedContent": {"actors": False, "collectibles": False},
    }


if __name__ == "__main__":
    json.dump(positions(), open(os.path.join(HERE, "positions.json"), "w"), indent=1)
    os.makedirs(os.path.join(HERE, "plan"), exist_ok=True)
    json.dump(stage(), open(os.path.join(HERE, "plan", "stage.json"), "w"), indent=1)
    print("ok")
