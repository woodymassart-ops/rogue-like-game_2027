using System;
using System.IO;
using System.Text;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using UnityEditor;
using UnityEngine;
using static System.FormattableString;

namespace RogueLikeGame.EditorTools
{
    public static class BalanceReport
    {
        internal const string Menu = "Rogue Like Game/Équilibrage/";
        internal const string Prototype = "Assets/_Project/Data/Prototype/GameDatabase.asset";

        [MenuItem(Menu + "Rapport du Manoir")]
        public static void GenerateManorReport()
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(Prototype);
            if (database == null) throw new InvalidOperationException($"Base introuvable — {Prototype}");
            string report = Create(database);
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../docs/reports"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "balance-manoir.md"), report, new UTF8Encoding(false));
            Debug.Log(report);
        }

        public static string Create(GameDatabase database)
        {
            var text = new StringBuilder();
            text.AppendLine("# Équilibrage du Manoir").AppendLine()
                .AppendLine("Équipe fixe de PrototypeCombatTests contre les formations de BALANCE §6.2. Graines 1 à 100.")
                .AppendLine("A = avant, R = arrière. Les cases sont celles du départ. Les flèches indiquent les invocations.")
                .AppendLine("Les tableaux cumulent les PV retirés et rendus et les morts subies sur 100 combats.").AppendLine();
            for (int round = 1; round <= 7; round++)
            {
                var placements = BalanceTeam.Manor(round).Build(database);
                var stats = BalanceStats.Run(placements, database.Settings.ToDefinition(), 100);
                text.AppendLine($"## Round {round}").AppendLine().AppendLine(Summary(stats)).AppendLine()
                    .AppendLine("| Unité | Dégâts | Soins | Morts |").AppendLine("|:---|---:|---:|---:|");
                foreach (var u in stats.Units)
                    text.AppendLine($"| {u.Label.Replace("|", "\\|")} | {u.Damage} | {u.Healing} | {u.Deaths} |");
                if (round < 7) text.AppendLine();
            }
            return text.ToString();
        }

        internal static string Summary(BalanceStats s) =>
            Invariant($"Victoires {s.WinPercent:F2} % · Tic de fin moyen {s.MeanTicks:F2} (min {s.MinTicks}, max {s.MaxTicks}) · ") +
            Invariant($"Survivants moyens hors invocations — joueur {s.MeanPlayers:F2}, ennemi {s.MeanEnemies:F2}.");

        public static string Journal(CombatResult result)
        {
            string Name(int id)
            {
                var u = result.Units[id];
                return BalanceStats.Label(u) + (u.IsSummon ? $" (invocation #{id})" : "");
            }
            string outcome = result.Outcome == CombatOutcome.Victory ? "Victoire" :
                result.Outcome == CombatOutcome.Draw ? "Égalité" : "Défaite";
            var log = new StringBuilder().AppendLine($"{outcome} au tic {result.EndTime}");
            foreach (var e in result.Events)
            {
                string a = e.Actor < 0 ? "Silence" : Name(e.Actor);
                string t = e.Target < 0 ? "" : Name(e.Target);
                switch (e.Type)
                {
                    case CombatEventType.TurnStarted:
                        log.AppendLine().AppendLine($"Tour {e.ActionIndex} · tic {e.Time} — {a}");
                        break;
                    case CombatEventType.SkillUsed:
                        var unit = result.Units[e.Actor].Definition;
                        string skill = e.Slot == SkillSlot.Defensive ? "Défensif · " + unit.Defensive.Name :
                            e.Slot == SkillSlot.Ultimate ? "Ultime · " + unit.Ultimate.Name : unit.Offensive.Name;
                        log.AppendLine($"{a} lance {skill}" + (e.Target < 0 ? "" : $" sur {t}") +
                            (e.TargetCount > 1 ? $" et {e.TargetCount - 1} autre(s)" : ""));
                        break;
                    case CombatEventType.EffectApplied:
                    case CombatEventType.EffectEnded:
                        string phase = e.Type == CombatEventType.EffectApplied ? "application" : "fin";
                        log.AppendLine($"{t} · {UI.CombatReplay.EffectName(e.Effect)} ({phase})");
                        break;
                    case CombatEventType.EffectTick:
                        log.AppendLine($"{t} · {UI.CombatReplay.EffectName(e.Effect)} {e.Value2:+0;-0;0} PV, {e.Value3} absorbés");
                        break;
                    case CombatEventType.Damage:
                        string crit = (e.Flags & CombatEventFlags.Critical) != 0 ? " (critique)" : "";
                        log.AppendLine($"{a} frappe {t}{crit} — {e.Amount} dégâts, {e.Absorbed} absorbés, {e.After} PV restants");
                        break;
                    case CombatEventType.ManaChanged:
                        log.AppendLine($"{t} · mana {e.Amount:+0;-0;0} → {e.After}");
                        break;
                    case CombatEventType.DefensiveFailed:
                        log.AppendLine($"{a} rate son Défensif ({e.After}/{e.Amount} mana)");
                        break;
                    case CombatEventType.SilenceTick:
                        log.AppendLine().AppendLine($"Silence · tic {e.Time} — vague {e.WaveNumber}, {e.Amount} dégâts par unité");
                        break;
                    case CombatEventType.UnitDied: log.AppendLine($"{t} meurt"); break;
                    case CombatEventType.Heal: log.AppendLine($"{a} soigne {t} de {e.Amount} PV → {e.After} PV"); break;
                    case CombatEventType.ShieldGained: log.AppendLine($"{t} gagne {e.Amount} de bouclier → {e.After}"); break;
                    case CombatEventType.Stunned: log.AppendLine($"{t} subit un étourdissement de {e.Amount} tics"); break;
                    case CombatEventType.Summoned: log.AppendLine($"{a} invoque {t}"); break;
                    case CombatEventType.PositionChanged:
                        log.AppendLine($"{t} passe en {(e.Row == BoardRow.Front ? "A" : "R")}{e.Column + 1}");
                        break;
                }
            }
            return log.ToString();
        }
    }
}
