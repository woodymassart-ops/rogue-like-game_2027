using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>#035 : pénalité hors rang (BALANCE §1.5), bonus de départ (§2.3, §3) et modificateurs de stats en combat.</summary>
    public sealed class CombatModifierTests
    {
        // --- Rang conseillé ---

        [TestCase(BoardRow.Back, 6, 4)]
        [TestCase(BoardRow.Front, 6, 6)]
        [TestCase(BoardRow.Back, 2, 1)]
        public void OffRowPenaltyLowersOffensivesOnlyWithMinimumOne(BoardRow row, int attack, int expectedOffensive)
        {
            // Offensif au tic 24 (jauge pleine ensuite), Ultime 100 % au tic 48 : la compétence n'a pas de malus.
            var ultimate = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(100));
            UnitDefinition fighter = Unit("fighter", 100, attack, maxMana: 10, ultimate: ultimate, preferredRow: BoardRow.Front);

            CombatResult result = Run(Rules(timeLimit: 49), Place(fighter, CombatSide.Player, row, 0),
                Place(Dummy("dummy", 1000), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Amounts(HitsBy(result, IdOf(result, "fighter"))), Is.EqualTo(new[] { expectedOffensive, attack }));
        }

        [Test]
        public void UnitsWithoutPreferredRowHaveNoPenalty()
        {
            CombatResult result = Run(Rules(timeLimit: 25), Place(Unit("free", 100, 6), CombatSide.Player, BoardRow.Back, 0),
                Place(Dummy("dummy"), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Amounts(HitsBy(result, IdOf(result, "free"))), Is.EqualTo(new[] { 6 }));
        }

        // --- Bonus de départ ---

        [Test]
        public void StartModifiersAddHealthAttackArmorShieldAndMana()
        {
            // Héros 50 PV, Atq 5, mana 10 / 50 ; bonus +20 PV, +3 Atq, +2 Arm, bouclier 8, +20 mana.
            // Tic 20 : la brute frappe 6 − 2 = 4, absorbés par le bouclier (reste 4). Tic 24 : le héros frappe 8.
            UnitDefinition hero = Unit("hero", 50, 5, maxMana: 50, startingMana: 10);
            UnitDefinition brute = Unit("brute", 100, 6, speed: 6);
            var bonus = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 8, mana: 20, attack: 3,
                armor: 2, maxHealth: 20);

            CombatResult result = Run(Rules(timeLimit: 25), new[] { bonus },
                Place(hero, CombatSide.Player, BoardRow.Front, 0), Place(brute, CombatSide.Enemy, BoardRow.Front, 0));

            int h = IdOf(result, "hero");
            List<CombatEvent> stats = OfType(result, CombatEventType.StatChanged);
            Assert.That(stats.ConvertAll(e => e.Stat).ToArray(), Is.EqualTo(new[] { UnitStat.MaxHealth, UnitStat.Attack, UnitStat.Armor }));
            Assert.That(Amounts(stats), Is.EqualTo(new[] { 20, 3, 2 }));
            Assert.That(stats.TrueForAll(e => e.Actor == -1 && e.Target == h && e.Time == 0 && e.Value3 == 0));
            CombatEvent shield = OfType(result, CombatEventType.ShieldGained)[0];
            Assert.That(shield.Time == 0 && shield.Amount == 8 && shield.After == 8, shield.ToString());
            CombatEvent mana = OfType(result, CombatEventType.ManaChanged)[0];
            Assert.That(mana.Time == 0 && mana.Amount == 20 && mana.After == 30, mana.ToString());

            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(hits[0].Absorbed == 4 && hits[0].Amount == 0 && hits[0].After == 70, hits[0].ToString());
            Assert.That(hits[1].Actor == h && hits[1].Amount == 8, hits[1].ToString());
            Assert.That(result.Units[h].FinalHealth, Is.EqualTo(70));
        }

        [Test]
        public void StartingManaIsCappedAtTheGauge()
        {
            var bonus = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, mana: 40);
            CombatResult result = Run(Rules(timeLimit: 1), new[] { bonus },
                Place(Unit("hero", 50, 5, maxMana: 30, startingMana: 10), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("dummy"), CombatSide.Enemy, BoardRow.Front, 0));

            CombatEvent mana = OfType(result, CombatEventType.ManaChanged)[0];
            Assert.That(mana.Amount == 20 && mana.After == 30, mana.ToString());
        }

        [Test]
        public void StartModifiersCanRetargetAndExtendTheOffensive()
        {
            // Néant : l'Offensif CàC vise le rang arrière et vole 3 mana. La cible a 10 + 5 (coup reçu) = 15, en perd 3.
            UnitDefinition archer = Unit("archer", 100, 5, maxMana: 50);
            var voidBonus = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0,
                offensiveTargeting: TargetRule.EnemyBackRowFirst, offensiveExtraEffects: new[] { SkillEffect.ManaSteal(3) });

            CombatResult result = Run(Rules(timeLimit: 25), new[] { voidBonus },
                Place(archer, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("front"), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("back", maxMana: 50, startingMana: 10), CombatSide.Enemy, BoardRow.Back, 0));

            int a = IdOf(result, "archer");
            int back = IdOf(result, "back");
            Assert.That(Targets(HitsBy(result, a)), Is.EqualTo(new[] { back }));
            List<CombatEvent> mana = OfType(result, CombatEventType.ManaChanged);
            Assert.That(mana.Exists(e => e.Target == back && e.Amount == -3 && e.After == 12));
            Assert.That(mana.Exists(e => e.Target == a && e.Amount == 3));
        }

        [Test]
        public void StartModifierListOrderDoesNotMatterAcrossCells()
        {
            UnitPlacement[] placements =
            {
                Place(Unit("a", 50, 5, maxMana: 50), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("b", 50, 4, maxMana: 50), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("foe", 120, 6), CombatSide.Enemy, BoardRow.Front, 0)
            };
            var first = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: 8, attack: 2);
            var second = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 1, mana: 20, armor: 1);

            ulong forward = Run(Rules(), new[] { first, second }, placements).Fingerprint;
            ulong backward = Run(Rules(), new[] { second, first }, placements).Fingerprint;

            Assert.That(backward, Is.EqualTo(forward));
        }

        [Test]
        public void StartModifierNeedsAnOccupiedCell()
        {
            UnitPlacement[] placements =
            {
                Place(Dummy("a"), CombatSide.Player, BoardRow.Front, 0), Place(Dummy("b"), CombatSide.Enemy, BoardRow.Front, 0)
            };

            Assert.Throws<ArgumentException>(() => new CombatSetup(placements, Seed, null,
                new[] { new CombatStartModifier(CombatSide.Player, BoardRow.Back, 0, shield: 5) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0, shield: -1));
            Assert.That(new CombatSetup(placements, Seed).StartModifiers, Is.Empty);
        }

        // --- Modificateurs en combat ---

        [Test]
        public void TimedAttackBuffExpires()
        {
            // Offensif 5 (tic 24, jauge pleine), Ultime +4 Atq pendant 40 tics (tic 48, jusqu'au tic 88),
            // Offensif au tic 84 : 9 ; au tic 108 : expiré, 5.
            var rally = Skill(SkillTrigger.ManaFull, TargetRule.Self, SkillEffect.AttackBuff(4, 40));
            UnitDefinition fighter = Unit("fighter", 100, 5, maxMana: 100, startingMana: 90, ultimate: rally);

            CombatResult result = Run(Rules(timeLimit: 109), Place(fighter, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("dummy", 1000), CombatSide.Enemy, BoardRow.Front, 0));

            int f = IdOf(result, "fighter");
            Assert.That(Amounts(HitsBy(result, f)), Is.EqualTo(new[] { 5, 9, 5 }));
            CombatEvent buff = OfType(result, CombatEventType.StatChanged)[0];
            Assert.That(buff.Target == f && buff.Stat == UnitStat.Attack && buff.Amount == 4 && buff.Value3 == 40 && buff.Time == 48,
                buff.ToString());
        }

        [Test]
        public void StrongestOnlyMalusesDoNotStack()
        {
            // Malus −2 et −3 « plus fort seulement » : seul −3 compte, la victime (Atq 5) frappe 2 (et non 1).
            var mock = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                SkillEffect.AttackBuff(-2, strongestOnly: true), SkillEffect.AttackBuff(-3, strongestOnly: true));

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Unit("bard", 100, 0, speed: 6, offensive: mock), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("victim", 100, 5), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Amounts(HitsBy(result, IdOf(result, "victim"))), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void StackingBuffsAddUpAndAttackStaysAtLeastOne()
        {
            // −2 deux fois (cumulable) sur une attaque de 3 : 3 − 4 < 1, donc 1. +3 puis +3 sur l'autre : 4 + 6 = 10.
            var curse = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyMelee, SkillEffect.AttackBuff(-2), SkillEffect.AttackBuff(-2));
            var elixir = Skill(SkillTrigger.EveryTurn, TargetRule.AllyAll, SkillEffect.AttackBuff(3), SkillEffect.AttackBuff(3));

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Unit("witch", 100, 0, speed: 6, offensive: curse), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("victim", 100, 3), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Unit("alchemist", 100, 0, speed: 6, offensive: elixir), CombatSide.Player, BoardRow.Back, 1),
                Place(Unit("knight", 100, 4), CombatSide.Player, BoardRow.Front, 1));

            Assert.That(Amounts(HitsBy(result, IdOf(result, "victim"))), Is.EqualTo(new[] { 1 }));
            Assert.That(Amounts(HitsBy(result, IdOf(result, "knight"))), Is.EqualTo(new[] { 10 }));
        }

        [Test]
        public void TemporaryArmorBuffFromADefensive()
        {
            // Peau de roche (seuil 3/4) : 30/40 PV au tic 20 → armure +4 jusqu'au tic 60. Coups : 10, 6, puis 10 (expiré).
            var skin = new SkillDefinition("Skin", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                new[] { SkillEffect.ArmorBuff(4, 40) }, thresholdNumerator: 3, thresholdDenominator: 4);

            CombatResult result = Run(Rules(timeLimit: 61),
                Place(Unit("giant", 40, 0, speed: 3, defensive: skin), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Amounts(HitsBy(result, IdOf(result, "brute"))), Is.EqualTo(new[] { 10, 6, 10 }));
        }

        [Test]
        public void StatEffectsRejectZeroAndNegativeDurations()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SkillEffect.AttackBuff(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SkillEffect.ArmorBuff(2, -1));
        }
    }
}
