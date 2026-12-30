using System;
using System.Collections.Generic;
using System.Linq;

namespace OccultNews.SceneGate
{
    public enum SceneGateState
    {
        Idle,
        /// <summary>Waiting for the first segmentation result.</summary>
        Preparing,
        Searching,
        /// <summary>No results are coming. The gate stays shut; the player can retry or give up.</summary>
        Unavailable,
        Passed,
        /// <summary>The player stopped looking. The gate never opened.</summary>
        Abandoned
    }

    public enum SceneSourceStatus
    {
        Starting,
        Running,
        Unavailable
    }

    public interface ISceneSource
    {
        SceneSourceStatus Status { get; }
        void Begin();
        void End();
        /// <summary>True when a result newer than the last one is available.</summary>
        bool TryRead(SceneFrame into);
    }

    /// <summary>Holds the shoot until every step of a requirement has been found. Nothing else opens it.</summary>
    public sealed class SceneGateFlow
    {
        readonly ISceneSource source;
        readonly SceneFrame frame;
        List<SceneStep> steps = new List<SceneStep>();
        Action proceed;
        float sinceFrame;
        float sinceRead;

        public SceneDetector Detector { get; }
        public SceneGateState State { get; private set; }
        public int StepIndex { get; private set; }
        public int StepCount => steps.Count;
        public SceneStep Current => StepIndex < steps.Count ? steps[StepIndex] : null;
        /// <summary>Channels that satisfied the steps so far.</summary>
        public SceneChannel Found { get; private set; }
        /// <summary>The most specific ground seen when the last step was passed.</summary>
        public SceneChannel Ground { get; private set; }
        public float SearchSeconds { get; private set; }
        public float AdviceAfterSeconds { get; set; } = 15f;
        /// <summary>The first run downloads the model, so allow a long start.</summary>
        public float StartTimeoutSeconds { get; set; } = 45f;
        public float StallTimeoutSeconds { get; set; } = 10f;

        public bool CanProceed => State == SceneGateState.Passed;
        public bool ShowAdvice => State == SceneGateState.Searching && SearchSeconds >= AdviceAfterSeconds;

        public event Action<SceneGateState> StateChanged;
        public event Action<int> StepPassed;

        public SceneGateFlow(ISceneSource source, SceneDetector detector = null, int columns = 24, int rows = 40)
        {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
            Detector = detector ?? new SceneDetector();
            frame = new SceneFrame(columns, rows);
        }

        /// <summary>Starts looking. <paramref name="onPassed"/> runs once, only after every step is met.</summary>
        public void Begin(SceneRequirement requirement, Action onPassed)
        {
            Cancel();
            steps = requirement == null ? new List<SceneStep>() : requirement.ActiveSteps.ToList();
            StepIndex = 0;
            Found = Ground = SceneChannel.None;
            proceed = onPassed;
            if (steps.Count == 0)
            {
                Pass();
                return;
            }
            Start();
        }

        public void Retry()
        {
            if (State != SceneGateState.Unavailable) return;
            source.End();
            Start();
        }

        /// <summary>Ends an open search without proceeding. False when no search is open.</summary>
        public bool GiveUp()
        {
            if (!IsOpen) return false;
            source.End();
            proceed = null;
            Found = Ground = SceneChannel.None;
            Detector.Reset();
            Set(SceneGateState.Abandoned);
            return true;
        }

        /// <summary>Drops the search without proceeding or giving up.</summary>
        public void Cancel()
        {
            if (IsOpen) source.End();
            proceed = null;
            Detector.Reset();
            Set(SceneGateState.Idle);
        }

        bool IsOpen => State == SceneGateState.Preparing || State == SceneGateState.Searching ||
                       State == SceneGateState.Unavailable;

        /// <summary>0..1 toward meeting the current step.</summary>
        public float Progress
        {
            get
            {
                if (State == SceneGateState.Passed) return 1;
                if (State != SceneGateState.Searching || Current == null) return 0;
                var each = SceneChannels.Each(Current.Wanted).Select(Detector.Progress);
                return Current.Match == SceneMatch.All ? each.Min() : each.Max();
            }
        }

        public void Tick(float deltaSeconds)
        {
            if (State != SceneGateState.Preparing && State != SceneGateState.Searching) return;
            if (source.Status == SceneSourceStatus.Unavailable)
            {
                Fail();
                return;
            }
            sinceFrame += deltaSeconds;
            sinceRead += deltaSeconds;
            if (State == SceneGateState.Searching) SearchSeconds += deltaSeconds;

            if (source.Status == SceneSourceStatus.Running && source.TryRead(frame))
            {
                // The first result starts the clock; a long gap must not count as holding still.
                var held = State == SceneGateState.Searching ? Math.Min(sinceRead, 0.5f) : 0;
                sinceFrame = sinceRead = 0;
                Set(SceneGateState.Searching);
                Detector.Observe(frame, held);
                Advance();
                return;
            }
            if (sinceFrame >= (State == SceneGateState.Preparing ? StartTimeoutSeconds : StallTimeoutSeconds)) Fail();
        }

        void Start()
        {
            Detector.Reset();
            sinceFrame = sinceRead = SearchSeconds = 0;
            source.Begin();
            if (source.Status == SceneSourceStatus.Unavailable) Fail();
            else Set(SceneGateState.Preparing);
        }

        void Advance()
        {
            if (State != SceneGateState.Searching || !Current.IsMetBy(Detector.Visible)) return;
            Found |= Detector.Visible & Current.Wanted;
            var done = StepIndex++;
            SearchSeconds = 0;
            StepPassed?.Invoke(done);
            if (State == SceneGateState.Searching && StepIndex >= steps.Count)
            {
                Ground = frame.DominantGround();
                source.End();
                Pass();
            }
        }

        void Pass()
        {
            var next = proceed;
            proceed = null;
            Set(SceneGateState.Passed);
            next?.Invoke();
        }

        void Fail()
        {
            Detector.Reset();
            Set(SceneGateState.Unavailable);
        }

        void Set(SceneGateState next)
        {
            if (next == State) return;
            State = next;
            StateChanged?.Invoke(next);
        }
    }

    /// <summary>Stand-in source for the editor, desktop builds and tests.</summary>
    public sealed class SimulatedSceneSource : ISceneSource
    {
        public SceneSourceStatus Status { get; set; } = SceneSourceStatus.Running;
        public SceneChannel Shown { get; set; }
        public bool Active { get; private set; }

        public void Begin() => Active = true;
        public void End() => Active = false;

        public bool TryRead(SceneFrame into)
        {
            if (!Active) return false;
            var shown = Shown;
            into.Fill((x, y) => shown);
            return true;
        }
    }
}
