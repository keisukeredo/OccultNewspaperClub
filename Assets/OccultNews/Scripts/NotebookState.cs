using System;
using System.Collections.Generic;
using OccultNews.SceneGate;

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
        Field,
        Search
    }

    public sealed class BackIssue
    {
        public string Number;
        public string Span;
        public string Headline;
        public string Photo;
        public string Body;
        public string Brief;
    }

    public sealed class PageNote
    {
        public string Title;
        public string Photo;
        public string Pencil;
        public string Ink;
        public bool Scrap;
        public bool Blank;
    }

    public sealed class NotebookState
    {
        public static readonly BackIssue[] Archive =
        {
            new BackIssue
            {
                Number = "第2号",
                Span = "先週",
                Headline = "窓の下だけが、朝まで乾かなかった",
                Photo = "窓際の足跡",
                Body = "月曜、窓の下が湿っている。火曜、足跡は窓枠で止まった。水曜は痕跡なし。土曜、指はやはり四本。",
                Brief = "棚の奥に、人の形。関係は不明。"
            },
            new BackIssue
            {
                Number = "第1号",
                Span = "先々週",
                Headline = "四本指の足跡、最後は外へ",
                Photo = "玄関の足跡",
                Body = "月曜、玄関に足跡。火曜は同じ歩幅。木曜は痕跡なし。金曜、向きが外へ変わった。",
                Brief = "本棚の人型。関係は不明。"
            }
        };

        static readonly string[] Weekdays = { "月曜", "火曜", "水曜", "木曜", "金曜", "土曜" };
        public const int ThinDay = 4;
        public const int SundayIndex = 7;

        public const string Provisional = "四本指の通行人、わが家に現れる";

        public NotebookScreen Screen = NotebookScreen.Cover;
        public bool Printed;
        public bool FrontIsScoop;
        public string Headline = Provisional;
        public string ScoopHeadline = "";
        public string Pencil = "";
        public bool ShotTrace;
        public bool ShotFloor;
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
        public int Reading = -1;
        public bool Sunday;
        public bool Rare = true;
        public int Lead;
        public string PageTitle = "水曜・3日目";
        public bool Editing;
        public bool Taking;
        public SceneDay Day = new SceneDay(3, _ => null);
        /// <summary>Pages of the days played through after a search was given up.</summary>
        public List<PageNote> Played = new List<PageNote>();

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
                    Pencil = "湿った足跡が三つ。指は四本",
                    Ink = "近い"
                },
                new PageNote
                {
                    Title = "火曜・2日目",
                    Photo = "壁際の足跡",
                    Pencil = "同じ歩幅のまま、壁際まで続いていた",
                    Ink = "近い",
                    Scrap = true
                }
            };
            if (Played.Count > 0)
            {
                pages.AddRange(Played);
            }
            else if (Thin)
            {
                pages.Add(new PageNote
                {
                    Title = "水曜・3日目",
                    Photo = "玄関の足跡",
                    Pencil = "指は四本。水がまだ乾いていない",
                    Ink = "近い"
                });
            }
            return pages;
        }

        public int TodayIndex()
        {
            return Day.Day - 1;
        }

        public static string TitleFor(int day) => Weekdays[day - 1] + "・" + day + "日目";

        public void StartDay(int day, Func<int, SceneRequirement> requirementFor)
        {
            Day = new SceneDay(day, requirementFor);
        }

        /// <summary>Gives up today's search. The day keeps no record and the next day opens.</summary>
        public bool GiveUpSearch(SceneGateFlow flow)
        {
            var title = TitleFor(Day.Day);
            if (!Day.GiveUp(flow)) return false;
            Played.Add(new PageNote { Title = title, Blank = true });
            OpenNextDay();
            return true;
        }

        /// <summary>Days only follow one another once a search has been given up; the full week is not built yet.</summary>
        public bool DaysAdvance => Day.AnySkipped;

        /// <summary>Closes the current day with whatever was recorded and opens the next.</summary>
        public void FinishDay(string caption)
        {
            var recorded = Saved || HasScrap;
            var photo = recorded && HasPhoto();
            Played.Add(new PageNote
            {
                Title = TitleFor(Day.Day),
                Photo = photo ? caption : null,
                Pencil = Pencil,
                Ink = photo && ShotTrace ? "近い" : "",
                Scrap = recorded && HasScrap,
                Blank = !recorded
            });
            Day.Next();
            OpenNextDay();
        }

        void OpenNextDay()
        {
            Pencil = "";
            ShotTrace = ShotFloor = HasScrap = Saved = DayClosed = false;
            Hinted = Focused = FreeRoam = Taking = false;
            FreeLeft = true;
            if (Day.Day >= SundayIndex)
            {
                Thin = false;
                Sunday = true;
                PageTitle = "日曜";
                Screen = NotebookScreen.Sunday;
                return;
            }
            Thin = Day.Day == ThinDay;
            Page = TodayIndex();
            PageTitle = TitleFor(Day.Day);
            Screen = TodayScreen();
        }

        /// <summary>The week's article, with skipped days left without a record.</summary>
        public string IssueBody(string body)
        {
            if (Day.WasSkipped(3)) body = body.Replace("水曜も同じ足跡。", "水曜は記録なし。");
            if (Day.WasSkipped(5)) body = body.Replace("金曜は外へ続いた。", "金曜は記録なし。");
            return body;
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
                case NotebookScreen.Search: return "field";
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

        /// <summary>A figure shot only adds a scrap, so the photo frame stays empty unless another photo was taken.</summary>
        public bool HasPhoto()
        {
            return ShotTrace || ShotFloor;
        }

        public string SerialLabel()
        {
            return PageTitle != null && PageTitle.StartsWith("火曜") ? "壁際の足跡" : "玄関の足跡";
        }

        public string CoverWeekday()
        {
            if (Printed || Sunday) return "日曜";
            return Weekdays[Math.Min(Day.Day, Weekdays.Length) - 1];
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
                Day = new SceneDay(ThinDay, _ => null);
                Page = 3;
                PageTitle = "木曜・4日目";
            }
            if (id == "blank")
            {
                Thin = true;
                Day = new SceneDay(ThinDay, _ => null);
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
                Headline = "壁際まで続いた足跡、金曜には外へ";
                IssueFrom = "print";
                Lead = 2;
                Sunday = true;
            }
            if (id == "shelf")
            {
                Printed = true;
                HasScrap = true;
                Headline = "壁際まで続いた足跡、金曜には外へ";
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
            ShotFloor = other.ShotFloor;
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
            Reading = other.Reading;
            Sunday = other.Sunday;
            Rare = other.Rare;
            Lead = other.Lead;
            PageTitle = other.PageTitle;
            Editing = other.Editing;
            Taking = other.Taking;
            Day = other.Day;
            Played = other.Played;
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
