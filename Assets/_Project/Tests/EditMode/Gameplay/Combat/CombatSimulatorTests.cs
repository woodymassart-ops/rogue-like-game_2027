using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    public sealed class CombatSimulatorTests
    {
        private const ulong Seed = 1234;

        // Silence et limite repoussées pour que seuls les mécanismes testés interviennent.
        private static readonly CombatSettings NoSilence = new CombatSettings(silenceAfterActions: 10000, maxActions: 10000);

        [Test]
        public void OneVersusOneMatchesHandComputedDamage()
        {
            // A : 10 d'attaque contre 3 d'armure => 7 par coup ; B : 5 d'attaque, A sans armure => 5 par coup.
            // Même vitesse : le camp des joueurs gagne la première égalité, puis les camps alternent.
            // B (21 PV) tombe au 3e coup de A ; A a reçu 2 coups (100 - 10 = 90).
            UnitDefinition a = Unit("a", health: 100, attack: 10);
            UnitDefinition b = Unit("b", health: 21, attack: 5, armor: 3);

            CombatResult result = Run(NoSilence, Place(a, CombatSide.Player, BoardRow.Front, 0),
                Place(b, CombatSide.Enemy, BoardRow.Front, 0));

            int idA = IdOf(result, "a");
            int idB = IdOf(result, "b");
            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(Values(hits), Is.EqualTo(new[] { 7, 5, 7, 5, 7 }), "Damage amounts per hit.");
            Assert.That(Targets(hits), Is.EqualTo(new[] { idB, idA, idB, idA, idB }), "Hit order.");
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.Elimination));
            Assert.That(result.ActionCount, Is.EqualTo(5));
            Assert.That(result.Units[idA].FinalHealth, Is.EqualTo(90));
            Assert.That(result.Units[idB].IsAlive, Is.False);
            Assert.That(result.CountSurvivors(CombatSide.Player), Is.EqualTo(1));
            Assert.That(OfType(result, CombatEventType.UnitDied)[0].Target, Is.EqualTo(idB));
        }

        [Test]
        public void InitiativeFollowsSpeedAndAlternatesSidesOnTies()
        {
            // Vitesse 200 => délai 50 ; vitesse 100 => délai 100.
            // t=50 rapide ; t=100 égalité : le camp qui n'a pas joué en dernier (ennemi) passe d'abord ;
            // t=150 rapide ; t=200 égalité : l'ennemi d'abord.
            UnitDefinition fast = Unit("fast", health: 1000, attack: 1, speed: 200);
            UnitDefinition slow = Unit("slow", health: 1000, attack: 1, speed: 100);
            var settings = new CombatSettings(silenceAfterActions: 10000, maxActions: 6);

            CombatResult result = Run(settings, Place(fast, CombatSide.Player, BoardRow.Front, 0),
                Place(slow, CombatSide.Enemy, BoardRow.Front, 0));

            int f = IdOf(result, "fast");
            int s = IdOf(result, "slow");
            List<CombatEvent> turns = OfType(result, CombatEventType.TurnStarted);
            Assert.That(Actors(turns), Is.EqualTo(new[] { f, s, f, f, s, f }));
            Assert.That(Times(turns), Is.EqualTo(new long[] { 50, 100, 100, 150, 200, 200 }));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.TimeLimit));
        }

        [Test]
        public void SimultaneousTurnsBreakTiesBySideThenRowThenColumn()
        {
            // Trois unités à t=100 : joueurs d'abord (première égalité), rang avant avant rang arrière
            // même si sa colonne est plus à droite, puis l'ennemi (alternance), puis le dernier joueur.
            UnitDefinition frontRight = Unit("front-right", health: 100, attack: 0);
            UnitDefinition backLeft = Unit("back-left", health: 100, attack: 0);
            UnitDefinition foe = Unit("foe", health: 100, attack: 0);
            var settings = new CombatSettings(silenceAfterActions: 10000, maxActions: 3);

            CombatResult result = Run(settings,
                Place(backLeft, CombatSide.Player, BoardRow.Back, 0),
                Place(foe, CombatSide.Enemy, BoardRow.Front, 0),
                Place(frontRight, CombatSide.Player, BoardRow.Front, 1));

            Assert.That(Actors(OfType(result, CombatEventType.TurnStarted)),
                Is.EqualTo(new[] { IdOf(result, "front-right"), IdOf(result, "foe"), IdOf(result, "back-left") }));
        }

        [Test]
        public void MeleeTargetsFrontRowFirstAndRangedTargetsTheFacingColumn()
        {
            // L'ennemi « back » est en face (colonne 0) mais au rang arrière ; « front » est au rang avant, colonne 3.
            // Le corps à corps vise le rang avant d'abord ; le tir vise la colonne en face, quel que soit le rang.
            UnitDefinition melee = Unit("melee", health: 100, attack: 10);
            UnitDefinition archer = Unit("archer", health: 100, attack: 10,
                offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged));
            UnitDefinition back = Unit("back", health: 100, attack: 0, speed: 50);
            UnitDefinition front = Unit("front", health: 100, attack: 0, speed: 50);
            var settings = new CombatSettings(silenceAfterActions: 10000, maxActions: 2);

            CombatResult result = Run(settings,
                Place(melee, CombatSide.Player, BoardRow.Front, 0),
                Place(archer, CombatSide.Player, BoardRow.Back, 0),
                Place(back, CombatSide.Enemy, BoardRow.Back, 0),
                Place(front, CombatSide.Enemy, BoardRow.Front, 3));

            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(hits.Count, Is.EqualTo(2));
            Assert.That(hits[0].Actor, Is.EqualTo(IdOf(result, "melee")));
            Assert.That(hits[0].Target, Is.EqualTo(IdOf(result, "front")), "Melee must hit the front row first.");
            Assert.That(hits[1].Actor, Is.EqualTo(IdOf(result, "archer")));
            Assert.That(hits[1].Target, Is.EqualTo(IdOf(result, "back")), "Ranged must hit the facing column.");
        }

        [Test]
        public void MeleeTargetsBackRowWhenFrontRowIsEmpty()
        {
            UnitDefinition melee = Unit("melee", health: 100, attack: 10);
            UnitDefinition far = Unit("far", health: 100, attack: 0, speed: 50);
            UnitDefinition near = Unit("near", health: 100, attack: 0, speed: 50);
            var settings = new CombatSettings(silenceAfterActions: 10000, maxActions: 1);

            CombatResult result = Run(settings,
                Place(melee, CombatSide.Player, BoardRow.Front, 1),
                Place(far, CombatSide.Enemy, BoardRow.Back, 3),
                Place(near, CombatSide.Enemy, BoardRow.Back, 0));

            // Écarts de colonne : near = 1, far = 2.
            Assert.That(OfType(result, CombatEventType.Damage)[0].Target, Is.EqualTo(IdOf(result, "near")));
        }

        [Test]
        public void DefensiveTriggersOnceBelowHealthThresholdAndCostsMana()
        {
            // Le gardien (10 mana au départ) reçoit 60 dégâts : 40/100 PV < 50 %, +5 mana (coup reçu) = 15.
            // Le Défensif part aussitôt : -10 mana (reste 5) et bouclier de 20, qui absorbe le coup suivant.
            var wall = new SkillDefinition("Wall", SkillTrigger.SelfHealthBelowPercent, TargetRule.Self,
                new[] { SkillEffect.Shield(0, 20) }, manaCost: 10, thresholdPercent: 50);
            UnitDefinition guard = Unit("guard", health: 100, attack: 0, maxMana: 100, startingMana: 10, defensive: wall);
            UnitDefinition brute = Unit("brute", health: 100, attack: 60, speed: 200);

            CombatResult result = Run(NoSilence, Place(guard, CombatSide.Player, BoardRow.Front, 0),
                Place(brute, CombatSide.Enemy, BoardRow.Front, 0));

            int g = IdOf(result, "guard");
            List<CombatEvent> defensives = OfType(result, CombatEventType.SkillUsed)
                .FindAll(e => e.Value == (int)SkillSlot.Defensive);
            Assert.That(defensives.Count, Is.EqualTo(1), "The defensive must fire exactly once.");
            Assert.That(defensives[0].Actor, Is.EqualTo(g));

            CombatEvent shield = OfType(result, CombatEventType.ShieldGained)[0];
            Assert.That(shield.Target, Is.EqualTo(g));
            Assert.That(shield.Value, Is.EqualTo(20));

            Assert.That(OfType(result, CombatEventType.ManaChanged)
                .Exists(e => e.Target == g && e.Value == -10 && e.Value2 == 5), "The defensive must cost 10 mana.");

            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(hits[1].Value2, Is.EqualTo(20), "The shield must absorb 20 of the second hit.");
            Assert.That(hits[1].Value, Is.EqualTo(40));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Defeat));
        }

        [Test]
        public void UltimateFiresWhenManaGaugeIsFullAndEmptiesIt()
        {
            // 10 mana par Offensif, jauge de 20 : Offensif, Offensif, Ultime (300 %), puis on recommence.
            var burst = new SkillDefinition("Burst", SkillTrigger.ManaFull, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(300) });
            UnitDefinition caster = Unit("caster", health: 100, attack: 10, maxMana: 20, ultimate: burst);
            UnitDefinition dummy = Unit("dummy", health: 10000, attack: 0);
            var settings = new CombatSettings(silenceAfterActions: 10000, maxActions: 12);

            CombatResult result = Run(settings, Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(dummy, CombatSide.Enemy, BoardRow.Front, 0));

            int c = IdOf(result, "caster");
            List<CombatEvent> skills = OfType(result, CombatEventType.SkillUsed).FindAll(e => e.Actor == c);
            Assert.That(Values(skills.GetRange(0, 4)), Is.EqualTo(new[]
            {
                (int)SkillSlot.Offensive, (int)SkillSlot.Offensive, (int)SkillSlot.Ultimate, (int)SkillSlot.Offensive
            }));
            Assert.That(Values(OfType(result, CombatEventType.Damage).GetRange(0, 4)), Is.EqualTo(new[] { 10, 10, 30, 10 }));
            Assert.That(OfType(result, CombatEventType.ManaChanged)
                .Exists(e => e.Target == c && e.Value == -20 && e.Value2 == 0), "The ultimate must empty the gauge.");
        }

        [Test]
        public void StunnedUnitSkipsItsTurn()
        {
            // L'étourdisseur agit d'abord à chaque égalité et étourdit sa cible pour 1 tour à chaque coup.
            var stunStrike = new SkillDefinition("Stun strike", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100), SkillEffect.Stun(1) });
            UnitDefinition stunner = Unit("stunner", health: 1000, attack: 10, offensive: stunStrike);
            UnitDefinition victim = Unit("victim", health: 1000, attack: 10);
            var settings = new CombatSettings(silenceAfterActions: 10000, maxActions: 6);

            CombatResult result = Run(settings, Place(stunner, CombatSide.Player, BoardRow.Front, 0),
                Place(victim, CombatSide.Enemy, BoardRow.Front, 0));

            int v = IdOf(result, "victim");
            List<CombatEvent> skipped = OfType(result, CombatEventType.TurnSkipped);
            Assert.That(skipped.Count, Is.EqualTo(3));
            Assert.That(skipped.TrueForAll(e => e.Actor == v && e.Value == 0));
            Assert.That(OfType(result, CombatEventType.Damage).TrueForAll(e => e.Actor != v), "A stunned unit must not hit.");
        }

        [Test]
        public void SilenceFallsAfterLimitAndCombatEndsInDrawAtMaxActions()
        {
            // Silence après 2 actions : 10, 20, 30 aux actions 3, 4 et 5 sur tout le monde (60 au total).
            var settings = new CombatSettings(silenceAfterActions: 2, silenceBaseDamage: 10, silenceDamageStep: 10, maxActions: 5);
            UnitDefinition a = Unit("a", health: 1000, attack: 0, armor: 50);
            UnitDefinition b = Unit("b", health: 1000, attack: 0);

            CombatResult result = Run(settings, Place(a, CombatSide.Player, BoardRow.Front, 0),
                Place(b, CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Values(OfType(result, CombatEventType.SilenceTick)), Is.EqualTo(new[] { 10, 20, 30 }));
            Assert.That(result.Units[IdOf(result, "a")].FinalHealth, Is.EqualTo(940), "The Silence ignores armor.");
            Assert.That(result.Units[IdOf(result, "b")].FinalHealth, Is.EqualTo(940));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.TimeLimit));
            Assert.That(result.ActionCount, Is.EqualTo(5));
        }

        [Test]
        public void SilenceCanDecideTheCombat()
        {
            // Action 3 : -10 (15 et 30 PV) ; action 4 : -20 => le joueur tombe, l'ennemi garde 10 PV.
            var settings = new CombatSettings(silenceAfterActions: 2, silenceBaseDamage: 10, silenceDamageStep: 10, maxActions: 50);
            UnitDefinition a = Unit("a", health: 25, attack: 0);
            UnitDefinition b = Unit("b", health: 40, attack: 0);

            CombatResult result = Run(settings, Place(a, CombatSide.Player, BoardRow.Front, 0),
                Place(b, CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Defeat));
            Assert.That(result.ActionCount, Is.EqualTo(4));
            Assert.That(result.Units[IdOf(result, "b")].FinalHealth, Is.EqualTo(10));
            Assert.That(OfType(result, CombatEventType.UnitDied)[0].Actor, Is.EqualTo(-1), "Killed by the Silence.");
        }

        [Test]
        public void SameSetupGivesSameJournalAndFingerprint()
        {
            CombatResult first = CombatSimulator.Run(new CombatSetup(MixedPlacements(false), Seed));
            CombatResult second = CombatSimulator.Run(new CombatSetup(MixedPlacements(false), Seed));
            CombatResult reordered = CombatSimulator.Run(new CombatSetup(MixedPlacements(true), Seed));

            Assert.That(OfType(first, CombatEventType.Damage).Exists(e => (e.Flags & CombatEventFlags.Critical) != 0),
                "The scenario should roll at least one critical hit.");
            Assert.That(second.Events.Count, Is.EqualTo(first.Events.Count));
            for (int i = 0; i < first.Events.Count; i++)
                Assert.That(second.Events[i], Is.EqualTo(first.Events[i]), $"Journals diverged at event {i}.");
            Assert.That(second.Fingerprint, Is.EqualTo(first.Fingerprint));
            Assert.That(reordered.Fingerprint, Is.EqualTo(first.Fingerprint), "Placement list order must not matter.");
            Assert.That(CombatFingerprint.Compute(first.Events), Is.EqualTo(first.Fingerprint));
        }

        [Test]
        public void DifferentSeedsCanChangeTheCombat()
        {
            ulong reference = CombatSimulator.Run(new CombatSetup(MixedPlacements(false), Seed)).Fingerprint;
            bool anyDifferent = false;
            for (ulong seed = 1; seed <= 16 && !anyDifferent; seed++)
                anyDifferent = CombatSimulator.Run(new CombatSetup(MixedPlacements(false), seed)).Fingerprint != reference;

            Assert.That(anyDifferent, "Critical hits are drawn from the seed: some seed should change the journal.");
        }

        [Test]
        public void SetupRejectsInvalidPlacements()
        {
            UnitDefinition a = Unit("a", health: 10, attack: 1);
            UnitDefinition b = Unit("b", health: 10, attack: 1);

            Assert.Throws<ArgumentException>(() => new CombatSetup(new[]
            {
                Place(a, CombatSide.Player, BoardRow.Front, 0), Place(a, CombatSide.Player, BoardRow.Front, 0),
                Place(b, CombatSide.Enemy, BoardRow.Front, 0)
            }, Seed), "Two units on the same cell.");
            Assert.Throws<ArgumentException>(() => new CombatSetup(new[]
            {
                Place(a, CombatSide.Player, BoardRow.Front, 4), Place(b, CombatSide.Enemy, BoardRow.Front, 0)
            }, Seed), "Column outside the default 4-column board.");
            Assert.Throws<ArgumentException>(() => new CombatSetup(new[]
            {
                Place(a, CombatSide.Player, BoardRow.Front, 0)
            }, Seed), "A side without units.");
        }

        // --- Outils ---

        private static UnitDefinition Unit(string id, int health, int attack, int speed = 100, int armor = 0,
            int maxMana = 0, int startingMana = 0, int crit = 0, SkillDefinition offensive = null,
            SkillDefinition defensive = null, SkillDefinition ultimate = null)
        {
            return new UnitDefinition(id, id, Race.Human, Element.Earth, health, attack, speed, armor, maxMana,
                startingMana, crit, offensive, defensive, ultimate);
        }

        private static UnitPlacement Place(UnitDefinition unit, CombatSide side, BoardRow row, int column)
        {
            return new UnitPlacement(unit, side, row, column);
        }

        private static CombatResult Run(CombatSettings settings, params UnitPlacement[] placements)
        {
            return CombatSimulator.Run(new CombatSetup(placements, Seed, settings));
        }

        /// <summary>3 contre 3 avec critiques, zone, soins, boucliers et Ultimes, pour le déterminisme.</summary>
        private static List<UnitPlacement> MixedPlacements(bool reversed)
        {
            var heal = new SkillDefinition("Prayer", SkillTrigger.AllyHealthBelowPercent, TargetRule.AllyMostWounded,
                new[] { SkillEffect.Heal(150) }, manaCost: 10, thresholdPercent: 50);
            var quake = new SkillDefinition("Quake", SkillTrigger.ManaFull, TargetRule.EnemyFrontRow,
                new[] { SkillEffect.Damage(150), SkillEffect.Stun(1) });
            var bomb = new SkillDefinition("Bomb", SkillTrigger.EveryTurn, TargetRule.EnemySplash,
                new[] { SkillEffect.Damage(60) });
            var steal = new SkillDefinition("Steal", SkillTrigger.EveryTurn, TargetRule.EnemyBackRowFirst,
                new[] { SkillEffect.Damage(100), SkillEffect.ManaDrain(10), SkillEffect.ManaGain(5, EffectScope.Self) });
            var wall = new SkillDefinition("Wall", SkillTrigger.FirstDamageTaken, TargetRule.SelfAndAdjacentAllies,
                new[] { SkillEffect.Shield(50) }, manaCost: 5);

            var list = new List<UnitPlacement>
            {
                Place(Unit("tank", 220, 14, speed: 90, armor: 3, maxMana: 40, crit: 30, defensive: wall, ultimate: quake),
                    CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("bomber", 110, 18, speed: 110, crit: 50, offensive: bomb), CombatSide.Player, BoardRow.Back, 1),
                Place(Unit("priest", 100, 12, speed: 100, maxMana: 30, startingMana: 20, defensive: heal,
                    offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged)), CombatSide.Player, BoardRow.Back, 2),
                Place(Unit("brute", 240, 16, speed: 95, armor: 2, crit: 40), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Unit("rogue", 120, 20, speed: 130, maxMana: 30, crit: 50, offensive: steal), CombatSide.Enemy, BoardRow.Front, 2),
                Place(Unit("archer", 90, 15, speed: 105, crit: 50,
                    offensive: SkillDefinition.BasicAttack(TargetRule.EnemyLowestHealth)), CombatSide.Enemy, BoardRow.Back, 0)
            };
            if (reversed)
                list.Reverse();
            return list;
        }

        private static int IdOf(CombatResult result, string definitionId)
        {
            foreach (CombatUnitInfo unit in result.Units)
            {
                if (unit.Definition.Id == definitionId)
                    return unit.Id;
            }

            throw new ArgumentException($"No unit {definitionId} in the result.");
        }

        private static List<CombatEvent> OfType(CombatResult result, CombatEventType type)
        {
            var list = new List<CombatEvent>();
            foreach (CombatEvent e in result.Events)
            {
                if (e.Type == type)
                    list.Add(e);
            }

            return list;
        }

        private static int[] Values(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Value).ToArray();
        }

        private static int[] Targets(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Target).ToArray();
        }

        private static int[] Actors(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Actor).ToArray();
        }

        private static long[] Times(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Time).ToArray();
        }
    }
}
