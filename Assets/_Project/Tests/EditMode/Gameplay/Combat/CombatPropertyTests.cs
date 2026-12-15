using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    public sealed class CombatPropertyTests
    {
        [Test, Timeout(30000)]
        public void TwoHundredBoardsRespectJournalAndReplayInvariants()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var rng = new Pcg32(seed, 22);
                var board = new List<UnitPlacement>();
                foreach (var side in new[] { CombatSide.Player, CombatSide.Enemy })
                {
                    var cells = Enumerable.Range(0, 8).ToArray();
                    rng.Shuffle(cells);
                    foreach (int cell in cells.Take(rng.NextInt(1, 9)))
                        board.Add(new UnitPlacement(Fighter(rng), side, (BoardRow)(cell / 4), cell % 4));
                }

                var setup = new CombatSetup(board, seed);
                var result = CombatSimulator.Run(setup);
                CheckJournal(result, setup.Settings, $"Graine {seed}");
                Assert.That(CombatSimulator.Run(setup).Fingerprint, Is.EqualTo(result.Fingerprint), $"Rejeu {seed}");
                board.Reverse();
                var reversed = CombatSimulator.Run(new CombatSetup(board, seed));
                Assert.That(reversed.Fingerprint, Is.EqualTo(result.Fingerprint), $"Permutation {seed}");
            }
        }

        [Test, Timeout(30000)]
        public void TwoHundredBoardsWithLastingEffectsReplayEveryHealthChange()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var rng = new Pcg32(seed, 115);
                var board = new List<UnitPlacement>();
                foreach (var side in new[] { CombatSide.Player, CombatSide.Enemy })
                    for (int column = 0; column < 4; column++)
                    {
                        var kind = (EffectKind)rng.NextInt((int)EffectKind.Poison, (int)EffectKind.Slow + 1);
                        bool support = kind == EffectKind.Haste || kind == EffectKind.Regeneration;
                        int amount = kind == EffectKind.Haste || kind == EffectKind.Slow ? 30 : rng.NextInt(1, 10);
                        var bonus = SkillEffect.Lasting(kind, amount, rng.NextInt(1, 5),
                            support ? EffectScope.Self : EffectScope.Targets);
                        board.Add(new UnitPlacement(Fighter(rng, bonus), side, BoardRow.Front, column));
                    }

                var result = CombatSimulator.Run(new CombatSetup(board, seed));
                var replay = new RogueLikeGame.UI.CombatReplay(result);
                while (replay.Step()) { }
                foreach (var piece in replay.Pieces)
                {
                    Assert.That(piece.Health, Is.EqualTo(result.Units[piece.Id].FinalHealth), $"PV {seed}");
                    Assert.That(piece.Shield, Is.GreaterThanOrEqualTo(0), $"Bouclier {seed}");
                    Assert.That(piece.Dead, Is.EqualTo(!result.Units[piece.Id].IsAlive), $"Mort {seed}");
                }
                board.Reverse();
                Assert.That(CombatSimulator.Run(new CombatSetup(board, seed)).Fingerprint,
                    Is.EqualTo(result.Fingerprint), $"Permutation {seed}");
            }
        }

        private static UnitDefinition Fighter(Pcg32 rng, SkillEffect lasting = null)
        {
            var minion = new UnitDefinition("pet", "Pet", Race.None, Element.None, 15, 4, 5);
            var bonus = lasting ?? rng.Pick(new[]
            {
                SkillEffect.ManaSteal(12), SkillEffect.Stun(8), SkillEffect.Summon(minion),
                SkillEffect.Heal(100, 8, EffectScope.Self), SkillEffect.SwapRows()
            });
            var ultimate = new SkillDefinition("Zone", SkillTrigger.ManaFull, TargetRule.EnemySplash,
                new[] { SkillEffect.Damage(150), bonus });
            var defense = new SkillDefinition("Soin", SkillTrigger.SelfHealthAtOrBelow, TargetRule.AllyAll,
                lasting == null ? new[] { SkillEffect.Heal(100, 10) }
                    : new[] { SkillEffect.Heal(100, 10), SkillEffect.Shield(0, 3) }, 10, 1, 2);
            int mana = rng.NextInt(20, 81);
            return new UnitDefinition("unit", "Unit", Race.None, Element.None, rng.NextInt(20, 121),
                rng.NextInt(3, 14), rng.NextInt(3, 7), rng.NextInt(5), mana, rng.NextInt(mana + 1),
                rng.NextInt(51), SkillDefinition.BasicAttack((TargetRule)rng.NextInt(1, 5)), defense, ultimate);
        }

        private static void CheckJournal(CombatResult result, CombatSettings settings, string context)
        {
            Assert.That(result.EndTime, Is.LessThanOrEqualTo((long)settings.TimeLimit), context);
            Assert.That(result.ActionCount, Is.LessThan(settings.MaxActions), context);
            var end = result.Events.Last();
            Assert.That(end.Type, Is.EqualTo(CombatEventType.CombatEnded), context);
            Assert.That(end.Time, Is.EqualTo(result.EndTime), context);
            Assert.That(end.Outcome, Is.EqualTo(result.Outcome), context);

            var hp = result.Units.Select(u => u.Definition.MaxHealth).ToArray();
            var mana = result.Units.Select(u => u.Definition.StartingMana).ToArray();
            var dead = new bool[hp.Length];
            long previous = 0;
            foreach (var e in result.Events)
            {
                if (e.Time < previous || (e.Actor >= 0 && dead[e.Actor]))
                    Assert.Fail($"{context} : temps décroissant ou acteur mort, {e}");
                previous = e.Time;
                int id = e.Target;
                switch (e.Type)
                {
                    case CombatEventType.Damage:
                    case CombatEventType.Heal:
                        hp[id] += e.Type == CombatEventType.Heal ? e.Amount : -e.Amount;
                        if (dead[id] || e.Amount < 0 || hp[id] != e.After || hp[id] < 0 ||
                            hp[id] > result.Units[id].Definition.MaxHealth)
                            Assert.Fail($"{context} : PV incohérents, {e}");
                        break;
                    case CombatEventType.ManaChanged:
                        mana[id] += e.Amount;
                        if (mana[id] != e.After || mana[id] < 0 || mana[id] > result.Units[id].Definition.MaxMana)
                            Assert.Fail($"{context} : mana incohérent, {e}");
                        break;
                    case CombatEventType.UnitDied:
                        if (dead[id] || hp[id] != 0) Assert.Fail($"{context} : mort incohérente, {e}");
                        dead[id] = true;
                        break;
                }
            }

            foreach (var unit in result.Units)
            {
                Assert.That(unit.FinalHealth, Is.EqualTo(hp[unit.Id]), context);
                Assert.That(unit.IsAlive, Is.EqualTo(!dead[unit.Id]), context);
            }
            bool Standing(CombatSide side) => result.Units.Any(u => u.Side == side && !u.IsSummon && !dead[u.Id]);
            bool player = Standing(CombatSide.Player);
            bool enemy = Standing(CombatSide.Enemy);
            var outcome = player == enemy ? CombatOutcome.Draw : player ? CombatOutcome.Victory : CombatOutcome.Defeat;
            Assert.That(result.Outcome, Is.EqualTo(outcome), context);
            if (player && enemy) Assert.That(result.EndTime, Is.EqualTo(settings.TimeLimit), context);
        }
    }
}
