using System;

namespace OccultNews.SceneGate
{
    /// <summary>
    /// Decides which channels are on screen. A channel counts once it covers enough of the screen
    /// for a while, and stops counting only after it has been gone for a while, so noise does not flicker.
    /// </summary>
    public sealed class SceneDetector
    {
        readonly float[] held = new float[SceneChannels.Count];
        readonly float[] lost = new float[SceneChannels.Count];

        public float MinCoverage { get; }
        public float HoldSeconds { get; }
        public float ReleaseSeconds { get; }
        public SceneChannel Visible { get; private set; }
        public SceneFrame Latest { get; private set; }

        public event Action<SceneChannel> Changed;

        public SceneDetector(float minCoverage = 0.1f, float holdSeconds = 0.6f, float releaseSeconds = 0.6f)
        {
            if (!(minCoverage > 0 && minCoverage <= 1)) throw new ArgumentOutOfRangeException(nameof(minCoverage));
            MinCoverage = minCoverage;
            HoldSeconds = Math.Max(0, holdSeconds);
            ReleaseSeconds = Math.Max(0, releaseSeconds);
        }

        public bool IsVisible(SceneChannel channel) => channel != SceneChannel.None && (Visible & channel) == channel;

        /// <summary>0..1 progress toward counting the channel as visible.</summary>
        public float Progress(SceneChannel channel)
        {
            var i = SceneChannels.IndexOf(channel);
            if (i < 0) return 0;
            if (IsVisible(channel)) return 1;
            return HoldSeconds <= 0 ? 0 : Math.Min(1, held[i] / HoldSeconds);
        }

        public void Observe(SceneFrame frame, float deltaSeconds)
        {
            Latest = frame;
            var next = Visible;
            for (var i = 0; i < SceneChannels.Count; i++)
            {
                var c = SceneChannels.All[i];
                var enough = frame.Coverage(c) >= MinCoverage;
                if ((next & c) == 0)
                {
                    held[i] = enough ? held[i] + deltaSeconds : 0;
                    if (enough && held[i] >= HoldSeconds)
                    {
                        next |= c;
                        held[i] = lost[i] = 0;
                    }
                }
                else
                {
                    lost[i] = enough ? 0 : lost[i] + deltaSeconds;
                    if (!enough && lost[i] >= ReleaseSeconds)
                    {
                        next &= ~c;
                        held[i] = lost[i] = 0;
                    }
                }
            }
            Set(next);
        }

        public void Reset()
        {
            Array.Clear(held, 0, held.Length);
            Array.Clear(lost, 0, lost.Length);
            Latest = null;
            Set(SceneChannel.None);
        }

        void Set(SceneChannel next)
        {
            if (next == Visible) return;
            Visible = next;
            Changed?.Invoke(next);
        }
    }
}
