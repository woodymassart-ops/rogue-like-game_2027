using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using static RogueLikeGame.Gameplay.Combat.CombatEventType;
using static RogueLikeGame.UI.Sound;

namespace RogueLikeGame.Tests.EditMode
{
    public class PrototypeAudioTests
    {
        [Test]
        public void CombatIntensityCoversTheJournalAndReservesFinalesForVictories()
        {
            foreach (CombatEventType type in Enum.GetValues(typeof(CombatEventType)))
                Assert.That(CombatReplay.Intensity(Event(type)), Is.InRange(1, 4), type.ToString());
            Assert.AreEqual(1, CombatReplay.Intensity(Event(Heal, 10), 100));
            Assert.AreEqual(1, CombatReplay.Intensity(Event(Damage, 24), 100));
            Assert.AreEqual(2, CombatReplay.Intensity(Event(Damage, 25), 100));
            Assert.AreEqual(2, CombatReplay.Intensity(Event(Damage, 0, 5)));
            Assert.AreEqual(2, CombatReplay.Intensity(Event(EffectApplied, (int)EffectKind.Mute)));
            Assert.AreEqual(2, CombatReplay.Intensity(Event(UnitDied)));
            Assert.AreEqual(3, CombatReplay.Intensity(Event(UnitDied), important: true));
            Assert.AreEqual(3, CombatReplay.Intensity(Event(SkillUsed, (int)SkillSlot.Ultimate)));
            Assert.AreEqual(3, CombatReplay.Intensity(Event(Combo)));
            Assert.AreEqual(4, CombatReplay.Intensity(Event(PhaseChanged)));
            Assert.AreEqual(4, CombatReplay.Intensity(Event(CombatEnded), guardian: true));
            Assert.AreEqual(4, CombatReplay.Intensity(Event(CombatEnded), comeback: true));
            Assert.AreEqual(1, CombatReplay.Intensity(Event(CombatEnded, (int)CombatOutcome.Draw), guardian: true));
        }

        [Test]
        public void VolleyKeepsOneImpactAndPartialBlocksRemainAudible()
        {
            Assert.AreEqual(CmbHitShield, PrototypeAudio.Cue(Event(Damage, 8, 3), ultimate: true));
            Assert.AreEqual(CmbHitShield, PrototypeAudio.Cue(Event(EffectTick, 1, -3, after: 2)));
            Assert.AreEqual(CmbHitCrit, CueGate.MergeImpact(CmbHitLight, CmbHitCrit));
            foreach (var volley in new[] { new[] { CmbHitShield, UltImpact, CmbHitLight },
                new[] { CmbHitLight, UltImpact, CmbHitShield } })
                Assert.AreEqual(CmbHitShield, volley.Aggregate(None, CueGate.MergeImpact));
        }

        [Test]
        public void RepeatedGroupCuesShareARealTimeBudget()
        {
            foreach (int speed in new[] { 1, 2, 4 })
            {
                var gate = new CueGate();
                foreach (var sound in new[] { CmbHeal, CmbSummon, CmbCombo })
                {
                    Assert.IsTrue(gate.AllowSound(sound, speed, 1, out _));
                    Assert.IsFalse(gate.AllowSound(sound, speed, 1.03f, out _));
                    Assert.IsTrue(gate.AllowSound(sound, speed, 1.3f, out _));
                }
            }
        }

        [Test]
        public void SecondaryDuckingUsesRealTimeAndNeverStacks()
        {
            var gate = new CueGate();
            gate.Accent(2, 1);
            Assert.AreEqual(0, gate.SecondaryDb(1));
            gate.Accent(3, 2);
            Assert.AreEqual(-7, gate.SecondaryDb(2));
            gate.Accent(4, 2);
            gate.Accent(3, 2.1f);
            Assert.AreEqual(-10, gate.SecondaryDb(2.2f));
            Assert.That(gate.SecondaryDb(2.75f), Is.InRange(-9f, -1f));
            Assert.AreEqual(0, gate.SecondaryDb(3));
            Assert.IsTrue(gate.Warn(3));
            Assert.IsFalse(gate.Warn(3.1f));
            gate.Accent(4, 3);
            gate.Reset();
            Assert.AreEqual(0, gate.SecondaryDb(3));
            Assert.IsTrue(gate.Warn(3));
        }

        [Test]
        public void FusionAccentsFollowTheStarBurstAndAwakeningHasItsOwnTail()
        {
            var two = PrototypeAudio.Layers(BoardFusion);
            var three = PrototypeAudio.Layers(StarThree);
            Assert.AreEqual(.9f * .45f, two.Single().Delay, .001f);
            Assert.IsTrue(three.Any(x => x.Sound == BoardRankUp && x.Delay == two[0].Delay));
            Assert.IsTrue(three.Any(x => x.Sound == UltImpact));
            Assert.AreEqual(StsBoon, PrototypeAudio.Layers(AwakeningChosen).Single().Sound);
        }

        [Test]
        public void FinalRoundUsesBossMusic()
        {
            foreach (int round in new[] { 7, 14, 22 })
                Assert.AreEqual(Sound.Boss, PrototypeAudio.CombatTheme(round, 22));
            Assert.AreEqual(Sound.Combat, PrototypeAudio.CombatTheme(21, 22));
            Assert.AreEqual(Sound.Combat, PrototypeAudio.CombatTheme(6, 7));
            Assert.AreEqual(Sound.Boss, PrototypeAudio.CombatTheme(7, 7));
            Assert.AreEqual("Assets/_Project/Audio/Music/mus_boss.ogg", PrototypeAudioGenerator.ClipPath(Sound.Boss, 1));
            Assert.AreEqual("Assets/_Project/Audio/Music/mus_titre.ogg", PrototypeAudioGenerator.ClipPath(Sound.Titre, 1));
            Assert.AreEqual("Assets/_Project/Audio/Music/mus_combat_acte2.ogg", PrototypeAudioGenerator.ClipPath(Sound.Combat, 2));
            Assert.AreEqual("Assets/_Project/Audio/Music/mus_preparation_acte3.ogg", PrototypeAudioGenerator.ClipPath(Sound.Preparation, 3));
            Assert.AreEqual("Assets/_Project/Audio/Music/mus_boss.ogg", PrototypeAudioGenerator.ClipPath(Sound.Boss, 2));
        }

        [Test]
        public void EffectsAreRepeatablePcmAndTakesDiffer()
        {
            var names = new HashSet<string>();
            for (Sound sound = CmbStart; sound < Sound.Preparation; sound++)
            {
                var takes = new HashSet<string>();
                for (int i = 1; i <= PrototypeSoundBank.Takes; i++)
                {
                    uint seed = PrototypeSynth.Seed(sound, i);
                    var bytes = PrototypeSynth.Render(sound, seed);
                    Assert.IsTrue(bytes.AsSpan().SequenceEqual(PrototypeSynth.Render(sound, seed)), sound.ToString());
                    Assert.AreEqual(1, BitConverter.ToInt16(bytes, 20));
                    Assert.AreEqual(1, BitConverter.ToInt16(bytes, 22));
                    Assert.AreEqual(44100, BitConverter.ToInt32(bytes, 24));
                    Assert.AreEqual(16, BitConverter.ToInt16(bytes, 34));
                    Assert.AreEqual(bytes.Length - 44, BitConverter.ToInt32(bytes, 40));
                    Assert.IsTrue(takes.Add(Convert.ToBase64String(bytes)));
                    Assert.IsTrue(names.Add(PrototypeSynth.PathFor(sound, i)));
                }
            }
            Assert.AreEqual(147, names.Count);
        }

        private static CombatEvent Event(CombatEventType type, int value = 0, int absorbed = 0,
            int after = 0, int flags = 0, int actionIndex = 1, int actor = 0, int target = 1) =>
            new CombatEvent(type, actionIndex, 0, actor, target, value, absorbed, after, flags);

        [Test]
        public void EveryEventHasAnExplicitDefaultIncludingSilentEvents()
        {
            var expected = new Dictionary<CombatEventType, Sound>
            {
                [CombatStarted] = CmbStart, [UnitPlaced] = None, [TurnStarted] = None,
                [SkillUsed] = None, [Damage] = CmbHitLight, [Heal] = CmbHeal,
                [ShieldGained] = CmbShieldGain, [ManaChanged] = None, [Stunned] = CmbStun,
                [PositionChanged] = Shift, [Summoned] = CmbSummon, [UnitDied] = CmbDeathUnit,
                [SilenceTick] = CmbSilenceTick, [CombatEnded] = CmbEnd, [DefensiveFailed] = None,
                [StatChanged] = None, [StatusApplied] = None, [EffectNegated] = StsNegated, [Combo] = CmbCombo,
                [EffectApplied] = None, [EffectUpdated] = None, [EffectTick] = None, [EffectEnded] = None,
                [UnitMoved] = None, [UltimateHeld] = None, [PhaseChanged] = CmbBossPhase
            };
            foreach (CombatEventType type in Enum.GetValues(typeof(CombatEventType)))
                Assert.AreEqual(expected[type], PrototypeAudio.Cue(Event(type)), type.ToString());
        }

        [Test]
        public void ContextChangesTheCue()
        {
            Assert.AreEqual(CmbHitHeavy, PrototypeAudio.Cue(Event(Damage, 25), 100));
            Assert.AreEqual(CmbHitLight, PrototypeAudio.Cue(Event(Damage, 24), 100));
            Assert.AreEqual(ThornHit, PrototypeAudio.Cue(Event(Damage, 5, actor: -1), 100));
            Assert.AreEqual(CmbHitCrit, PrototypeAudio.Cue(Event(Damage, 20, flags: CombatEventFlags.Critical), 100));
            Assert.AreEqual(CmbHitShield, PrototypeAudio.Cue(Event(Damage, 0, 20), ultimate: true));
            Assert.AreEqual(CmbHitSilence, PrototypeAudio.Cue(Event(Damage, flags: CombatEventFlags.Silence)));
            Assert.AreEqual(UltCast, PrototypeAudio.Cue(Event(SkillUsed, (int)SkillSlot.Ultimate)));
            Assert.AreEqual(UltImpact, PrototypeAudio.Cue(Event(Damage), ultimate: true));
            Assert.AreEqual(UltReady, PrototypeAudio.Cue(Event(ManaChanged, 1, after: 5), mana: 5));
            Assert.AreEqual(StsCharm, PrototypeAudio.Cue(Event(StatusApplied, (int)CombatStatus.Charm)));
            Assert.AreEqual(CmbDeathEnemy, PrototypeAudio.Cue(Event(UnitDied), enemy: true));
            Assert.AreEqual(CmbDeathBoss, PrototypeAudio.Cue(Event(UnitDied), enemy: true, boss: true));
            Assert.AreEqual(StsAfflict, PrototypeAudio.Cue(Event(EffectTick, (int)EffectKind.Poison, absorbed: -3)));
            Assert.AreEqual(RegenTick, PrototypeAudio.Cue(Event(EffectTick, (int)EffectKind.Regeneration, absorbed: 4)));
            Assert.AreEqual(CmbHitShield, PrototypeAudio.Cue(Event(EffectTick, (int)EffectKind.Burn, absorbed: 0, after: 2)));
            Assert.AreEqual(StatUp, PrototypeAudio.Cue(Event(StatChanged, 3)));
            Assert.AreEqual(StatDown, PrototypeAudio.Cue(Event(StatChanged, -2)));
        }

        [TestCase(Assistance, CmbSummon, 1.32f, -5f)]
        [TestCase(FamilyTier, RunGlimmer, .76f, -6f)]
        [TestCase(RegenTick, CmbHeal, 1.26f, -15f)]
        [TestCase(ThornHit, CmbHitLight, 1.35f, -9f)]
        [TestCase(AwakeningChosen, UltReady, .89f, -4f)]
        [TestCase(StarThree, BoardFusion, .84f, 0f)]
        [TestCase(ThreatSet, RunVeilLoss, 1f, -8f)]
        [TestCase(PartnerReady, RunReady, .84f, -6f)]
        [TestCase(GiftReceived, RunGlimmer, 1.19f, -4f)]
        [TestCase(StatUp, StsBoon, 1.12f, -11f)]
        [TestCase(StatDown, StsAfflict, .84f, -11f)]
        [TestCase(Shift, ItemDrop, 1.2f, -10f)]
        public void DistinctCuesReuseKenneyTakes(Sound cue, Sound source, float pitch, float gainDb)
        {
            Assert.AreEqual((source, pitch, gainDb), PrototypeAudio.Variation(cue));
            for (int i = 1; i <= PrototypeSoundBank.Takes; i++)
            {
                string path = PrototypeAudioGenerator.ClipPath(source, i);
                Assert.IsTrue(path.Contains("/Kenney/"), path);
                Assert.IsTrue(System.IO.File.Exists(path), path);
            }
        }

        [Test]
        public void KenneyFilesFollowSynthNamesAndComeFirst()
        {
            var expected = new HashSet<string>();
            for (Sound sound = CmbStart; sound <= Sound.Defeat; sound++)
                for (int i = 1; i <= (sound >= Sound.Preparation ? 1 : PrototypeSoundBank.Takes); i++)
                {
                    expected.Add(PrototypeAudioGenerator.KenneyPath(sound, i));
                    string chosen = PrototypeAudioGenerator.ClipPath(sound, i);
                    bool kenney = System.IO.File.Exists(PrototypeAudioGenerator.KenneyPath(sound, 1));
                    Assert.AreEqual(kenney, chosen.Contains("/Kenney/"), sound + " " + i);
                }
            foreach (string file in System.IO.Directory.GetFiles("Assets/_Project/Audio/SFX/Kenney", "*.ogg"))
                Assert.IsTrue(expected.Contains(file.Replace('\\', '/')), file);
        }

        [Test]
        public void EffectCuesCoverEveryLastingEffect()
        {
            var expected = new Dictionary<EffectKind, (Sound Sound, float Pitch, float GainDb)>
            {
                [EffectKind.Poison] = (StsAfflict, 1.19f, -9f),
                [EffectKind.Burn] = (StsAfflict, 1.06f, -9f),
                [EffectKind.Corruption] = (StsAfflict, .79f, -9f),
                [EffectKind.Bleed] = (StsAfflict, .94f, -9f),
                [EffectKind.Slow] = (StsAfflict, .67f, -10f),
                [EffectKind.Haste] = (StsBoon, 1.19f, -9f),
                [EffectKind.Regeneration] = (CmbHeal, 1.12f, -9f),
                [EffectKind.Mark] = (ItemEquip, .8f, -8f),
                [EffectKind.SoulLink] = (StsBoon, .89f, -8f),
                [EffectKind.Mute] = (CmbHitSilence, 1.33f, -10f),
                [EffectKind.Freeze] = (StsFreeze, 1f, -6f),
                [EffectKind.FrostWard] = (None, 1f, 0f)
            };
            foreach (EffectKind kind in Enum.GetValues(typeof(EffectKind)))
            {
                var actual = PrototypeAudio.EffectCue(kind);
                if (kind >= EffectKind.Poison && kind <= EffectKind.FrostWard)
                {
                    Assert.AreEqual(expected[kind], actual, kind.ToString());
                    Assert.AreEqual(expected[kind].Sound, PrototypeAudio.Cue(Event(EffectApplied, (int)kind)), kind.ToString());
                }
                else
                {
                    Assert.AreEqual(None, actual.Sound, kind.ToString());
                }
            }
        }

        [Test]
        public void RefreshedOrSetupEffectsAreSilent()
        {
            var gate = new CueGate();
            var poisonT1 = Event(EffectApplied, (int)EffectKind.Poison, actor: 0, target: 1);
            var poisonT2 = Event(EffectApplied, (int)EffectKind.Poison, actor: 0, target: 2);

            Assert.IsTrue(gate.AllowEvent(poisonT1, StsAfflict, 1, 1f, out _));
            Assert.IsFalse(gate.AllowEvent(poisonT1, StsAfflict, 1, 2f, out _), "Cumul / rafraîchissement doit être muet");
            Assert.IsTrue(gate.AllowEvent(poisonT2, StsAfflict, 1, 2.1f, out _), "Autre cible doit jouer");

            gate.OnEffectEnded(1, EffectKind.Poison);
            Assert.IsTrue(gate.AllowEvent(poisonT1, StsAfflict, 1, 3f, out _), "Doit rejouer après EffectEnded");

            // Mise en place (ActionIndex == 0) toujours muette.
            Assert.IsFalse(gate.AllowEvent(Event(EffectApplied, (int)EffectKind.Slow, actionIndex: 0), StsAfflict, 1, 4f, out _));
            Assert.IsFalse(gate.AllowEvent(Event(StatusApplied, (int)CombatStatus.Charm, actionIndex: 0), StsCharm, 1, 4f, out _));
            Assert.IsFalse(gate.AllowEvent(Event(ShieldGained, 10, actionIndex: 0), CmbShieldGain, 1, 4f, out _));
            Assert.IsFalse(gate.AllowEvent(Event(StatChanged, 3, actionIndex: 0), StatUp, 1, 4f, out _));

            // Événement miroir du Lien d'âme (Target == Actor) muet.
            Assert.IsFalse(gate.AllowEvent(Event(EffectApplied, (int)EffectKind.SoulLink, actor: 2, target: 2), StsBoon, 1, 5f, out _));
            Assert.IsTrue(gate.AllowEvent(Event(EffectApplied, (int)EffectKind.SoulLink, actor: 2, target: 3), StsBoon, 1, 5f, out _));
        }

        [Test]
        public void ComboPitchesAreDistinctAndInRange()
        {
            var seen = new HashSet<float>();
            foreach (UltimateCombo combo in Enum.GetValues(typeof(UltimateCombo)))
            {
                if (combo == UltimateCombo.None) continue;
                float pitch = PrototypeAudio.ComboPitch(combo);
                Assert.That(pitch, Is.InRange(.66f, 1.34f), combo.ToString());
                Assert.IsTrue(seen.Add(pitch), "Hauteur dupliquée pour " + combo);
            }
            Assert.AreEqual(10, seen.Count);
        }

        [Test]
        public void EveryCommandKindHasAnExplicitCue()
        {
            var expected = new Dictionary<CommandKind, Sound>
            {
                [CommandKind.None] = None,
                [CommandKind.BuyUnit] = ShopBuy,
                [CommandKind.SellUnit] = ShopSell,
                [CommandKind.Reroll] = ShopReroll,
                [CommandKind.ToggleLock] = None,
                [CommandKind.LevelUpOutpost] = BoardRankUp,
                [CommandKind.PlaceUnit] = BoardDrop,
                [CommandKind.MoveUnit] = BoardDrop,
                [CommandKind.GiveLueurs] = RunGlimmer,
                [CommandKind.GiveUnit] = BoardDrop,
                [CommandKind.Ready] = RunReady,
                [CommandKind.ChooseRelic] = ItemEquip,
                [CommandKind.Unready] = UiClick,
                [CommandKind.EquipRelic] = ItemEquip,
                [CommandKind.ChooseAwakening] = AwakeningChosen,
                [CommandKind.EquipItem] = ItemEquip,
                [CommandKind.UnequipItem] = ItemDrop,
                [CommandKind.MoveItem] = ItemEquip,
                [CommandKind.DiscardItem] = ItemDrop,
                [CommandKind.GiveItem] = ItemDrop,
                [CommandKind.ChooseLoot] = ItemDrop,
                [CommandKind.ChooseDoor] = MetaDoorOpen,
                [CommandKind.RequestCopy] = MetaPage,
                [CommandKind.AcceptRelay] = RunReady,
                [CommandKind.DeclineRelay] = UiClick,
                [CommandKind.ToggleMerchant] = ShopSell,
                [CommandKind.ResolveMystery] = RunVeilLoss,
                [CommandKind.ChoosePact] = RunVeilLoss,
                [CommandKind.ObserveMystery] = MetaPage,
                [CommandKind.VoteMystery] = UiClick,
                [CommandKind.ChooseExpeditionRelic] = ItemEquip,
                [CommandKind.HoldUltimate] = RunReady,
                [CommandKind.BuyMerchantSlot] = ShopBuy
            };
            foreach (CommandKind kind in Enum.GetValues(typeof(CommandKind)))
                Assert.AreEqual(expected[kind], PrototypeAudio.CommandCue(kind), kind.ToString());
            Assert.AreEqual(BoardFusion, PrototypeAudio.CommandCue(CommandKind.BuyUnit, 2));
            Assert.AreEqual(StarThree, PrototypeAudio.CommandCue(CommandKind.BuyUnit, 3));
        }

        [Test]
        public void SpecCoversEverySound()
        {
            var feedback = new HashSet<Sound>
            {
                ShopBuy, ShopSell, ShopReroll, ShopDenied, ShopLock, ShopUnlock,
                BoardPickup, BoardDrop, BoardFusion, BoardRankUp, StarThree, AwakeningChosen,
                ItemEquip, ItemDrop, RunReady, RunGlimmer, RunVeilLoss, FamilyTier,
                MetaDoorOpen, MetaDoorClose, MetaPage, ThreatSet, PartnerReady, GiftReceived
            };
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                if (sound == None || (sound >= Sound.Preparation && sound <= Sound.Boss)) continue;
                var spec = PrototypeAudio.Spec(sound);
                Assert.LessOrEqual(spec.GainDb, 0f, sound.ToString());
                Assert.That(spec.Priority, Is.InRange(1, 10), sound.ToString());
                if (feedback.Contains(sound))
                    Assert.GreaterOrEqual(spec.Priority, 9, sound.ToString());
            }
        }

        [Test]
        public void FastSpeedKeepsKeyFeedback()
        {
            var gate = new CueGate();
            Assert.IsFalse(gate.AllowSound(StsAfflict, 4, 1f, out _));
            Assert.IsFalse(gate.AllowSound(RegenTick, 4, 1f, out _));
            Assert.IsFalse(gate.AllowSound(CmbShieldGain, 4, 1f, out _));
            Assert.IsFalse(gate.AllowEvent(Event(EffectTick, (int)EffectKind.Poison, absorbed: -2), StsAfflict, 4, 1f, out _));

            // Épuiser le budget x4 (10 départs/s) puis vérifier que les sons clés passent toujours.
            for (int i = 0; i < 12; i++) gate.AllowSound(CmbHitCrit, 4, 2f, out _);
            Assert.IsTrue(gate.AllowSound(CmbHitCrit, 4, 2f, out float critGain));
            Assert.AreEqual(0f, critGain);
            Assert.IsTrue(gate.AllowSound(UltImpact, 4, 2f, out _));
            Assert.IsTrue(gate.AllowSound(CmbBossPhase, 4, 2f, out _));
            Assert.IsTrue(gate.AllowSound(CmbDeathBoss, 4, 2f, out _));
            Assert.IsTrue(gate.AllowSound(CmbCombo, 4, 2f, out _));
            Assert.IsTrue(gate.AllowSound(CmbDeathEnemy, 4, 2f, out _));
            Assert.IsTrue(gate.AllowSound(CmbDeathUnit, 4, 2.1f, out _));
        }

        [Test]
        public void ResultSequenceHasOneJingleAndVeilAfterIt()
        {
            var win = PrototypeAudio.ResultCues(CombatOutcome.Victory, 0, 12, RunPhase.Preparation);
            Assert.AreEqual(1, win.Count(c => c.IsJingle));
            Assert.IsFalse(win.Any(c => c.Sound == RunRoundWin || c.Sound == RunRoundLoss));
            var winCoins = win.Where(c => c.Sound == RunGlimmer).ToList();
            Assert.AreEqual(8, winCoins.Count);
            for (int i = 1; i < winCoins.Count; i++)
                Assert.Greater(winCoins[i].Pitch, winCoins[i - 1].Pitch);

            var defeat = PrototypeAudio.ResultCues(CombatOutcome.Defeat, 3, 5, RunPhase.Preparation);
            Assert.AreEqual(1, defeat.Count(c => c.IsJingle));
            Assert.IsFalse(defeat.Any(c => c.Sound == RunRoundWin || c.Sound == RunRoundLoss));
            var jingle = defeat.Single(c => c.IsJingle);
            var veil = defeat.Single(c => c.Sound == RunVeilLoss);
            Assert.Greater(veil.Delay, jingle.Delay);
            var defCoins = defeat.Where(c => c.Sound == RunGlimmer).ToList();
            Assert.AreEqual(5, defCoins.Count);
            Assert.Greater(defCoins[0].Delay, veil.Delay);

            var draw = PrototypeAudio.ResultCues(CombatOutcome.Draw, 1, 3, RunPhase.Preparation);
            Assert.AreEqual(0, draw.Count(c => c.IsJingle));
            Assert.IsTrue(draw.Any(c => c.Sound == RunRoundWin));

            var runLost = PrototypeAudio.ResultCues(CombatOutcome.Defeat, 5, 6, RunPhase.Lost);
            Assert.AreEqual(1, runLost.Count(c => c.IsJingle));
            Assert.AreEqual(0, runLost.Count(c => c.Sound == RunGlimmer));

            var runWon = PrototypeAudio.ResultCues(CombatOutcome.Victory, 0, 10, RunPhase.Won);
            Assert.AreEqual(1, runWon.Count(c => c.IsJingle));
            Assert.IsTrue(runWon.Any(c => c.Sound == BoardRankUp));
        }

        [Test]
        public void ThemeTrimMatchesMeasuredLoudness()
        {
            Assert.AreEqual(-3.9f, PrototypeAudio.ThemeTrimDb(Sound.Boss, 1), .001f);
            Assert.AreEqual(-1.4f, PrototypeAudio.ThemeTrimDb(Sound.Combat, 1), .001f);
            Assert.AreEqual(-2.8f, PrototypeAudio.ThemeTrimDb(Sound.Combat, 2), .001f);
            Assert.AreEqual(-2.6f, PrototypeAudio.ThemeTrimDb(Sound.Combat, 3), .001f);
            Assert.AreEqual(.8f, PrototypeAudio.ThemeTrimDb(Sound.Preparation, 1), .001f);
            Assert.AreEqual(.9f, PrototypeAudio.ThemeTrimDb(Sound.Preparation, 2), .001f);
            Assert.AreEqual(.4f, PrototypeAudio.ThemeTrimDb(Sound.Preparation, 3), .001f);
            Assert.AreEqual(0f, PrototypeAudio.ThemeTrimDb(Sound.Titre, 1), .001f);
        }

        [TestCase(0f, -80f)]
        [TestCase(.5f, -12.0412f)]
        [TestCase(.8f, -3.8764f)]
        [TestCase(1f, 0f)]
        public void VolumeUsesSquaredGain(float volume, float expected) =>
            Assert.AreEqual(expected, PrototypeAudio.Decibels(volume), .001);
    }
}
