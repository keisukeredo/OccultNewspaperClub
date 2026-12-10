using System.Collections.Generic;

namespace OccultNews
{
    public enum NotebookScreen
    {
        Cover,
        Today,
        Thin,
        Paste,
        Scoop,
        After,
        Blank,
        Week,
        Sunday,
        Extra,
        Issue,
        Shelf,
        Field
    }

    public sealed class PageNote
    {
        public string Title;
        public string Photo;
        public string Pencil;
        public string Ink;
        public bool Scrap;
    }

    public sealed class NotebookState
    {
        public const string Provisional = "四本指の通行人、わが家を横断";

        public NotebookScreen Screen = NotebookScreen.Cover;
        public bool Printed;
        public bool FrontIsScoop;
        public string Headline = Provisional;
        public string ScoopHeadline = "";
        public string Pencil = "";
        public bool ShotTrace;
        public bool HasScrap;
        public bool Saved;
        public bool DayClosed;
        public bool FreeLeft = true;
        public bool Thin;
        public bool Hinted;
        public bool Focused;
        public bool FreeRoam;
        public int Page = 2;
        public float LookX;
        public float LookY = 0.16f;
        public string ShelfEntry = "cover";
        public string IssueFrom = "print";
        public bool Sunday;
        public bool Rare = true;
        public int Lead;
        public string PageTitle = "水曜・3日目";
        public bool Editing;
        public bool Taking;

        public static NotebookState Fresh()
        {
            return new NotebookState();
        }

        public List<PageNote> PastPages()
        {
            var pages = new List<PageNote>
            {
                new PageNote
                {
                    Title = "月曜・1日目",
                    Photo = "玄関の足跡",
                    Pencil = "指は四本。三つ、湿っている",
                    Ink = "近い"
                },
                new PageNote
                {
                    Title = "火曜・2日目",
                    Photo = "壁際までの足跡",
                    Pencil = "同じ歩幅のまま、壁際まで続いていた",
                    Ink = "近い",
                    Scrap = true
                }
            };
            if (Thin)
            {
                pages.Add(new PageNote
                {
                    Title = "水曜・3日目",
                    Photo = "玄関の足跡",
                    Pencil = "指は四本。水がまだ乾いていない",
                    Ink = "近い。ページに残して"
                });
            }
            return pages;
        }

        public int TodayIndex()
        {
            return Thin ? 3 : 2;
        }

        public NotebookScreen TodayScreen()
        {
            if (Saved || HasScrap) return NotebookScreen.After;
            if (DayClosed) return NotebookScreen.Blank;
            if (Thin) return NotebookScreen.Thin;
            return NotebookScreen.Today;
        }

        public string VisualId()
        {
            if (Screen == NotebookScreen.Field)
            {
                if (FreeRoam) return "fieldFree";
                if (Focused) return "focus";
                if (Hinted) return "fieldHint";
                return "field";
            }
            switch (Screen)
            {
                case NotebookScreen.Cover: return "cover";
                case NotebookScreen.Today: return "today";
                case NotebookScreen.Thin: return "thin";
                case NotebookScreen.Paste: return "paste";
                case NotebookScreen.Scoop: return "scoop";
                case NotebookScreen.After: return "after";
                case NotebookScreen.Blank: return "blank";
                case NotebookScreen.Week: return "week";
                case NotebookScreen.Sunday: return "sunday";
                case NotebookScreen.Extra: return "extra";
                case NotebookScreen.Issue: return "issue";
                case NotebookScreen.Shelf: return "shelf";
                default: return "cover";
            }
        }

        public bool Replaced()
        {
            var headline = (Headline ?? "").Trim();
            return headline.Length > 0 && headline != Provisional;
        }

        public string PrintedHeadline()
        {
            var headline = (Headline ?? "").Trim();
            return headline.Length == 0 ? Provisional : headline;
        }

        public string SerialLabel()
        {
            return PageTitle != null && PageTitle.StartsWith("火曜") ? "壁際までの足跡" : "玄関の足跡";
        }

        public string CoverWeekday()
        {
            if (Printed || Sunday) return "日曜";
            if (Thin) return "木曜";
            return "水曜";
        }

        public bool TraceInFrame()
        {
            return LookY > 0.55f && UnityEngine.Mathf.Abs(LookX) < 0.42f;
        }

        public bool FigureInFrame()
        {
            return LookX > 0.42f;
        }

        public void ShowSample(string id)
        {
            var fresh = Fresh();
            fresh.Screen = ScreenFor(id);
            CopyFrom(fresh);
            Screen = ScreenFor(id);
            if (id == "today") Page = 2;
            if (id == "thin")
            {
                Thin = true;
                Page = 3;
                PageTitle = "木曜・4日目";
            }
            if (id == "blank")
            {
                Thin = true;
                Page = 3;
                PageTitle = "木曜・4日目";
                Pencil = "異常なし。窓だけ冷たい";
                DayClosed = true;
                FreeLeft = false;
            }
            if (id == "field") FreeRoam = false;
            if (id == "fieldHint")
            {
                Screen = NotebookScreen.Field;
                Hinted = true;
            }
            if (id == "focus")
            {
                Screen = NotebookScreen.Field;
                Hinted = true;
                Focused = true;
                LookY = 0.92f;
            }
            if (id == "fieldFree")
            {
                Screen = NotebookScreen.Field;
                FreeRoam = true;
                LookX = 0.28f;
                Saved = true;
                ShotTrace = true;
                Pencil = "指は四本。水がまだ乾いていない";
            }
            if (id == "paste")
            {
                ShotTrace = true;
                Pencil = "指は四本。水がまだ乾いていない";
            }
            if (id == "scoop")
            {
                PageTitle = "火曜・2日目";
                ShotTrace = true;
                HasScrap = true;
                Pencil = "同じ歩幅のまま、壁際まで続いていた";
            }
            if (id == "after")
            {
                Saved = true;
                ShotTrace = true;
                Pencil = "指は四本。水がまだ乾いていない";
                FreeLeft = true;
            }
            if (id == "week") Page = 1;
            if (id == "sunday" || id == "extra")
            {
                Sunday = true;
                HasScrap = true;
                Rare = true;
            }
            if (id == "issue")
            {
                Printed = true;
                HasScrap = true;
                Headline = "指が四本の足跡が、玄関から外まで続いていた";
                IssueFrom = "print";
                Lead = 2;
                Sunday = true;
            }
            if (id == "shelf")
            {
                Printed = true;
                HasScrap = true;
                Headline = "指が四本の足跡が、玄関から外まで続いていた";
                ShelfEntry = "cover";
                PageTitle = "第2週";
                Sunday = true;
            }
        }

        void CopyFrom(NotebookState other)
        {
            Screen = other.Screen;
            Printed = other.Printed;
            FrontIsScoop = other.FrontIsScoop;
            Headline = other.Headline;
            ScoopHeadline = other.ScoopHeadline;
            Pencil = other.Pencil;
            ShotTrace = other.ShotTrace;
            HasScrap = other.HasScrap;
            Saved = other.Saved;
            DayClosed = other.DayClosed;
            FreeLeft = other.FreeLeft;
            Thin = other.Thin;
            Hinted = other.Hinted;
            Focused = other.Focused;
            FreeRoam = other.FreeRoam;
            Page = other.Page;
            LookX = other.LookX;
            LookY = other.LookY;
            ShelfEntry = other.ShelfEntry;
            IssueFrom = other.IssueFrom;
            Sunday = other.Sunday;
            Rare = other.Rare;
            Lead = other.Lead;
            PageTitle = other.PageTitle;
            Editing = other.Editing;
            Taking = other.Taking;
        }

        static NotebookScreen ScreenFor(string id)
        {
            switch (id)
            {
                case "today": return NotebookScreen.Today;
                case "thin": return NotebookScreen.Thin;
                case "paste": return NotebookScreen.Paste;
                case "scoop": return NotebookScreen.Scoop;
                case "after": return NotebookScreen.After;
                case "blank": return NotebookScreen.Blank;
                case "week": return NotebookScreen.Week;
                case "sunday": return NotebookScreen.Sunday;
                case "extra": return NotebookScreen.Extra;
                case "issue": return NotebookScreen.Issue;
                case "shelf": return NotebookScreen.Shelf;
                case "field":
                case "fieldHint":
                case "focus":
                case "fieldFree":
                    return NotebookScreen.Field;
                default:
                    return NotebookScreen.Cover;
            }
        }
    }
}
