using System;
using System.Linq;
using RogueLikeGame.Gameplay.Random;
using static RogueLikeGame.Gameplay.Run.RivalTables;

namespace RogueLikeGame.Gameplay.Run
{
    internal static class RivalDirector
    {
        internal static int Tie(ulong seed, int round) => new Pcg32(seed, 0)
            .Fork(FormattableString.Invariant($"vote/{round}")).NextInt(2);

        internal static RivalState Start(RivalSettings settings, int players) => new RivalState
        {
            Level = settings.Level, Votes = new int[players],
            Sides = Enumerable.Range(0, players).Select(_ => new RivalSide
            {
                Pool = Ids.Select(id => new Stock { Id = id, Remaining = StockSize(id) }).ToArray()
            }).ToArray()
        };

        internal static void Advance(RunEngine engine, RivalSettings settings, RunState state, int through)
        {
            var rival = state.Rival;
            rival.Teams.RemoveAll(t => t.Round < state.Round);
            var root = new Pcg32(state.Seed, 0);
            while (rival.Advanced < through)
            {
                var line = engine.Plan[++rival.Advanced];
                int act = line.Act - 1;
                if (string.IsNullOrEmpty(rival.ActPlan[act]))
                {
                    var rng = root.Fork(FormattableString.Invariant($"rival/act-{line.Act}/plan"));
                    rival.ActPlan[act] = Plans[2 * act + (rng.NextInt(3) == 2 ? 1 : 0)].id;
                }
                var team = new RivalTeam { Round = line.Round, Plan = rival.ActPlan[act],
                    Signals = new RivalSignal[rival.Sides.Length] };
                rival.Teams.Add(team);
                int plan = Array.FindIndex(Plans, p => p.id == team.Plan);
                var map = engine.Map(state);
                var exits = line.Round == state.Round + 1 && through == line.Round
                    ? map[state.Round].Exits(state.CurrentRoom) : new[] { 0 };
                bool fork = exits.Count > 1;
                team.Door = exits[0];
                for (int p = 0; p < rival.Votes.Length; p++) rival.Votes[p] = team.Door;
                rival.TiePlayer = fork && rival.Sides.Length == 2 ? Tie(state.Seed, line.Round) : 0;
                int interest = line.Kind == RoundKind.Normal ? rival.Interest : 0;
                int modifier = line.Kind == RoundKind.Normal ? state.Events.Budget : 0;
                bool blind = line.Kind == RoundKind.Normal && state.Events.Blind;
                if (line.Kind == RoundKind.Normal) { state.Events.Budget = 0; state.Events.Blind = false; }
                RivalSettings Difficulty(int room) => map.Audacious(line.Round, room, settings.Level)
                    ? new RivalSettings(settings.Lookup, settings.Level + 1, settings.DuoBudgetPercent, settings.Policy)
                    : settings;
                // Une tranche par variante, à plat pour la sérialisation Unity.
                rival.Alternative = new RivalSide[(exits.Count - 1) * rival.Sides.Length];
                rival.OtherTeams = exits.Skip(1).Select(room => new RivalTeam { Round = line.Round, Door = room,
                    Plan = Plans[plan ^ 1].id, Signals = new RivalSignal[rival.Sides.Length] }).ToArray();
                for (int j = 0; j < rival.Sides.Length; j++)
                {
                    var scout = blind || line.Round <= 2 || settings.Scout == 0 && interest < 3 ? new ScoutReport() : RivalScout.Read(engine,state,j,interest);
                    string prefix = FormattableString.Invariant($"rival/s{j}/round-{line.Round}/");
                    var ghost = rival.Revenants.Find(x => x.Round == line.Round && x.Owner == j);
                    var original = rival.Sides[j];
                    // Une salle Élite garde la meilleure de quatre compositions à budget égal.
                    bool elite = map[line.Round].Doors[team.Door] == RoomKind.Elite;
                    if (fork || elite) rival.Sides[j] = CopySide(original);
                    Compose(rival.Sides[j], line, Difficulty(team.Door), interest, modifier, team, j, plan, scout, ghost,
                        root.Fork(prefix+"shop"), root.Fork(prefix+"choice"), root.Fork(prefix+"items"));
                    // Les variantes conservent chacune leur armée et leurs achats pour la reprise.
                    RivalSide PickElite(RivalTeam destination, RivalSide firstSide, int strategy, Pcg32 stream)
                    {
                        long strongest = SquaredStrength(destination, j, settings);
                        var winner = firstSide;
                        for (int attempt = 1; attempt < EliteChoices; attempt++)
                        {
                            var roll = stream.Fork(FormattableString.Invariant($"retry-{attempt}"));
                            var side = CopySide(original);
                            var candidate = new RivalTeam { Signals = new RivalSignal[rival.Sides.Length] };
                            Compose(side, line, Difficulty(destination.Door), interest, modifier, candidate, j, strategy,
                                scout, ghost, roll.Fork("shop"), roll.Fork("choice"), roll.Fork("items"));
                            long power = SquaredStrength(candidate, j, settings);
                            if (power <= strongest) continue;
                            strongest = power;
                            winner = side;
                            destination.Signals[j] = candidate.Signals[j];
                            destination.Cells.RemoveAll(c => c.Column / RunEngine.ColumnsPerPlayer == j);
                            destination.Cells.AddRange(candidate.Cells);
                        }
                        return winner;
                    }
                    if (elite) rival.Sides[j] = PickElite(team, rival.Sides[j], plan, root.Fork(prefix + "elite"));
                    for (int option = 0; option < rival.OtherTeams.Length; option++)
                    {
                        var other = rival.OtherTeams[option];
                        var alternate = Difficulty(other.Door);
                        var alt = root.Fork(prefix + (option == 0 ? "alt" : "alt2"));
                        int index = option * rival.Sides.Length + j;
                        if (map[line.Round].Doors[other.Door] == RoomKind.Elite)
                        {
                            var side = CopySide(original);
                            Compose(side, line, alternate, interest, modifier, other, j, plan ^ 1, scout, ghost,
                                alt.Fork("shop"), alt.Fork("choice"), alt.Fork("items"));
                            rival.Alternative[index] = PickElite(other, side, plan ^ 1, alt);
                            continue;
                        }
                        double target = Strength(team, j, settings);
                        double best = -1;
                        const int attempts = 16;
                        var first = team.Cells.Where(c => c.Column / RunEngine.ColumnsPerPlayer == j)
                            .Select(c => (c.Id, c.Stars, c.Row, c.Column)).OrderBy(c => c.Row).ThenBy(c => c.Column).ToArray();
                        // Garder le premier tirage proche, sinon le plus proche des seize.
                        for (int attempt = 0; attempt < attempts; attempt++)
                        {
                            var stream = attempt == 0 ? alt : alt.Fork(FormattableString.Invariant($"retry-{attempt}"));
                            var side = option == rival.OtherTeams.Length - 1 && attempt == attempts - 1 ? original : CopySide(original);
                            var candidate = new RivalTeam { Signals = new RivalSignal[rival.Sides.Length] };
                            Compose(side, line, alternate, interest, modifier, candidate, j, plan ^ 1, scout, ghost,
                                stream.Fork("shop"), stream.Fork("choice"), stream.Fork("items"));
                            double power = Strength(candidate, j, settings);
                            double ratio = Math.Min(power, target) / Math.Max(power, target);
                            // À force comparable, préférer une autre formation à un doublon.
                            bool duplicate = first.SequenceEqual(candidate.Cells.Select(c => (c.Id, c.Stars, c.Row, c.Column))
                                .OrderBy(c => c.Row).ThenBy(c => c.Column));
                            double score = duplicate ? ratio - .1 : ratio;
                            if (score <= best) continue;
                            best = score;
                            rival.Alternative[index] = side;
                            other.Signals[j] = candidate.Signals[j];
                            other.Cells.RemoveAll(c => c.Column / RunEngine.ColumnsPerPlayer == j);
                            other.Cells.AddRange(candidate.Cells);
                            if (!duplicate && ratio >= .9) break;
                        }
                    }
                }
            }
        }

        private static RivalSide CopySide(RivalSide side)
        {
            var army = side.Army.CopyBoard();
            army.Offers = (string[])side.Army.Offers.Clone();
            return new RivalSide
            {
                Army = army, NextUnitId = side.NextUnitId,
                Pool = side.Pool.Select(s => new Stock { Id = s.Id, Remaining = s.Remaining }).ToArray()
            };
        }

        private const int EliteChoices = 4;

        // Carré de la force du Rival, avec l’armure en centièmes, sans arrondi flottant.
        private static long SquaredStrength(RivalTeam team, int player, RivalSettings settings)
        {
            long health = 0, damage = 0;
            foreach (var cell in team.Cells)
            {
                if (cell.Column / RunEngine.ColumnsPerPlayer != player) continue;
                var d = RunEngine.AtStars(settings.Lookup(cell.Id), cell.Stars);
                health += d.MaxHealth * (100L + 12L * d.Armor);
                damage += (long)d.Attack * d.Speed;
            }
            return health * damage;
        }

        private static double Strength(RivalTeam team, int player, RivalSettings settings)
            => Math.Sqrt(SquaredStrength(team, player, settings) / 100.0);

        private static void Compose(RivalSide side, RoundPlan line, RivalSettings settings, int interest, int modifier, RivalTeam team,
            int j, int plan, ScoutReport scout, Revenant ghost, Pcg32 shop, Pcg32 choice, Pcg32 items)
        {
            var army = side.Army;
            foreach (var u in army.Units.Where(u => !Allowed(line.Act, u.Id)).ToArray())
            {
                army.Lueurs += RunEngine.SalePrice(u.Stars, Cost(u.Id));
                side.Pool.First(s => s.Id == u.Id).Remaining += Copies(u.Stars);
                army.Chest.AddRange(u.Items);
                army.Units.Remove(u);
            }
            army.Lueurs += Math.Max(ghost?.Price ?? 0, settings.Income(line, team.Signals.Length == 2, interest, modifier));
            // Réservé au recrutement, sans augmenter le prix autorisé des Revenants.
            if (line.RivalIncome > 0) army.Lueurs += RecruitmentBonus;
            army.Rank = line.RivalRank;
            army.Lueurs -= ghost?.Price ?? 0;
            var evaluator = new RivalEvaluator(line, settings, plan, scout);
            bool random = settings.Policy == RivalPolicy.Random;
            int mistakes = 0, misplaced = 0;
            bool Error() => !random && mistakes < MaxErrors && choice.NextInt(100) < settings.Error;
            var pool = side.Pool.Where(s => Allowed(line.Act,s.Id)).ToArray();
            for (int roll = 0; roll <= Rerolls && army.Lueurs > 0; roll++)
            {
                if (roll > 0)
                {
                    if (!pool.Any(s => s.Remaining > 0 && Cost(s.Id) < army.Lueurs)) break;
                    army.Lueurs--;
                }
                for (int i = 0; i < army.Offers.Length; i++)
                    army.Offers[i] = RunEngine.Draw(pool, army.Rank, shop, Cost);
                while (army.Lueurs > 0)
                {
                    bool arbitrary = random;
                    if (Error())
                    {
                        mistakes++;
                        int error = choice.NextInt(3);
                        if (error == 1) break;
                        if (error == 2) misplaced++;
                        else arbitrary = true;
                    }
                    if (random && choice.NextInt(army.Offers.Length + 1) == 0) break;
                    int slot = evaluator.Choose(army, arbitrary, choice);
                    if (slot < 0) break;
                    string id = army.Offers[slot];
                    var purchase = new RunUnit { Id = id, InstanceId = side.NextUnitId };
                    if (!RunEngine.FitsFusion(army, purchase) ||
                        !RunEngine.Receive(army, purchase, null, null, line.RivalSlots + RunEngine.BenchSize)) break;
                    side.NextUnitId++;
                    army.Lueurs -= Cost(id);
                    army.Offers[slot] = "";
                    if (!arbitrary) team.Signals[j] |= scout.Adapt(id).signal;
                }
                for (int i = 0; i < army.Offers.Length; i++)
                {
                    string id = army.Offers[i];
                    if (id == "") continue;
                    pool.First(s => s.Id == id).Remaining++;
                    army.Offers[i] = "";
                }
            }
            army.Lueurs = Math.Min(army.Lueurs, Savings);
            var aligned = evaluator.Align(army.Units, random ? choice : null);
            if (line.Hand) return;
            RivalPlacement.Place(aligned, line, scout, choice, random ? aligned.Count : misplaced, settings.Lookup);
            RivalItems.Equip(army, aligned, line, settings, scout, items, choice, line.RivalItem && Error());
            int offset = j * RunEngine.ColumnsPerPlayer;
            var chief = line.Chief;
            team.Cells.Add(new RivalCell { Id = chief.id, Row = chief.row, Column = offset + chief.column, Stars = chief.stars });
            // Le dernier combattant cède sa case pour ce combat seulement.
            if (ghost != null)
            {
                var slot = aligned.LastOrDefault();
                int column = slot?.Column ?? (chief.column == 0 ? 1 : 0);
                team.Cells.Add(new RivalCell { Id = ghost.Id, Stars = ghost.Stars, Ghost = true,
                    Row = slot?.Row ?? chief.row, Column = offset + column });
                if (slot != null) aligned.Remove(slot);
            }
            foreach (var u in aligned)
                team.Cells.Add(new RivalCell { Id = u.Id, Row = u.Row, Column = offset + u.Column,
                    Stars = u.Stars, Items = u.Items.Select(i => i.Id).ToArray() });
        }
    }
}
