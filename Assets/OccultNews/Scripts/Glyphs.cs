using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace OccultNews
{
    /// <summary>Shared rules for setting Japanese text vertically.</summary>
    public static class Glyphs
    {
        const string Punct = "、。，．";
        const string Small = "ぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ";
        const string Turned = "ー－―—–‐-~〜～…‥（）()「」『』【】［］[]〈〉《》〔〕｛｝{}＜＞<>＝=:：";
        const string NoStart = "、。，．,.!?！？」』）)】ー…っゃゅょッャュョ";

        public static bool IsPunct(char c) => Punct.IndexOf(c) >= 0;
        public static bool IsKana(char c) => (c >= 'ぁ' && c <= 'ん') || (c >= 'ァ' && c <= 'ン') || c == 'ー';
        public static bool IsNarrow(char c) => c < 0x2000 && c != '–' && c != '—';

        /// <summary>Offset (in em, y down) and clockwise turn for one character in a vertical column.</summary>
        public static void Vertical(char c, out float dx, out float dy, out bool turn)
        {
            dx = dy = 0;
            turn = Turned.IndexOf(c) >= 0;
            if (IsPunct(c)) { dx = 0.6f; dy = -0.58f; }
            else if (Small.IndexOf(c) >= 0) { dx = 0.12f; dy = -0.12f; }
        }

        /// <summary>Distance from the baseline up to the middle of the em box, in em.</summary>
        public static float Middle(Font font, int size)
        {
            font.RequestCharactersInTexture("国", size);
            return font.GetCharacterInfo('国', out var info, size) ? (info.minY + info.maxY) * 0.5f / size : 0.38f;
        }

        public static string Clean(string text)
        {
            var sb = new StringBuilder();
            foreach (var c in text ?? "")
                if (!char.IsControl(c) && !char.IsSurrogate(c)) sb.Append(c);
            return sb.ToString().Trim();
        }

        static bool Hira(char c) => c >= 'ぁ' && c <= 'ん';
        static bool Kata(char c) => (c >= 'ァ' && c <= 'ヶ') || c == 'ー';
        static bool Kanji(char c) => (c >= '一' && c <= '鿿') || c == '々';
        static bool Alnum(char c) => c < 0x2000 && char.IsLetterOrDigit(c);

        const string Particles = "のがをにはでへとも";

        /// <summary>How awkward it is to end a column just before index i. Lower is better.</summary>
        static float BreakCost(string text, int start, int i, int end)
        {
            char a = text[i - 1], b = text[i];
            var prev = i - 2 >= start ? text[i - 2] : '\0';
            var next = i + 1 < end ? text[i + 1] : '\0';
            if (NoStart.IndexOf(b) >= 0 || "「『（(".IndexOf(a) >= 0) return 40;
            if (IsPunct(a) || "」』）！？!?".IndexOf(a) >= 0) return 0;
            if (char.IsWhiteSpace(a) || char.IsWhiteSpace(b)) return 1;
            // Keep words such as わが家 and その日 together.
            if (Kanji(b) && ((a == 'が' && prev == 'わ') || (a == 'の' && "こそあど".IndexOf(prev) >= 0))) return 12;
            if (Hira(a))
            {
                if (Hira(b))
                {
                    if (Particles.IndexOf(a) >= 0 && Kanji(prev) && Particles.IndexOf(b) < 0) return 5;
                    if (a == 'で' && prev == 'ま') return 5;
                    // のは, ている and the like stay together.
                    if ((a == 'の' && "はがをもにでと".IndexOf(b) >= 0) || ("てで".IndexOf(a) >= 0 && "いくしおみ".IndexOf(b) >= 0)
                        || (a == 'い' && "てで".IndexOf(prev) >= 0) || (b == 'の' && "はがをも".IndexOf(next) >= 0)) return 16;
                    return 10;
                }
                if (a == 'で' && prev == 'ま') return 2;
                if (a == 'ら' && prev == 'か') return 2;
                if (a == 'い' && Kanji(prev)) return 7;
                if (Particles.IndexOf(a) >= 0) return 2;
                if ("てたしだ".IndexOf(a) >= 0) return 3;
                if (a == 'い' && "なたい".IndexOf(prev) >= 0) return 7;
                return 6;
            }
            if (Hira(b))
            {
                // A lone kana before a particle is usually a word of its own, as in わが家.
                if (a != '何' && Particles.IndexOf(b) < 0 && "がのをは".IndexOf(next) >= 0) return 4;
                return 14;
            }
            if (Kanji(a) && Kanji(b)) return 9;
            if (Kata(a) && Kata(b)) return 12;
            if (Alnum(a) && Alnum(b)) return 12;
            return 5;
        }

        /// <summary>Chooses where to end a column of about <paramref name="want"/> characters.</summary>
        static int Cut(string text, int start, int end, int want, int max)
        {
            int best = Mathf.Clamp(want, 1, max);
            var lowest = float.MaxValue;
            for (var len = Mathf.Max(1, want - 3); len <= Mathf.Min(max, want + 2) && start + len < end; len++)
            {
                var cost = BreakCost(text, start, start + len, end) + Mathf.Abs(len - want) * 2;
                if (end - start - len < 2) cost += 8;
                if (cost < lowest) { lowest = cost; best = len; }
            }
            return best;
        }

        /// <summary>Splits a run into the fewest columns that fit, preferring natural breaks and even lengths.</summary>
        static float Split(List<string> cols, string text, int start, int end, int max)
        {
            var n = end - start;
            if (n <= 0) return 0;
            bool Fits(int from, int to) => to - from <= max || (to - from == max + 1 && IsPunct(text[start + to - 1]));
            if (Fits(0, n)) { cols.Add(text.Substring(start, n)); return 0; }

            var count = Mathf.Max(2, Mathf.CeilToInt(n / (float)(max + 1)));
            var total = float.MaxValue;
            var fewest = 0;
            int[] cuts = null;
            // One extra column is allowed when it avoids breaking inside a word.
            for (var k = count; k <= n && (fewest == 0 || k <= fewest + 1); k++)
            {
                var even = n / (float)k;
                var cost = new float[k + 1, n + 1];
                var from = new int[k + 1, n + 1];
                for (var c = 0; c <= k; c++) for (var i = 0; i <= n; i++) cost[c, i] = float.MaxValue;
                cost[0, 0] = 0;
                for (var c = 1; c <= k; c++)
                for (var to = c; to <= n; to++)
                {
                    if ((c == k) != (to == n)) continue;
                    for (var f = Mathf.Max(c - 1, to - max - 1); f < to; f++)
                    {
                        if (cost[c - 1, f] == float.MaxValue || !Fits(f, to)) continue;
                        var len = to - f;
                        var v = cost[c - 1, f] + (len - even) * (len - even) * 0.4f;
                        if (len < 2) v += 12; else if (len < 3) v += 4;
                        if (to < n) v += 2 + BreakCost(text, start, start + to, end);
                        if (v < cost[c, to]) { cost[c, to] = v; from[c, to] = f; }
                    }
                }
                if (cost[k, n] == float.MaxValue) continue;
                if (fewest == 0) fewest = k;
                var score = cost[k, n] + (k - fewest) * 8;
                if (score >= total) continue;
                total = score;
                cuts = new int[k + 1];
                cuts[k] = n;
                for (var c = k; c > 0; c--) cuts[c - 1] = from[c, cuts[c]];
            }
            for (var c = 1; c < cuts.Length; c++) cols.Add(text.Substring(start + cuts[c - 1], cuts[c] - cuts[c - 1]));
            return total;
        }

        /// <summary>Splits text into columns of about <paramref name="max"/> characters.</summary>
        public static List<string> Wrap(string text, int max, bool sentences) => Wrap(text, max, sentences, out _);

        /// <summary>Same as <see cref="Wrap(string,int,bool)"/>, also reporting how awkward the breaks are.</summary>
        public static List<string> Wrap(string text, int max, bool sentences, out float cost)
        {
            max = Mathf.Max(2, max);
            cost = 0;
            var cols = new List<string>();
            if (!sentences) { cost = Split(cols, text, 0, text.Length, max); return cols; }
            var start = 0;
            while (start < text.Length)
            {
                var stop = text.IndexOf('。', start);
                var end = stop < 0 ? text.Length : stop + 1;
                cost += Split(cols, text, start, end, max);
                start = end;
            }
            return cols;
        }

        /// <summary>Breaks a headline into at most <paramref name="count"/> balanced columns, preferring a comma.</summary>
        public static List<string> Balance(string text, int count)
        {
            var cols = new List<string>();
            if (count <= 1 || text.Length < 2) { cols.Add(text); return cols; }
            if (count == 2)
            {
                var comma = text.IndexOf('、');
                var cut = comma >= text.Length / 4 && comma < text.Length * 3 / 4 ? comma + 1
                    : Cut(text, 0, text.Length, (text.Length + 1) / 2, text.Length - 1);
                cols.Add(text.Substring(0, cut));
                cols.Add(text.Substring(cut));
                return cols;
            }
            var start = 0;
            for (var left = count; left > 1 && text.Length - start > 1; left--)
            {
                var want = Mathf.CeilToInt((text.Length - start) / (float)left);
                var len = Cut(text, start, text.Length, want, want + 1);
                cols.Add(text.Substring(start, len));
                start += len;
            }
            cols.Add(text.Substring(start));
            return cols;
        }
    }
}
