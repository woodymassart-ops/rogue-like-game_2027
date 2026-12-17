using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public class ReadabilityTests
    {
        private const string PixelifyPath = "Assets/_Project/UI/Fonts/PixelifySans.ttf";

        [TestCase("Éveil")]
        [TestCase("Assistance")]
        [TestCase("Famille")]
        [TestCase("Combinaison")]
        [TestCase("Relique")]
        [TestCase("Pacte")]
        [TestCase("Contre")]
        [TestCase("Terrain")]
        [TestCase("Rival")]
        [TestCase("Menace")]
        [TestCase("Ultime")]
        [TestCase("Mana")]
        public void GlossaryDefinesTerm(string term)
        {
            string key = "glossary." + term;
            string definition = UiText.T(key);
            Assert.IsFalse(string.IsNullOrWhiteSpace(definition));
            Assert.AreNotEqual(key, definition);
            StringAssert.DoesNotContain("tic", definition.ToLowerInvariant());
            Assert.AreEqual(1, definition.Split('.').Length - 1);
        }

        [Test]
        public void CombatDurationsUsePlayerFacingTime()
        {
            Assert.AreEqual("Instant 12", UiText.T("ui.combat.tick", 12));
            // Vérifier aussi les fragments interpolés et les descriptions non chargées dans la partie.
            var technicalUnit = new System.Text.RegularExpressions.Regex(@"(?i)""[^""]*(?<!-)\btics?\b(?!-)");
            foreach (var file in Directory.EnumerateFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (string line in File.ReadLines(file))
                    if (technicalUnit.IsMatch(line)) Assert.Fail(file + " · " + line.Trim());
        }

        [Test]
        public void PixelifySansUppercaseGlyphsAreAllDistinct()
        {
            Assert.IsTrue(File.Exists(PixelifyPath), "Police PixelifySans.ttf introuvable.");
            byte[] data = File.ReadAllBytes(PixelifyPath);
            Assert.AreEqual(0xB1B0AFBAu, TrueTypeChecksum(data), "Somme de contrôle TrueType invalide.");

            var font = TrueTypeFont.Parse(data);
            var gids = new HashSet<int>();
            var regularMasks = new Dictionary<char, bool[]>();
            var boldMasks = new Dictionary<char, bool[]>();

            for (char ch = 'A'; ch <= 'Z'; ch++)
            {
                Assert.IsTrue(font.Cmap.TryGetValue(ch, out int gid) && gid > 0, $"Glyphe manquant pour '{ch}'.");
                Assert.IsTrue(gids.Add(gid), $"Deux majuscules partagent l'indice de glyphe {gid} ('{ch}').");
                var contours = font.ReadContours(gid);
                Assert.IsNotEmpty(contours, $"Contours vides pour '{ch}'.");
                var regular = Rasterize(contours, 28, 32);
                regularMasks[ch] = regular;
                boldMasks[ch] = Dilate(regular, 28, 32);
            }

            Assert.IsTrue(font.Cmap.TryGetValue('Ç', out int cedillaGid) && cedillaGid > 0, "Glyphe manquant pour 'Ç'.");

            // Vérifier que les 26 majuscules sont deux à deux distinctes en normal comme en gras simulé.
            for (char a = 'A'; a <= 'Z'; a++)
            for (char b = (char)(a + 1); b <= 'Z'; b++)
            {
                int regularDiff = HammingDistance(regularMasks[a], regularMasks[b]);
                Assert.Greater(regularDiff, 0, $"Les glyphes '{a}' et '{b}' sont identiques.");
                int boldDiff = HammingDistance(boldMasks[a], boldMasks[b]);
                Assert.Greater(boldDiff, 0, $"Les glyphes '{a}' et '{b}' se confondent en gras.");
            }

            // Régression #127 : le C majuscule doit rester largement ouvert sur la droite (>= 200 unités / 1000).
            var cContours = font.ReadContours(font.Cmap['C']);
            int rightOpening = VerticalRightOpening(cContours, 470, 50, 590);
            Assert.GreaterOrEqual(rightOpening, 200, $"Ouverture droite du C trop étroite ({rightOpening} unités).");
            Assert.GreaterOrEqual(HammingDistance(boldMasks['C'], boldMasks['O']), 20,
                "Le C gras reste trop proche du O.");
        }

        [Test]
        public void DesktopBoardCameraZoomsOutByTenToFifteenPercentWithoutHudOverlap()
        {
            float fovGain = 1f / PresentationMath.DesktopBoardScale - 1f;
            Assert.GreaterOrEqual(fovGain, 0.10f, "Le recul caméra doit offrir au moins +10 % de champ.");
            Assert.LessOrEqual(fovGain, 0.155f, "Le recul caméra ne doit pas dépasser ~15 % pour rester lisible en 720p.");

            // Zones HUD desktop (coordonnées racine 1280×720, Page 1256×704 décalée de (12, 8)).
            static (float x0, float y0, float x1, float y1) PageRect(float l, float t, float w, float h) =>
                (12 + l, 8 + t, 12 + l + w, 8 + t + h);
            static bool Overlaps((float x0, float y0, float x1, float y1) a, (float x0, float y0, float x1, float y1) b) =>
                !(a.x1 <= b.x0 || a.x0 >= b.x1 || a.y1 <= b.y0 || a.y0 >= b.y1);

            var soloHud = new[]
            {
                PageRect(4, 0, 260, 60),           // roundPlate
                PageRect(416, 0, 424, 72),         // forecast
                PageRect(1256 - 4 - 340, 4, 340, 48), // resources
                PageRect(1256 - 4 - 200, 64, 200, 36), // rivalToggle
                PageRect(4, 72, 64, 504),          // rail
                PageRect(80, 68, 140, 420),        // stockPanel solo
                PageRect(4, 704 - 96, 1030, 96),   // market
                PageRect(1256 - 4 - 216, 704 - 126, 216, 126) // readyGroup solo
            };
            var duoHud = new[]
            {
                PageRect(4, 0, 260, 60),
                PageRect(416, 0, 424, 72),
                PageRect(1256 - 4 - 340, 4, 340, 48),
                PageRect(1256 - 4 - 200, 64, 200, 36),
                PageRect(4, 72, 64, 504),
                PageRect(80, 68, 104, 420),        // stockPanel duo
                PageRect(4, 704 - 96, 1030, 96),
                PageRect(1256 - 4 - 216, 704 - 174, 216, 174) // readyGroup duo (+ Relais)
            };
            var combatHud = new[]
            {
                PageRect(4, 0, 260, 60),
                PageRect(4, 66, 260, 62),          // actorPlate
                PageRect(416, 0, 424, 92),         // forecast + turnMark
                PageRect(4, 704 - 8 - 48, 424, 48), // battleLog
                PageRect(1256 - 4 - 504, 704 - 8 - 48, 504, 48) // battleSpeeds, largeur maximale en ligne
            };

            int[] frontX = { 264, 269, 260, 265, 256 };
            int[] backX = { 188, 190, 179, 182, 170 };

            void CheckBoard(bool duo, (float x0, float y0, float x1, float y1)[] hud, string label)
            {
                int cols = duo ? 10 : 5;
                float lx = duo ? 46f : 64f, ly = duo ? 34f : 40f;
                for (int side = 0; side < 2; side++)
                for (int row = 0; row < 2; row++)
                for (int col = 0; col < cols; col++)
                {
                    int depth = col % 5, lane = col / 5;
                    bool front = row == 1;
                    int x = duo ? (front ? 278 : 166) - 48 * lane - 2 * depth : (front ? frontX : backX)[depth];
                    int y = duo ? 132 + 34 * depth + 17 * lane : 136 + 40 * depth;
                    if (side == 1) x = 640 - x;
                    float bx = x * 2f, by = y * 2f;
                    var tile = PresentationMath.ScaleBoardRect(bx - lx, by - ly, bx + lx, by + ly);
                    foreach (var zone in hud)
                        Assert.IsFalse(Overlaps(tile, zone), $"{label} : chevauchement case ({side},{row},{col}) avec HUD.");
                }
            }

            CheckBoard(false, soloHud, "Solo préparation");
            CheckBoard(true, duoHud, "Duo préparation");
            CheckBoard(false, combatHud, "Solo combat");
            CheckBoard(true, combatHud, "Duo combat");
        }

        [Test]
        public void UnitBubbleStaysAboveHeadAndFlipsBelowNearTopEdge()
        {
            var normal = PresentationMath.PlaceUnitBubble(500f, 320f, 450f, 280f, 150f, 6f, 6f, 1274f, 714f, 8f);
            Assert.IsFalse(normal.below);
            Assert.AreEqual(360f, normal.x, 0.01f);
            Assert.AreEqual(162f, normal.y, 0.01f);

            var topEdge = PresentationMath.PlaceUnitBubble(500f, 120f, 260f, 280f, 150f, 6f, 6f, 1274f, 714f, 8f);
            Assert.IsTrue(topEdge.below, "La bulle doit basculer sous l'unité quand elle touche le haut.");
            Assert.AreEqual(268f, topEdge.y, 0.01f);

            var leftEdge = PresentationMath.PlaceUnitBubble(40f, 340f, 460f, 280f, 140f, 6f, 6f, 1274f, 714f, 8f);
            Assert.AreEqual(6f, leftEdge.x, 0.01f);

            var rightEdge = PresentationMath.PlaceUnitBubble(1250f, 340f, 460f, 280f, 140f, 6f, 6f, 1274f, 714f, 8f);
            Assert.AreEqual(994f, rightEdge.x, 0.01f);
        }

        [Test]
        public void FirstSentenceExtractsSingleSentenceForCompactBubble()
        {
            Assert.AreEqual("14 dégâts à l’ennemi en face.",
                PresentationMath.FirstSentence("14 dégâts à l’ennemi en face. Une fois par combat."));
            Assert.AreEqual("Bouclier de 12 à toute l’équipe !",
                PresentationMath.FirstSentence("Bouclier de 12 à toute l’équipe ! Deuxième phrase."));
            Assert.AreEqual("", PresentationMath.FirstSentence("   "));
        }

        private static uint TrueTypeChecksum(byte[] data)
        {
            uint sum = 0;
            int length = data.Length;
            for (int i = 0; i < length; i += 4)
            {
                uint word = ((uint)data[i] << 24)
                    | (i + 1 < length ? (uint)data[i + 1] << 16 : 0u)
                    | (i + 2 < length ? (uint)data[i + 2] << 8 : 0u)
                    | (i + 3 < length ? data[i + 3] : 0u);
                sum = unchecked(sum + word);
            }
            return sum;
        }

        private static bool[] Rasterize(List<(int x, int y)[]> contours, int width, int height)
        {
            // Couvre x = [40..720], y = [-210..650] (y compris la queue du Q).
            var mask = new bool[width * height];
            for (int py = 0; py < height; py++)
            {
                float fy = 650f - (py + 0.5f) * 860f / height;
                for (int px = 0; px < width; px++)
                {
                    float fx = 40f + (px + 0.5f) * 680f / width;
                    mask[py * width + px] = InsideContours(contours, fx, fy);
                }
            }
            return mask;
        }

        private static bool[] Dilate(bool[] mask, int width, int height)
        {
            var result = new bool[mask.Length];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool lit = false;
                for (int dy = -1; dy <= 1 && !lit; dy++)
                for (int dx = -1; dx <= 1 && !lit; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && nx < width && ny >= 0 && ny < height && mask[ny * width + nx])
                        lit = true;
                }
                result[y * width + x] = lit;
            }
            return result;
        }

        private static int HammingDistance(bool[] a, bool[] b)
        {
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) diff++;
            return diff;
        }

        private static int VerticalRightOpening(List<(int x, int y)[]> contours, float sampleX, int minY, int maxY)
        {
            int bestRun = 0, run = 0;
            for (int y = minY; y <= maxY; y++)
            {
                if (!InsideContours(contours, sampleX, y))
                {
                    run++;
                    if (run > bestRun) bestRun = run;
                }
                else run = 0;
            }
            return bestRun;
        }

        private static bool InsideContours(List<(int x, int y)[]> contours, float px, float py)
        {
            int winding = 0;
            foreach (var contour in contours)
            {
                int n = contour.Length;
                for (int i = 0; i < n; i++)
                {
                    var (x1, y1) = contour[i];
                    var (x2, y2) = contour[(i + 1) % n];
                    if (y1 <= py)
                    {
                        if (y2 > py && (x2 - x1) * (py - y1) - (px - x1) * (y2 - y1) > 0) winding++;
                    }
                    else
                    {
                        if (y2 <= py && (x2 - x1) * (py - y1) - (px - x1) * (y2 - y1) < 0) winding--;
                    }
                }
            }
            return winding != 0;
        }

        private sealed class TrueTypeFont
        {
            private readonly byte[] _data;
            private readonly int _locaOffset;
            private readonly int _glyfOffset;
            private readonly short _indexToLocFormat;
            public readonly Dictionary<int, int> Cmap = new Dictionary<int, int>();

            private TrueTypeFont(byte[] data, int locaOffset, int glyfOffset, short indexToLocFormat)
            {
                _data = data;
                _locaOffset = locaOffset;
                _glyfOffset = glyfOffset;
                _indexToLocFormat = indexToLocFormat;
            }

            public static TrueTypeFont Parse(byte[] data)
            {
                int numTables = ReadU16(data, 4);
                var tables = new Dictionary<string, (int offset, int length)>();
                for (int i = 0; i < numTables; i++)
                {
                    int rec = 12 + i * 16;
                    string tag = $"{(char)data[rec]}{(char)data[rec + 1]}{(char)data[rec + 2]}{(char)data[rec + 3]}";
                    tables[tag] = ((int)ReadU32(data, rec + 8), (int)ReadU32(data, rec + 12));
                }
                short indexToLocFormat = ReadI16(data, tables["head"].offset + 50);
                var font = new TrueTypeFont(data, tables["loca"].offset, tables["glyf"].offset, indexToLocFormat);
                ParseCmap(data, tables["cmap"].offset, font.Cmap);
                return font;
            }

            public List<(int x, int y)[]> ReadContours(int gid)
            {
                int g0 = _indexToLocFormat == 0 ? ReadU16(_data, _locaOffset + gid * 2) * 2 : (int)ReadU32(_data, _locaOffset + gid * 4);
                int g1 = _indexToLocFormat == 0 ? ReadU16(_data, _locaOffset + (gid + 1) * 2) * 2 : (int)ReadU32(_data, _locaOffset + (gid + 1) * 4);
                var contours = new List<(int x, int y)[]>();
                if (g0 == g1) return contours;
                int pos = _glyfOffset + g0;
                short numContours = ReadI16(_data, pos);
                if (numContours <= 0) return contours;
                pos += 10;
                var endPts = new int[numContours];
                for (int i = 0; i < numContours; i++) { endPts[i] = ReadU16(_data, pos); pos += 2; }
                int instLen = ReadU16(_data, pos);
                pos += 2 + instLen;
                int nPts = endPts[numContours - 1] + 1;
                var flags = new byte[nPts];
                int fIdx = 0;
                while (fIdx < nPts)
                {
                    byte fl = _data[pos++];
                    flags[fIdx++] = fl;
                    if ((fl & 8) != 0)
                    {
                        int repeat = _data[pos++];
                        for (int r = 0; r < repeat && fIdx < nPts; r++) flags[fIdx++] = fl;
                    }
                }
                var xs = new int[nPts];
                int x = 0;
                for (int i = 0; i < nPts; i++)
                {
                    byte fl = flags[i];
                    if ((fl & 2) != 0) { int dx = _data[pos++]; x += (fl & 16) != 0 ? dx : -dx; }
                    else if ((fl & 16) == 0) { x += ReadI16(_data, pos); pos += 2; }
                    xs[i] = x;
                }
                var ys = new int[nPts];
                int y = 0;
                for (int i = 0; i < nPts; i++)
                {
                    byte fl = flags[i];
                    if ((fl & 4) != 0) { int dy = _data[pos++]; y += (fl & 32) != 0 ? dy : -dy; }
                    else if ((fl & 32) == 0) { y += ReadI16(_data, pos); pos += 2; }
                    ys[i] = y;
                }
                int start = 0;
                foreach (int end in endPts)
                {
                    var pts = new (int x, int y)[end - start + 1];
                    for (int i = start; i <= end; i++) pts[i - start] = (xs[i], ys[i]);
                    contours.Add(pts);
                    start = end + 1;
                }
                return contours;
            }

            private static void ParseCmap(byte[] data, int offset, Dictionary<int, int> map)
            {
                int subtables = ReadU16(data, offset + 2);
                for (int i = 0; i < subtables; i++)
                {
                    int rec = offset + 4 + i * 8;
                    int plat = ReadU16(data, rec);
                    int enc = ReadU16(data, rec + 2);
                    int subOff = (int)ReadU32(data, rec + 4);
                    if ((plat != 3 || enc != 1) && (plat != 0 || enc != 3)) continue;
                    int pos = offset + subOff;
                    if (ReadU16(data, pos) != 4) continue;
                    int segCount = ReadU16(data, pos + 6) / 2;
                    int endPos = pos + 14;
                    int startPos = endPos + segCount * 2 + 2;
                    int deltaPos = startPos + segCount * 2;
                    int rangePos = deltaPos + segCount * 2;
                    for (int s = 0; s < segCount; s++)
                    {
                        int end = ReadU16(data, endPos + s * 2);
                        int start = ReadU16(data, startPos + s * 2);
                        short delta = ReadI16(data, deltaPos + s * 2);
                        int ro = ReadU16(data, rangePos + s * 2);
                        if (start == 0xFFFF) break;
                        for (int cp = start; cp <= end; cp++)
                        {
                            int gid;
                            if (ro == 0) gid = (cp + delta) & 0xFFFF;
                            else
                            {
                                int idxOff = rangePos + s * 2 + ro + (cp - start) * 2;
                                gid = ReadU16(data, idxOff);
                                if (gid != 0) gid = (gid + delta) & 0xFFFF;
                            }
                            map[cp] = gid;
                        }
                    }
                    break;
                }
            }

            private static ushort ReadU16(byte[] d, int o) => (ushort)((d[o] << 8) | d[o + 1]);
            private static short ReadI16(byte[] d, int o) => (short)((d[o] << 8) | d[o + 1]);
            private static uint ReadU32(byte[] d, int o) =>
                ((uint)d[o] << 24) | ((uint)d[o + 1] << 16) | ((uint)d[o + 2] << 8) | d[o + 3];
        }
    }
}
