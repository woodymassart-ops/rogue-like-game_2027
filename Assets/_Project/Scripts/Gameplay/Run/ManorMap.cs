using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    /// <summary>Contenu d'une salle de la carte du manoir.</summary>
    public enum RoomKind { Combat, Elite, MiniBoss, Vigil, FinalBoss, Mystery, Rest, Merchant, Treasure }

    /// <summary>Indices de salle de gauche à droite, locaux à chaque colonne.</summary>
    public sealed class MapColumn
    {
        internal MapColumn(int round, RoomKind[] doors, int[][] exits)
        {
            Act = Math.Min(ManorMap.Acts - 1, (round - 1) / ManorMap.ColumnsPerAct);
            Local = round - ManorMap.ColumnsPerAct * Act;
            Round = round;
            Doors = doors;
            _exits = exits;
        }

        private readonly int[][] _exits;
        public IReadOnlyList<int> Exits(int room) => _exits[room];
        internal MapColumn WithRooms(RoomKind[] rooms) => new MapColumn(Round, rooms, _exits);

        /// <summary>Acte de 0 (Salon) à 2 (Crypte).</summary>
        public int Act { get; }
        /// <summary>Colonne dans l'acte, de 1 à 7 (8 pour le boss final).</summary>
        public int Local { get; }
        /// <summary>Round de la run longue, de 1 à 22.</summary>
        public int Round { get; }
        public IReadOnlyList<RoomKind> Doors { get; }
        public bool IsFork => Doors.Count > 1;
    }

    /// <summary>Un flux par acte. Les liaisons ne décalent pas les tirages des rencontres.</summary>
    public sealed class ManorMap
    {
        public const int Acts = 3, ColumnsPerAct = 7, FirstFork = 2, LastFork = 6;
        private const int LastEncounter = 5;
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

        /// <summary>Nombre de dispositions des rencontres en colonnes 2 à 5, avant l'inversion gauche/droite.</summary>
        public static int LayoutCount => Layouts.Count;

        public MapColumn this[int round] => Columns[round - 1];

        internal ManorMap DoubleFollowUp()
        {
            // Le deuxième couloir sans mystère est toujours sans audace.
            var columns = Columns.ToArray();
            var extra = Act(2).Last(c => c.IsFork && c.Local <= LastEncounter && !c.Doors.Contains(RoomKind.Mystery));
            var doors = extra.Doors.ToArray();
            doors[Array.IndexOf(doors, RoomKind.Combat)] = RoomKind.Mystery;
            columns[extra.Round - 1] = extra.WithRooms(doors);
            return new ManorMap(Seed, columns);
        }

        public bool Audacious(int round, int door, int level)
        {
            var column = this[round];
            if (level >= 3 || !column.IsFork) return false;
            // Les élites hors du calendrier fixe utilisent le cran et la prime du Rival.
            if (column.Local < LastFork && column.Doors[door] == RoomKind.Elite) return true;
            return door == 1 &&
                Act(column.Act).First(c => c.IsFork && !c.Doors.Contains(RoomKind.Mystery)) == column;
        }

        public IEnumerable<MapColumn> Act(int act) => Columns.Where(c => c.Act == act);

        public static ManorMap Generate(ulong seed)
        {
            var root = new Pcg32(seed, MapStream);
            var columns = new List<MapColumn>(22);
            for (int act = 0; act < Acts; act++)
            {
                var rng = root.Fork(FormattableString.Invariant($"acte-{act}"));
                var layout = Layouts[rng.NextInt(Layouts.Count)];
                var rooms = new List<RoomKind[]>(ColumnsPerAct) { new[] { RoomKind.Combat } };
                foreach (var pair in layout)
                    rooms.Add(rng.NextBool() ? new[] { pair[1], pair[0] } : new[] { pair[0], pair[1] });

                // Conserver les deux pistes de rencontres (dont les suites de la Crypte).
                // La piste extérieure permet de prendre une première élite puis de
                // rejoindre celle de la colonne 6, ou de rester à droite pour l'éviter.
                int elite = 3 + rng.NextInt(2);
                for (int local = FirstFork; local <= LastEncounter; local++)
                {
                    int width = local switch
                    {
                        2 => 2 + rng.NextInt(2),
                        4 => 3 + rng.NextInt(2),
                        _ => 3
                    };
                    var row = rooms[local - 1].ToList();
                    if (width >= 3) row.Add(local == elite ? RoomKind.Elite : RoomKind.Combat);
                    if (width == 4) row.Add(RoomKind.Rest);
                    rooms[local - 1] = row.ToArray();
                }
                var service = rooms.Last().Contains(RoomKind.Rest) || rng.NextBool() ? RoomKind.Merchant : RoomKind.Rest;
                rooms.Add(new[] { RoomKind.Elite, service });
                rooms.Add(new[] { act == 2 ? RoomKind.Vigil : RoomKind.MiniBoss });
                for (int i = 0; i < rooms.Count; i++)
                {
                    var exits = i + 1 == rooms.Count ? new[] { new[] { 0 } }
                        : Connect(rooms[i], rooms[i + 1], rng, i == 1);
                    columns.Add(new MapColumn(columns.Count + 1, rooms[i], exits));
                }
            }
            columns.Add(new MapColumn(22, new[] { RoomKind.FinalBoss }, new[] { Array.Empty<int>() }));
            return new ManorMap(seed, columns);
        }

        private static int[][] Connect(RoomKind[] from, RoomKind[] to, Pcg32 rng, bool firstSplit)
        {
            if (from.Length == 1) return new[] { Enumerable.Range(0, to.Length).ToArray() };
            if (to.Length == 1) return from.Select(_ => new[] { 0 }).ToArray();

            // Une liaison droite par piste commune et une seule diagonale par intervalle.
            // Les deux premières pistes permettent d'enchaîner les mystères.
            var links = from.Select((_, i) => new List<int> { Math.Min(i, to.Length - 1) }).ToArray();
            if (to.Length > from.Length) links[from.Length - 1].Add(to.Length - 1);
            bool right = to[1] == RoomKind.Mystery || from[1] != RoomKind.Mystery &&
                to[0] != RoomKind.Elite && (firstSplit || to[0] != RoomKind.Mystery && rng.NextBool());
            if (right) links[0].Add(1);
            else links[1].Insert(0, 0);
            if (from.Length >= 3 && to.Length >= 3)
            {
                if (from[2] == RoomKind.Elite || rng.NextBool()) links[2].Insert(0, 1);
                else links[1].Add(2);
            }
            return links.Select(l => l.ToArray()).ToArray();
        }

        public static string Validate(ManorMap map)
        {
            if (map.Columns.Count != 22) return "22 colonnes attendues";
            // Bit n : il existe un chemin avec exactement n élites jusqu'à cette salle.
            int[] paths = { 1 };
            int treasures = 0;
            for (int round = 1; round <= 22; round++)
            {
                var col = map[round];
                if (col.Round != round) return "Round hors d'ordre";
                if (col.Local == 1) { treasures = 0; paths = new[] { 1 }; }
                if (col.Local is >= FirstFork and <= LastFork)
                {
                    if (col.Doors.Count is < 2 or > 4 || col.Doors.Any(k => k is not
                        (RoomKind.Combat or RoomKind.Elite or RoomKind.Mystery or RoomKind.Rest or RoomKind.Merchant or RoomKind.Treasure)))
                        return $"Salles invalides au round {round}";
                    if (col.Local == 6 && !col.Doors.Any(k => k is RoomKind.Rest or RoomKind.Merchant))
                        return "Service absent avant le gardien";
                    treasures += col.Doors.Count(k => k == RoomKind.Treasure);
                    if (treasures > 1) return "Plusieurs trésors";
                }
                else
                {
                    var expected = col.Local == 1 ? RoomKind.Combat : round == 22 ? RoomKind.FinalBoss :
                        round == 21 ? RoomKind.Vigil : RoomKind.MiniBoss;
                    if (col.Doors.Count != 1 || col.Doors[0] != expected) return $"Salle fixe incorrecte au round {round}";
                }
                if (paths.Length != col.Doors.Count || paths.Contains(0)) return $"Salle inaccessible au round {round}";
                if (col.Local == 7 && (paths[0] & 5) != 5) return "Chemin sans élite ou à deux élites absent";
                if (round == 22) return col.Exits(0).Count == 0 ? null : "Sortie après le duc";
                var next = map[round + 1];
                var reached = new int[next.Doors.Count];
                int last = -1;
                for (int i = 0; i < col.Doors.Count; i++)
                {
                    var exits = col.Exits(i);
                    if (exits.Count is < 1 or > 3) return "Nombre de sorties invalide";
                    int previous = -1;
                    foreach (int j in exits)
                    {
                        if ((uint)j >= reached.Length || j <= previous || j < last ||
                            col.IsFork && next.IsFork && Math.Abs(i - j) > 1)
                            return $"Liaison invalide ou croisée au round {round}";
                        previous = last = j;
                        var kind = next.Doors[j];
                        if (kind == col.Doors[i] && kind is RoomKind.Rest or RoomKind.Merchant)
                            return "Service répété";
                        reached[j] |= paths[i] << (kind == RoomKind.Elite ? 1 : 0);
                    }
                }
                paths = reached;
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
            for (int treasure = FirstFork; treasure <= LastEncounter; treasure++)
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
