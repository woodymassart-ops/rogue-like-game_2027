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
        PlaceUnit, MoveUnit, GiveLueurs, GiveUnit, Ready, ChooseRelic, Unready, EquipRelic, ChooseAwakening
    }

    // Indices à partir de zéro. Les colonnes du plateau sont globales.
    [Serializable]
    public sealed class Command
    {
        public int Round;
        public string ExpectedUnitId;
        public CommandKind Kind;
        public int PlayerId;
        public int Slot; // offre, choix de relique ou choix d'Éveil (0 ou 1)
        public int UnitId; // instance dans la run
        public int Amount;
        public bool ToBench;
        public BoardRow Row;
        public int Column; // indice du banc si ToBench

        public static Command Buy(int playerId, int round, int slot, string expectedUnitId) =>
            new Command { Kind = CommandKind.BuyUnit, PlayerId = playerId, Round = round, Slot = slot, ExpectedUnitId = expectedUnitId };
        public static Command Sell(int playerId, int round, int unitId) =>
            new Command { Kind = CommandKind.SellUnit, PlayerId = playerId, Round = round, UnitId = unitId };
        public static Command Move(int playerId, int round, int unitId, int column, BoardRow row = BoardRow.Front, bool toBench = false) =>
            new Command { Kind = CommandKind.MoveUnit, PlayerId = playerId, Round = round, UnitId = unitId, Column = column, Row = row, ToBench = toBench };
        public static Command Place(int playerId, int round, int unitId, int column, BoardRow row = BoardRow.Front) =>
            new Command { Kind = CommandKind.PlaceUnit, PlayerId = playerId, Round = round, UnitId = unitId, Column = column, Row = row };
        public static Command ToggleLock(int playerId, int round, int slot) =>
            new Command { Kind = CommandKind.ToggleLock, PlayerId = playerId, Round = round, Slot = slot };
        public static Command GiveUnit(int playerId, int round, int unitId) =>
            new Command { Kind = CommandKind.GiveUnit, PlayerId = playerId, Round = round, UnitId = unitId };
        public static Command GiveLueurs(int playerId, int round, int amount) =>
            new Command { Kind = CommandKind.GiveLueurs, PlayerId = playerId, Round = round, Amount = amount };
        public static Command ChooseRelic(int playerId, int round, Relic relic) =>
            new Command { Kind = CommandKind.ChooseRelic, PlayerId = playerId, Round = round, Slot = (int)relic };
        public static Command EquipRelic(int playerId, int round, int unitId) =>
            new Command { Kind = CommandKind.EquipRelic, PlayerId = playerId, Round = round, UnitId = unitId };
        public static Command ChooseAwakening(int playerId, int round, int unitId, int slot) =>
            new Command { Kind = CommandKind.ChooseAwakening, PlayerId = playerId, Round = round, UnitId = unitId, Slot = slot };
        public static Command Ready(int playerId, int round) =>
            new Command { Kind = CommandKind.Ready, PlayerId = playerId, Round = round };
        public static Command Unready(int playerId, int round) =>
            new Command { Kind = CommandKind.Unready, PlayerId = playerId, Round = round };
        public static Command Reroll(int playerId, int round) =>
            new Command { Kind = CommandKind.Reroll, PlayerId = playerId, Round = round };
        public static Command LevelUpOutpost(int playerId, int round) =>
            new Command { Kind = CommandKind.LevelUpOutpost, PlayerId = playerId, Round = round };
    }

    public enum CommandError
    {
        None, Phase, Player, Round, AlreadyReady, NotReady, Offer, OfferChanged, Funds,
        BenchFull, Sale, AllLocked, MaxRank, Ally, Amount, Transfer, Relic, PendingRelic,
        EmptyBoard, UnknownCommand, Unit, Bench, Board, Capacity, Version, Catalog, InvalidState, Awakening, PendingAwakening
    }

    public readonly struct Fusion
    {
        public int InstanceId { get; }
        public int Stars { get; }
        internal Fusion(RunUnit survivor)
        {
            InstanceId = survivor.InstanceId;
            Stars = survivor.Stars;
        }
    }

    public readonly struct CommandResult
    {
        public bool Success { get; }
        public string Error { get; }
        public CommandError Code { get; }
        public IReadOnlyList<int> CreatedInstanceIds { get; }
        public IReadOnlyList<Fusion> Fusions { get; }

        internal CommandResult(CommandError code, string error, int created = 0, List<Fusion> fusions = null)
        {
            Code = code;
            Success = code == CommandError.None;
            CreatedInstanceIds = created == 0 ? Array.Empty<int>() : new[] { created };
            Fusions = fusions == null ? Array.Empty<Fusion>() : fusions;
            Error = error;
        }
    }

    [Serializable]
    public sealed class RunState
    {
        // Seuls les placements et EnemyWeights sont écrits lors d'une prévision.
        internal RunState ForForecast(Command move)
        {
            var copy = (RunState)MemberwiseClone();
            if (move != null && move.PlayerId >= 0 && move.PlayerId < Players.Length)
            {
                copy.Players = (PlayerState[])Players.Clone();
                copy.Players[move.PlayerId] = Players[move.PlayerId].CopyBoard();
            }
            return copy;
        }

        public ulong Seed;
        public int Version;
        public string CatalogFingerprint;
        public EnemyWeight[] EnemyWeights = Array.Empty<EnemyWeight>();
        public int Round = 1;
        public int Veil = 20;
        public int Streak; // positif après victoire, négatif après défaite
        public RunPhase Phase;
        public int NextUnitId = 1;
        public PlayerState[] Players;
        public Stock[] Reserve;
    }

    [Serializable]
    public struct EnemyWeight
    {
        public BoardRow Row;
        public int Column;
        public int Weight;
        public bool GrantsLoot;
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
        internal PlayerState CopyBoard()
        {
            var copy = (PlayerState)MemberwiseClone();
            copy.Units = Units.ConvertAll(unit => unit.Copy());
            return copy;
        }

        public RngState ShopRandom;
        public int RelicBearerId; // 0 = relique du prototype non équipée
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
        internal RunUnit Copy() => (RunUnit)MemberwiseClone();

        public int InstanceId;
        public string Id;
        public int Stars = 1;
        public int Awakening; // 0 sans choix, 1 et 2 pour les cartes de gauche et de droite (RunEngine.AwakeningOptions)
        public bool PendingAwakening; // fusion faite, Éveil à choisir (ChooseAwakening) avant Prêt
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

        /// <summary>Les deux Éveils proposés à la fusion ★★ (Offensif ou Défensif) ; vide si l'unité n'en a pas.</summary>
        public IReadOnlyList<AwakeningDefinition> Awakenings { get; }

        /// <summary>L'Ultime transcendée, appliquée à ★★★ ; null si aucune.</summary>
        public AwakeningDefinition Transcendence { get; }

        public CatalogUnit(UnitDefinition definition, int cost, int copies,
            IReadOnlyList<AwakeningDefinition> awakenings = null, AwakeningDefinition transcendence = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (cost < 1 || cost > 3) throw new ArgumentOutOfRangeException(nameof(cost));
            if (copies < 0) throw new ArgumentOutOfRangeException(nameof(copies));
            var options = new List<AwakeningDefinition>(awakenings ?? Array.Empty<AwakeningDefinition>());
            if (options.Count != 0 && options.Count != 2)
                throw new ArgumentException("Une unité propose deux Éveils ou aucun.", nameof(awakenings));
            if (options.Exists(x => x == null || x.Slot == SkillSlot.Ultimate))
                throw new ArgumentException("Un Éveil modifie l'Offensif ou le Défensif.", nameof(awakenings));
            if (transcendence != null && transcendence.Slot != SkillSlot.Ultimate)
                throw new ArgumentException("L'Ultime transcendée modifie l'Ultime.", nameof(transcendence));
            Cost = cost;
            Copies = copies;
            Awakenings = options.AsReadOnly();
            Transcendence = transcendence;
        }
    }
}
