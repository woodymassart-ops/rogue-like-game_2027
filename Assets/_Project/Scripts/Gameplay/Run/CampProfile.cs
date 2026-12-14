using System;
using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Run
{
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

        public static int Reward(int round, RunPhase phase)
        {
            if (phase != RunPhase.Won && phase != RunPhase.Lost) return 0;
            // Les boss bloquent le passage. Une nouvelle tentative ne paie pas un second étage.
            int cleared = phase == RunPhase.Won ? round : round - 1;
            return 2 * (round / 3 + (cleared >= 7 ? 1 : 0) + (cleared >= 14 ? 1 : 0) + (cleared >= 22 ? 1 : 0));
        }

        public bool Settle(string id, RunState run)
        {
            if (string.IsNullOrEmpty(id) || Paid.Contains(id) || run.Round < 1 || run.Round > 22 ||
                run.Phase is not (RunPhase.Won or RunPhase.Lost)) return false;
            LastWin = run.Phase == RunPhase.Won;
            LastGain = Reward(run.Round, run.Phase);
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
