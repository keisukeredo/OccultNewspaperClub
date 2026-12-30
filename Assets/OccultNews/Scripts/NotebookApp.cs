using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OccultNews
{
    public partial class NotebookApp : MonoBehaviour
    {
        const string IssueBody = "月曜、足跡が三つ。火曜は壁際まで。水曜も同じ足跡。木曜は痕跡なし。金曜は外へ続いた。";

        NotebookState state;
        RectTransform screenRoot;
        RectTransform stage;
        bool wide;
        bool refreshQueued;
        Coroutine hintRoutine;
        RectTransform slip;
        string slipShown;
        RectTransform world;
        RectTransform viewport;
        RawImage worldImage;
        GameObject focusMark;
        Image flash;

        struct RailButton
        {
            public string Id;
            public Image Bar;
            public Text Label;
        }

        RailButton[] rail;

        void Awake()
        {
            state = NotebookState.Fresh();
            EnsureAssets();
            EnsureEventSystem();
            BuildChrome();
            EnsureGate();
            RefreshNow();
        }

        bool atlasRebuilt;

        void OnEnable() => Font.textureRebuilt += OnAtlasRebuilt;
        void OnDisable() => Font.textureRebuilt -= OnAtlasRebuilt;

        void OnAtlasRebuilt(Font font)
        {
            if (CanvasUpdateRegistry.IsRebuildingGraphics()) atlasRebuilt = true;
        }

        void LateUpdate()
        {
            FitScreen();
            if (!atlasRebuilt || stage == null) return;
            // Typing new characters can still grow the atlas mid-update; redraw once to clear any stale copies.
            atlasRebuilt = false;
            foreach (var t in stage.parent.GetComponentsInChildren<Text>()) t.SetVerticesDirty();
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        void BuildChrome()
        {
            wide = Screen.width > Screen.height + 120;
            var canvasGo = new GameObject("NotebookCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = wide ? new Vector2(1280, 800) : new Vector2(W, H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = canvasGo.GetComponent<RectTransform>();
            var desk = Panel(root, "Desk", Desk);
            Stretch(desk, 0, 0, 0, 0);
            stage = Node(desk, "Stage");

            if (wide)
            {
                var aside = Panel(desk, "Index", Paper);
                aside.anchorMin = new Vector2(0, 0);
                aside.anchorMax = new Vector2(0, 1);
                aside.pivot = new Vector2(0, 0.5f);
                aside.sizeDelta = new Vector2(250, 0);
                aside.anchoredPosition = Vector2.zero;
                BuildRail(aside);
                Stretch(stage, 250, 0, 12, 48);
                var help = TextOf(desk, "撮影画面では、上にドラッグすると床に近づきます。二度目の撮影では、左にドラッグすると本棚が見えます。", regular, 13, Hex(0xd0d0ca));
                help.alignment = TextAnchor.MiddleCenter;
                help.rectTransform.anchorMin = new Vector2(0, 0);
                help.rectTransform.anchorMax = new Vector2(1, 0);
                help.rectTransform.pivot = new Vector2(0.5f, 0);
                help.rectTransform.offsetMin = new Vector2(250, 6);
                help.rectTransform.offsetMax = new Vector2(0, 42);
            }
            else Stretch(stage, 0, 0, 0, 0);

            screenRoot = Panel(stage, "Screen", Desk);
            screenRoot.anchorMin = screenRoot.anchorMax = screenRoot.pivot = new Vector2(0.5f, 0.5f);
            screenRoot.sizeDelta = new Vector2(W, H);
            screenRoot.anchoredPosition = Vector2.zero;
            screenRoot.gameObject.AddComponent<RectMask2D>();
            FitScreen();
        }

        void FitScreen()
        {
            if (stage == null) return;
            var r = stage.rect;
            if (r.width <= 0 || r.height <= 0) return;
            screenRoot.localScale = Vector3.one * Mathf.Min(r.width / W, r.height / H);
        }

        void BuildRail(RectTransform aside)
        {
            var body = new GameObject("RailBody", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(aside, false);
            Stretch(body, 16, 12, 18, 12);
            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 2;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var title = TextOf(body, Club, bold, 20, Ink);
            title.alignment = TextAnchor.MiddleLeft;
            Preferred(title.gameObject, 32);
            var lead = TextOf(body, "項目を選ぶと、\nその画面の見本が開きます。", regular, 12, Muted);
            Preferred(lead.gameObject, 36);
            var items = new (string id, string label, string group)[]
            {
                ("cover", "表紙", "スタート"),
                ("today", "今日のページ", "平日の手帳"),
                ("thin", "痕跡のない日", null),
                ("paste", "撮影後のメモ", null),
                ("scoop", "紙片のメモ", null),
                ("after", "メモを記録した後", null),
                ("blank", "写真のない日", null),
                ("week", "過去のページ", null),
                ("field", "撮影開始", "撮影"),
                ("fieldHint", "ヒントが出た撮影画面", null),
                ("focus", "足跡に狙いが合った画面", null),
                ("fieldFree", "二度目の撮影", null),
                ("sunday", "日曜の編集", "新聞"),
                ("extra", "号外の編集", null),
                ("issue", "完成した新聞", null),
                ("shelf", "これまでの号", null)
            };
            rail = new RailButton[items.Length];
            string lastGroup = null;
            for (var i = 0; i < items.Length; i++)
            {
                if (items[i].group != null && items[i].group != lastGroup)
                {
                    lastGroup = items[i].group;
                    var heading = TextOf(body, lastGroup, bold, 11, Muted);
                    Preferred(heading.gameObject, 22);
                }
                var row = new GameObject(items[i].id, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
                row.SetParent(body, false);
                var image = row.GetComponent<Image>();
                image.color = new Color(0, 0, 0, 0);
                Preferred(row.gameObject, 28);
                var bar = Panel(row, "bar", Yellow);
                bar.anchorMin = new Vector2(0, 0.15f);
                bar.anchorMax = new Vector2(0, 0.85f);
                bar.pivot = new Vector2(0, 0.5f);
                bar.sizeDelta = new Vector2(4, 0);
                bar.anchoredPosition = Vector2.zero;
                bar.gameObject.SetActive(false);
                var label = TextOf(row, items[i].label, regular, 14, Ink);
                Stretch(label.rectTransform, 10, 4, 0, 0);
                label.alignment = TextAnchor.MiddleLeft;
                var id = items[i].id;
                row.GetComponent<Button>().onClick.AddListener(() => ShowSample(id));
                rail[i] = new RailButton { Id = id, Bar = bar.GetComponent<Image>(), Label = label };
            }
        }

        void ShowSample(string id)
        {
            StopHint();
            gate.Cancel();
            state.ShowSample(id);
            StartDay();
            RequestRefresh(id == "field");
        }

        void RequestRefresh(bool armHint = false)
        {
            if (refreshQueued) return;
            refreshQueued = true;
            StartCoroutine(RefreshSoon(armHint));
        }

        IEnumerator RefreshSoon(bool armHint)
        {
            yield return null;
            refreshQueued = false;
            RefreshNow();
            if (armHint) ArmHint();
        }


        void RefreshNow()
        {
            screenRoot.anchoredPosition = Vector2.zero;
            slip = null;
            slipShown = null;
            world = null;
            viewport = null;
            worldImage = null;
            focusMark = null;
            flash = null;
            for (var i = screenRoot.childCount - 1; i >= 0; i--)
            {
                var child = screenRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            var searching = state.Screen == NotebookScreen.Search;
            stage.parent.GetComponent<Image>().color = searching ? Color.clear : Desk;
            screenRoot.GetComponent<Image>().color = searching ? Color.clear : state.Screen == NotebookScreen.Field ? Night : Desk;
            switch (state.Screen)
            {
                case NotebookScreen.Cover: BuildCover(); break;
                case NotebookScreen.Today: BuildToday(); break;
                case NotebookScreen.Thin: BuildThin(); break;
                case NotebookScreen.Paste: BuildPaste(); break;
                case NotebookScreen.Scoop: BuildScoop(); break;
                case NotebookScreen.After: BuildAfter(); break;
                case NotebookScreen.Blank: BuildBlank(); break;
                case NotebookScreen.Week: BuildWeek(); break;
                case NotebookScreen.Sunday: BuildSunday(); break;
                case NotebookScreen.Extra: BuildExtra(); break;
                case NotebookScreen.Issue: BuildIssue(); break;
                case NotebookScreen.Shelf: BuildShelf(); break;
                case NotebookScreen.Field: BuildField(); break;
                case NotebookScreen.Search: BuildSearch(); break;
            }
            HighlightRail();
            WarmFonts(stage.parent);
        }

        void HighlightRail()
        {
            if (rail == null) return;
            var current = state.VisualId();
            foreach (var item in rail)
            {
                var on = item.Id == current;
                item.Bar.gameObject.SetActive(on);
                item.Label.font = on ? bold : regular;
            }
        }

        void BuildCover()
        {
            var p = screenRoot;
            DeskTop();
            Box(p, 52, 600, 300, 214, Hex(0xd9d9d3));
            Shadow(p, 40, 600, 300, 226, 10, 3, .75f);
            var shelf = Box(p, 40, 600, 300, 226, News, "これまでの号");
            Click(shelf, OpenShelf, false);
            Line(p, 190, 775, "これまでの号", 21, Ink, true, 1);

            // Right-bound: spine on the right, fore-edge on the left.
            Shadow(p, 22, 34, 344, 726, 16, 6, .8f);
            Box(p, 20, 34, 344, 726, Hex(0x8f6f1f));
            Box(p, 26, 40, 330, 714, Hex(0xdcdad2));
            for (var i = 0; i < 3; i++)
            {
                Box(p, 29 + i * 3, 44, 1, 700 + i * 3 + 7, Hex(0xa9a79f));
                Box(p, 29 + i * 3, 751 - i * 3, 320, 1, Hex(0xa9a79f));
            }
            var cover = Pic(p, "cover", 38, 26, 330, 718);
            cover.name = "Notebook";
            cover.uvRect = new Rect(38 / W, 1 - 744 / H, 330 / W, 718 / H);
            Click(cover, OpenBook, false);
            Box(p, 342, 26, 26, 734, Ink, "Spine");
            Inked(p, 270, 70, "オカルト", 74, InkStyle.Rough(Ink, .8f, .04f, .3f, 30, track: .98f), bold);
            Inked(p, 184, 150, "新聞部", 84, InkStyle.Rough(Ink, .6f, .03f, .3f, 34, sy: 1.1f));
            Shadow(p, 66, 492, 250, 96, 5, 1, .5f);
            Box(p, 66, 492, 250, 96, White);
            Line(p, 86, 523, "第3週", 22, Ink);
            Inked(p, 194, 514, state.CoverWeekday(), 50, InkStyle.Ghost(Ghost, false, -0.08f));
            BuildCredit(p);
        }

        void BuildToday()
        {
            var body = Page(state.PageTitle);
            Inked(body, 236, 160, "足元。", 64, InkStyle.Ghost(Ghost, true, -0.04f));
            Inked(body, 130, 260, "湿っているはず", 50, InkStyle.Ghost(Ghost, true, -0.05f, 0.08f));
            Secondary("閉じる", CloseBook);
            Primary("現場へ", EnterField);
        }

        void BuildThin()
        {
            var body = Page("木曜・4日目");
            var faint = new Color(Ghost.r, Ghost.g, Ghost.b, .8f);
            Inked(body, 214, 178, "今日は何もないはず。", 38, InkStyle.Ghost(faint, true, 0.02f));
            Inked(body, 140, 258, "それでも残せ", 38, InkStyle.Ghost(faint, true, 0.03f));
            Secondary("閉じる", CloseBook);
            Primary("現場へ", EnterField);
        }

        /// <summary>Photo with the ink beside it. Returns the y for the written line.</summary>
        float Entry(RectTransform body, string caption, string shot, string ink, bool compact, bool turned = false)
        {
            ink = Glyphs.Clean(ink);
            var hasInk = ink.Length > 0;
            var style = InkStyle.Ghost(Ghost, true);
            var stop = ink.IndexOf('。');
            var head = stop > 0 && stop < ink.Length - 1 ? ink.Substring(0, stop + 1) : ink;
            var tail = ink.Substring(head.Length);
            if (compact)
            {
                var h = turned ? 300f : 290f;
                var w = hasInk ? 190f : 250f;
                Photo(body, shot, turned ? 40 : 42, 56, w, h, caption, 0.7f);
                if (hasInk && tail.Length == 0)
                {
                    var s = Fit(head, 48, h - 40, style);
                    Inked(body, 276, Mathf.Max(70, 56 + (h - InkText.Measure(head, s, style)) / 2 - 20), head, s, InkStyle.Ghost(Ghost, true, 0.04f));
                }
                else if (hasInk)
                {
                    var s = Fit(head, 36, 110, style);
                    Inked(body, 276, 56, head, s, style);
                    var y = 56 + InkText.Measure(head, s, style) + 10;
                    Inked(body, 276, y, tail, Fit(tail, 28, 56 + h + 20 - y, style), style);
                }
                return turned ? 430 : 410;
            }
            Photo(body, shot, 42, 56, hasInk ? 170 : 250, 440, caption, -0.6f);
            if (hasInk)
            {
                var s = Fit(head, 46, tail.Length > 0 ? 180 : 420, style);
                Inked(body, 270, 78, head, s, style);
                if (tail.Length > 0)
                {
                    var y = Mathf.Max(276, 78 + InkText.Measure(head, s, style) + 40);
                    Inked(body, 270, y, tail, Fit(tail, 33, 520 - y, style), style);
                }
            }
            return 566;
        }

        string EntryCaption => state.ShotTrace ? state.SerialLabel() : "床だけ";

        void BuildPaste()
        {
            var body = Page(state.PageTitle);
            var y = Entry(body, EntryCaption, ShotFor(EntryCaption), state.ShotTrace ? "近い。残せ" : "", false);
            PencilField(body, y);
            Primary("手帳に残す", SaveLine);
        }

        void BuildScoop()
        {
            var body = Page(state.PageTitle);
            var has = state.HasPhoto();
            var y = Entry(body, has ? EntryCaption : null, has ? ShotFor(EntryCaption) : null, "", true);
            PencilField(body, y);
            Scrap(body, 500);
            Primary("手帳に残す", SaveLine);
        }

        void BuildAfter()
        {
            var free = state.FreeLeft && !state.DayClosed && !state.Thin;
            var body = Page(state.PageTitle);
            var y = 80f;
            if (state.HasPhoto())
                y = Entry(body, EntryCaption, ShotFor(EntryCaption), state.ShotTrace ? "近い" : "", state.HasScrap);
            else if (state.HasScrap)
                y = Entry(body, null, null, "", true);
            Note(body, y, state.Pencil);
            if (state.HasScrap) Scrap(body, y + 100);
            Secondary("閉じる", CloseBook);
            if (free) Primary("もう一度現場へ", EnterFree);
            else if (state.DaysAdvance) Primary("今日の記録を終える", FinishDay);
        }

        void BuildBlank()
        {
            var body = Page(state.PageTitle);
            Pic(body, "stain", 20, 60, 300, 340);
            if (state.DayClosed) Note(body, 80, state.Pencil);
            else PencilField(body, 80);
            Primary("今日の記録を終える", ClosePage);
        }

        void BuildWeek()
        {
            var pages = state.PastPages();
            var index = Mathf.Clamp(state.Page, 0, pages.Count - 1);
            var item = pages[index];
            var body = Page(item.Title, true, 824);
            if (item.Blank)
            {
                Pic(body, "stain", 20, 60, 300, 340);
                Note(body, 80, item.Pencil);
                return;
            }
            var y = Entry(body, item.Photo, item.Photo != null ? ShotFor(item.Photo) : null, item.Ink, true, true);
            Note(body, y, item.Pencil);
            if (item.Scrap) Scrap(body, 530);
        }

        void EditHead(string title)
        {
            Sheet("news");
            Line(screenRoot, 28, 30, title, 22, Ink);
            Line(screenRoot, 362, 40, Club, 13, Muted, true, -1);
            Box(screenRoot, 28, 70, 334, 2, Ink);
        }

        void BuildSunday()
        {
            var p = screenRoot;
            EditHead("日曜");
            Frame(p, 222, 86, 140, 400, Ink, 1.5f);
            var top = 86f;
            if (state.Replaced())
            {
                var old = Glyphs.Balance(NotebookState.Provisional, 2);
                for (var i = 0; i < old.Count; i++)
                {
                    var t = Line(p, 230, 92 + i * 18, old[i], 13, Muted, false);
                    Box(p, 229, 101 + i * 18, t.preferredWidth + 2, 1.2f, Muted, "Strike");
                }
                top = 132;
            }
            if (state.Editing)
            {
                var input = HeadlineField(p, 222, top, 140, 486 - top, state.Headline, "", v => state.Headline = v,
                    (idle, v) => IdleHeadline(idle, 140, 486 - top, v, ""));
                input.ActivateInputField();
            }
            else
            {
                var text = Glyphs.Clean(state.PrintedHeadline());
                var count = text.Length <= 9 ? 1 : text.Length <= 24 ? 2 : 3;
                var cols = Glyphs.Balance(text, count);
                var longest = Longest(cols);
                var size = Mathf.Min(32, (470 - top) / (longest * 1.15f), 120 / (count * 1.4f));
                var gap = size * 1.4f;
                Vertical(p, 292 + (gap * (cols.Count - 1) + size) / 2, top + 12, cols, size, Ink, size * 1.15f, gap);
            }
            Attach(p, 222, 486, 140, state.Editing ? "決定" : "見出しを書き直す", ToggleRewrite);

            Shot(p, LeadShot, 28, 86, 178, 280);
            Line(p, 28, 376, "一面に載せる写真", 14, Ink);
            string[] days = { "月", "火", "水" };
            for (var i = 0; i < days.Length; i++)
            {
                if (state.Day.WasSkipped(i + 1)) continue;
                var index = i;
                float x = 32 + i * 60, y = 412;
                if (state.Lead == i) Box(p, x - 4, y - 4, 58, 116, Yellow, "Selected");
                Shot(p, Leads[i], x, y, 50, 80);
                Line(p, x + 25, y + 84, days[i], 16, Ink, true, 1);
                Hit(p, days[i], x - 4, y - 4, 58, 116, () =>
                {
                    state.Lead = index;
                    RequestRefresh();
                });
            }
            Box(p, 28, 540, 334, 2, Ink);
            Vertical(p, 362, 556, Glyphs.Wrap(state.IssueBody(IssueBody), 9, true), 17, Ink, 19, 28, false);
            var boxH = state.Rare ? 134 : 172;
            Frame(p, 28, 558, 178, boxH, Ink, 1.5f);
            Box(p, 170, 558, 36, boxH, Ink);
            Vertical(p, 197, 570, "短報", 18, News, 21);
            Vertical(p, 146, 570, new List<string> { "本棚の人型。", "関係は不明。" }, 17, Ink, 19, 40, false);
            if (state.Rare) Attach(p, 28, 692, 178, "号外にする", OpenExtra);
            Primary("この号を刷る", PrintIssue);
        }

        void BuildExtra()
        {
            var p = screenRoot;
            EditHead("号外");
            Box(p, 222, 86, 140, 420, White);
            Frame(p, 222, 86, 140, 420, Ink, 1.5f);
            Box(p, 222, 86, 140, 34, Ink);
            Label(p, "一面の見出し", 222, 86, 140, 34, 16, News, true, TextAnchor.MiddleCenter);
            HeadlineField(p, 222, 120, 140, 386, state.ScoopHeadline, "見出しを書く", v => state.ScoopHeadline = v,
                (idle, v) => IdleHeadline(idle, 140, 386, v, "見出しを書く"));
            Shot(p, "fig", 28, 86, 178, 388);
            Line(p, 28, 484, "本棚の人型", 14, Ink);
            Box(p, 28, 526, 334, 2, Ink);
            Box(p, 324, 546, 38, 184, Ink);
            Vertical(p, 352, 560, "連載記事", 18, News, 22);
            VerticalBlock(p, 174, 556, 134, 170, state.PrintedHeadline(), 25, Ink, 1.06f, 1.68f, true, false);
            Shot(p, LeadShot, 28, 546, 132, 184);
            Secondary("号外をやめる", () =>
            {
                state.Screen = NotebookScreen.Sunday;
                RequestRefresh();
            });
            Primary("号外を刷る", PrintExtra);
        }

        string ScoopTitle => string.IsNullOrWhiteSpace(state.ScoopHeadline) ? "無題" : state.ScoopHeadline.Trim();

        void BuildIssue()
        {
            var p = screenRoot;
            Sheet("news");
            var archive = state.Reading >= 0 && state.Reading < NotebookState.Archive.Length
                ? NotebookState.Archive[state.Reading]
                : null;
            var scoop = archive == null && state.FrontIsScoop;

            Box(p, 312, 34, 52, 470, Ink, "Masthead");
            Inked(p, 338, 48, Club, 40, InkStyle.Rough(Yellow, .3f, threshold: .36f, sy: 1.2f, track: 1.06f), bold);
            Line(p, 338, 426, archive != null ? archive.Number : "第3号", 15, White, true, 1);
            Line(p, 338, 452, archive != null ? archive.Span : "今週", 13, White, false, 1);

            var names = new[] { "月曜の足跡", "壁際の足跡", "玄関の足跡" };
            var headline = archive != null ? archive.Headline : scoop ? ScoopTitle : state.PrintedHeadline();
            var caption = archive != null ? archive.Photo : scoop ? "本棚の人型" : names[Mathf.Clamp(state.Lead, 0, 2)];
            var copy = archive != null ? archive.Body : state.IssueBody(IssueBody);

            var top = 40f;
            if (scoop)
            {
                Box(p, 252, 34, 48, 26, Yellow);
                Label(p, "号外", 252, 34, 48, 26, 15, Ink, true, TextAnchor.MiddleCenter);
                top = 70;
            }
            IssueHeadline(p, Glyphs.Clean(headline), top);
            Shot(p, ShotFor(caption), 26, 34, 160, 440, News);
            Line(p, 26, 482, caption, 14, Ink);
            Box(p, 26, 518, 338, 4, Ink);

            var boxW = scoop ? 164f : 150f;
            var brief = archive != null ? archive.Brief : scoop ? state.PrintedHeadline() : "本棚の人型。関係は不明。";
            VerticalBlock(p, 26 + boxW + 12, 538, 338 - boxW - 14, 196, copy, 18, Ink, 1.17f, scoop ? 1.6f : 2f);
            Frame(p, 26, 538, boxW, 194, Ink, 2);
            Box(p, 26 + boxW - 38, 538, 38, 194, Ink);
            Vertical(p, 26 + boxW - 8, 554, scoop ? "連載" : "短報", 22, News, 26);
            VerticalBlock(p, 36, 552, boxW - 58, 168, brief, 24, Ink, 1.08f, scoop ? 1.5f : 1.9f, true, !scoop, true);

            var hideHome = state.IssueFrom == "shelf" && state.ShelfEntry == "cover";
            if (!hideHome)
                Secondary("手帳の表紙へ", () =>
                {
                    state.Screen = NotebookScreen.Cover;
                    RequestRefresh();
                });
            Secondary("これまでの号", OpenShelf, true);
        }

        /// <summary>Two-column front-page headline; the second column sits on a yellow band.</summary>
        static void IssueHeadline(RectTransform p, string text, float top)
        {
            if (text.Length == 0) return;
            var style = InkStyle.Rough(Ink, .15f, .005f, .38f, sx: 1.05f, sy: .86f, kana: .95f, grain: .15f, wear: .15f);
            var band = style;
            band.Sy = .9f;
            var cols = Glyphs.Balance(text, text.Length <= 6 ? 1 : text.Length <= 28 ? 2 : 3);
            var limit = 500 - top;
            if (cols.Count == 1)
            {
                var s = Fit(cols[0], 46, limit - 20, band);
                Box(p, 250 - 28, top, 56, InkText.Measure(cols[0], s, band) + 20, Yellow);
                Inked(p, 250, top + 10, cols[0], s, band, bold);
                return;
            }
            if (cols.Count == 2)
            {
                var a = Fit(cols[0], 42, limit, style);
                var b = Fit(cols[1], Mathf.Min(38, a), limit - 20, band);
                a = Mathf.Min(a, Mathf.Floor(b * 1.2f));
                var len = InkText.Measure(cols[1], b, band) + 20;
                var y = Mathf.Min(top + 56, 504 - len);
                Inked(p, 276, top, cols[0], a, style, bold);
                Box(p, 196, y, 50, Mathf.Max(len, 504 - y), Yellow);
                Inked(p, 221, y + 8, cols[1], b, band, bold);
                return;
            }
            var size = 32f;
            foreach (var c in cols) size = Mathf.Min(size, Fit(c, 32, limit - 16, band));
            Box(p, 194, top, 36, 504 - top, Yellow);
            for (var i = 0; i < cols.Count; i++) Inked(p, 286 - i * 37, top + 6, cols[i], size, band, bold);
        }

        void BuildShelf()
        {
            var p = screenRoot;
            Sheet("board");
            Box(p, 28, 36, 334, 48, Ink);
            Label(p, "これまでの号", 42, 36, 200, 48, 24, White);
            var slot = 0;
            if (state.Printed)
            {
                ShelfColumn(slot++, "第3号", "今週", state.FrontIsScoop ? ScoopTitle : state.PrintedHeadline(),
                    state.FrontIsScoop ? "fig" : LeadShot, Yellow, true, () =>
                    {
                        state.Reading = -1;
                        state.IssueFrom = "shelf";
                        state.Screen = NotebookScreen.Issue;
                        RequestRefresh();
                    });
            }
            for (var i = 0; i < NotebookState.Archive.Length; i++)
            {
                var index = i;
                var issue = NotebookState.Archive[i];
                ShelfColumn(slot++, issue.Number, issue.Span, issue.Headline, ShotFor(issue.Photo), i == 0 ? News : Hex(0xdcdcd6), false, () =>
                {
                    state.Reading = index;
                    state.IssueFrom = "shelf";
                    state.Screen = NotebookScreen.Issue;
                    RequestRefresh();
                });
            }
            Secondary("戻る", () =>
            {
                state.Screen = state.ShelfEntry == "issue" ? NotebookScreen.Issue :
                    state.ShelfEntry == "sunday" ? NotebookScreen.Sunday : NotebookScreen.Cover;
                RequestRefresh();
            });
        }

        void ShelfColumn(int slot, string number, string span, string headline, string shot, Color bg, bool latest, System.Action open)
        {
            float x = 256 - slot * 114, y = 100, w = 106, h = 632;
            Shadow(screenRoot, x, y, w, h, 7, 2, .6f);
            var col = Box(screenRoot, x, y, w, h, bg, number);
            Click(col, open);
            var p = col.rectTransform;
            Box(p, 0, 0, w, 76, Ink);
            Line(p, w / 2, 9, number, 22, latest ? Yellow : White, true, 1);
            Line(p, w / 2, 46, span, 12, White, false, 1);
            var text = Glyphs.Clean(headline);
            var count = text.Length <= 28 ? 2 : 3;
            var cols = Glyphs.Balance(text, text.Length < 4 ? 1 : count);
            var longest = 1;
            foreach (var c in cols) longest = Mathf.Max(longest, c.Length);
            var size = Mathf.Min(cols.Count > 2 ? 22 : 26, 350 / (longest * 1.04f));
            var gap = cols.Count > 2 ? 30 : 44;
            Vertical(p, w / 2 + (gap * (cols.Count - 1) + size) / 2, 92, cols, size, Ink, size * 1.04f, gap);
            var py = 92 + longest * size * 1.04f + 36;
            Shot(p, shot, 12, py, 82, h - 12 - py, bg);
        }

        // ---- field ----

        static readonly Vector2 TraceWorld = new Vector2(900, 1200);
        static readonly Vector2 TraceCentre = new Vector2(424, 662);
        static readonly Vector2 FreeWorld = new Vector2(1500, 1000);
        static readonly Vector2 FigureCentre = new Vector2(748, 519);

        bool Roaming => state.FreeRoam || state.Thin;

        void BuildField()
        {
            var view = Box(screenRoot, 0, 0, W, H, Night, "Field");
            view.raycastTarget = true;
            var v = view.rectTransform;
            viewport = Node(v, "Viewport", 0, 96, W, state.FreeRoam ? 630 : 520);
            viewport.gameObject.AddComponent<RectMask2D>();
            var size = Roaming ? FreeWorld : TraceWorld;
            worldImage = Pic(viewport, Roaming ? "field-free" : "field-far", 0, 0, size.x, size.y);
            world = worldImage.rectTransform;
            world.name = "World";
            if (!Roaming)
                focusMark = Pic(world, "focus", TraceCentre.x - 180, TraceCentre.y - 216, 360, 432, Yellow).gameObject;

            if (state.FreeRoam)
                Chip(v, 16, 44, "‹ 手帳に戻る", () =>
                {
                    state.Screen = NotebookScreen.After;
                    RequestRefresh();
                }, false);
            else Line(v, 20, 52, state.PageTitle, 16, White);
            Chip(v, 374, 44, "今日はここまで", EndDay, true);
            slip = Node(v, "Slip");

            var shutter = Box(v, 195 - 36, 782 - 36, 72, 72, Color.clear, "Shutter");
            var outer = Box(shutter.rectTransform, 0, 0, 72, 72, White, "Ring");
            outer.sprite = ring;
            var cap = Box(shutter.rectTransform, 9, 9, 54, 54, Yellow, "Cap");
            cap.sprite = disc;
            Click(shutter, Shutter).targetGraphic = cap;

            flash = Box(v, 0, 0, W, H, new Color(1, 1, 1, 0), "Flash");

            var trigger = v.gameObject.AddComponent<EventTrigger>();
            var origin = Vector2.zero;
            On(trigger, EventTriggerType.PointerDown, e => origin = e.position);
            On(trigger, EventTriggerType.Drag, e =>
            {
                var delta = e.delta;
                state.LookX = Mathf.Clamp(state.LookX - delta.x / 220f, -1f, 1f);
                state.LookY = Mathf.Clamp(state.LookY + delta.y / 240f, 0f, 1f);
                ApplyLook();
            });
            On(trigger, EventTriggerType.PointerUp, e =>
            {
                var delta = e.position - origin;
                if (state.FreeRoam && delta.y < -110f && Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
                {
                    state.Screen = NotebookScreen.After;
                    RequestRefresh();
                }
                else HighlightRail();
            });
            ApplyLook();
        }

        void ShowSlip()
        {
            if (slip == null) return;
            var value = SlipString();
            if (value == slipShown) return;
            slipShown = value;
            for (var i = slip.childCount - 1; i >= 0; i--)
            {
                var child = slip.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            if (value.Length == 0) return;
            var lines = value.Split('\n');
            if (lines.Length == 1 && lines[0].Length > 12)
            {
                var cut = lines[0].IndexOf('。');
                if (cut > 0 && cut < lines[0].Length - 1) lines = new[] { lines[0].Substring(0, cut + 1), lines[0].Substring(cut + 1) };
            }
            var first = InkStyle.Ghost(GhostLight, false, -0.03f);
            Inked(slip, 28, 646, lines[0], Fit(lines[0], 28, 340, first), first);
            if (lines.Length > 1)
            {
                var second = InkStyle.Ghost(GhostLight, false, 0.02f);
                var s = Fit(lines[1], 28, 340, second);
                Inked(slip, Mathf.Min(160, 362 - InkText.Measure(lines[1], s, second)), 690, lines[1], s, second);
            }
        }

        void OpenBook()
        {
            StopHint();
            if (state.Printed)
            {
                state.Reading = -1;
                state.Screen = NotebookScreen.Issue;
                state.IssueFrom = "print";
            }
            else if (state.Sunday)
            {
                state.Screen = NotebookScreen.Sunday;
                state.PageTitle = "日曜";
            }
            else
            {
                state.Page = state.TodayIndex();
                state.Screen = state.TodayScreen();
            }
            RequestRefresh();
        }

        void CloseBook()
        {
            StopHint();
            state.Screen = NotebookScreen.Cover;
            RequestRefresh();
        }

        void EnterField()
        {
            StopHint();
            if (!state.Day.CanShoot)
            {
                BeginSearch();
                return;
            }
            OpenField();
        }

        void OpenField()
        {
            state.FreeRoam = false;
            state.Screen = NotebookScreen.Field;
            state.LookX = 0;
            state.LookY = 0.16f;
            state.Focused = false;
            state.Hinted = false;
            RequestRefresh(!state.Thin);
        }

        void EnterFree()
        {
            StopHint();
            state.FreeRoam = true;
            state.Screen = NotebookScreen.Field;
            state.LookX = 0.22f;
            state.LookY = 0.16f;
            state.Focused = false;
            state.Hinted = false;
            RequestRefresh();
        }

        void SaveLine()
        {
            state.Saved = true;
            if (state.Thin)
            {
                state.DayClosed = true;
                state.FreeLeft = false;
            }
            state.Screen = NotebookScreen.After;
            RequestRefresh();
        }

        void FinishDay()
        {
            StopHint();
            state.FinishDay(EntryCaption);
            RequestRefresh();
        }

        void ClosePage()
        {
            if (state.DaysAdvance)
            {
                FinishDay();
                return;
            }
            state.DayClosed = true;
            state.FreeLeft = false;
            state.Screen = NotebookScreen.Cover;
            RequestRefresh();
        }

        void EndDay()
        {
            StopHint();
            if (!state.Saved && !state.HasScrap)
            {
                state.FreeLeft = false;
                state.Screen = NotebookScreen.Blank;
                RequestRefresh();
                return;
            }
            state.DayClosed = true;
            state.FreeLeft = false;
            state.Screen = NotebookScreen.After;
            RequestRefresh();
        }

        void Shutter()
        {
            if (state.Taking || state.Screen != NotebookScreen.Field || !state.Day.CanShoot) return;
            state.Taking = true;
            StartCoroutine(TakePhoto());
        }

        IEnumerator TakePhoto()
        {
            if (flash != null) flash.color = new Color(1, 1, 1, 0.82f);
            yield return new WaitForSeconds(0.15f);
            state.Taking = false;
            StopHint();
            var figure = (state.FreeRoam || state.Thin) && state.FigureInFrame();
            var trace = !state.FreeRoam && !state.Thin && (state.Focused || state.TraceInFrame());
            if (figure && trace)
            {
                state.ShotTrace = true;
                state.HasScrap = true;
                state.Screen = NotebookScreen.Scoop;
            }
            else if (figure)
            {
                state.HasScrap = true;
                state.Screen = NotebookScreen.Scoop;
            }
            else
            {
                state.ShotTrace = trace;
                state.ShotFloor = !trace;
                state.Screen = NotebookScreen.Paste;
            }
            RefreshNow();
        }

        void PrintIssue()
        {
            state.Editing = false;
            state.Printed = true;
            state.FrontIsScoop = false;
            state.Reading = -1;
            state.IssueFrom = "print";
            state.Sunday = true;
            state.Screen = NotebookScreen.Issue;
            RequestRefresh();
        }

        void PrintExtra()
        {
            state.Printed = true;
            state.FrontIsScoop = true;
            state.Reading = -1;
            state.IssueFrom = "print";
            state.Sunday = true;
            state.Screen = NotebookScreen.Issue;
            RequestRefresh();
        }

        void OpenExtra()
        {
            if (!state.Rare) return;
            state.Screen = NotebookScreen.Extra;
            RequestRefresh();
        }

        void ToggleRewrite()
        {
            state.Editing = !state.Editing;
            RequestRefresh();
        }

        void OpenShelf()
        {
            var from = state.Screen;
            if (from == NotebookScreen.Cover || from == NotebookScreen.Sunday)
                state.ShelfEntry = from == NotebookScreen.Cover ? "cover" : "sunday";
            else if (from == NotebookScreen.Issue && !(state.IssueFrom == "shelf" && (state.ShelfEntry == "cover" || state.ShelfEntry == "sunday")))
                state.ShelfEntry = "issue";
            state.Screen = NotebookScreen.Shelf;
            RequestRefresh();
        }

        void OlderPage()
        {
            if (!CanFlip()) return;
            if (state.Page <= 0) return;
            state.Page -= 1;
            state.Screen = NotebookScreen.Week;
            RequestRefresh();
        }

        void NewerPage()
        {
            if (state.Screen != NotebookScreen.Week) return;
            state.Page += 1;
            if (state.Page >= state.TodayIndex())
            {
                state.Page = state.TodayIndex();
                state.Screen = state.TodayScreen();
            }
            RequestRefresh();
        }

        bool CanFlip()
        {
            return state.Screen == NotebookScreen.Today || state.Screen == NotebookScreen.Thin ||
                   state.Screen == NotebookScreen.After || state.Screen == NotebookScreen.Blank ||
                   state.Screen == NotebookScreen.Week;
        }

        void ArmHint()
        {
            StopHint();
            if (state.FreeRoam || state.Thin || state.Hinted) return;
            hintRoutine = StartCoroutine(HintLater());
        }

        IEnumerator HintLater()
        {
            yield return new WaitForSeconds(3.6f);
            hintRoutine = null;
            if (state.Screen != NotebookScreen.Field || state.FreeRoam || state.Thin) yield break;
            state.Hinted = true;
            ShowSlip();
            HighlightRail();
        }

        void StopHint()
        {
            if (hintRoutine == null) return;
            StopCoroutine(hintRoutine);
            hintRoutine = null;
        }

        string SlipString()
        {
            if (state.FreeRoam) return "";
            if (state.Thin) return "今日は何もないはず。それでも残せ";
            if (state.Hinted || state.Focused) return "足元。湿っているはず\nもう少し、近く";
            return "足元。湿っているはず";
        }
        void ApplyLook()
        {
            if (world == null) return;
            var focus = !state.FreeRoam && !state.Thin && state.TraceInFrame();
            state.Focused = focus;
            if (focus) state.Hinted = true;
            var view = viewport.rect.size;
            Vector2 size, centre, at;
            float scale;
            if (Roaming)
            {
                size = FreeWorld; centre = FigureCentre;
                scale = Mathf.Max(0.82f, view.y / 680f) * (1 + state.LookY * 0.25f);
                at = new Vector2(view.x / 2 - 50 - (state.LookX - 0.28f) * 200, view.y / 2 + 10 - state.LookY * 60);
            }
            else
            {
                size = TraceWorld; centre = TraceCentre;
                scale = Mathf.Lerp(0.58f, 0.95f, state.LookY);
                at = new Vector2(view.x / 2 - state.LookX * 110, Mathf.Lerp(view.y * 0.72f, view.y * 0.5f, state.LookY));
                worldImage.texture = Tex(focus ? "field-near" : "field-far");
            }
            world.localScale = Vector3.one * scale;
            var x = Mathf.Clamp(at.x - centre.x * scale, view.x - size.x * scale, 0);
            var y = Mathf.Clamp(at.y - centre.y * scale, view.y - size.y * scale, 0);
            world.anchoredPosition = new Vector2(x, -y);
            if (focusMark != null) focusMark.SetActive(focus);
            ShowSlip();
            HighlightRail();
        }

        static Text TextOf(RectTransform parent, string value, Font font, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.text = value;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Panel(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        static void Preferred(GameObject go, float height)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
        }
    }
}
