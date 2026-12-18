using System;
using System.Linq;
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
        // #133 : une Archive garantie, une tous les trois rounds et une pour la victoire.
        public int Archives => 1 + Round / (20 * 3) + (Victory > 0 ? 1 : 0);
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
            if (run.Phase == RunPhase.Lost && !string.IsNullOrEmpty(run.DefeatCause))
                tips.Add(run.DefeatCause);
            else if (run.Phase == RunPhase.Lost && run.Attempt > 0)
                tips.Add($"Boss affronté {run.Attempt + 1} fois.");
            if (tips.Count == 0)
                tips.Add(stars == 0
                    ? "Aucune unité trois étoiles. Achète des doublons pour fusionner."
                    : "Protège tes unités trois étoiles des Ronces.");
            Tips = tips;
        }
    }

    /// <summary>
    /// Arbre de choix exclusifs du héros (#130, #137) : 4 paliers (4, 8, 12, 16 Archives),
    /// 2 options exclusives par palier (0 = trait de base, 1 = option 1, 2 = option 2),
    /// modifiables gratuitement au Domaine entre deux runs.
    /// Les champs Blade/Guard/Veil ne servent qu'à lire et migrer les sauvegardes v3 (#120).
    /// </summary>
    [Serializable]
    public struct HeroTree
    {
        public const int TierCount = 4;
        public const int OptionsPerTier = 2;
        public const int MaxHealthBonus = 15;

        // Anciens rangs #120, conservés uniquement pour la désérialisation et la migration v3 → v4.
        public int Blade, Guard, Veil;

        // Paliers débloqués (0 à 4) et option active par palier (0 = base, 1 ou 2).
        public int Unlocked;
        // Instantané par siège transmis avec les choix à la création de la partie.
        public int DomainLevel;
        // Masque des améliorations du Domaine acquises (bits 1..7 = CampChoice.Front..Hourglass).
        // Si 0 avec DomainLevel > 0 (ancienne sauvegarde), repli ordonné 1..DomainLevel.
        public int DomainMask;
        public int Hero;
        // #157 : plafond méta PV à +15 % (+2 % par palier héros, +1 % par amélioration du Domaine).
        public int HealthBonus => Math.Min(MaxHealthBonus, 2 * Unlocked + DomainLevel);
        public int Choice1, Choice2, Choice3, Choice4;

        public bool HasDomain(CampChoice choice)
        {
            int bit = (int)choice;
            if (bit < 1 || bit > CampProfile.DomainMax) return false;
            return DomainMask != 0 ? (DomainMask & (1 << bit)) != 0 : bit <= DomainLevel;
        }

        public bool HasLegacy => Blade != 0 || Guard != 0 || Veil != 0;
        public bool LegacyValid => (uint)Blade <= TierCount && (uint)Guard <= TierCount && (uint)Veil <= TierCount;

        public bool Valid =>
            (uint)Hero < Heroes.Count && !HasLegacy && (uint)DomainLevel <= CampProfile.DomainMax &&
            (DomainMask & ~0xFE) == 0 &&
            (uint)Unlocked <= TierCount &&
            ValidChoice(1, Choice1) &&
            ValidChoice(2, Choice2) &&
            ValidChoice(3, Choice3) &&
            ValidChoice(4, Choice4);

        private bool ValidChoice(int tier, int choice) =>
            tier <= Unlocked ? (uint)choice <= OptionsPerTier : choice == 0;

        public int Choice(int tier) => tier switch
        {
            1 => Choice1,
            2 => Choice2,
            3 => Choice3,
            4 => Choice4,
            _ => -1
        };

        public bool IsUnlocked(int tier) => tier >= 1 && tier <= Unlocked;

        public bool IsActive(int tier, int option) =>
            option >= 1 && option <= OptionsPerTier && IsUnlocked(tier) && Choice(tier) == option;

        public int ActiveCount =>
            (Choice1 > 0 ? 1 : 0) + (Choice2 > 0 ? 1 : 0) + (Choice3 > 0 ? 1 : 0) + (Choice4 > 0 ? 1 : 0);

        public static int Cost(int tier) => tier >= 1 && tier <= TierCount ? tier * 4 : 0;
        private static int Spent(int tiers) => 2 * tiers * (tiers + 1);
        public int LegacyRefund => Spent(Blade) + Spent(Guard) + Spent(Veil);
        public int Refund => Spent(Unlocked);
        public static int MaxCost => Spent(TierCount);

        public bool SetChoice(int tier, int option)
        {
            if (!IsUnlocked(tier) || (uint)option > OptionsPerTier) return false;
            switch (tier)
            {
                case 1: Choice1 = option; return true;
                case 2: Choice2 = option; return true;
                case 3: Choice3 = option; return true;
                case 4: Choice4 = option; return true;
                default: return false;
            }
        }

        public bool MigrateLegacy(out int surplus)
        {
            surplus = 0;
            if (!LegacyValid || Unlocked != 0 || Choice1 != 0 || Choice2 != 0 || Choice3 != 0 || Choice4 != 0)
                return false;
            int spent = LegacyRefund;
            int tiers = 0;
            for (int t = 1; t <= TierCount; t++)
                if (Spent(t) <= spent) tiers = t;
            surplus = spent - Spent(tiers);
            Unlocked = tiers;
            Choice1 = tiers >= 1 ? 1 : 0;
            Choice2 = tiers >= 2 ? 1 : 0;
            Choice3 = tiers >= 3 ? 1 : 0;
            Choice4 = tiers >= 4 ? 1 : 0;
            Blade = Guard = Veil = 0;
            return true;
        }

        public static HeroTree WithChoices(int unlocked, int c1 = 0, int c2 = 0, int c3 = 0, int c4 = 0)
        {
            var tree = new HeroTree
            {
                Unlocked = unlocked, Choice1 = c1, Choice2 = c2, Choice3 = c3, Choice4 = c4
            };
            if (!tree.Valid) throw new ArgumentException("Arbre de talents invalide.");
            return tree;
        }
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
        public const int CurrentVersion = 8;
        public List<string> Discovered = new List<string>();
        public int DiscoveryCount => Discovered.Count;

        public bool Discover(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Discovered.Contains(id)) return false;
            Discovered.Add(id);
            return true;
        }

        // Les Archives achètent les paliers du groupe. Chaque héros mémorise ses options.
        public HeroTree[] Builds = new HeroTree[Heroes.Count];
        public bool Available(int index) => (uint)index < Heroes.Count &&
            ((Paid?.Count ?? 0) >= Heroes.Runs(index) || TotalArchives >= Heroes.Archives(index));

        public int DomainMask
        {
            get
            {
                int mask = 0;
                if (Unlocked != null)
                    foreach (var c in Unlocked)
                        if ((int)c >= 1 && (int)c <= DomainMax) mask |= 1 << (int)c;
                return mask;
            }
        }

        public HeroTree ForHero(int index)
        {
            var tree = index == Tree.Hero ? Tree : Builds[index];
            tree.Hero = index;
            tree.Unlocked = Tree.Unlocked;
            tree.DomainLevel = Unlocked.Count;
            tree.DomainMask = DomainMask;
            return tree;
        }

        // Le choix mémorisé à l’ouverture reste proposé pendant toute la sélection.
        public int[] HeroOffers(ulong seed)
        {
            var pool = Enumerable.Range(0, Heroes.Count).Where(i => i != Tree.Hero && Available(i)).ToList();
            var rng = new Random.Pcg32(seed, 0).Fork("heroes");
            while (pool.Count > 2) pool.RemoveAt(rng.NextInt(pool.Count));
            pool.Insert(0, Tree.Hero);
            return pool.ToArray();
        }

        public bool SelectHero(int index)
        {
            if (!Available(index)) return false;
            Builds[Tree.Hero] = Tree;
            Tree = ForHero(index);
            Tree.DomainLevel = 0;
            Tree.DomainMask = 0;
            return true;
        }

        public int KnownRelics = 3;
        public int KnownEngineItems = 2;

        private long TotalArchives => (long)Archives + Tree.Refund + (Unlocked?.ConvertAll(Price).Sum() ?? 0);

        public int RelicPool
        {
            get
            {
                long a = TotalArchives;
                int r = Paid?.Count ?? 0;
                int byProgress =
                    r >= 18 || a >= 82 ? 10 :
                    r >= 15 || a >= 74 ? 9 :
                    r >= 12 || a >= 62 ? 8 :
                    r >= 9 || a >= 48 ? 6 :
                    r >= 6 || a >= 30 ? 5 :
                    r >= 3 || a >= 12 ? 4 : 3;
                if (Owns(CampChoice.Guard)) byProgress += 2;
                int byThreat = MaxThreat switch
                {
                    >= 5 => 10,
                    4 => 9,
                    3 => 8,
                    2 => 6,
                    1 => 5,
                    _ => 3
                };
                return Math.Min(RunEngine.TotalRelics, Math.Max(KnownRelics, Math.Max(byProgress, byThreat)));
            }
        }

        public int EngineItemPool
        {
            get
            {
                long a = TotalArchives;
                int r = Paid?.Count ?? 0;
                int byProgress =
                    r >= 15 || a >= 74 ? 10 :
                    r >= 12 || a >= 62 ? 9 :
                    r >= 9 || a >= 48 ? 8 :
                    r >= 6 || a >= 30 ? 6 :
                    r >= 3 || a >= 12 ? 4 : 2;
                if (Owns(CampChoice.Spur)) byProgress += 2;
                int byThreat = MaxThreat switch
                {
                    >= 4 => 10,
                    3 => 9,
                    2 => 8,
                    1 => 6,
                    _ => 2
                };
                return Math.Min(RunEngine.TotalEngineItems, Math.Max(KnownEngineItems, Math.Max(byProgress, byThreat)));
            }
        }
        public const int DiscoveryRuns = 2;
        public HeroTree Tree;
        public const int DomainMax = 7;

        public HeroTree RunTree
        {
            get
            {
                var tree = Tree;
                tree.DomainLevel = Unlocked.Count;
                tree.DomainMask = DomainMask;
                return tree;
            }
        }

        public CampChoice NextUpgrade
        {
            get
            {
                for (int i = 1; i <= DomainMax; i++)
                    if (!Owns((CampChoice)i)) return (CampChoice)i;
                return CampChoice.None;
            }
        }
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

        /// <summary>Débloque le palier suivant (coûts 4, 8, 12, 16 Archives) et active l'option choisie (1 par défaut).</summary>
        public bool UnlockTier(int tier, int option = 1)
        {
            if (tier != Tree.Unlocked + 1 || tier > HeroTree.TierCount ||
                option < 1 || option > HeroTree.OptionsPerTier) return false;
            int cost = HeroTree.Cost(tier);
            if (cost == 0 || Archives < cost) return false;
            Archives -= cost;
            Tree.Unlocked = tier;
            Tree.SetChoice(tier, option);
            return true;
        }

        public bool UnlockNextTier(int option = 1) => UnlockTier(Tree.Unlocked + 1, option);

        /// <summary>Bascule gratuitement l'option active d'un palier débloqué (0 = base, 1 ou 2 = choix exclusif).</summary>
        public bool SelectOption(int tier, int option) => Tree.SetChoice(tier, option);

        public void ResetTree()
        {
            Archives += Tree.Refund;
            int hero = Tree.Hero;
            Builds = new HeroTree[Heroes.Count];
            Tree = new HeroTree { Hero = hero };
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

        public bool Validate() =>
            Version == CurrentVersion && Discovered != null && !Discovered.Any(string.IsNullOrWhiteSpace) &&
            Discovered.Distinct().Count() == DiscoveryCount && KnownRelics is >= 3 and <= RunEngine.TotalRelics &&
            KnownEngineItems is >= 2 and <= RunEngine.TotalEngineItems && Archives >= 0 && Paid != null && Unlocked != null &&
            Kit.Valid && Owns(Kit.Talent) && Owns(Kit.Ultimate) && Owns(Kit.Tool) &&
            Unlocked.TrueForAll(c => Price(c) >= 0) && new HashSet<CampChoice>(Unlocked).Count == Unlocked.Count &&
            Tree.DomainLevel == 0 && Tree.DomainMask == 0 && Tree.Valid && Available(Tree.Hero) &&
            Builds?.Length == Heroes.Count && Builds.All(t => t.Valid && t.Unlocked <= Tree.Unlocked) &&
            (uint)MaxThreat <= 5 && (uint)Threat <= MaxThreat && SeenTopicsMask >= 0;

        // La v1 ne conservait que le portefeuille et les reçus ; la v2 remboursait l'ancien campement ;
        // la v3 convertit les anciens rangs cumulables (#120) en paliers exclusifs (#130) sans perdre d'Archives.
        public bool Migrate()
        {
            if (Version == 1)
            {
                Paid ??= new List<string>();
                Unlocked = new List<CampChoice>();
                Kit = default;
                Version = 2;
            }
            if (Version is not (2 or 3 or 4 or 5 or 6 or 7 or CurrentVersion) || Archives < 0 || Paid == null || Unlocked == null ||
                !Kit.Valid || !Owns(Kit.Talent) || !Owns(Kit.Ultimate) || !Owns(Kit.Tool) ||
                !Unlocked.TrueForAll(c => Price(c) >= 0) ||
                (uint)MaxThreat > 5 || (uint)Threat > MaxThreat || SeenTopicsMask < 0) return false;
            if (Version == 2)
            {
                if (!Tree.Valid) return false;
                long refund = Archives;
                foreach (var choice in new HashSet<CampChoice>(Unlocked)) refund += Price(choice);
                if (refund > int.MaxValue) return false;
                Archives = (int)refund;
                Unlocked.Clear();
                Kit = default;
                Version = 3;
            }
            if (Version == 3)
            {
                if (Tree.HasLegacy)
                {
                    if (!Tree.MigrateLegacy(out int surplus)) return false;
                    long total = (long)Archives + surplus;
                    if (total > int.MaxValue) return false;
                    Archives = (int)total;
                }
                else if (!Tree.Valid) return false;
                Version = 4;
            }
            if (Version == 4)
            {
                KnownRelics = 3;
                KnownRelics = RelicPool;
                Version = 5;
            }
            if (Version == 5)
            {
                KnownRelics = Math.Max(3, KnownRelics);
                KnownRelics = RelicPool;
                KnownEngineItems = 2;
                KnownEngineItems = EngineItemPool;
                Version = 6;
            }
            if (Version == 6)
            {
                Builds = new HeroTree[Heroes.Count];
                Tree.Hero = 0;
                Version = 7;
            }
            if (Version == 7)
            {
                Discovered = new List<string>();
                Version = CurrentVersion;
            }
            // Les premiers profils v7 n’avaient que quatre héros.
            if (Builds?.Length == 4) Array.Resize(ref Builds, Heroes.Count);
            Tree.DomainMask = 0;
            return Validate();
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
            KnownRelics = RelicPool;
            KnownEngineItems = EngineItemPool;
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
            KnownRelics = RelicPool;
            KnownEngineItems = EngineItemPool;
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
