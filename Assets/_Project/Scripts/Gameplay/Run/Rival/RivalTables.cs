using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Gameplay.Combat.BoardRow;

namespace RogueLikeGame.Gameplay.Run
{
    public static class RivalTables
    {
        public static bool HasTwoDoors(int round) => round > 1 && round <= 22 &&
            (round - 1) % ManorMap.ColumnsPerAct + 1 is >= ManorMap.FirstFork and <= ManorMap.LastFork;

        // Butin de victoire par porte, en remplacement des lueurs calculées sur les ennemis vaincus.
        private static readonly int[] DoorLueurs = { 1, 2 };
        public static int DoorReward(int round, int index) => HasTwoDoors(round) ? DoorLueurs[index] : 0;

        public const int Savings = 6, Rerolls = 6, Threshold = 1, MaxErrors = 2;
        internal static readonly (string id, int stars, BoardRow row, int column)[] Chiefs =
        {
            ("guerrier",1,Front,2), ("guerrier",1,Front,2), ("slime",1,Front,2),
            ("spectre",1,Front,2), ("alchimiste",1,Back,2), ("ysold",1,Back,2), default,
            ("grimoire",2,Back,2), ("grimoire",2,Back,2), ("tour",3,Front,2),
            ("alchimiste",2,Back,2), ("tour",3,Front,2), ("ysold",2,Back,2), default,
            ("veilleur",3,Front,2), ("fou",3,Back,2), ("spectre",3,Front,2),
            ("veilleur",3,Front,2), ("veilleur",3,Front,2), ("spectre",3,Front,2),
            ("veilleur",3,Front,2), default
        };
        internal static readonly int[] Income = {4,3,3,3,4,4,3, 9,13,15,19,20,19,5, 30,28,14,12,11,10,9,0};
        internal static readonly int[] Target = {2,4,5,7,10,12,12, 20,30,42,57,74,90,92, 96,112,128,142,156,170,180,180};
        internal static readonly int[] Slots = {2,4,4,5,6,5,5, 7,8,8,9,9,8,8, 9,9,9,9,9,9,9,9};
        internal static readonly int[] Rank = {1,1,2,2,3,3,4, 4,4,5,5,5,6,6, 6,6,6,6,6,6,6,6};
        internal static readonly int[] Gifts = {4,6,9,11,13,16,18,20};
        internal static readonly int[] Columns = {2,1,3,0,4};
        internal static readonly string[] Ids = {"guerrier","archer","slime","pion","tour","fou","spectre","alchimiste","grimoire","veilleur"};
        public static int Cost(string id) => id switch
        {
            "guerrier" or "archer" or "slime" or "pion" => 1,
            "tour" or "fou" or "spectre" or "alchimiste" or "grimoire" => 2,
            "veilleur" => 3, _ => 0
        };
        public static int StockSize(string id) => Cost(id) switch {1 => 14, 2 => 12, 3 => 11, _ => 0};
        public static int Copies(int stars) => stars == 1 ? 1 : stars == 2 ? 3 : 9;
        internal static bool Tank(string id) => id is "slime" or "pion" or "tour" or "veilleur";
        internal static bool Support(string id) => id is "alchimiste" or "grimoire";
        internal static readonly string[][] Palettes =
        {
            "guerrier archer slime spectre alchimiste".Split(' '),
            "pion tour fou grimoire alchimiste guerrier archer".Split(' '),
            "veilleur tour pion spectre grimoire alchimiste fou guerrier archer".Split(' ')
        };
        public static bool Allowed(int act, string id) => Array.IndexOf(Palettes[act-1], id) >= 0;
        internal static readonly (int plan,int roles,int power,int fusion,int adapt)[] Weights =
            { (25,10,35,25,5), (5,5,57,3,30), (10,10,40,30,10) };
        internal static readonly (string id,int tank,int damage,int support,string[] favorites)[] Plans =
        {
            ("nuee",20,70,10,"guerrier slime archer".Split(' ')),
            ("revenants",25,50,25,"spectre alchimiste guerrier".Split(' ')),
            ("pieces",40,35,25,"pion tour fou".Split(' ')),
            ("archives",20,40,40,"grimoire alchimiste archer".Split(' ')),
            ("gardiens",50,30,20,"veilleur tour pion".Split(' ')),
            ("choeur",30,30,40,"spectre grimoire alchimiste".Split(' '))
        };
        public static readonly IReadOnlyDictionary<string,string> Text = new Dictionary<string,string>
        {
            ["rival.plan.nuee"]="Le Rival mise sur la Nuée.",
            ["rival.plan.revenants"]="Le Rival mise sur les Restants.",
            ["rival.plan.pieces"]="Le Rival mise sur les Pièces.",
            ["rival.plan.archives"]="Le Rival mise sur les Archives.",
            ["rival.plan.gardiens"]="Le Rival mise sur les Gardiens.",
            ["rival.plan.choeur"]="Le Rival mise sur le Chœur.",
            ["rival.boss.7"]="Le duc joue sa propre partie.",
            ["rival.boss.14"]="L'archiviste range ses livres.",
            ["rival.boss.22"]="Le Gisant se lève.",
            ["rival.adapt.back"]="Il a repéré votre arrière-garde.",
            ["rival.adapt.mana"]="Il a vu vos Ultimes : il vient les cueillir.",
            ["rival.adapt.wall"]="Il a vu votre mur : il apporte de quoi le ronger."
        };
    }
}
