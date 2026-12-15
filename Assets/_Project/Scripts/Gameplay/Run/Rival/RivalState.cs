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
        // En ligne, la première sortie présélectionnée ne vaut pas confirmation.
        public int DoorConfirmations;
        public bool DoorConfirmed(int seat) => (DoorConfirmations & (1 << seat)) != 0;
        public bool DoorAgreed => DoorCount <= 1 || (DoorConfirmations == 3 && Votes[0] == Votes[1]);
        public bool[] Vetoes = new bool[2], Spent = new bool[2];
        public int TiePlayer, Interest, RaisedRound;
        public string Causes = "", LastCombatCauses = "";
        public bool CanVeto(int player) => Votes.Length == 2 && !Spent[player];
        public int WinningPlayer(int[] votes, bool[] vetoes)
        {
            if (votes.Length == 1 || votes[0] == votes[1]) return -1;
            return vetoes[0] == vetoes[1] ? TiePlayer : vetoes[0] ? 0 : 1;
        }

        public int SelectedDoor => Votes[Math.Max(0, WinningPlayer(Votes, Vetoes))];

        public void AcceptMalus(int round) => Raise(round, "malus");

        internal void Raise(int round, string reason)
        {
            if (RaisedRound != round)
            {
                RaisedRound = round;
                Causes = "";
                Interest = Math.Min(5, Interest + 1);
            }
            if (!Causes.Contains(reason)) Causes += (Causes.Length == 0 ? "" : " · ") + reason;
        }

        internal void Finish(int round, CombatResult result)
        {
            Causes = "";
            LastCombatCauses = "";
            if (result.Outcome != CombatOutcome.Victory)
            {
                Interest = Math.Max(0, Interest - 1);
                LastCombatCauses = "défaite";
                return;
            }
            int initial = 0, alive = 0;
            foreach (var u in result.Units)
                if (u.Side == CombatSide.Player && !u.IsSummon)
                {
                    initial++;
                    if (u.IsAlive) alive++;
                }
            if (initial > 0 && alive * 5 >= initial * 4)
            {
                Raise(round, "victoire ≥80 %");
                LastCombatCauses = Causes;
                Causes = "";
            }
        }
        public RivalTeam Preview(int round, int room)
        {
            var first = Teams.Find(t => t.Round == round);
            return first.Door == room ? first : Array.Find(OtherTeams, t => t.Door == room);
        }

        public int DoorCount => OtherTeams.Length + 1;

        internal void EnterDoor()
        {
            int winner = WinningPlayer(Votes, Vetoes);
            if (winner >= 0 && Vetoes[winner]) Spent[winner] = true;
            int index = Array.FindIndex(OtherTeams, t => t.Door == SelectedDoor);
            if (index >= 0)
            {
                Array.Copy(Alternative, index * Sides.Length, Sides, 0, Sides.Length);
                Teams[Teams.Count - 1] = OtherTeams[index];
            }
            Array.Clear(Vetoes, 0, 2);
            TiePlayer = 0;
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
