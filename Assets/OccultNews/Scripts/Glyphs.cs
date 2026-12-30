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

        /// <summary>Chooses where to end a column of about <paramref name="want"/> characters.</summary>
        static int Cut(string text, int start, int end, int want, int max)
        {
            int best = Mathf.Clamp(want, 1, max), score = int.MinValue;
            for (var len = Mathf.Max(1, want - 3); len <= Mathf.Min(max, want + 2) && start + len < end; len++)
            {
                char a = text[start + len - 1], b = text[start + len];
                var s = -Mathf.Abs(len - want) * 2;
                if (NoStart.IndexOf(b) >= 0) s -= 20;
                if ("「『（(".IndexOf(a) >= 0) s -= 20;
                if (IsPunct(a) || "」』）！？!?".IndexOf(a) >= 0) s += 8;
                else if (Hira(a) && !Hira(b) && "のがをにはでへと".IndexOf(a) >= 0) s += 5;
                else if (!Hira(a) && !Hira(b)) s -= 3;
                if (end - start - len < 2) s -= 6;
                if (s > score) { score = s; best = len; }
            }
            return best;
        }

        static void Split(List<string> cols, string text, int start, int end, int max)
        {
            while (end - start > max)
            {
                if (end - start == max + 1 && IsPunct(text[end - 1])) break;
                var n = Mathf.CeilToInt((end - start) / (float)max);
                var len = Cut(text, start, end, Mathf.CeilToInt((end - start) / (float)n) + 1, max);
                cols.Add(text.Substring(start, len));
                start += len;
            }
            if (end > start) cols.Add(text.Substring(start, end - start));
        }

        /// <summary>Splits text into columns of about <paramref name="max"/> characters.</summary>
        public static List<string> Wrap(string text, int max, bool sentences)
        {
            max = Mathf.Max(2, max);
            var cols = new List<string>();
            if (!sentences) { Split(cols, text, 0, text.Length, max); return cols; }
            var start = 0;
            while (start < text.Length)
            {
                var stop = text.IndexOf('。', start);
                var end = stop < 0 ? text.Length : stop + 1;
                Split(cols, text, start, end, max);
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
