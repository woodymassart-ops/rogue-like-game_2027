using System;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    public enum RivalPolicy { Smart, Random }

    public sealed class RivalSettings
    {
        public readonly Func<string, UnitDefinition> Lookup;
        public readonly int Level, DuoBudgetPercent;
        public readonly RivalPolicy Policy;
        public RivalSettings(Func<string, UnitDefinition> lookup, int level = 1, int duoBudgetPercent = 100,
            RivalPolicy policy = RivalPolicy.Smart)
        {
            Lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
            if ((uint)level >= Levels.Length) throw new ArgumentOutOfRangeException(nameof(level));
            if (duoBudgetPercent < 0 || duoBudgetPercent > 1000) throw new ArgumentOutOfRangeException(nameof(duoBudgetPercent));
            Level = level;
            DuoBudgetPercent = duoBudgetPercent;
            Policy = policy;
        }

        private static readonly (int budget,int error,int depth,int scout)[] Levels =
            { (80,35,1,0), (100,12,2,50), (110,4,3,100), (125,0,3,100) };
        public int Error => Levels[Level].error;
        public int Depth => Levels[Level].depth;
        public int Scout => Policy == RivalPolicy.Random ? 0 : Levels[Level].scout;
        public int Income(RoundPlan line, bool duo, int interest = 0, int modifier = 0)
        {
            long budget = Levels[Level].budget * (100 + 2 * interest + modifier);
            if (line.Act < 3) budget = Math.Min(budget, Levels[3].budget * 100);
            return (int)((line.RivalIncome * budget * (duo ? DuoBudgetPercent : 100) + 999999) / 1000000);
        }
    }
}
