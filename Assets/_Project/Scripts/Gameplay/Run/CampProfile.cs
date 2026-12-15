using System;
using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Run
{
    // Barème #118, commun aux deux joueurs.
    public sealed class RunScore
    {
        public readonly long RemainingLights;
        public readonly int ThreeStars;
        public readonly int Round, MiniBosses, Bosses, Elites, Lights, Stars, Victory;
        public int Total => Round + MiniBosses + Bosses + Elites + Lights + Stars + Victory;
        // Arrondi supérieur pour que même le premier round rapporte.
        public int Archives => (Total + 34) / 35;
        public IReadOnlyList<string> Tips { get; }

        public RunScore(RunState run)
        {
            long lights = 0;
            int stars = 0, bench = 0;
            foreach (var player in run.Players)
            {
                // Un achat à crédit ne doit pas réduire le score.
                lights += Math.Max(0, player.Lueurs);
                foreach (var unit in player.Units)
                {
                    if (unit.Stars == 3) stars++;
                    if (unit.OnBench && unit.Stars >= 2) bench++;
                }
            }

            Round = run.Round * 20;
            MiniBosses = run.MiniBossWins * 40;
            Bosses = run.BossWins * 60;
            Elites = run.EliteWins * 10;
            RemainingLights = lights;
            ThreeStars = stars;
            Lights = (int)Math.Min(10, lights);
            Stars = Math.Min(3, stars) * 10;
            Victory = run.Phase == RunPhase.Won ? 70 : 0;

            var tips = new List<string>(3);
            if (lights > 10)
                tips.Add($"{lights} lueurs restantes. Dépense le surplus avant le combat.");
            if (bench > 0)
                tips.Add("Une recrue renforcée est en réserve. Compare-la aux titulaires.");
            if (run.Phase == RunPhase.Lost && run.Attempt > 0)
                tips.Add($"Boss affronté {run.Attempt + 1} fois. Change ta première ligne entre les essais.");
            if (tips.Count == 0)
                tips.Add(stars == 0
                    ? "Aucune unité trois étoiles. Achète des doublons pour fusionner."
                    : "Protège tes unités trois étoiles des Ronces.");
            Tips = tips;
        }
    }

    [Serializable]
    public sealed class CampProfile
    {
        public const int CurrentVersion = 2;
        public int Version;
        public int Archives;
        public int LastGain;
        public bool LastWin;
        public CampKit Kit;
        public List<CampChoice> Unlocked;
        public List<string> Paid;

        public static CampProfile New() => new CampProfile
        {
            Version = CurrentVersion, Paid = new List<string>(), Unlocked = new List<CampChoice>()
        };

        // La v1 ne conservait que le portefeuille et les reçus.
        public bool Migrate()
        {
            if (Version == 1)
            {
                Paid ??= new List<string>();
                Unlocked = new List<CampChoice>();
                Kit = default;
                Version = CurrentVersion;
            }
            return Version == CurrentVersion && Archives >= 0 && Paid != null && Unlocked != null &&
                Kit.Valid && Owns(Kit.Talent) && Owns(Kit.Ultimate) && Owns(Kit.Tool) &&
                Unlocked.TrueForAll(c => Price(c) >= 0);
        }

        public bool Settle(string id, RunState run)
        {
            if (string.IsNullOrEmpty(id) || Paid.Contains(id) || run.Round < 1 || run.Round > 22 ||
                run.Phase is not (RunPhase.Won or RunPhase.Lost)) return false;
            LastWin = run.Phase == RunPhase.Won;
            LastGain = new RunScore(run).Archives;
            Archives += LastGain;
            Paid.Add(id);
            return true;
        }

        public bool Owns(CampChoice c) => c == 0 || Unlocked.Contains(c);

        public int Price(CampChoice c) => c switch
        {
            CampChoice.Front => 4,
            CampChoice.Back => Owns(CampChoice.Front) ? 4 : -1,
            CampChoice.Guard => 8,
            CampChoice.Assault => Owns(CampChoice.Guard) ? 6 : -1,
            CampChoice.Spur => 8,
            CampChoice.Incense or CampChoice.Hourglass => Owns(CampChoice.Spur) ? 6 : -1,
            _ => -1
        };

        public bool Unlock(CampChoice c)
        {
            int cost = Price(c);
            if (cost < 0 || cost > Archives || Owns(c)) return false;
            Archives -= cost;
            Unlocked.Add(c);
            return true;
        }

        public bool Select(CampKit kit)
        {
            if (!kit.Valid || !Owns(kit.Talent) || !Owns(kit.Ultimate) || !Owns(kit.Tool)) return false;
            Kit = kit;
            return true;
        }
    }
}
