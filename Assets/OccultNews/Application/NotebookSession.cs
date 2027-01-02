using System;
using OccultNews.SceneGate;

namespace OccultNews.Application
{
    public enum ShotKind
    {
        Trace,
        Floor,
        Figure,
        TraceAndFigure
    }

    /// <summary>
    /// Use cases for the notebook. Screens and wording stay with the view;
    /// this decides what may happen and writes the notebook through the store.
    /// </summary>
    public sealed class NotebookSession
    {
        readonly INotebookStore store;
        readonly IPlaceGate gate;
        readonly PlaceSettings place;

        public NotebookState State { get; private set; }

        public NotebookSession(INotebookStore store, IPlaceGate gate, PlaceSettings place)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.gate = gate ?? throw new ArgumentNullException(nameof(gate));
            this.place = place ?? throw new ArgumentNullException(nameof(place));
            State = store.Load() ?? NotebookState.Fresh();
        }

        public SceneRequirement RequirementOn(int day) => place.For(day);

        public void StartDay()
        {
            State.StartDay(State.Day.Day, RequirementOn);
            if (State.Screen == NotebookScreen.Field || State.Saved || State.HasScrap) State.Day.Unlock();
            Persist();
        }

        public void ShowSample(string id)
        {
            gate.Cancel();
            State.ShowSample(id);
            StartDay();
        }

        public void OpenBook()
        {
            if (State.Printed)
            {
                State.Reading = -1;
                State.Screen = NotebookScreen.Issue;
                State.IssueFrom = "print";
            }
            else if (State.Sunday)
            {
                State.Screen = NotebookScreen.Sunday;
                State.PageTitle = "日曜";
            }
            else
            {
                State.Page = State.TodayIndex();
                State.Screen = State.TodayScreen();
            }
            Persist();
        }

        public void CloseBook()
        {
            State.Screen = NotebookScreen.Cover;
            Persist();
        }

        /// <summary>True when the field can open. False when today's place still has to be found.</summary>
        public bool TryEnterField()
        {
            if (!State.Day.CanShoot) return false;
            OpenField();
            return true;
        }

        public void OpenField()
        {
            State.FreeRoam = false;
            State.Screen = NotebookScreen.Field;
            State.LookX = 0;
            State.LookY = 0.16f;
            State.Focused = false;
            State.Hinted = false;
            Persist();
        }

        public void BeginSearch(Action onFound)
        {
            gate.ClearSimulation();
            State.Screen = NotebookScreen.Search;
            State.Day.Search(gate.Flow, onFound);
            Persist();
        }

        public void EnterFree()
        {
            State.FreeRoam = true;
            State.Screen = NotebookScreen.Field;
            State.LookX = 0.22f;
            State.LookY = 0.16f;
            State.Focused = false;
            State.Hinted = false;
            Persist();
        }

        public void ReturnFromFree()
        {
            State.Screen = NotebookScreen.After;
            Persist();
        }

        public bool GiveUpSearch()
        {
            if (!State.GiveUpSearch(gate.Flow)) return false;
            Persist();
            return true;
        }

        public void SetPencil(string value)
        {
            State.Pencil = value;
            Persist();
        }

        public void SaveLine()
        {
            State.Saved = true;
            if (State.Thin)
            {
                State.DayClosed = true;
                State.FreeLeft = false;
            }
            State.Screen = NotebookScreen.After;
            Persist();
        }

        public void FinishDay(string caption)
        {
            State.FinishDay(caption);
            Persist();
        }

        public void ClosePage()
        {
            if (State.DaysAdvance)
            {
                FinishDay(State.HasPhoto() ? State.SerialLabel() : "床だけ");
                return;
            }
            State.DayClosed = true;
            State.FreeLeft = false;
            State.Screen = NotebookScreen.Cover;
            Persist();
        }

        public void EndDay()
        {
            if (!State.Saved && !State.HasScrap)
            {
                State.FreeLeft = false;
                State.Screen = NotebookScreen.Blank;
                Persist();
                return;
            }
            State.DayClosed = true;
            State.FreeLeft = false;
            State.Screen = NotebookScreen.After;
            Persist();
        }

        public bool CanShoot()
        {
            return !State.Taking && State.Screen == NotebookScreen.Field && State.Day.CanShoot;
        }

        public void BeginShot()
        {
            State.Taking = true;
            Persist();
        }

        public ShotKind CompleteShot()
        {
            State.Taking = false;
            var figure = (State.FreeRoam || State.Thin) && State.FigureInFrame();
            var trace = !State.FreeRoam && !State.Thin && (State.Focused || State.TraceInFrame());
            ShotKind kind;
            if (figure && trace)
            {
                State.ShotTrace = true;
                State.HasScrap = true;
                State.Screen = NotebookScreen.Scoop;
                kind = ShotKind.TraceAndFigure;
            }
            else if (figure)
            {
                State.HasScrap = true;
                State.Screen = NotebookScreen.Scoop;
                kind = ShotKind.Figure;
            }
            else
            {
                State.ShotTrace = trace;
                State.ShotFloor = !trace;
                State.Screen = NotebookScreen.Paste;
                kind = trace ? ShotKind.Trace : ShotKind.Floor;
            }
            Persist();
            return kind;
        }

        public void ApplyLook(float lookX, float lookY)
        {
            State.LookX = lookX;
            State.LookY = lookY;
            var focus = !State.FreeRoam && !State.Thin && State.TraceInFrame();
            State.Focused = focus;
            if (focus) State.Hinted = true;
            Persist();
        }

        public void RevealHint()
        {
            if (State.FreeRoam || State.Thin) return;
            State.Hinted = true;
            Persist();
        }

        public void SetHeadline(string value)
        {
            State.Headline = value;
            Persist();
        }

        public void SetScoopHeadline(string value)
        {
            State.ScoopHeadline = value;
            Persist();
        }

        public void ToggleRewrite()
        {
            State.Editing = !State.Editing;
            Persist();
        }

        public void SelectLead(int index)
        {
            State.Lead = index;
            Persist();
        }

        public void OpenExtra()
        {
            if (!State.Rare) return;
            State.Screen = NotebookScreen.Extra;
            Persist();
        }

        public void CancelExtra()
        {
            State.Screen = NotebookScreen.Sunday;
            Persist();
        }

        public void PrintIssue()
        {
            State.Editing = false;
            State.Printed = true;
            State.FrontIsScoop = false;
            State.Reading = -1;
            State.IssueFrom = "print";
            State.Sunday = true;
            State.Screen = NotebookScreen.Issue;
            Persist();
        }

        public void PrintExtra()
        {
            State.Printed = true;
            State.FrontIsScoop = true;
            State.Reading = -1;
            State.IssueFrom = "print";
            State.Sunday = true;
            State.Screen = NotebookScreen.Issue;
            Persist();
        }

        public void OpenShelf()
        {
            var from = State.Screen;
            if (from == NotebookScreen.Cover || from == NotebookScreen.Sunday)
                State.ShelfEntry = from == NotebookScreen.Cover ? "cover" : "sunday";
            else if (from == NotebookScreen.Issue && !(State.IssueFrom == "shelf" && (State.ShelfEntry == "cover" || State.ShelfEntry == "sunday")))
                State.ShelfEntry = "issue";
            State.Screen = NotebookScreen.Shelf;
            Persist();
        }

        public void OpenShelfIssue(int reading, bool latest)
        {
            State.Reading = latest ? -1 : reading;
            State.IssueFrom = "shelf";
            State.Screen = NotebookScreen.Issue;
            Persist();
        }

        public void LeaveShelf()
        {
            State.Screen = State.ShelfEntry == "issue" ? NotebookScreen.Issue :
                State.ShelfEntry == "sunday" ? NotebookScreen.Sunday : NotebookScreen.Cover;
            Persist();
        }

        public void ReturnToCover()
        {
            State.Screen = NotebookScreen.Cover;
            Persist();
        }

        public bool OlderPage()
        {
            if (!CanFlip() || State.Page <= 0) return false;
            State.Page -= 1;
            State.Screen = NotebookScreen.Week;
            Persist();
            return true;
        }

        public void NewerPage()
        {
            if (State.Screen != NotebookScreen.Week) return;
            State.Page += 1;
            if (State.Page >= State.TodayIndex())
            {
                State.Page = State.TodayIndex();
                State.Screen = State.TodayScreen();
            }
            Persist();
        }

        public bool CanFlip()
        {
            return State.Screen == NotebookScreen.Today || State.Screen == NotebookScreen.Thin ||
                   State.Screen == NotebookScreen.After || State.Screen == NotebookScreen.Blank ||
                   State.Screen == NotebookScreen.Week;
        }

        public string EntryCaption => State.ShotTrace ? State.SerialLabel() : "床だけ";

        void Persist() => store.Save(State);
    }
}
