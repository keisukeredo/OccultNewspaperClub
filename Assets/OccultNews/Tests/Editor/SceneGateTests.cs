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
    }
}
