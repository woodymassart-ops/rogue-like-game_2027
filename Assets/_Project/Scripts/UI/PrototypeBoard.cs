using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _decor;
        // Pas vertical de 88 unités en solo et 76 par joueur en duo. Zoom entier en pixels écran.
        private int BoardScale => (_duo ? 1 : 2) + (_pixels >= 1.5f ? 1 : 0);
        private const float Logical = 2;
        private bool _duo;

        // PNG facultatifs dans Art/Decor/Manoir/cote/Resources/Manor/cote/.
        private static Texture2D SideArt(string name) => Resources.Load<Texture2D>("Manor/cote/" + name);

        private void PlaceDecor(Vector2 screen)
        {
            var salon = SideArt("fond-salon-cote");
            if (salon != null) _decor.style.backgroundImage = salon;
            int width = salon != null ? 864 : 640;
            int cover = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(screen.x / width, screen.y / 360f) - .01f));
            float w = width * cover, h = 360 * cover;
            _decor.style.width = w / _pixels;
            _decor.style.height = h / _pixels;
            _decor.style.left = Mathf.Floor((screen.x - w) / 2) / _pixels;
            _decor.style.top = Mathf.Floor((screen.y - h) / 2) / _pixels;
        }

        // Les colonnes moteur 0..4 et 5..9 forment deux fils entrelacés.
        private static System.Collections.Generic.IEnumerable<int> DepthOrder(int columns)
        {
            for (int i = 0; i < 5; i++)
                for (int c = i; c < columns; c += 5) yield return c;
        }

        private static Rect Slab(bool duo, bool enemy, BoardRow rank, int column)
        {
            int lane = column / 5, depth = column % 5;
            int back = rank == BoardRow.Back ? 1 : 0;
            int distance = duo ? 43 + 114 * back + 46 * lane : 57 + 90 * back - 7 * (depth % 2);
            int x = (duo ? 246 : 198) + (enemy ? distance : -distance);
            int y = duo ? 56 + 38 * depth + 19 * lane : 49 + 44 * depth;
            int w = duo ? 62 : 86, h = duo ? 24 : 32;
            return new Rect(2 * x - w, 2 * y - h, 2 * w, 2 * h);
        }

        private VisualElement Plateau(VisualElement parent, int columns, bool preparation = false)
        {
            bool duo = _duo = columns > 5;
            parent.EnableInClassList("duo", duo);
            var board = Box(parent, "plateau");
            board.style.width = duo ? 984 : 792;
            board.style.height = 520;
            var art = SideArt(duo ? "plateau-cote-estrade-duo" : "plateau-cote-estrade");
            if (art != null) board.style.backgroundImage = art;
            else board.generateVisualContent += ctx => PaintBoard(ctx.painter2D, duo, columns);
            if (duo && preparation) Text(board, "<color=#3ddcdc>◆ J1</color>    <color=#ff8c42>◆ J2</color>", "laneKey");
            return board;
        }

        private static void PaintBoard(Painter2D pen, bool duo, int columns)
        {
            Color32 Ink(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            void Face(float x, float y, float w, float h, int color, float inset = 0)
            {
                pen.fillColor = Ink(color);
                pen.BeginPath();
                pen.MoveTo(new Vector2(x + inset, y));
                pen.LineTo(new Vector2(x + w - inset, y));
                pen.LineTo(new Vector2(x + w, y + h));
                pen.LineTo(new Vector2(x, y + h));
                pen.ClosePath();
                pen.Fill();
            }
            int mid = duo ? 492 : 396, top = duo ? 76 : 54, end = duo ? 496 : 516;
            Face(0, top, mid*2, end-top, 0x1b1028, 8);
            Face(2, top+2, mid*2-4, end-top-6, 0xb88a2e, 8);
            Face(6, top+6, mid*2-12, end-top-14, 0x3a2a52, 8);
            Face(mid-8, top, 16, end-top-4, 0xe6b84a);
            for (int y = top+4, i = 0; y < end-8; y += 6, i++)
                for (int j = 0; j < 2; j++)
                    Face(mid-6+j*6, y, 6, 6, (i+j)%2 == 0 ? 0xe9dcc3 : 0x1b1028);
            foreach (int y in new[] { top+4, end-8 })
                for (int k = -5; k <= 5; k++)
                {
                    int r = 12 - 2 * Mathf.Abs(k);
                    Face(mid-r, y+k*2, r*2, 2, Mathf.Abs(k) < 3 ? 0xffe08a : 0xb88a2e);
                }
            var sides = new[] { false, true };
            foreach (int c in DepthOrder(columns))
                foreach (var rank in Ranks)
                    foreach (bool enemy in sides)
                    {
                        Rect a = Slab(duo, enemy, rank, c);
                        bool light = (c % 2 == 0) == (rank == BoardRow.Front);
                        int marble = enemy ? (light ? 0x8c3a5c : 0x7e3454) : (light ? 0x43789a : 0x3a6a8c);
                        int rim = enemy ? 0xc36a82 : 0x81b3c5;
                        Face(a.x, a.y, a.width, a.height+10, 0x1b1028, 12);
                        Face(a.x+2, a.yMax-2, a.width-4, 10, enemy ? 0x502039 : 0x233d61);
                        Face(a.x, a.y, a.width, a.height, rim, 12);
                        Face(a.x+4, a.y+4, a.width-6, a.height-6, marble, 10);
                        float vein = a.x + (light ? 24 : a.width-48);
                        Face(vein, a.y+10, 14, 2, rim);
                        Face(vein+12, a.y+12, 8, 2, rim);
                    }
        }

        private VisualElement Camp(VisualElement plateau, string classes)
        {
            var camp = Box(plateau, "camp " + classes);
            camp.pickingMode = PickingMode.Ignore;
            camp.style.width = camp.style.height = Length.Percent(100);
            return camp;
        }

        private VisualElement Tile(VisualElement camp, bool enemy, BoardRow row, int column, string classes)
        {
            var tile = Box(camp, "tile onboard " + (enemy ? "foe " : "") + classes);
            tile.EnableInClassList("secondLane", column >= 5);
            Rect r = Slab(_duo, enemy, row, column);
            tile.style.left = r.x;
            tile.style.top = r.y;
            tile.style.width = r.width;
            tile.style.height = r.height;
            return tile;
        }

        private static readonly BoardRow[] Ranks = { BoardRow.Back, BoardRow.Front };
    }
}
