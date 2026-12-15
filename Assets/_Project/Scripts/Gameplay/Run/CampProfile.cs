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
        public static int Multiplier(int threat) => 100 + 10 * threat;
        public readonly int Percent;
        public int Total => (Round + MiniBosses + Bosses + Elites + Lights + Stars + Victory) * Percent / 100;
        // Arrondi supérieur pour que même le premier round rapporte.
        public int Archives => (Total + 34) / 35;
        public IReadOnlyList<string> Tips { get; }

        public RunScore(RunState run)
        {
            Percent = Multiplier(run.Threat);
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
    public struct HeroTree
    {
        public int Blade, Guard, Veil;
        public bool Valid => (uint)Blade <= 4 && (uint)Guard <= 4 && (uint)Veil <= 4;
        public int Rank(int branch) => branch switch { 0 => Blade, 1 => Guard, 2 => Veil, _ => -1 };
        public static int Cost(int rank) => rank >= 1 && rank <= 4 ? rank * 4 : 0;
        private static int Spent(int rank) => 2 * rank * (rank + 1);
        public int Refund => Spent(Blade) + Spent(Guard) + Spent(Veil);
    }

    public enum DiscoveryTopic
    {
        ElementCombo = 0,
        Terrain = 1,
        LastingEffect = 2,
        Ultimate = 3
    }

    [Serializable]
    public sealed class CampProfile
    {
        public const int CurrentVersion = 3;
        public const int DiscoveryRuns = 2;
        public HeroTree Tree;
        public int MaxThreat, Threat;
        public bool DiscoveryDisabled;
        public int SeenTopicsMask;

        /// <summary>Vrai en solo, Menace 0, pour les deux premières runs du profil tant que l'option n'est pas coupée (#125).</summary>
        public bool UseDiscovery(int players = 1, int? threat = null) =>
            players == 1 && (threat ?? Threat) == 0 && !DiscoveryDisabled && (Paid?.Count ?? 0) < DiscoveryRuns;

        public bool HasSeen(DiscoveryTopic topic) =>
            (uint)topic <= (uint)DiscoveryTopic.Ultimate && (SeenTopicsMask & (1 << (int)topic)) != 0;

        /// <summary>Enregistre la première apparition d'un système ; retourne vrai une seule fois par profil.</summary>
        public bool MarkSeen(DiscoveryTopic topic)
        {
            if ((uint)topic > (uint)DiscoveryTopic.Ultimate) return false;
            int bit = 1 << (int)topic;
            if ((SeenTopicsMask & bit) != 0) return false;
            SeenTopicsMask |= bit;
            return true;
        }

        public bool Buy(int branch)
        {
            int cost = HeroTree.Cost(Tree.Rank(branch) + 1);
            if (cost == 0 || Archives < cost) return false;
            Archives -= cost;
            if (branch == 0) Tree.Blade++;
            else if (branch == 1) Tree.Guard++;
            else Tree.Veil++;
            return true;
        }

        public void ResetTree()
        {
            Archives += Tree.Refund;
            Tree = default;
        }

        public bool ChooseThreat(int level)
        {
            if ((uint)level > MaxThreat) return false;
            Threat = level;
            return true;
        }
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
                Version = 2;
            }
            if (Version is not (2 or CurrentVersion) || Archives < 0 || Paid == null || Unlocked == null ||
                !Kit.Valid || !Owns(Kit.Talent) || !Owns(Kit.Ultimate) || !Owns(Kit.Tool) ||
                !Unlocked.TrueForAll(c => Price(c) >= 0) || !Tree.Valid ||
                (uint)MaxThreat > 5 || (uint)Threat > MaxThreat || SeenTopicsMask < 0) return false;
            if (Version == 2)
            {
                long refund = Archives;
                foreach (var choice in new HashSet<CampChoice>(Unlocked)) refund += Price(choice);
                if (refund > int.MaxValue) return false;
                Archives = (int)refund;
                Unlocked.Clear();
                Kit = default;
                Version = CurrentVersion;
            }
            return true;
        }

        public bool Settle(string id, RunState run)
        {
            if (string.IsNullOrEmpty(id) || Paid.Contains(id) || run.Round < 1 || run.Round > 22 ||
                run.Phase is not (RunPhase.Won or RunPhase.Lost)) return false;
            LastWin = run.Phase == RunPhase.Won;
            if (LastWin && run.Threat == MaxThreat && MaxThreat < 5) MaxThreat++;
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
