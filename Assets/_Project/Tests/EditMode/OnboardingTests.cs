using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public class OnboardingTests
    {
        [Test]
        public void PortalRequirementsUseEachLockedHeroThreshold()
        {
            var profile = CampProfile.New();
            for (int i = 0; i < Heroes.Count; i++)
            {
                Assert.IsNotEmpty(UiText.T("ui.portal.spec" + i));
                if (profile.Available(i)) continue;
                string reason = UiText.HeroRequirement(i);
                StringAssert.Contains(Heroes.Name(i), reason);
                StringAssert.Contains(Heroes.Runs(i) + " parties", reason);
                StringAssert.Contains(Heroes.Archives(i) + " Archives", reason);
            }
        }

        [Test]
        public void PortalSummarizesOnlyActiveThreatRules()
        {
            Assert.AreEqual(UiText.T("ui.portal.rule0"), UiText.ThreatSummary(0));
            for (int threat = 1; threat <= 5; threat++)
            {
                string summary = UiText.ThreatSummary(threat);
                for (int level = 0; level <= 5; level++)
                    Assert.AreEqual(level > 0 && level <= threat, summary.Contains(UiText.T("ui.portal.rule" + level)));
            }
        }

        [Test]
        public void CoopStatusDistinguishesReadinessDoorAgreementAndAutomaticPartner()
        {
            Assert.AreEqual(UiText.T("ui.online.preparing"), UiText.PartnerStatus(false, false, false, false));
            Assert.AreEqual(UiText.T("ui.online.shortPrep"), UiText.PartnerStatus(false, false, false, true));
            Assert.AreEqual(UiText.T("ui.online.ready"), UiText.PartnerStatus(false, false, true, true));
            Assert.AreEqual(UiText.T("ui.online.agreement"), UiText.PartnerStatus(false, true, true, false));
            Assert.AreEqual(UiText.T("ui.online.auto"), UiText.PartnerStatus(true, true, true, false));
        }

        [TestCase(0, 0, false, Step.Buy)]
        [TestCase(1, 0, false, Step.Place)]
        [TestCase(1, 1, true, Step.Place)]
        [TestCase(1, 2, true, Step.Ready)]
        [TestCase(0, 1, false, Step.Ready)]
        public void GuideExcludesHero(int bench, int deployed, bool selected, Step expected) =>
            Assert.AreEqual(expected, Preparation.Guide(bench, deployed, selected, 2));

        [Test]
        public void FullBenchAllowsFusionButStillRequiresFunds()
        {
            int full = RunEngine.BenchSize;
            Assert.AreEqual(CommandError.BenchFull, Preparation.Purchase(2, 2, full, 1));
            Assert.AreEqual(CommandError.None, Preparation.Purchase(2, 2, full, 2));
            Assert.AreEqual(CommandError.Funds, Preparation.Purchase(1, 2, full, 2));
            Assert.AreEqual(CommandError.AllLocked, Preparation.Refresh(1, true));
            Assert.AreEqual(CommandError.Funds, Preparation.Refresh(0, false));
            Assert.AreEqual(CommandError.MaxRank, Preparation.Upgrade(20, 0, 5));
            Assert.AreEqual(CommandError.Funds, Preparation.Upgrade(3, 5, 1));
        }

        [Test]
        public void CombatOrderOnlyShowsNextActor()
        {
            CombatEvent Turn(int actor) => new CombatEvent(CombatEventType.TurnStarted, 1, 30, actor, -1, 0, 0, 0, 0);
            var events = new[] { Turn(0), Turn(2), Turn(2), Turn(1) };
            var queue = Preparation.Queue(events, 1).ToArray();
            Assert.AreEqual(new[] { 2 }, queue.Select(x => x.actor));
            Assert.AreEqual(new[] { 1 }, queue.Select(x => x.distance));
            Assert.AreEqual(2, Preparation.Queue(events, 2).Single().actor);
            Assert.AreEqual(1, Preparation.Queue(events, 3).Single().actor);
            Assert.IsEmpty(Preparation.Queue(events, 4));
        }

        [Test]
        public void RankPreviewRespectsDuoCap()
        {
            Assert.AreEqual(1, Preparation.ExtraPlaces(1, 3));
            Assert.AreEqual(1, Preparation.ExtraPlaces(2, 2));
            Assert.AreEqual(0, Preparation.ExtraPlaces(2, 3));
            Assert.AreEqual(0, Preparation.ExtraPlaces(2, 5));
        }

        [Test]
        public void ReadyOnlyMentionsActionableWarningsTogether()
        {
            Assert.IsEmpty(Preparation.ReadyWarning(2, 0, false));
            Assert.IsEmpty(Preparation.ReadyWarning(0, 3, false));
            string bench = Preparation.ReadyWarning(1, 2, false);
            string relic = Preparation.ReadyWarning(0, 2, true);
            StringAssert.Contains("1 place libre", bench);
            StringAssert.Contains("Relique", relic);
            Assert.AreEqual(bench + "\n" + relic, Preparation.ReadyWarning(1, 2, true));
        }

        [Test]
        public void RefusalShowsMissingFundsOrBenchReason()
        {
            Assert.AreEqual("Il manque 1 lueur.", Preparation.Refusal(CommandError.Funds, 3, 2));
            Assert.AreEqual("Il manque 2 lueurs.", Preparation.Refusal(CommandError.Funds, 5, 3));
            Assert.AreEqual(Preparation.Error(CommandError.BenchFull), Preparation.Refusal(CommandError.BenchFull, 0, 0));
        }

        [Test]
        public void PeikkoWaitsForObservationsAndCanRestartAfterSale()
        {
            Assert.AreEqual(Lesson.Off, Preparation.Advance(Lesson.Off, Step.Buy));
            Assert.AreEqual(Lesson.Place, Preparation.Advance(Lesson.Buy, Step.Place));
            Assert.AreEqual(Lesson.Ranks, Preparation.Advance(Lesson.Place, Step.Ready));
            Assert.AreEqual(Lesson.Ranks, Preparation.Advance(Lesson.Ranks, Step.Ready, false, true));
            Assert.AreEqual(Lesson.Preview, Preparation.Advance(Lesson.Ranks, Step.Ready, true));
            Assert.AreEqual(Lesson.Ready, Preparation.Advance(Lesson.Preview, Step.Ready, false, true));
            Assert.AreEqual(Lesson.Buy, Preparation.Advance(Lesson.Ready, Step.Buy));
            Assert.AreEqual(Lesson.Timeline, Preparation.CombatLesson(Lesson.Ready));
            Assert.AreEqual(Lesson.Result, Preparation.ResultLesson(Lesson.Timeline));
            Assert.AreEqual(Lesson.Off, Preparation.ResultLesson(Preparation.CombatLesson(Lesson.Off)));
        }

        [Test]
        public void PrototypeAssetsHaveDescriptionsAndEntranceLines()
        {
            int units = 0;
            foreach (string path in Directory.GetFiles("Assets/_Project/Data/Prototype", "*.asset"))
            {
                string yaml = File.ReadAllText(path);
                if (!yaml.Contains("RogueLikeGame.Data.UnitData")) continue;
                string id = Regex.Match(yaml, @"<Id>k__BackingField: (.+)").Groups[1].Value.Trim();
                Assert.IsNotEmpty(UiText.Story(id, "line"), id);
                Assert.IsNotEmpty(UiText.Story(id, "bio"), id);
                units++;
            }
            Assert.GreaterOrEqual(units, 20);
        }

        [Test]
        public void EveryDocumentedKeyHasFrenchText()
        {
            var rows = File.ReadAllLines("docs/narrative/textes-prototype.md");
            int count = 0;
            foreach (string row in rows.Where(x => x.StartsWith("|")))
            {
                var match = Regex.Match(row, @"`([\w.-]+)`");
                if (!match.Success) continue;
                string key = match.Groups[1].Value;
                if (key.StartsWith("unit.") || key.StartsWith("enemy."))
                {
                    Assert.IsNotEmpty(UiText.T(key + ".bio"));
                    Assert.IsNotEmpty(UiText.T(key + ".line"));
                }
                else if (Regex.IsMatch(key, @"^[a-z-]+\.\d$"))
                    Assert.IsNotEmpty(RogueLikeGame.Data.PrototypeAwakenings.Flavor(key), key); // Éveils : textes dans PrototypeAwakenings
                else Assert.IsNotEmpty(UiText.T(key, 1, 2, 3, 4, 5));
                count++;
            }
            Assert.Greater(count, 150);
            Assert.AreEqual(UiText.T("enemy.guerrier.bio"), UiText.Story("guerrier-elite", "bio"));
        }
    }
}
