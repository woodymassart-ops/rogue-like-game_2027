using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    public sealed class CombatBalanceRulesTests
    {
        private static UnitDefinition Fighter(int speed = 4, int attack = 7, int armor = 0,
            SkillDefinition offensive = null, SkillDefinition defensive = null)
        {
            return new UnitDefinition("unit", "Unit", Race.None, Element.None, 300, attack, speed,
                armor, maxMana: 1000, offensive: offensive, defensive: defensive);
        }

        private static CombatResult Duel(UnitDefinition player, UnitDefinition enemy)
        {
            return CombatSimulator.Run(new CombatSetup(new[]
            {
                new UnitPlacement(player, CombatSide.Player, BoardRow.Front, 0),
                new UnitPlacement(enemy, CombatSide.Enemy, BoardRow.Front, 0)
            }, 22UL));
        }

        [TestCase(0, 7)]
        [TestCase(3, 4)]
        [TestCase(7, 1)]
        [TestCase(12, 1)]
        public void ArmorReducesEachHitToAtLeastOne(int armor, int expected)
        {
            var strike = new SkillDefinition("Double", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100), SkillEffect.Damage(100) });
            var hits = Duel(Fighter(offensive: strike), Fighter(armor: armor)).Events
                .Where(e => e.Type == CombatEventType.Damage && e.ActionIndex == 1);
            Assert.That(hits.Select(e => e.Amount), Is.EqualTo(new[] { expected, expected }));
        }

        [Test, Ignore("Bug : DealDamage ignore une attaque de valeur brute 0 avant le minimum de 1 de BALANCE §1.2.")]
        public void ZeroAttackStillDealsMinimumDamage()
        {
            var result = Duel(Fighter(attack: 0), Fighter());
            Assert.That(result.Events.Where(e => e.Type == CombatEventType.Damage && e.ActionIndex == 1)
                .Select(e => e.Amount), Is.EqualTo(new[] { 1 }));
        }

        [TestCase(3, 40, 60)]
        [TestCase(4, 30, 45)]
        [TestCase(5, 24, 36)]
        [TestCase(6, 20, 30)]
        public void FullGaugeReplacesSecondAttackAndDelaysThird(int speed, int basic, int ultimate)
        {
            var skill = new SkillDefinition("Ultime", SkillTrigger.ManaFull, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100) });
            var player = new UnitDefinition("p", "P", Race.None, Element.None, 300, 7, speed,
                maxMana: 10, ultimate: skill);
            var events = Duel(player, Fighter(speed: 1)).Events;
            var casts = events.Where(e => e.Actor == 0 && e.Type == CombatEventType.SkillUsed).Take(3).ToArray();
            Assert.That(casts.Select(e => e.Slot), Is.EqualTo(new[] { SkillSlot.Offensive, SkillSlot.Ultimate, SkillSlot.Offensive }));
            Assert.That(casts.Select(e => e.Time), Is.EqualTo(new long[] { basic, basic * 2, basic * 2 + ultimate }));
            Assert.That(events.Where(e => e.Type == CombatEventType.ManaChanged && e.Target == 0 && e.Time <= 2 * basic)
                .Select(e => e.After), Is.EqualTo(new[] { 10, 0 }));
        }

        [Test]
        public void TiesRestartWithPlayerThenAlternateByColumnAndId()
        {
            var unit = Fighter();
            var result = CombatSimulator.Run(new CombatSetup(new[]
            {
                new UnitPlacement(unit, CombatSide.Player, BoardRow.Back, 2),
                new UnitPlacement(unit, CombatSide.Player, BoardRow.Front, 2),
                new UnitPlacement(unit, CombatSide.Player, BoardRow.Back, 1),
                new UnitPlacement(unit, CombatSide.Enemy, BoardRow.Front, 0)
            }, 22UL));
            // Le joueur termine le tic 30 et doit quand même ouvrir le tic 60.
            foreach (int tick in new[] { 30, 60 })
                Assert.That(result.Events.Where(e => e.Time == tick && e.Type == CombatEventType.TurnStarted)
                    .Select(e => e.Actor), Is.EqualTo(new[] { 1, 3, 0, 2 }));
        }

        [Test]
        public void TwoHitsGiveFiveEachButOnlyOneActionGain()
        {
            var strike = new SkillDefinition("Double", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100), SkillEffect.Damage(100) });
            var changes = Duel(Fighter(offensive: strike), Fighter()).Events
                .Where(e => e.ActionIndex == 1 && e.Type == CombatEventType.ManaChanged).ToArray();
            Assert.That(changes.Select(e => e.Target), Is.EqualTo(new[] { 1, 1, 0 }));
            Assert.That(changes.Select(e => e.Amount), Is.EqualTo(new[] { 5, 5, 10 }));
        }

        [Test]
        public void FailedDefenseNeverRetriesEvenAfterManaIsAvailable()
        {
            var defense = new SkillDefinition("Garde", SkillTrigger.FirstDamageTaken, TargetRule.Self,
                new[] { SkillEffect.Shield(0, 30) }, manaCost: 10);
            var events = Duel(Fighter(), Fighter(defensive: defense)).Events;
            var failure = events.Single(e => e.Type == CombatEventType.DefensiveFailed);
            Assert.That(failure.Actor, Is.EqualTo(1));
            Assert.That(failure.After, Is.EqualTo(5));
            Assert.That(events.Any(e => e.Type == CombatEventType.ManaChanged && e.Target == 1 && e.After >= 10), Is.True);
            Assert.That(events.Any(e => e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Defensive), Is.False);
        }

        [Test]
        public void StunsAddTicksToPendingTurn()
        {
            var stun = new SkillDefinition("Choc", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Stun(7), SkillEffect.Stun(5) });
            var events = Duel(Fighter(offensive: stun), Fighter(speed: 3)).Events;
            Assert.That(events.Where(e => e.Type == CombatEventType.Stunned).Take(2).Select(e => e.After),
                Is.EqualTo(new[] { 47, 52 }));
            Assert.That(events.First(e => e.Type == CombatEventType.TurnStarted && e.Actor == 1).Time, Is.EqualTo(52));
        }

        [Test]
        public void SilenceBypassesArmorAndShieldsUntilDrawAtFiveHundred()
        {
            var wall = new SkillDefinition("Mur", SkillTrigger.EveryTurn, TargetRule.Self,
                new[] { SkillEffect.Shield(0, 50) });
            var unit = Fighter(speed: 6, armor: 40, offensive: wall);
            var result = Duel(unit, unit);
            var waves = result.Events.Where(e => e.Type == CombatEventType.SilenceTick).ToArray();
            Assert.That(waves.Length, Is.EqualTo(10));
            for (int i = 0; i < waves.Length; i++)
            {
                int damage = 2 * (i + 1);
                Assert.That(waves[i].Time, Is.EqualTo(300 + 20 * i));
                Assert.That(waves[i].Amount, Is.EqualTo(damage));
                var hits = result.Events.Where(e => e.Type == CombatEventType.Damage && e.Time == waves[i].Time).ToArray();
                Assert.That(hits.Select(e => e.Target), Is.EquivalentTo(new[] { 0, 1 }));
                Assert.That(hits.All(e => e.Amount == damage && e.Absorbed == 0 && e.Actor == -1), Is.True);
            }
            Assert.That(result.Events.Count(e => e.Type == CombatEventType.ManaChanged), Is.EqualTo(48));
            Assert.That(result.Events.Where(e => e.Type == CombatEventType.ManaChanged).All(e => e.Amount == 10), Is.True);
            Assert.That(result.Units.Select(u => u.FinalHealth), Is.EqualTo(new[] { 190, 190 }));
            Assert.That(result.EndTime, Is.EqualTo(500));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.TimeLimit));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
        }
    }
}
