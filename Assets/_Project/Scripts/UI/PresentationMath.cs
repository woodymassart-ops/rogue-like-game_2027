using System;

namespace RogueLikeGame.UI
{
    public static class PresentationMath
    {
        public static int Scale(int width, int height, int availableWidth, int availableHeight) =>
            Math.Max(1, Math.Min(availableWidth / Math.Max(1, width), availableHeight / Math.Max(1, height)));

        public static int PortraitScale(int width, int height, int boxWidth, int boxHeight, bool large) =>
            Math.Min(large ? 2 : 1, Scale(width, height, boxWidth, boxHeight));

        // Texture Unity en ordre ligne par ligne, depuis le bas.
        public static int Feet(int width, int height, Func<int, bool> opaque)
        {
            for (int i = 0; i < width * height; i++)
                if (opaque(i)) return i / width;
            return 0;
        }

        public static bool Shake(bool reduced, bool heavy, bool ultimate) => !reduced && (heavy || ultimate);
        public static bool Flash(bool reduced, bool hit) => !reduced && hit;
    }
}
