"""Animation des deplacements : py -3 carte_anim.py [fond.png]
Ecrit les images dans un dossier de travail puis assemble MP4 et GIF avec ffmpeg (voir make_video())."""
import math
import os
import subprocess
import sys
import shutil

import carte_lib as L
import carte_ui as U
from carte_maquette import load_bg, etat_depart, HERE

FPS = 15
MOVES = [('n3b', 'n4b'), ('n4b', 'n5c'), ('n5c', 'n6')]
T_INTRO = 0.3
PH = dict(click=0.25, travel=0.65, open=0.40, unroll=0.25, hold=0.70, out=0.15)
D = sum(PH.values())
TOTAL = T_INTRO + D * len(MOVES)
FEET = 6            # le pion se tient 6 px sous l'axe du couloir


def rest(nid):
    n = L.NODES[nid]
    return (n['x'] - 6, n['y'] + 16)


def route(a, b):
    pts = L.edge_points(a, b)
    nb = L.NODES[b]
    x0 = L.room_rect(nb)[0]
    r = [rest(a)]
    r += [(x, y + FEET) for x, y in pts[:-1]]
    r += [(x0 - 14, pts[-1][1] + FEET)]
    return r


def state_at(t):
    base = etat_depart()
    visited, walked = set(base['visited']), set(base['walked'])
    cur = base['current']
    cursor_start = (1100, 590)
    if t < T_INTRO:
        idx, u = 0, -1.0
    else:
        idx = min(len(MOVES) - 1, int((t - T_INTRO) / D))
        u = t - T_INTRO - idx * D
    for i, (a, b) in enumerate(MOVES):
        if i < idx:
            visited.add(a)
            walked.add((a, b))
            cur = b
            nb = L.NODES[b]
            cursor_start = (nb['x'] * 2 + 24, nb['y'] * 2 + 20)
    a, b = MOVES[idx]
    cur = a
    na, nb = L.NODES[a], L.NODES[b]
    st = dict(current=a, visited=set(visited), walked=set(walked), t=t)
    st['pawn'] = rest(a)
    out = dict(plaque=None, cursor=None, entrer=False, ripple=0.0)
    cur_target = (nb['x'] * 2 + 24, nb['y'] * 2 + 20)
    t_click, t_trav = PH['click'], PH['travel']
    if u < 0:
        return st, out
    if u < t_click:                                              # le curseur vise la porte, clic
        v = L.smooth(u / (t_click * 0.75))
        out['cursor'] = (int(cursor_start[0] + (cur_target[0] - cursor_start[0]) * v), int(cursor_start[1] + (cur_target[1] - cursor_start[1]) * v))
        out['entrer'] = True
        if u > t_click * 0.75:
            out['ripple'] = 1 - (u - t_click * 0.75) / (t_click * 0.25)
        return st, out
    u -= t_click
    R = route(a, b)
    Ln = L.polyline_len(R)
    if u < t_trav:                                               # le pion suit le couloir
        v = L.smooth(u / t_trav)
        s = Ln * v
        pos = L.polyline_at(R, s)
        st['moving'] = True
        st['pawn'] = (round(pos[0]), round(pos[1]))
        env = min(1.0, v * 7, (1 - v) * 7)
        st['hop'] = int(round(4 * abs(math.sin(math.pi * s / 24.0)) * env))
        first = abs(R[1][0] - R[0][0]) + abs(R[1][1] - R[0][1])
        st['trail'] = ((a, b), max(0, s - first))
        return st, out
    u -= t_trav
    # arrivee : la salle s'ouvre. Le groupe est devant la porte, il entre sur la fin.
    st['current'] = b
    st['visited'] = visited | {a}
    st['walked'] = walked | {(a, b)}
    st['arriving'] = b
    door = R[-1]
    if u < PH['open']:
        v = u / PH['open']
        st['flash'] = max(0.0, 1 - v * 1.15)
        st['pop_node'] = b
        st['pop_scale'] = 1 + 0.65 * math.sin(math.pi * min(1.0, v / 0.9)) ** 1.2
        if v > 0.6:
            w = L.smooth((v - 0.6) / 0.4)
            rp = rest(b)
            st['pawn'] = (round(door[0] + (rp[0] - door[0]) * w), round(door[1] + (rp[1] - door[1]) * w))
        else:
            st['pawn'] = door
        return st, out
    u -= PH['open']
    st['pawn'] = rest(b)
    st['arriving'] = None
    if u < PH['unroll']:
        out['plaque'] = (b, u / PH['unroll'], 1.0)
    elif u < PH['unroll'] + PH['hold']:
        out['plaque'] = (b, 1.0, 1.0)
    else:
        w = (u - PH['unroll'] - PH['hold']) / PH['out']
        out['plaque'] = (b, max(0.0, 1 - w), max(0.0, 1 - w * 0.6))
    return st, out


def main():
    bg, src = load_bg(sys.argv[1] if len(sys.argv) > 1 else None)
    work = os.path.join(os.environ.get('CARTE_WORK', os.path.join(HERE, 'out', 'frames')))
    if os.path.exists(work):
        shutil.rmtree(work)
    os.makedirs(work)
    n = int(round(TOTAL * FPS))
    for i in range(n):
        st, kw = state_at(i / FPS)
        im = U.compose(bg, st, **kw)
        im.save(os.path.join(work, 'f%03d.png' % i))
    print(n, 'images,', round(n / FPS, 2), 's, fond :', src, '->', work)
    return work, n


if __name__ == '__main__':
    main()
