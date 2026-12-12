using System;
using System.Collections.Generic;

namespace RogueLikeGame.EditorTools
{
    internal sealed class PrototypePixelArt
    {
        // Grilles de make-sprites-v2-toon, origine en haut à gauche.
        private const string Male = ".....kkkkkk...../" +
            "...kkwwwwwwkk.../" +
            "..kwwwwwwwwwwk../" +
            ".kwwwwwwwwwwwwk./" +
            ".kwwWwwwwwwWwwk./" +
            "kwwWwwwwwwwwWwwk/" +
            "kwWwswwsswwswWwk/" +
            "kwWsBBssssBBsWwk/" +
            "kwWsiessssiesWwk/" +
            "kwWsssssssssSWwk/" +
            "kwWssssMMsssSWwk/" +
            "kwWwkSSSSSSkwWwk/" +
            "kWknnnngGnnnnkWk/" +
            "kWknNnngGnnNnkWk/" +
            ".kskNnngGnnNksk./" +
            "..kkggggggggkk../" +
            "...knnnkknnnk.../" +
            "...kbbbk.kbbbk../" +
            "...kkkkk.kkkkk..";
        private const string Female = ".....kkkkkk...../" +
            "...kkwwwwwwkk.../" +
            "..kwwwwwwwwwwk../" +
            ".kwwwwwwwwwwwwk./" +
            ".kwwWwwwwwwWwwk./" +
            "kwwWwwwwwwwwWwwk/" +
            "kwWwsssssssswWwk/" +
            "kwWsiessssiesWwk/" +
            "kwWseesssseesWwk/" +
            "kwWpsssmmssspWwk/" +
            "kwWwksssssskwWwk/" +
            "kwWwkkgnngkkwWwk/" +
            "kwWknnngGnnnkWwk/" +
            ".kWknNngGnNnkWk./" +
            "..ksknngGnnkSk../" +
            "...kggggggggk.../" +
            "...knnnkknnnk.../" +
            "...kbbbk.kbbbk../" +
            "...kkkkk.kkkkk..";
        private const string Hood = ".....kkkkkk...../" +
            "...kkhhhhhhkk.../" +
            "..khhhhhhhhhhk../" +
            ".khhhhhhhhhhhhk./" +
            ".khhHHHHHHHHhhk./" +
            "khhHmmmmmmmmHhhk/" +
            "khHmEEEmmEEEmHhk/" +
            "khHmEieEEieEmHhk/" +
            "khHmEeeEEeeEmHhk/" +
            "khHmmEEmmEEmmHhk/" +
            ".khHmmmmmmmmHhk./" +
            "..kkhhhhhhhhkk../" +
            "..kCCCcecCCCk.../" +
            ".kOkCcCCCCcCkCk./" +
            "kOoOkCCCCCCkkCk./" +
            ".kOkCCCCCCCCk.../" +
            "...kHHkkkkHHk.../" +
            "...kccHk.kHcck../" +
            "...kkkkk.kkkkk..";

        private readonly char[,] _grid = new char[32, 32];
        private readonly Dictionary<char, int> _colors = new Dictionary<char, int>();
        public readonly int Size;

        // w/W cheveux, n/N costume, B sourcils, a/b/c matière ou arme.
        private PrototypePixelArt(string palette, int size = 32)
        {
            Size = size;
            Paint("ksSeipmgGdMrlt", "1b1028 ffd8b8 f0a888 2a1a40 ffffff ff8aa0 c04060 ffc83c d08a20 4a2c2a 7a3a44 ff493c d8e4ff 7ae8ff");
            Paint("wWnNBabc", palette);
        }

        private void Paint(string keys, string palette)
        {
            string[] colors = palette.Split(' ');
            for (int i = 0; i < colors.Length; i++) _colors[keys[i]] = Convert.ToInt32(colors[i], 16);
        }

        private void Stamp(int x, int y, string pattern)
        {
            foreach (string row in pattern.Split('/'))
            {
                for (int i = 0; i < row.Length; i++)
                    if (row[i] != '.') _grid[x + i, y] = row[i];
                y++;
            }
        }

        private void Person(bool female = false)
        {
            Stamp(8, 11, (female ? Female : Male).Replace('b', 'd'));
        }

        // Les pieds restent fixes. La taille absorbe la variation de hauteur.
        public int[,] Frame(int pose)
        {
            int scale = Size / 32;
            var pixels = new int[Size, Size];
            int lift = pose == 1 ? -2 : pose == 2 ? 1 : pose == 3 ? 2 : 0;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int sy = (y + lift * Math.Min(6 * scale, Math.Max(0, 28 * scale - y)) / 6) / scale;
                int sx = x / scale;
                if (sy < 0 || sy >= 32) continue;
                char key = _grid[sx, sy];
                if (key == 0) continue;
                int color = _colors[key];
                // À 64 px, reflets fins sur les mèches, les yeux et les bijoux.
                if (scale == 2 && pose != 4)
                {
                    if (key == 'w' && sy == 14 && sx >= 11 && sx <= 14 && x % 3 != 0 && y % 2 == 0)
                        color = _colors['a'];
                    if ((key == 'g' || key == 'r') && (x + y) % 5 == 0)
                        color = _colors['i'];
                    if (key == 'e' && y % 2 == 1 && x % 2 == 1)
                        color = _colors['m'];
                }
                if (key != 'k')
                {
                    for (int v = Math.Max(0, y - scale); v <= Math.Min(Size - 1, y + scale); v++)
                    for (int u = Math.Max(0, x - scale); u <= Math.Min(Size - 1, x + scale); u++)
                        if (pixels[u, v] == 0) pixels[u, v] = _colors['k'];
                }
                pixels[x, y] = pose == 4 && key != 'k' ? 0xffffff : color;
            }
            return pixels;
        }

        private const string Crown = "g...g...g/gg.gig.gg/ggggggggg/GGGGrGGGG";
        private const string Spark = ".a/aia/.a";

        public static Dictionary<string, PrototypePixelArt> Draw()
        {
            var art = new Dictionary<string, PrototypePixelArt>();
            var p = new PrototypePixelArt("eef2ff a8b4d8 2c3e8c 1a2458 5a6488 7ae8ff 55aafa 384991");
            art.Add("auron", p);
            for (int side = 0; side < 2; side++)
            for (int rank = 0; rank < 2; rank++)
            {
                int x = rank == 0 ? 2 : 9;
                int y = rank == 0 ? 10 : 5;
                int sign = side == 0 ? 1 : -1;
                if (side == 1) x = 31 - x;
                p.Stamp(x - 1, y, ".a/.i/aia/.b/.g");
                for (int j = 0; j < 11; j++)
                    p.Stamp(x + sign * (j / (3 + rank)), y + 5 + j, j == 9 ? "g" : "l");
            }
            p.Person();

            p = new PrototypePixelArt("8a5a3a 5c3a26 a87850 e0a060 e0a848 c0f0ff 40a0ff 915035");
            art.Add("peikko", p);
            p.Paint("me", "2c2838 58d8ff");
            p.Stamp(6, 11, Hood.Replace('h','w').Replace('H','W').Replace('E','B')
                .Replace('C','n').Replace('c','N').Replace('O','a').Replace('o','b'));
            p.Stamp(2, 21, ".NgNgN/Nnnnnnc/NgNNNgc/nnaianc/cnabanc/cnbbbnc/.cNNNc");
            p.Paint("uUo", "af8b75 705059 ff7828");
            p.Stamp(21, 20, "..gg/.uuuuu/uUoooUu..g/uUoigUuNNN/UUoooUuUUN/.UUUUU/..c.c/.u...u/UU...UU");

            p = new PrototypePixelArt("ffe066 e0a030 fff8ee d8ccb8 a86a20 fffbd0 ffd23c f39025");
            art.Add("dagslys", p);
            p.Person();
            p.Stamp(10, 10, "..ww...www/.wwWwwwwWww/wwwwwwwwwwww");
            p.Stamp(22, 13, "......b/.....bab/....baib/...baibc/..baibc/..aibc/b.abcb/.bbb./bbaibbb/.bib/.b.b/g");
            p.Stamp(4, 15, Spark);
            p.Stamp(25, 11, "i");
            p.Stamp(21, 17, "..g/.g/......g/.......g/.......g/......g/.g...g/..ggg");

            p = new PrototypePixelArt("3a2c52 20182e 3c2c5c 22183a 120a1c e2b8ff a060f0 602ca4");
            art.Add("dorchadas", p);
            p.Paint("sSgG", "e8d0d8 c0a0b8 9a60e0 7040b0");
            p.Stamp(2, 12, "...b/..c/...c/.c.cc/c..cc/.ccc/..c/...cc/..ccc/.cc/.c..c/..ccc/...cccc");
            p.Person();
            p.Stamp(22, 11, ".....a/.....kb/.....kkb/....cWkkb/.....Wkkb/....Wkkb/.....kb/..cWkkb/..Wkkb/.Wkka/b.ki/.bbbc/.c..b/c");

            p = new PrototypePixelArt("ff872d b83932 68b436 24524a 842737 baffe2 65bbb3 34667a");
            art.Add("brok", p);
            p.Person();
            p.Stamp(8, 10, "i..............i/li............il/.lgg........ggl");
            p.Stamp(11, 21, "wwww..wwww/WwwwwwwwwW/.WwwWWwwW/..WwwwwW/...WggW/....ww");
            p.Stamp(22, 13, ".......a/...g..ai/...d.aia/..bbbaaa/..bbcbbb/...d.cbb/...d..cb/..d....b/..d/..d/.d/d");

            p = new PrototypePixelArt("fff5c9 cfa780 32946b 165075 835043 afffea 42dfac 196270");
            art.Add("haraald", p);
            p.Person();
            p.Stamp(9, 10, ".....gggg/...aaannnn/.annnnnnnnnn/annnnnnnnnnnnn/gggggggggggggg/......gg");
            p.Stamp(11, 21, "www....www/WwwwwwwwwW/.WWwwwwWW/...WggW");
            p.Stamp(18, 19, ".....i/....aga/..ggggggg/.gnnnbnnng/.gnnabannG/ibnbiiibnbb/.GnnabannG/.GnnnbnnnG/..GGGGGGG/....GbG/.....b");

            p = new PrototypePixelArt("d78c50 88413a 68b436 24524a 5e3036 d9ff9a 81d743 2b835e");
            art.Add("thierry", p);
            p.Paint("sS", "edb675 c97a46");
            p.Person();
            p.Stamp(6, 9, ".www............www/wpppw..........wpppw/wpWww..........wwWpw/.Www............wwW");
            p.Stamp(11, 20, ".iiikkiii/iiiikiiii/.iiiiiiii");
            p.Stamp(9, 23, "rrrrrrrrrrrrrr/...rrrrrrr/..rr");
            p.Stamp(23, 7, "....a/...ai/...aib/..aibb/...bb/...g/..rGrr/..rG.rr/...G/..G/..G/..G/..G/.G/.G/.G/.G/G");

            p = new PrototypePixelArt("ff6725 b32736 80984b 404257 722534 eaff88 97a3a7 535173");
            art.Add("ignaf", p);
            p.Paint("sS", "c6afa0 897489");
            p.Person();
            p.Stamp(11, 8, ".....w.w/...wwwww.w/.wwwwwwwww/wwwwwwwwww");
            const string fist = ".babbib/bbcbbcb/bbcbacb/bbbbbbb/ccacccc/bbacbbb/.ccccc";
            p.Stamp(2, 20, fist);
            p.Stamp(23, 19, fist);

            foreach (string id in new[] { "nox", "crocs", "brikk" })
            {
                p = new PrototypePixelArt(id == "brikk"
                    ? "ff772f a43524 68b436 24524a 863539 d8ffeb 79c6be 387185"
                    : "38305b 211632 912de0 40216c 261637 e584ff 912de0 40216c");
                art.Add(id, p);
                p.Paint("sS", "bcea62 539c46");
                p.Person();
                p.Stamp(4, 16, "ss....................ss/.ssS................Sss/.ssss..............ssss/..SSs..............sSS");
                if (id == "nox")
                {
                    p.Stamp(9, 10, ".....aaaa/...aabbbbbb/.abbbbbbbbbbb/abbbbccccccccc/bbbcc.....cccc/bcc.........cc");
                    p.Stamp(10, 21, "ccbbbbbbbbcc/.ccbbbbbbcc");
                    p.Stamp(22, 18, "......a/.....ai/....ai/..gai/..gg/.G..g/G");
                    p.Stamp(3, 21, "a/ia.g/.igg/..g.G/.g...G");
                }
                else if (id == "crocs")
                {
                    p.Stamp(10, 17, ".gggg..gggg/girrrggrrrig/grrrrggrrrrg/.GGGG..GGGG");
                    p.Stamp(12, 21, "ikkkkki/i.....i");
                    p.Stamp(20, 15, ".......g/......gig/.....G.g/....G/...llll/..lWWWwk/.liwWWWwk/lwwWWWWkk/lWWWWWkkk/.kkkkkkk");
                }
                else
                {
                    p.Stamp(9, 13, ".gggggggggggg/ggGGGGggGGGGgg/ggGiiGggGiiGgg");
                    p.Stamp(22, 13, "...a...i/..aa...a/..ab..ab/..abbbab/..bbbbbc/...bbbc/...ab/..ab/..ab/.ab/.ab/ab");
                }
            }

            p = new PrototypePixelArt("603048 301c36 139ca9 224079 341331 73fff4 f29456 ac453d");
            art.Add("miguel", p);
            p.Person();
            p.Stamp(7, 7, "...............ggrr/......aaaa....rrr/.....annnnn..rr/....annnnnnnr/....annnnnnnn/...gggggggggggg/annnnnnnnnnnnnnnnn");
            p.Stamp(12, 21, "WWW..WWW/W......W");
            p.Stamp(16, 16, "............ig/...........ggg/...........Gg/..........Gg/.........Gg/..gggg..Gg/.giabbgGg/gabkkggg/gbbkkbbg/GbbbbbcG/.GccccG/..GGGG");

            const string bone = "fff5d5 d2a887 6b79ac 393753 664b61 e4f8ff 85a9dc 4e537a";
            foreach (string id in new[] { "guerrier", "archer" })
            {
                p = new PrototypePixelArt(bone);
                art.Add(id, p);
                if (id == "archer") p.Paint("nNabc", "ed6746 932c50 ffcc75 c55d48 672f54");
                p.Stamp(9, 12, "....wwwwww/..wwiiiiwwww/.wwwwwwwwwwww/wwwwwwwwwwwwwW/wwwkkkkwwkkkkW/wwwkirkwwkrikW/WwwkrrkwwkrrkW/WwwwkkwkkwkkwW/.WWwwwWkkWwww/..WwwwwwwwwW/...wkwwkwkw/...WWWWWWWW/nnnnnnnnnnnnnn/nN.wwwwwwww.Nn/ww.WWWWWWWW.ww/...wwwwwwww/...WN....NW/..WWW....WWW");
                if (id == "archer")
                {
                    p.Stamp(8, 11, "...nnnnnnnnn/.nnNNNNNNNNnnn/nn..........nnnn");
                    p.Stamp(24, 15, "a/lb/l.b/l..b/l...b/l...b/lllllai/l...b/l...b/l..b/l.b/lb/a");
                }
                else
                {
                    p.Stamp(8, 10, "......rrr/....rrr..rr/...aaaaabbb/.abbbbbbbbbbc/abbccccccccccb/gggggggggggggggg");
                    p.Stamp(22, 15, ".....aii/....aiib/...aiibc/..aiibc/.aiibc/gabbc/.ggc/.dgg/d..g");
                }
            }

            const string Gem = "..a/.aia/aibia/.aba/..a";
            p = Beast(art, "slime", "eaff85 98e94b 159258");
            p.Stamp(5, 14, "........aaaaa/.....aaaiiiaaa/....aaiiabbbbba/...aaibbbbbbbbba/..aaibbbbbbbbbbba/..aibbbbbbbbbbbbaa/.aabbbbkkbbbbkkbbba/.abbbbbkibbbbkibbba/abbbbbbkkbbbbkkbbbba/abbbppaaaabbbaappbba/abbbbbbbkkkkbbbbbbba/bbbbcbbbbbbbbbbcbbbb/bccbbccccbbbcccbbbcc/.bbbbbbbbbbbbbbbbbb/..cccccccccccccccc");
            p = Beast(art, "petit-slime", "efff85 42ed84 099773");
            p.Stamp(9, 20, "....aaaa/..aiiaaba/.aibbbbbbb/abbkibbkibba/abbkkbbkkbba/bbbbbbbbbbbb/bcbbbbcbbbbc/.bccccbcccc");
            p = Beast(art, "rejeton", "86fff4 25b8c5 32428e");
            p.Stamp(6, 10, "........aaaa/......aaiiaaa/.....aaibbbbbba/....aabbbbbbbbba/....abbbbbbbbbba/...abbbkkkkkkbbba/...abbkiirriikbbb/...bbbkiirkkikbbc/....bbbkrrrrkbbc/..b..cbbkkkkbbc..a/.ab...ccbbbbcc..ab/.abbccbbbbbbbbccbb/..bbbccbbccbbccbb/...ccbbbc..cbbbcc/..abbbcb....bcbbba/.abcc.bb....bb.ccba/.b...ab......ba...b/....ab........ba");
            p = Beast(art, "objet-anime", "fffb92 ffaf22 a84537");
            p.Stamp(6, 9, ".i..............i/.ii............ii/..ii..........ii/ii.ii.aaaaaaaaaii.ii/.iiiigggggggggiiii/..ittgiigggggggii/....gbbbbbbbbbbg/....gGGGGggGGGGg/....gggggiiggggg/....gbkikggkikbg/....gbkkkggkkkbg/....gbbbggggbbbg/....gggggggggggg/.....GG......GG");
            p.Stamp(13, 24, Gem);

            p = Beast(art, "spectre", "86fff4 25b8c5 32428e");
            p.Stamp(7, 5, ".......aaa/.....aaiiaa/....aaibbbaa/...aaibbbbbba/..aabbbbbbbbba/..abccccccccba/.abcckkkkkkccba/.abckkitkkitkca/.abckkiikkiikca/abcckkkkkkkkccb/abccccckkkccccc/abbccccccccccbb/.abbbbbbbbbbbb/...abbbbbbbbba/...abbbbbbbba/..abbcbbbbba/..abc..bbbba/.ab...cbbba...a/.a....abba...ab/......abbbbbba/.......abbbba/.........aaa");
            p.Stamp(3, 15, "a..a/ab.ab/abbbb/.bbb");
            p.Stamp(23, 15, "a..a/a.ba/bbba/bbb");

            p = new PrototypePixelArt("efefff a689cc 7c47b3 39254f 642c7d d7ff42 75dd47 30896b");
            art.Add("alchimiste", p);
            p.Person();
            p.Stamp(8, 8, ".......ww/......wggw/....wwwggwww/...wwwwggwwww/..wwwggggggwww/.wwwwwwggwwwwww/wwwwwwwggwwwwwww/WWWWWWWWWWWWWWWW");
            p.Stamp(9, 17, ".ggggg..ggggg/gNiaaNggNiaaNg/gNaaaNggNaaaNg/.GGGGG..GGGGG/..NNNNNwwwww/...NNNNwwww/....NNNwww/.....NNww");
            p.Stamp(21, 14, "....a/..a/.....a/...GGG/...ili/...ili/..illli/.iaaaaai/iiabbbabi/ibbbbbabi/lbbabbbbl/.lcccccl/..lllll");

            const string foot = "..aaaaaabbbb/.abbbbbbbbcc/abbbbbbbcccc/cccccccccccc";
            p = Beast(art, "tour", "fffad6 e1bd91 8f5a66");
            p.Stamp(8, 9, "aaa...aaa...aaa/abb...abb...abb/abbaaabbbaaabbb/abbbbbbbbbbbbbc/.ccccccccccccc/..abbbbbbbbbc/...abbbbbbbc/...akkbbkkc/...airbbirc/...akkbbkkc/...abbbbbbc/..aabbbbbbbbc/..abbbbbbbbbc/.aabbbbbbbbbbc/.ccccccccccccc");
            p.Stamp(10, 25, foot);
            foreach (string id in new[] { "pion", "fou" })
            {
                p = Beast(art, id, id == "pion" ? "c391ff 594386 2a1949" : "ff97c5 b54384 522457");
                if (id == "pion")
                    p.Stamp(11, 12, "...aaaa/..aibbbb/.aibbbbbc/.abbbbbbc/.bkkbbkkc/.birbbirc/.bkkbbkkc/..cccccc");
                else
                    p.Stamp(10, 7, ".....g/....gig/.....g/....aaa/...aibbb/..aibbbk/.aabbkkbb/.abbkkbbbc/abbkkbbbbbc/abbkbbbbbbc/abkkbbbkkbc/abirbbbirbc/.bkkbbbkkc/..ccccccc");
                p.Stamp(11, 20, ".ggggggggg/.GGGGGGGGG/...abbbc/...abbbc/..abbbbbc");
                p.Stamp(10, 25, foot);
            }

            p = new PrototypePixelArt("ff629e a62368 d62168 741656 8e1758 ffa9da f64e88 531442", 64);
            art.Add("ysold", p);
            p.Paint("sS", "ffccb9 e77992");
            const string wing = "c/cc/cbc/cbbc/cbbbc/ccbbbc/cbcbbbc/c.bccbb/c..c.cc/....c";
            p.Stamp(1, 16, Mirror(wing, 7));
            p.Stamp(24, 16, wing);
            p.Person(true);
            p.Stamp(7, 6, "c................c/cc..............cc/.cb............bc/.cbb..........bbc/..cbb........bbc/...ccc......ccc");
            p.Stamp(12, 9, "aa...aa/aia.aaa/.aaaaa/..aaa/...a");
            p.Stamp(10, 25, "...bbaabb/.bbbcbbbcbb/bbc..cc..cbb");
            p.Stamp(2, 8, "ai.aa/abbbb/.bbb/..b");
            p.Stamp(23, 24, "....ai/..c.bb/.c..c/c..c/.cc");

            p = new PrototypePixelArt("51406d 291e47 c32751 491737 2a1632 ffad57 b8254e 401738", 64);
            art.Add("varimas", p);
            p.Paint("a", "9174b4");
            p.Paint("sS", "eadbf5 9c7bab");
            const string cape = "b/bb/cbbb/.cbbbbb/..ccbbbb/..ccccbb/..cc..cc/..cc...c/.ccc..cc/.cc..cc/cc..cc/c..cc";
            p.Stamp(3, 17, cape);
            p.Stamp(21, 17, Mirror(cape, 8));
            p.Person();
            p.Stamp(11, 7, Crown);
            p.Stamp(12, 19, "ir....ir/......../.ikMMki/...WW/...WW");
            p.Stamp(12, 23, "l......l/.il..li/..iggi/...r");
            p.Stamp(2, 8, "..g/.gig/..g/aaaaa/.bbb/..b/.bbb/aaaaa");
            p.Stamp(25, 9, "..l/.lll/..l/.lll/llkll/.lll/lllll");

            foreach (string id in new[] { "guerrier", "archer", "slime", "petit-slime", "spectre",
                "alchimiste", "pion", "tour", "fou" })
            {
                p = art[id];
                var elite = new PrototypePixelArt("fff5d5");
                Array.Copy(p._grid, elite._grid, p._grid.Length);
                foreach (var color in p._colors) elite._colors[color.Key] = color.Value;
                int top = 0;
                while (top < 31 && elite._grid[15, top] == 0) top++;
                elite.Stamp(11, Math.Max(4, top - 4), Crown);
                art.Add(id + "-elite", elite);
            }
            return art;
        }

        private static PrototypePixelArt Beast(Dictionary<string, PrototypePixelArt> art, string id, string colors)
        {
            var p = new PrototypePixelArt("fff5d5 d2a887 6b79ac 393753 664b61 " + colors);
            art.Add(id, p);
            return p;
        }

        private static string Mirror(string pattern, int width)
        {
            var rows = pattern.Split('/');
            for (int i = 0; i < rows.Length; i++)
            {
                char[] row = rows[i].PadRight(width, '.').ToCharArray();
                Array.Reverse(row);
                rows[i] = new string(row);
            }
            return string.Join("/", rows);
        }
    }
}

