using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Tests.EditMode.Gameplay.Combat
{
    /// <summary>
    /// Tests de base du moteur de combat, avec la frise de docs/BALANCE.md : délai = 120 / V
    /// (V5 → 24 tics, V6 → 20, V4 → 30, V3 → 40), Ultime = 180 / V.
    /// </summary>
    public sealed class CombatSimulatorTests
    {
        private const ulong Seed = 1234;

        /// <summary>Empreinte de référence du scénario ReferenceScenario (voir ce test).</summary>
        private const ulong ReferenceFingerprint = 0x0abbf310065c05fdUL; // #042 : plateau par défaut à 5 colonnes (CombatStarted)

        // --- Résolution simple et frise ---

        [Test]
        public void OneVersusOneMatchesHandComputedDamage()
        {
            // A : 10 d'attaque contre 3 d'armure => 7 par coup ; B : 5 par coup. Même vitesse (24 tics) :
            // à chaque instant le joueur commence. B (21 PV) tombe au 3e coup de A, au tic 72.
            UnitDefinition a = Unit("a", health: 100, attack: 10);
            UnitDefinition b = Unit("b", health: 21, attack: 5, armor: 3);

            CombatResult result = Run(Rules(), Place(a, CombatSide.Player, BoardRow.Front, 0),
                Place(b, CombatSide.Enemy, BoardRow.Front, 0));

            int idA = IdOf(result, "a");
            int idB = IdOf(result, "b");
            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(Amounts(hits), Is.EqualTo(new[] { 7, 5, 7, 5, 7 }), "Damage amounts per hit.");
            Assert.That(Targets(hits), Is.EqualTo(new[] { idB, idA, idB, idA, idB }), "Hit order.");
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.Elimination));
            Assert.That(result.ActionCount, Is.EqualTo(5));
            Assert.That(result.EndTime, Is.EqualTo(72));
            Assert.That(result.Units[idA].FinalHealth, Is.EqualTo(90));
            Assert.That(result.Units[idB].IsAlive, Is.False);
            Assert.That(result.CountSurvivors(CombatSide.Player), Is.EqualTo(1));
            Assert.That(OfType(result, CombatEventType.UnitDied)[0].Target, Is.EqualTo(idB));
        }

        [Test]
        public void InitiativeFollowsSpeedAndPlayerStartsEachNewInstant()
        {
            // V6 => 20 tics, V3 => 40 tics. Au tic 40 (nouvel instant), le joueur passe d'abord,
            // même s'il vient d'agir au tic 20 ; idem au tic 80.
            UnitDefinition fast = Unit("fast", health: 1000, attack: 1, speed: 6);
            UnitDefinition slow = Unit("slow", health: 1000, attack: 1, speed: 3);

            CombatResult result = Run(Rules(timeLimit: 81), Place(fast, CombatSide.Player, BoardRow.Front, 0),
                Place(slow, CombatSide.Enemy, BoardRow.Front, 0));

            int f = IdOf(result, "fast");
            int s = IdOf(result, "slow");
            List<CombatEvent> turns = OfType(result, CombatEventType.TurnStarted);
            Assert.That(Actors(turns), Is.EqualTo(new[] { f, f, s, f, f, s }));
            Assert.That(Times(turns), Is.EqualTo(new long[] { 20, 40, 40, 60, 80, 80 }));
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.TimeLimit));
        }

        [Test]
        public void SimultaneousTurnsAlternateSidesThenUseColumnNotRow()
        {
            // Quatre unités au tic 24 : joueur, ennemi, joueur, ennemi ; dans chaque camp, la colonne la plus
            // à gauche d'abord, même si elle est au rang arrière.
            var settings = Rules(timeLimit: 25);
            CombatResult result = Run(settings,
                Place(Unit("front-right", 100, 0), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("back-left", 100, 0), CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("foe-right", 100, 0), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Unit("foe-left", 100, 0), CombatSide.Enemy, BoardRow.Back, 0));

            Assert.That(Actors(OfType(result, CombatEventType.TurnStarted)), Is.EqualTo(new[]
            {
                IdOf(result, "back-left"), IdOf(result, "foe-left"), IdOf(result, "front-right"), IdOf(result, "foe-right")
            }));
        }

        [Test]
        public void DelayIsAtLeastOneTick()
        {
            // 120 / 1000 = 0 en division entière : le délai est relevé à 1.
            CombatResult result = Run(Rules(timeLimit: 4),
                Place(Unit("blur", 1000, 0, speed: 1000), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("foe", 1000, 0), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(Times(OfType(result, CombatEventType.TurnStarted)), Is.EqualTo(new long[] { 1, 2, 3 }));
        }

        // --- Ciblage ---

        [Test]
        public void MeleeTargetsFrontRowFirstAndRangedTargetsTheFacingColumn()
        {
            // « back » est en face (colonne 0) mais au rang arrière ; « front » est au rang avant, colonne 3.
            UnitDefinition melee = Unit("melee", 100, 10);
            UnitDefinition archer = Unit("archer", 100, 10, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged));

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(melee, CombatSide.Player, BoardRow.Front, 0),
                Place(archer, CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("back", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Back, 0),
                Place(Unit("front", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Front, 3));

            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(hits.Count, Is.EqualTo(2));
            Assert.That(hits[0].Actor, Is.EqualTo(IdOf(result, "melee")));
            Assert.That(hits[0].Target, Is.EqualTo(IdOf(result, "front")), "Melee must hit the front row first.");
            Assert.That(hits[1].Actor, Is.EqualTo(IdOf(result, "archer")));
            Assert.That(hits[1].Target, Is.EqualTo(IdOf(result, "back")), "Ranged must hit the facing column.");
        }

        [Test]
        public void MeleeTargetsNearestBackRowUnitWhenFrontRowIsEmpty()
        {
            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Unit("melee", 100, 10), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("far", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Back, 3),
                Place(Unit("near", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Back, 0));

            // Écarts de colonne : near = 1, far = 2.
            Assert.That(OfType(result, CombatEventType.Damage)[0].Target, Is.EqualTo(IdOf(result, "near")));
        }

        [Test]
        public void LowestHealthTieGoesToLeftmostColumnNotNearest()
        {
            // Égalité de PV : la colonne la plus à gauche (1) gagne, même si l'autre (2) est plus proche du lanceur (3).
            UnitDefinition assassin = Unit("assassin", 100, 10, offensive: SkillDefinition.BasicAttack(TargetRule.EnemyLowestHealth));

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(assassin, CombatSide.Player, BoardRow.Front, 3),
                Place(Unit("near", 50, 0, speed: 3), CombatSide.Enemy, BoardRow.Front, 2),
                Place(Unit("left", 50, 0, speed: 3), CombatSide.Enemy, BoardRow.Back, 1),
                Place(Unit("healthy", 90, 0, speed: 3), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(OfType(result, CombatEventType.Damage)[0].Target, Is.EqualTo(IdOf(result, "left")));
        }

        // --- Défensif ---

        [Test]
        public void DefensiveTriggersAtInclusiveThresholdAndCostsMana()
        {
            // Tic 20 : la brute inflige 50 => 50/100 PV, soit exactement la moitié (seuil inclusif).
            // Mana 10 + 5 (coup reçu) = 15 ; le Défensif coûte 10 (reste 5) et donne un bouclier de 20.
            // Tic 40 : 50 dégâts, 20 absorbés, 30 aux PV.
            UnitDefinition guard = Unit("guard", 100, 0, maxMana: 100, startingMana: 10, defensive: Shield20(10, SkillTrigger.SelfHealthAtOrBelow, 1, 2));
            UnitDefinition brute = Unit("brute", 100, 50, speed: 6);

            CombatResult result = Run(Rules(timeLimit: 41), Place(guard, CombatSide.Player, BoardRow.Front, 0),
                Place(brute, CombatSide.Enemy, BoardRow.Front, 0));

            int g = IdOf(result, "guard");
            List<CombatEvent> defensives = DefensiveCasts(result);
            Assert.That(defensives.Count, Is.EqualTo(1), "The defensive must fire exactly once.");
            Assert.That(defensives[0].Actor, Is.EqualTo(g));
            Assert.That(defensives[0].Time, Is.EqualTo(20));

            CombatEvent shield = OfType(result, CombatEventType.ShieldGained)[0];
            Assert.That(shield.Target, Is.EqualTo(g));
            Assert.That(shield.Amount, Is.EqualTo(20));
            Assert.That(shield.After, Is.EqualTo(20));
            Assert.That(OfType(result, CombatEventType.ManaChanged).Exists(e => e.Target == g && e.Amount == -10 && e.After == 5),
                "The defensive must cost 10 mana.");

            List<CombatEvent> hits = OfType(result, CombatEventType.Damage);
            Assert.That(hits[1].Absorbed, Is.EqualTo(20), "The shield must absorb 20 of the second hit.");
            Assert.That(hits[1].Amount, Is.EqualTo(30));
            Assert.That(hits[1].After, Is.EqualTo(20));
        }

        [Test]
        public void DefensiveWithoutEnoughManaIsMissedForTheCombat()
        {
            // Mana 0 + 5 au premier coup < coût 10 : Défensif raté, une seule fois, et plus jamais testé.
            UnitDefinition guard = Unit("guard", 200, 0, maxMana: 100, defensive: Shield20(10, SkillTrigger.SelfHealthAtOrBelow, 1, 2));
            UnitDefinition brute = Unit("brute", 100, 110, speed: 6);

            CombatResult result = Run(Rules(timeLimit: 61), Place(guard, CombatSide.Player, BoardRow.Front, 0),
                Place(brute, CombatSide.Enemy, BoardRow.Front, 0));

            List<CombatEvent> failed = OfType(result, CombatEventType.DefensiveFailed);
            Assert.That(failed.Count, Is.EqualTo(1));
            Assert.That(failed[0].Actor, Is.EqualTo(IdOf(result, "guard")));
            Assert.That(failed[0].Amount, Is.EqualTo(10), "Cost.");
            Assert.That(failed[0].After, Is.EqualTo(5), "Mana at that moment.");
            Assert.That(failed[0].Time, Is.EqualTo(20));
            Assert.That(DefensiveCasts(result), Is.Empty, "A missed defensive never fires later.");
        }

        [Test]
        public void DefensiveCanWaitForManaWhenTheOptionIsSet()
        {
            // Même scénario avec DefensiveWaitsForMana : après son Offensif du tic 24, le gardien a 15 mana.
            UnitDefinition guard = Unit("guard", 200, 0, maxMana: 100, defensive: Shield20(10, SkillTrigger.SelfHealthAtOrBelow, 1, 2));
            UnitDefinition brute = Unit("brute", 100, 110, speed: 6);

            CombatResult result = Run(Rules(timeLimit: 61, defensiveWaitsForMana: true),
                Place(guard, CombatSide.Player, BoardRow.Front, 0), Place(brute, CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(OfType(result, CombatEventType.DefensiveFailed), Is.Empty);
            List<CombatEvent> casts = DefensiveCasts(result);
            Assert.That(casts.Count, Is.EqualTo(1));
            Assert.That(casts[0].Time, Is.EqualTo(24));
        }

        [Test]
        public void FirstDamageTakenTriggersAfterTheFirstHit()
        {
            UnitDefinition guard = Unit("guard", 100, 0, maxMana: 10, defensive: Shield20(0, SkillTrigger.FirstDamageTaken, 0, 0));

            CombatResult result = Run(Rules(timeLimit: 41), Place(guard, CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 10, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            List<CombatEvent> casts = DefensiveCasts(result);
            Assert.That(casts.Count, Is.EqualTo(1));
            Assert.That(casts[0].Time, Is.EqualTo(20));
            Assert.That(OfType(result, CombatEventType.Damage)[1].Absorbed, Is.EqualTo(10), "Second hit absorbed.");
        }

        [Test]
        public void AllyHealthThresholdTriggersHealCappedAtMaxHealth()
        {
            // Le tank (90 PV) prend 60 : 30 × 3 ≤ 90, donc « un tiers » atteint (inclusif).
            // Le prêtre soigne 100, plafonné aux PV max : +60, le tank revient à 90.
            var prayer = new SkillDefinition("Prayer", SkillTrigger.AllyHealthAtOrBelow, TargetRule.AllyMostWounded,
                new[] { SkillEffect.Heal(0, 100) }, manaCost: 0, thresholdNumerator: 1, thresholdDenominator: 3);

            CombatResult result = Run(Rules(timeLimit: 21),
                Place(Unit("tank", 90, 0, speed: 3), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("priest", 50, 0, speed: 3, defensive: prayer), CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("brute", 100, 60, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            CombatEvent heal = OfType(result, CombatEventType.Heal)[0];
            Assert.That(heal.Actor, Is.EqualTo(IdOf(result, "priest")));
            Assert.That(heal.Target, Is.EqualTo(IdOf(result, "tank")));
            Assert.That(heal.Amount, Is.EqualTo(60));
            Assert.That(heal.After, Is.EqualTo(90));
        }

        [Test]
        public void DefensiveCostAboveGaugeIsRejected()
        {
            Assert.Throws<ArgumentException>(() => Unit("x", 10, 1, maxMana: 5,
                defensive: Shield20(10, SkillTrigger.FirstDamageTaken, 0, 0)));
        }

        [Test]
        public void NoReactionHappensAfterTheCombatIsOver()
        {
            // La vague du tic 24 tue le dernier ennemi et met le joueur à la moitié de ses PV :
            // le combat est fini avant les réactions, son Défensif ne part pas.
            UnitDefinition hero = Unit("hero", 4, 0, defensive: Shield20(0, SkillTrigger.SelfHealthAtOrBelow, 1, 2));

            CombatResult result = Run(Rules(silenceStart: 24, timeLimit: 1000),
                Place(hero, CombatSide.Player, BoardRow.Front, 0), Place(Unit("foe", 2, 0), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(result.Units[IdOf(result, "hero")].FinalHealth, Is.EqualTo(2));
            Assert.That(DefensiveCasts(result), Is.Empty);
        }

        // --- Mana et Ultime ---

        [Test]
        public void UltimateFiresWhenManaGaugeIsFullAndTakesLonger()
        {
            // 10 mana par Offensif, jauge de 20 : Offensif (24), Offensif (48), Ultime 300 % (72),
            // puis attente 180 / 5 = 36 => prochain Offensif au tic 108.
            var burst = new SkillDefinition("Burst", SkillTrigger.ManaFull, TargetRule.EnemyMelee, new[] { SkillEffect.Damage(300) });
            UnitDefinition caster = Unit("caster", 100, 10, maxMana: 20, ultimate: burst);

            CombatResult result = Run(Rules(timeLimit: 110), Place(caster, CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("dummy", 10000, 0), CombatSide.Enemy, BoardRow.Front, 0));

            int c = IdOf(result, "caster");
            List<CombatEvent> skills = OfType(result, CombatEventType.SkillUsed).FindAll(e => e.Actor == c);
            Assert.That(skills.ConvertAll(e => e.Slot).ToArray(), Is.EqualTo(new[]
            {
                SkillSlot.Offensive, SkillSlot.Offensive, SkillSlot.Ultimate, SkillSlot.Offensive
            }));
            Assert.That(Times(skills), Is.EqualTo(new long[] { 24, 48, 72, 108 }));
            Assert.That(Amounts(OfType(result, CombatEventType.Damage)), Is.EqualTo(new[] { 10, 10, 30, 10 }));
            Assert.That(OfType(result, CombatEventType.ManaChanged).Exists(e => e.Target == c && e.Amount == -20 && e.After == 0),
                "The ultimate must empty the gauge.");
        }

        [Test]
        public void ManaStealTransfersAtMostTheTargetManaAndManaGainsArePerUnit()
        {
            // Victime : 10 mana + 2 (son gain propre par coup reçu) = 12. Le voleur prend min(20, 12) = 12
            // et ne gagne rien pour son attaque (gain propre 0).
            var stab = new SkillDefinition("Stab", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100), SkillEffect.ManaSteal(20) });
            UnitDefinition thief = Unit("thief", 100, 5, maxMana: 50, offensive: stab, manaPerAttack: 0);
            UnitDefinition victim = Unit("victim", 100, 0, speed: 3, maxMana: 50, startingMana: 10, manaPerHitTaken: 2);

            CombatResult result = Run(Rules(timeLimit: 25), Place(thief, CombatSide.Player, BoardRow.Front, 0),
                Place(victim, CombatSide.Enemy, BoardRow.Front, 0));

            int t = IdOf(result, "thief");
            int v = IdOf(result, "victim");
            List<CombatEvent> mana = OfType(result, CombatEventType.ManaChanged);
            Assert.That(mana.Count, Is.EqualTo(3));
            Assert.That(mana[0].Target == v && mana[0].Amount == 2 && mana[0].After == 12, mana[0].ToString());
            Assert.That(mana[1].Target == v && mana[1].Amount == -12 && mana[1].After == 0, mana[1].ToString());
            Assert.That(mana[2].Target == t && mana[2].Amount == 12 && mana[2].After == 12, mana[2].ToString());
        }

        // --- Étourdissement ---

        [Test]
        public void StunAddsCumulativeTicksToTheNextAction()
        {
            // Chaque coup ajoute 10 puis 5 tics. Tic 24 : la victime passe de 24 à 39.
            // Elle agit à 39 (prochaine à 63), reprend 15 au tic 48 (78), puis 15 au tic 72 (93).
            var stunStrike = new SkillDefinition("Stun strike", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100), SkillEffect.Stun(10), SkillEffect.Stun(5) });

            CombatResult result = Run(Rules(timeLimit: 100),
                Place(Unit("stunner", 1000, 1, offensive: stunStrike), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("victim", 1000, 1), CombatSide.Enemy, BoardRow.Front, 0));

            int v = IdOf(result, "victim");
            List<CombatEvent> stuns = OfType(result, CombatEventType.Stunned);
            Assert.That(stuns[0].Amount == 10 && stuns[0].After == 34, stuns[0].ToString());
            Assert.That(stuns[1].Amount == 5 && stuns[1].After == 39, stuns[1].ToString());
            Assert.That(Times(OfType(result, CombatEventType.TurnStarted).FindAll(e => e.Actor == v)),
                Is.EqualTo(new long[] { 39, 93 }));
        }

        [Test]
        public void EffectsSkipATargetKilledByAnEarlierEffect()
        {
            var stunStrike = new SkillDefinition("Stun strike", SkillTrigger.EveryTurn, TargetRule.EnemyMelee,
                new[] { SkillEffect.Damage(100), SkillEffect.Stun(10) });

            CombatResult result = Run(Rules(),
                Place(Unit("stunner", 100, 10, offensive: stunStrike), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("weak", 5, 0), CombatSide.Enemy, BoardRow.Front, 0),
                Place(Unit("other", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Front, 1));

            Assert.That(OfType(result, CombatEventType.UnitDied)[0].Target, Is.EqualTo(IdOf(result, "weak")));
            Assert.That(OfType(result, CombatEventType.Stunned).Exists(e => e.Target == IdOf(result, "weak")), Is.False);
        }

        // --- Silence et fin du combat ---

        [Test]
        public void SilenceWavesFallOnTimeIgnoreArmorAndShieldsAndCombatEndsAtTimeLimit()
        {
            // Vagues aux tics 48, 68, 88 : 2, 4, 6 dégâts (12 au total). La vague du tic 48 passe avant les
            // actions du tic 48. « a » a 50 d'armure et un bouclier de 100 (son Offensif) : le Silence les ignore,
            // et ne déclenche pas son Défensif « premier coup reçu ». Actions à 24, 48, 72, 96 pour chacun ;
            // la suivante (120) est au-delà de la limite de 100.
            var selfShield = new SkillDefinition("Brace", SkillTrigger.EveryTurn, TargetRule.Self, new[] { SkillEffect.Shield(0, 100) });
            UnitDefinition a = Unit("a", 1000, 0, armor: 50, maxMana: 10, offensive: selfShield,
                defensive: Shield20(0, SkillTrigger.FirstDamageTaken, 0, 0));
            UnitDefinition b = Unit("b", 1000, 0);
            var settings = Rules(silenceStart: 48, timeLimit: 100);

            CombatResult result = Run(settings, Place(a, CombatSide.Player, BoardRow.Front, 0), Place(b, CombatSide.Enemy, BoardRow.Front, 0));

            List<CombatEvent> waves = OfType(result, CombatEventType.SilenceTick);
            Assert.That(Amounts(waves), Is.EqualTo(new[] { 2, 4, 6 }));
            Assert.That(Times(waves), Is.EqualTo(new long[] { 48, 68, 88 }));
            int firstWave = IndexOf(result, CombatEventType.SilenceTick);
            int firstTurnAt48 = result.Events.Count;
            for (int i = 0; i < result.Events.Count; i++)
            {
                if (result.Events[i].Type == CombatEventType.TurnStarted && result.Events[i].Time == 48)
                {
                    firstTurnAt48 = i;
                    break;
                }
            }

            Assert.That(firstWave, Is.LessThan(firstTurnAt48), "On a tie, the wave falls before the actor.");
            Assert.That(result.Units[IdOf(result, "a")].FinalHealth, Is.EqualTo(988), "The Silence ignores armor and shields.");
            Assert.That(result.Units[IdOf(result, "b")].FinalHealth, Is.EqualTo(988));
            Assert.That(OfType(result, CombatEventType.Damage).TrueForAll(e => e.Absorbed == 0));
            Assert.That(DefensiveCasts(result), Is.Empty, "The Silence is not a hit taken.");
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.TimeLimit));
            Assert.That(result.ActionCount, Is.EqualTo(8));
            Assert.That(result.EndTime, Is.EqualTo(100));
        }

        [Test]
        public void ActionExactlyAtTimeLimitDoesNotHappen()
        {
            CombatResult result = Run(Rules(timeLimit: 96),
                Place(Unit("a", 1000, 0), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("b", 1000, 0), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(result.ActionCount, Is.EqualTo(6), "Actions at 24, 48 and 72 only.");
            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
        }

        [Test]
        public void SilenceCanDecideTheCombat()
        {
            // Vague 1 (tic 24, avant toute action) : 2 => 3 et 8 PV. Vague 2 (tic 44) : 4 => le joueur tombe.
            CombatResult result = Run(Rules(silenceStart: 24, timeLimit: 1000),
                Place(Unit("a", 5, 0), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("b", 10, 0), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Defeat));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.Elimination));
            Assert.That(result.EndTime, Is.EqualTo(44));
            Assert.That(result.Units[IdOf(result, "b")].FinalHealth, Is.EqualTo(4));
            Assert.That(OfType(result, CombatEventType.UnitDied)[0].Actor, Is.EqualTo(-1), "Killed by the Silence.");
        }

        [Test]
        public void SameWaveKillingBothSidesIsAMutualElimination()
        {
            CombatResult result = Run(Rules(silenceStart: 24, timeLimit: 1000),
                Place(Unit("a", 3, 0), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("b", 3, 0), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Draw));
            Assert.That(result.EndReason, Is.EqualTo(CombatEndReason.MutualElimination));
            Assert.That(result.EndTime, Is.EqualTo(44));
        }

        // --- Invocation et échange de rangs ---

        [Test]
        public void SummonTakesNearestFreeCellInCasterRow()
        {
            // Lanceur en avant colonne 0, allié en avant colonne 1 : la case libre la plus proche du même rang est la colonne 2.
            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Unit("caller", 100, 0, offensive: Summoner()), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("ally", 100, 0, speed: 3), CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("foe", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Front, 0));

            CombatEvent summoned = OfType(result, CombatEventType.Summoned)[0];
            Assert.That(summoned.Actor, Is.EqualTo(IdOf(result, "caller")));
            Assert.That(summoned.Side, Is.EqualTo(CombatSide.Player));
            Assert.That(summoned.Row, Is.EqualTo(BoardRow.Front));
            Assert.That(summoned.Column, Is.EqualTo(2));
            CombatUnitInfo minion = result.Units[summoned.Target];
            Assert.That(minion.IsSummon, Is.True);
            Assert.That(minion.SummonerId, Is.EqualTo(IdOf(result, "caller")));
        }

        [Test]
        public void SummonFailsSilentlyWhenTheSideIsFull()
        {
            // Plateau d'une colonne : 2 cases, toutes deux occupées.
            CombatResult result = Run(Rules(timeLimit: 25, columns: 1),
                Place(Unit("caller", 100, 0, offensive: Summoner()), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("ally", 100, 0, speed: 3), CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("foe", 100, 0, speed: 3), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(OfType(result, CombatEventType.Summoned), Is.Empty);
            Assert.That(result.Units.Count, Is.EqualTo(3));
        }

        [Test]
        public void SummonsDoNotCountForVictory()
        {
            // Tic 20 : l'invocateur invoque (colonne 1), puis la brute le tue (colonne 0, en face) : défaite,
            // même si l'invocation est encore debout.
            CombatResult result = Run(Rules(),
                Place(Unit("caller", 10, 0, speed: 6, offensive: Summoner()), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("brute", 100, 100, speed: 6), CombatSide.Enemy, BoardRow.Front, 0));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Defeat));
            Assert.That(result.EndTime, Is.EqualTo(20));
            CombatUnitInfo minion = result.Units[OfType(result, CombatEventType.Summoned)[0].Target];
            Assert.That(minion.IsAlive, Is.True);
            Assert.That(result.CountSurvivors(CombatSide.Player), Is.EqualTo(0));
        }

        [Test]
        public void SwapRowsExchangesTheTwoCellsOfAColumn()
        {
            // Tic 20 : le roi échange la colonne 0 du joueur (mage arrière <-> tank avant).
            // Tic 24 : le pion frappe au corps à corps et touche donc le mage, passé devant.
            var kingsMove = new SkillDefinition("King's move", SkillTrigger.EveryTurn, TargetRule.EnemyBackRowFirst,
                new[] { SkillEffect.SwapRows() });

            CombatResult result = Run(Rules(timeLimit: 25),
                Place(Unit("tank", 100, 0, speed: 3), CombatSide.Player, BoardRow.Front, 0),
                Place(Unit("mage", 100, 0, speed: 3), CombatSide.Player, BoardRow.Back, 0),
                Place(Unit("king", 100, 0, speed: 6, offensive: kingsMove), CombatSide.Enemy, BoardRow.Back, 1),
                Place(Unit("pawn", 100, 10), CombatSide.Enemy, BoardRow.Front, 0));

            int mage = IdOf(result, "mage");
            int tank = IdOf(result, "tank");
            List<CombatEvent> moves = OfType(result, CombatEventType.PositionChanged);
            Assert.That(moves.Count, Is.EqualTo(2));
            Assert.That(moves[0].Target == mage && moves[0].Row == BoardRow.Front && moves[0].Column == 0, moves[0].ToString());
            Assert.That(moves[1].Target == tank && moves[1].Row == BoardRow.Back && moves[1].Column == 0, moves[1].ToString());
            Assert.That(OfType(result, CombatEventType.Damage)[0].Target, Is.EqualTo(mage));
        }

        // --- Déterminisme ---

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

        /// <summary>
        /// Empreinte figée : MixedPlacements(false), graine 1234 (new Pcg32(1234, 0)), CombatSettings.Default.
        /// Déroulé au moment du calcul (2026-12-12) : défaite au tic 310 après 43 actions et 193 événements,
        /// dont 21 critiques, 3 étourdissements, 2 Défensifs, 2 Ultimes et 1 vague du Silence (tic 300).
        /// Si elle change, une règle du moteur, l'ordre ou le contenu des événements, ou Pcg32 a changé :
        /// vérifier que c'est voulu, puis mettre à jour la constante (et le noter dans la PR).
        /// </summary>
        [Test]
        public void ReferenceScenario()
        {
            CombatResult result = CombatSimulator.Run(new CombatSetup(MixedPlacements(false), Seed));

            Assert.That(result.Outcome, Is.EqualTo(CombatOutcome.Defeat));
            Assert.That(result.EndTime, Is.EqualTo(310));
            Assert.That(result.ActionCount, Is.EqualTo(43));
            Assert.That(result.Events.Count, Is.EqualTo(193));
            Assert.That(result.Fingerprint, Is.EqualTo(ReferenceFingerprint), $"Fingerprint is 0x{result.Fingerprint:x16}.");
        }

        [Test]
        public void SetupRejectsInvalidPlacements()
        {
            UnitDefinition a = Unit("a", 10, 1);
            UnitDefinition b = Unit("b", 10, 1);

            Assert.Throws<ArgumentException>(() => new CombatSetup(new[]
            {
                Place(a, CombatSide.Player, BoardRow.Front, 0), Place(a, CombatSide.Player, BoardRow.Front, 0),
                Place(b, CombatSide.Enemy, BoardRow.Front, 0)
            }, Seed), "Two units on the same cell.");
            Assert.Throws<ArgumentException>(() => new CombatSetup(new[]
            {
                Place(a, CombatSide.Player, BoardRow.Front, 5), Place(b, CombatSide.Enemy, BoardRow.Front, 0)
            }, Seed), "Column outside the default 5-column board.");
            Assert.Throws<ArgumentException>(() => new CombatSetup(new[]
            {
                Place(a, CombatSide.Player, BoardRow.Front, 0)
            }, Seed), "A side without units.");
        }

        // --- Outils ---

        /// <summary>Réglages BALANCE par défaut, Silence et limite repoussés sauf demande.</summary>
        private static CombatSettings Rules(int timeLimit = 100000, int silenceStart = 100000, int columns = 4,
            bool defensiveWaitsForMana = false)
        {
            return new CombatSettings(columns: columns, silenceStartTime: silenceStart, timeLimit: timeLimit,
                defensiveWaitsForMana: defensiveWaitsForMana);
        }

        /// <summary>
        /// Une unité d'attaque 0 sans Offensif est un mannequin : son Offensif est explicitement nul (0 % et 0 fixe) et ne
        /// frappe pas. (Une attaque 0 normale fait 1 dégât, BALANCE §1.2.)
        /// </summary>
        private static UnitDefinition Unit(string id, int health, int attack, int speed = 5, int armor = 0,
            int maxMana = 0, int startingMana = 0, int crit = 0, SkillDefinition offensive = null,
            SkillDefinition defensive = null, SkillDefinition ultimate = null, int? manaPerAttack = null,
            int? manaPerHitTaken = null)
        {
            if (offensive == null && attack == 0)
                offensive = Idle;
            return new UnitDefinition(id, id, Race.Human, Element.Earth, health, attack, speed, armor, maxMana,
                startingMana, crit, offensive, defensive, ultimate, manaPerAttack, manaPerHitTaken);
        }

        private static readonly SkillDefinition Idle = new SkillDefinition("Idle", SkillTrigger.EveryTurn,
            TargetRule.EnemyMelee, new[] { SkillEffect.Damage(0) });

        /// <summary>Défensif « bouclier de 20 sur soi ».</summary>
        private static SkillDefinition Shield20(int cost, SkillTrigger trigger, int numerator, int denominator)
        {
            return new SkillDefinition("Shield", trigger, TargetRule.Self, new[] { SkillEffect.Shield(0, 20) },
                manaCost: cost, thresholdNumerator: numerator, thresholdDenominator: denominator);
        }

        /// <summary>Offensif qui invoque un rejeton (20 PV, 3 d'attaque).</summary>
        private static SkillDefinition Summoner()
        {
            UnitDefinition spawn = Unit("spawn", 20, 3);
            return new SkillDefinition("Call", SkillTrigger.EveryTurn, TargetRule.Self, new[] { SkillEffect.Summon(spawn) });
        }

        private static UnitPlacement Place(UnitDefinition unit, CombatSide side, BoardRow row, int column)
        {
            return new UnitPlacement(unit, side, row, column);
        }

        private static CombatResult Run(CombatSettings settings, params UnitPlacement[] placements)
        {
            return CombatSimulator.Run(new CombatSetup(placements, Seed, settings));
        }

        /// <summary>
        /// 3 contre 3 avec critiques, zone, soins, boucliers, vol de mana, étourdissement et Ultimes
        /// (l'invocation du prêtre n'a pas lieu avec la graine 1234 ; elle a ses propres tests).
        /// Sert au déterminisme et à l'empreinte de référence : ne pas modifier sans mettre à jour ReferenceFingerprint.
        /// </summary>
        private static List<UnitPlacement> MixedPlacements(bool reversed)
        {
            var heal = new SkillDefinition("Prayer", SkillTrigger.AllyHealthAtOrBelow, TargetRule.AllyMostWounded,
                new[] { SkillEffect.Heal(150) }, manaCost: 10, thresholdNumerator: 1, thresholdDenominator: 2);
            var dawn = new SkillDefinition("Dawn", SkillTrigger.ManaFull, TargetRule.AllyAll,
                new[] { SkillEffect.Summon(Unit("spawn", 30, 5)), SkillEffect.Heal(0, 8) });
            var quake = new SkillDefinition("Quake", SkillTrigger.ManaFull, TargetRule.EnemyFrontRow,
                new[] { SkillEffect.Damage(150), SkillEffect.Stun(20) });
            var bomb = new SkillDefinition("Bomb", SkillTrigger.EveryTurn, TargetRule.EnemySplash,
                new[] { SkillEffect.Damage(60) });
            var steal = new SkillDefinition("Steal", SkillTrigger.EveryTurn, TargetRule.EnemyBackRowFirst,
                new[] { SkillEffect.Damage(100), SkillEffect.ManaSteal(10) });
            var wall = new SkillDefinition("Wall", SkillTrigger.FirstDamageTaken, TargetRule.SelfAndAdjacentAllies,
                new[] { SkillEffect.Shield(50) }, manaCost: 5);

            var list = new List<UnitPlacement>
            {
                Place(Unit("tank", 220, 14, speed: 4, armor: 3, maxMana: 40, crit: 30, defensive: wall, ultimate: quake),
                    CombatSide.Player, BoardRow.Front, 1),
                Place(Unit("bomber", 110, 18, speed: 5, crit: 50, offensive: bomb), CombatSide.Player, BoardRow.Back, 1),
                Place(Unit("priest", 100, 12, speed: 5, maxMana: 30, startingMana: 20, defensive: heal, ultimate: dawn,
                    offensive: SkillDefinition.BasicAttack(TargetRule.EnemyRanged)), CombatSide.Player, BoardRow.Back, 2),
                Place(Unit("brute", 240, 16, speed: 4, armor: 2, crit: 40, manaPerHitTaken: 2), CombatSide.Enemy, BoardRow.Front, 1),
                Place(Unit("rogue", 120, 20, speed: 6, maxMana: 30, crit: 50, offensive: steal), CombatSide.Enemy, BoardRow.Front, 2),
                Place(Unit("archer", 90, 15, speed: 5, crit: 50,
                    offensive: SkillDefinition.BasicAttack(TargetRule.EnemyLowestHealth)), CombatSide.Enemy, BoardRow.Back, 0)
            };
            if (reversed)
                list.Reverse();
            return list;
        }

        private static List<CombatEvent> DefensiveCasts(CombatResult result)
        {
            return OfType(result, CombatEventType.SkillUsed).FindAll(e => e.Slot == SkillSlot.Defensive);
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

        private static int IndexOf(CombatResult result, CombatEventType type)
        {
            for (int i = 0; i < result.Events.Count; i++)
            {
                if (result.Events[i].Type == type)
                    return i;
            }

            return -1;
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

        private static int[] Amounts(List<CombatEvent> events)
        {
            return events.ConvertAll(e => e.Amount).ToArray();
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
