using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.Network;
using RogueLikeGame.UI;
using static RogueLikeGame.Tests.EditMode.Gameplay.Combat.CombatTestKit;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class LocalOptionsTests
    {
        private static Dictionary<string, int> Store(LocalOptions options)
        {
            var values = new Dictionary<string, int>();
            options.Save(values.Add);
            return values;
        }

        private static LocalOptions Load(Dictionary<string, int> values) =>
            LocalOptions.Load((key, fallback) => values.TryGetValue(key, out int value) ? value : fallback);

        private static string Dump(Dictionary<string, int> values) =>
            string.Join(", ", values.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}"));

        private static void Compare(Dictionary<string, int> expected, Dictionary<string, int> actual)
        {
            Assert.AreEqual(Dump(expected), Dump(actual), $"Attendu {Dump(expected)}\nObtenu {Dump(actual)}");
        }

        [Test]
        public void PendingChangesCoverEverySavedSettingAndCanBeUndone()
        {
            var original = new LocalOptions();
            var changed = Store(Custom());
            foreach (var pair in Store(original))
            {
                var draft = original.Copy();
                Assert.IsTrue(original.SameSettings(draft));
                var values = Store(draft);
                values[pair.Key] = changed[pair.Key];
                Assert.IsFalse(original.SameSettings(Load(values)), pair.Key);
                values[pair.Key] = pair.Value;
                Assert.IsTrue(original.SameSettings(Load(values)), pair.Key);
            }
        }

        [Test]
        public void Defaults()
        {
            var values = Store(Load(new Dictionary<string, int>()));
            var expected = new Dictionary<string, int>
            {
                ["MasterVol"] = 80, ["MusicVol"] = 80, ["SfxVol"] = 80, ["UiVol"] = 80,
                ["Confirm"] = 1, ["Numbers"] = 1, ["Details"] = 1, ["Shake"] = 1,
                ["HealthNumbers"] = 0, ["ShowOrder"] = 0, ["Mute"] = 0, ["Reduced"] = 0, ["Contrast"] = 0, ["VSync"] = 0,
                ["Mode"] = -1, ["Width"] = 0, ["Height"] = 0, ["Limit"] = -1,
                ["Scale"] = 100, ["Speed"] = 1, ["Font"] = 100, ["Duration"] = 0,
                ["StarsVariant"] = 0, ["RetryVariant"] = 3
            };
            Compare(expected.ToDictionary(x => "Options." + x.Key, x => x.Value), values);
        }

        private static LocalOptions Custom() => new LocalOptions
        {
            Volumes = new[] { 0, 12, 87, 100 }, Confirm = false, Numbers = false, Details = false,
            HealthNumbers = true, ShowOrder = true, Shake = false, Mute = true, Reduced = true, Contrast = true, VSync = true, Mode = 2,
            Width = 1920, Height = 1080, Limit = 144, Scale = 125, Speed = 4, Font = 110, Duration = 5, StarsVariant = 2, RetryVariant = 1
        };

        [Test]
        public void RoundTripAndDiscard()
        {
            var saved = Store(Custom());
            var loaded = Load(saved);
            var draft = loaded.Copy();
            draft.Volumes[1] = 100;
            draft.Mode = 1;
            Compare(saved, Store(loaded));
        }

        [Test]
        public void Bounds()
        {
            var invalid = Store(Custom());
            foreach (string key in new[] { "Speed", "Duration", "Scale", "Font", "MasterVol", "Mode" })
                invalid["Options." + key] = -5;
            invalid["Options.MusicVol"] = invalid["Options.Limit"] = 999;
            var expected = Custom();
            expected.Speed = 1;
            expected.Duration = 0;
            expected.Scale = 90;
            expected.Font = 100;
            expected.Mode = -1;
            expected.Volumes[1] = 100;
            expected.Limit = 30;
            Compare(Store(expected), Store(Load(invalid)));
        }

        [Test]
        public void ResetOnlyRemovesCamp()
        {
            var expected = Store(Custom());
            expected["Manor.SoloRun"] = 42;
            expected["Options.TutorialDone"] = 1;
            var actual = new Dictionary<string, int>(expected) { ["Manor.Camp"] = 7 };
            LocalOptions.ResetProfile(key => actual.Remove(key));
            Compare(expected, actual);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void SameSimulationFingerprint(int seats)
        {
            var engine = new RunEngine(new[] { new CatalogUnit(Unit("a", 10, 2), 1, 25) });
            var state = engine.Create(42, seats);
            var before = LockstepPeer.Checksum(state);
            var values = Store(Load(Store(Custom())));
            var after = LockstepPeer.Checksum(state);
            var replay = LockstepPeer.Checksum(engine.Create(42, seats));
            Assert.IsTrue(before == after && after == replay,
                $"Avant {before}, après {after}, nouvelle partie {replay}, options {Dump(values)}");
        }
    }
}
