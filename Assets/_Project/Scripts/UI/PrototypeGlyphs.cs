using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.UI
{
    /// <summary>
    /// Petites icônes pixel art dessinées par le code (étoiles, cadenas, coche, croix, alerte, Éveil), pour ne
    /// dépendre d'aucun glyphe de police. Chaque motif reçoit un contour sombre d'un pixel ; filtrage au point.
    /// </summary>
    public static class PrototypeGlyphs
    {
        public const string Star = "star", Lock = "lock", Check = "check", Cross = "cross", Alert = "alert", Awakening = "awakening";
        public const string Purse = "purse", Archive = "archive";

        private static readonly Dictionary<string, string[]> Patterns = new Dictionary<string, string[]>
        {
            { "bow", new[] { ".yy......", ".s.yy....", ".s...y...", ".s....yw.", "wwwwwwwww", ".s....yw.", ".s...y...", ".s.yy....", ".yy......" } },
            { "razolnilas", new[] { ".....yy", "....ywy", "...ywy.", "r.ywy..", ".ywy...", "..yr...", ".y..r.." } },
            { "sceau", new[] { ".yyyyy.", "yypppyy", "ypywypy", "ypwwwpy", "ypywypy", ".yr.ry.", ".rr.rr." } },
            { "orbe", new[] { "..ppp..", ".pwwcp.", "pwwcccp", "pcccpcp", "ppcpppp", ".ppppp.", "..yyy.." } },
            { "pion_duc", new[] { "..yyy..", "..ywy..", "..yyy..", ".yyyyy.", "..ywy..", ".yywyy.", "yyyyyyy" } },
            { "lame", new[] { "......w", ".....ws", "....ws.", ".s.ws..", "..ws...", ".y.s...", "y......" } },
            { "eperon", new[] { "ss.....", "ss..y..", ".ss.y.y", "..syyy.", "..yyyyy", "....y..", "...y.y." } },
            { "encensoir", new[] { "...y...", "..y.y..", ".y.c.y.", "y.c.c.y", ".yyyyy.", "..yry..", "...y..." } },
            { "sablier", new[] { "yyyyyyy", ".scccs.", "..scs..", "...s...", "..scs..", ".scccs.", "yyyyyyy" } },
            { "cotte", new[] { ".s...s.", "sssysss", "swsssss", "s.sws.s", "..sys..", ".sswss.", ".sssss." } },
            { "mantille", new[] { "..ppp..", ".pwppp.", ".p...p.", ".p...p.", "pp...pp", "pwp.ppp", ".ppppp." } },
            { "cadran", new[] { "..ccc..", ".c.w.c.", "c..w..c", "c..wwwc", "c.....c", ".c...c.", "..ccc.." } },
            { "broche", new[] { "y.....y", "yy.y.yy", ".yyyyy.", "..ywy..", "...y...", "..y.y..", "......." } },
            { "dard", new[] { ".....gg", "....gwg", "...gsg.", "..ss...", ".gs....", "gy.....", "y......" } },
            { "clochette", new[] { "...y...", "..yyy..", ".yywyy.", ".yyyyy.", "yyyyyyy", "...y...", "..ywy.." } },
            { "marteau_egide", new[] { ".ccycc.", "ccwywcc", "ccccccc", "...y...", "...y...", "...y...", "..yyy.." } },
            { "botte_roque", new[] { "..yyy..", "..ywy..", "..yyy..", ".yyyy..", "yyyyyy.", "yyyyyyy", "d.d.d.d" } },
            { "cendre_vive", new[] { "...r...", "..ryr..", ".rycyr.", "rywwwyr", ".ryryr.", "..rrr..", "...r..." } },
            { "rouage", new[] { "..s.s..", ".sssss.", "ss.y.ss", ".sywys.", "ss.y.ss", ".sssss.", "..s.s.." } },
            { "prisme_echo", new[] { "...c...", "..cwc..", ".cpwpc.", "cpwwwpc", ".cpwpc.", "..cwc..", "...c..." } },
            { "balance_doree", new[] { "...y...", ".yyyyy.", "y..y..y", "y..y..y", "yy.y.yy", "...y...", "..yyy.." } },
            { "siphon_encre", new[] { "....pp.", "...pwp.", "..pcp..", ".pcp...", "pcp....", "yp.....", "y......" } },
            { "cachet_cameleon", new[] { "..ggg..", ".gccyg.", "gcwppyg", "gcwppyg", ".grryg.", "..rrr..", "...y..." } },
            { "coffin_nail", new[] { "..sss..", ".swsws.", "...s...", "...s...", "...s...", "...r...", "...r..." } },
            { "surveyor_compass", new[] { "...y...", "..ywy..", ".y.y.y.", ".y...y.", "y.....y", "s.....s", "......." } },
            { "clockwork_frost", new[] { "...c...", ".c.c.c.", "..cwc..", "ccwwwcc", "..cwc..", ".c.c.c.", "...c..." } },
            { "revenant_bell", new[] { "...p...", "..ppp..", ".ppwpp.", ".ppppp.", "ppppppp", "...c...", "..ccc.." } },
            { Star, new[] { "...y...", "..yyy..", "yyywyyy", ".yyyyy.", "..yyy..", ".yy.yy.", ".y...y." } },
            { "unlock", new[] { "...sss.", "..s...s", "..s....", "wwwwwww", "wwwdwww", "wwwdwww", "wwwwwww" } },
            { "dice", new[] { "wwwwwww", "wdwwwdw", "wwwwwww", "wwwdwww", "wwwwwww", "wdwwwdw", "wwwwwww" } },
            { "rankUp", new[] { "...w...", "..www..", ".wwwww.", "wwwwwww", "..www..", "..www..", "..www.." } },
            { "menu", new[] { "wwwwwww", ".......", ".......", "wwwwwww", ".......", ".......", "wwwwwww" } },
            { Lock, new[] { "..sss..", ".s...s.", ".s...s.", "yyyyyyy", "yyydyyy", "yyydyyy", "yyyyyyy" } },
            { Check, new[] { "......g", ".....gg", "g...gg.", "gg.gg..", ".ggg...", "..g...." } },
            { Cross, new[] { "rr...rr", ".rr.rr.", "..rrr..", ".rr.rr.", "rr...rr" } },
            { Archive, new[] { ".ppppppp", "pwwwwwwp", "pwddddwp", "pwwwwwwp", "pwddddwp", "pwwwwwwp", "pyyyyyyp", ".ppppppp" } },
            { Purse, new[] { "..www..", "...w...", ".yyyyy.", "yyyyyyy", "yydddyy", "yydyyyy", "yydddyy", ".yyyyy." } },
            { Alert, new[] { "...y...", "..yyy..", "..ydy..", ".yydyy.", ".yyyyy.", "yyydyyy", "yyyyyyy" } },
            { Awakening, new[] { "...c...", "..cwc..", ".cc.cc.", "cc.p.cc", ".cc.cc.", "..cwc..", "...c..." } },
        };

        private static readonly Dictionary<char, Color32> Palette = new Dictionary<char, Color32>
        {
            { 'y', new Color32(255, 214, 92, 255) }, { 'w', new Color32(255, 248, 220, 255) },
            { 's', new Color32(202, 208, 224, 255) }, { 'd', new Color32(40, 26, 52, 255) },
            { 'g', new Color32(108, 236, 122, 255) }, { 'r', new Color32(255, 92, 108, 255) },
            { 'c', new Color32(132, 236, 255, 255) }, { 'p', new Color32(214, 140, 255, 255) },
        };

        private static readonly Color32 Outline = new Color32(17, 12, 38, 255);
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> ResourceCache = new Dictionary<string, Texture2D>();

        /// <summary>Directions de marche d'Auron dans le Domaine, dans l'ordre de la planche (bas, gauche, droite, haut).</summary>
        public static readonly string[] AuronWalkDirections = { "down", "left", "right", "up" };
        public const int AuronWalkFramesPerDirection = 4;
        public const int AuronWalkIdleFrame = 1;
        public const int AuronWalkAnchorX = 40;
        public const int AuronWalkAnchorY = 71;

        public static string EffectIconPath(EffectKind kind) => kind switch
        {
            EffectKind.Poison => "Manor/Effects/poison",
            EffectKind.Burn => "Manor/Effects/burn",
            EffectKind.Corruption => "Manor/Effects/corruption",
            EffectKind.Regeneration => "Manor/Effects/regeneration",
            EffectKind.Bleed => "Manor/Effects/bleed",
            EffectKind.Haste => "Manor/Effects/haste",
            EffectKind.Slow => "Manor/Effects/slow",
            EffectKind.Mark => "Manor/Effects/mark",
            EffectKind.SoulLink => "Manor/Effects/soullink",
            EffectKind.Mute => "Manor/Effects/mute",
            EffectKind.Freeze => "Manor/Effects/freeze",
            EffectKind.FrostWard => "Manor/Effects/freeze",
            _ => null
        };

        public static string TerrainIconPath(TerrainKind kind) => kind switch
        {
            TerrainKind.Altar => "Manor/Terrain/altar",
            TerrainKind.Thorns => "Manor/Terrain/thorns",
            TerrainKind.Mist => "Manor/Terrain/mist",
            TerrainKind.Spring => "Manor/Terrain/spring",
            TerrainKind.Frost => "Manor/Terrain/frost",
            TerrainKind.Embers => "Manor/Terrain/embers",
            TerrainKind.Rune => "Manor/Terrain/rune",
            _ => null
        };

        public static string RelicIconPath(ExpeditionRelic relic) => relic switch
        {
            ExpeditionRelic.SootFuse => "Manor/Relics/soot_fuse",
            ExpeditionRelic.MadPendulum => "Manor/Relics/mad_pendulum",
            ExpeditionRelic.CollectorPurse => "Manor/Relics/collector_purse",
            ExpeditionRelic.CrackedVial => "Manor/Relics/cracked_vial",
            ExpeditionRelic.GromvirWhistle => "Manor/Relics/gromvir_whistle",
            ExpeditionRelic.SplitMirror => "Manor/Relics/split_mirror",
            _ => null
        };

        public static string AuronWalkPath(string direction, int frame, string hero = "Auron") => $"Domaine/{hero}/{direction}_{frame}";

        private static Texture2D LoadResource(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (ResourceCache.TryGetValue(path, out var texture) && texture != null) return texture;
            texture = Resources.Load<Texture2D>(path);
            if (texture != null) ResourceCache[path] = texture;
            return texture;
        }

        public static Texture2D EffectIcon(EffectKind kind) => LoadResource(EffectIconPath(kind));

        public static Texture2D TerrainIcon(TerrainKind kind) => LoadResource(TerrainIconPath(kind));

        // Sol dessiné posé sous la case (Woody, 17/12 : « vrai changement de terrain »).
        public static Texture2D TerrainFloor(TerrainKind kind) =>
            TerrainIconPath(kind) is string path ? LoadResource(path + "-sol") : null;

        public static Texture2D RelicIcon(ExpeditionRelic relic) => LoadResource(RelicIconPath(relic));

        public static Texture2D AuronWalk(string direction, int frame, string hero = "Auron") => LoadResource(AuronWalkPath(direction, frame, hero));

        /// <summary>Taille du motif contour compris, en pixels d'icône.</summary>
        public static Vector2Int Size(string name)
        {
            var rows = Patterns[name];
            return new Vector2Int(rows[0].Length + 2, rows.Length + 2);
        }

        public static Texture2D Get(string name)
        {
            if (Cache.TryGetValue(name, out var texture) && texture != null) return texture;
            var rows = Patterns[name];
            int w = rows[0].Length + 2, h = rows.Length + 2;
            var pixels = new Color32[w * h];
            bool Filled(int x, int y) => x >= 1 && y >= 1 && x <= w - 2 && y <= h - 2 && rows[y - 1][x - 1] != '.';
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // La texture se lit de bas en haut ; les motifs s'écrivent de haut en bas.
                int index = (h - 1 - y) * w + x;
                if (Filled(x, y)) pixels[index] = Palette[rows[y - 1][x - 1]];
                else if (Filled(x - 1, y) || Filled(x + 1, y) || Filled(x, y - 1) || Filled(x, y + 1)) pixels[index] = Outline;
            }
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, false); // reste lisible (quelques octets) pour les tests du contour
            Cache[name] = texture;
            return texture;
        }
    }
}
