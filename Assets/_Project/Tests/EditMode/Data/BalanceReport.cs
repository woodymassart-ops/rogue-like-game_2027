using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RogueLikeGame.Data;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Data
{
    public sealed partial class RunSimulation
    {
        [Test, Explicit("Profils de référence #157 · bot raisonnable, M0, E0R3")]
        public void Progression157()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            foreach (int seats in new[] { 1, 2 })
            foreach (bool full in new[] { false, true })
            {
                var profile = CampProfile.New();
                if (full)
                {
                    profile.Archives = 82;
                    for (int i = 0; i < 11; i++) Assert.IsTrue(Buy(profile, i));
                }
                int pool = seats == 2 ? RunEngine.TotalRelics : profile.RelicPool;
                foreach (int mode in new[] { 0, pool, -1 })
                {
                    bool discovery = mode == -1;
                    if (discovery && (full || seats > 1)) continue;
                    int wins = 0;
                    for (ulong seed = 1; seed <= 2000; seed++)
                    {
                        _samples.Clear();
                        _ratios.Clear();
                        var run = Play(db, seed, Bot.Raisonnable, rival: rival, players: seats, tree: profile.RunTree,
                            retryVariant: 3, discovery: discovery, relicPool: discovery ? pool : mode);
                        if (run.Phase == RunPhase.Won) wins++;
                    }
                    Console.WriteLine($"J{seats} complet={full} réserve={mode} victoires={wins}/2000");
                }
            }
        }

        [Test, Explicit("Éveils 3★ sur les mêmes combats cinq contre cinq")]
        public void AwakeningIsolatedBalance()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var roster = PrototypeAwakenings.UnitIds.Select(id => ((UnitData)db.FindById(id)).ToDefinition()).ToArray();
            var support = roster.Select(u => RunEngine.AtStars(u, 2)).ToArray();
            const int count = 1000;
            var results = new int[roster.Length, 3];
            System.Threading.Tasks.Parallel.For(0, roster.Length, index =>
            {
                var unit = roster[index];
                var options = PrototypeAwakenings.For(unit.Id).Awakenings;
                var variants = new[] { RunEngine.AtStars(unit, 3), RunEngine.AtStars(unit, 3, options[0]),
                    RunEngine.AtStars(unit, 3, options[1]) };
                for (ulong seed = 1; seed <= count; seed++)
                {
                    var rng = new RogueLikeGame.Gameplay.Random.Pcg32(seed, 157);
                    var board = new UnitPlacement[10];
                    for (int i = 1; i < board.Length; i++)
                    {
                        var other = i == 5 ? RunEngine.AtStars(rng.Pick(roster), 3) : rng.Pick(support);
                        board[i] = new UnitPlacement(other, i < 5 ? CombatSide.Player : CombatSide.Enemy,
                            other.PreferredRow ?? BoardRow.Front, i % 5);
                    }
                    for (int pick = 0; pick < variants.Length; pick++)
                    {
                        board[0] = new UnitPlacement(variants[pick], CombatSide.Player, unit.PreferredRow ?? BoardRow.Front, 0);
                        if (CombatSimulator.Run(new CombatSetup(board, seed, new CombatSettings(columns: 5))).Outcome == CombatOutcome.Victory)
                            results[index, pick]++;
                    }
                }
            });
            for (int i = 0; i < roster.Length; i++)
                Console.WriteLine($"{roster[i].Id} {results[i, 0]} {results[i, 1]} {results[i, 2]}");
            for (int i = 0; i < roster.Length; i++)
                for (int pick = 1; pick <= 2; pick++)
                    Assert.That(100.0 * (results[i, pick] - results[i, 0]) / count, Is.InRange(1.0, 6.0), roster[i].Id);
        }

        [Test, Explicit("Comparatif #155, profils complets")]
        public void CompareVariants()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            Console.WriteLine("Variante M parties victoires 3★ victoires3★ combats essais blocages sorties rapides épuisements médiane");
            foreach (int code in new[] { 0, 1, 2, 3, 10, 20, 30, 31, 32, 33 })
                foreach (int threat in new[] { 0, 4 })
                    MeasureVariant(db, code, threat);
        }

        private void MeasureVariant(GameDatabase db, int code, int threat)
        {
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            int wins = 0, stars = 0, wonStars = 0, fights = 0, tries = 0;
            int blocked = 0, escaped = 0, quick = 0, exhausted = 0;
            var durations = new List<long>();
            for (int profile = 0; profile < Heroes.Count * 2; profile++)
            {
                var p = CampProfile.New();
                p.Archives = 82;
                p.SelectHero(profile % Heroes.Count);
                for (int i = 0; i < 11; i++) Buy(p, i);
                for (ulong seed = 1; seed <= 1000; seed++)
                {
                    _samples.Clear();
                    _ratios.Clear();
                    bool three = false;
                    long duration = 0;
                    var run = Play(db, seed, Bot.Raisonnable, rival: rival, tree: p.RunTree,
                        relicPool: profile >= Heroes.Count ? RunEngine.TotalRelics : 0,
                        threat: threat, starsVariant: code / 10, retryVariant: code % 10,
                        track: (state, result, retry) =>
                        {
                            three |= state.Players[0].Units.Any(u => !u.Hero && u.Stars == 3);
                            duration += result.EndTime;
                            if (!retry) return;
                            tries++;
                            bool won = result.Outcome == CombatOutcome.Victory;
                            if (state.Attempt == 0)
                            {
                                fights++;
                                if (!won) blocked++;
                            }
                            else if (won)
                            {
                                escaped++;
                                if (state.Attempt == 1) quick++;
                            }
                        });
                    durations.Add(duration);
                    if (three) stars++;
                    if (run.Phase == RunPhase.Won)
                    {
                        wins++;
                        if (three) wonStars++;
                    }
                    else if (run.Attempt > 0) exhausted++;
                }
            }
            durations.Sort();
            int mid = durations.Count / 2;
            double median = (durations[mid - 1] + durations[mid]) / 2.0;
            Console.WriteLine(string.Join(" ", $"E{code / 10}R{code % 10}", threat, durations.Count, wins,
                stars, wonStars, fights, tries, blocked, escaped, quick, exhausted, median));
        }

        public int RelicWins(int start, int threat, int steps = 11, int count = 1000, int players = 1,
            int relicPool = -1, int engineItemPool = -1, string starterItem = null,
            List<long> r14Tics = null, List<long> r22Tics = null, Dictionary<string, int> winningTeams = null)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var profile = CampProfile.New();
            profile.Archives = 82;
            for (int i = 0; i < steps; i++) Assert.IsTrue(Buy(profile, i));
            var tree = profile.RunTree;
            ExpeditionRelic? relic = start < 0 ? null : (ExpeditionRelic)start;
            if (players == 1 && relic == ExpeditionRelic.SootFuse && threat == 0) tree.SetChoice(2, 2);
            if (relic == ExpeditionRelic.GromvirWhistle || relic.HasValue && (threat >= 4 || players == 2)) tree.SetChoice(4, 2);
            bool useArchetype = relic.HasValue || relicPool > 0;
            int wins = 0;
            for (ulong seed = 1; seed <= (ulong)count; seed++)
            {
                _samples.Clear();
                _ratios.Clear();
                var run = Play(db, players == 2 ? seed + 1200 : seed, useArchetype ? Bot.Archetype : Bot.Raisonnable,
                    rival: rival, threat: threat, tree: tree, starter: relic, players: players,
                    relicPool: relicPool, engineItemPool: engineItemPool, starterItem: starterItem);
                foreach (var s in _samples)
                {
                    if (s.Round == 14 && s.Attempt == 0) r14Tics?.Add(s.Time);
                    if (s.Round == 22 && s.Attempt == 0) r22Tics?.Add(s.Time);
                }
                if (run.Phase == RunPhase.Won)
                {
                    wins++;
                    if (winningTeams != null)
                    {
                        string sig = string.Join("+", run.Players[0].Units.Where(u => !u.Hero && !u.OnBench)
                            .Select(u => u.Id).Distinct().OrderBy(id => id, StringComparer.Ordinal));
                        winningTeams[sig] = winningTeams.TryGetValue(sig, out int prev) ? prev + 1 : 1;
                    }
                }
            }
            return wins;
        }

        public static double EffectiveDiversity(Dictionary<string, int> counts)
        {
            long total = counts.Values.Sum();
            if (total == 0) return 0;
            long sumSq = counts.Values.Sum(c => (long)c * c);
            return sumSq == 0 ? 0 : (double)(total * total) / sumSq;
        }

        [Test, Explicit("Témoins solo #157 sur 1 000 graines")]
        public void RelicControls()
        {
            int neuf = RelicWins(-1, 0, 0);
            int mid = RelicWins(-1, 0, 6);
            int full = RelicWins(-1, 0, 11);
            Console.WriteLine($"Témoins #157 · Neuf={neuf}/1000 · Mi-parcours={mid}/1000 · Complet={full}/1000");
            Assert.IsTrue(neuf >= 250 && mid >= neuf && full >= 380 && full <= 480,
                $"Témoins sans relique ni objet moteur (#157) :\n" +
                $"  Neuf       : cible >=250     | obtenu={neuf}\n" +
                $"  Mi-parcours: cible >=Neuf    | obtenu={mid}\n" +
                $"  Complet    : cible 380–480   | obtenu={full}");
        }

        public sealed class Progress
        {
            public bool Targeted, Deployed, Triggered, TradeCommons;
            public int Sales, Margin;
            public readonly Dictionary<(int seat, string id), int> Purchases = new();
            public int Remaining;
            public readonly int[] VeilLost = new int[3];
            public readonly int[] CombatLosses = new int[3];

            public void Observe(CombatResult combat, int act)
            {
                if (combat.Outcome != CombatOutcome.Victory) CombatLosses[act - 1]++;
                if (Triggered) Remaining++;
                foreach (var u in combat.Units)
                {
                    if (u.Side != CombatSide.Player || u.IsSummon || u.Definition.Stars != 3) continue;
                    Deployed = true;
                    if (u.AwakeningAction >= 0) Triggered = true;
                }
            }
        }

        private sealed class ProgressReport
        {
            private int _runs, _wins, _targets, _boards, _triggers, _remaining;
            private readonly int[] _losses = new int[3], _battles = new int[3];

            public void Record(RunState run, Progress p)
            {
                _runs++;
                if (run.Phase == RunPhase.Won) _wins++;
                else _losses[RunPlan.Long22[run.Round].Act - 1]++;
                for (int i = 0; i < _battles.Length; i++) _battles[i] += p.CombatLosses[i];
                if (p.Targeted) _targets++;
                if (p.Deployed) _boards++;
                if (p.Triggered) _triggers++;
                _remaining += p.Remaining;
            }

            public override string ToString() =>
                $"Parties {_runs} · victoires {_wins} · défaites I/II/III {string.Join("/", _losses)} · " +
                $"combats perdus I/II/III {string.Join("/", _battles)} · " +
                $"3★ visée {_targets} · déployée {_boards} · Éveil {_triggers} · combats suivants {_remaining}";
        }

        [Test, Explicit("Contrôle indépendant #160 · M0")]
        public void Control160()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            foreach (int seats in new[] { 1, 2 })
            {
                var report = new ProgressReport();
                for (ulong seed = 2001; seed <= 4000; seed++)
                {
                    var p = new Progress();
                    var run = new RunSimulation().Play(db, seed, Bot.Raisonnable, rival: rival,
                        players: seats, retryVariant: 3, relicPool: seats == 1 ? 3 : 10, progress: p);
                    report.Record(run, p);
                }
                Console.WriteLine($"J{seats} · {report}");
            }
        }

        [TestCase(22, false, false), TestCase(14, false, false), TestCase(14, false, true), TestCase(22, true, false)]
        [Explicit("Contrôle #163 · M0, puis arbitrage des communes")]
        public void Control163(int last, bool trade, bool fresh)
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            foreach (int seats in new[] { 1, 2 })
            {
                var report = new ProgressReport();
                var samples = new List<Progress>();
                for (ulong seed = 2001; seed <= 4000; seed++)
                {
                    var p = new Progress { TradeCommons = trade };
                    var run = new RunSimulation().Play(db, seed, Bot.Raisonnable, rival: rival,
                        players: seats, retryVariant: 3, relicPool: seats == 1 ? 3 : 10, progress: p, finalRound: last, freshDemo: fresh);
                    report.Record(run, p);
                    samples.Add(p);
                }
                var veil = Enumerable.Range(0, 3).Select(i => samples.Sum(p => p.VeilLost[i]));
                Console.WriteLine($"J{seats} · {report} · Voile {string.Join("/", veil)} · " +
                    $"vendeurs {samples.Count(p => p.Sales > 0)} · ventes {samples.Sum(p => p.Sales)} · marge {samples.Sum(p => p.Margin)}");
            }
        }

        private const int BalanceSeeds = 1000;

        private static readonly Element[] Elements = Enum.GetValues(typeof(Element)).Cast<Element>()
            .Where(e => e != Element.None).ToArray();

        [Test]
        public void EachElementHasThreeRecruitsAcrossSeveralCosts()
        {
            var units = PrototypeGenerator.GenerateInMemory(_assets).Entries.OfType<UnitData>();
            foreach (var element in Elements)
            {
                var group = units.Where(u => u.Cost > 0 && u.Element == element).ToArray();
                Assert.That(group.Select(u => u.Id).Distinct().Count(), Is.AtLeast(3), element.ToString());
                Assert.That(group.Select(u => u.Cost).Distinct().Count(), Is.AtLeast(2), element.ToString());
            }
        }

        [Test]
        public void EveryComboTriggersWithTwoShopRecruits()
        {
            var units = PrototypeGenerator.GenerateInMemory(_assets).Entries.OfType<UnitData>()
                .Where(u => u.Cost > 0).Select(u => u.ToDefinition()).ToArray();
            var seen = new HashSet<UltimateCombo> { UltimateCombo.None };
            foreach (var a in units)
            foreach (var b in units)
            {
                var combo = UltimateCombos.Pair(a.Element, b.Element);
                if (a.Id == b.Id || seen.Contains(combo)) continue;
                var fight = Run(Rules(600), Place(a, CombatSide.Player, BoardRow.Front, 0),
                    Place(b, CombatSide.Player, BoardRow.Front, 1),
                    Place(Dummy("cible", 10000), CombatSide.Enemy, BoardRow.Front, 0));
                if (fight.Events.Any(e => e.Type == CombatEventType.Combo && e.Value == (int)combo))
                    seen.Add(combo);
            }
            Assert.That(seen, Is.EquivalentTo(Enum.GetValues(typeof(UltimateCombo))));
        }

        private sealed class Participation
        {
            private int _games, _wins;

            public void Record(bool won)
            {
                _games++;
                if (won) _wins++;
            }

            public override string ToString()
            {
                if (_games == 0) return "0 partie · —";
                long rate = (10000L * _wins + _games / 2) / _games;
                string games = _games == 1 ? "partie" : "parties";
                string wins = _wins > 1 ? "victoires" : "victoire";
                return $"{_games} {games} · {_wins} {wins} · {rate / 100},{rate % 100:00} %";
            }
        }

        [Test, Explicit("Rapport solo sur les graines 1 à BalanceSeeds")]
        public void BalanceReport()
        {
            var db = PrototypeGenerator.GenerateInMemory(_assets);
            var rival = new RivalSettings(id => ((UnitData)db.FindById(id)).ToDefinition(), 1);
            var recruits = db.Entries.OfType<UnitData>().Where(u => u.Cost > 0)
                .OrderBy(u => u.Cost).ThenBy(u => u.Id, StringComparer.Ordinal).ToArray();
            var families = db.Entries.OfType<SynergyData>().OrderBy(f => f.Id, StringComparer.Ordinal).ToArray();
            var stats = recruits.Cast<GameEntry>().Concat(families).ToDictionary(x => x.Id, x => new Participation());
            var combos = Enum.GetValues(typeof(UltimateCombo)).Cast<UltimateCombo>()
                .Where(x => x != UltimateCombo.None).ToArray();
            var counts = combos.ToDictionary(x => x, x => 0);
            var elements = Elements.ToDictionary(e => e, e => new Participation());
            var dominant = families.ToDictionary(f => f.Id, f => new Participation());
            var none = new Participation();
            var possible = combos.ToDictionary(x => x, x => 0);
            var triggered = combos.ToDictionary(x => x, x => 0);
            var pairs = new HashSet<UltimateCombo>();
            var used = new HashSet<UltimateCombo>();
            var overall = new Participation();
            long rounds = 0;
            var losses = new int[RunPlan.Long22.Rounds.Count + 1];
            int detour = 0, bis = 0, releve = 0;
            CombatResult last = null;

            void Observe(CombatResult combat)
            {
                last = combat;
                var team = combat.Units.Where(u => u.Side == CombatSide.Player && !u.IsSummon)
                    .Select(u => u.Definition.Element).Distinct().ToArray();
                for (int i = 0; i < team.Length; i++)
                    for (int j = 0; j < i; j++)
                        pairs.Add(UltimateCombos.Pair(team[i], team[j]));
                foreach (var entry in combat.Events)
                    if (entry.Type == CombatEventType.Combo)
                    {
                        var combo = (UltimateCombo)entry.Value;
                        counts[combo]++;
                        used.Add(combo);
                    }
                if (combat.PlayerTriggers.Detour) detour++;
                if (combat.PlayerTriggers.Bis) bis++;
                if (combat.PlayerTriggers.Releve) releve++;
            }

            var progression = new ProgressReport();
            for (int seed = 1; seed <= BalanceSeeds; seed++)
            {
                _samples.Clear();
                _ratios.Clear();
                pairs.Clear();
                used.Clear();
                last = null;
                var progress = new Progress();
                var state = Play(db, (ulong)seed, Bot.Raisonnable, rival: rival, observeCombat: Observe, progress: progress);
                progression.Record(state, progress);
                Assert.IsNotNull(last);
                Assert.That(used.IsSubsetOf(pairs), Is.True);
                foreach (var combo in combos)
                {
                    if (pairs.Contains(combo)) possible[combo]++;
                    if (used.Contains(combo)) triggered[combo]++;
                }
                bool won = state.Phase == RunPhase.Won;
                rounds += state.Round;
                overall.Record(won);
                if (!won) losses[state.Round]++;
                var board = last.Units.Where(u => u.Side == CombatSide.Player && !u.IsSummon)
                    .Select(u => u.Definition).ToArray();
                foreach (var recruit in recruits)
                    if (board.Any(u => u.Id == recruit.Id)) stats[recruit.Id].Record(won);
                var runeMembers = last.Units.Where(u => u.Side == CombatSide.Player && !u.IsSummon &&
                    last.Terrain.Any(t => t.Kind == TerrainKind.Rune && t.Side == u.Side &&
                        t.Row == u.StartRow && t.Column == u.StartColumn)).Select(u => u.Definition).ToArray();
                foreach (var element in Elements)
                    if (board.Any(u => u.Element == element)) elements[element].Record(won);
                var active = SynergyView.Lines(families, board, runeMembers).Where(l => l.Active).ToArray();
                foreach (var line in active) stats[line.Data.Id].Record(won);
                // Ordre de l'interface : paliers, effectif puis identifiant ordinal.
                (active.Length == 0 ? none : dominant[active[0].Data.Id]).Record(won);
            }

            long mean = (100 * rounds + BalanceSeeds / 2) / BalanceSeeds;
            var report = new StringBuilder();
            report.AppendLine(progression.ToString());
            report.AppendLine($"Solo · bot raisonnable · Rival 1 · graines 1 à {BalanceSeeds}");
            report.AppendLine($"Global · {overall} · round moyen atteint {mean / 100},{mean % 100:00}");
            report.AppendLine($"Menace 0 · {overall}");
            for (int level = 1; level <= 5; level++)
            {
                var results = new Participation();
                for (int seed = 1; seed <= BalanceSeeds; seed++)
                    results.Record(Play(db, (ulong)seed, Bot.Raisonnable, rival: rival, threat: level).Phase == RunPhase.Won);
                report.AppendLine($"Menace {level} · {results}");
            }
            report.AppendLine("\nDéfaites par round");
            for (int round = 1; round < losses.Length; round++)
                report.AppendLine($"Round {round} · {losses[round]}");
            report.AppendLine("\nRecrues déployées au dernier combat");
            foreach (var unit in recruits) report.AppendLine($"{unit.DisplayName} · {stats[unit.Id]}");
            report.AppendLine("\nFamilles actives au dernier combat");
            foreach (var family in families) report.AppendLine($"{family.DisplayName} · {stats[family.Id]}");
            report.AppendLine("\nÉléments au dernier combat (héros inclus)");
            foreach (var element in Elements)
                report.AppendLine($"{UiText.T("element." + element)} · {elements[element]}");
            report.AppendLine("\nFamille dominante au dernier combat");
            foreach (var family in families) report.AppendLine($"{family.DisplayName} · {dominant[family.Id]}");
            report.AppendLine($"Aucune · {none}");
            report.AppendLine("\nDéclenchements alliés sur tous les combats");
            foreach (var combo in combos)
            {
                string name = combo switch
                {
                    UltimateCombo.Eboulement => "Éboulement",
                    UltimateCombo.Eclipse => "Éclipse",
                    UltimateCombo.Eclats => "Éclats",
                    _ => combo.ToString()
                };
                int n = possible[combo];
                int rate = n == 0 ? 0 : (10000 * triggered[combo] + n / 2) / n;
                string percent = n == 0 ? "—" : $"{rate / 100},{rate % 100:00} %";
                report.AppendLine($"{name} · {counts[combo]} · parties avec effet / paire déployée " +
                    $"{triggered[combo]}/{n} · {percent}");
            }
            report.AppendLine($"Détour · {detour}\nBis · {bis}\nRelève · {releve}");
            report.AppendLine("\nVictoires par relique de départ · profil complet · 1 000 graines");
            foreach (int threat in new[] { 0, 4, 5 })
            {
                var (min, max) = threat == 0 ? (480, 600) : threat == 4 ? (180, 300) : (120, 220);
                var allRelics = (ExpeditionRelic[])Enum.GetValues(typeof(ExpeditionRelic));
                int[] results = new int[allRelics.Length];
                foreach (ExpeditionRelic r in allRelics)
                {
                    int wins = results[(int)r] = RelicWins((int)r, threat);
                    string flag = wins < min || wins > max ? " · hors cible" : "";
                    report.AppendLine($"M{threat} · {r} · {wins}/{BalanceSeeds}{flag}");
                }
                report.AppendLine($"Écart · {results.Max() - results.Min()}/{BalanceSeeds}");
            }
            report.AppendLine("\nVictoires par objet moteur (donné au R1, sans relique) · profil complet · 1 000 graines");
            foreach (string itemId in ManorItems.EngineIds)
            {
                int wins = RelicWins(-1, 0, 11, relicPool: 0, engineItemPool: 0, starterItem: itemId);
                report.AppendLine($"M0 · {itemId} · {wins}/{BalanceSeeds}");
            }
            report.AppendLine($"Duo libre M0 · graines 1201–2200 · témoin {RelicWins(-1, 0, players: 2)}" +
                $" · première carte de chaque trio {RelicWins(0, 0, players: 2)}/{BalanceSeeds}");
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/balance-report.txt", report.ToString().Replace("\r\n", "\n"), new UTF8Encoding(false));
        }
    }
}
