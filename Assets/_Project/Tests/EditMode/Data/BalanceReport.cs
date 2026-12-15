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

namespace RogueLikeGame.Tests.EditMode.Data
{
    public sealed partial class RunSimulation
    {
        private const int BalanceSeeds = 1000;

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
            var overall = new Participation();
            long rounds = 0;
            var losses = new int[RunPlan.Long22.Rounds.Count + 1];
            int detour = 0, bis = 0, releve = 0;
            CombatResult last = null;

            void Observe(CombatResult combat)
            {
                last = combat;
                foreach (var entry in combat.Events)
                    if (entry.Type == CombatEventType.Combo) counts[(UltimateCombo)entry.Value]++;
                if (combat.PlayerTriggers.Detour) detour++;
                if (combat.PlayerTriggers.Bis) bis++;
                if (combat.PlayerTriggers.Releve) releve++;
            }

            for (int seed = 1; seed <= BalanceSeeds; seed++)
            {
                _samples.Clear();
                _ratios.Clear();
                last = null;
                var state = Play(db, (ulong)seed, Bot.Raisonnable, rival: rival, observeCombat: Observe);
                Assert.IsNotNull(last);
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
                foreach (var line in SynergyView.Lines(families, board, runeMembers))
                    if (line.Active) stats[line.Data.Id].Record(won);
            }

            long mean = (100 * rounds + BalanceSeeds / 2) / BalanceSeeds;
            var report = new StringBuilder();
            report.AppendLine($"Solo · bot raisonnable · Rival 1 · graines 1 à {BalanceSeeds}");
            report.AppendLine($"Global · {overall} · round moyen atteint {mean / 100},{mean % 100:00}");
            report.AppendLine("\nDéfaites par round");
            for (int round = 1; round < losses.Length; round++)
                report.AppendLine($"Round {round} · {losses[round]}");
            report.AppendLine("\nRecrues déployées au dernier combat");
            foreach (var unit in recruits) report.AppendLine($"{unit.DisplayName} · {stats[unit.Id]}");
            report.AppendLine("\nFamilles actives au dernier combat");
            foreach (var family in families) report.AppendLine($"{family.DisplayName} · {stats[family.Id]}");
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
                report.AppendLine($"{name} · {counts[combo]}");
            }
            report.AppendLine($"Détour · {detour}\nBis · {bis}\nRelève · {releve}");
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/balance-report.txt", report.ToString().Replace("\r\n", "\n"), new UTF8Encoding(false));
        }
    }
}
