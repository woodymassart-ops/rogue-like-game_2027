using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    public enum RunPhase { Preparation, Combat, Won, Lost }
    public enum Relic { Razolnilas, ControlSeal, AbyssalOrb }
    public enum CommandKind
    {
        None, BuyUnit, SellUnit, Reroll, ToggleLock, LevelUpOutpost,
        PlaceUnit, MoveUnit, GiveLueurs, GiveUnit, Ready, ChooseRelic
    }

    // Indices à partir de zéro. Les colonnes du plateau sont globales.
    [Serializable]
    public sealed class Command
    {
        public CommandKind Kind;
        public int PlayerId;
        public int Slot; // offre ou choix de relique
        public int UnitId; // instance dans la run
        public int Amount;
        public bool ToBench;
        public BoardRow Row;
        public int Column; // indice du banc si ToBench
    }

    public readonly struct CommandResult
    {
        public bool Success { get; }
        public string Error { get; }
        internal CommandResult(string error)
        {
            Success = error == null;
            Error = error;
        }
    }

    [Serializable]
    public sealed class RunState
    {
        public ulong Seed;
        public RngState ShopRandom;
        public int Round = 1;
        public int Veil = 20;
        public int Streak; // positif après victoire, négatif après défaite
        public RunPhase Phase;
        public int NextUnitId = 1;
        public PlayerState[] Players;
        public Stock[] Reserve;
    }

    [Serializable]
    public sealed class Stock
    {
        public string Id;
        public int Remaining;
    }

    [Serializable]
    public sealed class PlayerState
    {
        public int Lueurs;
        public int Rank = 1;
        public int UpgradeCost = 5;
        public bool Upgraded;
        public bool Ready;
        public string[] Offers = new string[5]; // chaîne vide si indisponible
        public bool[] Locked = new bool[5];
        public List<RunUnit> Units = new List<RunUnit>();
        public List<Relic> Relics = new List<Relic>();
        public bool RelicPending;
    }

    [Serializable]
    public sealed class RunUnit
    {
        public int InstanceId;
        public string Id;
        public int Stars = 1;
        public bool Hero;
        public bool OnBench;
        public BoardRow Row;
        public int Column;
    }

    public sealed class CatalogUnit
    {
        public UnitDefinition Definition { get; }
        public int Cost { get; }
        public int Copies { get; }

        public CatalogUnit(UnitDefinition definition, int cost, int copies)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (cost < 1 || cost > 3) throw new ArgumentOutOfRangeException(nameof(cost));
            if (copies < 0) throw new ArgumentOutOfRangeException(nameof(copies));
            Cost = cost;
            Copies = copies;
        }
    }
}
