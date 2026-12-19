using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.UI
{
    internal sealed class AutoplayReport
    {
        [Serializable]
        private class Entry
        {
            public string type, ecran, detail, resultat;
            public int pvAllies;
            public int manche, joueur, or, voile, rang;
            public double secondes, secondes1x;
        }

        public readonly string Folder;
        private readonly List<string> _alerts = new();
        private readonly List<(int round, double seconds)> _times = new();
        private readonly StringBuilder _summary = new();
        private string _screen;
        private double _since;
        private int _round, _seat;
        public bool Failed { get; private set; }

        public AutoplayReport(string root, ulong seed, int players)
        {
            Folder = Path.Combine(root, "run-" + seed);
            Directory.CreateDirectory(Folder);
            using (File.Open(Path.Combine(Folder, "journal.jsonl"), FileMode.CreateNew)) { }
            _summary.AppendLine($"# Expédition {seed} · {players}J · {Application.version}\n");
        }

        public void Screen(string screen, RunState state, int seat, int round = 0)
        {
            if (_screen != null)
                Log("écran", _screen, state, _seat, Time.realtimeSinceStartupAsDouble - _since, round: _round);
            _screen = screen;
            _since = Time.realtimeSinceStartupAsDouble;
            _round = round == 0 ? state.Round : round;
            _seat = seat;
        }

        public void Log(string type, string detail, RunState state, int seat, double seconds = 0,
            double normal = 0, int round = 0, string outcome = null, int hp = 0)
        {
            if (round == 0) round = state.Round;
            var p = state.Players[seat];
            var entry = new Entry { type = type, detail = detail, ecran = _screen, manche = round,
                resultat = outcome, pvAllies = hp,
                joueur = seat + 1, or = p.Lueurs, rang = p.Rank, voile = state.Veil,
                secondes = Math.Round(seconds, 3), secondes1x = Math.Round(normal, 3) };
            File.AppendAllText(Path.Combine(Folder, "journal.jsonl"), JsonUtility.ToJson(entry) + "\n");
            if (type == "combat")
            {
                _times.Add((round, seconds));
                detail += $" · {seconds:F2} s · Voile {state.Veil}";
                if (normal > 60) Log("alerte", $"combat de {normal:F1} s à 1×", state, seat, round: round);
            }
            if (type is "erreur" or "assertion" or "alerte")
            {
                Failed |= type == "erreur";
                _alerts.Add($"M{round} · {_screen} · {detail}");
            }
            if (type is "combat" or "choix" or "fusion" or "départ" or "ultime" or "événement" or "refus")
                _summary.AppendLine($"- M{round} J{seat + 1} · {type} · {detail}");
        }

        public void Finish(RunState state, int seat)
        {
            Screen(null, state, seat);
            string result = Failed ? "Interruption" : state.Phase.ToString();
            Log("fin", result, state, seat);
            _summary.AppendLine($"\n## {result} · manche {state.Round} · Voile {state.Veil}\n");
            var mvp = state.History.Mvp;
            if (mvp != null) _summary.AppendLine($"Meilleur attaquant · {mvp.Name} · {mvp.Damage} dégâts.\n");
            if (_times.Count > 0)
            {
                var sorted = _times.OrderBy(t => t.seconds).ToArray();
                _summary.AppendLine($"Plus court M{sorted[0].round} ({sorted[0].seconds:F2} s), plus long M{sorted.Last().round} ({sorted.Last().seconds:F2} s).");
            }
            _summary.AppendLine("\n## Alertes et écrans bloqués\n");
            _summary.AppendLine(_alerts.Count == 0 ? "Aucun." : "- " + string.Join("\n- ", _alerts));
            File.WriteAllText(Path.Combine(Folder, "resume.md"), _summary.ToString());
        }
    }
}
