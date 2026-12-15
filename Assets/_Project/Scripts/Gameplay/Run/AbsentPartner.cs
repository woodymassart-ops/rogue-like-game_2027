using System.Linq;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        /// <summary>Prochaine commande du siège absent, sans modifier la partie ni tirer de hasard.</summary>
        public Command NextAbsentCommand(RunState state, int seat)
        {
            if (state.Phase != RunPhase.Preparation || state.Players.Length != 2 || state.Events.Pending != 0)
                return null; // Les mystères sont résolus par une seule commande de l’hôte.
            var p = state.Players[seat];
            int round = state.Round;
            int other = 1 - seat;
            if (p.RelicChoices.Length > 0)
                return new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = seat, Round = round };
            if (p.Choices.Length > 0)
            {
                if (p.PactVote != 0) return null;
                int vote = state.Players[other].PactVote - 1;
                return new Command { Kind = CommandKind.ChoosePact, PlayerId = seat, Round = round,
                    Slot = (uint)vote < p.Choices.Length ? vote : 0 };
            }

            var rival = state.Rival;
            bool changeDoor = rival != null && round < FinalRound &&
                (rival.Votes[seat] != rival.Votes[other] || rival.Vetoes[seat]);
            if (p.Ready) return changeDoor ? Command.Unready(seat, round) : null;
            var unit = p.Units.FirstOrDefault(u => u.PendingAwakening);
            if (unit != null) return Command.ChooseAwakening(seat, round, unit.InstanceId, 0);
            if (p.RelicPending && p.Chest.Count >= ChestSize)
            {
                // Libérer une place sans jeter ni remplacer d’objet.
                foreach (var item in p.Chest)
                    foreach (var carrier in p.Units)
                        if (carrier.Equipped(item.Definition.Slot) == null)
                            return Command.EquipItem(seat, round, item.InstanceId, carrier.InstanceId);
            }
            if (p.Loot.Count > 0 && (p.Chest.Count < ChestSize || p.Loot.Any(id => TryParseRelicOffer(id, out _))))
            {
                int slot = p.Loot.FindIndex(id => TryParseRelicOffer(id, out var r)
                    ? !state.Players.Any(x => x.ExpeditionRelics.Contains(r))
                    : p.Chest.Count < ChestSize && !state.ClaimedRelics.Contains(id));
                if (slot >= 0) return Command.ChooseLoot(seat, round, slot);
            }
            if (p.RelicPending)
            {
                for (int i = 0; i < 3; i++)
                    if (!state.ClaimedRelics.Contains(ManorItems.All[i].Id))
                        return Command.ChooseRelic(seat, round, (Relic)i);
            }
            if (changeDoor) return Command.ChooseDoor(seat, round, rival.Votes[other]);
            if (p.Units.All(u => u.OnBench))
            {
                if (p.Units.Count > 0)
                    return Command.Place(seat, round, p.Units[0].InstanceId, seat * ColumnsPerPlayer);
                bool credit = p.Pacts.Contains(Pact.Credit) && round < FinalRound &&
                    p.Debt == 0 && string.IsNullOrEmpty(p.FirstPurchase);
                for (int i = 0; i < p.Offers.Length; i++)
                {
                    string id = p.Offers[i];
                    if (!string.IsNullOrEmpty(id) && (credit || GetCost(id) <= p.Lueurs))
                        return Command.Buy(seat, round, i, id);
                }
            }
            // Sans achat possible, le refus du moteur explique le blocage à l’hôte.
            return Command.Ready(seat, round);
        }

        public Command MysteryWithAbsentPartner(RunState state, int first, int mask,
            int[] gifts, int[] targets, int[] donations)
        {
            var command = Command.Mystery(state.Round, first, 0, mask & 1, gifts, targets, donations);
            if (Shared(state.Events.Pending))
            {
                command.Column = first;
                if (ResolveMystery(state, command, validateOnly: true).Success) return command;
            }
            for (int i = 1; i <= ChoiceCount(state.Events.Pending); i++)
            {
                command.Column = i;
                if (ResolveMystery(state, command, validateOnly: true).Success) return command;
            }
            command.Column = 0; // Partir.
            return command;
        }
    }
}
