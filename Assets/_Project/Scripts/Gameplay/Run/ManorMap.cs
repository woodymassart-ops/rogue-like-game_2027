using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    /// <summary>Contenu d'une porte de la carte du manoir.</summary>
    public enum RoomKind { Combat, Elite, MiniBoss, Vigil, FinalBoss, Mystery, Rest, Merchant, Treasure }

    /// <summary>Une colonne de la carte : un combat, précédé d'une ou deux portes.</summary>
    public sealed class MapColumn
    {
        public MapColumn(int act, int local, int round, IReadOnlyList<RoomKind> doors)
        {
            Act = act;
            Local = local;
            Round = round;
            Doors = doors;
        }

        /// <summary>Acte de 0 (Salon) à 2 (Crypte).</summary>
        public int Act { get; }
        /// <summary>Colonne dans l'acte, de 1 à 7 (8 pour le boss final).</summary>
        public int Local { get; }
        /// <summary>Round de la run longue, de 1 à 22.</summary>
        public int Round { get; }
        /// <summary>Une porte pour les colonnes fixes, deux (gauche, droite) pour les bifurcations.</summary>
        public IReadOnlyList<RoomKind> Doors { get; }
        public bool IsFork => Doors.Count == 2;
    }

    /// <summary>
    /// Carte procédurale du manoir (docs/design/campement-carte-duo.md §2) : quatre bifurcations par acte,
    /// chaque porte d'une colonne menant aux deux portes suivantes. Entièrement déterminée par la graine,
    /// sur un flux propre à chaque acte : une relance ou un combat ne décale jamais la carte.
    /// </summary>
    public sealed class ManorMap
    {
        public const int Acts = 3, ColumnsPerAct = 7, FirstFork = 2, LastFork = 5;
        public const ulong MapStream = 0x6D61703232UL; // « map22 »

        private static readonly (int, int)[] MysteryColumns = { (2, 4), (2, 5), (3, 5) };
        private static readonly IReadOnlyList<RoomKind[][]> Layouts = Enumerate();

        private ManorMap(ulong seed, IReadOnlyList<MapColumn> columns)
        {
            Seed = seed;
            Columns = columns;
        }

        public ulong Seed { get; }
        /// <summary>Les 22 colonnes, dans l'ordre des rounds.</summary>
        public IReadOnlyList<MapColumn> Columns { get; }

        /// <summary>Nombre de dispositions valides d'un acte, avant l'inversion gauche/droite.</summary>
        public static int LayoutCount => Layouts.Count;

        public MapColumn this[int round] => Columns[round - 1];

        internal ManorMap DoubleFollowUp()
        {
            // Le deuxième couloir sans mystère est toujours sans audace.
            var columns = Columns.ToArray();
            var extra = Act(2).Last(c => c.IsFork && !c.Doors.Contains(RoomKind.Mystery));
            var doors = extra.Doors.ToArray();
            doors[Array.IndexOf(doors, RoomKind.Combat)] = RoomKind.Mystery;
            columns[extra.Round - 1] = new MapColumn(2, extra.Local, extra.Round, doors);
            return new ManorMap(Seed, columns);
        }

        public bool Audacious(int round, int door, int level)
        {
            var column = this[round];
            return level < 3 && door == 1 && column.IsFork &&
                Act(column.Act).First(c => c.IsFork && !c.Doors.Contains(RoomKind.Mystery)) == column;
        }

        public IEnumerable<MapColumn> Act(int act) => Columns.Where(c => c.Act == act);

        public static ManorMap Generate(ulong seed)
        {
            var root = new Pcg32(seed, MapStream);
            var columns = new List<MapColumn>(22);
            for (int act = 0; act < Acts; act++)
            {
                var rng = root.Fork("acte-" + act);
                var layout = Layouts[rng.NextInt(Layouts.Count)];
                for (int local = 1; local <= ColumnsPerAct; local++)
                {
                    int round = act * ColumnsPerAct + local;
                    RoomKind[] doors;
                    if (local >= FirstFork && local <= LastFork)
                    {
                        var pair = layout[local - FirstFork];
                        doors = rng.NextBool() ? new[] { pair[1], pair[0] } : new[] { pair[0], pair[1] };
                    }
                    else doors = new[] { Fixed(act, local) };
                    columns.Add(new MapColumn(act, local, round, doors));
                }
            }
            columns.Add(new MapColumn(Acts - 1, ColumnsPerAct + 1, 22, new[] { RoomKind.FinalBoss }));
            return new ManorMap(seed, columns);
        }

        private static RoomKind Fixed(int act, int local) => local switch
        {
            1 => RoomKind.Combat,
            6 => RoomKind.Elite,
            7 => act == Acts - 1 ? RoomKind.Vigil : RoomKind.MiniBoss,
            _ => throw new ArgumentOutOfRangeException(nameof(local)),
        };

        /// <summary>Vérifie les règles de la carte ; renvoie la première erreur, ou null.</summary>
        public static string Validate(ManorMap map)
        {
            if (map.Columns.Count != 22) return "22 colonnes attendues";
            for (int i = 0; i < 22; i++)
                if (map.Columns[i].Round != i + 1) return "rounds hors d'ordre en " + (i + 1);
            if (map[22].Doors.Count != 1 || map[22].Doors[0] != RoomKind.FinalBoss) return "boss final absent au round 22";
            for (int act = 0; act < Acts; act++)
            {
                var forks = map.Act(act).Where(c => c.IsFork).ToList();
                if (forks.Count != 4 || forks.Any(c => c.Local < FirstFork || c.Local > LastFork))
                    return $"acte {act} : 4 bifurcations attendues en colonnes 2 à 5";
                string error = ValidateLayout(forks.Select(c => c.Doors.ToArray()).ToArray());
                if (error != null) return $"acte {act} : {error}";
                if (map.Act(act).SelectMany(c => c.Doors).Count(k => k == RoomKind.Elite) != 1)
                    return $"acte {act} : une seule élite attendue";
            }
            return null;
        }

        private static string ValidateLayout(RoomKind[][] forks)
        {
            int Count(RoomKind k) => forks.Sum(p => p.Count(d => d == k));
            int ColumnOf(RoomKind k) => Array.FindIndex(forks, p => p.Contains(k)) + FirstFork;
            if (Count(RoomKind.Mystery) != 2 || Count(RoomKind.Rest) != 1 || Count(RoomKind.Merchant) != 1 ||
                Count(RoomKind.Treasure) != 1 || Count(RoomKind.Combat) != 3)
                return "quotas 2 mystères, 1 repos, 1 marchand, 1 trésor et 3 combats non respectés";
            if (forks.Any(p => p[0] == p[1])) return "deux portes identiques dans une colonne";
            var mysteries = Enumerable.Range(0, 4).Where(i => forks[i].Contains(RoomKind.Mystery))
                .Select(i => i + FirstFork).ToArray();
            if (!MysteryColumns.Contains((mysteries[0], mysteries[1]))) return "mystères mal espacés";
            int rest = ColumnOf(RoomKind.Rest), merchant = ColumnOf(RoomKind.Merchant), treasure = ColumnOf(RoomKind.Treasure);
            if (rest < 4) return "repos attendu en colonne 4 ou 5";
            if (merchant > 3) return "marchand attendu en colonne 2 ou 3";
            if (treasure == rest || treasure == merchant) return "trésor dans la colonne d'un service";
            return null;
        }

        // Toutes les dispositions des colonnes 2 à 5, chaque paire triée pour dédoublonner ; l'ordre
        // gauche/droite est tiré ensuite, indépendamment pour chaque colonne.
        private static IReadOnlyList<RoomKind[][]> Enumerate()
        {
            var seen = new HashSet<string>();
            var result = new List<RoomKind[][]>();
            foreach (var (m1, m2) in MysteryColumns)
            foreach (int rest in new[] { 4, 5 })
            foreach (int merchant in new[] { 2, 3 })
            for (int treasure = FirstFork; treasure <= LastFork; treasure++)
            {
                if (treasure == rest || treasure == merchant) continue;
                var slots = Enumerable.Range(0, 4).Select(_ => new List<RoomKind>()).ToArray();
                slots[m1 - FirstFork].Add(RoomKind.Mystery);
                slots[m2 - FirstFork].Add(RoomKind.Mystery);
                slots[rest - FirstFork].Add(RoomKind.Rest);
                slots[merchant - FirstFork].Add(RoomKind.Merchant);
                slots[treasure - FirstFork].Add(RoomKind.Treasure);
                if (slots.Any(s => s.Count > 2)) continue;
                foreach (var s in slots)
                    while (s.Count < 2) s.Add(RoomKind.Combat);
                var layout = slots.Select(s => s.OrderBy(k => (int)k).ToArray()).ToArray();
                if (ValidateLayout(layout) != null) continue;
                if (seen.Add(string.Join("|", layout.Select(p => p[0] + "," + p[1])))) result.Add(layout);
            }
            if (result.Count == 0) throw new InvalidOperationException("Aucune disposition de carte valide");
            return result;
        }
    }
}
