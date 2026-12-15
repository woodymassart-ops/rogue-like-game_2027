using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueLikeGame.EditorTools;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.UI;
using static RogueLikeGame.Gameplay.Combat.CombatEventType;
using static RogueLikeGame.UI.Sound;

namespace RogueLikeGame.Tests.EditMode
{
    public class PrototypeAudioTests
    {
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
            Assert.AreEqual(108, names.Count);
        }

        private static CombatEvent Event(CombatEventType type, int value = 0, int absorbed = 0,
            int after = 0, int flags = 0) => new CombatEvent(type, 1, 0, 0, 1, value, absorbed, after, flags);

        [Test]
        public void EveryEventHasAnExplicitDefaultIncludingSilentEvents()
        {
            var expected = new Dictionary<CombatEventType, Sound>
            {
                [CombatStarted] = CmbStart, [UnitPlaced] = None, [TurnStarted] = None,
                [SkillUsed] = None, [Damage] = CmbHitLight, [Heal] = CmbHeal,
                [ShieldGained] = CmbShieldGain, [ManaChanged] = None, [Stunned] = CmbStun,
                [PositionChanged] = None, [Summoned] = CmbSummon, [UnitDied] = CmbDeathUnit,
                [SilenceTick] = CmbSilenceTick, [CombatEnded] = CmbEnd, [DefensiveFailed] = None,
                [StatChanged] = None, [StatusApplied] = None, [EffectNegated] = StsNegated, [Combo] = Assistance,
                [EffectApplied] = StsCharm, [EffectUpdated] = None, [EffectTick] = None, [EffectEnded] = None,
                [PhaseChanged] = UltCast
            };
            Assert.AreEqual(CmbHeal, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.Regeneration)));
            Assert.AreEqual(CmbHeal, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.Haste)));
            Assert.AreEqual(CmbShieldGain, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.SoulLink)));
            Assert.AreEqual(StsCharm, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.Mark)));
            Assert.AreEqual(StsCharm, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.Mute)));
            Assert.AreEqual(CmbStun, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.Freeze)));
            Assert.AreEqual(None, PrototypeAudio.Cue(Event(EffectApplied, (int)EffectKind.FrostWard)));
            foreach (CombatEventType type in Enum.GetValues(typeof(CombatEventType)))
                Assert.AreEqual(expected[type], PrototypeAudio.Cue(Event(type)), type.ToString());
        }

        [Test]
        public void ContextChangesTheCue()
        {
            Assert.AreEqual(CmbHitHeavy, PrototypeAudio.Cue(Event(Damage, 15), 100));
            Assert.AreEqual(CmbHitLight, PrototypeAudio.Cue(Event(Damage, 14), 100));
            Assert.AreEqual(CmbHitCrit, PrototypeAudio.Cue(Event(Damage, 20, flags: CombatEventFlags.Critical), 100));
            Assert.AreEqual(CmbHitShield, PrototypeAudio.Cue(Event(Damage, 0, 20), ultimate: true));
            Assert.AreEqual(CmbHitSilence, PrototypeAudio.Cue(Event(Damage, flags: CombatEventFlags.Silence)));
            Assert.AreEqual(UltCast, PrototypeAudio.Cue(Event(SkillUsed, (int)SkillSlot.Ultimate)));
            Assert.AreEqual(UltImpact, PrototypeAudio.Cue(Event(Damage), ultimate: true));
            Assert.AreEqual(UltReady, PrototypeAudio.Cue(Event(ManaChanged, 1, after: 5), mana: 5));
            Assert.AreEqual(StsCharm, PrototypeAudio.Cue(Event(StatusApplied, (int)CombatStatus.Charm)));
            Assert.AreEqual(CmbDeathEnemy, PrototypeAudio.Cue(Event(UnitDied), enemy: true));
        }

        [TestCase(Assistance, CmbSummon, 1.32f)]
        [TestCase(FamilyTier, RunGlimmer, .76f)]
        public void DistinctCuesReuseKenneyTakes(Sound cue, Sound source, float pitch)
        {
            Assert.AreEqual((source, pitch), PrototypeAudio.Variation(cue));
            for (int i = 1; i <= PrototypeSoundBank.Takes; i++)
                Assert.IsTrue(System.IO.File.Exists(PrototypeAudioGenerator.KenneyPath(source, i)));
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

        [TestCase(0f, -80f)]
        [TestCase(.5f, -12.0412f)]
        [TestCase(.8f, -3.8764f)]
        [TestCase(1f, 0f)]
        public void VolumeUsesSquaredGain(float volume, float expected) =>
            Assert.AreEqual(expected, PrototypeAudio.Decibels(volume), .001);
    }
}
