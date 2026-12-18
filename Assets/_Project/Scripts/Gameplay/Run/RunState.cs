using System;
using System.Linq;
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
        PlaceUnit, MoveUnit, GiveLueurs, GiveUnit, Ready, ChooseRelic, Unready, EquipRelic, ChooseAwakening,
        EquipItem, UnequipItem, MoveItem, DiscardItem, GiveItem, ChooseLoot, ChooseDoor, RequestCopy, AcceptRelay, DeclineRelay, ToggleMerchant, ResolveMystery, ChoosePact, ObserveMystery, ChooseExpeditionRelic, BuyMerchantSlot, HoldUltimate,
        VoteMystery
    }

    // Indices à partir de zéro. Les colonnes du plateau sont globales.
    [Serializable]
    public sealed class Command
    {
        // Première action modifiable (1 = avant le premier tour), dans cette tentative.
        public int FromAction, Attempt;
        public bool CancelHold;
        public static Command Hold(int seat, RunState state, int fromAction) =>
            new Command { Kind = CommandKind.HoldUltimate, PlayerId = seat, Round = state.Round,
                Attempt = state.Attempt, FromAction = fromAction };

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

        public int ItemId;
        private static Command Item(CommandKind kind, int player, int round, int item, int unit = 0, int slot = -1) =>
            new Command { Kind = kind, PlayerId = player, Round = round, ItemId = item, UnitId = unit, Slot = slot };
        public static Command EquipItem(int player, int round, int item, int unit, ItemSlot? slot = null) =>
            Item(CommandKind.EquipItem, player, round, item, unit, slot.HasValue ? (int)slot.Value : -1);
        public static Command MoveItem(int player, int round, int item, int unit) =>
            Item(CommandKind.MoveItem, player, round, item, unit);
        public static Command UnequipItem(int player, int round, int item) =>
            Item(CommandKind.UnequipItem, player, round, item);
        public static Command DiscardItem(int player, int round, int item) =>
            Item(CommandKind.DiscardItem, player, round, item);
        public static Command GiveItem(int player, int round, int item) =>
            Item(CommandKind.GiveItem, player, round, item);
        public static Command ChooseLoot(int player, int round, int slot) =>
            Item(CommandKind.ChooseLoot, player, round, 0, slot: slot);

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
        public static Command RequestCopy(int player, int round, string id) =>
            new Command { Kind = CommandKind.RequestCopy, PlayerId = player, Round = round, ExpectedUnitId = id };
        public static Command ReplyRelay(int player, int round, int unitId, bool accept) =>
            new Command { Kind = accept ? CommandKind.AcceptRelay : CommandKind.DeclineRelay,
                PlayerId = player, Round = round, UnitId = unitId };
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
        public static Command ToggleMerchant(int player, int round) =>
            new Command { Kind = CommandKind.ToggleMerchant, PlayerId = player, Round = round };
        public static Command BuyMerchantSlot(int player, int round, int slot) =>
            new Command { Kind = CommandKind.BuyMerchantSlot, PlayerId = player, Round = round, Slot = slot };

        // Les deux décisions locales sont validées ensemble avant le moindre débit.
        public int[] Gifts, Targets, Donations;
        public static Command Observe(int player, int round) =>
            new Command { Kind = CommandKind.ObserveMystery, PlayerId = player, Round = round };
        public static Command Vote(int player, RunState state, int choice, bool veto = false,
            int gift = 0, int target = 0, int donation = 0) =>
            new Command { Kind = CommandKind.VoteMystery, PlayerId = player, Round = state.Round,
                Encounter = state.Events.Pending, Slot = choice, Amount = veto ? 1 : 0,
                UnitId = gift, Column = target, ItemId = donation };
        public int Encounter;
        public static Command Mystery(int round, int first = 0, int second = 0, int vetoMask = 0,
            int[] gifts = null, int[] targets = null, int[] donations = null) =>
            new Command { Kind = CommandKind.ResolveMystery, Round = round, Slot = first, Column = second, Amount = vetoMask,
                Gifts = gifts, Targets = targets, Donations = donations };

        public static Command ChooseDoor(int player, int round, int index, bool veto = false) =>
            new Command { Kind = CommandKind.ChooseDoor, Amount = veto ? 1 : 0, PlayerId = player, Round = round, Slot = index };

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
        EmptyBoard, UnknownCommand, Unit, Bench, Board, Capacity, Version, Catalog, InvalidState, Awakening, PendingAwakening, ChestFull, Item, ItemSlot,
        // Coop en ligne (#106) : la commande est partie chez l'hôte, qui la numérote ; son résultat arrivera avec l'écho.
        Pending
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

        /// <summary>Commande transmise à l'hôte en coop en ligne : ni réussie ni refusée pour l'instant.</summary>
        public static CommandResult Pending() => new CommandResult(CommandError.Pending, "En attente de l’hôte…");
    }

    [Serializable]
    public sealed class RunState
    {
        // Isoler aussi la Malle et la projection de l’écran de relique pendant un survol.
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

        public MysteryState Events = new MysteryState();
        public RivalState Rival;
        public int CurrentRoom => string.IsNullOrEmpty(Route) ? 0 : Route[Route.Length - 1] - '0';
        public string Route = ""; // Une position par round entré, y compris les colonnes fixes.
        public RunTicket Ticket => new RunTicket(Seed, Version, CatalogFingerprint, Players.Length, Rival?.Level ?? -1);
        public ulong Seed;
        public int RevealFamily, RevealWins, RevealInterest;
        public int LastFamily, FamilyWins, ReservedFamily;
        public int Threat;
        public int RelicPool;
        public int EngineItemPool;
        public bool Discovery;
        public int ChallengeMode; // 0 historique, 1 traits, 2 traits et pactes
        public Counter[] Counters = Array.Empty<Counter>();
        public int Version;
        public string CatalogFingerprint;
        public EnemyWeight[] EnemyWeights = Array.Empty<EnemyWeight>();
        public int Round = 1;
        public int HeroXp;
        public const int LevelCost = 4;
        public const int MaxHeroXp = 4 * LevelCost;
        public int HeroLevel => 1 + HeroXp / LevelCost;
        public int Attempt;
        public string DefeatCause;
        public int StarsVariant, RetryVariant;
        // E1/E3 : fusion courte. E2/E3 : tirage pondéré. Zéro conserve les anciennes sauvegardes.
        public bool WeightedShop => StarsVariant >= 2;
        public bool PairStars => (StarsVariant & 1) != 0;
        public bool Compensation => Attempt > 0 && (RetryVariant & 1) != 0;
        public int CompensationLights => !Compensation ? 0 : Attempt == 1 ? 4 : 6;
        public int Determination => RetryVariant >= 2 ? Math.Min(Attempt, 3) * 8 : 0;
        public string Variant => $"E{StarsVariant}R{RetryVariant}";
        public int MiniBossWins, BossWins, EliteWins;
        public RunHistory History = new RunHistory();
        public int Veil = 20;
        public int Streak; // positif après victoire, négatif après défaite
        public RunPhase Phase;
        public int NextItemId = 1;
        public List<string> ClaimedRelics = new List<string>();
        public int NextUnitId = 1;
        public PlayerState[] Players;
        // Absence du champ en v14 historique : catalogue intégral et ancienne boutique.
        public string[] Roster;
        public Oath[] Oaths;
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
        public int HoldFrom; // 0 = automatique, sinon ordre unique du combat en cours
        public CampKit Camp;
        public HeroTree Tree;
        internal PlayerState CopyBoard()
        {
            var copy = (PlayerState)MemberwiseClone();
            copy.Relics = new List<Relic>(Relics);
            copy.Chest = new List<ItemInstance>(Chest);
            copy.Loot = new List<string>(Loot);
            copy.QueuedLoot = new List<string>(QueuedLoot);
            copy.MerchantOffers = (string[])MerchantOffers.Clone();
            copy.MerchantPrices = (int[])MerchantPrices.Clone();
            copy.Units = Units.ConvertAll(unit => unit.Copy());
            return copy;
        }

        public List<ItemInstance> Chest = new List<ItemInstance>();
        public List<string> Loot = new List<string>();
        public List<string> QueuedLoot = new List<string>();
        public string[] MerchantOffers = Array.Empty<string>();
        public int[] MerchantPrices = Array.Empty<int>();
        public int MerchantRelicAct, BoardRelicAct;
        public IEnumerable<ItemInstance> Inventory => Chest.Concat(Units.SelectMany(u => u.Items));
        public RngState ShopRandom;
        public int RelicBearerId; // 0 = relique du prototype non équipée
        public int Lueurs;
        public int Rank = 1;
        public int UpgradeCost = 5;
        public bool Upgraded;
        public bool Ready;
        public string RequestedCopy;
        public bool FreeRoll, BuyAtMerchant;
        public bool OathRoll;
        public int BonusFreeRolls, BellRolls, BellSales, BellAttack, BellHealth;
        public bool RelayUsed;
        public int OfferedUnitId;
        public List<Pact> Pacts = new List<Pact>();
        public List<ExpeditionRelic> ExpeditionRelics = new List<ExpeditionRelic>();
        public ExpeditionRelic[] RelicChoices = Array.Empty<ExpeditionRelic>();
        public int RerollPrice => FreeRoll || OathRoll || BonusFreeRolls > 0 ? 0 : Lueurs >= 20 && ExpeditionRelics.Contains(ExpeditionRelic.CollectorPurse) ? 2 : 1;
        public Pact[] Choices = Array.Empty<Pact>();
        public string FirstPurchase = "";
        public int Debt, PactVote; // 0 en attente, sinon indice + 1
        /// <summary>Offres de l'étal : 6 depuis le lot D (#104), pour que le roster agrandi reste atteignable.</summary>
        public const int ShopSlots = 6;
        public string[] Offers = new string[ShopSlots]; // chaîne vide si indisponible
        public bool[] Locked = new bool[ShopSlots];
        public List<RunUnit> Units = new List<RunUnit>();
        public List<Relic> Relics = new List<Relic>();
        public bool RelicPending;
    }

    [Serializable]
    public sealed class RunUnit
    {
        public List<ItemInstance> Items = new List<ItemInstance>(2);
        public ItemInstance Equipped(ItemSlot slot) => Items.Find(x => x.Definition.Slot == slot);

        internal RunUnit Copy()
        {
            var copy = (RunUnit)MemberwiseClone();
            copy.Items = new List<ItemInstance>(Items);
            return copy;
        }

        public int InstanceId;
        public string Id;
        public int Stars = 1;
        public int GrantedCopies; // Copies offertes par rencontre ou fusion assistée, hors réserve.
        public int Awakening; // 0 sans choix, 1 et 2 pour les cartes de gauche et de droite (RunEngine.AwakeningOptions)
        public bool PendingAwakening; // fusion faite, Éveil à choisir (ChooseAwakening) avant Prêt
        public bool Hero;
        public bool Returned;
        public bool OnBench;
        public BoardRow Row;
        public int Column;
    }

    public sealed class CatalogUnit
    {
        public UnitDefinition Definition { get; }
        public int Cost { get; }
        public int Copies { get; }

        /// <summary>Les deux Éveils proposés à la fusion ★★★ (Offensif ou Défensif) ; vide si l'unité n'en a pas.</summary>
        public IReadOnlyList<AwakeningDefinition> Awakenings { get; }

        /// <summary>L'Ultime transcendée, appliquée à ★★★ ; null si aucune.</summary>
        public AwakeningDefinition Transcendence { get; }

        public CatalogUnit(UnitDefinition definition, int cost, int copies,
            IReadOnlyList<AwakeningDefinition> awakenings = null, AwakeningDefinition transcendence = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (cost < 1 || cost > 5) throw new ArgumentOutOfRangeException(nameof(cost));
            if (copies < 0) throw new ArgumentOutOfRangeException(nameof(copies));
            var options = new List<AwakeningDefinition>(awakenings ?? Array.Empty<AwakeningDefinition>());
            if (options.Count != 0 && options.Count != 2)
                throw new ArgumentException("Une unité propose deux Éveils ou aucun.", nameof(awakenings));
            if (options.Exists(x => x == null || x.Slot == SkillSlot.Ultimate))
                throw new ArgumentException("Un Éveil modifie l'Attaque ou le Spécial.", nameof(awakenings));
            if (transcendence != null && transcendence.Slot != SkillSlot.Ultimate)
                throw new ArgumentException("L'Ultime transcendée modifie l'Ultime.", nameof(transcendence));
            Cost = cost;
            Copies = copies;
            Awakenings = options.AsReadOnly();
            Transcendence = transcendence;
        }
    }
}
