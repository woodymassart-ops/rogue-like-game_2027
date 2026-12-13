using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        public const int ChestSize = 6;
        private static CommandResult FullChest() => new CommandResult(CommandError.ChestFull, "Malle pleine.");
        private static CommandResult MissingItem() => new CommandResult(CommandError.Item, "Objet indisponible.");
        private static ItemInstance NewItem(RunState state, string id) =>
            new ItemInstance { InstanceId = state.NextItemId++, Id = id };

        // Projection de compatibilité pour l'écran solo et les commandes v2.
        private static void SyncRelics(PlayerState player)
        {
            player.Relics.Clear();
            player.RelicBearerId = 0;
            for (int i = 0; i < 3; i++)
            {
                string id = ManorItems.All[i].Id;
                if (!player.Inventory.Any(x => x.Id == id)) continue;
                if (player.Relics.Count == 0)
                    player.RelicBearerId = player.Units.Find(u => u.Items.Exists(x => x.Id == id))?.InstanceId ?? 0;
                player.Relics.Add((Relic)i);
            }
        }

        private static CommandResult TransferItem(PlayerState p, PlayerState ally, Command command)
        {
            int id = command.ItemId;
            var source = p.Units.Find(u => u.Items.Exists(x => x.InstanceId == id));
            var origin = source?.Items ?? p.Chest;
            var item = origin.Find(x => x.InstanceId == id);
            if (item == null) return MissingItem();
            switch (command.Kind)
            {
                case CommandKind.GiveItem:
                    if (ally == null || ally.Ready) return new CommandResult(CommandError.Ally, "Allié indisponible.");
                    if (source != null) return MissingItem();
                    if (ally.Chest.Count >= ChestSize) return FullChest();
                    ally.Chest.Add(item);
                    origin.Remove(item);
                    break;
                case CommandKind.DiscardItem:
                    if (source != null || item.Definition.Rarity == ItemRarity.Starter) return MissingItem();
                    origin.Remove(item);
                    break;
                default:
                    if (command.Kind == CommandKind.EquipItem && (source != null || command.UnitId == 0) ||
                        command.Kind == CommandKind.UnequipItem && (source == null || command.UnitId != 0))
                        return MissingItem();
                    if (command.Slot != -1 && command.Slot != (int)item.Definition.Slot)
                        return new CommandResult(CommandError.ItemSlot, "Emplacement incompatible.");
                    var target = p.Units.Find(u => u.InstanceId == command.UnitId);
                    if (command.UnitId != 0 && target == null)
                        return new CommandResult(CommandError.Unit, "Porteur inconnu.");
                    if (target == source) return MissingItem();
                    var old = target?.Equipped(item.Definition.Slot);
                    if (old?.Id == item.Id) return MissingItem();
                    if (source != null && (target == null || old != null) && p.Chest.Count >= ChestSize)
                        return FullChest();
                    origin.Remove(item);
                    if (old != null)
                    {
                        target.Items.Remove(old);
                        p.Chest.Add(old);
                    }
                    (target?.Items ?? p.Chest).Add(item);
                    break;
            }
            SyncRelics(p);
            if (ally != null && command.Kind == CommandKind.GiveItem) SyncRelics(ally);
            return Success();
        }

        // Flux indépendant des étals. Un round marqué par bloc, puis élite et gardien du Manoir.
        public IReadOnlyList<ItemDefinition> PreviewLoot(RunState state, int playerId)
        {
            int round = state.Round;
            var line = Plan[round];
            if (line.Loot == LootKind.Window)
            {
                var schedule = new Pcg32(state.Seed, 0).Fork("manor/loot");
                int size = Plan.Rounds.Count(x => x.Window == line.Window);
                int marked = line.Window + schedule.Fork(FormattableString.Invariant($"block-{line.Window}")).NextInt(size);
                if (round != marked) return Array.Empty<ItemDefinition>();
            }
            else if (line.Loot == LootKind.None) return Array.Empty<ItemDefinition>();

            var random = Stream(state, "manor/items");
            var common = ManorItems.All.Where(x => x.Rarity == ItemRarity.Common).ToList();
            random.Shuffle(common);
            var rare = ManorItems.All.Where(x => x.Rarity == ItemRarity.Relic &&
                !state.ClaimedRelics.Contains(x.Id) && !RunPlan.Long22.Rounds.Any(r => r.Signature == x.Id && r.Round > line.Round)).ToList();
            if (state.Players.Length == 2) random.Shuffle(rare);
            if (line.Signature != null) rare = rare.OrderByDescending(x => x.Id == line.Signature).ToList();
            var offers = new List<ItemDefinition>();
            if (line.Loot == LootKind.Relic)
                offers.AddRange(rare.Where((x, i) => i % state.Players.Length == playerId).Take(3));
            offers.AddRange(common.Skip(playerId * 3).Take(3 - offers.Count));
            return offers.Select(x => ItemById(x.Id)).ToArray();
        }

        private static CommandResult Claim(RunState state, PlayerState p, int slot)
        {
            if (slot < 0 || slot >= p.Loot.Count) return new CommandResult(CommandError.Offer, "Butin indisponible.");
            if (p.Chest.Count >= ChestSize) return FullChest();
            var definition = ManorItems.Find(p.Loot[slot]);
            if (definition.Rarity == ItemRarity.Relic)
            {
                if (state.ClaimedRelics.Contains(definition.Id))
                    return new CommandResult(CommandError.Relic, "Relique déjà obtenue.");
                state.ClaimedRelics.Add(definition.Id);
            }
            p.Chest.Add(NewItem(state, definition.Id));
            p.Loot.Clear();
            p.RelicPending = false;
            SyncRelics(p);
            return Success();
        }

        private static void Starter(RunState state, PlayerState player)
        {
            var auron = player.Units.Find(u => u.Hero && u.Id == "auron");
            if (auron != null) auron.Items.Add(NewItem(state, "broche"));
        }

        private static bool MigrateItems(RunState state)
        {
            if (state.Players.Any(p => p.Relics.Count > 1 || p.Relics.Any(x => (uint)x >= 3)))
                return false;
            state.NextItemId = 1;
            state.ClaimedRelics = new List<string>();
            foreach (var p in state.Players)
            {
                p.Chest = new List<ItemInstance>();
                p.Loot = new List<string>();
                foreach (var u in p.Units) u.Items = new List<ItemInstance>();
                Starter(state, p);
                foreach (var relic in p.Relics)
                {
                    var def = ManorItems.All[(int)relic];
                    // En v2 les deux joueurs pouvaient choisir la même relique.
                    // Conserver le porteur et le type en donnant l'autre relique du même emplacement.
                    if (state.ClaimedRelics.Contains(def.Id))
                        def = ManorItems.All.First(x => x.Rarity == ItemRarity.Relic && x.Slot == def.Slot &&
                            !state.ClaimedRelics.Contains(x.Id));
                    state.ClaimedRelics.Add(def.Id);
                    var bearer = p.Units.Find(u => u.InstanceId == p.RelicBearerId);
                    var displaced = bearer?.Equipped(def.Slot);
                    if (displaced != null)
                    {
                        bearer.Items.Remove(displaced);
                        p.Chest.Add(displaced);
                    }
                    (bearer?.Items ?? p.Chest).Add(NewItem(state, def.Id));
                }
                SyncRelics(p);
            }
            // Offres encore ouvertes au moment de la sauvegarde v2.
            var pending = state.Players.Where(p => p.RelicPending).ToArray();
            for (int i = 0; i < pending.Length; i++)
            {
                var loot = pending[i].Loot;
                loot.AddRange(ManorItems.All.Take(3).Where(x => !state.ClaimedRelics.Contains(x.Id))
                    .Where((x, index) => index % pending.Length == i).Select(x => x.Id));
                loot.AddRange(ManorItems.All.Where(x => x.Rarity == ItemRarity.Common)
                    .Skip(i * 3).Take(3 - loot.Count).Select(x => x.Id));
            }
            state.Version = CurrentVersion;
            return true;
        }

        private static bool ValidItems(RunState state)
        {
            var ids = new HashSet<int>();
            var unique = new HashSet<string>();
            if (state.NextItemId < 1 || state.ClaimedRelics == null ||
                state.ClaimedRelics.Any(id => ManorItems.Find(id)?.Rarity != ItemRarity.Relic) ||
                state.ClaimedRelics.Distinct().Count() != state.ClaimedRelics.Count) return false;
            foreach (var p in state.Players)
            {
                if (p.Chest == null || p.Chest.Count > ChestSize || p.Loot == null ||
                    p.Loot.Count != 0 && p.Loot.Count != 3 || p.Loot.Distinct().Count() != p.Loot.Count ||
                    p.Units.Any(u => u.Items == null)) return false;
                foreach (string id in p.Loot)
                {
                    var def = ManorItems.Find(id);
                    if (def == null || def.Rarity == ItemRarity.Starter ||
                        def.Rarity == ItemRarity.Relic && (!unique.Add(id) || state.ClaimedRelics.Contains(id))) return false;
                }
                foreach (var item in p.Inventory)
                    if (item?.Definition == null || item.InstanceId < 1 || item.InstanceId >= state.NextItemId ||
                        !ids.Add(item.InstanceId) || item.Definition.Rarity == ItemRarity.Relic &&
                        (!unique.Add(item.Id) || !state.ClaimedRelics.Contains(item.Id))) return false;
                if (p.Units.Any(u => u.Items.Select(x => x.Definition.Slot).Distinct().Count() != u.Items.Count))
                    return false;
            }
            return true;
        }
    }
}
