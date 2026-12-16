using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OccultNews
{
    public class NotebookApp : MonoBehaviour
    {
        static readonly Color Paper = new Color(0.953f, 0.925f, 0.875f, 1f);
        static readonly Color Ink = new Color(0.102f, 0.200f, 0.345f, 1f);
        static readonly Color Pencil = new Color(0.165f, 0.153f, 0.141f, 1f);
        static readonly Color Quiet = new Color(0.290f, 0.271f, 0.243f, 1f);
        static readonly Color Cloth = new Color(0.110f, 0.133f, 0.188f, 1f);
        static readonly Color Desk = new Color(0.141f, 0.122f, 0.110f, 1f);
        static readonly Color Cream = new Color(0.957f, 0.933f, 0.902f, 1f);
        static readonly Color News = new Color(0.969f, 0.957f, 0.933f, 1f);
        static readonly Color Muted = new Color(0.322f, 0.298f, 0.275f, 1f);
        static readonly Color Slip = new Color(0.969f, 0.945f, 0.902f, 1f);

        static Font mincho;
        static Font gothic;
        static Sprite circle;
        static Sprite footFar;
        static Sprite footNear;
        static Sprite ruledSprite;

        NotebookState state;
        RectTransform screenRoot;
        bool wide;
        bool refreshQueued;
        Coroutine hintRoutine;
        Text slipText;
        RectTransform world;
        GameObject brackets;
        Image[] feet;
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
            EnsureFonts();
            EnsureSprites();
            EnsureEventSystem();
            BuildChrome();
            RefreshNow();
        }

        static void EnsureFonts()
        {
            if (mincho == null)
                mincho = Font.CreateDynamicFontFromOSFont(new[] { "Yu Mincho", "YuMincho", "MS Mincho", "Hiragino Mincho ProN" }, 64);
            if (gothic == null)
                gothic = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic", "YuGothic", "Meiryo", "MS Gothic" }, 64);
            if (mincho == null) mincho = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (gothic == null) gothic = mincho;
        }

        static void EnsureSprites()
        {
            if (circle == null) circle = MakeCircle(64, true);
            if (footFar == null) footFar = MakeFoot(false);
            if (footNear == null) footNear = MakeFoot(true);
            if (ruledSprite == null)
            {
                var tex = MakeRuled();
                ruledSprite = Sprite.Create(tex, new Rect(0, 0, 4, 32), new Vector2(0, 0), 32);
            }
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
            scaler.referenceResolution = wide ? new Vector2(1280, 800) : new Vector2(390, 844);
            scaler.matchWidthOrHeight = wide ? 0.5f : 0f;

            var root = canvasGo.GetComponent<RectTransform>();
            var desk = Panel(root, "Desk", Desk);
            Stretch(desk, 0, 0, 0, 0);

            if (wide)
            {
                var aside = Panel(desk, "Index", new Color(0.937f, 0.902f, 0.839f, 1f));
                aside.anchorMin = new Vector2(0, 0);
                aside.anchorMax = new Vector2(0, 1);
                aside.pivot = new Vector2(0, 0.5f);
                aside.sizeDelta = new Vector2(250, 0);
                aside.anchoredPosition = Vector2.zero;
                BuildRail(aside);

                var stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
                stage.SetParent(desk, false);
                stage.anchorMin = new Vector2(0, 0);
                stage.anchorMax = new Vector2(1, 1);
                stage.offsetMin = new Vector2(250, 0);
                stage.offsetMax = Vector2.zero;
                var phone = Panel(stage, "Phone", new Color(0.07f, 0.08f, 0.09f, 1f));
                phone.anchorMin = phone.anchorMax = new Vector2(0.5f, 0.5f);
                phone.sizeDelta = new Vector2(390, 760);
                phone.anchoredPosition = new Vector2(0, 16);
                var inner = Panel(phone, "Screen", Paper);
                Stretch(inner, 12, 12, 12, 12);
                screenRoot = inner;
                var help = TextOf(stage, "現場はドラッグ。上で床に近づき、左で棚を向く。左の名前で、その画面の例を開く。", gothic, 13, new Color(0.84f, 0.81f, 0.76f, 1f));
                help.alignment = TextAnchor.UpperCenter;
                help.rectTransform.anchorMin = new Vector2(0.5f, 0);
                help.rectTransform.anchorMax = new Vector2(0.5f, 0);
                help.rectTransform.pivot = new Vector2(0.5f, 0);
                help.rectTransform.sizeDelta = new Vector2(420, 36);
                help.rectTransform.anchoredPosition = new Vector2(0, 8);
            }
            else
            {
                screenRoot = Panel(desk, "Screen", Paper);
                Stretch(screenRoot, 0, 0, 0, 0);
            }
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
            var title = TextOf(body, "オカルト新聞部", mincho, 20, Pencil);
            title.alignment = TextAnchor.MiddleLeft;
            Preferred(title.gameObject, 32);
            var lead = TextOf(body, "名前を押すと、その画面の例が開く。", gothic, 12, Quiet);
            Preferred(lead.gameObject, 36);
            var items = new (string id, string label, string group)[]
            {
                ("cover", "表紙", "起動"),
                ("today", "今日のページ", "手帳・平日"),
                ("thin", "手掛かりが薄い", null),
                ("paste", "連載を貼る", null),
                ("scoop", "端切れ", null),
                ("after", "巡回が残る", null),
                ("blank", "何も残らない", null),
                ("week", "めくった頁", null),
                ("field", "現場・開始", "現場"),
                ("fieldHint", "現場・もう一行", null),
                ("focus", "現場・ピント", null),
                ("fieldFree", "自由取材", null),
                ("sunday", "日曜の編集", "日曜と号"),
                ("extra", "号外", null),
                ("issue", "刷り上がり", null),
                ("shelf", "これまでの号", null)
            };
            rail = new RailButton[items.Length];
            string lastGroup = null;
            for (var i = 0; i < items.Length; i++)
            {
                if (items[i].group != null && items[i].group != lastGroup)
                {
                    lastGroup = items[i].group;
                    var heading = TextOf(body, lastGroup, gothic, 11, Muted);
                    Preferred(heading.gameObject, 22);
                }
                var row = new GameObject(items[i].id, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
                row.SetParent(body, false);
                var image = row.GetComponent<Image>();
                image.color = new Color(0, 0, 0, 0);
                Preferred(row.gameObject, 28);
                var bar = Panel(row, "bar", Ink);
                bar.anchorMin = new Vector2(0, 0.15f);
                bar.anchorMax = new Vector2(0, 0.85f);
                bar.pivot = new Vector2(0, 0.5f);
                bar.sizeDelta = new Vector2(2, 0);
                bar.anchoredPosition = Vector2.zero;
                bar.gameObject.SetActive(false);
                var label = TextOf(row, items[i].label, gothic, 14, Pencil);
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
            state.ShowSample(id);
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
            slipText = null;
            world = null;
            brackets = null;
            feet = null;
            flash = null;
            for (var i = screenRoot.childCount - 1; i >= 0; i--)
                DestroyImmediate(screenRoot.GetChild(i).gameObject);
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
            }
            HighlightRail();
        }

        void HighlightRail()
        {
            if (rail == null) return;
            var current = state.VisualId();
            foreach (var item in rail)
            {
                var on = item.Id == current;
                item.Bar.gameObject.SetActive(on);
                item.Label.color = on ? Ink : Pencil;
            }
        }

        void BuildCover()
        {
            var scene = Panel(screenRoot, "Desk", new Color(0.086f, 0.082f, 0.075f, 1f));
            Stretch(scene, 0, 0, 0, 0);
            var window = Panel(scene, "Window", new Color(0.620f, 0.706f, 0.769f, 1f));
            window.anchorMin = window.anchorMax = new Vector2(0.78f, 0.78f);
            window.sizeDelta = new Vector2(52, 70);
            var top = Panel(scene, "Top", new Color(0.416f, 0.365f, 0.314f, 1f));
            top.anchorMin = Vector2.zero;
            top.anchorMax = new Vector2(1f, 0.62f);
            top.offsetMin = Vector2.zero;
            top.offsetMax = Vector2.zero;
            var book = Panel(top, "Notebook", Cloth);
            book.anchorMin = new Vector2(0.05f, 0.08f);
            book.anchorMax = new Vector2(0.64f, 0.9f);
            book.offsetMin = book.offsetMax = Vector2.zero;
            var open = book.gameObject.AddComponent<Button>();
            open.targetGraphic = book.GetComponent<Image>();
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(OpenBook);
            var label = Panel(book, "Label", Cream);
            Stretch(label, 12, 28, 12, 12);
            var day = TextOf(label, state.CoverWeekday(), mincho, 14, Ink, FontStyle.Italic);
            day.rectTransform.anchorMin = new Vector2(0, 1);
            day.rectTransform.anchorMax = new Vector2(1, 1);
            day.rectTransform.pivot = new Vector2(0, 1);
            day.rectTransform.sizeDelta = new Vector2(-20, 24);
            day.rectTransform.anchoredPosition = new Vector2(12, -12);
            var title = TextOf(label, "オカルト新聞部", mincho, 18, Pencil);
            title.alignment = TextAnchor.MiddleCenter;
            Stretch(title.rectTransform, 8, 8, 0, 0);
            var week = TextOf(label, "第3週", mincho, 14, Ink, FontStyle.Italic);
            week.alignment = TextAnchor.MiddleCenter;
            week.rectTransform.anchorMin = new Vector2(0, 0.5f);
            week.rectTransform.anchorMax = new Vector2(1, 0.5f);
            week.rectTransform.sizeDelta = new Vector2(0, 22);
            week.rectTransform.anchoredPosition = new Vector2(0, -24);
            var thick = TextOf(label, "頁が、少し厚い", gothic, 11, Muted);
            thick.alignment = TextAnchor.LowerRight;
            thick.rectTransform.anchorMin = new Vector2(0, 0);
            thick.rectTransform.anchorMax = new Vector2(1, 0);
            thick.rectTransform.pivot = new Vector2(1, 0);
            thick.rectTransform.sizeDelta = new Vector2(-12, 20);
            thick.rectTransform.anchoredPosition = new Vector2(-8, 10);
            for (var i = 0; i < 4; i++)
            {
                var stripe = Panel(book, "page", i % 2 == 0 ? new Color(0.937f, 0.902f, 0.839f) : new Color(0.851f, 0.796f, 0.702f));
                stripe.anchorMin = new Vector2(1, 0);
                stripe.anchorMax = new Vector2(1, 1);
                stripe.pivot = new Vector2(1, 0.5f);
                stripe.sizeDelta = new Vector2(4, -24);
                stripe.anchoredPosition = new Vector2(-8 - i * 5, 0);
            }
            var shelf = Panel(top, "Bookcase", new Color(0.141f, 0.110f, 0.086f, 1f));
            shelf.anchorMin = new Vector2(0.68f, 0.14f);
            shelf.anchorMax = new Vector2(0.95f, 0.86f);
            shelf.offsetMin = shelf.offsetMax = Vector2.zero;
            var shelfButton = shelf.gameObject.AddComponent<Button>();
            shelfButton.targetGraphic = shelf.GetComponent<Image>();
            shelfButton.transition = Selectable.Transition.None;
            shelfButton.onClick.AddListener(OpenShelf);
            for (var row = 0; row < 3; row++)
            {
                var line = Panel(shelf, "shelf", new Color(0.84f, 0.81f, 0.76f, 0.7f));
                line.anchorMin = line.anchorMax = new Vector2(0.12f, 0.28f + row * 0.22f);
                line.pivot = new Vector2(0, 0.5f);
                line.sizeDelta = new Vector2(72, 2);
                for (var bookIndex = 0; bookIndex < 3; bookIndex++)
                {
                    var spine = Panel(shelf, "spine", bookIndex == 1 ? Ink : bookIndex == 2 ? Muted : Cream);
                    spine.anchorMin = spine.anchorMax = new Vector2(0.16f + bookIndex * 0.22f, 0.30f + row * 0.22f);
                    spine.pivot = new Vector2(0.5f, 0);
                    spine.sizeDelta = new Vector2(8, 28);
                }
            }
            var caption = TextOf(shelf, "これまでの号", gothic, 11, new Color(0.84f, 0.81f, 0.76f, 1f));
            caption.alignment = TextAnchor.LowerCenter;
            caption.rectTransform.anchorMin = new Vector2(0, 0);
            caption.rectTransform.anchorMax = new Vector2(1, 0);
            caption.rectTransform.pivot = new Vector2(0.5f, 0);
            caption.rectTransform.sizeDelta = new Vector2(-8, 18);
            caption.rectTransform.anchoredPosition = new Vector2(0, 6);
            foreach (var graphic in book.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.gameObject == book.gameObject;
            foreach (var graphic in shelf.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.gameObject == shelf.gameObject;
            scene.GetComponent<Image>().raycastTarget = false;
            top.GetComponent<Image>().raycastTarget = false;
            window.GetComponent<Image>().raycastTarget = false;
        }

        void BuildToday()
        {
            Sheet(state.PageTitle, "left", body =>
            {
                InkLine(body, "足元。湿っているはず");
            }, "現場へ", EnterField, "閉じる", CloseBook);
        }

        void BuildThin()
        {
            Sheet("木曜・4日目", "left", body =>
            {
                InkLine(body, "手掛かりは薄い。異常があれば記録を");
            }, "現場へ", EnterField, "閉じる", CloseBook);
        }

        void BuildPaste()
        {
            Sheet(state.PageTitle, null, body =>
            {
                Photo(body, state.ShotTrace ? state.SerialLabel() : "床だけ", state.ShotTrace);
                PencilField(body);
                if (state.ShotTrace) InkLine(body, "近い。ページに残して");
            }, "この一文で残す", SaveLine, null, null);
        }

        void BuildScoop()
        {
            Sheet(state.PageTitle, null, body =>
            {
                if (state.Saved || state.ShotTrace) Photo(body, state.SerialLabel(), true);
                else EmptyPhoto(body);
                PencilField(body);
                Scrap(body);
            }, "この一文で残す", SaveLine, null, null);
        }

        void BuildAfter()
        {
            var free = state.FreeLeft && !state.DayClosed && !state.Thin;
            Sheet(state.PageTitle, "left", body =>
            {
                if (state.ShotTrace || state.Saved)
                    Photo(body, state.ShotTrace ? state.SerialLabel() : "床だけ", state.ShotTrace);
                var line = TextOf(body, state.Pencil, gothic, 16, Pencil);
                Preferred(line.gameObject, 28);
                if (state.ShotTrace) InkLine(body, "近い。ページに残して");
                if (state.HasScrap) Scrap(body);
            }, free ? "自由取材を続ける" : null, free ? EnterFree : null, "閉じる", CloseBook);
        }

        void BuildBlank()
        {
            Sheet(state.PageTitle, null, body =>
            {
                var stain = Panel(body, "stain", new Color(0.59f, 0.44f, 0.25f, 0.28f));
                Preferred(stain.gameObject, 18);
                stain.sizeDelta = new Vector2(48, 18);
                if (state.DayClosed)
                {
                    var line = TextOf(body, state.Pencil, gothic, 16, Pencil);
                    Preferred(line.gameObject, 28);
                }
                else PencilField(body);
            }, "ページを閉じる", ClosePage, null, null);
        }

        void BuildWeek()
        {
            var pages = state.PastPages();
            var index = Mathf.Clamp(state.Page, 0, pages.Count - 1);
            var item = pages[index];
            Sheet(item.Title, "right", body =>
            {
                Photo(body, item.Photo, true);
                var line = TextOf(body, item.Pencil, gothic, 16, Pencil);
                Preferred(line.gameObject, 48);
                InkLine(body, item.Ink);
                if (item.Scrap) Scrap(body);
            }, null, null, null, null);
        }

        void BuildSunday()
        {
            Sheet("日曜", null, body =>
            {
                if (state.Replaced()) StrikeText(body, NotebookState.Provisional, 13, Muted);
                if (state.Editing)
                {
                    Field(body, state.Headline, "", mincho, 20, Pencil, 42, value =>
                    {
                        state.Headline = value;
                    });
                }
                else if (state.Replaced())
                {
                    var headline = TextOf(body, state.Headline, mincho, 20, Pencil);
                    Preferred(headline.gameObject, 56);
                }
                else InkLine(body, state.Headline);
                Photo(body, "リードにする写真", true);
                var leads = new GameObject("Leads", typeof(RectTransform)).GetComponent<RectTransform>();
                leads.SetParent(body, false);
                var row = leads.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.spacing = 8;
                row.childControlWidth = false;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;
                Preferred(leads.gameObject, 36);
                string[] days = { "月", "火", "水" };
                for (var i = 0; i < days.Length; i++)
                {
                    var index = i;
                    var button = ButtonOf(leads, days[i], () =>
                    {
                        state.Lead = index;
                        RequestRefresh();
                    }, new Color(0, 0, 0, 0), state.Lead == i ? Pencil : Muted, gothic, 16);
                    var element = button.gameObject.AddComponent<LayoutElement>();
                    element.preferredWidth = 48;
                    element.preferredHeight = 32;
                }
                var sum = TextOf(body, "月、指は四本。火、壁際まで。木は痕跡なし。金、向きが外へ変わった。", gothic, 14, Pencil);
                Preferred(sum.gameObject, 48);
                var kicker = TextOf(body, "短報", gothic, 11, Muted);
                Preferred(kicker.gameObject, 16);
                var shortLine = TextOf(body, "本棚の人型。関係は不明", gothic, 15, Pencil);
                Preferred(shortLine.gameObject, 24);
            }, "この号を刷る", PrintIssue, "見出しを書き直す", ToggleRewrite);
            if (state.Rare)
                LayoutButton(screenRoot.GetChild(0) as RectTransform, "号外として一面へ", OpenExtra, new Color(0, 0, 0, 0), Quiet, false);
        }

        void BuildExtra()
        {
            Sheet("号外", null, body =>
            {
                var kicker = TextOf(body, "一面", gothic, 11, Muted);
                Preferred(kicker.gameObject, 16);
                Photo(body, "本棚の人型", false, true);
                Field(body, state.ScoopHeadline, "見出しは、ここで付ける", gothic, 16, Pencil, 42, value => state.ScoopHeadline = value);
                var mid = TextOf(body, "中面へ回す連載", gothic, 11, Muted);
                Preferred(mid.gameObject, 18);
                var serial = TextOf(body, state.PrintedHeadline(), mincho, 16, Quiet);
                Preferred(serial.gameObject, 48);
            }, "この組みで刷る", PrintExtra, "一面を戻す", () =>
            {
                state.Screen = NotebookScreen.Sunday;
                RequestRefresh();
            });
        }

        void BuildIssue()
        {
            var sheet = Panel(screenRoot, "Issue", News);
            Stretch(sheet, 0, 0, 0, 0);
            var layout = sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 8);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var mast = TextOf(sheet, "オカルト新聞部", mincho, 16, Pencil);
            mast.alignment = TextAnchor.MiddleCenter;
            Preferred(mast.gameObject, 24);
            var archive = state.Reading >= 0 && state.Reading < NotebookState.Archive.Length
                ? NotebookState.Archive[state.Reading]
                : null;
            var date = TextOf(sheet, archive != null ? archive.Number + "　" + archive.Span : "第3号　今週　月–日", gothic, 12, Muted);
            date.alignment = TextAnchor.MiddleCenter;
            Preferred(date.gameObject, 18);
            var rule = Panel(sheet, "rule", Pencil);
            Preferred(rule.gameObject, 4);
            var body = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(sheet, false);
            var bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.spacing = 8;
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandHeight = false;
            bodyLayout.childForceExpandWidth = true;
            var flex = body.gameObject.AddComponent<LayoutElement>();
            flex.flexibleHeight = 1;
            var names = new[] { "月曜の足跡", "壁際までの足跡", "玄関の足跡" };
            if (archive != null)
            {
                var head = TextOf(body, archive.Headline, mincho, 20, Pencil);
                Preferred(head.gameObject, 64);
                Photo(body, archive.Photo, true);
                var copy = TextOf(body, archive.Body, gothic, 14, Pencil);
                Preferred(copy.gameObject, 72);
                var kicker = TextOf(body, "短報", gothic, 11, Muted);
                Preferred(kicker.gameObject, 16);
                var shortLine = TextOf(body, archive.Brief, gothic, 14, Pencil);
                Preferred(shortLine.gameObject, 24);
            }
            else if (state.FrontIsScoop)
            {
                var kicker = TextOf(body, "一面", gothic, 11, Muted);
                Preferred(kicker.gameObject, 16);
                var head = TextOf(body, string.IsNullOrWhiteSpace(state.ScoopHeadline) ? "未分類" : state.ScoopHeadline.Trim(), mincho, 20, Pencil);
                Preferred(head.gameObject, 56);
                Photo(body, "本棚の人型", false, true);
                var mid = TextOf(body, "中面", gothic, 11, Muted);
                Preferred(mid.gameObject, 16);
                var serial = TextOf(body, state.PrintedHeadline(), mincho, 18, Pencil);
                Preferred(serial.gameObject, 52);
                var copy = TextOf(body, "月曜、足跡が三つ。火曜は同じ歩幅。木曜は痕跡なし。金曜、向きが外へ変わった。", gothic, 14, Pencil);
                Preferred(copy.gameObject, 64);
            }
            else
            {
                var head = TextOf(body, state.PrintedHeadline(), mincho, 20, Pencil);
                Preferred(head.gameObject, 64);
                Photo(body, names[Mathf.Clamp(state.Lead, 0, 2)], true);
                var copy = TextOf(body, "月曜、足跡が三つ。火曜は同じ歩幅。木曜は痕跡なし。金曜、向きが外へ変わった。", gothic, 14, Pencil);
                Preferred(copy.gameObject, 64);
                var kicker = TextOf(body, "短報", gothic, 11, Muted);
                Preferred(kicker.gameObject, 16);
                var shortLine = TextOf(body, "本棚の人型。関係は不明。", gothic, 14, Pencil);
                Preferred(shortLine.gameObject, 24);
            }
            var shelf = ButtonOf(sheet, "これまでの号", OpenShelf, new Color(0, 0, 0, 0), Quiet, gothic, 14);
            Preferred(shelf.gameObject, 32);
            var hideHome = state.IssueFrom == "shelf" && state.ShelfEntry == "cover";
            if (!hideHome)
            {
                var home = ButtonOf(sheet, "手帳に戻る", () =>
                {
                    state.Screen = NotebookScreen.Cover;
                    RequestRefresh();
                }, new Color(0, 0, 0, 0), Quiet, gothic, 14);
                Preferred(home.gameObject, 32);
            }
        }

        void BuildShelf()
        {
            Sheet("これまでの号", null, body =>
            {
                var kicker = TextOf(body, "バックナンバー", gothic, 13, Muted);
                Preferred(kicker.gameObject, 20);
                if (state.Printed)
                {
                    var headline = state.FrontIsScoop
                        ? (string.IsNullOrWhiteSpace(state.ScoopHeadline) ? "未分類" : state.ScoopHeadline.Trim())
                        : state.PrintedHeadline();
                    ShelfRow(body, "第3号　今週　月–日", headline, () =>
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
                    ShelfRow(body, issue.Number + "　" + issue.Span, issue.Headline, () =>
                    {
                        state.Reading = index;
                        state.IssueFrom = "shelf";
                        state.Screen = NotebookScreen.Issue;
                        RequestRefresh();
                    });
                }
            }, null, null, "戻る", () =>
            {
                state.Screen = state.ShelfEntry == "issue" ? NotebookScreen.Issue :
                    state.ShelfEntry == "sunday" ? NotebookScreen.Sunday : NotebookScreen.Cover;
                RequestRefresh();
            });
        }

        void BuildField()
        {
            var view = Panel(screenRoot, "Field", new Color(0.078f, 0.071f, 0.063f, 1f));
            Stretch(view, 0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            world = new GameObject("World", typeof(RectTransform)).GetComponent<RectTransform>();
            world.SetParent(view, false);
            world.anchorMin = world.anchorMax = new Vector2(0.5f, 0.45f);
            world.sizeDelta = new Vector2(680, 980);
            var wall = Panel(world, "Wall", new Color(0.16f, 0.15f, 0.14f, 1f));
            wall.anchorMin = new Vector2(0, 0.48f);
            wall.anchorMax = Vector2.one;
            wall.offsetMin = Vector2.zero;
            wall.offsetMax = Vector2.zero;
            var window = Panel(wall, "Window", new Color(0.72f, 0.80f, 0.84f, 1f));
            window.anchorMin = window.anchorMax = new Vector2(0.42f, 0.55f);
            window.sizeDelta = new Vector2(92, 118);
            Panel(window, "v", new Color(0.10f, 0.09f, 0.086f)).sizeDelta = new Vector2(4, 118);
            var hbar = Panel(window, "h", new Color(0.10f, 0.09f, 0.086f));
            hbar.sizeDelta = new Vector2(92, 4);
            var floor = Panel(world, "Floor", new Color(0.45f, 0.39f, 0.33f, 1f));
            floor.anchorMin = Vector2.zero;
            floor.anchorMax = new Vector2(1, 0.48f);
            floor.offsetMin = Vector2.zero;
            floor.offsetMax = Vector2.zero;
            var floorImage = floor.GetComponent<Image>();
            floorImage.sprite = ruledSprite;
            floorImage.type = Image.Type.Tiled;
            if (!state.FreeRoam && !state.Thin)
            {
                var prints = new GameObject("Prints", typeof(RectTransform)).GetComponent<RectTransform>();
                prints.SetParent(floor, false);
                prints.anchorMin = prints.anchorMax = new Vector2(0.5f, 0.62f);
                prints.sizeDelta = new Vector2(280, 120);
                feet = new[]
                {
                    PlaceFoot(prints, -70, 10, -18f, state.Focused),
                    PlaceFoot(prints, 10, 24, -6f, state.Focused),
                    PlaceFoot(prints, 86, 0, 8f, state.Focused)
                };
            }
            if (state.FreeRoam || state.Thin)
            {
                var bookcase = Panel(wall, "Shelf", new Color(0.04f, 0.035f, 0.03f, 0.65f));
                bookcase.anchorMin = new Vector2(0.62f, 0);
                bookcase.anchorMax = new Vector2(0.86f, 0.92f);
                bookcase.offsetMin = Vector2.zero;
                bookcase.offsetMax = Vector2.zero;
                var outline = bookcase.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.91f, 0.86f, 0.78f, 0.7f);
                outline.effectDistance = new Vector2(1, -1);
                for (var i = 0; i < 3; i++)
                {
                    var shelf = Panel(bookcase, "shelf", new Color(0.91f, 0.86f, 0.78f, 0.55f));
                    shelf.anchorMin = new Vector2(0.08f, 0.22f + i * 0.22f);
                    shelf.anchorMax = new Vector2(0.92f, 0.22f + i * 0.22f);
                    shelf.sizeDelta = new Vector2(0, 2);
                }
                var figure = Panel(wall, "Figure", new Color(0.84f, 0.88f, 0.91f, 0.92f));
                figure.anchorMin = figure.anchorMax = new Vector2(0.66f, 0.18f);
                figure.sizeDelta = new Vector2(28, 150);
                figure.GetComponent<Image>().sprite = circle;
                figure.GetComponent<Image>().type = Image.Type.Simple;
            }
            brackets = new GameObject("Brackets", typeof(RectTransform));
            brackets.transform.SetParent(view, false);
            var bracketRt = brackets.GetComponent<RectTransform>();
            Stretch(bracketRt, 0, 0, 0, 0);
            Corner(bracketRt, new Vector2(0, 1), new Vector2(18, -54), true, true);
            Corner(bracketRt, new Vector2(1, 1), new Vector2(-18, -54), false, true);
            Corner(bracketRt, new Vector2(0, 0), new Vector2(18, 176), true, false);
            Corner(bracketRt, new Vector2(1, 0), new Vector2(-18, 176), false, false);
            brackets.SetActive(state.Focused);
            var placeLabel = state.FreeRoam ? "手帳へ" : state.PageTitle;
            var place = TextOf(view, state.FreeRoam ? state.PageTitle : placeLabel, gothic, 12, Cream);
            place.rectTransform.anchorMin = new Vector2(0, 1);
            place.rectTransform.anchorMax = new Vector2(0, 1);
            place.rectTransform.pivot = new Vector2(0, 1);
            place.rectTransform.sizeDelta = new Vector2(160, 28);
            place.rectTransform.anchoredPosition = new Vector2(14, -10);
            if (state.FreeRoam)
            {
                var back = place.gameObject.AddComponent<Button>();
                back.onClick.AddListener(() =>
                {
                    state.Screen = NotebookScreen.After;
                    RequestRefresh();
                });
            }
            var slip = Panel(view, "Slip", Slip);
            slip.anchorMin = new Vector2(0, 0);
            slip.anchorMax = new Vector2(1, 0);
            slip.pivot = new Vector2(0, 0);
            slip.offsetMin = new Vector2(14, 96);
            slip.offsetMax = new Vector2(-96, 154);
            slip.localRotation = Quaternion.Euler(0, 0, 0.7f);
            slipText = TextOf(slip, SlipString(), mincho, 14, Ink, FontStyle.Italic);
            Stretch(slipText.rectTransform, 8, 8, 6, 4);
            var shutter = Panel(view, "Shutter", new Color(0, 0, 0, 0));
            shutter.anchorMin = shutter.anchorMax = new Vector2(0.5f, 0);
            shutter.sizeDelta = new Vector2(64, 64);
            shutter.anchoredPosition = new Vector2(0, 46);
            var ring = shutter.gameObject.AddComponent<Outline>();
            ring.effectColor = Cream;
            ring.effectDistance = new Vector2(2, -2);
            var cap = Panel(shutter, "cap", Cream);
            cap.anchorMin = cap.anchorMax = new Vector2(0.5f, 0.5f);
            cap.sizeDelta = new Vector2(46, 46);
            cap.GetComponent<Image>().sprite = circle;
            shutter.gameObject.AddComponent<Button>().onClick.AddListener(Shutter);
            var end = ButtonOf(view, "今日はここまで", EndDay, new Color(0, 0, 0, 0), Cream, gothic, 12);
            var endRt = end.GetComponent<RectTransform>();
            endRt.anchorMin = new Vector2(1, 0);
            endRt.anchorMax = new Vector2(1, 0);
            endRt.pivot = new Vector2(1, 0);
            endRt.sizeDelta = new Vector2(120, 36);
            endRt.anchoredPosition = new Vector2(-8, 28);
            flash = Panel(view, "Flash", new Color(1, 1, 1, 0)).GetComponent<Image>();
            Stretch(flash.rectTransform, 0, 0, 0, 0);
            flash.raycastTarget = false;
            var trigger = view.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            Vector2 origin = Vector2.zero;
            down.callback.AddListener(data => origin = ((PointerEventData)data).position);
            trigger.triggers.Add(down);
            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(data =>
            {
                var delta = ((PointerEventData)data).delta;
                state.LookX = Mathf.Clamp(state.LookX - delta.x / 220f, -1f, 1f);
                state.LookY = Mathf.Clamp(state.LookY + delta.y / 240f, 0f, 1f);
                ApplyLook();
            });
            trigger.triggers.Add(drag);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(data =>
            {
                var delta = ((PointerEventData)data).position - origin;
                if (state.FreeRoam && delta.y < -110f && Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
                {
                    state.Screen = NotebookScreen.After;
                    RequestRefresh();
                }
                else HighlightRail();
            });
            trigger.triggers.Add(up);
            foreach (var image in view.GetComponentsInChildren<Graphic>(true))
            {
                var ownedByButton = image.GetComponent<Button>() != null || image.GetComponentInParent<Button>() != null;
                image.raycastTarget = ownedByButton || image.gameObject == view.gameObject;
            }
            ApplyLook();
        }

        void Sheet(string title, string edge, System.Action<RectTransform> body, string primary, System.Action primaryAction, string quiet, System.Action quietAction)
        {
            var sheet = Panel(screenRoot, "Sheet", Color.white);
            Stretch(sheet, 0, 0, 0, 0);
            var paperImage = sheet.GetComponent<Image>();
            paperImage.sprite = ruledSprite;
            paperImage.type = Image.Type.Tiled;
            var layout = sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 14, 8);
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var header = new GameObject("Header", typeof(RectTransform)).GetComponent<RectTransform>();
            header.SetParent(sheet, false);
            var headerRow = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerRow.childControlWidth = true;
            headerRow.childControlHeight = true;
            headerRow.childForceExpandWidth = true;
            var left = TextOf(header, "オカルト新聞部", gothic, 12, Muted);
            left.alignment = TextAnchor.MiddleLeft;
            var right = TextOf(header, title, gothic, 12, Muted);
            right.alignment = TextAnchor.MiddleRight;
            Preferred(header.gameObject, 22);
            var paper = new GameObject("Paper", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            paper.SetParent(sheet, false);
            paper.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var paperLayout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            paperLayout.padding = new RectOffset(edge == "left" ? 18 : 8, edge == "right" ? 18 : 8, 8, 8);
            paperLayout.spacing = 8;
            paperLayout.childAlignment = TextAnchor.UpperLeft;
            paperLayout.childControlWidth = true;
            paperLayout.childControlHeight = true;
            paperLayout.childForceExpandWidth = true;
            paperLayout.childForceExpandHeight = false;
            var flex = paper.gameObject.AddComponent<LayoutElement>();
            flex.flexibleHeight = 1;
            if (edge != null)
            {
                var bar = Panel(paper, "edge", new Color(0.85f, 0.80f, 0.71f, 0.9f));
                bar.anchorMin = edge == "left" ? new Vector2(0, 0) : new Vector2(1, 0);
                bar.anchorMax = edge == "left" ? new Vector2(0, 1) : new Vector2(1, 1);
                bar.pivot = new Vector2(edge == "left" ? 0 : 1, 0.5f);
                bar.sizeDelta = new Vector2(8, 0);
                bar.anchoredPosition = Vector2.zero;
                var ignore = bar.gameObject.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
            }
            var swipe = paper.gameObject.AddComponent<EventTrigger>();
            Vector2 origin = Vector2.zero;
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(data => origin = ((PointerEventData)data).position);
            swipe.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(data =>
            {
                var delta = ((PointerEventData)data).position - origin;
                if (Mathf.Abs(delta.x) < 56f || Mathf.Abs(delta.x) < Mathf.Abs(delta.y)) return;
                if (delta.x > 0) OlderPage();
                else NewerPage();
            });
            swipe.triggers.Add(up);
            body(paper);
            if (primary != null) LayoutButton(sheet, primary, primaryAction, Desk, Cream, true);
            if (quiet != null) LayoutButton(sheet, quiet, quietAction, new Color(0, 0, 0, 0), Quiet, false);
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

        void ClosePage()
        {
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
            if (state.Taking) return;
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
            else if (!state.FreeRoam && !state.Thin)
            {
                state.ShotTrace = trace;
                state.Screen = NotebookScreen.Paste;
            }
            else
            {
                state.ShotTrace = false;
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

        void ShelfRow(RectTransform body, string span, string headline, System.Action open)
        {
            var button = ButtonOf(body, span + "\n" + headline, open, new Color(0, 0, 0, 0), Pencil, mincho, 16);
            button.GetComponentInChildren<Text>().alignment = TextAnchor.UpperLeft;
            Preferred(button.gameObject, 72);
        }

        void OpenShelf()
        {
            var from = state.Screen;
            if (from == NotebookScreen.Cover || from == NotebookScreen.Sunday)
                state.ShelfEntry = from == NotebookScreen.Cover ? "cover" : "sunday";
            else if (from == NotebookScreen.Issue && !(state.IssueFrom == "shelf" && (state.ShelfEntry == "cover" || state.ShelfEntry == "sunday")))
                state.ShelfEntry = "issue";
            state.Screen = NotebookScreen.Shelf;
            if (state.PageTitle == null || !state.PageTitle.StartsWith("第")) state.PageTitle = "第1週";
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
            if (slipText != null) slipText.text = SlipString();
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
            if (state.Thin) return "手掛かりは薄い。異常があれば記録を";
            if (state.Hinted || state.Focused) return "足元。湿っているはず\nもう少し、手前";
            return "足元。湿っているはず";
        }

        void ApplyLook()
        {
            if (world == null) return;
            var focus = !state.FreeRoam && !state.Thin && state.TraceInFrame();
            state.Focused = focus;
            if (focus) state.Hinted = true;
            world.anchoredPosition = new Vector2(-state.LookX * 90f, state.LookY * 40f);
            world.localScale = Vector3.one * (0.94f + state.LookY * 0.9f);
            if (brackets != null) brackets.SetActive(focus);
            if (feet != null)
            {
                var sprite = focus ? footNear : footFar;
                var size = focus ? new Vector2(54, 78) : new Vector2(36, 52);
                foreach (var foot in feet)
                {
                    if (foot == null) continue;
                    foot.sprite = sprite;
                    foot.rectTransform.sizeDelta = size;
                }
            }
            if (slipText != null) slipText.text = SlipString();
            HighlightRail();
        }

        void InkLine(RectTransform parent, string value)
        {
            var text = TextOf(parent, value, mincho, 18, Ink, FontStyle.Italic);
            Preferred(text.gameObject, Mathf.Max(28, text.preferredHeight + 6));
        }

        void StrikeText(RectTransform parent, string value, int size, Color color)
        {
            var text = TextOf(parent, value, mincho, size, color);
            Preferred(text.gameObject, size + 8);
            var bar = Panel(text.rectTransform, "strike", color);
            bar.anchorMin = new Vector2(0, 0.5f);
            bar.anchorMax = new Vector2(0, 0.5f);
            bar.pivot = new Vector2(0, 0.5f);
            bar.sizeDelta = new Vector2(Mathf.Max(40, text.preferredWidth), 1);
        }

        void Photo(RectTransform parent, string caption, bool footprints, bool figure = false)
        {
            var block = new GameObject("Photo", typeof(RectTransform)).GetComponent<RectTransform>();
            block.SetParent(parent, false);
            var layout = block.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var art = Panel(block, "art", new Color(0.906f, 0.875f, 0.816f, 1f));
            Preferred(art.gameObject, 108);
            if (figure)
            {
                var shape = Panel(art, "figure", new Color(0.55f, 0.53f, 0.49f, 1f));
                shape.anchorMin = shape.anchorMax = new Vector2(0.5f, 0.45f);
                shape.sizeDelta = new Vector2(28, 78);
                shape.GetComponent<Image>().sprite = circle;
            }
            else if (footprints)
            {
                PlaceFoot(art, -36, 0, -12, true);
                PlaceFoot(art, 8, 8, 0, true);
                PlaceFoot(art, 48, -4, 10, true);
            }
            var cap = TextOf(block, caption, gothic, 12, Quiet);
            Preferred(cap.gameObject, 18);
            Preferred(block.gameObject, 132);
        }

        void EmptyPhoto(RectTransform parent)
        {
            var art = Panel(parent, "empty", new Color(0.97f, 0.945f, 0.902f, 1f));
            Preferred(art.gameObject, 88);
        }

        void Scrap(RectTransform parent)
        {
            var box = new GameObject("Scrap", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            box.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.72f, 0.67f, 0.59f, 1f);
            outline.effectDistance = new Vector2(1, -1);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 6, 6);
            layout.spacing = 4;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            var tag = TextOf(box, "未分類", gothic, 11, Muted);
            Preferred(tag.gameObject, 16);
            var line = TextOf(box, "本棚の端に、人の形", gothic, 15, Pencil);
            Preferred(line.gameObject, 22);
            InkLine(box, "これは頼んでいない");
            Preferred(box.gameObject, 90);
        }

        void PencilField(RectTransform parent)
        {
            Field(parent, state.Pencil, "一行だけ", gothic, 16, Pencil, 48, value => state.Pencil = value);
        }

        Image PlaceFoot(RectTransform parent, float x, float y, float angle, bool detailed)
        {
            var image = new GameObject("foot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = detailed ? footNear : footFar;
            image.color = Color.white;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = detailed ? new Vector2(54, 78) : new Vector2(36, 52);
            rt.anchoredPosition = new Vector2(x, y);
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            return image;
        }

        void Corner(RectTransform parent, Vector2 anchor, Vector2 pos, bool left, bool top)
        {
            var root = new GameObject("corner", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = anchor;
            root.sizeDelta = new Vector2(18, 18);
            root.anchoredPosition = pos;
            var h = Panel(root, "h", new Color(0.906f, 0.863f, 0.776f, 1f));
            h.anchorMin = new Vector2(left ? 0 : 0, top ? 1 : 0);
            h.anchorMax = new Vector2(1, top ? 1 : 0);
            h.pivot = new Vector2(0.5f, top ? 1 : 0);
            h.sizeDelta = new Vector2(0, 2);
            h.anchoredPosition = Vector2.zero;
            var v = Panel(root, "v", new Color(0.906f, 0.863f, 0.776f, 1f));
            v.anchorMin = new Vector2(left ? 0 : 1, 0);
            v.anchorMax = new Vector2(left ? 0 : 1, 1);
            v.pivot = new Vector2(left ? 0 : 1, 0.5f);
            v.sizeDelta = new Vector2(2, 0);
            v.anchoredPosition = Vector2.zero;
        }

        RectTransform QuietButton(RectTransform parent, string label, System.Action action, Color color, float bottom)
        {
            var button = ButtonOf(parent, label, action, new Color(0, 0, 0, 0), color, gothic, 13);
            var rt = button.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 32);
            rt.anchoredPosition = new Vector2(0, bottom);
            return rt;
        }

        void LayoutButton(RectTransform parent, string label, System.Action action, Color bg, Color fg, bool solid)
        {
            var button = ButtonOf(parent, label, action, bg, fg, solid ? mincho : gothic, solid ? 16 : 14);
            Preferred(button.gameObject, solid ? 46 : 32);
        }

        Button ButtonOf(RectTransform parent, string label, System.Action action, Color bg, Color fg, Font font, int size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = bg;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            var text = TextOf(go.GetComponent<RectTransform>(), label, font, size, fg);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            Stretch(text.rectTransform, 6, 6, 2, 2);
            return button;
        }

        InputField Field(RectTransform parent, string value, string placeholder, Font font, int size, Color color, int limit, UnityEngine.Events.UnityAction<string> changed)
        {
            var go = new GameObject("Input", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            Preferred(go, size + 18);
            var input = go.GetComponent<InputField>();
            var text = TextOf(go.GetComponent<RectTransform>(), "", font, size, color);
            Stretch(text.rectTransform, 0, 0, 2, 4);
            text.supportRichText = false;
            var ph = TextOf(go.GetComponent<RectTransform>(), placeholder, font, size, Muted);
            Stretch(ph.rectTransform, 0, 0, 2, 4);
            input.textComponent = text;
            input.placeholder = ph;
            input.text = value ?? "";
            input.characterLimit = limit;
            input.lineType = InputField.LineType.SingleLine;
            input.onValueChanged.AddListener(changed);
            var line = Panel(go.GetComponent<RectTransform>(), "underline", new Color(0.16f, 0.15f, 0.14f, 0.35f));
            line.anchorMin = new Vector2(0, 0);
            line.anchorMax = new Vector2(1, 0);
            line.pivot = new Vector2(0.5f, 0);
            line.sizeDelta = new Vector2(0, 1);
            line.GetComponent<Image>().raycastTarget = false;
            return input;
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

        static Sprite MakeCircle(int size, bool filled)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var center = (size - 1) * 0.5f;
            var radius = center - 1f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - center;
                var dy = y - center;
                var dist = Mathf.Sqrt(dx * dx + dy * dy);
                var alpha = filled ? (dist <= radius ? 1f : 0f) : (dist <= radius && dist >= radius - 3f ? 1f : 0f);
                pixels[y * size + x] = new Color(1, 1, 1, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        static Sprite MakeFoot(bool toes)
        {
            const int w = 64;
            const int h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            void Dot(int cx, int cy, int rx, int ry, byte alpha, bool ring)
            {
                for (var y = cy - ry - 1; y <= cy + ry + 1; y++)
                for (var x = cx - rx - 1; x <= cx + rx + 1; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    var nx = (x - cx) / (float)rx;
                    var ny = (y - cy) / (float)ry;
                    var d = nx * nx + ny * ny;
                    byte a = 0;
                    if (!ring && d <= 1f) a = alpha;
                    if (ring && d <= 1f && d >= 0.62f) a = alpha;
                    if (a == 0) continue;
                    var i = y * w + x;
                    if (pixels[i].a < a) pixels[i] = new Color32(20, 26, 36, a);
                }
            }
            Dot(32, 40, 16, 26, 230, true);
            Dot(32, 40, 14, 23, 50, false);
            if (toes)
            {
                Dot(16, 74, 4, 4, 230, true);
                Dot(26, 80, 4, 4, 230, true);
                Dot(38, 80, 4, 4, 230, true);
                Dot(48, 73, 4, 4, 230, true);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
        }

        static Texture2D MakeRuled()
        {
            var tex = new Texture2D(4, 32, TextureFormat.RGBA32, false);
            var pixels = new Color[4 * 32];
            var paper = new Color(0.953f, 0.925f, 0.875f, 1f);
            var line = new Color(0.35f, 0.27f, 0.16f, 0.18f);
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 4; x++)
                pixels[y * 4 + x] = y == 31 ? line : paper;
            tex.SetPixels(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }
    }
}
