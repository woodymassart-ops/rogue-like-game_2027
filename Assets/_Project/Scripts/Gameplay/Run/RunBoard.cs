using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        // Même validation que la commande réelle. Une vente peut aussi modifier le stock et les revenants.
        public bool PreviewTeam(RunState state, Command action, out TeamPreview before, out TeamPreview after)
        {
            before = after = null;
            if (state.Phase != RunPhase.Preparation || action == null ||
                (action.Kind != CommandKind.MoveUnit && action.Kind != CommandKind.SellUnit)) return false;
            var copy = state.ForForecast(action);
            if (action.Kind == CommandKind.SellUnit)
            {
                copy.Events = new MysteryState { ProtectedSales = (int[])state.Events.ProtectedSales.Clone() };
                copy.Reserve = System.Array.ConvertAll(state.Reserve, s => new Stock { Id = s.Id, Remaining = s.Remaining });
                if (state.Rival != null)
                    copy.Rival = state.Rival.ForSalePreview();
            }
            if (!Apply(copy, action).Success) return false;
            before = ReadTeam(state);
            after = ReadTeam(copy);
            return true;
        }

        public sealed class TeamPreview
        {
            public readonly List<UnitDefinition> RuneMembers = new List<UnitDefinition>();
            public readonly List<UnitDefinition> Deployed = new List<UnitDefinition>();
            public readonly List<(int source, int target, string skill, EffectKind effect, int flat, bool conditional)> Coverage =
                new List<(int, int, string, EffectKind, int, bool)>();
        }

        // Portée au placement. Les soins ciblés restent soumis aux blessures au moment du lancer.
        private TeamPreview ReadTeam(RunState state)
        {
            var result = new TeamPreview();
            var terrain = TerrainFor(state);
            for (int owner = 0; owner < state.Players.Length; owner++)
            foreach (var source in state.Players[owner].Units.Where(u => !u.OnBench))
            {
                var def = PreparedDefinition(state, source, owner);
                result.Deployed.Add(def);
                if (terrain.Any(t => t.Side == CombatSide.Player && t.Kind == TerrainKind.Rune &&
                    t.Row == source.Row && t.Column == source.Column)) result.RuneMembers.Add(def);
                if (state.Players.Length != 2) continue;
                foreach (var skill in new[] { def.Offensive, def.Defensive, def.Ultimate, def.Periodic, def.OnDeath, def.PhaseTwo })
                {
                    if (skill == null) continue;
                    foreach (var effect in skill.Effects)
                    {
                        if (effect.Scope == EffectScope.Self || effect.Scope is EffectScope.MeleeEnemy or EffectScope.OpeningEnemies || effect.Kind == EffectKind.Summon) continue;
                        foreach (var ally in state.Players[1 - owner].Units.Where(u => !u.OnBench))
                        {
                            bool adjacent = source.Row == ally.Row && System.Math.Abs(source.Column - ally.Column) == 1;
                            bool conditional = effect.Scope is not (EffectScope.AdjacentAllies or EffectScope.OpeningAllies) &&
                                (skill.Targeting == TargetRule.AllyMostWounded || skill.Targeting == TargetRule.AllyMostHealthLost ||
                                 skill.Targeting == TargetRule.AdjacentAllyMostHealthLost || skill.Targeting == TargetRule.AllyWithUnitId);
                            bool direct = source.Row == BoardRow.Back && ally.Column == source.Column;
                            if (effect.Scope is EffectScope.DirectFront or EffectScope.OtherFront &&
                                direct != (effect.Scope == EffectScope.DirectFront)) continue;
                            bool covers = effect.Scope == EffectScope.AlliedFront ? ally.Row == BoardRow.Front :
                                effect.Scope == EffectScope.SelfAndNeighbours ? adjacent || source.Row != ally.Row && source.Column == ally.Column :
                                effect.Scope == EffectScope.AlliedColumn ? ally.Column == source.Column :
                                effect.Scope == EffectScope.OpeningAllies ? true :
                                effect.Scope == EffectScope.AdjacentAllies ? adjacent : skill.Targeting switch
                            {
                                TargetRule.SelfAndAdjacentAllies => adjacent && effect.Scope != EffectScope.PrimaryTarget,
                                TargetRule.AllyFrontRow => ally.Row == BoardRow.Front,
                                TargetRule.AllyAll => true,
                                TargetRule.AllyMostWounded or TargetRule.AllyMostHealthLost => true,
                                TargetRule.AdjacentAllyMostHealthLost => adjacent,
                                TargetRule.AllyWithUnitId => ally.Id == skill.TargetUnitId,
                                _ => false
                            };
                            if (covers) result.Coverage.Add((source.InstanceId, ally.InstanceId, skill.Name, effect.Kind, effect.Flat, conditional));
                        }
                    }
                }
            }
            return result;
        }

        // Duo : 5 unités par joueur au maximum (4 recrues + le héros), demande de Woody après le test du 15/12.
        public static int RecruitCapacity(int players, int rank) =>
            players == 2 ? System.Math.Min(4, rank + 1) : rank + 1;

        public static int RecruitCapacity(int players, PlayerState player) =>
            RecruitCapacity(players, player.Rank) + player.ExpeditionRelics.Count(Banner);

        private static CommandResult Move(RunState state, PlayerState player, RunUnit unit, Command c)
        {
            if (unit == null) return new CommandResult(CommandError.Unit, "Unité inconnue.");
            var other = player.Units.Find(x => x.OnBench == c.ToBench && x.Column == c.Column &&
                (c.ToBench || x.Row == c.Row));
            if (c.ToBench)
            {
                if (unit.Hero || c.Column < 0 || c.Column >= BenchSize) return new CommandResult(CommandError.Bench, "Place de banc invalide.");
            }
            else
            {
                int first = c.PlayerId * ColumnsPerPlayer;
                int width = ColumnsPerPlayer;
                if (c.Column < first || c.Column >= first + width ||
                    (c.Row != BoardRow.Front && c.Row != BoardRow.Back)) return new CommandResult(CommandError.Board, "Case hors plateau.");
                if (unit.OnBench && other?.Hero == true) return new CommandResult(CommandError.Bench, "Le héros reste sur le plateau.");
                if (unit.OnBench && other == null && player.Units.Count(x => !x.OnBench && !x.Hero) >= RecruitCapacity(state.Players.Length, player))
                    return new CommandResult(CommandError.Capacity, "Limite du plateau atteinte.");
            }
            if (other != null)
            {
                other.OnBench = unit.OnBench;
                other.Row = unit.Row;
                other.Column = unit.Column;
            }
            unit.OnBench = c.ToBench;
            unit.Row = c.ToBench ? BoardRow.Front : c.Row;
            unit.Column = c.Column;
            // Une offre exige le banc, y compris si la recrue sort par échange.
            if (player.OfferedUnitId != 0 &&
                (!unit.OnBench && player.OfferedUnitId == unit.InstanceId ||
                 other != null && !other.OnBench && player.OfferedUnitId == other.InstanceId))
                player.OfferedUnitId = 0;
            return Success();
        }

        // L'arrivant peut fusionner même sans place libre. À chaque palier, priorité
        // au plateau, puis avant/arrière, colonne croissante, enfin au banc.
        private static int PartnersNeeded(int stars, bool assisted, bool pairStars) =>
            assisted || stars == 2 && pairStars ? 1 : 2;

        internal static bool FitsFusion(PlayerState player, RunUnit incoming, bool assisted = false, bool pairStars = false)
        {
            var pair = Partners(player, incoming);
            int needed = PartnersNeeded(incoming.Stars, assisted, pairStars);
            if (pair.Count < needed) return true;
            var merged = pair.Take(needed).Append(incoming);
            var upgraded = new RunUnit { Id = incoming.Id, Stars = incoming.Stars + 1 };
            var next = Partners(player, upgraded);
            if (pairStars) needed = 1;
            if (next.Count >= needed) merged = merged.Concat(next.Take(needed));
            var items = merged.SelectMany(u => u.Items).ToList();
            return player.Chest.Count + items.Count - items.Select(x => x.Definition.Slot).Distinct().Count() <= ChestSize;
        }

        private static void MergeItems(PlayerState player, RunUnit survivor, params RunUnit[] others)
        {
            foreach (var item in others.Where(u => u != survivor).SelectMany(u => u.Items)
                .OrderBy(x => x.Definition.Slot).ThenBy(x => x.InstanceId))
            {
                if (survivor.Equipped(item.Definition.Slot) == null) survivor.Items.Add(item);
                else player.Chest.Add(item);
            }
        }

        public bool PairFusion(RunState state, string id) =>
            Plan[state.Round].Act >= 2 && !string.IsNullOrEmpty(id) && GetCost(id) == 1;

        private bool Receive(RunState state, PlayerState player, RunUnit incoming, List<Fusion> fusions) =>
            Receive(player, incoming, fusions, Awaken, BenchSize, PairFusion(state, incoming.Id), state.PairStars);

        internal static bool Receive(PlayerState player, RunUnit incoming, List<Fusion> fusions,
            System.Action<RunUnit> awaken, int capacity, bool assisted = false, bool pairStars = false)
        {
            var pair = Partners(player, incoming);
            int needed = PartnersNeeded(incoming.Stars, assisted, pairStars);
            if (pair.Count < needed)
            {
                int slot = 0;
                while (slot < capacity && player.Units.Any(x => x.OnBench && x.Column == slot)) slot++;
                if (slot == capacity) return false;
                incoming.OnBench = true;
                incoming.Column = slot;
                incoming.Row = BoardRow.Front;
                player.Units.Add(incoming);
                return true;
            }

            var survivor = pair[0];
            MergeGroup(survivor, incoming, needed == 1 ? null : pair[1]);
            pair = Partners(player, survivor);
            if (pairStars) needed = 1;
            if (pair.Count >= needed)
            {
                var best = Ordered(pair.Take(needed).Append(survivor)).First();
                var others = pair.Take(needed).Append(survivor).Where(x => x != best).ToArray();
                MergeGroup(best, others[0], needed == 1 ? null : others[1]);
            }
            return true;

            void MergeGroup(RunUnit best, RunUnit first, RunUnit second)
            {
                player.Units.Remove(first);
                if (second != null) player.Units.Remove(second);
                MergeItems(player, best, second == null ? new[] { first } : new[] { first, second });
                best.GrantedCopies += first.GrantedCopies + (second?.GrantedCopies ?? RivalTables.Copies(best.Stars));
                best.Stars++;
                awaken?.Invoke(best);
                fusions?.Add(new Fusion(best));
            }
        }

        // Seule la fusion finale ouvre le choix.
        private void Awaken(RunUnit unit)
        {
            unit.Awakening = 0;
            unit.PendingAwakening = unit.Stars == 3 && AwakeningOptions(unit.Id).Count > 0;
        }

        private static List<RunUnit> Partners(PlayerState player, RunUnit unit) =>
            Ordered(player.Units.Where(x => x != unit && !x.Hero && unit.Stars < 3 &&
                x.Id == unit.Id && x.Stars == unit.Stars)).Take(2).ToList();

        private static IOrderedEnumerable<RunUnit> Ordered(IEnumerable<RunUnit> units) =>
            units.OrderBy(x => x.OnBench).ThenBy(x => x.Row).ThenBy(x => x.Column)
                .ThenBy(x => x.InstanceId);
    }
}
