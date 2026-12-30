using System;
using NUnit.Framework;

namespace OccultNews.SceneGate.Tests
{
    public class SceneGateTests
    {
        SimulatedSceneSource source;
        SceneGateFlow flow;
        int proceeded;

        [SetUp]
        public void SetUp()
        {
            source = new SimulatedSceneSource();
            flow = new SceneGateFlow(source, new SceneDetector(0.1f, 0.5f, 0.5f), 10, 10);
            proceeded = 0;
        }

        void Begin(SceneRequirement r) => flow.Begin(r, () => proceeded++);

        void Run(float seconds)
        {
            for (var t = 0f; t < seconds; t += 0.1f) flow.Tick(0.1f);
        }

        [TestCase("sky", SceneChannel.Sky)]
        [TestCase("ground", SceneChannel.Ground)]
        [TestCase("natural_ground", SceneChannel.NaturalGround)]
        [TestCase("artificial_ground", SceneChannel.ArtificialGround)]
        [TestCase("grass", SceneChannel.Grass)]
        public void EachChannelIsFoundByItsSdkName(string id, SceneChannel channel)
        {
            Assert.IsTrue(SceneChannels.TryParse(id, out var parsed));
            Assert.AreEqual(channel, parsed);
            Begin(SceneRequirement.Of(channel));
            source.Shown = SceneChannels.Mask & ~channel;
            Run(3);
            Assert.AreEqual(0, proceeded);
            source.Shown = channel;
            Run(1);
            Assert.AreEqual(1, proceeded);
            Assert.AreEqual(channel, flow.Found);
        }

        [Test]
        public void UnknownNameIsRejected()
        {
            Assert.IsFalse(SceneChannels.TryParse("water", out _));
        }

        [Test]
        public void PackedBitsFollowTheReportedOrder()
        {
            var map = new PackedChannels(new[] { SceneChannel.Grass, SceneChannel.None, SceneChannel.Sky });
            Assert.AreEqual(SceneChannel.Grass, map.Decode(0x80000000u));
            Assert.AreEqual(SceneChannel.None, map.Decode(0x40000000u));
            Assert.AreEqual(SceneChannel.Grass | SceneChannel.Sky, map.Decode(0xA0000000u));
        }

        [Test]
        public void CoverageAndLookupUseTheViewport()
        {
            var f = new SceneFrame(10, 10);
            f.Fill((x, y) => y < 0.3f ? SceneChannel.Ground | SceneChannel.ArtificialGround : SceneChannel.None);
            Assert.AreEqual(0.3f, f.Coverage(SceneChannel.Ground), 0.001f);
            Assert.AreEqual(0f, f.Coverage(SceneChannel.Sky));
            Assert.AreEqual(SceneChannel.Ground | SceneChannel.ArtificialGround, f.At(0.5f, 0.1f));
            Assert.AreEqual(SceneChannel.None, f.At(0.5f, 0.9f));
            Assert.AreEqual(SceneChannel.None, f.At(1.5f, 0.1f));
            Assert.AreEqual(SceneChannel.ArtificialGround, f.DominantGround());
        }

        [Test]
        public void GrassWinsOverTheNaturalGroundItSitsOn()
        {
            var f = new SceneFrame(10, 10);
            f.Fill((x, y) => SceneChannel.Ground | SceneChannel.NaturalGround | (x < 0.7f ? SceneChannel.Grass : 0));
            Assert.AreEqual(SceneChannel.Grass, f.DominantGround());
        }

        [Test]
        public void DetectorIgnoresSmallOrBriefSightings()
        {
            var d = new SceneDetector(0.2f, 0.5f, 0.5f);
            var f = new SceneFrame(10, 10);
            f.Fill((x, y) => y < 0.1f ? SceneChannel.Sky : 0);
            d.Observe(f, 2);
            Assert.IsFalse(d.IsVisible(SceneChannel.Sky));

            f.Fill((x, y) => SceneChannel.Sky);
            d.Observe(f, 0.3f);
            Assert.IsFalse(d.IsVisible(SceneChannel.Sky));
            Assert.AreEqual(0.6f, d.Progress(SceneChannel.Sky), 0.01f);
            d.Observe(f, 0.3f);
            Assert.IsTrue(d.IsVisible(SceneChannel.Sky));

            f.Fill((x, y) => SceneChannel.None);
            d.Observe(f, 0.3f);
            Assert.IsTrue(d.IsVisible(SceneChannel.Sky));
            d.Observe(f, 0.3f);
            Assert.IsFalse(d.IsVisible(SceneChannel.Sky));
        }

        [Test]
        public void SearchingNeverProceedsOnItsOwn()
        {
            Begin(SceneRequirement.Of(SceneChannel.Ground));
            Run(1);
            Assert.IsFalse(flow.ShowAdvice);
            Run(600);
            Assert.AreEqual(SceneGateState.Searching, flow.State);
            Assert.IsTrue(flow.ShowAdvice);
            Assert.IsFalse(flow.CanProceed);
            Assert.AreEqual(0, proceeded);
        }

        [Test]
        public void PassingProceedsOnceAndStopsTheSource()
        {
            Begin(SceneRequirement.Of(SceneChannel.Ground));
            Assert.IsTrue(source.Active);
            source.Shown = SceneChannel.Ground | SceneChannel.ArtificialGround;
            Run(5);
            Assert.AreEqual(1, proceeded);
            Assert.IsTrue(flow.CanProceed);
            Assert.IsFalse(source.Active);
            Assert.AreEqual(SceneChannel.ArtificialGround, flow.Ground);
        }

        [Test]
        public void AnyAndAllCombineChannels()
        {
            var both = SceneChannel.Sky | SceneChannel.Ground;
            var any = new SceneStep(both, SceneMatch.Any);
            var all = new SceneStep(both, SceneMatch.All);
            Assert.IsTrue(any.IsMetBy(SceneChannel.Sky));
            Assert.IsFalse(all.IsMetBy(SceneChannel.Sky));
            Assert.IsTrue(all.IsMetBy(both));
            Assert.IsFalse(any.IsMetBy(SceneChannel.Grass));
        }

        [Test]
        public void StepsMustBeMetInOrder()
        {
            Begin(new SceneRequirement(new SceneStep(SceneChannel.Sky), new SceneStep(SceneChannel.Ground)));
            source.Shown = SceneChannel.Ground;
            Run(2);
            Assert.AreEqual(0, flow.StepIndex);
            source.Shown = SceneChannel.Sky;
            Run(1);
            Assert.AreEqual(1, flow.StepIndex);
            Assert.AreEqual(0, proceeded);
            source.Shown = SceneChannel.Ground;
            Run(1);
            Assert.AreEqual(1, proceeded);
            Assert.AreEqual(SceneChannel.Sky | SceneChannel.Ground, flow.Found);
        }

        [Test]
        public void UnavailableSourceKeepsTheGateShutUntilRetry()
        {
            source.Status = SceneSourceStatus.Unavailable;
            Begin(SceneRequirement.Of(SceneChannel.Ground));
            source.Shown = SceneChannel.Ground;
            Run(5);
            Assert.AreEqual(SceneGateState.Unavailable, flow.State);
            Assert.AreEqual(0, proceeded);
            source.Status = SceneSourceStatus.Running;
            flow.Retry();
            Run(1);
            Assert.AreEqual(1, proceeded);
        }

        [Test]
        public void MissingResultsTimeOutWithoutProceeding()
        {
            source.Status = SceneSourceStatus.Starting;
            flow.StartTimeoutSeconds = 2;
            Begin(SceneRequirement.Of(SceneChannel.Ground));
            Run(1);
            Assert.AreEqual(SceneGateState.Preparing, flow.State);
            Run(2);
            Assert.AreEqual(SceneGateState.Unavailable, flow.State);

            source.Status = SceneSourceStatus.Running;
            flow.StallTimeoutSeconds = 2;
            flow.Retry();
            Run(1);
            source.Status = SceneSourceStatus.Starting;
            Run(3);
            Assert.AreEqual(SceneGateState.Unavailable, flow.State);
            Assert.AreEqual(0, proceeded);
        }

        [Test]
        public void CancelStopsWithoutProceeding()
        {
            Begin(SceneRequirement.Of(SceneChannel.Ground));
            flow.Cancel();
            source.Shown = SceneChannel.Ground;
            Run(2);
            Assert.AreEqual(SceneGateState.Idle, flow.State);
            Assert.IsFalse(source.Active);
            Assert.AreEqual(0, proceeded);
        }

        [Test]
        public void EmptyRequirementProceedsAtOnce()
        {
            Begin(new SceneRequirement());
            Assert.AreEqual(1, proceeded);
            Assert.IsFalse(source.Active);
        }

        [Test]
        public void EveryStepHasGuidance()
        {
            foreach (var c in SceneChannels.All)
            foreach (SceneMatch m in Enum.GetValues(typeof(SceneMatch)))
            foreach (var set in new[] { c, c | SceneChannel.Sky, c | SceneChannel.Ground })
            {
                var s = new SceneStep(set, m);
                Assert.IsNotEmpty(s.GuideText);
                Assert.IsNotEmpty(s.AdviceText);
            }
            Assert.AreEqual("足元", new SceneStep(SceneChannel.Ground, guide: "足元").GuideText);
        }

        [Test]
        public void GuidesSpeakBrieflyAndAdviceInstructs()
        {
            for (var bits = 1; bits <= (int)SceneChannels.Mask; bits++)
            foreach (SceneMatch m in Enum.GetValues(typeof(SceneMatch)))
            {
                var s = new SceneStep((SceneChannel)bits, m);
                StringAssert.DoesNotContain("ください", s.GuideText);
                Assert.IsFalse(s.GuideText.EndsWith("よ") || s.GuideText.EndsWith("ね") || s.GuideText.Contains("！"));
                Assert.LessOrEqual(s.GuideText.Length, 20);
                StringAssert.Contains("ください", s.AdviceText);
            }
            Assert.AreEqual("足元を探せ", new SceneStep(SceneChannel.Ground).GuideText);
        }

        [Test]
        public void AdviceWaitsAboutFifteenSeconds()
        {
            Begin(SceneRequirement.Of(SceneChannel.Ground));
            Run(14);
            Assert.IsFalse(flow.ShowAdvice);
            Run(2);
            Assert.IsTrue(flow.ShowAdvice);
        }

        SceneDay Day(SceneChannel channels = SceneChannel.Ground) => new SceneDay(3, _ => SceneRequirement.Of(channels));

        [Test]
        public void ShootStaysClosedUntilThePlaceIsFound()
        {
            var day = Day();
            day.Search(flow, () => proceeded++);
            Run(60);
            Assert.IsFalse(day.CanShoot);
            Assert.AreEqual(3, day.Day);
            source.Shown = SceneChannel.Ground;
            Run(1);
            Assert.IsTrue(day.CanShoot);
            Assert.AreEqual(1, proceeded);
            Assert.IsFalse(day.GiveUp(flow));
            Assert.AreEqual(3, day.Day);
        }

        [TestCase(SceneSourceStatus.Running)]
        [TestCase(SceneSourceStatus.Starting)]
        [TestCase(SceneSourceStatus.Unavailable)]
        public void GivingUpSkipsToTheNextDayWithoutShooting(SceneSourceStatus status)
        {
            source.Status = status;
            var day = Day();
            day.Search(flow, () => proceeded++);
            Run(1);
            Assert.IsTrue(day.GiveUp(flow));
            Assert.AreEqual(SceneGateState.Abandoned, flow.State);
            Assert.IsFalse(source.Active);
            Assert.AreEqual(4, day.Day);
            Assert.IsTrue(day.WasSkipped(3));
            Assert.IsFalse(day.WasSkipped(4));
            Assert.IsFalse(day.CanShoot);
            Assert.IsFalse(day.GiveUp(flow));

            source.Status = SceneSourceStatus.Running;
            source.Shown = SceneChannel.Ground;
            Run(2);
            Assert.AreEqual(0, proceeded);
            day.Search(flow, () => proceeded++);
            Run(1);
            Assert.AreEqual(1, proceeded);
            Assert.IsTrue(day.CanShoot);
        }

        [Test]
        public void GivingUpForgetsEarlierSteps()
        {
            Begin(new SceneRequirement(new SceneStep(SceneChannel.Sky), new SceneStep(SceneChannel.Ground)));
            source.Shown = SceneChannel.Sky;
            Run(1);
            Assert.AreEqual(SceneChannel.Sky, flow.Found);
            Assert.IsTrue(flow.GiveUp());
            Assert.AreEqual(SceneChannel.None, flow.Found);
            Assert.IsFalse(flow.CanProceed);
        }

        [Test]
        public void EachDayAsksAgain()
        {
            var day = new SceneDay(3, d => d == 4 ? null : SceneRequirement.Of(SceneChannel.Ground));
            day.Unlock();
            day.Next();
            Assert.IsTrue(day.CanShoot);
            day.Next();
            Assert.IsFalse(day.CanShoot);
        }

        [Test]
        public void RequirementsDifferByKaiiAndDay()
        {
            var ground = SceneRequirement.Of(SceneChannel.Ground);
            var grass = SceneRequirement.Of(SceneChannel.Grass);
            var sky = SceneRequirement.Of(SceneChannel.Sky);
            var none = new SceneRequirement();
            var schedule = new SceneSchedule();
            schedule.Set("kamaitachi", 2, sky);
            schedule.Set("kamaitachi", 0, grass);
            schedule.Set("", 5, none);

            Assert.AreSame(sky, schedule.For("kamaitachi", 2, ground));
            Assert.AreSame(grass, schedule.For("kamaitachi", 5, ground));
            Assert.AreSame(none, schedule.For("kappa", 5, ground));
            Assert.AreSame(ground, schedule.For("kappa", 2, ground));

            schedule.Set("kamaitachi", 2, ground);
            Assert.AreEqual(3, schedule.Entries.Count);
            Assert.AreSame(ground, schedule.For("kamaitachi", 2, ground));
        }

        [Test]
        public void OutdoorOnlyRequirementCanGateADay()
        {
            var schedule = new SceneSchedule();
            schedule.Set("kamaitachi", 3, SceneRequirement.Of(SceneChannel.Grass));
            var day = new SceneDay(3, d => schedule.For("kamaitachi", d, SceneRequirement.Of(SceneChannel.Ground)));
            day.Search(flow, () => proceeded++);
            source.Shown = SceneChannel.Ground | SceneChannel.ArtificialGround;
            Run(5);
            Assert.IsFalse(day.CanShoot);
            source.Shown = SceneChannel.Grass;
            Run(1);
            Assert.IsTrue(day.CanShoot);
        }
    }
}
