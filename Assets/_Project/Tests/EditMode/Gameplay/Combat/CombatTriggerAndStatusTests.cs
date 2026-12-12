using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>#035 : déclencheurs spéciaux et statuts (provocation, cache, charme), BALANCE §2.2, §6.3, §6.4.</summary>
    public sealed class CombatTriggerAndStatusTests
    {
        // --- Déclencheurs ---

        [Test]
        public void AdjacentAllyAtHalfHealthTriggersATaunt()
        {
            // Tic 20 : la brute met l'allié (colonne 0) à 10/20 → Haraald (colonne 1, adjacent) provoque jusqu'au tic 60.
            // Tic 40 : la brute frappe Haraald ; tic 60 : provocation finie, elle revient à l'allié.
            var provoke = Defensive(SkillTrigger.AdjacentAllyHealthAtOrBelow, TargetRule.Self, 0, SkillEffect.Taunt(40));

            CombatResult result = Run(Rules(timeLimit: 61),
                Place(Dummy("ally", 20), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("haraald", 100, 0, speed: 3, defensive: provoke), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("brute", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            int ally = IdOf(result, "ally");
            int haraald = IdOf(result, "haraald");
            Assert.That(Targets(HitsBy(result, IdOf(result, "brute"))), Is.EqualTo(new[] { ally, haraald, ally }));
            CombatEvent taunt = OfType(result, CombatEventType.StatusApplied)[0];
            Assert.That(taunt.Status == CombatStatus.Taunt && taunt.Target == haraald && taunt.Time == 20 && taunt.Value3 == 60,
                taunt.ToString());
        }

        [Test]
        public void AdjacentAllyTriggerIgnoresNonAdjacentAlliesAndItself()
        {
            var provoke = Defensive(SkillTrigger.AdjacentAllyHealthAtOrBelow, TargetRule.Self, 0, SkillEffect.Taunt(40));

            CombatResult result = Run(Rules(timeLimit: 41),
                Place(Dummy("far", 20), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("haraald", 20, 0, speed: 3, defensive: provoke), CombatSide.Player, BoardRow.Front, 2),
                Place(Unit("brute", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Unit("brute2", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 2));

            Assert.That(OfType(result, CombatEventType.StatusApplied), Is.Empty);
        }

        [Test]
        public void FirstLethalHitIsNegated()
        {
            // Nox 30 PV, mana 20 : tic 20, 15 (non mortel) ; tic 40, 15 serait mortel → Défensif (−20 mana), coup annulé ;
            // tic 60 : le Défensif est déjà utilisé, Nox tombe.
            var voice = Defensive(SkillTrigger.LethalHit, TargetRule.Self, 20, SkillEffect.NegateNextHit());

            CombatResult result = Run(Rules(timeLimit: 61),
                Place(Unit("nox", 30, 0, speed: 3, maxMana: 50, startingMana: 20, defensive: voice), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 15, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            int nox = IdOf(result, "nox");
            List<CombatEvent> hits = HitsBy(result, IdOf(result, "brute"));
            Assert.That(Times(hits), Is.EqualTo(new long[] { 20, 60 }));
            List<CombatEvent> negated = OfType(result, CombatEventType.EffectNegated);
            Assert.That(negated.Count, Is.EqualTo(1));
            Assert.That(negated[0].Time == 40 && negated[0].Target == nox && negated[0].Status == CombatStatus.HitNegation,
                negated[0].ToString());
            Assert.That(OfType(result, CombatEventType.ManaChanged).Exists(e => e.Target == nox && e.Time == 40 && e.Amount == -20));
            Assert.That(result.Units[nox].IsAlive, Is.False);
        }

        [Test]
        public void FirstHitReceivedIsNegatedAndGivesNoMana()
        {
            // Miguel : mana 10, coût 10. Tic 20 : premier coup annulé (pas de mana « coup reçu ») ; tic 40 : son Offensif
            // (+10), puis 5 dégâts (+5 mana).
            var dodge = Defensive(SkillTrigger.FirstHitReceived, TargetRule.Self, 10, SkillEffect.NegateNextHit());

            CombatResult result = Run(Rules(timeLimit: 41),
                Place(Unit("miguel", 50, 0, speed: 3, maxMana: 70, startingMana: 10, defensive: dodge), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 5, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            int m = IdOf(result, "miguel");
            Assert.That(Times(OfType(result, CombatEventType.Damage)), Is.EqualTo(new long[] { 40 }));
            Assert.That(Times(OfType(result, CombatEventType.EffectNegated)), Is.EqualTo(new long[] { 20 }));
            List<CombatEvent> mana = OfType(result, CombatEventType.ManaChanged).FindAll(e => e.Target == m);
            Assert.That(Amounts(mana), Is.EqualTo(new[] { -10, 10, 5 }));
        }

        [Test]
        public void ImmediateDefensiveWithoutManaIsMissed()
        {
            var dodge = Defensive(SkillTrigger.FirstHitReceived, TargetRule.Self, 10, SkillEffect.NegateNextHit());

            CombatResult result = Run(Rules(timeLimit: 21),
                Place(Unit("miguel", 50, 0, speed: 3, maxMana: 70, defensive: dodge), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 5, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(OfType(result, CombatEventType.DefensiveFailed).Count, Is.EqualTo(1));
            Assert.That(Amounts(OfType(result, CombatEventType.Damage)), Is.EqualTo(new[] { 5 }));
        }

        [Test]
        public void RollNegatesTheNextHitAfterTheThreshold()
        {
            // Thierry 20 PV : tic 20 → 10 (moitié), il gagne une annulation ; tic 40 annulé ; tic 60 → 0.
            var roll = Defensive(SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self, 0, SkillEffect.NegateNextHit());

            CombatResult result = Run(Rules(timeLimit: 61),
                Place(Unit("thierry", 20, 0, speed: 3, defensive: roll), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Times(OfType(result, CombatEventType.Damage)), Is.EqualTo(new long[] { 20, 60 }));
            Assert.That(Times(OfType(result, CombatEventType.EffectNegated)), Is.EqualTo(new long[] { 40 }));
            CombatEvent charge = OfType(result, CombatEventType.StatusApplied)[0];
            Assert.That(charge.Status == CombatStatus.HitNegation && charge.Value2 == 1 && charge.Value3 == 1, charge.ToString());
        }

        [Test]
        public void FirstEnemyUltimateIsIgnoredOnce()
        {
            // Ultime « 10 à tous » aux tics 24 et 84 : Dorchadas l'annule la première fois seulement.
            var silence = Defensive(SkillTrigger.FirstEnemyUltimate, TargetRule.Self, 0, SkillEffect.NegateNextUltimate());
            var wail = Skill(SkillTrigger.ManaFull, TargetRule.EnemyAll, SkillEffect.Damage(0, 10));

            CombatResult result = Run(Rules(timeLimit: 85),
                Place(Unit("dorchadas", 50, 0, speed: 3, defensive: silence), CombatSide.Player, BoardRow.Back, 0),
                Place(Dummy("other", 50), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("spectre", 100, 0, maxMana: 10, startingMana: 10, ultimate: wail), CombatSide.Enemy, BoardRow.Front, 0));

            int d = IdOf(result, "dorchadas");
            int o = IdOf(result, "other");
            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(Targets(hits.FindAll(e => e.Time == 24)), Is.EqualTo(new[] { o }));
            Assert.That(Targets(hits.FindAll(e => e.Time == 84)), Is.EqualTo(new[] { o, d }));
            List<CombatEvent> negated = OfType(result, CombatEventType.EffectNegated);
            Assert.That(negated.Count == 1 && negated[0].Target == d && negated[0].Status == CombatStatus.UltimateWard,
                negated.Count > 0 ? negated[0].ToString() : "none");
        }

        [Test]
        public void PeriodicActionEveryThirdActionWaitsForAReadyUltimate()
        {
            // Varimas : actions 24, 48, 72 (3e : Ultime prête, elle passe d'abord ; délai 36), 108 (Coup du roi reporté),
            // 132. Le Coup du roi échange la colonne dont l'arrière est le plus faible (colonne 0 : « weak »).
            var kingMove = new SkillDefinition("King move", SkillTrigger.EveryNthAction, TargetRule.EnemyBackRowLowestHealth,
                new[] { SkillEffect.SwapRows() }, actionInterval: 3);
            var mate = Skill(SkillTrigger.ManaFull, TargetRule.EnemyRanged, SkillEffect.Damage(0, 1));
            UnitDefinition duke = Unit("duke", 300, 10, maxMana: 30, startingMana: 10,
                offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged), ultimate: mate, periodic: kingMove);

            CombatResult result = Run(Rules(timeLimit: 133),
                Place(Dummy("tank", 500), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("weak", 100), CombatSide.Player, BoardRow.Back, 0),
                Place(Dummy("strong", 300), CombatSide.Player, BoardRow.Back, 2),
                Place(duke, CombatSide.Enemy, BoardRow.Back, 1));

            int v = IdOf(result, "duke");
            int weak = IdOf(result, "weak");
            List<CombatEvent> skills = SkillsOf(result, v);
            Assert.That(skills.ConvertAll(e => e.Slot).ToArray(), Is.EqualTo(new[]
            {
                SkillSlot.Offensive, SkillSlot.Offensive, SkillSlot.Ultimate, SkillSlot.Periodic, SkillSlot.Offensive
            }));
            Assert.That(Times(skills), Is.EqualTo(new long[] { 24, 48, 72, 108, 132 }));

            List<CombatEvent> moves = OfType(result, CombatEventType.PositionChanged);
            Assert.That(moves[0].Target == weak && moves[0].Row == BoardRow.Front && moves[0].Column == 0 && moves[0].Time == 108,
                moves[0].ToString());
            Assert.That(OfType(result, CombatEventType.ManaChanged).Exists(e => e.Target == v && e.Time == 108 && e.Amount == 10),
                "The periodic action still gives its mana.");
            Assert.That(HitsBy(result, v).FindLast(e => true).Target, Is.EqualTo(weak));
        }

        [Test]
        public void PeriodicAndDeathSkillsAreValidated()
        {
            SkillEffect[] effects = { SkillEffect.SwapRows() };
            Assert.Throws<ArgumentOutOfRangeException>(() => new SkillDefinition("x", SkillTrigger.EveryNthAction, TargetRule.Self, effects));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SkillDefinition("x", SkillTrigger.EveryTurn, TargetRule.Self, effects, actionInterval: 2));
            Assert.Throws<ArgumentException>(() => Unit("u", 10, 1, periodic: SkillDefinition.BasicAttack(TargetRule.EnemyMelee)));
            Assert.Throws<ArgumentException>(() => Unit("u", 10, 1, onDeath: SkillDefinition.BasicAttack(TargetRule.EnemyMelee)));
            Assert.Throws<ArgumentException>(() => new SkillDefinition("x", SkillTrigger.EveryTurn, TargetRule.AllyWithUnitId, effects));
            Assert.That(Defensive(SkillTrigger.LethalHit, TargetRule.Self, 0, SkillEffect.NegateNextHit()).IsReaction, Is.True);
        }

        // --- Cache ---

        [Test]
        public void HiddenUnitIsSkippedBySingleTargetsWhileAnotherTargetExists()
        {
            // Le furtif (V5) se cache 10 tics à chaque action (24 → 34, 48 → 58) ; l'archer (V4) tire aux tics 30 et 60.
            var smoke = Skill(SkillTrigger.EveryTurn, TargetRule.Self, SkillEffect.Stealth(10));
            UnitDefinition sneak = Unit("sneak", 100, 0, offensive: smoke);
            UnitDefinition archer = Unit("archer", 100, 5, speed: 4, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged));

            CombatResult result = Run(Rules(timeLimit: 61),
                Place(sneak, CombatSide.Player, BoardRow.Front, 0), Place(Dummy("other"), CombatSide.Player, BoardRow.Front, 3),
                Place(archer, CombatSide.Enemy, BoardRow.Front, 0));
            Assert.That(Targets(HitsBy(result, IdOf(result, "archer"))),
                Is.EqualTo(new[] { IdOf(result, "other"), IdOf(result, "sneak") }));

            CombatResult alone = Run(Rules(timeLimit: 31), Place(sneak, CombatSide.Player, BoardRow.Front, 0),
                Place(archer, CombatSide.Enemy, BoardRow.Front, 0));
            Assert.That(Targets(HitsBy(alone, IdOf(alone, "archer"))), Is.EqualTo(new[] { IdOf(alone, "sneak") }),
                "With no other target, a hidden unit is still targeted.");

            UnitDefinition bomber = Unit("bomber", 100, 5, speed: 4, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyFrontRow));
            CombatResult zone = Run(Rules(timeLimit: 31), Place(sneak, CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("other"), CombatSide.Player, BoardRow.Front, 3), Place(bomber, CombatSide.Enemy, BoardRow.Front, 0));
            Assert.That(HitsBy(zone, IdOf(zone, "bomber")).Count, Is.EqualTo(2), "Zones hit hidden units.");
        }

        [Test]
        public void StealthWithoutDurationLastsUntilTheNextAction()
        {
            // Touché au tic 20, le voleur (V2, agit au tic 60) se cache ; l'archer (V6) vise l'autre au tic 40,
            // puis le voleur au tic 60 (le voleur a agi d'abord : le joueur commence chaque nouvel instant).
            var vanish = Defensive(SkillTrigger.FirstDamageTaken, TargetRule.Self, 0, SkillEffect.Stealth());
            UnitDefinition archer = Unit("archer", 100, 5, speed: 6, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged));

            CombatResult result = Run(Rules(timeLimit: 61),
                Place(Unit("rogue", 100, 0, speed: 2, defensive: vanish), CombatSide.Player, BoardRow.Front, 0),
                Place(Dummy("other"), CombatSide.Player, BoardRow.Front, 3),
                Place(archer, CombatSide.Enemy, BoardRow.Front, 0));

            int rogue = IdOf(result, "rogue");
            Assert.That(Targets(HitsBy(result, IdOf(result, "archer"))), Is.EqualTo(new[] { rogue, IdOf(result, "other"), rogue }));
        }

        // --- Charme ---

        [Test]
        public void CharmedUnitAttacksItsOwnSideAndCannotBeTargeted()
        {
            // Tic 20 : Ysold charme la plus forte attaque (« a », 7) jusqu'au tic 60. Tics 24 et 48 : « a » frappe « b »,
            // sans lancer son Ultime pourtant prête ; tic 40 : le mur ne peut pas viser « a ». Tic 72 : Ultime sur le mur.
            var charm = Skill(SkillTrigger.ManaFull, TargetRule.EnemyHighestAttack, SkillEffect.Charm(40));
            var poke = Skill(SkillTrigger.ManaFull, TargetRule.EnemyMelee, SkillEffect.Damage(0, 1));

            CombatResult result = Run(Rules(timeLimit: 73),
                Place(Unit("a", 100, 7, maxMana: 10, ultimate: poke), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("b", 100, 3), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("ysold", 200, 0, speed: 6, maxMana: 20, startingMana: 20, ultimate: charm), CombatSide.Enemy, BoardRow.Back, 1),
                Place(Dummy("wall", 1000), CombatSide.Enemy, BoardRow.Front, 0));

            int a = IdOf(result, "a");
            int b = IdOf(result, "b");
            int wall = IdOf(result, "wall");
            CombatEvent status = OfType(result, CombatEventType.StatusApplied)[0];
            Assert.That(status.Status == CombatStatus.Charm && status.Target == a && status.Value3 == 60, status.ToString());

            List<CombatEvent> hits = HitsBy(result, a);
            Assert.That(Targets(hits), Is.EqualTo(new[] { b, b, wall }));
            Assert.That(Amounts(hits), Is.EqualTo(new[] { 7, 7, 1 }));
            Assert.That(SkillsOf(result, a).ConvertAll(e => e.Slot).ToArray(),
                Is.EqualTo(new[] { SkillSlot.Offensive, SkillSlot.Offensive, SkillSlot.Ultimate }));
            CombatEvent wallTurn = SkillsOf(result, wall)[0];
            Assert.That(wallTurn.Time == 40 && wallTurn.Target == b, wallTurn.ToString());
        }

        [Test]
        public void CharmedUnitDoesNotCountForItsSide()
        {
            // « a » charmé tue « b », le dernier autre allié : défaite immédiate, « a » encore debout.
            var charm = Skill(SkillTrigger.ManaFull, TargetRule.EnemyHighestAttack, SkillEffect.Charm(40));

            CombatResult result = Run(Rules(),
                Place(Unit("a", 100, 7), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("b", 7, 3), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("ysold", 200, 0, speed: 6, maxMana: 10, startingMana: 10, ultimate: charm), CombatSide.Enemy, BoardRow.Back, 1));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Defeat));
            Assert.That(result.EndTime, Is.EqualTo(24));
            Assert.That(result.Units[IdOf(result, "a")].IsAlive, Is.True);
        }
    }
}
