using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    [Serializable]
    public sealed class RivalState
    {
        internal RivalState ForSalePreview()
        {
            var copy = (RivalState)MemberwiseClone();
            copy.Revenants = new List<Revenant>(Revenants);
            return copy;
        }

        public int Level, Advanced;
        public List<Revenant> Revenants = new List<Revenant>();
        public string ReturnId = "";
        public bool BenchFull;
        public string[] ActPlan = { "", "", "" };
        public RivalSide[] Sides;
        public RivalSide[] Alternative = Array.Empty<RivalSide>();
        public RivalTeam[] OtherTeams = Array.Empty<RivalTeam>();
        public int[] Votes;
        public int SelectedDoor => Votes[0]; // Égalité à deux voix : priorité au premier joueur.
        public int DoorCount => OtherTeams.Length + 1;

        internal void EnterDoor()
        {
            if (SelectedDoor == 1)
            {
                Sides = Alternative;
                Teams[Teams.Count - 1] = OtherTeams[0];
            }
            Alternative = Array.Empty<RivalSide>();
            OtherTeams = Array.Empty<RivalTeam>();
            Array.Clear(Votes, 0, Votes.Length);
        }
        public List<RivalTeam> Teams = new List<RivalTeam>();
    }

    [Serializable]
    public sealed class Revenant
    {
        public int Round, Owner, InstanceId, Stars, Price;
        public string Id;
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
        public int Round, Door;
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
        public bool Ghost;
        public string[] Items = Array.Empty<string>();
    }
}
