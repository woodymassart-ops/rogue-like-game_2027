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

        private void ResolveRoom(RunState state, MapColumn column, int door)
        {
            var room = column.Doors[door];
            if (room == RoomKind.Mystery)
                state.Events.Pending = DrawEvent(state, column);
            bool heal = room == RoomKind.Rest && state.Veil < VeilLimit(state.Threat);
            if (heal) state.Veil = Math.Min(VeilLimit(state.Threat), state.Veil + 2);
            foreach (var player in state.Players)
            {
                // Le mystère sans fiche disponible donne la relance de secours.
                player.FreeRoll = column.IsFork && (room == RoomKind.Combat || room == RoomKind.Mystery && state.Events.Pending == 0 ||
                    room == RoomKind.Rest && !heal);
                bool buy = room == RoomKind.Merchant && player.BuyAtMerchant && player.Lueurs >= MerchantPrice;
                player.BuyAtMerchant = false;
                if (!buy && room != RoomKind.Treasure) continue;
                if (player.Chest.Count >= ChestSize) continue;
                if (buy) player.Lueurs -= MerchantPrice;
                player.Chest.Add(NewItem(state, RoomItem(state.Seed, column.Round, door).Id));
            }
        }
    }
}
