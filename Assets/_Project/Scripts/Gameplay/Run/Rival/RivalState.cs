using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    [Serializable]
    public sealed class RivalState
    {
        public int Level, Advanced;
        public string[] ActPlan = { "", "", "" };
        public RivalSide[] Sides;
        public List<RivalTeam> Teams = new List<RivalTeam>();
    }

    [Serializable]
    public sealed class RivalSide
    {
        public PlayerState Army = new PlayerState();
        public Stock[] Pool;
        public int NextUnitId = 1;
    }

    [Serializable]
    public sealed class RivalTeam
    {
        public int Round;
        public string Plan;
        public string AnnouncementKey => RunPlan.Long22[Round].Hand ? "rival.boss." + Round : "rival.plan." + Plan;
        public RivalSignal[] Signals;
        public List<RivalCell> Cells = new List<RivalCell>();
    }

    [Flags]
    public enum RivalSignal { None = 0, Back = 1, Mana = 2, Wall = 4 }

    [Serializable]
    public sealed class RivalCell
    {
        public string Id;
        public BoardRow Row;
        public int Column, Stars;
        public string[] Items = Array.Empty<string>();
    }
}
