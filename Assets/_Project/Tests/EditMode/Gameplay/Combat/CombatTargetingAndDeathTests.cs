using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>#035 : effets à la mort, invocations, ciblages spéciaux, zone à deux montants et Roque (BALANCE §2.2, §3, §6).</summary>
    public sealed class CombatTargetingAndDeathTests
    {
        private static readonly SkillEffect Poke = SkillEffect.Damage(0, 1);

        // --- Effets à la mort ---

        [TestCase(true, 72)]
        [TestCase(false, 24)]
        public void SlimeSplitsOnDeathAndSmallSlimesCanCountForVictory(bool countsForVictory, long endTime)
        {
            // Le slime tombe au tic 24 : 2 petits slimes sur sa case (colonne 1) puis la plus proche (colonne 0).
            // S'ils comptent pour la victoire, le héros doit encore les tuer (tics 48 et 72).
            UnitDefinition small = Unit("small", 8, 0, speed: 4);
            var split = Skill(SkillTrigger.OnDeath, TargetRule.Self,
                SkillEffect.Summon(small, 2, SummonPlacement.NearCaster, countsForVictory));

            CombatResult result = Run(Rules(),
                Place(Unit("hero", 100, 10), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("slime", 10, 0, speed: 3, onDeath: split), CombatSide.Enemy, BoardRow.Front, 1));

            List<CombatEvent> summons = OfType(result, CombatEventType.Summoned);
            Assert.That(summons.ConvertAll(e => e.Column).ToArray(), Is.EqualTo(new[] { 1, 0 }));
            Assert.That(summons.TrueForAll(e => e.Time == 24 && e.Row == BoardRow.Front && e.Side == CombatSide.Enemy));
            Assert.That(SkillsOf(result, IdOf(result, "slime"))[0].Slot, Is.EqualTo(SkillSlot.OnDeath));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(result.EndTime, Is.EqualTo(endTime));
            CombatUnitInfo first = result.Units[summons[0].Target];
            Assert.That(first.IsSummon && first.CountsForVictory == countsForVictory, "Summon flags.");
            Assert.That(result.CountSurvivors(CombatSide.Enemy), Is.EqualTo(0));
        }

        [Test]
        public void GoblinDeathGivesManaToAllAlliesThroughAStartModifier()
        {
            // Peuple gobelin calculé par la couche run : le gobelin reçoit « à sa mort, +15 mana à tous les alliés ».
            var goblinPeople = new CombatStartModifier(CombatSide.Player, BoardRow.Front, 0,
                onDeath: Skill(SkillTrigger.OnDeath, TargetRule.AllyAll, SkillEffect.ManaGain(15)));

            CombatResult result = Run(Rules(timeLimit: 21), new[] { goblinPeople },
                Place(Unit("goblin", 5, 0, speed: 3, race: Race.Goblin), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("ally", maxMana: 50), CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("ally2", maxMana: 50), CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("brute", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            int goblin = IdOf(result, "goblin");
            List<CombatEvent> gains = OfType(result, CombatEventType.ManaChanged).FindAll(e => e.Actor == goblin);
            Assert.That(Targets(gains), Is.EqualTo(new[] { IdOf(result, "ally"), IdOf(result, "ally2") }));
            Assert.That(Amounts(gains), Is.EqualTo(new[] { 15, 15 }));
            Assert.That(gains.TrueForAll(e => e.Time == 20));
        }

        [Test]
        public void SummonCanUseTheLeftmostFreeFrontCell()
        {
            UnitDefinition spawn = Unit("spawn", 10, 0, speed: 3);
            var call = Skill(SkillTrigger.EveryTurn, TargetRule.Self, SkillEffect.Summon(spawn, 1, SummonPlacement.LeftmostFrontRow));

            CombatResult result = Run(Rules(timeLimit: 49),
                Place(Unit("miguel", 50, 0, offensive: call), CombatSide.Player, BoardRow.Back, 3),
                Place(Dummy("ally"), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("foe"), CombatSide.Enemy, BoardRow.Front, 0));

            List<CombatEvent> summons = OfType(result, CombatEventType.Summoned);
            Assert.That(summons.ConvertAll(e => e.Column).ToArray(), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(summons.TrueForAll(e => e.Row == BoardRow.Front));
        }

        // --- Ciblages ---

        [Test]
        public void HighestManaTargetFallsBackToTheFacingEnemy()
        {
            var drain = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyHighestMana, Poke);
            UnitDefinition caster = Unit("caster", 100, 5, offensive: drain);

            // Égalité à 20 : la colonne la plus à gauche (2) l'emporte sur la colonne 3.
            CombatResult result = Run(Rules(timeLimit: 25), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("e0", maxMana: 50), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("e1", maxMana: 50, startingMana: 20), CombatSide.Enemy, BoardRow.Back, 2),
                Place(Dummy("e2", maxMana: 50, startingMana: 20), CombatSide.Enemy, BoardRow.Front, 3));
            Assert.That(Targets(HitsBy(result, IdOf(result, "caster"))), Is.EqualTo(new[] { IdOf(result, "e1") }));

            CombatResult empty = Run(Rules(timeLimit: 25), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("e0", maxMana: 50), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("e2", maxMana: 50), CombatSide.Enemy, BoardRow.Front, 3));
            Assert.That(Targets(HitsBy(empty, IdOf(empty, "caster"))), Is.EqualTo(new[] { IdOf(empty, "e0") }));
        }

        [Test]
        public void IsolatedTargetThenLowestHealth()
        {
            var mate = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyIsolated, Poke);
            UnitDefinition caster = Unit("caster", 100, 5, offensive: mate);

            // a et b sont voisins ; c (arrière colonne 3) est isolé, même s'il a le plus de PV.
            CombatResult result = Run(Rules(timeLimit: 25), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("a", 30), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("b", 40), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Dummy("c", 50), CombatSide.Enemy, BoardRow.Back, 3));
            Assert.That(Targets(HitsBy(result, IdOf(result, "caster"))), Is.EqualTo(new[] { IdOf(result, "c") }));

            // c derrière b : personne n'est isolé, le moins de PV (a).
            CombatResult none = Run(Rules(timeLimit: 25), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("a", 30), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Dummy("b", 40), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Dummy("c", 50), CombatSide.Enemy, BoardRow.Back, 1));
            Assert.That(Targets(HitsBy(none, IdOf(none, "caster"))), Is.EqualTo(new[] { IdOf(none, "a") }));
        }

        [Test]
        public void HighestAttackCountsModifiers()
        {
            var charm = Skill(SkillTrigger.EveryTurn, TargetRule.EnemyHighestAttack, Poke);
            UnitPlacement[] placements =
            {
                Place(Unit("ysold", 100, 5, offensive: charm), CombatSide.Player, BoardRow.Back, 3),
                Place(Unit("e0", 100, 5, speed: 3), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Unit("e1", 100, 9, speed: 3), CombatSide.Enemy, BoardRow.Front, 2),
                Place(Unit("e2", 100, 9, speed: 3), CombatSide.Enemy, BoardRow.Back, 3)
            };

            CombatResult result = Run(Rules(timeLimit: 25), placements);
            Assert.That(Targets(HitsBy(result, IdOf(result, "ysold"))), Is.EqualTo(new[] { IdOf(result, "e1") }), "Tie: leftmost.");

            CombatResult buffed = Run(Rules(timeLimit: 25),
                new[] { new CombatStartModifier(CombatSide.Enemy, BoardRow.Front, 0, attack: 5) }, placements);
            Assert.That(Targets(HitsBy(buffed, IdOf(buffed, "ysold"))), Is.EqualTo(new[] { IdOf(buffed, "e0") }));
        }

        [TestCase(TargetRule.AllyMostHealthLost, "big")]
        [TestCase(TargetRule.AllyMostWounded, "small")]
        public void MostHealthLostDiffersFromLowestPercentage(TargetRule rule, string expected)
        {
            // Tic 20 : « big » perd 30 (70/100), « small » perd 15 (5/20). Tic 24 : le soigneur choisit.
            var heal = Skill(SkillTrigger.EveryTurn, rule, SkillEffect.Heal(0, 1));

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Dummy("big", 100), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("small", 20), CombatSide.Player, BoardRow.Front, 3),
                Place(Unit("healer", 50, 0, offensive: heal), CombatSide.Player, BoardRow.Back, 1),
                Place(Unit("h1", 100, 30, speed: 6), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Unit("h2", 100, 15, speed: 6), CombatSide.Enemy, BoardRow.Front, 3));

            Assert.That(OfType(result, CombatEventType.Heal)[0].Target, Is.EqualTo(IdOf(result, expected)));
        }

        [Test]
        public void MostWoundedNeighbourThenTheUnitBehind()
        {
            // Mur de terre : bouclier sur soi et sur le voisin de rang qui a perdu le plus de PV (droite : 20 contre 10).
            var wall = Skill(SkillTrigger.EveryTurn, TargetRule.AdjacentAllyMostHealthLost,
                SkillEffect.Shield(0, 5, EffectScope.Self), SkillEffect.Shield(0, 5));
            UnitDefinition brok = Unit("brok", 100, 0, offensive: wall);

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Dummy("left"), CombatSide.Player, BoardRow.Front, 0),
                Place(brok, CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("right", 100, 1, speed: 3), CombatSide.Player, BoardRow.Front, 2),
                Place(Dummy("behind"), CombatSide.Player, BoardRow.Back, 1),
                Place(Unit("n0", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Unit("n2", 100, 20, speed: 6, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyHighestAttack)), CombatSide.Enemy, BoardRow.Front, 3));
            Assert.That(Targets(OfType(result, CombatEventType.ShieldGained)),
                Is.EqualTo(new[] { IdOf(result, "brok"), IdOf(result, "right") }));

            CombatResult alone = Run(Rules(timeLimit: 25),
                Place(brok, CombatSide.Player, BoardRow.Front, 1),
                Place(Dummy("behind"), CombatSide.Player, BoardRow.Back, 1),
                Place(Dummy("foe"), CombatSide.Enemy, BoardRow.Front, 0));
            Assert.That(Targets(OfType(alone, CombatEventType.ShieldGained)),
                Is.EqualTo(new[] { IdOf(alone, "brok"), IdOf(alone, "behind") }));
        }

        [Test]
        public void SplashDealsDifferentDamageToPrimaryAndNeighbours()
        {
            // Grand pétard : 10 sur la cible (en face, colonne 1), 5 sur les voisines hexagonales ; la colonne 3 est épargnée.
            var firecracker = Skill(SkillTrigger.EveryTurn, TargetRule.EnemySplash,
                SkillEffect.Damage(0, 10, EffectScope.PrimaryTarget), SkillEffect.Damage(0, 5, EffectScope.SecondaryTargets));

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Unit("crocs", 30, 0, offensive: firecracker), CombatSide.Player, BoardRow.Back, 1),
                Place(Dummy("p"), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Dummy("l"), CombatSide.Enemy, BoardRow.Back, 0),
                Place(Dummy("r"), CombatSide.Enemy, BoardRow.Front, 2),
                Place(Dummy("b"), CombatSide.Enemy, BoardRow.Back, 1),
                Place(Dummy("x"), CombatSide.Enemy, BoardRow.Back, 3));

            List<CombatEvent> hits = HitsBy(result, IdOf(result, "crocs"));
            Assert.That(Targets(hits), Is.EqualTo(new[]
            {
                IdOf(result, "p"), IdOf(result, "r"), IdOf(result, "l"), IdOf(result, "b")
            }));
            Assert.That(Amounts(hits), Is.EqualTo(new[] { 10, 5, 5, 5 }));
        }

        [Test]
        public void CastlingSwapsTheCasterWithTheNamedAlly()
        {
            // Roque : à la moitié de ses PV (tic 24), le duc échange sa case avec la Tour d'os et prend un bouclier de 30.
            var castling = new SkillDefinition("Castling", SkillTrigger.SelfHealthAtOrBelow, TargetRule.AllyWithUnitId,
                new[] { SkillEffect.SwapWithCaster(), SkillEffect.Shield(0, 30, EffectScope.Self) },
                thresholdNumerator: 1, thresholdDenominator: 2, targetUnitId: "tower");
            UnitDefinition hero = Unit("hero", 100, 10, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyBackRowFirst));

            CombatResult result = Run(Rules(timeLimit: 49),
                Place(hero, CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("duke", 20, 0, speed: 3, defensive: castling), CombatSide.Enemy, BoardRow.Back, 1),
                Place(Dummy("tower"), CombatSide.Enemy, BoardRow.Front, 2));

            int duke = IdOf(result, "duke");
            int tower = IdOf(result, "tower");
            List<CombatEvent> moves = OfType(result, CombatEventType.PositionChanged);
            Assert.That(moves.Count, Is.EqualTo(2));
            Assert.That(moves[0].Target == duke && moves[0].Row == BoardRow.Front && moves[0].Column == 2, moves[0].ToString());
            Assert.That(moves[1].Target == tower && moves[1].Row == BoardRow.Back && moves[1].Column == 1, moves[1].ToString());
            Assert.That(OfType(result, CombatEventType.ShieldGained)[0].Target, Is.EqualTo(duke));
            Assert.That(Targets(HitsBy(result, IdOf(result, "hero"))), Is.EqualTo(new[] { duke, tower }));

            CombatResult noTower = Run(Rules(timeLimit: 25),
                Place(hero, CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("duke", 20, 0, speed: 3, defensive: castling), CombatSide.Enemy, BoardRow.Back, 1));
            Assert.That(OfType(noTower, CombatEventType.PositionChanged), Is.Empty);
            Assert.That(OfType(noTower, CombatEventType.ShieldGained).Count, Is.EqualTo(1));
        }

        [Test]
        public void OffRowPenaltyFollowsAMoveAndSkipsSkills()
        {
            // Après le Roque, le duc (archer conseillé à l'arrière) est au rang avant : son Offensif perd 2 (8 → 6).
            var castling = new SkillDefinition("Castling", SkillTrigger.SelfHealthAtOrBelow, TargetRule.AllyWithUnitId,
                new[] { SkillEffect.SwapWithCaster() }, thresholdNumerator: 1, thresholdDenominator: 2, targetUnitId: "tower");
            UnitDefinition duke = Unit("duke", 40, 8, speed: 3, defensive: castling, preferredRow: BoardRow.Back,
                offensive: SkillDefinition.BasicAttack(TargetRule.EnemyBackRowFirst));

            CombatResult result = Run(Rules(timeLimit: 41),
                Place(Unit("hero", 1000, 20, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyBackRowFirst)), CombatSide.Player, BoardRow.Front, 1),
                Place(duke, CombatSide.Enemy, BoardRow.Back, 1),
                Place(Dummy("tower"), CombatSide.Enemy, BoardRow.Front, 2));

            Assert.That(Amounts(HitsBy(result, IdOf(result, "duke"))), Is.EqualTo(new[] { 6 }));
        }
    }
}
