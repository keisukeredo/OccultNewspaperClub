using NUnit.Framework;
using OccultNews.Adapters;
using OccultNews.Application;
using OccultNews.SceneGate;

namespace OccultNews.Tests
{
    public class NotebookSessionTests
    {
        FakeGate gate;
        NotebookSession session;

        [SetUp]
        public void SetUp()
        {
            gate = new FakeGate();
            session = new NotebookSession(new MemoryNotebookStore(), gate, new PlaceSettings());
            session.StartDay();
        }

        [Test]
        public void EnterFieldStartsSearchUntilGroundIsFound()
        {
            session.OpenBook();
            Assert.IsFalse(session.TryEnterField());
            var opened = 0;
            session.BeginSearch(() => { opened++; session.OpenField(); });
            Assert.AreEqual(NotebookScreen.Search, session.State.Screen);
            gate.Run(1);
            Assert.AreEqual(0, opened);
            Assert.AreEqual(NotebookScreen.Search, session.State.Screen);
            gate.Source.Shown = SceneChannel.Ground;
            gate.Run(1);
            Assert.AreEqual(1, opened);
            Assert.AreEqual(NotebookScreen.Field, session.State.Screen);
        }

        [Test]
        public void GivingUpTheSearchOpensTheNextDay()
        {
            session.OpenBook();
            session.BeginSearch(session.OpenField);
            gate.Run(0.2f);
            Assert.IsTrue(session.GiveUpSearch());
            Assert.AreEqual(4, session.State.Day.Day);
            Assert.IsTrue(session.State.Day.WasSkipped(3));
        }

        [Test]
        public void PhotoOfTheTraceOpensThePasteScreen()
        {
            session.State.Day.Unlock();
            session.OpenField();
            session.ApplyLook(0, 0.92f);
            Assert.IsTrue(session.CanShoot());
            session.BeginShot();
            Assert.AreEqual(ShotKind.Trace, session.CompleteShot());
            Assert.AreEqual(NotebookScreen.Paste, session.State.Screen);
            Assert.IsTrue(session.State.ShotTrace);
        }

        [Test]
        public void PrintingAnIssueOpensThePrintedPage()
        {
            session.PrintIssue();
            Assert.IsTrue(session.State.Printed);
            Assert.IsFalse(session.State.FrontIsScoop);
            Assert.AreEqual(NotebookScreen.Issue, session.State.Screen);
            Assert.AreEqual("print", session.State.IssueFrom);
        }

        sealed class FakeGate : IPlaceGate
        {
            public SimulatedSceneSource Source { get; } = new SimulatedSceneSource();
            public SceneGateFlow Flow { get; }
            public SimulatedSceneSource Simulation => Source;
            public bool Paused { get; set; }

            public FakeGate()
            {
                Flow = new SceneGateFlow(Source, new SceneDetector(0.1f, 0.5f, 0.5f), 10, 10);
            }

            public void ClearSimulation() => Source.Shown = SceneChannel.None;
            public void Cancel() => Flow.Cancel();

            public void Run(float seconds)
            {
                for (var t = 0f; t < seconds; t += 0.1f) Flow.Tick(0.1f);
            }
        }
    }
}
