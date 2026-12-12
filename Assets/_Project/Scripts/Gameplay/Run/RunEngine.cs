using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        public const int BenchSize = 6;
        private readonly Dictionary<string, CatalogUnit> _catalog;
        private readonly UnitDefinition _hero;

        public RunEngine(IEnumerable<CatalogUnit> catalog, UnitDefinition hero = null)
        {
            _catalog = catalog.ToDictionary(x => x.Definition.Id, StringComparer.Ordinal);
            _hero = hero;
            // Une somme de poids doit tenir dans NextInt.
            if (_catalog.Values.Sum(x => (long)x.Copies) > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(catalog));
        }

        public RunState Create(ulong seed, int playerCount = 1)
        {
            if (playerCount != 1 && playerCount != 2)
                throw new ArgumentOutOfRangeException(nameof(playerCount));
            var state = new RunState
            {
                Seed = seed,
                Players = new PlayerState[playerCount],
                Reserve = _catalog.Values.OrderBy(x => x.Definition.Id, StringComparer.Ordinal)
                    .Select(x => new Stock { Id = x.Definition.Id, Remaining = x.Copies }).ToArray()
            };
            for (int i = 0; i < playerCount; i++)
            {
                var player = new PlayerState();
                state.Players[i] = player;
                if (_hero != null)
                    player.Units.Add(new RunUnit
                    {
                        Id = _hero.Id, Hero = true, InstanceId = state.NextUnitId++, Column = i * 3
                    });
            }
            Prepare(state, 0);
            return state;
        }

        public static int Income(int round, int savings, int streak, int loot)
        {
            int basis = round == 1 || round >= 7 ? 6 : round <= 3 ? 4 : 5;
            int length = Math.Abs(streak);
            return basis + Math.Min(3, savings / 10) + Math.Min(3, loot)
                + (streak > 0 ? 1 : 0) + (length >= 4 ? 2 : length >= 2 ? 1 : 0);
        }

        private static Pcg32 Stream(RunState state, string key) =>
            new Pcg32(state.Seed, 0).Fork(FormattableString.Invariant($"{key}/round-{state.Round}"));

        private void Prepare(RunState state, int loot)
        {
            state.Phase = RunPhase.Preparation;
            state.ShopRandom = Stream(state, "shop").GetState();
            // Les deux étals rendent leurs offres avant le premier tirage.
            foreach (var player in state.Players)
            {
                Release(state, player);
                player.Ready = false;
                player.Lueurs += Income(state.Round, player.Lueurs, state.Streak, loot);
                if (state.Round > 1 && !player.Upgraded && player.Rank < 5)
                    player.UpgradeCost = Math.Max(1, player.UpgradeCost - 1);
                player.Upgraded = false;
            }
            foreach (var player in state.Players)
            {
                Fill(state, player);
                Array.Clear(player.Locked, 0, player.Locked.Length);
            }
        }

        private static void Release(RunState state, PlayerState player)
        {
            for (int i = 0; i < player.Offers.Length; i++)
            {
                if (player.Locked[i] || string.IsNullOrEmpty(player.Offers[i])) continue;
                state.Reserve.First(x => x.Id == player.Offers[i]).Remaining++;
                player.Offers[i] = "";
            }
        }

        private void Fill(RunState state, PlayerState player)
        {
            var rng = new Pcg32(state.ShopRandom);
            for (int i = 0; i < player.Offers.Length; i++)
                if (!player.Locked[i]) player.Offers[i] = Draw(state, player.Rank, rng);
            state.ShopRandom = rng.GetState();
        }

        private string Draw(RunState state, int rank, Pcg32 rng)
        {
            (int common, int uncommon) = rank switch
            {
                1 => (75, 25), 2 => (60, 35), 3 => (45, 40), 4 => (30, 45), _ => (20, 45)
            };
            int roll = rng.NextInt(100);
            int cost = roll < common ? 1 : roll < common + uncommon ? 2 : 3;
            for (; cost >= 1; cost--)
            {
                int total = 0;
                foreach (var stock in state.Reserve)
                    if (_catalog[stock.Id].Cost == cost) total += stock.Remaining;
                if (total == 0) continue;
                int index = rng.NextInt(total);
                foreach (var stock in state.Reserve)
                {
                    if (_catalog[stock.Id].Cost != cost) continue;
                    if (index < stock.Remaining)
                    {
                        stock.Remaining--;
                        return stock.Id;
                    }
                    index -= stock.Remaining;
                }
            }
            return "";
        }

        // Mutation sur succès uniquement. Les commandes refusées ne consomment aucun tirage.
        public CommandResult Apply(RunState state, Command command) =>
            new CommandResult(Execute(state, command));

        private string Execute(RunState state, Command c)
        {
            if (state == null || state.Phase != RunPhase.Preparation) return "Préparation fermée.";
            if (c == null || c.PlayerId < 0 || c.PlayerId >= state.Players.Length) return "Joueur inconnu.";
            var p = state.Players[c.PlayerId];
            if (p.Ready) return "Joueur déjà prêt.";
            var ally = state.Players.Length == 2 ? state.Players[1 - c.PlayerId] : null;
            var unit = p.Units.Find(x => x.InstanceId == c.UnitId);
            switch (c.Kind)
            {
                case CommandKind.BuyUnit:
                case CommandKind.ToggleLock:
                    if (c.Slot < 0 || c.Slot >= p.Offers.Length || string.IsNullOrEmpty(p.Offers[c.Slot]))
                        return "Offre indisponible.";
                    if (c.Kind == CommandKind.ToggleLock)
                    {
                        p.Locked[c.Slot] = !p.Locked[c.Slot];
                        break;
                    }
                    string id = p.Offers[c.Slot];
                    int cost = _catalog[id].Cost;
                    if (p.Lueurs < cost) return "Lueurs insuffisantes.";
                    if (!Receive(p, new RunUnit { Id = id, InstanceId = state.NextUnitId }))
                        return "Banc plein.";
                    state.NextUnitId++;
                    p.Lueurs -= cost;
                    p.Offers[c.Slot] = "";
                    p.Locked[c.Slot] = false;
                    break;
                case CommandKind.SellUnit:
                    if (unit == null || unit.Hero) return "Vente impossible.";
                    int price = _catalog[unit.Id].Cost;
                    p.Lueurs += unit.Stars == 1 ? Math.Max(1, price - 1) : price * (unit.Stars == 2 ? 2 : 6);
                    state.Reserve.First(x => x.Id == unit.Id).Remaining += unit.Stars == 1 ? 1 : unit.Stars == 2 ? 3 : 9;
                    p.Units.Remove(unit);
                    break;
                case CommandKind.Reroll:
                    if (p.Lueurs < 1) return "Lueurs insuffisantes.";
                    if (p.Locked.All(x => x)) return "Toutes les offres sont verrouillées.";
                    p.Lueurs--;
                    Release(state, p);
                    Fill(state, p);
                    break;
                case CommandKind.LevelUpOutpost:
                    if (p.Rank >= 5) return "Rang maximal atteint.";
                    if (p.Lueurs < p.UpgradeCost) return "Lueurs insuffisantes.";
                    p.Lueurs -= p.UpgradeCost;
                    p.Upgraded = true;
                    p.Rank++;
                    p.UpgradeCost = p.Rank switch { 2 => 7, 3 => 8, 4 => 10, _ => 0 };
                    break;
                case CommandKind.PlaceUnit:
                case CommandKind.MoveUnit:
                    return Move(p, unit, c, state.Players.Length);
                case CommandKind.GiveLueurs:
                case CommandKind.GiveUnit:
                    if (ally == null || ally.Ready) return "Allié indisponible.";
                    if (c.Kind == CommandKind.GiveLueurs)
                    {
                        if (c.Amount <= 0 || c.Amount > p.Lueurs) return "Montant invalide.";
                        p.Lueurs -= c.Amount;
                        ally.Lueurs += c.Amount;
                        break;
                    }
                    if (unit == null || !unit.OnBench) return "Le relais exige une unité du banc.";
                    if (!Receive(ally, unit)) return "Banc allié plein.";
                    p.Units.Remove(unit);
                    break;
                case CommandKind.ChooseRelic:
                    if (!p.RelicPending || c.Slot < 0 || c.Slot > 2) return "Relique indisponible.";
                    p.Relics.Add((Relic)c.Slot);
                    p.RelicPending = false;
                    break;
                case CommandKind.Ready:
                    if (p.RelicPending) return "Choisissez une relique.";
                    if (!p.Units.Any(x => !x.OnBench)) return "Plateau vide.";
                    p.Ready = true;
                    if (state.Players.All(x => x.Ready)) state.Phase = RunPhase.Combat;
                    break;
                default:
                    return "Commande inconnue.";
            }
            return null;
        }
    }
}
