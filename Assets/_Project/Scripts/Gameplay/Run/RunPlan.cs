using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Gameplay.Run.RoundKind;

namespace RogueLikeGame.Gameplay.Run
{
    public enum RoundKind { Normal, Elite, MiniBoss, FinalBoss }

    public enum LootKind { None, Window, Commons, Relic }

    public sealed class RoundPlan
    {
        public readonly int Round, Act, BaseIncome, VeilBase, VeilCap, Window, Bonus;
        public readonly RoundKind Kind;
        public readonly LootKind Loot;
        public readonly int SilenceStart, TimeLimit;
        public readonly string Signature;
        public readonly bool Retry;
        public readonly IReadOnlyList<(BoardRow row, int column, string id, int stars)> Wave;
        public bool IsOrsolfDuo(int players) => Round == 22 && Kind == FinalBoss && players == 2;

        public CombatSettings SettingsFor(int players) =>
            new CombatSettings(columns: players * RunEngine.ColumnsPerPlayer, minimumDelay: 8,
                silenceStartTime: IsOrsolfDuo(players) ? 420 : SilenceStart,
                timeLimit: IsOrsolfDuo(players) ? 680 : TimeLimit);
        public bool Hand => Boss;
        // PV et ATQ après les étoiles, pour les vagues fixes et celles du Rival.
        private int BasePercent(int players) => Round switch
        {
            6 => 79,
            7 when Halt => players == 1 ? 185 : 215,
            7 => 145,
            13 => 135,
            14 => players == 1 ? 110 : 122,
            15 => 118,
            >= 16 and <= 19 => (players == 1 ? 162 : 126) + (Round - 16) * 4,
            20 => players == 1 ? 188 : 174,
            21 => 182,
            22 => 127,
            <= 5 => 116,
            _ => 125
        };

        public int EnemyPercent => BasePercent(1) * 72 / 100;

        // #133 : dès R8, ajuster aussi les attaques en duo et lisser le deuxième gardien.
        public int PercentFor(int players, int relicPool = 0, bool discovery = false)
        {
            // Les expéditions avec Offrandes et le mode historique sans reliques ont des économies distinctes.
            // La rotation restreinte de Découverte limite fortement les combinaisons du bot.
            if (players == 1)
            {
                if (discovery) return BasePercent(1) * 55 / 100;
                if (relicPool == 0) return EnemyPercent;
                int rate = relicPool <= 3 ? 69 : relicPool >= 8 ? 74 : 72;
                return BasePercent(1) * rate / 100;
            }
            int duo = BasePercent(2) * (relicPool > 0 ? 66 : 61) / 100;
            if (Round < 8) return duo;
            return duo * (Round == 14 ? 75 : 85) / 100;
        }

        public UnitDefinition EnemyDefinition(UnitDefinition unit, int stars, int players = 1, int relicPool = 0, bool discovery = false)
        {
            var u = RunEngine.AtStars(unit, stars);
            int percent = PercentFor(players, relicPool, discovery);
            // #126 : compenser la cinquième recrue retirée sans toucher aux combats de boss.
            int healthPercent = players == 2 && Round >= 8 && !Boss ? percent * 65 / 100 : percent;
            if (percent == 100 && healthPercent == 100) return u;
            int Scale(int value, int rate) => (int)Math.Min(int.MaxValue, (long)value * rate / 100);
            return new UnitDefinition(u.Id, u.Name, u.Race, u.Element, Math.Max(1, Scale(u.MaxHealth, healthPercent)), Scale(u.Attack, percent),
                u.Speed, u.Armor, u.MaxMana, u.StartingMana, u.CritChancePercent, u.Offensive, u.Defensive,
                u.Ultimate, u.ManaPerAttack, u.ManaPerHitTaken, u.PreferredRow, u.Periodic, u.OnDeath,
                u.Stars, u.Awakening, u.PhaseTwo, u.PhaseThreshold);
        }
        public (string id, int stars, BoardRow row, int column) Chief => RivalTables.Chiefs[Round - 1];
        public int RivalIncome => RivalTables.Income[Round - 1];
        public int RivalSlots => RivalTables.Slots[Round - 1];
        public int RivalRank => RivalTables.Rank[Round - 1];
        public int RivalMaxStars => Round < 10 ? 2 : 3;
        public bool RivalItem => Array.IndexOf(RivalTables.Gifts, Round) >= 0;
        public bool Halt => Kind == MiniBoss;
        public bool Boss => Halt || Kind == FinalBoss;

        internal RoundPlan(int round, int act, int income, int basis, int cap, string formation,
            RoundKind kind = Normal, int window = 0, string relic = null, int bonus = 0, bool retryBoss = true,
            LootKind loot = LootKind.None, int silenceStart = 300, int timeLimit = 500)
        {
            Round = round;
            Act = act;
            BaseIncome = income;
            VeilBase = basis;
            VeilCap = cap;
            Kind = kind;
            Window = window;
            Signature = relic;
            Loot = window != 0 ? LootKind.Window : relic != null ? LootKind.Relic : loot;
            SilenceStart = silenceStart;
            TimeLimit = timeLimit;
            Bonus = bonus;
            Retry = retryBoss && Boss;
            var cells = new List<(BoardRow, int, string, int)>();
            var rows = formation.Split('/');
            for (int j = 0; j < rows.Length; j++)
            {
                var codes = rows[j].Trim().Split(' ');
                for (int i = 0; i < codes.Length; i++)
                {
                    var code = codes[i];
                    if (code == ".") continue;
                    int stars = char.IsDigit(code.Last()) ? code.Last() - '0' : 1;
                    string id = code.TrimEnd('2', '3') switch
                    {
                        "G" => "guerrier", "A" => "archer", "S" => "slime", "Sp" => "spectre",
                        "Al" => "alchimiste", "T" => "tour", "P" => "pion", "F" => "fou",
                        "Y" => "ysold", "V" => "varimas", "Gr" => "grimoire", "Vt" => "veilleur",
                        "Go" => "goule",
                        "Ch" => "chandelier",
                        "Ma" => "majordome",
                        "Ra" => "rats",
                        "Ar" => "araignee-tombes",
                        "Pr" => "pretre-corrompu",
                        "Os" => "golem-os",
                        "Fe" => "feu-follet",
                        "Cn" => "chevalier-noir",
                        "So" => "sorciere-sang",
                        "Ga" => "gargouille",
                        "He" => "heraut",
                        "Cm" => "chandelier-mere",
                        "Or" => "orelie", "Gis" => "orsolf", _ => throw new ArgumentException(code)
                    };
                    cells.Add((j == 0 ? BoardRow.Front : BoardRow.Back, i, id, stars));
                }
            }
            Wave = cells.AsReadOnly();
        }
    }

    public sealed class RunPlan
    {
        public const int TargetMinutes = 40, HaltHeal = 6, DuoBossPercent = 160, InterestCap = 3;
        public static readonly IReadOnlyList<(int cost, int floor, int common, int uncommon)> Ranks =
            Array.AsReadOnly(new[] { (0,0,75,25), (5,1,60,35), (7,1,45,40),
                (8,1,30,45), (10,1,20,45), (12,6,15,40) });

        public readonly int VeilMax, MaxRank;
        public readonly IReadOnlyList<RoundPlan> Rounds;
        public RoundPlan this[int round] => Rounds[Math.Min(round, Rounds.Count) - 1];

        private RunPlan(int veil, int rank, params RoundPlan[] rounds)
        {
            VeilMax = veil;
            MaxRank = rank;
            Rounds = Array.AsReadOnly(rounds);
        }

        internal static bool IsBoss(string id) => id == "orsolf-ombre" || id == "chandelier-mere" || id == "varimas" || id == "orelie" || id == "orsolf";

        public IEnumerable<(BoardRow row, int column, string id, int stars)> Wave(int round, int players = 1)
        {
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
            if (players < 1 || players > 2) throw new ArgumentOutOfRangeException(nameof(players));
            var cells = this[round].Wave;
            bool duoFinal = this[round].IsOrsolfDuo(players);
            // Sept escortes par moitié. Retirer les deux spectres centraux,
            // le grimoire de gauche et la deuxième Ysold.
            bool Keep(int p, BoardRow row, int column, string id)
            {
                if (IsBoss(id)) return p == 0;
                if (!duoFinal) return true;
                if (row == BoardRow.Front) return column != (p == 0 ? RunEngine.ColumnsPerPlayer - 1 : 0);
                return p == 0 ? id != "grimoire" : id != "ysold";
            }
            return Enumerable.Range(0, players).SelectMany(p => cells.Where(c => Keep(p, c.row, c.column, c.id))
                .Select(c => (c.row, p * RunEngine.ColumnsPerPlayer + c.column, c.id, c.stars)));
        }

        private static UnitDefinition DuoBoss(UnitDefinition u)
        {
            var death = u.OnDeath;
            if (death != null)
                death = new SkillDefinition(death.Name, death.Trigger, death.Targeting,
                    new[] { SkillEffect.Summon(DuoBoss(death.Effects[0].SummonUnit), 1, countsForVictory: true) });
            return new UnitDefinition(u.Id, u.Name, u.Race, u.Element, u.MaxHealth * RunPlan.DuoBossPercent / 100,
                u.Attack, u.Speed, u.Armor, u.MaxMana, u.StartingMana, u.CritChancePercent, u.Offensive, u.Defensive,
                u.Ultimate, u.ManaPerAttack, u.ManaPerHitTaken, u.PreferredRow, u.Periodic, death,
                phaseTwo: u.PhaseTwo, phaseThreshold: u.PhaseThreshold);
        }

        public IEnumerable<RunEnemy> Enemies(Func<string, UnitDefinition> lookup, int round, int players = 1, int relicPool = 0, bool discovery = false)
        {
            foreach (var (row, column, id, stars) in Wave(round, players))
            {
                var definition = this[round].EnemyDefinition(lookup(id), stars, players, relicPool, discovery);
                if (players == 2 && IsBoss(id)) definition = DuoBoss(definition);
                int weight = IsBoss(id) ? 0 : id == "ysold" ? 2 * stars + 1 : stars;
                yield return new RunEnemy(new UnitPlacement(definition, CombatSide.Enemy, row, column), weight);
            }
        }

        public static RunPlan Long22 { get; } = new RunPlan(30, 6,
                new RoundPlan(1, 1, 6, 2, 8, "G G G . . / . . . . ."),
                new RoundPlan(2, 1, 4, 2, 8, "G Ra G . . / . A A . .", window: 2),
                new RoundPlan(3, 1, 4, 2, 8, "S Go S . S / . A . . .", window: 2),
                new RoundPlan(4, 1, 5, 2, 8, "Sp G Sp . G / . Ch A . .", window: 2),
                new RoundPlan(5, 1, 5, 2, 8, "Ma G2 G2 . S / A Al . . Ch"),
                new RoundPlan(6, 1, 5, 4, 10, "Ma Go2 G2 . Sp / Ch Y . . .", Elite, loot: LootKind.Relic),
                new RoundPlan(7, 1, 6, 6, 10, "P T P . P / . Cm F . .", MiniBoss, relic: "pion_duc", bonus: 5),
                new RoundPlan(8, 2, 6, 3, 10, "P2 S2 T2 G2 P2 / . Pr2 F2 Gr ."),
                new RoundPlan(9, 2, 6, 3, 10, "G2 Ar2 P2 Sp2 G2 / A2 Gr2 Al2 Gr2 A2", window: 9),
                new RoundPlan(10, 2, 6, 3, 10, "G2 P2 Os3 P2 G2 / . Gr2 Al2 Gr2 A2", window: 9),
                new RoundPlan(11, 2, 7, 3, 10, "Sp2 G3 T2 G3 Sp2 / Gr2 Fe2 F3 Al2 A2", window: 11),
                new RoundPlan(12, 2, 7, 3, 10, "G3 Ar2 T3 P3 G3 / Gr2 Pr2 F3 Gr2 A3", window: 11),
                new RoundPlan(13, 2, 7, 5, 12, "Sp3 Ar2 Os2 G3 Sp3 / Pr3 Y2 Fe2 Gr3 .", Elite, bonus: 3, loot: LootKind.Commons),
                new RoundPlan(14, 2, 7, 7, 12, "P3 T3 P3 T3 P3 / Gr3 Or F3 Gr3 F3", MiniBoss, relic: "plume", bonus: 8),
                new RoundPlan(15, 3, 7, 4, 12, "G3 P3 Ga3 P3 G3 / Gr2 A3 Al2 A3 Gr2"),
                new RoundPlan(16, 3, 8, 4, 12, "G3 P3 Vt3 P3 G3 / Gr3 Al3 So3 Gr3 A3", window: 16),
                new RoundPlan(17, 3, 8, 4, 12, "Sp3 G3 Vt3 G3 Sp3 / Gr3 He3 F3 Gr3 A3", window: 16),
                new RoundPlan(18, 3, 8, 4, 12, "G3 Sp3 Cn3 Sp3 G3 / Gr3 Al3 F3 Gr3 A3", window: 18),
                new RoundPlan(19, 3, 8, 4, 12, "P3 Vt3 Ga3 Vt3 P3 / Gr3 Al3 So3 Gr3 A3", window: 18),
                new RoundPlan(20, 3, 9, 6, 14, "Sp3 Cn3 Ga3 Sp3 Sp3 / He3 Al3 So3 Gr3 F3", Elite, relic: "linceul"),
                new RoundPlan(21, 3, 9, 4, 12, "G3 Sp3 Vt3 Sp3 G3 / Gr3 Al3 F3 Al3 A3"),
                new RoundPlan(22, 3, 9, 10, 15, "Sp3 Vt3 Gis Vt3 Sp3 / Gr3 Al3 F3 Y2 F3", FinalBoss, silenceStart: 360, timeLimit: 560));

        public static RunPlan Prototype7 { get; } = new RunPlan(20, 5,
            Long22.Rounds.Take(6).Append(new RoundPlan(7, 1, 6, 6, 10, "P T P . P / . Cm F . .",
                FinalBoss, relic: "pion_duc", retryBoss: false)).ToArray());
    }
}
