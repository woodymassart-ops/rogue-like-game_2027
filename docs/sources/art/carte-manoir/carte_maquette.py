"""Maquette fixe 1280x720 de la carte de l'acte 1 : py -3 carte_maquette.py [fond.png]
Sans argument : cherche fond-plan.png (fond genere puis reduit a 640x360), sinon fond de secours."""
import os
import sys
from PIL import Image
import carte_lib as L
import carte_ui as U

HERE = os.path.dirname(os.path.abspath(__file__))


def load_bg(path=None):
    path = path or os.path.join(HERE, 'fond-plan.png')
    if os.path.exists(path):
        return Image.open(path).convert('RGB').resize((L.AW, L.AH), Image.NEAREST), path
    return L.bg_procedural(), 'procedural'


def etat_depart():
    return dict(current='n3b', visited={'n1', 'n2a'}, walked={('n1', 'n2a'), ('n2a', 'n3b')})


def pion_sur(nid):
    n = L.NODES[nid]
    return (n['x'], n['y'] + 14)


if __name__ == '__main__':
    print('graphe :', L.check_graph())
    bg, src = load_bg(sys.argv[1] if len(sys.argv) > 1 else None)
    st = etat_depart()
    st['t'] = 0.35
    st['pawn'] = pion_sur('n3b')
    n = L.NODES['n4b']
    im = U.compose(bg, st, plaque=('n4b', 1.0), cursor=(n['x'] * 2 + 30, n['y'] * 2 + 18), entrer=True)
    out = os.path.join(HERE, 'carte-manoir-acte1.png')
    im.save(out)
    print(out, 'fond :', src)
