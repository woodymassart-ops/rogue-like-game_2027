using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    // Poids explicite : étoiles normales, 3 pour l'élite, 0 pour le gardien, 1 par serviteur.
    public readonly struct RunEnemy
    {
        public UnitPlacement Placement { get; }
        public int Weight { get; }
        public IReadOnlyList<string> Items { get; }
        public bool Ghost { get; }
        public bool GrantsLoot { get; }

        public RunEnemy(UnitPlacement placement, int weight, bool grantsLoot = true, IReadOnlyList<string> items = null, bool ghost = false)
        {
            if (placement == null || placement.Side != CombatSide.Enemy)
                throw new ArgumentException("Camp ennemi attendu.", nameof(placement));
            if (weight < 0) throw new ArgumentOutOfRangeException(nameof(weight));
            Items = items ?? Array.Empty<string>();
            Placement = placement;
            Weight = weight;
            Ghost = ghost;
            GrantsLoot = grantsLoot;
        }
    }

    public sealed partial class RunEngine
    {
        /// <summary>Ordre exact à graine fixée. Une pose refusée ne produit aucun aperçu.</summary>
        public IReadOnlyList<(int actor, long time, UnitPlacement placement)> ForecastTurnOrder(
            RunState state, IEnumerable<RunEnemy> enemies, int count, Command move = null)
        {
            var turns = new List<(int, long, UnitPlacement)>();
            if (!HasCombat(state) || count <= 0 || state.Phase != RunPhase.Preparation) return turns;
            var preview = state.ForForecast(move);
            if (move != null && ((move.Kind != CommandKind.MoveUnit && move.Kind != CommandKind.EquipItem &&
                move.Kind != CommandKind.MoveItem && move.Kind != CommandKind.UnequipItem) || !Apply(preview, move).Success))
                return turns;
            if (!preview.Players.Any(p => p.Units.Any(u => !u.OnBench))) return turns;
            var simulation = new CombatRun(BuildCombatSetup(preview, enemies));
            simulation.Play(count, turns);
            return turns;
        }

        // Combat annoncé uniquement. Le flux fictif ne dépend ni de la graine ni des jets réels.
        public CombatResult ForecastEncounter(RunState state, int player, Command move = null)
        {
            if (state.Phase != RunPhase.Preparation || player < 0 || player >= state.Players.Length ||
                !HasCombat(state) || state.Rival == null || state.Counters.Length == 0) return null;
            if (move != null && (move.PlayerId != player || move.Kind != CommandKind.MoveUnit)) return null;
            var copy = state.ForForecast(move);
            if (move != null && !Apply(copy, move).Success) return null;
            var current = BuildCombatSetup(copy);
            return CombatSimulator.Run(new CombatSetup(current.Placements, 0UL, current.Settings, current.StartModifiers, current.Terrain)
            {
                Center = current.Center, FamilyExtras = current.FamilyExtras, Pacts = current.Pacts, Relics = current.Relics, BossRound = current.BossRound
            });
        }
        private void ResolveRevenant(RunState state, bool won)
        {
            var rival = state.Rival;
            rival.ReturnId = "";
            rival.BenchFull = false;
            var ghost = rival.Revenants.Find(x => x.Round == state.Round);
            if (ghost == null) return;
            rival.Revenants.Remove(ghost);
            var player = state.Players[ghost.Owner];
            if (won)
            {
                rival.ReturnId = ghost.Id;
                var unit = new RunUnit { Id = ghost.Id, InstanceId = ghost.InstanceId,
                    Stars = ghost.Stars, Returned = true };
                if (unit.Stars > 1) Awaken(unit);
                if (player.Units.Count(x => x.OnBench) < BenchSize && FitsFusion(player, unit, PairFusion(state, unit.Id), state.PairStars) &&
                    Receive(state, player, unit, null))
                {
                    SyncRelics(player);
                    return;
                }
                rival.BenchFull = true;
            }
            state.Reserve.First(x => x.Id == ghost.Id).Remaining += RivalTables.Copies(ghost.Stars);
        }

        public bool HasCombat(RunState state) => state.Rival == null ||
            CombatRoom(state) is RoomKind.Combat or RoomKind.Elite or RoomKind.MiniBoss or RoomKind.FinalBoss;

        private RoomKind CombatRoom(RunState state) => state.Rival != null ? Map(state)[state.Round].Doors[state.CurrentRoom] :
                FixedRoom(state.Round);

        private RoomKind FixedRoom(int round) => Plan[round].Kind switch
        {
            RoundKind.FinalBoss => RoomKind.FinalBoss,
            RoundKind.MiniBoss => RoomKind.MiniBoss,
            RoundKind.Elite => RoomKind.Elite,
            _ => RoomKind.Combat
        };

        public static int Experience(RoomKind room) => room switch
        {
            RoomKind.Elite => 2,
            RoomKind.MiniBoss or RoomKind.FinalBoss => 3,
            RoomKind.Combat => 1,
            _ => 0
        };

        // #134. Un siège à la fois. Les égalités suivent l'ordre stable des porteurs.
        public static UnitPlacement[] Arrange(UnitPlacement[] units, TerrainCell[] terrain,
            UnitPlacement[] visible = null, bool anticipate = false, TerrainCell center = default, int players = 1)
        {
            var result = (UnitPlacement[])units.Clone();
            const int width = ColumnsPerPlayer;
            foreach (var group in Enumerable.Range(0, units.Length).GroupBy(i => units[i].Column / width))
            {
                int start = group.Key * width;
                var side = units[group.First()].Side;
                var free = group.ToList();
                var blocked = new bool[2 * width];
                int Slot(BoardRow row, int col) => (int)row * width + col - start;
                int Position(int i) => Slot(result[i].Row, result[i].Column);
                void Assign(int i, int slot)
                {
                    int other = free.FindIndex(j => Position(j) == slot);
                    var p = result[i];
                    if (other >= 0)
                    {
                        int j = free[other];
                        result[j] = new UnitPlacement(units[j].Definition, side, p.Row, p.Column);
                    }
                    result[i] = new UnitPlacement(p.Definition, side, (BoardRow)(slot / width), start + slot % width);
                    blocked[slot] = true;
                    free.Remove(i);
                }

                foreach (var t in terrain)
                {
                    if (t.Side != side || t.Column / width != group.Key || free.Count == 0) continue;
                    int slot = Slot(t.Row, t.Column);
                    if (t.Kind is TerrainKind.Frost or TerrainKind.Thorns or TerrainKind.Embers)
                        blocked[slot] = true;
                    else if (t.Kind != TerrainKind.None)
                        Assign(free.OrderByDescending(i => Benefit(units[i].Definition, t.Kind)).First(), slot);
                }

                if (visible != null && free.Count > 0)
                {
                    // Protéger en priorité le couloir d'un lanceur capable d'enchaîner deux éléments.
                    bool Combo(UnitPlacement p) => anticipate && p.Definition.Ultimate != null &&
                        visible.Any(q => q != p && q.Definition.Ultimate != null &&
                            UltimateCombos.Pair(p.Definition.Element, q.Definition.Element) != UltimateCombo.None);
                    var threat = visible.Where(p => p.Column / width == group.Key)
                        .OrderByDescending(Combo).ThenByDescending(p => p.Definition.Attack * p.Definition.Speed)
                        .FirstOrDefault();
                    if (threat != null && !blocked[threat.Column - start])
                        Assign(free.OrderByDescending(i => Toughness(units[i].Definition)).First(), threat.Column - start);
                }

                // Un avant dispute la dalle. Préserver les bonus et le contre déjà attribués.
                if (center.Hex is HexCoord tile && (players == 1 || tile.R / 3 == group.Key))
                {
                    bool hazard = center.Kind is TerrainKind.Frost or TerrainKind.Thorns or TerrainKind.Embers;
                    int Distance(int col) => CombatBoard.Home(side, BoardRow.Front, col, width * players).Distance(tile);
                    int runner = free.Where(i => result[i].Row == BoardRow.Front && result[i].Definition.Range <= 2)
                        .OrderBy(i => result[i].Definition.Range).ThenByDescending(i => Benefit(result[i].Definition, center.Kind))
                        .DefaultIfEmpty(-1).First();
                    if (runner >= 0)
                    {
                        int slot = Enumerable.Range(start, width).Where(col => !blocked[col - start])
                            .OrderBy(col => hazard ? -Math.Min(2, Distance(col)) : Distance(col))
                            .ThenBy(col => col != result[runner].Column).DefaultIfEmpty(-1).First();
                        if (slot >= 0) Assign(runner, slot - start);
                    }
                }

                // Après les échanges, vider les cases nocives en conservant si possible le rang.
                foreach (int i in free.ToArray())
                {
                    if (!blocked[Position(i)]) continue;
                    for (int j = 0; j < 2 * width; j++)
                    {
                        int slot = (j + (int)result[i].Row * width) % (2 * width);
                        if (blocked[slot] || free.Any(k => Position(k) == slot)) continue;
                        Assign(i, slot);
                        break;
                    }
                }
            }
            return result;
        }

        private static int Toughness(UnitDefinition u) => u.MaxHealth + 10 * u.Armor;

        private static int Benefit(UnitDefinition u, TerrainKind kind)
        {
            if (kind == TerrainKind.Altar) return u.Attack * u.Speed + (u.Ultimate != null ? 100 : 0);
            if (kind == TerrainKind.Spring) return Toughness(u) + 3 * u.Speed;
            if (kind == TerrainKind.Mist) return Toughness(u);
            int families = Goblin(u) ? 1 : 0;
            if (u.Element == Element.Earth || CombatFamilies.VoidMember(u) || CombatFamilies.HaloMember(u)) families++;
            if (CombatFamilies.SpiritMember(u)) families++;
            if (CombatFamilies.Has(CombatFamilies.Atelier, u)) families++;
            if (CombatFamilies.Has(CombatFamilies.Chope, u)) families++;
            if (CombatFamilies.Has(CombatFamilies.Reflets, u)) families++;
            if (CombatFamilies.Has(CombatFamilies.Ordre, u)) families++;
            if (CombatFamilies.Has(CombatFamilies.Labyrinthe, u)) families++;
            return families * 100 + (u.Ultimate != null ? 10 : 0) + u.Speed;
        }

        private static TerrainCell CenterFor(RunState state, int round, int door, TerrainCell[] terrain)
        {
            // Flux isolé, sans modifier le tirage des cases de préparation.
            var center = new RogueLikeGame.Gameplay.Random.Pcg32(state.Seed, 0)
                .Fork(FormattableString.Invariant($"center/{round}/{door}"));
            int x = state.Players.Length + 1 + center.NextInt(2);
            var theme = terrain[center.NextInt(terrain.Length)].Kind;
            return new TerrainCell(CombatSide.Player, BoardRow.Front, -1,
                theme == TerrainKind.Rune ? TerrainKind.Altar : theme, HexCoord.At(x, 1 + center.NextInt(state.Players.Length + 2)));
        }

        public RunEnemy[] PlaceEnemies(RunState state, IEnumerable<RunEnemy> wave)
        {
            var terrain = TerrainFor(state);
            return PlaceWave(wave, terrain, CenterFor(state, state.Round, state.CurrentRoom, terrain),
                state.Players.Length, VisibleOpponents(state), state.Rival != null && state.Threat >= 3);
        }

        private UnitPlacement[] VisibleOpponents(RunState state)
        {
            bool anticipate = state.Rival != null && state.Threat >= 3;
            return state.Counters.Length == 0 && !anticipate ? null :
                state.Players.SelectMany((player, owner) => Ordered(player.Units.Where(u => !u.OnBench))
                    .Select(u => new UnitPlacement(PreparedDefinition(state, u, owner), CombatSide.Player, u.Row, u.Column))).ToArray();
        }

        private static RunEnemy[] PlaceWave(IEnumerable<RunEnemy> wave, TerrainCell[] terrain,
            TerrainCell center, int players,
            UnitPlacement[] visible = null, bool anticipate = false)
        {
            var enemies = wave.ToArray();
            var cells = Arrange(enemies.Select(e => e.Placement).ToArray(), terrain, visible, anticipate, center, players);
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                enemies[i] = new RunEnemy(cells[i], e.Weight, e.GrantsLoot, e.Items, e.Ghost);
            }
            return enemies;
        }

        public TerrainCell[] TerrainFor(RunState state) =>
            TerrainFor(state, state.Round, state.CurrentRoom, CombatRoom(state), state.Counters);

        public TerrainCell[] PreviewTerrain(RunState state, int door) =>
            TerrainFor(state, state.Round + 1, door, Map(state)[state.Round + 1].Doors[door], PreviewCounters(state, door));

        private TerrainCell[] TerrainFor(RunState state, int round, int door, RoomKind room, Counter[] counters)
        {
            var baseCells = TerrainCell.Draw(state.Seed, round, door, room,
                ColumnsPerPlayer * state.Players.Length, counters, state.Discovery && Plan[round].Act == 1);
            var cells = new List<TerrainCell>(baseCells);
            for (int seat = 0; seat < state.Players.Length; seat++)
            {
                if (!state.Players[seat].ExpeditionRelics.Contains(ExpeditionRelic.SurveyorCompass)) continue;
                var rng = new RogueLikeGame.Gameplay.Random.Pcg32(state.Seed, 0)
                    .Fork(FormattableString.Invariant($"compass/{round}/{door}/p{seat}"));
                var kind = rng.NextBool() ? TerrainKind.Altar : TerrainKind.Rune;
                int startSlot = rng.NextInt(2 * ColumnsPerPlayer);
                for (int offset = 0; offset < 2 * ColumnsPerPlayer; offset++)
                {
                    int slot = (startSlot + offset) % (2 * ColumnsPerPlayer);
                    var row = (BoardRow)(slot / ColumnsPerPlayer);
                    int col = seat * ColumnsPerPlayer + slot % ColumnsPerPlayer;
                    if (cells.Exists(t => t.Side == CombatSide.Player && t.Row == row && t.Column == col)) continue;
                    cells.Add(new TerrainCell(CombatSide.Player, row, col, kind));
                    break;
                }
            }
            return cells.ToArray();
        }

        public Element BorrowedElement(RunState state, RunUnit unit, int owner)
        {
            if (unit == null || unit.OnBench || owner < 0 || owner >= state.Players.Length) return Element.None;
            if (!unit.Items.Any(x => ItemById(x.Id).Effects.Rule == ItemRule.ChameleonSeal)) return Element.None;
            var player = state.Players[owner];
            var mate = player.Units.FirstOrDefault(u => !u.OnBench && u != unit && u.Column == unit.Column);
            Element borrowed = mate != null
                ? PreparedDefinition(state, mate, owner).Element
                : player.Units.FirstOrDefault(u => u.Hero) is RunUnit hero
                    ? PreparedDefinition(state, hero, owner).Element
                    : Element.None;
            return borrowed == PreparedDefinition(state, unit, owner).Element ? Element.None : borrowed;
        }

        private static UnitDefinition WithElement(UnitDefinition u, Element element) =>
            new UnitDefinition(u.Id + "#cam-" + (int)element, u.Name, Race.None, element, u.MaxHealth, u.Attack,
                u.Speed, u.Armor, u.MaxMana, u.StartingMana, u.CritChancePercent, u.Offensive, u.Defensive, u.Ultimate);

        public UnitDefinition PreparedDefinition(RunState state, RunUnit unit, int owner) =>
            PreparedDefinition(state, unit, owner, state.HeroLevel);

        public UnitDefinition PreviousHeroDefinition(RunState state, int owner) =>
            PreparedDefinition(state, state.Players[owner].Units.First(u => u.Hero), owner, Math.Max(1, state.HeroLevel - 1));

        public static int HeroGrowth(string id, int level) =>
            35 * (level - 1) + (id == "auron" && level == 5 ? 18 : 0);

        private UnitDefinition PreparedDefinition(RunState state, RunUnit unit, int owner, int level)
        {
            var definition = DefinitionOf(unit, owner);
            int bonus = state.Players[owner].Tree.HealthBonus;
            int growth = unit.Hero ? HeroGrowth(definition.Id, level) : 0;
            bonus += growth;
            if (bonus > 0)
            {
                var u = definition;
                int health = (int)Math.Min(int.MaxValue, (long)u.MaxHealth * (100 + bonus) / 100);
                definition = new UnitDefinition(u.Id, u.Name, u.Race, u.Element, health, (int)Math.Min(int.MaxValue, (long)u.Attack * (100 + growth) / 100),
                    u.Speed, u.Armor, u.MaxMana, u.StartingMana, u.CritChancePercent, u.Offensive,
                    u.Defensive, u.Ultimate, u.ManaPerAttack, u.ManaPerHitTaken, u.PreferredRow,
                    u.Periodic, u.OnDeath, u.Stars, u.Awakening, u.PhaseTwo, u.PhaseThreshold, u.Principal);
            }
            if (!unit.Hero) return definition;
            var player = state.Players[owner];
            return HeroDefinition(player.Camp.Customize(definition), player.Tree, level);
        }

        public CombatSetup BuildCombatSetup(RunState state, IEnumerable<RunEnemy> enemies)
        {
            if (!HasCombat(state))
                throw new InvalidOperationException("Cette salle ne comporte aucun combat.");
            var placements = new List<UnitPlacement>();
            var deployed = new List<RunUnit>();
            for (int i = 0; i < state.Players.Length; i++)
            {
                var player = state.Players[i];
                foreach (var unit in Ordered(player.Units.Where(x => !x.OnBench)))
                {
                    deployed.Add(unit);
                    var definition = PreparedDefinition(state, unit, i);
                    placements.Add(new UnitPlacement(definition, CombatSide.Player, unit.Row, unit.Column));
                }
            }
            var terrain = TerrainFor(state);
            var runeList = new List<UnitDefinition>();
            var borrowedList = new Element[placements.Count];
            for (int i = 0; i < placements.Count; i++)
            {
                var p = placements[i];
                int seat = p.Column / ColumnsPerPlayer;
                Element borrowed = BorrowedElement(state, deployed[i], seat);
                borrowedList[i] = borrowed;
                bool onRune = terrain.Any(t => t.Kind == TerrainKind.Rune && t.Matches(p));
                if (onRune)
                {
                    int mult = state.Players[seat].ExpeditionRelics.Contains(ExpeditionRelic.SurveyorCompass) ? 2 : 1;
                    for (int k = 0; k < mult; k++)
                    {
                        runeList.Add(p.Definition);
                        if (borrowed != Element.None) runeList.Add(WithElement(p.Definition, borrowed));
                    }
                }
            }
            var modifiers = StartBonuses(placements, deployed, state.Events, state.Players, runeList.ToArray(), borrowedList, state.Determination);
            // #198 · Le renfort de revanche ne touche que les alliés.
            bool finalRetry = state.Round == 22 && state.Attempt > 0;
            if (finalRetry || state.Round >= 8 && state.Players.Length == 1)
            {
                int boost = !finalRetry ? 6 : state.Players.Length == 2
                    ? (state.Threat == 0 ? 14 : 10)
                    : (state.Threat == 0 ? 50 : 40);
                foreach (var ally in placements)
                    modifiers.Add(new CombatStartModifier(ally.Side, ally.Row, ally.Column,
                        maxHealth: ally.Definition.MaxHealth * boost / 100, attack: ally.Definition.Attack * boost / 100));
            }
            var weights = new List<EnemyWeight>();
            int sourceId = 1_000_000;
            if (state.Rival != null || enemies == null) enemies = EnemiesOf(state);
            else enemies = PlaceEnemies(state, enemies);
            foreach (var enemy in enemies)
            {
                var cell = enemy.Placement ?? throw new ArgumentException("Ennemi absent.", nameof(enemies));
                placements.Add(cell);
                if (state.Round == 22)
                {
                    int divisor = state.Players.Length == 2 && state.Threat >= 4 ? 4 : 5;
                    modifiers.Add(new CombatStartModifier(cell.Side, cell.Row, cell.Column,
                        maxHealth: cell.Definition.MaxHealth / divisor, attack: cell.Definition.Attack / divisor));
                }
                if (state.Threat >= 2)
                {
                    bool boss = state.Threat == 5 && Plan[state.Round].Hand;
                    var u = cell.Definition;
                    modifiers.Add(new CombatStartModifier(cell.Side, cell.Row, cell.Column,
                        maxHealth: Math.Max(1, u.MaxHealth / (boss ? 5 : 10)),
                        attack: (state.Threat >= 3 ? 1 : 0) + (boss ? 1 : 0)));
                }
                if (enemy.Items.Count > 0)
                {
                    var sources = enemy.Items.OrderBy(id => ItemById(id).Slot)
                        .Select(id => (sourceId++, ItemById(id).Effects)).ToArray();
                    var (attack, health, armor, mana) = Equipment(cell.Definition.Id, sources);
                    modifiers.Add(new CombatStartModifier(cell.Side, cell.Row, cell.Column, mana: mana,
                        attack: attack, armor: armor, maxHealth: health, equipment: sources, capStartingMana: true));
                }
                weights.Add(new EnemyWeight { Row = cell.Row, Column = cell.Column,
                    Weight = enemy.Weight, GrantsLoot = enemy.GrantsLoot });
            }
            var enemyRunes = placements.Where(p => p.Side == CombatSide.Enemy &&
                terrain.Any(t => t.Kind == TerrainKind.Rune && t.Matches(p))).Select(p => p.Definition).ToArray();
            if (enemyRunes.Length != 0)
                modifiers.AddRange(StartBonuses(placements.Where(p => p.Side == CombatSide.Enemy).ToList(),
                    null, null, null, enemyRunes));
            var line = Plan[state.Round];
            var setup = new CombatSetup(placements, Stream(state, "combat"),
                line.SettingsFor(state.Players.Length), modifiers, terrain);
            for (int i = 0; i < borrowedList.Length; i++)
                if (borrowedList[i] != Element.None)
                {
                    setup.FamilyExtras ??= new Dictionary<(BoardRow, int), UnitDefinition>();
                    setup.FamilyExtras[(placements[i].Row, placements[i].Column)] =
                        WithElement(placements[i].Definition, borrowedList[i]);
                }
            foreach (var player in state.Players)
                if (player.HoldFrom > 0)
                    foreach (var hero in player.Units)
                        if (hero.Hero && !hero.OnBench)
                            setup.Holds[(hero.Row, hero.Column)] = player.HoldFrom;
            setup.Center = CenterFor(state, state.Round, state.CurrentRoom, terrain);
            if (state.RelicPool > 0)
            {
                setup.Relics = state.Players.Select(p => p.ExpeditionRelics.ToArray()).ToArray();
                setup.BossRound = line.Boss;
            }
            if (state.ChallengeMode > 0)
            {
                setup.Pacts = state.Players.Select(p => p.Pacts.ToArray()).ToArray();
            }
            state.EnemyWeights = weights.ToArray();
            return setup;
        }

        internal static (int attack, int health, int armor, int mana) Equipment(string id,
            IEnumerable<(int instanceId, ItemEffects effects)> sources)
        {
            int attack = 0, health = 0, armor = 0, mana = 0;
            foreach (var (_, effect) in sources)
            {
                attack += effect.Attack + (id == effect.SpecialBearer ? effect.ExtraAttack : 0);
                health += effect.Health;
                armor += effect.Armor;
                mana += effect.Mana;
            }
            return (attack, health, armor, mana);
        }

        public CombatSetup BuildCombatSetup(RunState state) => BuildCombatSetup(state, null);

        public IReadOnlyList<(int actor, long time, UnitPlacement placement)> ForecastTurnOrder(
            RunState state, int count, Command move = null) => ForecastTurnOrder(state, null, count, move);

        private static bool Goblin(UnitDefinition u) => u.Race == Race.Goblin || u.Race == Race.Hobgoblin || u.Race == Race.GoblinSpirit;

        public static (int earth, int abyss, int goblins) SynergyTiers(IEnumerable<UnitDefinition> deployed, IEnumerable<UnitDefinition> runeMembers = null)
        {
            var distinct = deployed.GroupBy(x => x.Id).Select(x => x.First()).ToList();
            if (runeMembers != null) distinct.AddRange(runeMembers);
            int Tier(int count, int top) => Math.Min(top, count / 2 * 2);
            return (Tier(distinct.Count(x => x.Element == Element.Earth), 6),
                Tier(distinct.Count(CombatFamilies.VoidMember), 4), Tier(distinct.Count(Goblin), 8));
        }

        private List<CombatStartModifier> StartBonuses(List<UnitPlacement> board,
            List<RunUnit> deployed, MysteryState events, PlayerState[] players, UnitDefinition[] runeMembers,
            Element[] borrowedElements = null, int determination = 0)
        {
            var synergyPool = board.Select(x => x.Definition).ToList();
            if (borrowedElements != null)
                for (int i = 0; i < board.Count; i++)
                    if (borrowedElements[i] != Element.None)
                        synergyPool.Add(WithElement(board[i].Definition, borrowedElements[i]));
            var (earth, abyss, goblins) = SynergyTiers(synergyPool, runeMembers);
            bool enemy = deployed == null;
            bool hasHero = !enemy && deployed.Any(x => x.Hero && Heroes.Index(x.Id) >= 0);
            // Halo (famille Céleste) : à 2, chaque Céleste commence avec 10 de bouclier et 10 mana ; à 4, 20 et 20.
            int celestial = synergyPool.Where(CombatFamilies.HaloMember).Select(x => x.Id).Distinct().Count()
                + runeMembers.Count(CombatFamilies.HaloMember);
            int halo = celestial >= 4 ? 20 : celestial >= 2 ? 10 : 0;
            // Chez le Rival, seuls les paliers des familles portées par une pierre sont ouverts.
            if (enemy)
            {
                if (!runeMembers.Any(x => x.Element == Element.Earth)) earth = 0;
                if (!runeMembers.Any(CombatFamilies.VoidMember)) abyss = 0;
                if (!runeMembers.Any(CombatFamilies.HaloMember)) halo = 0;
                if (!runeMembers.Any(Goblin)) goblins = 0;
            }
            var leftmost = new RunUnit[players?.Length ?? 0];
            if (!enemy)
                for (int seat = 0; seat < players.Length; seat++)
                    leftmost[seat] = Ordered(players[seat].Units.Where(u => !u.OnBench)).FirstOrDefault();
            var bonuses = new List<CombatStartModifier>();
            for (int i = 0; i < board.Count; i++)
            {
                var cell = board[i];
                var unit = deployed?[i];
                var sources = unit?.Items.OrderBy(x => x.Definition.Slot)
                    .Select(x => (x.InstanceId, effects: ItemById(x.Id).Effects)).ToArray()
                    ?? Array.Empty<(int InstanceId, ItemEffects effects)>();
                var (attack, health, armor, mana) = Equipment(cell.Definition.Id, sources);
                int side = cell.Column / ColumnsPerPlayer;
                int shield = 0;
                Element borrowed = borrowedElements != null && i < borrowedElements.Length ? borrowedElements[i] : Element.None;
                if (!enemy)
                {
                    if (players[side].Pacts.Contains(Pact.Legacy)) mana = 0;
                    mana += events.Mana[side];
                    if (events.Bearer[side] == unit.InstanceId) mana += 20;
                    if (hasHero && unit.Items.Count != 0) mana += 20;
                    if (sources.Any(s => s.effects.Rule == ItemRule.GoldenScale))
                    {
                        int steps = Math.Min(8, Math.Max(0, players[side].Lueurs) / 6);
                        attack += steps;
                        health += 3 * steps;
                    }
                    if (unit.Hero && players[side].ExpeditionRelics.Contains(ExpeditionRelic.CoffinNail))
                        shield += 10;
                    if (leftmost[side] == unit)
                    {
                        attack += players[side].BellAttack;
                        health += players[side].BellHealth;
                    }
                }
                bool isEarth = cell.Definition.Element == Element.Earth || borrowed == Element.Earth;
                bool isCelestial = CombatFamilies.HaloMember(cell.Definition) || borrowed == Element.Celestial;
                bool isVoid = CombatFamilies.VoidMember(cell.Definition) || borrowed == Element.Void;
                if (cell.Row == BoardRow.Front && isEarth)
                    shield += earth >= 4 ? 18 : earth >= 2 ? 8 : 0;
                if (isCelestial)
                {
                    shield += halo;
                    mana += halo;
                }
                bool steal = abyss >= 2 && isVoid;
                SkillDefinition death = null;
                if (goblins >= 2 && Goblin(cell.Definition))
                {
                    mana += goblins >= 4 ? 6 : 1;
                    death = new SkillDefinition("Peuple gobelin", SkillTrigger.OnDeath, TargetRule.AllyAll,
                        new[] { SkillEffect.ManaGain(goblins >= 4 ? 8 : 1) });
                }
                if (!enemy && determination > 0)
                {
                    attack += ((cell.Definition.Attack + attack) * determination + 50) / 100;
                    health += ((cell.Definition.MaxHealth + health) * determination + 50) / 100;
                }
                if ((enemy || unit.Items.Count == 0 && cell.Definition.StartingMana <= Math.Max(0, cell.Definition.MaxMana - 10))
                    && shield == 0 && mana == 0 && attack == 0 && health == 0 && !steal && death == null && borrowed == Element.None) continue;
                bonuses.Add(new CombatStartModifier(cell.Side, cell.Row, cell.Column, shield, mana, attack,
                    armor: armor, maxHealth: health, onDeath: death, equipment: sources, capStartingMana: true,
                    offensiveTargeting: steal ? TargetRule.EnemyBackRowFirst : (TargetRule?)null,
                    offensiveExtraEffects: steal && (enemy || !players[side].Pacts.Contains(Pact.Breath)) ? new[] { SkillEffect.ManaSteal(abyss >= 4 ? 6 : 3) } : null,
                    bonusElement: borrowed));
            }
            return bonuses;
        }

        /// <summary>
        /// Définition de combat d'une unité fusionnée : statistiques et effets multipliés (×2 à ★★, ×4 à ★★★), durées
        /// allongées, puis l'Ultime transcendée (★★★ seulement) et l'Éveil choisi, enfin le marquage pour l'affichage.
        /// </summary>
        public static UnitDefinition AtStars(UnitDefinition unit, int stars, AwakeningDefinition awakening = null,
            AwakeningDefinition transcendence = null)
        {
            if (stars < 1 || stars > 3) throw new ArgumentOutOfRangeException(nameof(stars));
            if (stars == 1) return unit;
            if (stars == 2) return Scaled(unit, stars).WithRank(stars, null);
            var result = Scaled(unit, stars);
            if (stars == 3 && transcendence != null) result = transcendence.ApplyTo(result);
            if (awakening != null) result = awakening.ApplyTo(result);
            return result.WithRank(stars, awakening);
        }

        private static UnitDefinition Scaled(UnitDefinition unit, int stars)
        {
            long levels = stars - 1L;
            int Cap(long n) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, n));
            int Scale(int n) => Cap(n * (1L << (stars - 1)));
            int Duration(int ticks) => ticks == 0 ? 0 : Cap(ticks + 10L * levels);

            SkillEffect ScaleEffect(SkillEffect effect)
            {
                switch (effect.Kind)
                {
                    case EffectKind.Damage: return SkillEffect.Damage(effect.Percent, Scale(effect.Flat), effect.Scope);
                    case EffectKind.Heal: return SkillEffect.Heal(effect.Percent, Scale(effect.Flat), effect.Scope);
                    case EffectKind.Shield: return SkillEffect.Shield(effect.Percent, Scale(effect.Flat), effect.Scope);
                    case EffectKind.Stun: return SkillEffect.Stun(Duration(effect.Flat), effect.Scope);
                    case EffectKind.Taunt: return SkillEffect.Taunt(Duration(effect.Flat), effect.Scope);
                    case EffectKind.Stealth: return SkillEffect.Stealth(Duration(effect.Flat), effect.Scope);
                    case EffectKind.Charm: return SkillEffect.Charm(Duration(effect.Flat), effect.Scope);
                    case EffectKind.ManaSteal: return SkillEffect.ManaSteal(Scale(effect.Flat));
                    case EffectKind.AttackBuff:
                        return SkillEffect.AttackBuff(effect.StatAmount < 0 ? Cap(effect.StatAmount - levels) : effect.StatAmount,
                            Duration(effect.Flat), effect.Scope, effect.StrongestOnly);
                    case EffectKind.ArmorBuff:
                        return SkillEffect.ArmorBuff(effect.StatAmount > 0 && effect.Flat > 0
                            ? Cap(effect.StatAmount + 2L * levels) : effect.StatAmount,
                            Duration(effect.Flat), effect.Scope, effect.StrongestOnly);
                    case EffectKind.Summon:
                        return SkillEffect.Summon(AtStars(effect.SummonUnit, stars), effect.Count,
                            effect.Placement, effect.CountsForVictory);
                    // Drain, gain de mana, annulations et déplacements restent identiques.
                    default: return effect;
                }
            }

            SkillDefinition Skill(SkillDefinition skill) => skill?.With(effects: skill.Effects.Select(ScaleEffect));

            return new UnitDefinition(unit.Id, unit.Name, unit.Race, unit.Element,
                Scale(unit.MaxHealth), Scale(unit.Attack), unit.Speed, unit.Armor,
                unit.MaxMana, unit.StartingMana, unit.CritChancePercent,
                Skill(unit.Offensive), Skill(unit.Defensive), Skill(unit.Ultimate),
                unit.ManaPerAttack, unit.ManaPerHitTaken, unit.PreferredRow,
                Skill(unit.Periodic), Skill(unit.OnDeath), phaseTwo: Skill(unit.PhaseTwo),
                phaseThreshold: unit.PhaseThreshold);
        }

        public static int VeilLoss(int round, int survivingWeight, bool attenuated)
            => VeilLoss(RunPlan.Long22[round], survivingWeight, attenuated);

        private static int VeilLoss(RoundPlan line, int survivingWeight, bool attenuated)
        {
            int loss = (int)Math.Min(line.VeilCap, (long)line.VeilBase + survivingWeight);
            return attenuated ? Math.Max(1, loss / 2) : loss;
        }

        // La porte suivante se révèle en préparation. On fige le dernier plateau engagé
        // avant les changements de boutique et on conserve la promesse lors des essais.
        private void RememberPlan(RunState state, bool won)
        {
            var scores = new List<(int score, int count, int family, int player)>();
            for (int i = 0; i < state.Players.Length; i++)
            {
                var units = state.Players[i].Units.Where(u => !u.OnBench).GroupBy(u => u.Id)
                    .Select(g => PreparedDefinition(state, g.First(), i)).ToArray();
                void Score(int n, int high, Counter counter)
                {
                    if (n >= 2) scores.Add((Math.Min(12, n * 12 / high), n, (int)counter + 1, i));
                }
                Score(units.Count(u => u.Element == Element.Earth), 4, Counter.Break);
                Score(units.Count(u => u.Element == Element.Void), 3, Counter.Guard);
                Score(units.Count(Goblin), 3, Counter.Toll);
            }
            int tie = Stream(state, "family").NextInt(2);
            int family = scores.OrderByDescending(x => x.score).ThenByDescending(x => x.count)
                .ThenBy(x => x.player ^ tie).ThenBy(x => x.family).FirstOrDefault().family;
            state.FamilyWins = won && family != 0 ? (family == state.LastFamily ? state.FamilyWins + 1 : 1) : 0;
            state.LastFamily = family;
        }

        private static string ExplainDefeat(CombatResult result)
        {
            if (result.EndReason == CombatEndReason.TimeLimit)
                return "Le temps a expiré avant la chute de l’ennemi.";
            int silence = result.SilencePercent();
            if (silence >= 25) return $"Le Silence a infligé {silence} % des dégâts subis.";
            var front = new HashSet<int>(result.Units.Where(u => u.Side == CombatSide.Player &&
                !u.IsSummon && u.StartRow == BoardRow.Front).Select(u => u.Id));
            int turns = 0, collapse = -1;
            foreach (var e in result.Events)
            {
                if (e.Type == CombatEventType.TurnStarted) turns++;
                if (e.Type == CombatEventType.UnitDied && front.Remove(e.Target) && front.Count == 0)
                    collapse = turns;
            }
            if (collapse >= 0 && collapse * 2 <= turns)
                return $"Ton premier rang est tombé après {collapse} tours sur {turns}.";
            int left = result.CountSurvivors(CombatSide.Enemy);
            return left == 1 ? "Un seul adversaire tenait encore debout, hors invocations." :
                $"À la défaite, {left} adversaires tenaient encore debout, hors invocations.";
        }

        // Une seule décision active par siège. Le placement initial reste stable même si le héros se déplace.
        public static CombatUnitInfo CombatHero(PlayerState player, CombatResult combat)
        {
            var hero = player.Units.Find(u => u.Hero && !u.OnBench);
            return hero == null ? null : combat.Units.FirstOrDefault(u => u.Side == CombatSide.Player &&
                !u.IsSummon && u.StartRow == hero.Row && u.StartColumn == hero.Column);
        }

        public CommandResult ApplyHold(RunState state, Command order, CombatResult current,
            IEnumerable<RunEnemy> enemies, out CombatResult future)
        {
            future = current;
            if (state.Phase != RunPhase.Combat || current == null || order.Kind != CommandKind.HoldUltimate ||
                order.Round != state.Round || order.Attempt != state.Attempt ||
                (uint)order.PlayerId >= state.Players.Length || order.FromAction < 1 || order.FromAction > current.ActionCount)
                return new CommandResult(CommandError.Phase, "Ordre périmé.");
            var player = state.Players[order.PlayerId];
            var hero = CombatHero(player, current);
            if (hero?.Definition.Ultimate == null || order.CancelHold != (player.HoldFrom > 0) ||
                order.FromAction < player.HoldFrom || current.Events.Any(e => e.ActionIndex < order.FromAction &&
                    (e.Type == CombatEventType.UltimateHeld && e.Actor == hero.Id ||
                     e.Type == CombatEventType.UnitDied && e.Target == hero.Id)))
                return new CommandResult(CommandError.Unit, "Retenue indisponible.");

            int previous = player.HoldFrom;
            player.HoldFrom = order.CancelHold ? 0 : order.FromAction;
            var revised = CombatSimulator.Run(BuildCombatSetup(state, enemies));
            int prefix = 0;
            while (prefix < current.Events.Count && current.Events[prefix].ActionIndex < order.FromAction) prefix++;
            if (!current.Events.Take(prefix).SequenceEqual(revised.Events.Take(prefix)))
            {
                player.HoldFrom = previous;
                return new CommandResult(CommandError.InvalidState, "Le début du combat a changé.");
            }
            future = revised;
            return new CommandResult(CommandError.None, null);
        }

        public CommandResult ApplyCombatResult(RunState state, CombatResult result)
        {
            if (state == null || state.Phase != RunPhase.Combat || result == null || !HasCombat(state))
                return new CommandResult(CommandError.Phase, "Aucun combat à résoudre.");
            var check = CheckCompatibility(state);
            if (!check.Success) return check;
            foreach (var player in state.Players) player.HoldFrom = 0;
            int killed = 0;
            int weight = 0;
            var pending = new List<EnemyWeight>(state.EnemyWeights);
            foreach (var enemy in result.Units)
            {
                if (enemy.Side != CombatSide.Enemy || enemy.IsSummon) continue;
                int index = pending.FindIndex(x => x.Row == enemy.StartRow && x.Column == enemy.StartColumn);
                if (index < 0) return new CommandResult(CommandError.InvalidState, "Position ennemie inconnue.");
                var entry = pending[index];
                pending.RemoveAt(index);
                if (enemy.IsAlive) weight = (int)Math.Min(10L, (long)weight + entry.Weight);
                else if (entry.GrantsLoot) killed++;
            }
            if (pending.Count != 0) return new CommandResult(CommandError.InvalidState, "Résultat incomplet.");

            AdvanceOaths(state, result);
            var line = Plan[state.Round];
            bool won = result.Outcome == CombatOutcome.Victory;
            int before = state.Veil;
            var room = CombatRoom(state);
            int xp = Experience(room);
            state.HeroXp = Math.Min(RunState.MaxHeroXp, state.HeroXp + xp);
            if (state.ChallengeMode > 0 && state.Rival != null) RememberPlan(state, won);
            state.Rival?.Finish(state.Round, result);
            state.Streak = won ? Math.Max(0, state.Streak) + 1 : Math.Min(0, state.Streak) - 1;
            state.Events.EndFight();
            if (!won)
            {
                int loss = VeilLoss(line, weight, result.Outcome == CombatOutcome.Draw);
                state.Veil = Math.Max(0, state.Veil - loss);
            }
            if (state.Rival != null && state.Veil > 0) ResolveRevenant(state, won);
            if (won)
            {
                // Une défaite peut aussi faire avancer la carte.
                switch (room)
                {
                    case RoomKind.MiniBoss: state.MiniBossWins++; break;
                    case RoomKind.FinalBoss: state.BossWins++; break;
                    case RoomKind.Elite: state.EliteWins++; break;
                }
                for (int i = 0; i < state.Players.Length; i++)
                    state.Players[i].Loot = PreviewLootIds(state, i);
                if (state.Round >= FinalRound)
                    foreach (var player in state.Players)
                        if (player.Loot.Count > 0 && (TryParseRelicOffer(player.Loot[0], out _) || player.Chest.Count < ChestSize)) Claim(state, player, 0);
            }
            // Balance dorée : +1 lueur par ennemi achevé par le porteur (max. +2 par combat).
            int[] scaleRewards = new int[state.Players.Length];
            for (int seat = 0; seat < state.Players.Length; seat++)
            {
                var bearers = state.Players[seat].Units.Where(u => !u.OnBench &&
                    u.Items.Any(x => ItemById(x.Id).Effects.Rule == ItemRule.GoldenScale)).ToArray();
                if (bearers.Length == 0) continue;
                var killerIds = new HashSet<int>();
                foreach (var u in result.Units)
                    if (u.Side == CombatSide.Player && !u.IsSummon &&
                        bearers.Any(b => b.Row == u.StartRow && b.Column == u.StartColumn))
                        killerIds.Add(u.Id);
                if (killerIds.Count == 0) continue;
                int kills = 0;
                foreach (var ev in result.Events)
                    if (ev.Type == CombatEventType.UnitDied && killerIds.Contains(ev.Actor) &&
                        ev.Target >= 0 && ev.Target < result.Units.Count && result.Units[ev.Target].Side == CombatSide.Enemy)
                        kills++;
                scaleRewards[seat] = Math.Min(2, kills);
            }
            state.DefeatCause = won ? "" : ExplainDefeat(result);
            bool ended = state.Veil == 0 || (won && state.Round >= FinalRound);
            if (!ended && won && line.Halt) state.Veil = Math.Min(VeilLimit(state.Threat), state.Veil + RunPlan.HaltHeal);
            state.History.Record(state, result, room, before);
            if (ended)
            {
                state.Phase = won ? RunPhase.Won : RunPhase.Lost;
                return Success();
            }

            if (won && line.Loot == LootKind.Relic)
                foreach (var player in state.Players) player.RelicPending = true;
            int reward = won && state.Rival != null &&
                Map(state).Audacious(state.Round, state.Rival.Teams[0].Door, state.Rival.Level)
                ? RivalTables.AudacityReward : 0;
            if (!won && line.Retry) state.Attempt++;
            else AdvanceRoom(state);
            int loot = won && line.Kind != RoundKind.Normal ? 3 : Math.Min(3, killed / 2);
            int bonus = reward + (won ? line.Bonus : 0);
            if (won && line.Halt && state.Round is 8 or 15) OfferRelics(state);
            PrepareArrival(state, loot, bonus, scaleRewards);
            return Success();
        }

        private void AdvanceRoom(RunState state)
        {
            foreach (var player in state.Players)
            {
                player.MerchantOffers = Array.Empty<string>();
                player.MerchantPrices = Array.Empty<int>();
            }
            if (state.Rival != null)
            {
                bool carryRoll = !HasCombat(state);
                int door = state.Rival.SelectedDoor;
                state.ReservedFamily = NextReservation(state, door);
                state.Route += (char)('0' + door);
                state.Rival.EnterDoor();
                var map = Map(state);
                if (map[state.Round + 1].Local == 1) Array.Clear(state.Rival.Spent, 0, 2);
                if (map.Audacious(state.Round + 1, door, state.Rival.Level))
                    state.Rival.Raise(state.Round + 1, "audace");
                ResolveRoom(state, map[state.Round + 1], door, carryRoll);
            }
            state.Round++;
            if (state.ChallengeMode > 0) state.Counters = ManorRules.ForRoom(state);
            state.Attempt = 0;
        }

        private void PrepareArrival(RunState state, int loot, int bonus, int[] scaleRewards)
        {
            if (state.Events.Pending != 0)
            {
                state.Events.Loot = loot;
                state.Events.Bonus = bonus;
                for (int seat = 0; seat < state.Players.Length; seat++)
                    state.Players[seat].Lueurs += scaleRewards[seat];
                state.Rival.Teams.RemoveAll(t => t.Round < state.Round);
                state.Phase = RunPhase.Preparation;
                foreach (var p in state.Players) { p.Ready = false; p.OfferedUnitId = 0; }
            }
            else Prepare(state, loot, bonus, extraBonus: scaleRewards);
        }
    }
}
