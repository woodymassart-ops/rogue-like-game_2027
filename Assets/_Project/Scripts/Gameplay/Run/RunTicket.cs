using System;
using System.Linq;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    // Le catalogue inclut les héros et le kit initial fixe. Le billet se déduit de la sauvegarde.
    public readonly struct RunTicket
    {
        public readonly ulong Seed;
        public readonly int Version, Players, Difficulty;
        public readonly string Catalog;

        public RunTicket(ulong seed, int version, string catalog, int players, int difficulty)
        {
            Seed = seed;
            Version = version;
            Catalog = catalog;
            Players = players;
            Difficulty = difficulty;
        }

        public override string ToString() => FormattableString.Invariant(
            $"v{Version}/{Seed}/{(Players == 1 ? "solo" : "duo")}/{Difficulty}/{Catalog}");

        // Accepte uniquement un billet compatible avec la configuration du départ courant.
        public bool TryReadSeed(string input, out ulong seed)
        {
            seed = 0;
            var parts = input?.Trim().Split(new[] { '/' }, 5);
            if (parts?.Length != 5 || !ulong.TryParse(parts[1], out ulong candidate)) return false;
            if (new RunTicket(candidate, Version, Catalog, Players, Difficulty).ToString() != input.Trim())
                return false;
            seed = candidate;
            return true;
        }

        public static ulong DailySeed(DateTimeOffset date, int players = 1)
        {
            if (players != 1 && players != 2) throw new ArgumentOutOfRangeException(nameof(players));
            var utc = date.UtcDateTime;
            ulong day = (ulong)(utc.Year * 10000 + utc.Month * 100 + utc.Day);
            var rng = new Pcg32(day, (ulong)(RunEngine.CurrentVersion * 10 + players));
            return ((ulong)rng.NextUInt() << 32) | rng.NextUInt();
        }
    }

    public sealed partial class RunEngine
    {
        private ManorMap _map;
        public ManorMap Map(ulong seed) =>
            _map?.Seed == seed ? _map : _map = ManorMap.Generate(seed);

        public const int MerchantPrice = 2;
        private static readonly string[] Commons = ManorItems.All.Where(i => i.Rarity == ItemRarity.Common)
            .Select(i => i.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();

        public ItemDefinition RoomItem(ulong seed, int round, int door)
        {
            var rng = new Pcg32(seed, 0).Fork(FormattableString.Invariant($"room/{round}/{door}"));
            return ItemById(Commons[rng.NextInt(Commons.Length)]);
        }

        private void ResolveRoom(RunState state, MapColumn column, int door, bool carryRoll)
        {
            var room = column.Doors[door];
            if (room == RoomKind.Mystery)
                state.Events.Pending = DrawEvent(state, column);
            bool heal = room == RoomKind.Rest && state.Veil < VeilLimit(state.Threat);
            if (heal) state.Veil = Math.Min(VeilLimit(state.Threat), state.Veil + 2);
            foreach (var player in state.Players)
            {
                // Le mystère sans fiche disponible donne la relance de secours.
                // #157 : Foyer béni (Chapelle) accorde aussi une relance gratuite en salle Repos.
                player.FreeRoll = (carryRoll && player.FreeRoll) ||
                    (room == RoomKind.Rest && player.Tree.HasDomain(CampChoice.Guard)) ||
                    (column.IsFork && (room == RoomKind.Combat || room == RoomKind.Mystery && state.Events.Pending == 0 ||
                    room == RoomKind.Rest && !heal));
                if (state.RelicPool == 0)
                {
                    bool buy = room == RoomKind.Merchant && player.BuyAtMerchant && player.Lueurs >= MerchantPrice;
                    player.BuyAtMerchant = false;
                    if (!buy && room != RoomKind.Treasure) continue;
                    if (player.Chest.Count >= ChestSize) continue;
                    if (buy) player.Lueurs -= MerchantPrice;
                    player.Chest.Add(NewItem(state, RoomItem(state.Seed, column.Round, door).Id));
                }
                else
                {
                    player.BuyAtMerchant = false;
                }
            }
            if (state.RelicPool > 0)
            {
                if (room == RoomKind.Treasure) OpenTreasureRoom(state, column, door);
                else if (room == RoomKind.Merchant) OpenMerchantRoom(state, column, door);
            }
        }

        private void OpenTreasureRoom(RunState state, MapColumn column, int door)
        {
            var rng = new Pcg32(state.Seed, 0).Fork(FormattableString.Invariant($"treasure/{column.Round}/{door}"));
            var usedItems = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var availableRelics = AvailableRelics(state);
            rng.Shuffle(availableRelics);
            var commons = Commons.ToList();
            rng.Shuffle(commons);

            for (int seat = 0; seat < state.Players.Length; seat++)
            {
                var p = state.Players[seat];
                var ce = UnlockedEngines(state, ItemRarity.CommonEngine, p, usedItems);
                var re = UnlockedEngines(state, ItemRarity.RareEngine, p, usedItems);
                rng.Shuffle(ce);
                rng.Shuffle(re);
                var offers = new System.Collections.Generic.List<string>(3);
                void Add(string id) { if (id != null && offers.Count < 3) offers.Add(id); }

                if (column.Act == 0)
                {
                    // Acte 1 : 2 Communs moteurs + 1 Rare moteur (repli Commun si pool restreint).
                    Add(PickNext(ce, commons, null, usedItems));
                    Add(PickNext(ce, commons, null, usedItems));
                    Add(PickNext(re, ce, commons, usedItems));
                }
                else
                {
                    // Actes 2–3 : 1 Commun moteur + 1 Rare moteur + 1 Relique d'expédition.
                    Add(PickNext(ce, commons, null, usedItems));
                    Add(PickNext(re, ce, commons, usedItems));
                    if (availableRelics.Count > 0)
                    {
                        var r = availableRelics[0];
                        availableRelics.RemoveAt(0);
                        Add(RelicOfferId(r));
                    }
                    else Add(PickNext(re, ce, commons, usedItems));
                }
                while (offers.Count < 3)
                {
                    string fallback = Commons.FirstOrDefault(id => !offers.Contains(id));
                    if (fallback == null) break;
                    offers.Add(fallback);
                }
                if (p.Loot.Count == 0) p.Loot.AddRange(offers);
                else { p.QueuedLoot.Clear(); p.QueuedLoot.AddRange(offers); }
            }
        }

        private void OpenMerchantRoom(RunState state, MapColumn column, int door)
        {
            var rng = new Pcg32(state.Seed, 0).Fork(FormattableString.Invariant($"merchant/{column.Round}/{door}"));
            var usedItems = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var availableRelics = AvailableRelics(state);
            rng.Shuffle(availableRelics);
            var commons = Commons.ToList();
            rng.Shuffle(commons);
            int act = column.Act + 1;

            for (int seat = 0; seat < state.Players.Length; seat++)
            {
                var p = state.Players[seat];
                var ce = UnlockedEngines(state, ItemRarity.CommonEngine, p, usedItems);
                var re = UnlockedEngines(state, ItemRarity.RareEngine, p, usedItems);
                rng.Shuffle(ce);
                rng.Shuffle(re);
                var offers = new string[3];
                var prices = new int[3];

                int discount = p.Tree.HasDomain(CampChoice.Spur) ? 1 : 0;
                int PriceOf(string id) => TryParseRelicOffer(id, out _) ? MerchantRelicPrice :
                    Math.Max(1, (ManorItems.Find(id)?.Rarity switch
                    {
                        ItemRarity.RareEngine => MerchantRareEnginePrice,
                        ItemRarity.CommonEngine => MerchantCommonEnginePrice,
                        _ => MerchantPrice
                    }) - discount);

                // Offre 0 : 1 Commun moteur (4 lueurs)
                offers[0] = PickNext(ce, commons, null, usedItems) ?? Commons[0];
                prices[0] = PriceOf(offers[0]);

                // Offre 1 : 1 Rare moteur (7 lueurs)
                offers[1] = PickNext(re, ce, commons, usedItems) ?? Commons[1];
                prices[1] = PriceOf(offers[1]);

                // Offre 2 : 1 Relique d'expédition (12 lueurs, max 1 achetée par acte), sinon repli Rare/Commun moteur
                var banner = BannerOffer(state, act, rng.Fork(seat == 0 ? "banner/0" : "banner/1"));
                if (p.MerchantRelicAct != act && banner.HasValue)
                {
                    offers[2] = RelicOfferId(banner.Value);
                    prices[2] = MerchantRelicPrice;
                }
                else if (p.MerchantRelicAct != act && availableRelics.Count > 0)
                {
                    var r = availableRelics[0];
                    availableRelics.RemoveAt(0);
                    offers[2] = RelicOfferId(r);
                    prices[2] = MerchantRelicPrice;
                }
                else
                {
                    offers[2] = PickNext(re, ce, commons, usedItems) ?? Commons[2];
                    prices[2] = PriceOf(offers[2]);
                }

                p.MerchantOffers = offers;
                p.MerchantPrices = prices;
            }
        }

        private CommandResult BuyMerchantSlot(RunState state, PlayerState p, int slot)
        {
            if (p.MerchantOffers == null || slot < 0 || slot >= p.MerchantOffers.Length ||
                string.IsNullOrEmpty(p.MerchantOffers[slot]))
                return new CommandResult(CommandError.Offer, "Offre du marchand indisponible.");
            int price = p.MerchantPrices[slot];
            if (p.Lueurs < price) return new CommandResult(CommandError.Funds, "Lueurs insuffisantes.");
            string offer = p.MerchantOffers[slot];
            if (TryParseRelicOffer(offer, out var relic))
            {
                int act = Plan[state.Round].Act;
                if (p.MerchantRelicAct == act)
                    return new CommandResult(CommandError.Relic, "Déjà une relique achetée cet acte.");
                if (!Eligible(state, relic) || Banner(relic) && state.Players.Any(x => x.BoardRelicAct == act) || state.Players.Any(x => x.ExpeditionRelics.Contains(relic)))
                    return new CommandResult(CommandError.Relic, "Relique déjà obtenue.");
                p.Lueurs -= price;
                p.ExpeditionRelics.Add(relic);
                p.MerchantRelicAct = act;
                if (Banner(relic)) p.BoardRelicAct = act;
                p.MerchantOffers[slot] = "";
                return Success();
            }
            if (p.Chest.Count >= ChestSize) return FullChest();
            var def = ManorItems.Find(offer);
            if (def == null) return MissingItem();
            p.Lueurs -= price;
            p.Chest.Add(NewItem(state, def.Id));
            p.MerchantOffers[slot] = "";
            SyncRelics(p);
            return Success();
        }
    }
}
