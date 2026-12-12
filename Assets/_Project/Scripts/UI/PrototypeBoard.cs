using RogueLikeGame.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    // Décor du Manoir (brief docs/briefs/art/plateau-manoir.md, section 5) : fond du salon plein écran et
    // image du plateau sous des cases transparentes. Les personnages gardent une échelle entière.
    public sealed partial class PrototypeGameController
    {
        // Géométrie de Art/Decor/Manoir/plateau-grille.json, en pixels logiques de l'image plateau-manoir.png.
        private const int PlateauWidth = 492, PlateauHeight = 204, PlateauColumns = 5;
        private const int TileWidth = 96, TileHeight = 44, Edge = 6;
        // Chaque camp est un bloc de deux rangées : ennemi y 0-100 (R0 à 6, R1 à 50), allié y 100-204 (R2 à 106, R3 à 150).
        private const float PreparationWidthRatio = 7f / 8f; // 168 px par case en 720p, 252 en 1080p
        private const int CampSplit = 100;

        private VisualElement _decor;
        private int _boardScale = 2;          // pixels écran par pixel logique du décor
        private float Logical => _boardScale / _pixels; // unités d'interface par pixel logique

        // Fond : la plus petite échelle entière qui couvre l'écran, recadrée au centre (×2 en 720p, ×3 en 1080p).
        private void PlaceDecor(Vector2 screen)
        {
            _boardScale = Mathf.Max(1, Mathf.FloorToInt(2 * _pixels + .01f));
            int cover = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(screen.x / 640f, screen.y / 360f) - .01f));
            float w = 640 * cover, h = 360 * cover;
            _decor.style.width = w / _pixels;
            _decor.style.height = h / _pixels;
            _decor.style.left = Mathf.Floor((screen.x - w) / 2) / _pixels;
            _decor.style.top = Mathf.Floor((screen.y - h) / 2) / _pixels;
        }

        private static float Px(int logical, float scale) => logical * scale;

        /// <summary>
        /// Plateau centré dans une zone de la largeur de l'image (5 colonnes). Avec moins de colonnes, l'image est
        /// recadrée sur les dalles utilisées et son bord droit est recollé, pour garder joints et cadre alignés.
        /// </summary>
        private VisualElement Plateau(VisualElement parent, int columns, bool preparation = false)
        {
            float s = Logical;
            float sx = preparation ? s * PreparationWidthRatio : s;
            int shown = Mathf.Clamp(columns, 1, PlateauColumns);
            int width = Edge * 2 + TileWidth * Mathf.Max(columns, 1);
            var area = Box(parent, "boardArea");
            area.style.width = Px(Edge * 2 + TileWidth * Mathf.Max(columns, PlateauColumns), sx);
            area.style.height = Px(PlateauHeight, s);
            var board = Box(area, "plateau");
            board.EnableInClassList("preparation", preparation);
            board.style.width = Px(width, sx);
            board.style.height = Px(PlateauHeight, s);
            void Part(int from, int to, int at)
            {
                var clip = Box(board, "plateauClip");
                clip.pickingMode = PickingMode.Ignore;
                clip.style.left = Px(at, sx);
                clip.style.width = Px(to - from, sx);
                clip.style.height = Px(PlateauHeight, s);
                var image = Box(clip, "plateauImage");
                image.pickingMode = PickingMode.Ignore;
                image.style.left = -Px(from, sx);
                image.style.width = Px(PlateauWidth, sx);
                image.style.height = Px(PlateauHeight, s);
            }
            Part(0, Edge + TileWidth * shown, 0);
            Part(PlateauWidth - Edge, PlateauWidth, width - Edge);
            return board;
        }

        /// <summary>Bloc de deux rangées d'un camp, posé sur le plateau (porte les classes dim et target).</summary>
        private VisualElement Camp(VisualElement plateau, bool enemy, string classes)
        {
            float s = Logical;
            var camp = Box(plateau, "camp " + classes);
            camp.pickingMode = PickingMode.Ignore;
            camp.style.top = enemy ? 0 : Px(CampSplit, s);
            camp.style.height = Px(enemy ? CampSplit : PlateauHeight - CampSplit, s);
            camp.style.width = Length.Percent(100);
            return camp;
        }

        /// <summary>Case transparente de 96×44 logiques alignée sur la dalle de l'image. Rangée haute du camp d'abord.</summary>
        private VisualElement Tile(VisualElement camp, bool enemy, BoardRow row, int column, string classes)
        {
            float s = Logical;
            float sx = camp.parent.ClassListContains("preparation") ? s * PreparationWidthRatio : s;
            bool upper = enemy ? row == BoardRow.Back : row == BoardRow.Front;
            var tile = Box(camp, "tile onboard " + (enemy ? "foe " : "") + classes);
            tile.style.left = Px(Edge + TileWidth * column, sx);
            tile.style.top = Px(upper ? Edge : Edge + TileHeight, s);
            tile.style.width = Px(TileWidth, sx);
            tile.style.height = Px(TileHeight, s);
            return tile;
        }

        /// <summary>Ordre d'ajout des rangées : de l'arrière ennemi (R0) vers l'arrière allié (R3).</summary>
        private static BoardRow[] Ranks(bool enemy) =>
            enemy ? new[] { BoardRow.Back, BoardRow.Front } : new[] { BoardRow.Front, BoardRow.Back };
    }
}
