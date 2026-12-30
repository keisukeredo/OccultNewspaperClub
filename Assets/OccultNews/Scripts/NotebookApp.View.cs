using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OccultNews
{
    // Drawing helpers. Coordinates follow the 390x844 design frame, origin top-left, y down.
    public partial class NotebookApp
    {
        const float W = 390, H = 844;
        const string Club = "オカルト新聞部";

        static readonly Color Paper = Hex(0xf1f1ed);
        static readonly Color Ink = Hex(0x211f22);
        static readonly Color Pen = Hex(0x3a3a3e);
        static readonly Color Yellow = Hex(0xe0b23c);
        static readonly Color Ghost = Hex(0x6b2b8c);
        static readonly Color GhostLight = Hex(0xd6b6f4);
        static readonly Color Muted = Hex(0x5c5c60);
        static readonly Color Desk = Hex(0x30343a);
        static readonly Color White = Hex(0xfbfbf8);
        static readonly Color News = Hex(0xf4f4f0);
        static readonly Color Night = Hex(0x121214);

        static Font regular, bold, mincho;
        static Sprite disc, ring, soft, gutter;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        static Color Hex(int v, float a = 1) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, a);

        static void EnsureAssets()
        {
            if (regular == null) regular = LoadFont("BIZUDPGothic-Regular");
            if (bold == null) bold = LoadFont("BIZUDPGothic-Bold");
            if (mincho == null) mincho = LoadFont("ZenOldMincho-Bold");
            if (disc == null) disc = MakeSprite(128, (x, y) => Mathf.Clamp01(63.5f - Mathf.Sqrt(x * x + y * y)));
            if (ring == null) ring = MakeSprite(144, (x, y) => Mathf.Clamp01(3.5f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 68)));
            if (soft == null)
            {
                var t = MakeTexture(64, 64, (x, y) =>
                {
                    var dx = Mathf.Max(0, Mathf.Abs(x - 31.5f) - 8) / 24f;
                    var dy = Mathf.Max(0, Mathf.Abs(y - 31.5f) - 8) / 24f;
                    var d = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                    return d * d * (3 - 2 * d);
                });
                soft = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
            }
            if (gutter == null)
            {
                var t = MakeTexture(32, 4, (x, y) => Mathf.Pow(x / 31f, 2));
                gutter = Sprite.Create(t, new Rect(0, 0, 32, 4), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            }
        }

        static Font LoadFont(string name)
        {
            var f = Resources.Load<Font>("OccultUI/Fonts/" + name);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Texture2D Tex(string name)
        {
            if (!textures.TryGetValue(name, out var t) || t == null)
                textures[name] = t = Resources.Load<Texture2D>("OccultUI/" + name);
            return t;
        }

        static Texture2D MakeTexture(int w, int h, Func<int, int, float> alpha)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha(x, y))));
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Sprite MakeSprite(int n, Func<float, float, float> alpha)
        {
            var c = (n - 1) / 2f;
            return Sprite.Create(MakeTexture(n, n, (x, y) => alpha(x - c, y - c)), new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
        }

        // ---- primitives ----

        static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        static RectTransform Node(RectTransform parent, string name, float x = 0, float y = 0, float w = W, float h = H)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return Place(rt, x, y, w, h);
        }

        static T Add<T>(RectTransform parent, string name, float x, float y, float w, float h, Color c) where T : Graphic
        {
            var g = Node(parent, name, x, y, w, h).gameObject.AddComponent<T>();
            g.color = c;
            g.raycastTarget = false;
            return g;
        }

        static Image Box(RectTransform p, float x, float y, float w, float h, Color c, string name = "Box") => Add<Image>(p, name, x, y, w, h, c);

        static void Frame(RectTransform p, float x, float y, float w, float h, Color c, float t)
        {
            Box(p, x, y, w, t, c); Box(p, x, y + h - t, w, t, c);
            Box(p, x, y, t, h, c); Box(p, x + w - t, y, t, h, c);
        }

        static RawImage Pic(RectTransform p, string tex, float x, float y, float w, float h, Color? tint = null)
        {
            var img = Add<RawImage>(p, tex, x, y, w, h, tint ?? Color.white);
            img.texture = Tex(tex);
            return img;
        }

        static void Shadow(RectTransform p, float x, float y, float w, float h, float blur, float dy, float alpha)
        {
            var s = Box(p, x - blur / 2, y + dy - blur / 2, w + blur, h + blur, new Color(0, 0, 0, alpha), "Shadow");
            s.sprite = soft;
            s.type = Image.Type.Sliced;
            s.pixelsPerUnitMultiplier = 24f / blur;
        }

        static RectTransform Group(RectTransform p, string name, float cx, float cy, float degrees)
        {
            var outer = Node(p, name, cx, cy, 0, 0);
            outer.localRotation = Quaternion.Euler(0, 0, -degrees);
            return Node(outer, "Content", -cx, -cy);
        }

        static Button Click(Graphic g, Action action, bool feedback = true)
        {
            g.raycastTarget = true;
            var b = g.gameObject.AddComponent<Button>();
            b.targetGraphic = g;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (!feedback) b.transition = Selectable.Transition.None;
            else
            {
                var colors = b.colors;
                colors.highlightedColor = colors.selectedColor = Color.white;
                colors.pressedColor = new Color(.82f, .82f, .82f);
                b.colors = colors;
            }
            b.onClick.AddListener(() => action());
            return b;
        }

        static Button Hit(RectTransform p, string name, float x, float y, float w, float h, Action action) =>
            Click(Box(p, x, y, w, h, Color.clear, name), action, false);

        // ---- text ----

        static Text Label(RectTransform p, string value, float x, float y, float w, float h, int size, Color c,
            bool heavy = true, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Add<Text>(p, "Text", x, y, w, h, c);
            t.font = heavy ? bold : regular;
            t.fontSize = size;
            t.alignment = align;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = value;
            return t;
        }

        /// <summary>One line whose left, centre or right edge sits at x; y is the top of a 1.5em line.</summary>
        static Text Line(RectTransform p, float x, float y, string value, int size, Color c, bool heavy = true, int align = 0)
        {
            const float w = 400;
            var a = align < 0 ? TextAnchor.MiddleRight : align > 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            var left = align < 0 ? x - w : align > 0 ? x - w / 2 : x;
            return Label(p, value, left, y, w, size * 1.5f, size, c, heavy, a);
        }

        /// <summary>
        /// Fills the font atlas before the canvas rebuilds. A rebuild of the atlas in the middle of
        /// a canvas update can leave stale copies of text on screen.
        /// </summary>
        internal static void WarmFonts(Transform root)
        {
            var texts = root.GetComponentsInChildren<Text>();
            for (var pass = 0; pass < 2; pass++)
                foreach (var t in texts)
                    if (t.font != null && !string.IsNullOrEmpty(t.text))
                        t.cachedTextGenerator.Populate(t.text, t.GetGenerationSettings(t.rectTransform.rect.size));
        }

        static float Width(string value, int size)
        {
            bold.RequestCharactersInTexture(value, size);
            var w = 0f;
            foreach (var c in value)
                w += bold.GetCharacterInfo(c, out var g, size) ? g.advance : size;
            return w;
        }

        static VerticalText Vertical(RectTransform p, float right, float y, List<string> cols, float size, Color c,
            float step, float gap, bool heavy = true)
        {
            var v = Add<VerticalText>(p, "VerticalText", right - 200, y, 200, 800, c);
            v.Set(heavy ? bold : regular, cols, size, step, gap, c);
            return v;
        }

        static VerticalText Vertical(RectTransform p, float right, float y, string col, float size, Color c, float step) =>
            Vertical(p, right, y, new List<string> { col }, size, c, step, size * 1.6f);

        /// <summary>Fits free text into a vertical block and returns the columns' total height.</summary>
        static float VerticalBlock(RectTransform p, float x, float y, float w, float h, string value, float size, Color c,
            float lead = 1.15f, float spacing = 1.8f, bool heavy = true, bool sentences = true, bool centered = false)
        {
            value = Glyphs.Clean(value);
            if (value.Length == 0) return 0;
            // Prefer the largest text, but tighten spacing or shrink a little when that gives cleaner breaks.
            List<string> cols = null;
            float best = float.MaxValue, chosen = size, chosenLead = lead, chosenGap = spacing, first = 0;
            var tightLead = Mathf.Min(lead, 1.04f);
            var tightGap = Mathf.Min(spacing, 1.45f);
            var tried = new Dictionary<int, (List<string> cols, float cost, int length)>();
            for (var s = size; s >= 9; s -= 1)
            {
                if (first > 0 && s < first * 0.78f) break;
                var most = Mathf.Max(2, Mathf.FloorToInt((h - s * 0.2f) / (s * tightLead)));
                var usual = Mathf.Max(2, Mathf.FloorToInt((h - s * 0.2f) / (s * lead)));
                for (var max = most; max >= Mathf.Max(2, usual - 2); max--)
                {
                    if (!tried.TryGetValue(max, out var trial))
                    {
                        var wrapped = Glyphs.Wrap(value, max, sentences, out var cost);
                        tried[max] = trial = (wrapped, cost, InkLength(wrapped));
                    }
                    // A closing mark hangs in the corner of the character before it.
                    var l = trial.length <= usual ? lead : Mathf.Min(lead, (h - s * 0.2f) / (trial.length * s));
                    if (l < tightLead - 0.001f) continue;
                    var n = trial.cols.Count;
                    var g = n > 1 ? Mathf.Min(spacing, (w - s) / ((n - 1) * s)) : spacing;
                    if (g < tightGap - 0.001f) continue;
                    if (first == 0) first = s;
                    // Headlines read best in few columns; body text should stay large.
                    var score = sentences ? trial.cost + (first - s) * 3 + (lead - l) * 15 + (spacing - g) * 4
                        : trial.cost * 2 + (first - s) / first * 15 + (lead - l) * 15 + (spacing - g) * 4;
                    if (score >= best) continue;
                    best = score; cols = trial.cols; chosen = s; chosenLead = l; chosenGap = g;
                }
            }
            if (cols == null)
            {
                chosen = 9;
                cols = Glyphs.Wrap(value, Mathf.FloorToInt((h - chosen * 0.2f) / (chosen * lead)), sentences);
            }
            var used = (cols.Count - 1) * chosen * chosenGap + chosen;
            var right = centered ? x + (w + used) / 2 : x + w;
            Vertical(p, right, y, cols, chosen, c, chosen * chosenLead, chosen * chosenGap, heavy);
            return Longest(cols) * chosen * chosenLead;
        }

        static int InkLength(List<string> cols)
        {
            var n = 0;
            foreach (var col in cols)
                n = Mathf.Max(n, col.Length > 1 && Glyphs.IsPunct(col[col.Length - 1]) ? col.Length - 1 : col.Length);
            return n;
        }

        static int Longest(List<string> cols)
        {
            var n = 0;
            foreach (var col in cols) n = Mathf.Max(n, col.Length);
            return n;
        }

        static RawImage Inked(RectTransform p, float x, float y, string value, float size, InkStyle style, Font font = null)
        {
            var r = InkText.Render(font != null ? font : mincho, value, size, style);
            var img = Add<RawImage>(p, "Ink: " + value, x + r.Rect.x, y + r.Rect.y, r.Rect.width, r.Rect.height, Color.white);
            img.texture = r.Texture;
            return img;
        }

        static float Fit(string value, float size, float length, InkStyle style)
        {
            var len = InkText.Measure(value, size, style);
            return len > length ? Mathf.Floor(size * length / len) : size;
        }

        // ---- shared parts ----

        void DeskTop() => Pic(screenRoot, "desk", 0, 0, W, H);

        void Sheet(string tex, float bottom = 748)
        {
            DeskTop();
            Shadow(screenRoot, 12, 20, 366, bottom - 20, 14, 4, .75f);
            var img = Pic(screenRoot, tex, 12, 20, 366, bottom - 20);
            img.uvRect = new Rect(12 / W, 1 - bottom / H, 366 / W, (bottom - 20) / H);
        }

        /// <summary>Right-bound notebook: the gutter is on the right of today's page and on the left of a turned page.</summary>
        RectTransform Page(string title, bool turned = false, float bottom = 748)
        {
            Sheet("paper", bottom);
            var p = screenRoot;
            var g = Box(p, turned ? 18 : 342, 20, 30, bottom - 20, new Color(0, 0, 0, .32f), "Gutter");
            g.sprite = gutter;
            if (turned) g.rectTransform.localScale = new Vector3(-1, 1, 1);
            if (turned) g.rectTransform.anchoredPosition += new Vector2(30, 0);
            Box(p, turned ? 12 : 372, 20, 6, bottom - 20, Ink, "Binding");
            Box(p, 322, 20, 1.2f, bottom - 20, Hex(0xb9bcc0));

            var parts = (title ?? "").Split('・');
            Vertical(p, 362, 44, parts[0], 26, Ink, 29);
            if (parts.Length > 1)
            {
                var rest = parts[1];
                var y = 44 + parts[0].Length * 29 + 22;
                var digits = 0;
                while (digits < rest.Length && char.IsDigit(rest[digits])) digits++;
                if (digits > 0)
                {
                    Line(p, 347, y - 3, rest.Substring(0, digits), 18, Muted, true, 1);
                    y += 24;
                }
                Vertical(p, 356, y, rest.Substring(digits), 18, Muted, 20);
            }
            Vertical(p, 354, bottom - 128, Club, 13, Muted, 15);

            var swipe = Box(p, 12, 20, 366, bottom - 20, Color.clear, "Paper");
            swipe.raycastTarget = true;
            var trigger = swipe.gameObject.AddComponent<EventTrigger>();
            var origin = Vector2.zero;
            On(trigger, EventTriggerType.PointerDown, e => origin = e.position);
            On(trigger, EventTriggerType.PointerUp, e =>
            {
                var delta = e.position - origin;
                if (Mathf.Abs(delta.x) < 56f || Mathf.Abs(delta.x) < Mathf.Abs(delta.y)) return;
                if (delta.x > 0) OlderPage();
                else NewerPage();
            });
            return Node(p, "Body");
        }

        static void On(EventTrigger t, EventTriggerType type, Action<PointerEventData> fn)
        {
            var e = new EventTrigger.Entry { eventID = type };
            e.callback.AddListener(d => fn((PointerEventData)d));
            t.triggers.Add(e);
        }

        void Tab(string label, Action action, bool primary, bool right)
        {
            var size = primary ? 17 : 16;
            var w = primary ? Mathf.Max(170, Width(label, size) + 64) : Width(label, size) + 36;
            var h = primary ? 68 : 56;
            var tab = Add<TabShape>(screenRoot, label, right ? 362 - w : 28, 748, w, h, primary ? Yellow : Paper);
            tab.Cut = primary ? 10 : 8;
            Click(tab, action);
            Box(tab.rectTransform, 0, 0, w, 5, primary ? Hex(0xa9842a) : Hex(0xb5b5b0));
            Label(tab.rectTransform, label, 0, primary ? 22 : 16, w, size * 1.5f, size, Ink, true, TextAnchor.MiddleCenter);
        }

        void Primary(string label, Action action) => Tab(label, action, true, true);
        void Secondary(string label, Action action, bool right = false) => Tab(label, action, false, right);

        void Chip(RectTransform p, float x, float y, string label, Action action, bool right)
        {
            var w = Width(label, 16) + 36;
            var chip = Box(p, right ? x - w : x, y, w, 38, Paper, label);
            Click(chip, action);
            Label(chip.rectTransform, label, 0, 0, w, 38, 16, Ink, true, TextAnchor.MiddleCenter);
        }

        static void Attach(RectTransform p, float x, float y, float w, string label, Action action)
        {
            var bar = Box(p, x, y, w, 38, Ink, label);
            Click(bar, action);
            Label(bar.rectTransform, label, 0, 0, w, 38, 14, News, true, TextAnchor.MiddleCenter);
        }

        static string ShotFor(string caption)
        {
            switch (caption)
            {
                case "月曜の足跡": return "mon";
                case "壁際の足跡": return "tue";
                case "窓際の足跡": return "win";
                case "本棚の人型": return "fig";
                case "床だけ": return "floor";
                default: return "wed";
            }
        }

        static readonly string[] Leads = { "mon", "tue", "wed" };
        string LeadShot => Leads[Mathf.Clamp(state.Lead, 0, 2)];

        static void Shot(RectTransform p, string shot, float x, float y, float w, float h, Color? tint = null)
        {
            var img = Pic(p, "shot-" + shot + (w / h > 0.6f ? "-w" : ""), x, y, w, h, tint ?? Hex(0xf2f2ee));
            var t = img.texture;
            if (t == null) return;
            float ta = t.width / (float)t.height, a = w / h;
            img.uvRect = a < ta ? new Rect((1 - a / ta) / 2, 0, a / ta, 1) : new Rect(0, (1 - ta / a) / 2, 1, ta / a);
        }

        static void Photo(RectTransform p, string shot, float x, float y, float w, float h, string caption, float degrees)
        {
            var g = Group(p, "Photo", x + w / 2, y + h / 2, degrees);
            Shadow(g, x - 5, y - 6, w + 12, h + 12, 8, 2, .45f);
            Box(g, x - 6, y - 6, w + 12, h + 12, White);
            if (shot != null) Shot(g, shot, x, y, w, h);
            else Box(g, x, y, w, h, Hex(0xe4e4df), "Empty");
            if (caption != null) Line(p, x - 4, y + h + 14, caption, 13, Muted);
        }

        static void Scrap(RectTransform p, float y)
        {
            const string memo = "本棚の端に、人の形";
            const float size = 25, half = 56.5f, slice = half / 170;
            var top = y - 15;
            var middle = y + 39;
            var g = Group(p, "Scrap", 170, middle, -1.7f);
            // Keep the torn top and the bottom edge of the texture and drop its middle.
            Pic(g, "scrap", 30, top, 290, half + 1).uvRect = new Rect(0, 1 - slice, 1, slice);
            Pic(g, "scrap", 30, top + half, 290, half).uvRect = new Rect(0, 0, 1, slice);
            var style = InkStyle.Ghost(Ghost, false, -0.04f);
            var len = InkText.Measure(memo, size, style);
            Inked(g, 175 - len / 2, middle - size / 2, memo, size, style);
        }

        static void Note(RectTransform p, float y, string value)
        {
            value = value ?? "";
            var size = value.Length > 17 ? 15 : 16;
            var t = Label(p, value, 36, y, 272, 80, size, Pen, false, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        static InputField Input(RectTransform p, float x, float y, float w, float h, string value, string placeholder,
            int size, Color c, int limit, Action<string> changed, out Text text, bool heavy = false, float inset = 0)
        {
            var bg = Box(p, x, y, w, h, Color.clear, "Input");
            bg.raycastTarget = true;
            var rt = bg.rectTransform;
            var view = Node(rt, "View", inset, 0, w - inset * 2, h);
            var ph = Label(view, placeholder, 0, 0, w - inset * 2, h, size, Hex(0x8a8a8e), heavy);
            text = Label(view, "", 0, 0, w - inset * 2, h, size, c, heavy);
            ph.horizontalOverflow = text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.transition = Selectable.Transition.None;
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            input.textComponent = text;
            input.placeholder = ph;
            input.customCaretColor = true;
            input.caretColor = Ink;
            input.caretWidth = 2;
            input.selectionColor = new Color(Yellow.r, Yellow.g, Yellow.b, .6f);
            input.characterLimit = limit;
            input.lineType = InputField.LineType.SingleLine;
            input.text = value ?? "";
            input.onValueChanged.AddListener(v => changed(v));
            return input;
        }

        void PencilField(RectTransform p, float y)
        {
            var size = (state.Pencil ?? "").Length > 17 ? 15 : 16;
            var input = Input(p, 36, y - 4, 270, 32, state.Pencil, "一行メモを書く", size, Pen, 48, v => state.Pencil = v, out _);
            var avoider = input.gameObject.AddComponent<KeyboardAvoider>();
            avoider.Input = input;
            avoider.Page = screenRoot;
            Box(p, 34, y + 29, 270, 1.8f, Ink, "Underline");
        }

        /// <summary>Vertical headline area backed by a real input field.</summary>
        static InputField HeadlineField(RectTransform p, float x, float y, float w, float h, string value, string placeholder,
            Action<string> changed, Action<RectTransform, string> draw)
        {
            var input = Input(p, x, y, w, h, value, placeholder, 22, Ink, 42, changed, out var text, true, 12);
            var view = (RectTransform)text.transform.parent;
            input.lineType = InputField.LineType.MultiLineSubmit;
            foreach (var t in view.GetComponentsInChildren<Text>())
            {
                t.alignment = TextAnchor.UpperLeft;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                Place(t.rectTransform, 0, 14, w - 24, h - 28);
            }
            var sw = input.gameObject.AddComponent<HeadlineInput>();
            sw.Input = input;
            sw.Editing = view.gameObject;
            sw.Idle = Node(input.GetComponent<RectTransform>(), "Idle", 0, 0, w, h);
            sw.Draw = draw;
            view.gameObject.SetActive(false);
            return input;
        }

        static void Caret(RectTransform p, float cx, float y, float w)
        {
            Box(p, cx - w / 2, y, w, 2.5f, Ink, "Caret");
            Box(p, cx - w / 2 - 1, y - 5, 2.5f, 12, Ink);
            Box(p, cx + w / 2 - 1.5f, y - 5, 2.5f, 12, Ink);
        }

        /// <summary>Vertical headline fitted to a box, with the caret mark above the first column.</summary>
        static void IdleHeadline(RectTransform p, float w, float h, string value, string placeholder)
        {
            var empty = string.IsNullOrWhiteSpace(value);
            var text = empty ? placeholder : Glyphs.Clean(value);
            if (text.Length == 0) { Caret(p, w - 40, 18, 38); return; }
            var top = 32f;
            var size = 36f;
            List<string> cols;
            var count = text.Length <= 8 ? 1 : 2;
            while (true)
            {
                cols = Glyphs.Balance(text, count);
                var longest = 0;
                foreach (var c in cols) longest = Mathf.Max(longest, c.Length);
                size = Mathf.Min(36, (h - top - 10) / (longest * 1.22f), (w - 20) / (count * 1.6f - 0.6f));
                if (size >= 20 || count >= 4) break;
                count++;
            }
            var gap = Mathf.Min(size * 1.72f, count > 1 ? (w - 30 - size) / (count - 1) : 0);
            var used = gap * (cols.Count - 1) + size;
            var right = (w + used) / 2;
            Caret(p, right - size / 2, 18, Mathf.Min(38, size + 2));
            Vertical(p, right, top, cols, size, empty ? Hex(0x8a8a8e) : Ink, size * 1.22f, gap);
        }
    }
}
