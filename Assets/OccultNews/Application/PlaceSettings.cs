using OccultNews.SceneGate;

namespace OccultNews.Application
{
    /// <summary>Inspector values that decide whether and how a day asks for a place.</summary>
    public sealed class PlaceSettings
    {
        public bool RequirePlace = true;
        public string KaiiId = "betobeto-san";
        public SceneSchedule Schedule = new SceneSchedule();
        public SceneRequirement Fallback = SceneRequirement.Of(SceneChannel.Ground);
        public float MinCoverage = 0.1f;
        public float HoldSeconds = 0.6f;

        public SceneRequirement For(int day)
        {
            if (!RequirePlace || day == NotebookState.ThinDay) return null;
            return Schedule.For(KaiiId, day, Fallback);
        }
    }
}
