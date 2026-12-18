using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Gameplay.Combat.EffectKind;
using static RogueLikeGame.Gameplay.Combat.SkillEffect;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    public sealed class LastingEffectTests
    {
        // Une seule Ultime à t=20. Le porteur joue à t=30, 60, 90… sauf modification de VIT.
        private static CombatResult Cast(UnitDefinition target, params SkillEffect[] effects)
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, effects);
            var caster = Unit("source", 500, 0, speed: 6, maxMana: 500, startingMana: 500, ultimate: ult);
            return Run(Rules(151), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(target, CombatSide.Enemy, BoardRow.Front, 0));
        }

        private static UnitDefinition Target(int hp = 100, int armor = 0, int attack = 1) =>
            Unit("cible", hp, attack, speed: 4, armor: armor);

        [Test]
        public void SilenceShareIncludesPoisonButNotEnemyLosses()
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, Lasting(Poison, 8, 1));
            var enemy = Unit("source", 100, 0, speed: 6, maxMana: 500, startingMana: 500, ultimate: ult);
            var result = Run(new CombatSettings(silenceStartTime: 40, timeLimit: 45),
                Place(Target(attack: 0), CombatSide.Player, BoardRow.Front, 0),
                Place(enemy, CombatSide.Enemy, BoardRow.Front, 0));
            Assert.AreEqual(20, result.SilencePercent(), "2 PV perdus par Silence et 8 par poison.");
        }

        [Test]
        public void WeakerMarkReplacesPowerAndDurationIncludingPoison()
        {
            var result = Cast(Target(), Lasting(Mark, 100, 4), Lasting(Mark, 25, 1),
                Damage(0, 9), Lasting(Poison, 8, 2));
            Assert.That(OfType(result, CombatEventType.Damage).First().Amount, Is.EqualTo(11));
            Assert.That(Ticks(result, Poison), Is.EqualTo(new[] { -10, -8 }));
        }

        [Test]
        public void LinkSharesBothWaysOnceThenExpiresOnTargetClock()
        {
            var result = Cast(Target(attack: 9), Lasting(SoulLink, 1, 4), Lasting(SoulLink, 1, 1), Damage(0, 9));
            var hits = OfType(result, CombatEventType.Damage).Take(5).ToArray();
            Assert.That(hits.Select(e => e.Amount), Is.EqualTo(new[] { 5, 4, 5, 4, 9 }));
            Assert.That(hits.Select(e => e.Target), Is.EqualTo(new[] { 1, 0, 0, 1, 0 }));
        }

        [Test]
        public void LethalShareBreaksBothEndsWithoutLosingOtherShare()
        {
            var result = Cast(Target(5), Lasting(SoulLink, 1, 3), Damage(0, 9));
            Assert.That(OfType(result, CombatEventType.EffectEnded).Where(e => e.Effect == SoulLink)
                .Select(e => e.Target), Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(OfType(result, CombatEventType.Damage).Last().Amount, Is.EqualTo(4));
        }

        [Test]
        public void MuteBlocksGainsAndDelaysFullUltimateWithoutSpendingMana()
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, Damage(0, 5));
            CombatResult Muted(int mana) => Cast(Unit("cible", 100, 1, speed: 4, maxMana: 100,
                startingMana: mana, ultimate: ult), Lasting(Mute, 1, 2), Lasting(Mute, 1, 1), ManaGain(10));
            Assert.That(OfType(Muted(10), CombatEventType.ManaChanged).First(e => e.Target == 1).Time, Is.EqualTo(90));
            var full = Muted(100);
            Assert.That(OfType(full, CombatEventType.SkillUsed).First(e => e.Actor == 1 && e.Slot == SkillSlot.Ultimate).Time,
                Is.EqualTo(90));
            Assert.That(OfType(full, CombatEventType.ManaChanged).First(e => e.Target == 1).Amount, Is.EqualTo(-100));
        }

        [Test]
        public void RepeatedFreezeSkipsOnceThenProtectsTwoTurnsDeterministically()
        {
            var frost = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, Lasting(Freeze, 1, 2));
            CombatResult Fight() => Run(Rules(151),
                Place(Unit("gel", 500, 0, speed: 6, offensive: frost), CombatSide.Player, BoardRow.Front, 0),
                Place(Target(), CombatSide.Enemy, BoardRow.Front, 0));
            var result = Fight();
            Assert.That(OfType(result, CombatEventType.SkillUsed).Where(e => e.Actor == 1).Select(e => e.Time),
                Is.EqualTo(new long[] { 60, 90, 150 }));
            Assert.That(OfType(result, CombatEventType.EffectApplied).Where(e => e.Effect == Freeze).Select(e => e.Time),
                Is.EqualTo(new long[] { 20, 100 }));
            Assert.That(CombatFingerprint.Compute(result.Events), Is.EqualTo(CombatFingerprint.Compute(Fight().Events)));
        }

        private static int[] Ticks(CombatResult result, EffectKind kind) =>
            OfType(result, CombatEventType.EffectTick).Where(e => e.Effect == kind).Select(e => e.Value2).ToArray();

        [Test]
        public void PoisonCapsRefreshesIgnoresArmorAndLosesOneDosePerHeal()
        {
            var result = Cast(Target(armor: 20), Lasting(Poison, 8, 1), Lasting(Poison, 4, 3),
                Lasting(Regeneration, 2, 2), Lasting(Regeneration, 1, 4));
            Assert.That(Ticks(result, Poison), Is.EqualTo(new[] { -10, -9, -8 }));
            Assert.That(Ticks(result, Regeneration), Is.EqualTo(new[] { 2, 2 }));
            Assert.That(OfType(result, CombatEventType.EffectEnded).Count, Is.EqualTo(2));
            var cured = Cast(Target(), Damage(0, 5), Lasting(Poison, 1, 3), Heal(0, 1));
            Assert.That(Ticks(cured, Poison), Is.Empty);
        }

        [Test]
        public void StrongestBurnHalvesDirectAndPeriodicHealingThroughLastTick()
        {
            var result = Cast(Target(), Damage(0, 20), Lasting(Burn, 3, 3), Lasting(Burn, 5, 2),
                Lasting(Burn, 4, 4), Heal(0, 9), Lasting(Regeneration, 7, 3));
            Assert.That(OfType(result, CombatEventType.Heal).Single().Amount, Is.EqualTo(4));
            Assert.That(Ticks(result, Burn), Is.EqualTo(new[] { -5, -5 }));
            Assert.That(Ticks(result, Regeneration), Is.EqualTo(new[] { 3, 3, 7 }));
        }

        [Test]
        public void BleedCountsAttacksOnlyAndBothEffectsHitShieldFirst()
        {
            var result = Cast(Target(), Shield(0, 9), Lasting(Burn, 4, 1), Lasting(Bleed, 4, 1), Lasting(Bleed, 4, 2));
            Assert.That(Ticks(result, Burn), Is.EqualTo(new[] { 0 }));
            Assert.That(Ticks(result, Bleed), Is.EqualTo(new[] { 0, -5 }));
            Assert.That(OfType(result, CombatEventType.EffectTick).Sum(e => e.Value3), Is.EqualTo(9));
            Assert.That(Ticks(Cast(Target(attack: 0), Lasting(Bleed, 4, 2)), Bleed), Is.Empty);
        }

        [TestCase(100, 8)]
        [TestCase(6, 6)]
        public void CorruptionPaysOnceForActualHealthLostIncludingLethalTick(int hp, int mana)
        {
            var result = Cast(Target(hp, attack: 0), Shield(0, 2), Lasting(Corruption, 5, 2), Lasting(Corruption, 5, 2));
            Assert.That(Ticks(result, Corruption).Sum(), Is.EqualTo(-mana));
            Assert.That(OfType(result, CombatEventType.ManaChanged).Single(e => e.Actor == 1 && e.Target == 0).Amount,
                Is.EqualTo(mana));
            Assert.That(OfType(result, CombatEventType.EffectEnded).Count, Is.EqualTo(1));
        }

        [TestCase(55, -1)]
        [TestCase(110, 72)]
        public void CharmDefersPulseAndPurification(int limit, int activation)
        {
            var pulse = Damage(0, 17, EffectScope.OpeningEnemies);
            var awakening = new AwakeningDefinition("test", "Éveil", "", SkillSlot.Offensive, extraEffects: new[] { pulse });
            var hero = new UnitDefinition("test", "Test", Race.Human, Element.Earth, 200, 7, 5,
                offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, Damage(100), pulse),
                stars: 3, awakening: awakening, range: 12);
            var charm = Skill(SkillTrigger.ManaFull, TargetRule.EnemyHighestAttack,
                Lasting(Corruption, 2, 6), SkillEffect.Charm(40));
            var result = Run(Rules(limit), Place(hero, CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("ally", 200, 1), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("mage", 500, 0, speed: 6, maxMana: 500, startingMana: 500, ultimate: charm),
                    CombatSide.Enemy, BoardRow.Front, 0));
            int id = IdOf(result, "test");
            var hits = HitsBy(result, id).Where(e => e.Amount == 17).ToArray();
            Assert.AreEqual(activation < 0 ? 0 : 1, hits.Length);
            Assert.AreEqual(activation, hits.Length == 0 ? -1 : hits[0].Time);
            Assert.AreEqual(hits.Length == 0 ? -1 : hits[0].ActionIndex, result.Units[id].AwakeningAction);
            var progress = new RogueLikeGame.Tests.EditMode.Data.RunSimulation.Progress();
            progress.Observe(result, 1);
            Assert.IsTrue(progress.Deployed);
            Assert.AreEqual(activation >= 0, progress.Triggered);
            Assert.AreEqual(0, progress.Remaining);
            progress.Observe(result, 2);
            Assert.AreEqual(hits.Length, progress.Remaining);
            var replay = new RogueLikeGame.UI.CombatReplay(result);
            int announced = 0;
            while (replay.Step())
                if (replay.AwakeningName != null)
                {
                    Assert.AreEqual(activation, replay.Time);
                    announced++;
                }
            Assert.AreEqual(hits.Length, announced);
            Assert.AreEqual(activation, OfType(result, CombatEventType.EffectEnded)
                .Select(e => (int)e.Time).DefaultIfEmpty(-1).Single());
        }

        [Test]
        public void LaterCorruptionSurvivesSubsequentAttacks()
        {
            var awakening = new AwakeningDefinition("test", "Éveil", "", SkillSlot.Offensive);
            var target = new UnitDefinition("test", "Test", Race.Human, Element.Earth, 100, 1, 8,
                offensive: Skill(SkillTrigger.EveryTurn, TargetRule.Self, Shield(0, 1)), awakening: awakening);
            Assert.AreEqual(3, Ticks(Cast(target, Lasting(Corruption, 5, 3)), Corruption).Count());
        }

        [Test]
        public void AwakeningPurifiesAndSettlesCorruption()
        {
            var awakening = new AwakeningDefinition("test", "Éveil", "", SkillSlot.Offensive);
            var target = new UnitDefinition("test", "Test", Race.Human, Element.Earth, 100, 1, 4,
                offensive: Skill(SkillTrigger.EveryTurn, TargetRule.Self, Shield(0, 1)), awakening: awakening);
            var result = Cast(target, Lasting(Corruption, 5, 3));
            Assert.That(Ticks(result, Corruption), Is.EqualTo(new[] { -5 }));
            Assert.That(OfType(result, CombatEventType.ManaChanged).Single(e => e.Actor == 1 && e.Target == 0).Amount, Is.EqualTo(5));
        }

        [Test]
        public void DeathStopsAllEffectsBeforeSkillOrHealing()
        {
            var result = Cast(Target(2), Lasting(Regeneration, 9, 2), Lasting(Burn, 3, 2),
                Lasting(Poison, 3, 2), Lasting(Corruption, 2, 3), Lasting(Bleed, 4, 2), Lasting(Haste, 30, 2));
            Assert.That(OfType(result, CombatEventType.EffectTick).Single().Effect, Is.EqualTo(Poison));
            Assert.That(OfType(result, CombatEventType.EffectEnded).Count, Is.EqualTo(6));
            Assert.That(OfType(result, CombatEventType.SkillUsed).Any(e => e.Actor == 1), Is.False);
        }

        [Test]
        public void SpeedChangesRemainingTimeOnlyAndOppositesCancel()
        {
            long[] Times(params SkillEffect[] effects) => OfType(Cast(Target(), effects), CombatEventType.TurnStarted)
                .Where(e => e.Actor == 1).Select(e => e.Time).ToArray();
            var fast = Lasting(Haste, 30, 4);
            var slow = Lasting(Slow, 30, 4);
            Assert.That(Times(fast), Is.EqualTo(new long[] { 27, 50, 73, 96, 126 }));
            Assert.That(Times(Lasting(Haste, 30, 5)).Length, Is.GreaterThan(Times(slow, fast).Length));
            Assert.That(Times(slow), Is.EqualTo(new long[] { 34, 76, 118 }));
            Assert.That(Times(Lasting(Slow, 90, 2), slow), Is.EqualTo(new long[] { 40, 100, 130 }));
            Assert.That(Times(fast, slow).First(), Is.EqualTo(30));
            Assert.That(Times(fast, slow), Is.EqualTo(Times(slow, fast)));
        }

        [TestCase(Element.Flame, Element.Poison, Burn, Poison)]
        [TestCase(Element.Flame, Element.Abyssal, Burn, Burn)]
        [TestCase(Element.Nature, Element.Earth, Slow, Slow)]
        [TestCase(Element.Void, Element.Poison, Corruption, null)]
        public void ComboAppliesToCenterAndOnlyOrthogonalNeighbours(Element element, Element partner,
            EffectKind primary, EffectKind? second)
        {
            var ult = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, Damage(0, 4));
            var caster = new UnitDefinition("a", "A", Race.Human, element, 100, 1, 6,
                maxMana: 100, startingMana: 100, ultimate: ult);
            var ally = new UnitDefinition("b", "B", Race.Human, partner, 100, 1, 1);
            var result = Run(Rules(23), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(ally, CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("centre"), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("voisin"), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Dummy("loin"), CombatSide.Enemy, BoardRow.Back, 1));
            var effects = OfType(result, CombatEventType.EffectApplied);
            Assert.That(effects.Count, Is.EqualTo(second.HasValue ? 2 : 1));
            Assert.That(effects[0].Effect, Is.EqualTo(primary));
            Assert.That(effects[0].Target, Is.EqualTo(IdOf(result, "centre")));
            if (!second.HasValue) return;
            Assert.That(effects[1].Effect, Is.EqualTo(second.Value));
            Assert.That(effects[1].Target, Is.EqualTo(IdOf(result, second == primary ? "voisin" : "centre")));
        }

        [Test]
        public void TwoCastersSettleIndependentlyOnDirectKill()
        {
            UnitDefinition Source(string id, int power) =>
                Unit(id, 100, 0, speed: 6, maxMana: 100, startingMana: 100,
                    offensive: Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, Damage(0, 100)),
                    ultimate: Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, Lasting(Corruption, power, 3)));
            var result = Run(Rules(60), Place(Source("a", 3), CombatSide.Player, BoardRow.Front, 0),
                Place(Source("b", 6), CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("cible"), CombatSide.Enemy, BoardRow.Front, 0));
            Assert.That(Ticks(result, Corruption), Is.EqualTo(new[] { -3, -6 }));
            Assert.That(OfType(result, CombatEventType.ManaChanged).Where(e => e.Actor == IdOf(result, "cible"))
                .Select(e => (e.Target, e.Amount)), Is.EqualTo(new[] { (0, 3), (1, 6) }));
        }

        [Test]
        public void SoupKeepsAlliedHealingSeparateFromEnemyBurn()
        {
            var skill = Skill(SkillTrigger.ManaFull, TargetRule.SelfAndAdjacentAllies,
                Heal(0, 14), Lasting(Burn, 3, 3, EffectScope.MeleeEnemy));
            var caster = Unit("soupe", 100, 1, speed: 6, maxMana: 100, startingMana: 100, ultimate: skill);
            var result = Run(Rules(25), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("ami"), CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("ennemi"), CombatSide.Enemy, BoardRow.Front, 0));
            Assert.That(OfType(result, CombatEventType.Heal).Select(e => e.Target), Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(OfType(result, CombatEventType.EffectApplied).Single().Target, Is.EqualTo(2));
        }

        [Test]
        public void ReplayShowsEachTickSeparatelyAndEndsWithActualHealth()
        {
            var result = Cast(Target(), Shield(0, 2), Lasting(Burn, 4, 2), Lasting(Poison, 3, 2),
                Lasting(Regeneration, 2, 2));
            var replay = new RogueLikeGame.UI.CombatReplay(result);
            int impacts = 0;
            while (replay.Step())
                if (replay.Pieces.Any(p => p.Id == 1 && p.Impact != null)) impacts++;
            var piece = replay.Pieces.Single(p => p.Id == 1);
            Assert.That(impacts, Is.EqualTo(6));
            Assert.That(piece.Health, Is.EqualTo(result.Units[1].FinalHealth));
            Assert.That(piece.Shield, Is.Zero);
        }

        [Test]
        public void SpeedDoesNotScaleStunAndSlowerHasteCannotExtendStrongerOne()
        {
            var result = Cast(Target(), Stun(20), Lasting(Haste, 30, 2), Lasting(Haste, 10, 4));
            Assert.That(OfType(result, CombatEventType.TurnStarted).Where(e => e.Actor == 1).Select(e => e.Time),
                Is.EqualTo(new long[] { 47, 70, 100, 130 }));
            Assert.That(OfType(result, CombatEventType.EffectEnded).Single().Time, Is.EqualTo(70));
        }

        [Test]
        public void LethalBleedCancelsTheAttack()
        {
            var result = Cast(Target(3), Lasting(Bleed, 5, 2));
            Assert.That(OfType(result, CombatEventType.Damage), Is.Empty);
            Assert.That(Ticks(result, Bleed), Is.EqualTo(new[] { -3 }));
            Assert.That(OfType(result, CombatEventType.EffectEnded).Single().Effect, Is.EqualTo(Bleed));
        }

        [Test]
        public void IdenticalInputsProduceIdenticalJournal()
        {
            string[] Journal() => Cast(Target(), Lasting(Bleed, 1, 3), Lasting(Corruption, 2, 4),
                Lasting(Poison, 2, 4), Lasting(Regeneration, 4, 2), Lasting(Burn, 2, 2), Lasting(Slow, 30, 2))
                .Events.Select(e => e.ToString()).ToArray();
            Assert.That(Journal(), Is.EqualTo(Journal()));
        }
    }
}
