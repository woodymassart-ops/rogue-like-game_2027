using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    public sealed partial class RunEngine
    {
        public const int ColumnsPerPlayer = 5;
        public const int BenchSize = 6;
        private readonly Dictionary<string, CatalogUnit> _catalog;
        private readonly UnitDefinition[] _heroes, _catalogHeroes;
        private readonly Dictionary<string, ItemDefinition> _items;
        public ItemDefinition ItemById(string id) => _items[id];

        /// <summary>Prix d'achat effectif d'une recrue (#157 : Recrue d'avant-garde offre la 1re commune au round 1).</summary>
        public int UnitPrice(RunState state, PlayerState player, string id)
        {
            int cost = GetCost(id);
            if (state != null && state.Round == 1 && player != null &&
                string.IsNullOrEmpty(player.FirstPurchase) && cost == 1 &&
                player.Tree.HasDomain(CampChoice.Back))
                return 0;
            return cost;
        }

        private readonly string _fingerprint, _legacyFingerprint;
        public const int CurrentVersion = 15;
        private readonly (string shortRun, string longRun, string rival) _previousCatalog;
        private readonly RivalSettings _rival;
        private readonly string _rivalFingerprint;
        public RunPlan Plan { get; }
        public int MaxRank => Plan.MaxRank;

        /// <summary>Round dont la victoire termine la run (7 au prototype, 22 pour une run complète).</summary>
        public int FinalRound { get; }

        private readonly IReadOnlyList<string> _core;
        private readonly int _rotationSize;

        public RunEngine(IEnumerable<CatalogUnit> catalog, UnitDefinition hero = null, UnitDefinition secondHero = null,
            int finalRound = 7, IEnumerable<ItemDefinition> items = null, RivalSettings rival = null,
            (string shortRun, string longRun, string rival) previousCatalog = default,
            IReadOnlyList<string> core = null, int rotationSize = 0)
        {
            _core = core;
            _rotationSize = rotationSize;
            _previousCatalog = previousCatalog;
            _catalog = catalog.ToDictionary(x => x.Definition.Id, StringComparer.Ordinal);
            if (finalRound < 1) throw new ArgumentOutOfRangeException(nameof(finalRound));
            FinalRound = finalRound;
            Plan = finalRound > RunPlan.Prototype7.Rounds.Count ? RunPlan.Long22 : RunPlan.Prototype7;
            _catalogHeroes = new[] { hero, secondHero ?? hero };
            // Les anciens catalogues signent aussi la race narrative.
            _heroes = Array.ConvertAll(_catalogHeroes, u => HeroDefinition(u, default));
            // Les anciens appels sans sélection explicite gardent leur empreinte solo.
            // En duo, le partenaire par défaut quitte le stock commun avant le premier tirage.
            if (secondHero == null && Heroes.Index(hero?.Id) >= 0 &&
                _catalog.TryGetValue(hero.Id == "auron" ? "dagslys" : "auron", out var alternate))
                _heroes[1] = HeroDefinition(alternate.Definition, default);
            _items = ManorItems.All.ToDictionary(x => x.Id, StringComparer.Ordinal);
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (!_items.TryGetValue(item.Id, out var template) || item.Slot != template.Slot ||
                        item.Rarity != template.Rarity)
                        throw new ArgumentException("Objet incompatible avec le Manoir : " + item.Id, nameof(items));
                    _items[item.Id] = item;
                }
            }
            _rival = rival;
            if (rival != null && (finalRound == 22 || finalRound == 14)) _rivalFingerprint = Fingerprint(true, rival: true);
            _legacyFingerprint = Fingerprint(false);
            _fingerprint = Fingerprint(true);
            // Une somme de poids doit tenir dans NextInt.
            if (_catalog.Values.Sum(x => (long)x.Copies) > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(catalog));
        }

        // Les renommages d'affichage ne doivent pas invalider les sauvegardes : l'empreinte garde l'ancien nom.
        private static readonly Dictionary<string, string> FingerprintAliases = new Dictionary<string, string>
        {
            { "Auron Steinhart", "Aurun Steinhart" },
            { "Aurun", "Aurun Steinhart" },
        };

        private static string FingerprintName(string name) =>
            name != null && FingerprintAliases.TryGetValue(name, out var legacy) ? legacy : name;

        // Encodage déterministe, y compris les compétences et les invocations imbriquées.
        private string Fingerprint(bool includeItems, bool v3 = false, bool rival = false)
        {
            using var bytes = new MemoryStream();
            using var writer = new BinaryWriter(bytes);
            void WriteSkill(SkillDefinition skill)
            {
                writer.Write(skill != null);
                if (skill == null) return;
                // Conserver la clé de catalogue des sauvegardes antérieures au tutoiement.
                writer.Write(skill.Name == "À ton service" ? "À votre service" : skill.Name ?? "");
                writer.Write(skill.ExtraTargets);
                writer.Write(skill.Charges);
                writer.Write((int)skill.Trigger);
                writer.Write((int)skill.Targeting);
                writer.Write(skill.ManaCost);
                writer.Write(skill.ThresholdNumerator);
                writer.Write(skill.ThresholdDenominator);
                writer.Write(skill.ActionInterval);
                writer.Write(skill.TargetUnitId ?? "");
                WriteEffects(skill.Effects);
            }

            void WriteEffects(IReadOnlyList<SkillEffect> effects)
            {
                writer.Write(effects.Count);
                foreach (var e in effects)
                {
                    writer.Write((int)e.Kind);
                    writer.Write((int)e.Scope);
                    writer.Write(e.Percent);
                    writer.Write(e.Flat);
                    writer.Write(e.StatAmount);
                    writer.Write(e.StrongestOnly);
                    writer.Write(e.Count);
                    writer.Write((int)e.Placement);
                    writer.Write(e.CountsForVictory);
                    WriteUnit(e.SummonUnit);
                }
            }

            void WriteAwakening(AwakeningDefinition a)
            {
                writer.Write(a != null);
                if (a == null) return;
                writer.Write(a.Id);
                writer.Write(FingerprintName(a.Name));
                writer.Write((int)a.Slot);
                writer.Write((int?)a.Targeting ?? -1);
                writer.Write(a.ExtraTargets);
                writer.Write(a.ExtraCharges);
                writer.Write(a.DurationBonus);
                writer.Write(a.StartingMana);
                WriteEffects(a.ExtraEffects);
                WriteSkill(a.GrantedSkill);
            }

            void WriteUnit(UnitDefinition u)
            {
                writer.Write(u != null);
                if (u == null) return;
                writer.Write(u.Id);
                writer.Write(FingerprintName(u.Name));
                writer.Write((int)u.Race);
                writer.Write((int)u.Element);
                writer.Write(u.MaxHealth);
                writer.Write(u.Attack);
                writer.Write(u.Speed);
                writer.Write(u.Armor);
                writer.Write(u.MaxMana);
                writer.Write(u.StartingMana);
                writer.Write(u.CritChancePercent);
                writer.Write(u.ManaPerAttack ?? -1);
                writer.Write(u.ManaPerHitTaken ?? -1);
                writer.Write((int?)u.PreferredRow ?? -1);
                WriteSkill(u.Offensive);
                WriteSkill(u.Defensive);
                WriteSkill(u.Ultimate);
                WriteSkill(u.Periodic);
                WriteSkill(u.OnDeath);
                if (u.PhaseTwo != null)
                {
                    writer.Write("phase2");
                    writer.Write(u.PhaseThreshold);
                    WriteSkill(u.PhaseTwo);
                }
            }

            writer.Write(FinalRound);
            foreach (var hero in _catalogHeroes) WriteUnit(hero);
            foreach (var entry in _catalog.Values.OrderBy(x => x.Definition.Id, StringComparer.Ordinal))
            {
                writer.Write(entry.Cost);
                writer.Write(entry.Copies);
                WriteUnit(entry.Definition);
                writer.Write(entry.Awakenings.Count);
                foreach (var awakening in entry.Awakenings) WriteAwakening(awakening);
                WriteAwakening(entry.Transcendence);
            }
            if (includeItems)
            {
                foreach (var item in ManorItems.All)
                {
                    if (v3 && item.Id == "plume") break;
                    if (!rival && ManorItems.IsEngine(item.Rarity)) continue;
                    var e = ItemById(item.Id).Effects;
                    writer.Write(item.Id);
                    writer.Write((int)item.Slot);
                    writer.Write((int)item.Rarity);
                    writer.Write(e.Attack);
                    writer.Write(e.Health);
                    writer.Write(e.Armor);
                    writer.Write(e.Mana);
                    writer.Write(e.OffensiveMana);
                    writer.Write(e.FirstAdvance);
                    writer.Write(e.Recovery);
                    writer.Write(e.LowHealthMana);
                    writer.Write(e.SpecialBearer ?? "");
                    writer.Write(e.ExtraAttack);
                    writer.Write(e.NormalUltimate);
                    writer.Write(e.HalfStun);
                    writer.Write((int)e.Priority);
                    if (e.Rule != ItemRule.None) writer.Write((int)e.Rule);
                }
            }
            if (rival)
            {
                WriteRivalTables(writer);
                foreach (var id in Plan.Rounds.SelectMany(r => r.Wave.Select(c => c.id))
                    .Concat(RivalTables.Ids).Distinct().OrderBy(id => id, StringComparer.Ordinal))
                    WriteUnit(_rival.Lookup(id));
            }
            writer.Flush();
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(bytes.ToArray()));
        }

        private CommandResult CheckCompatibility(RunState state)
        {
            if (state == null || state.Version != CurrentVersion)
                return new CommandResult(CommandError.Version, "Version de sauvegarde incompatible.");
            if (state.Rival != null && (_rivalFingerprint == null || state.Rival.Level != _rival.Level) ||
                state.CatalogFingerprint != (state.Rival == null ? _fingerprint : _rivalFingerprint))
                return new CommandResult(CommandError.Catalog, "Catalogue ou héros différent de la sauvegarde.");
            return Success();
        }

        // À appeler après désérialisation, avant de reprendre la partie.
        public CommandResult ValidateLoad(RunState state)
        {
            // Les commandes de retenue v14 référencent la frise sans déplacements.
            if (state?.Version == 14 && state.Phase != RunPhase.Combat) state.Version = CurrentVersion;
            bool previous = state?.Version is >= 5 and <= 13;
            if (previous && state.Players != null)
            {
                bool rival = state.Rival?.Advanced > 0;
                string old = rival ? _previousCatalog.rival : FinalRound == 7 ? _previousCatalog.shortRun : _previousCatalog.longRun;
                if (old != null && state.CatalogFingerprint == old)
                    state.CatalogFingerprint = rival ? _rivalFingerprint : _fingerprint;
                foreach (var player in state.Players)
                {
                    if (player?.Units == null) continue;
                    foreach (var unit in player.Units)
                    {
                        if (unit == null || unit.Hero) continue;
                        if (unit.Stars == 2)
                        {
                            unit.Awakening = 0;
                            unit.PendingAwakening = false;
                        }
                        if (unit.Stars == 3 && unit.Awakening == 0 && AwakeningOptions(unit.Id).Count > 0)
                        {
                            unit.PendingAwakening = !player.Ready;
                            if (player.Ready) unit.Awakening = 1;
                        }
                    }
                }
                if (state.Version == 13) state.Version = CurrentVersion;
            }
            if (state?.Version < 13 && state.Players != null)
            {
                if (state.Version < 12)
                {
                    state.RelicPool = 0;
                    foreach (var old in state.Players.Where(x => x != null))
                    {
                        old.ExpeditionRelics = new List<ExpeditionRelic>();
                        old.RelicChoices = Array.Empty<ExpeditionRelic>();
                    }
                }
                state.EngineItemPool = DefaultEnginePool(state.RelicPool);
                foreach (var old in state.Players.Where(x => x != null))
                {
                    old.QueuedLoot ??= new List<string>();
                    old.MerchantOffers ??= Array.Empty<string>();
                    old.MerchantPrices ??= Array.Empty<int>();
                }
                if (state.Version is 11 or 12) state.Version = CurrentVersion;
            }
            if (state?.Version <= 10 && state.Events != null)
            {
                state.Events.LegacyRoom = state.Events.Pending != 0;
                state.Events.Observer = 0;
            }
            if (state?.Version == 10) state.Version = CurrentVersion;
            if (state != null && state.Version < 10)
            {
                state.ChallengeMode = 0;
                state.Counters = Array.Empty<Counter>();
                if (state.Players != null)
                    foreach (var legacy in state.Players)
                        if (legacy != null)
                        {
                            legacy.Pacts = new List<Pact>();
                            legacy.Choices = Array.Empty<Pact>();
                            legacy.Debt = legacy.PactVote = 0;
                        }
                if (state.Version == 9) state.Version = CurrentVersion;
            }
            if (state?.Version == 8 || state?.Version == 7 || state?.Version == 6 || state?.Version == 5)
            {
                if (state.Rival != null && state.Rival.Advanced > 0)
                    return new CommandResult(CommandError.Version, "Ancienne carte incompatible.");
                state.Version = CurrentVersion;
            }
            // La sérialisation inline de Unity peut matérialiser un objet vide à la place de null.
            if (state?.Version == CurrentVersion && state.CatalogFingerprint == _fingerprint &&
                state.Rival?.Advanced == 0 && !(state.Rival.Sides?.Length > 0)) state.Rival = null;
            if (state?.Version == 4)
            {
                if (state.CatalogFingerprint != _fingerprint) return new CommandResult(CommandError.Catalog, "Catalogue incompatible.");
                state.Rival = null;
                state.Version = CurrentVersion;
            }
            bool migrate = state?.Version == 2 || state?.Version == 3;
            var check = migrate ? Success() : CheckCompatibility(state);
            if (migrate && state.CatalogFingerprint != (state.Version == 2 ? _legacyFingerprint : Fingerprint(true, true)) && state.CatalogFingerprint != _fingerprint)
                return new CommandResult(CommandError.Catalog, "Ancien catalogue incompatible.");
            if (!check.Success) return check;
            var invalid = new CommandResult(CommandError.InvalidState, "Sauvegarde incomplète ou incohérente.");
            if (state.Round < 1 || state.Round > FinalRound ||
                (uint)state.StarsVariant > 3 || (uint)state.RetryVariant > 3 ||
                (uint)state.HeroXp > RunState.MaxHeroXp || state.Attempt < 0 || state.Players == null || state.Players.Length < 1 || state.Players.Length > 2 ||
                state.Reserve == null || state.Reserve.Length != _catalog.Count || state.EnemyWeights == null ||
                state.Reserve.Any(x => x?.Id == null || !_catalog.TryGetValue(x.Id, out var item) ||
                    x.Remaining < 0 || x.Remaining > item.Copies) ||
                state.Reserve.Select(x => x.Id).Distinct().Count() != _catalog.Count) return invalid;
            bool Active(string id) => _catalog.ContainsKey(id) &&
                (!(state.Roster?.Length > 0) || state.Roster.Contains(id));
            if (state.Roster?.Length > 0 &&
                (state.Roster.Distinct().Count() != state.Roster.Length ||
                 state.Roster.Any(id => id == null || !_catalog.ContainsKey(id) ||
                     state.Players.Length == 2 && id == _heroes[1]?.Id) ||
                 state.Reserve.Any(s => s.Remaining != 0 && !Active(s.Id)))) return invalid;
            if (!ValidOaths(state)) return invalid;
            bool Available(string id) => Active(id) && state.Oaths?.Any(o => o.Id == id && !o.Open) != true;
            state.History ??= new RunHistory();
            if (!state.History.Valid(state.Round, VeilLimit(state.Threat))) return invalid;
            bool Family(int id) => id == 0 || id == (int)Counter.Break + 1 ||
                id == (int)Counter.Guard + 1 || id == (int)Counter.Toll + 1;
            foreach (var player in state.Players)
                if (player != null && player.Tree.HasLegacy && !player.Tree.MigrateLegacy(out _))
                    return invalid;
            if ((uint)state.Threat > 5 || state.Threat > 0 && state.ChallengeMode != ChallengeFor(state.Threat) ||
                state.Discovery && (state.Players.Length != 1 || state.Threat != 0 || state.ChallengeMode != 0) ||
                state.Players.Any(p => p == null || !p.Tree.Valid) ||
                (uint)state.ChallengeMode > 2 || state.Counters == null ||
                !Family(state.ReservedFamily) || !Family(state.LastFamily) || !Family(state.RevealFamily) ||
                state.ChallengeMode == 0 && state.Counters.Length != 0 ||
                state.ChallengeMode > 0 && !state.Counters.SequenceEqual(ManorRules.ForRoom(state))) return invalid;
            if (!ValidRelics(state)) return invalid;
            if (state.Players.Any(p => p?.Pacts == null || p.Choices == null || !p.Camp.Valid)) return invalid;
            for (int i = 0; i < state.Players.Length; i++)
            {
                var p = state.Players[i];
                if (p.Units == null || p.Units.Count(u => u?.Hero == true) != (_heroes[i] == null ? 0 : 1))
                    return invalid;
                var occupied = new HashSet<(BoardRow, int)>();
                var bench = new HashSet<int>();
                foreach (var unit in p.Units)
                {
                    if (unit == null) return invalid;
                    if (unit.OnBench)
                    {
                        if (unit.Hero || (uint)unit.Column >= BenchSize || !bench.Add(unit.Column)) return invalid;
                        continue;
                    }
                    if ((uint)(unit.Column - i * ColumnsPerPlayer) >= ColumnsPerPlayer ||
                        (uint)unit.Row > 1 || !occupied.Add((unit.Row, unit.Column))) return invalid;
                }
                if (state.ChallengeMode != 2 && p.Pacts.Count != 0 ||
                    p.Pacts.Count > 3 || p.Pacts.Distinct().Count() != p.Pacts.Count ||
                    p.Pacts.Any(x => !Enum.IsDefined(typeof(Pact), x)) || (uint)p.Debt > 3 ||
                    p.Debt > 0 && !p.Pacts.Contains(Pact.Credit) ||
                    (uint)p.PactVote > p.Choices.Length ||
                    p.PactVote != 0 && (state.Round != 8 || state.Players.Length != 2) ||
                    p.Choices.Length > 0 && (state.ChallengeMode != 2 || state.Phase != RunPhase.Preparation ||
                        state.Round is not (1 or 8 or 15) || p.Ready || !p.Choices.SequenceEqual(PactOffers(state, i)))) return invalid;
                if (state.ChallengeMode == 2 && state.Events?.Pending == 0 &&
                    p.Pacts.Count + (p.Choices.Length > 0 ? 1 : 0) != Plan[state.Round].Act) return invalid;
                if (p.HoldFrom < 0 || p.HoldFrom > 0 && (state.Phase != RunPhase.Combat ||
                    !p.Units.Any(u => u != null && u.Hero && !u.OnBench))) return invalid;
                if (p.Rank < 1 || p.Rank > MaxRank || p.Relics == null || p.Offers?.Length != PlayerState.ShopSlots || p.Locked?.Length != PlayerState.ShopSlots ||
                    (!string.IsNullOrEmpty(p.RequestedCopy) && !_catalog.ContainsKey(p.RequestedCopy)) ||
                    (state.Players.Length == 1 && (p.RelayUsed || !string.IsNullOrEmpty(p.RequestedCopy))) ||
                    (p.OfferedUnitId != 0 && (!p.RelayUsed || !p.Units.Any(u => u != null &&
                        u.InstanceId == p.OfferedUnitId && u.OnBench && !u.Hero && !u.PendingAwakening))) ||
                    (p.ShopRandom.Increment & 1) == 0 ||
                    p.Offers.Any(id => !string.IsNullOrEmpty(id) && !Available(id)) ||
                    p.Units.Any(u => u?.Id == null || u.Stars < 1 || u.Stars > 3 ||
                        (uint)u.GrantedCopies >= RivalTables.Copies(u.Stars) || !AwakeningCoherent(u) || (p.Ready && u.PendingAwakening) ||
                        (u.Hero ? _heroes[i]?.Id != u.Id ||
                            (Heroes.Index(u.Id) >= 0 && p.Tree.Hero != Heroes.Index(u.Id)) : !Available(u.Id)))) return invalid;
            }
            if (migrate)
            {
                state.Rival = null;
                if (state.Version == 2 && !MigrateItems(state)) return invalid;
                foreach (var p in state.Players)
                    if (p.Rank == 5 && MaxRank > 5) p.UpgradeCost = RunPlan.Ranks[p.Rank].cost;
                state.Attempt = 0;
                state.Version = CurrentVersion;
                state.CatalogFingerprint = _fingerprint;
            }
            if (state.Rival == null) state.Events = new MysteryState();
            if (!ValidItems(state) || !ValidEvents(state) || !ValidRival(state)) return invalid;
            if (!previous && state.Phase == RunPhase.Combat && !HasCombat(state)) return invalid;
            if (previous)
            {
                state.HeroXp = 0;
                for (int r = 1; r < state.Round; r++)
                {
                    RoomKind kind = state.Rival == null ? FixedRoom(r) : Map(state)[r].Doors[state.Route[r - 1] - '0'];
                    state.HeroXp = Math.Min(RunState.MaxHeroXp, state.HeroXp + Experience(kind));
                }
                if (state.Phase == RunPhase.Combat && !HasCombat(state))
                {
                    state.Phase = RunPhase.Preparation;
                    state.EnemyWeights = Array.Empty<EnemyWeight>();
                    foreach (var p in state.Players) p.Ready = false;
                }
            }
            if (_core != null && !(state.Roster?.Length > 0))
            {
                // v14 avant #179 : ne restituer que les stocks écartés par l’ancienne rotation.
                string partner = state.Players.Length == 2 ? _heroes[1]?.Id : null;
                var old = RotationIds(state.Seed, false, partner);
                if (state.Discovery) old.UnionWith(RotationIds(state.Seed, true));
                state.Roster = state.Reserve.Select(s => s.Id).Where(id => id != partner).ToArray();
                foreach (var stock in state.Reserve)
                    if (stock.Id != partner && !old.Contains(stock.Id) && stock.Remaining == 0 &&
                        !state.Players.Any(p => p.Offers.Contains(stock.Id) || p.Units.Any(u => u.Id == stock.Id)))
                        stock.Remaining = _catalog[stock.Id].Copies;
            }
            foreach (var p in state.Players) SyncRelics(p);
            return Success();
        }

        // ★, ★★ et héros : aucun Éveil. ★★★ : un choix parmi les options, ou une attente, jamais les deux.
        private bool AwakeningCoherent(RunUnit u)
        {
            int options = u.Hero || u.Stars < 3 ? 0 : AwakeningOptions(u.Id).Count;
            if (u.Awakening < 0 || u.Awakening > options) return false;
            return u.PendingAwakening ? options > 0 && u.Awakening == 0 : options == 0 || u.Awakening > 0;
        }

        public int VeilLimit(int threat) => Plan.VeilMax - (threat >= 1 ? 2 : 0);
        private static int ChallengeFor(int threat) => threat >= 5 ? 2 : threat >= 3 ? 1 : 0;

        public RunState Create(ulong seed, int playerCount = 1, int challengeMode = 0, int threat = 0, bool discovery = false, int relicPool = 0, int engineItemPool = -1,
            int starsVariant = 0, int retryVariant = 0, bool legacyRotation = false)
        {
            if ((uint)threat > 5) throw new ArgumentOutOfRangeException(nameof(threat));
            if (threat > 0) challengeMode = ChallengeFor(threat);
            if (playerCount != 1 && playerCount != 2)
                throw new ArgumentOutOfRangeException(nameof(playerCount));
            bool activeDiscovery = discovery && playerCount == 1 && threat == 0 && challengeMode == 0;
            if ((uint)starsVariant > 3 || (uint)retryVariant > 3) throw new ArgumentOutOfRangeException();
            var state = new RunState
            {
                StarsVariant = starsVariant, RetryVariant = retryVariant,
                Version = CurrentVersion,
                Threat = threat, Veil = VeilLimit(threat),
                Discovery = activeDiscovery,
                CatalogFingerprint = _rivalFingerprint ?? _fingerprint,
                Seed = seed, ChallengeMode = challengeMode,
                Players = new PlayerState[playerCount],
                Reserve = _catalog.Values.OrderBy(x => x.Definition.Id, StringComparer.Ordinal)
                    .Select(x => new Stock { Id = x.Definition.Id, Remaining = x.Copies }).ToArray()
            };
            if (playerCount == 2 && _heroes[1] != null)
                foreach (var stock in state.Reserve)
                    if (stock.Id == _heroes[1].Id) stock.Remaining = 0;
            state.Roster = legacyRotation ? null : ExpeditionRoster(seed, playerCount);
            if (state.Roster != null) state.Oaths = DrawOaths(state);
            Rotate(state);
            for (int i = 0; i < playerCount; i++)
            {
                var player = new PlayerState { UpgradeCost = RunPlan.Ranks[1].cost };
                state.Players[i] = player;
                if (_heroes[i] != null)
                {
                    player.Tree.Hero = Math.Max(0, Heroes.Index(_heroes[i].Id));
                    player.Units.Add(new RunUnit
                    {
                        Id = _heroes[i].Id, Hero = true, Row = _heroes[i].PreferredRow ?? BoardRow.Front,
                        InstanceId = state.NextUnitId++, Column = i * ColumnsPerPlayer
                    });
                }
                Starter(state, player);
            }
            if (_rivalFingerprint != null)
            {
                state.Rival = RivalDirector.Start(_rival, playerCount);
                state.Route = "0";
            }
            AdvanceOaths(state);
            BeginExpedition(state, relicPool, engineItemPool);
            Prepare(state, 0);
            return state;
        }

        public static int Income(int round, int savings, int streak, int loot)
            => Income(RunPlan.Long22[round], savings, streak, loot);

        private static int Income(RoundPlan line, int savings, int streak, int loot, bool purse = false)
        {
            int basis = line.BaseIncome;
            int length = Math.Abs(streak);
            return basis + Interest(savings, purse) + Math.Min(3, loot)
                + (streak > 0 ? 1 : 0) + (length >= 4 ? 2 : length >= 2 ? 1 : 0);
        }

        private static Pcg32 Stream(RunState state, string key) =>
            new Pcg32(state.Seed, 0).Fork(FormattableString.Invariant($"{key}/round-{state.Round}") +
                (state.Attempt > 0 ? FormattableString.Invariant($"/try-{state.Attempt}") : ""));

        // Point d'entrée des simulations hors combat. Le jeu avance uniquement dans Prepare.
        public void AdvanceRival(RunState state, int through)
        {
            if (state?.Rival == null || !CheckCompatibility(state).Success)
                throw new ArgumentException("Rival absent ou incompatible.", nameof(state));
            if (through < state.Rival.Advanced || through > FinalRound)
                throw new ArgumentOutOfRangeException(nameof(through));
            RivalDirector.Advance(this, _rival, state, through);
        }

        /// <summary>Unités ★★★ déployées qui paieront l'entretien au prochain revenu (duo contre le Rival), sinon 0.</summary>
        public static int UpkeepUnits(RunState state, PlayerState player) =>
            state.Rival != null && state.Players.Length == 2 ? player.Units.Count(u => !u.OnBench && u.Stars == 3) : 0;

        /// <summary>Entretien brut, avant le plancher de revenu protégé.</summary>
        public static int UpkeepCost(RunState state, PlayerState player) => RivalTables.DuoUpkeep * UpkeepUnits(state, player);

        private static int NextReservation(RunState state, int door)
        {
            if (state.RevealFamily == 0 || state.Rival == null) return 0;
            int interest = state.RevealInterest;
            if (state.RevealWins >= 3 || interest >= 4 ||
                interest >= 2 && new Pcg32(state.Seed, 0).Fork(FormattableString.Invariant($"reserve/{state.Round}/{door}")).NextInt(2) == 1)
                return state.RevealFamily;
            return 0;
        }

        public static bool ReservedFor(RunState state, int door) => NextReservation(state, door) != 0;

        public static Counter[] PreviewCounters(RunState state, int door) => state.ChallengeMode == 0
            ? Array.Empty<Counter>() : ManorRules.Draw(state.Seed, state.Round + 1, door, NextReservation(state, door));

        private void Prepare(RunState state, int loot, int bonus = 0, int sleeper = -1, int[] extraBonus = null)
        {
            if (state.Rival != null && state.Attempt == 0)
                AdvanceRival(state, Math.Min(FinalRound, state.Round + 1));
            state.Phase = RunPhase.Preparation;
            if (state.ChallengeMode > 0)
            {
                state.Counters = ManorRules.ForRoom(state);
                state.RevealFamily = state.LastFamily;
                state.RevealWins = state.FamilyWins;
                state.RevealInterest = state.Rival?.Interest ?? 0;
            }
            state.EnemyWeights = Array.Empty<EnemyWeight>();
            // Les deux étals rendent leurs offres avant le premier tirage.
            for (int pi = 0; pi < state.Players.Length; pi++)
            {
                var player = state.Players[pi];
                Release(state, player);
                player.Ready = false;
                player.RelayUsed = false;
                player.OfferedUnitId = 0;
                player.RequestedCopy = null;
                player.BonusFreeRolls = state.Compensation ? 1 : 0;
                if (state.Round is 8 or 15 && player.Tree.HasDomain(CampChoice.Assault))
                    player.FreeRoll = true;
                player.BellRolls = 0;
                player.BellSales = 0;
                player.BellAttack = 0;
                player.BellHealth = 0;
                int income = Income(Plan[state.Round], player.Pacts.Contains(Pact.Credit) ? 0 : player.Lueurs, state.Streak, loot,
                    player.ExpeditionRelics.Contains(ExpeditionRelic.CollectorPurse));
                if (state.Rival != null && state.Players.Length == 2)
                {
                    int upkeep = UpkeepCost(state, player);
                    int floor = sleeper >= 0 && state.Players[sleeper] == player
                        ? Plan[state.Round].BaseIncome : RivalTables.ProtectedIncome;
                    income -= Math.Min(upkeep, Math.Max(0, income - floor));
                }
                int seatExtra = extraBonus != null && pi < extraBonus.Length ? extraBonus[pi] : 0;
                player.Lueurs += income + bonus + seatExtra + state.CompensationLights - (state.Threat >= 4 && (sleeper < 0 || state.Players[sleeper] != player) ? 1 : 0);
                if (sleeper >= 0 && state.Players[sleeper] == player) player.Lueurs -= Plan[state.Round].BaseIncome;
                if (state.Round > 1 && !player.Upgraded && player.Rank < MaxRank)
                    player.UpgradeCost = Math.Max(RunPlan.Ranks[player.Rank].floor, player.UpgradeCost - 1);
                int payment = Math.Min(player.Debt, Math.Max(0, player.Lueurs));
                player.Debt -= payment;
                player.Lueurs -= payment;
                player.Upgraded = false;
            }
            for (int i = 0; i < state.Players.Length; i++)
            {
                int id = state.Round % 2 == 1 ? i : state.Players.Length - 1 - i;
                var player = state.Players[id];
                player.ShopRandom = Stream(state, FormattableString.Invariant($"shop/p{id}")).GetState();
                if (state.ChallengeMode == 2 && state.Round is 1 or 8 or 15 &&
                    player.Pacts.Count < Plan[state.Round].Act)
                    player.Choices = PactOffers(state, id);
                else if (player.RelicChoices.Length == 0 || state.Players.Length == 2) OpenShop(state, player);
            }
        }

        private static Pact[] PactOffers(RunState state, int id) =>
            state.Round == 8 && state.Players.Length == 2
                ? ManorRules.Offer(state.Seed, 8, 2, state.Players.SelectMany(p => p.Pacts))
                : ManorRules.Offer(state.Seed, state.Round, id, state.Players[id].Pacts);

        private void OpenShop(RunState state, PlayerState player)
        {
            if (player.Pacts.Contains(Pact.Deposit))
            {
                Array.Clear(player.Locked, 0, player.Locked.Length);
                Release(state, player);
                var stock = state.Reserve.FirstOrDefault(x => x.Id == player.FirstPurchase && x.Remaining > 0);
                if (stock != null)
                {
                    stock.Remaining--;
                    player.Locked[0] = true;
                    player.Offers[0] = stock.Id;
                }
            }
            player.FirstPurchase = "";
            Fill(state, player);
            Array.Clear(player.Locked, 0, player.Locked.Length);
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
            var rng = new Pcg32(player.ShopRandom);
            var allowed = ShopFilter(state);
            // Avec 32 recrues, le solo a besoin de la pondération des doublons dès la première partie.
            bool weighted = state.WeightedShop || state.Roster?.Length > 0 && state.Players.Length == 1;
            for (int i = 0; i < player.Offers.Length; i++)
                if (!player.Locked[i]) player.Offers[i] = Draw(state.Reserve, player.Rank, rng, GetCost, allowed,
                    Plan[state.Round].Act, weighted ? player : null, state.Oaths?.Length > 0 && state.Players.Length == 1);
            player.ShopRandom = rng.GetState();
        }

        /// <summary>Plafond par coût de l’acte 1 Découverte et des anciens journaux.</summary>
        public const int RotationPerCost = 6;

        /// <summary>Quatre familles lisibles retenues en Acte 1 du mode Découverte (#125).</summary>
        public static readonly string[] DiscoveryFamilies = { "terre", "celeste", "neant", "gobelins" };

        /// <summary>Indique si une recrue appartient à l'une des quatre familles du mode Découverte.</summary>
        public static bool IsDiscoveryUnit(UnitDefinition unit) => unit != null && (
            unit.Element == Element.Earth ||
            CombatFamilies.HaloMember(unit) ||
            CombatFamilies.VoidMember(unit) ||
            Goblin(unit));

        /// <summary>Vrai pendant l'Acte 1 d'une partie en mode Découverte ; à partir de l'Acte 2 tout revient à la normale.</summary>
        public bool IsDiscoveryAct(RunState state) => state != null && state.Discovery && Plan[state.Round].Act == 1;

        private static readonly Func<UnitDefinition, bool>[] Families =
        {
            u => u.Element == Element.Earth, CombatFamilies.VoidMember, CombatFamilies.HaloMember,
            Goblin, CombatFamilies.SpiritMember, u => CombatFamilies.Has(CombatFamilies.Atelier, u),
            u => CombatFamilies.Has(CombatFamilies.Chope, u), u => CombatFamilies.Has(CombatFamilies.Ordre, u),
            u => CombatFamilies.Has(CombatFamilies.Reflets, u), u => CombatFamilies.Has(CombatFamilies.Labyrinthe, u)
        };

        // Retirer dans un ordre aléatoire évite les relances sans borne sur les familles rares.
        public string[] ExpeditionRoster(ulong seed, int players)
        {
            if (_core == null) return null;
            var active = _catalog.Values.Where(x => x.Cost > 0 && (players != 2 || x.Definition.Id != _heroes[1]?.Id))
                .OrderBy(x => x.Definition.Id, StringComparer.Ordinal).ToList();
            var candidates = active.Where(x => !_core.Contains(x.Definition.Id)).ToList();
            var rng = new Pcg32(seed, 0).Fork("expedition");
            int size = _core.Count + _rotationSize;
            int epics = active.Count(x => x.Cost == 4) > 3 ? 3 : 2;
            bool Valid() => active.Count(x => x.Cost == 4) >= epics && active.Any(x => x.Cost == 5) &&
                Families.All(match => active.Count(x => match(x.Definition)) >= 4);
            while (active.Count > size && candidates.Count > 0)
            {
                // Conserver des places pour les coûts inférieurs dans les rotations riches en légendaires.
                var pool = candidates;
                if (active.Count(x => x.Cost == 5) - 4 >= active.Count - size)
                {
                    var legends = candidates.FindAll(x => x.Cost == 5);
                    if (legends.Count > 0) pool = legends;
                }
                else if (active.Count(x => x.Cost == 4) - 4 >= active.Count - size)
                {
                    var surplus = candidates.FindAll(x => x.Cost == 4);
                    if (surplus.Count > 0) pool = surplus;
                }
                var unit = pool[rng.NextInt(pool.Count)];
                candidates.Remove(unit);
                int index = active.IndexOf(unit);
                active.RemoveAt(index);
                if (!Valid()) active.Insert(index, unit);
            }
            if (active.Count != size || !Valid() || !_core.All(id => active.Any(x => x.Definition.Id == id)))
                throw new InvalidOperationException("Composition du roster impossible.");
            return active.Select(x => x.Definition.Id).ToArray();
        }

        private HashSet<string> ShopFilter(RunState state)
        {
            if (state.Roster?.Length > 0)
            {
                var allowed = IsDiscoveryAct(state) ? RotationIds(state.Seed, true, roster: state.Roster) :
                    new HashSet<string>(state.Roster, StringComparer.Ordinal);
                if (state.Oaths != null)
                    foreach (var oath in state.Oaths)
                        if (!oath.Open) allowed.Remove(oath.Id);
                return allowed;
            }
            return state.Discovery ? RotationIds(state.Seed, IsDiscoveryAct(state)) : null;
        }

        /// <summary>Recrues autorisées en boutique au round courant.</summary>
        public IReadOnlyCollection<string> ShopPool(RunState state) =>
            state.Roster?.Length > 0 ? ShopFilter(state) :
            RotationIds(state.Seed, IsDiscoveryAct(state), state.Players.Length == 2 ? _heroes[1]?.Id : null);

        internal HashSet<string> RotationIds(ulong seed, bool discoveryAct, string excluded = null, string[] roster = null)
        {
            var rng = new Pcg32(seed, 0).Fork(discoveryAct ? "rotation-discovery" : "rotation");
            var ordered = _catalog.Values.OrderBy(x => x.Definition.Id, StringComparer.Ordinal)
                .Where(x => x.Cost > 0 && x.Definition.Id != excluded && (roster == null || roster.Contains(x.Definition.Id)));
            if (discoveryAct)
            {
                var filtered = ordered.Where(x => IsDiscoveryUnit(x.Definition)).ToList();
                if (filtered.Count > 0) ordered = filtered;
            }
            var allowed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in ordered.GroupBy(x => x.Cost))
            {
                var ids = group.Select(x => x.Definition.Id).ToList();
                while (ids.Count > RotationPerCost)
                {
                    int i = rng.NextInt(ids.Count);
                    ids.RemoveAt(i);
                }
                foreach (var id in ids) allowed.Add(id);
            }
            return allowed;
        }

        private void Rotate(RunState state)
        {
            if (state.Roster?.Length > 0)
            {
                foreach (var stock in state.Reserve)
                    if (!state.Roster.Contains(stock.Id)) stock.Remaining = 0;
                return;
            }
            if (!state.Discovery)
            {
                var rng = new Pcg32(state.Seed, 0).Fork("rotation");
                foreach (var group in state.Reserve.Where(x => x.Remaining > 0 && GetCost(x.Id) > 0).GroupBy(x => GetCost(x.Id)))
                {
                    var stocks = group.ToList();
                    while (stocks.Count > RotationPerCost)
                    {
                        int i = rng.NextInt(stocks.Count);
                        stocks[i].Remaining = 0;
                        stocks.RemoveAt(i);
                    }
                }
                return;
            }
            var act1 = RotationIds(state.Seed, true);
            var act2 = RotationIds(state.Seed, false);
            foreach (var stock in state.Reserve)
                if (!act1.Contains(stock.Id) && !act2.Contains(stock.Id))
                    stock.Remaining = 0;
        }

        public static string Draw(Stock[] pool, int rank, Pcg32 rng, Func<string, int> price, HashSet<string> allowed = null, int act = 1, PlayerState owner = null, bool soloOaths = false)
        {
            // Demi-copies pour les poids 1 / 1,5 / 2. La réserve reste en copies réelles.
            int Weight(Stock stock)
            {
                if (owner == null) return stock.Remaining;
                bool owned = owner.Units.Any(u => !u.Hero && u.Id == stock.Id);
                // #182 : doublons solo à ×1,5 jusqu’à l’acte III, puis ×2 sauf communes et rares.
                bool light = act == 1 || soloOaths && (act == 2 || price(stock.Id) is 1 or 3);
                return checked(stock.Remaining * (!owned ? 2 : light ? 3 : 4));
            }
            var (_, _, common, uncommon) = RunPlan.Ranks[rank - 1];
            int roll = rng.NextInt(100);
            // La baisse des communes alimente les rares. Les deux derniers paliers
            // prennent leurs points sur les peu communes, sans changer le nombre de tirages.
            int legendary = act >= 3 ? rank : 0;
            int epic = act >= 2 ? rank + (act == 3 ? 2 : 0) : 0;
            if (act >= 2) common = Math.Max(5, common - 14);
            int cost = roll >= 100 - legendary ? 5 : roll >= 100 - legendary - epic ? 4 :
                roll < common ? 1 : roll < common + uncommon - epic - legendary ? 2 : 3;
            for (; cost >= 1; cost--)
            {
                int total = 0;
                foreach (var stock in pool)
                    if (price(stock.Id) == cost && (allowed == null || allowed.Contains(stock.Id))) total = checked(total + Weight(stock));
                if (total == 0) continue;
                int index = rng.NextInt(total);
                foreach (var stock in pool)
                {
                    if (price(stock.Id) != cost || (allowed != null && !allowed.Contains(stock.Id))) continue;
                    int weight = Weight(stock);
                    if (index < weight)
                    {
                        stock.Remaining--;
                        return stock.Id;
                    }
                    index -= weight;
                }
            }
            return "";
        }

        // Mutation sur succès uniquement. Les commandes refusées ne consomment aucun tirage.
        private static CommandResult Success() => new CommandResult(CommandError.None, null);

        public int GetCost(string id) => _catalog[id].Cost;

        public int SellValue(RunUnit unit)
        {
            if (unit == null || unit.Hero || unit.Id == null || !_catalog.TryGetValue(unit.Id, out var entry)) return 0;
            // Deux paires de communes dès R8 : quatre copies réelles sur les neuf de la 3★.
            if (entry.Cost == 1 && unit.Stars == 3 && unit.GrantedCopies == 5) return 4;
            return SalePrice(unit.Stars, entry.Cost);
        }

        internal static int SalePrice(int stars, int cost)
        {
            return stars switch { 1 => Math.Max(1, cost - 1), 2 => cost * 2, 3 => cost * 6, _ => 0 };
        }

        public CommandResult Apply(RunState state, Command command, bool online = false)
        {
            if (state == null || state.Phase != RunPhase.Preparation) return new CommandResult(CommandError.Phase, "Préparation fermée.");
            var check = CheckCompatibility(state);
            if (!check.Success) return check;
            if (command == null || command.PlayerId < 0 || state.Players == null || command.PlayerId >= state.Players.Length)
                return new CommandResult(CommandError.Player, "Joueur inconnu.");
            if (command.Round != state.Round) return new CommandResult(CommandError.Round, "Round périmé.");
            if (state.Events.Pending != 0)
                return command.Kind == CommandKind.ObserveMystery ? ObserveSecret(state, command.PlayerId) :
                    command.Kind == CommandKind.VoteMystery && online ? VoteMystery(state, command) :
                    command.Kind == CommandKind.ResolveMystery ? ResolveMystery(state, command) :
                    new CommandResult(CommandError.Phase, "Termine la rencontre.");
            var p = state.Players[command.PlayerId];
            if (p.RelicChoices.Length > 0)
            {
                if (command.Kind != CommandKind.ChooseExpeditionRelic || (uint)command.Slot >= p.RelicChoices.Length)
                    return new CommandResult(CommandError.Phase, "Choisis ta relique.");
                p.ExpeditionRelics.Add(p.RelicChoices[command.Slot]);
                p.RelicChoices = Array.Empty<ExpeditionRelic>();
                if (state.Players.Length == 1 && p.Choices.Length == 0) OpenShop(state, p);
                return Success();
            }
            if (p.Choices?.Length > 0)
            {
                if (p.PactVote != 0 || command.Kind != CommandKind.ChoosePact || (uint)command.Slot >= p.Choices.Length)
                    return new CommandResult(CommandError.Phase, "Choisis ton pacte.");
                if (state.Round == 8 && state.Players.Length == 2)
                {
                    p.PactVote = command.Slot + 1;
                    if (state.Players.Any(x => x.PactVote == 0)) return Success();
                    int slot = state.Players[Stream(state, "pact-vote").NextInt(2)].PactVote - 1;
                    foreach (var voter in state.Players.Reverse())
                    {
                        voter.Pacts.Add(voter.Choices[slot]);
                        voter.Choices = Array.Empty<Pact>();
                        voter.PactVote = 0;
                        OpenShop(state, voter);
                    }
                    return Success();
                }
                p.Pacts.Add(p.Choices[command.Slot]);
                p.Choices = Array.Empty<Pact>();
                OpenShop(state, p);
                return Success();
            }
            if (command.Kind == CommandKind.Unready)
            {
                if (!p.Ready) return new CommandResult(CommandError.NotReady, "Joueur déjà en préparation.");
                p.Ready = false;
                return Success();
            }
            if (p.Ready) return new CommandResult(CommandError.AlreadyReady, "Joueur déjà prêt.");
            var ally = state.Players.Length == 2 ? state.Players[1 - command.PlayerId] : null;
            var unit = p.Units.Find(x => x.InstanceId == command.UnitId);
            List<Fusion> fusions = null;
            int created = 0;
            switch (command.Kind)
            {
                case CommandKind.BuyUnit:
                case CommandKind.ToggleLock:
                    if (command.Slot < 0 || command.Slot >= p.Offers.Length || string.IsNullOrEmpty(p.Offers[command.Slot]))
                        return new CommandResult(CommandError.Offer, "Offre indisponible.");
                    if (command.Kind == CommandKind.ToggleLock)
                    {
                        if (p.Pacts.Contains(Pact.Deposit)) return new CommandResult(CommandError.Offer, "Consigne");
                        p.Locked[command.Slot] = !p.Locked[command.Slot];
                        break;
                    }
                    string id = p.Offers[command.Slot];
                    if (command.ExpectedUnitId != id) return new CommandResult(CommandError.OfferChanged, "Offre modifiée.");
                    int cost = UnitPrice(state, p, id);
                    bool credit = cost > 0 && p.Pacts.Contains(Pact.Credit) && state.Round < FinalRound &&
                        p.Debt == 0 && string.IsNullOrEmpty(p.FirstPurchase);
                    if (!credit && p.Lueurs < cost) return new CommandResult(CommandError.Funds, "Lueurs insuffisantes.");
                    fusions = new List<Fusion>();
                    var purchase = new RunUnit { Id = id, InstanceId = state.NextUnitId };
                    if (!FitsFusion(p, purchase, PairFusion(state, purchase.Id), state.PairStars)) return FullChest();
                    if (!Receive(state, p, purchase, fusions))
                        return new CommandResult(CommandError.BenchFull, "Banc plein.");
                    SyncRelics(p);
                    created = state.NextUnitId++;
                    if (credit) p.Debt = cost;
                    else p.Lueurs -= cost;
                    if (string.IsNullOrEmpty(p.FirstPurchase)) p.FirstPurchase = id;
                    AdvanceOaths(state);
                    p.Offers[command.Slot] = "";
                    p.Locked[command.Slot] = false;
                    break;
                case CommandKind.SellUnit:
                    int value = SellValue(unit);
                    var stock = state.Reserve?.FirstOrDefault(x => x != null && x.Id == unit?.Id);
                    int copies = unit == null ? 0 : RivalTables.Copies(unit.Stars) - unit.GrantedCopies;
                    if (value == 0 || stock == null || stock.Remaining < 0 ||
                        stock.Remaining > _catalog[unit.Id].Copies - copies || p.Lueurs > int.MaxValue - value)
                        return new CommandResult(CommandError.Sale, "Vente impossible.");
                    if (p.Chest.Count + unit.Items.Count > ChestSize) return FullChest();
                    p.Chest.AddRange(unit.Items.OrderBy(x => x.Definition.Slot));
                    p.Units.Remove(unit);
                    SyncRelics(p);
                    // N+1 est déjà annoncé. Réserver les copies de la première vente éligible pour N+2.
                    int due = state.Round + 2;
                    bool protectedSale = state.Events.ProtectedSales[command.PlayerId] > 0;
                    if (protectedSale) state.Events.ProtectedSales[command.PlayerId]--;
                    state.Events.Sold = true;
                    if (!protectedSale && state.Rival != null && !unit.Returned && due <= FinalRound && !Plan[due].Hand &&
                        !state.Rival.Revenants.Any(x => x.Round == due))
                    {
                        int budget = _rival.Income(Plan[due], state.Players.Length == 2);
                        int stars = Math.Min(unit.Stars, Plan[due].RivalMaxStars);
                        while (stars > 0 && (RivalTables.Copies(stars) > copies || GetCost(unit.Id) * RivalTables.Copies(stars) > budget)) stars--;
                        if (stars > 0)
                        {
                            copies -= RivalTables.Copies(stars);
                            state.Rival.Revenants.Add(new Revenant { Round = due, Owner = command.PlayerId,
                                InstanceId = unit.InstanceId, Id = unit.Id, Stars = stars,
                                Price = GetCost(unit.Id) * RivalTables.Copies(stars) });
                        }
                    }
                    stock.Remaining += copies;
                    p.Lueurs += value;
                    if (p.ExpeditionRelics.Contains(ExpeditionRelic.RevenantBell))
                    {
                        if (p.BellRolls < 1 && (unit.Stars >= 2 || GetCost(unit.Id) >= 2))
                        {
                            p.BellRolls++;
                            p.BonusFreeRolls++;
                        }
                        if (p.BellSales < 3)
                        {
                            p.BellSales++;
                            int mult = unit.Stars >= 2 ? 2 : 1;
                            p.BellAttack += mult;
                            p.BellHealth += 4 * mult;
                        }
                    }
                    break;
                case CommandKind.Reroll:
                    if (!p.FreeRoll && p.BonusFreeRolls <= 0 && p.Lueurs < p.RerollPrice) return new CommandResult(CommandError.Funds, "Lueurs insuffisantes.");
                    if (p.Locked.All(x => x)) return new CommandResult(CommandError.AllLocked, "Toutes les offres sont verrouillées.");
                    if (p.FreeRoll) p.FreeRoll = false;
                    else if (p.BonusFreeRolls > 0) p.BonusFreeRolls--;
                    else if (p.OathRoll) p.OathRoll = false;
                    else p.Lueurs -= p.RerollPrice;
                    Release(state, p);
                    Fill(state, p);
                    break;
                case CommandKind.LevelUpOutpost:
                    if (p.Rank >= MaxRank) return new CommandResult(CommandError.MaxRank, "Rang maximal atteint.");
                    if (p.Lueurs < p.UpgradeCost) return new CommandResult(CommandError.Funds, "Lueurs insuffisantes.");
                    p.Lueurs -= p.UpgradeCost;
                    p.Upgraded = true;
                    p.Rank++;
                    p.UpgradeCost = p.Rank < MaxRank ? RunPlan.Ranks[p.Rank].cost : 0;
                    break;
                case CommandKind.PlaceUnit:
                case CommandKind.MoveUnit:
                    return Move(state, p, unit, command);
                case CommandKind.GiveLueurs:
                case CommandKind.RequestCopy:
                case CommandKind.AcceptRelay:
                case CommandKind.DeclineRelay:
                case CommandKind.GiveUnit:
                    if (ally == null || ally.Ready) return new CommandResult(CommandError.Ally, "Allié indisponible.");
                    if (command.Kind == CommandKind.GiveLueurs)
                    {
                        if (command.Amount <= 0 || command.Amount > p.Lueurs) return new CommandResult(CommandError.Amount, "Montant invalide.");
                        p.Lueurs -= command.Amount;
                        ally.Lueurs += command.Amount;
                        break;
                    }
                    if (command.Kind == CommandKind.RequestCopy)
                    {
                        if (!string.IsNullOrEmpty(command.ExpectedUnitId) && !_catalog.ContainsKey(command.ExpectedUnitId))
                            return new CommandResult(CommandError.Unit, "Recrue inconnue.");
                        p.RequestedCopy = command.ExpectedUnitId;
                        break;
                    }
                    if (command.Kind == CommandKind.AcceptRelay || command.Kind == CommandKind.DeclineRelay)
                    {
                        if (ally.OfferedUnitId == 0 || ally.OfferedUnitId != command.UnitId)
                            return new CommandResult(CommandError.Transfer, "Offre expirée.");
                        if (command.Kind == CommandKind.AcceptRelay)
                        {
                            var gift = ally.Units.Find(u => u.InstanceId == command.UnitId);
                            if (gift == null || !gift.OnBench || gift.PendingAwakening || gift.Hero)
                                return new CommandResult(CommandError.Transfer, "Recrue indisponible.");
                            fusions = new List<Fusion>();
                            if (!FitsFusion(p, gift, PairFusion(state, gift.Id), state.PairStars)) return FullChest();
                            if (!Receive(state, p, gift, fusions)) return new CommandResult(CommandError.BenchFull, "Banc plein.");
                            ally.Units.Remove(gift);
                            if (p.RequestedCopy == gift.Id) p.RequestedCopy = null;
                            SyncRelics(p);
                            SyncRelics(ally);
                        }
                        ally.OfferedUnitId = 0;
                        break;
                    }
                    if (p.RelayUsed) return new CommandResult(CommandError.Transfer, "Relais déjà proposé.");
                    if (unit == null || unit.Hero || !unit.OnBench) return new CommandResult(CommandError.Transfer, "Le relais exige une unité du banc.");
                    // Seul le propriétaire choisit l'Éveil ; une ★★ éveillée garde le sien chez l'allié.
                    if (unit.PendingAwakening) return new CommandResult(CommandError.PendingAwakening, "Choisis un Éveil.");
                    p.RelayUsed = true;
                    p.OfferedUnitId = unit.InstanceId;
                    break;
                case CommandKind.EquipItem:
                case CommandKind.MoveItem:
                case CommandKind.UnequipItem:
                case CommandKind.GiveItem:
                case CommandKind.DiscardItem:
                    return TransferItem(p, ally, command);
                case CommandKind.ChooseLoot:
                    return Claim(state, p, command.Slot);
                case CommandKind.EquipRelic:
                    if (p.Relics.Count == 0 || (command.UnitId != 0 && unit == null))
                        return new CommandResult(CommandError.Relic, "Porteur ou relique indisponible.");
                    if (p.RelicBearerId == command.UnitId) return Success();
                    var relic = p.Inventory.First(x => x.Id == ManorItems.All[(int)p.Relics[0]].Id);
                    return TransferItem(p, ally, Command.MoveItem(command.PlayerId, state.Round, relic.InstanceId, command.UnitId));
                case CommandKind.ChooseRelic:
                    if (!p.RelicPending || (uint)command.Slot >= 3)
                        return new CommandResult(CommandError.Relic, "Relique indisponible.");
                    if (p.Loot.Count == 0)
                    {
                        if (p.Chest.Count >= ChestSize) return FullChest();
                        if (state.ClaimedRelics.Contains(ManorItems.All[command.Slot].Id))
                            return new CommandResult(CommandError.Relic, "Relique déjà obtenue.");
                        p.Loot.AddRange(ManorItems.All.Take(3).Select(x => x.Id));
                    }
                    return Claim(state, p, p.Loot.IndexOf(ManorItems.All[command.Slot].Id));
                case CommandKind.ChooseAwakening:
                    if (unit == null || unit.Stars != 3 || !unit.PendingAwakening || command.Slot < 0 ||
                        command.Slot >= AwakeningOptions(unit.Id).Count)
                        return new CommandResult(CommandError.Awakening, "Éveil indisponible.");
                    unit.Awakening = command.Slot + 1;
                    unit.PendingAwakening = false;
                    break;
                case CommandKind.ToggleMerchant:
                    if (state.Rival == null || state.Round >= FinalRound || state.RelicPool > 0 ||
                        Map(state.Seed)[state.Round + 1].Doors[state.Rival.Votes[command.PlayerId]] != RoomKind.Merchant)
                        return new CommandResult(CommandError.Offer, "Aucun marchand.");
                    p.BuyAtMerchant = !p.BuyAtMerchant;
                    break;
                case CommandKind.BuyMerchantSlot:
                    return BuyMerchantSlot(state, p, command.Slot);
                case CommandKind.ChooseDoor:
                    if (state.Rival == null || state.Round >= FinalRound ||
                        !Map(state.Seed)[state.Round].Exits(state.CurrentRoom).Contains(command.Slot))
                        return new CommandResult(CommandError.Offer, "Salle inaccessible.");
                    if ((uint)command.Amount > 1 || command.Amount == 1 &&
                        (state.Rival.DoorCount < 2 || !state.Rival.CanVeto(command.PlayerId)))
                        return new CommandResult(CommandError.Offer, "Veto indisponible.");
                    if (online)
                    {
                        if (command.Amount != 0)
                            return new CommandResult(CommandError.Ally, "Le chemin se choisit ensemble.");
                        state.Rival.DoorConfirmations |= 1 << command.PlayerId;
                    }
                    state.Rival.Vetoes[command.PlayerId] = command.Amount == 1;
                    if (Map(state.Seed)[state.Round + 1].Doors[command.Slot] != RoomKind.Merchant)
                        p.BuyAtMerchant = false;
                    state.Rival.Votes[command.PlayerId] = command.Slot;
                    break;
                case CommandKind.Ready:
                    if (online && state.Rival != null && !state.Rival.DoorAgreed)
                        return new CommandResult(CommandError.Ally, "Confirme avec ton allié la même salle sur la carte.");
                    if (p.Units.Any(x => x.PendingAwakening))
                        return new CommandResult(CommandError.PendingAwakening, "Choisis un Éveil.");
                    if (p.RelicPending) return new CommandResult(CommandError.PendingRelic, "Choisis une relique.");
                    if (!p.Units.Any(x => !x.OnBench)) return new CommandResult(CommandError.EmptyBoard, "Plateau vide.");
                    // Malle pleine : conserver le choix jusqu'à la prochaine victoire, sans bloquer le combat.
                    while (p.Loot.Count > 0)
                    {
                        bool isRelic = TryParseRelicOffer(p.Loot[0], out _);
                        if (!isRelic && p.Chest.Count >= ChestSize) break;
                        var reward = Claim(state, p, 0);
                        if (!reward.Success) return reward;
                    }
                    p.Ready = true;
                    if (state.Players.All(x => x.Ready))
                    {
                        if (online && state.Rival != null) state.Rival.DoorConfirmations = 0;
                        if (HasCombat(state)) state.Phase = RunPhase.Combat;
                        else
                        {
                            // Une visite ne rapporte ni butin ni revenant. Libérer les copies réservées.
                            state.History.Visit(state);
                            ResolveRevenant(state, false);
                            AdvanceRoom(state);
                            PrepareArrival(state, 0, 0, new int[state.Players.Length]);
                        }
                    }
                    break;
                default:
                    return new CommandResult(CommandError.UnknownCommand, "Commande inconnue.");
            }
            // Une vente, un placement ou une fusion peut périmer une offre en attente.
            foreach (var owner in state.Players)
                if (owner.OfferedUnitId != 0 && (p.Ready ||
                    fusions?.Any(f => f.InstanceId == owner.OfferedUnitId) == true || !owner.Units.Any(u =>
                    u.InstanceId == owner.OfferedUnitId && u.OnBench && !u.PendingAwakening)))
                    owner.OfferedUnitId = 0;
            return new CommandResult(CommandError.None, null, created, fusions);
        }
    }
}
