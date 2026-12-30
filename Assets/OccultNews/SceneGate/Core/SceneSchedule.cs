using System;
using System.Collections.Generic;

namespace OccultNews.SceneGate
{
    /// <summary>The requirement for one kaii, either on every day or on one day.</summary>
    [Serializable]
    public sealed class SceneScheduleEntry
    {
        /// <summary>Which kaii this applies to. Empty applies to every kaii.</summary>
        public string Kaii = "";
        /// <summary>Day counted from 1. Zero applies to every day.</summary>
        public int Day;
        /// <summary>An empty requirement lets the day start without searching.</summary>
        public SceneRequirement Requirement = SceneRequirement.Of(SceneChannel.Ground);

        public SceneScheduleEntry() { }

        public SceneScheduleEntry(string kaii, int day, SceneRequirement requirement)
        {
            Kaii = kaii ?? "";
            Day = day;
            Requirement = requirement;
        }

        /// <summary>-1 when the entry does not apply; otherwise higher is more specific.</summary>
        internal int Rank(string kaii, int day)
        {
            var anyKaii = string.IsNullOrEmpty(Kaii);
            if (!anyKaii && Kaii != kaii) return -1;
            if (Day > 0 && Day != day) return -1;
            return (anyKaii ? 0 : 2) + (Day > 0 ? 1 : 0);
        }
    }

    /// <summary>Requirements per kaii and per day. Nothing here limits which channels may be required.</summary>
    [Serializable]
    public sealed class SceneSchedule
    {
        public List<SceneScheduleEntry> Entries = new List<SceneScheduleEntry>();

        /// <summary>The most specific entry wins: kaii and day, kaii, day, then everything. Later entries win ties.</summary>
        public SceneRequirement For(string kaii, int day, SceneRequirement fallback)
        {
            var best = -1;
            var found = fallback;
            if (Entries == null) return found;
            foreach (var e in Entries)
            {
                if (e == null) continue;
                var rank = e.Rank(kaii, day);
                if (rank < 0 || rank < best) continue;
                best = rank;
                found = e.Requirement;
            }
            return found;
        }

        public void Set(string kaii, int day, SceneRequirement requirement)
        {
            if (Entries == null) Entries = new List<SceneScheduleEntry>();
            kaii = kaii ?? "";
            day = Math.Max(0, day);
            Entries.RemoveAll(e => e != null && (e.Kaii ?? "") == kaii && Math.Max(0, e.Day) == day);
            Entries.Add(new SceneScheduleEntry(kaii, day, requirement));
        }
    }

    /// <summary>
    /// Whether today's shoot is open. Giving up the search closes the day without a record
    /// and moves on to the next one.
    /// </summary>
    public sealed class SceneDay
    {
        readonly Func<int, SceneRequirement> requirementFor;
        readonly HashSet<int> skipped = new HashSet<int>();

        /// <summary>Counted from 1.</summary>
        public int Day { get; private set; }
        public bool Found { get; private set; }
        public SceneRequirement Requirement => requirementFor(Day);

        public bool CanShoot
        {
            get
            {
                var r = Requirement;
                return Found || r == null || r.IsEmpty;
            }
        }

        public SceneDay(int day, Func<int, SceneRequirement> requirementFor)
        {
            this.requirementFor = requirementFor ?? throw new ArgumentNullException(nameof(requirementFor));
            Day = Math.Max(1, day);
        }

        public bool WasSkipped(int day) => skipped.Contains(day);
        public bool AnySkipped => skipped.Count > 0;

        /// <summary>Looks for today's place. <paramref name="shoot"/> runs only once it has been found.</summary>
        public void Search(SceneGateFlow flow, Action shoot)
        {
            var day = Day;
            flow.Begin(Requirement, () =>
            {
                if (day != Day) return;
                Found = true;
                shoot?.Invoke();
            });
        }

        /// <summary>Gives up today's search. False when there is nothing to give up.</summary>
        public bool GiveUp(SceneGateFlow flow)
        {
            if (CanShoot || !flow.GiveUp()) return false;
            skipped.Add(Day);
            Next();
            return true;
        }

        public void Next()
        {
            Day++;
            Found = false;
        }

        /// <summary>Opens today without searching, for previews of the field.</summary>
        public void Unlock() => Found = true;

        /// <summary>Call when today's requirement was replaced.</summary>
        public void Forget() => Found = false;
    }
}
