using System.Collections.Generic;
using UnityEngine;

namespace OccultNews
{
    public struct InkStyle
    {
        public bool Vertical, Print;
        public float Slope, Grow, Jitter, Wobble, Threshold, Sx, Sy, Skew, Track, Kana, Grain, Wear, Softness, Halo;
        public Color Color;

        public static InkStyle Ghost(Color c, bool vertical, float slope = 0, float grow = 0, float jitter = 1)
        {
            return new InkStyle
            {
                Vertical = vertical, Color = c, Slope = slope, Grow = grow, Jitter = jitter, Wobble = 0.04f,
                Sx = vertical ? 1 : 0.9f, Sy = vertical ? 0.96f : 1.1f, Skew = vertical ? 0.06f : 0.1f,
                Track = 1, Kana = vertical ? 1.02f : 0.94f, Halo = 0.3f, Softness = 32
            };
        }

        public static InkStyle Rough(Color c, float jitter, float wobble = 0.015f, float threshold = 0.4f, float softness = 45,
            float sx = 1, float sy = 1, float track = 1, float kana = 0.94f, float grain = 0.25f, float wear = 0.25f)
        {
            return new InkStyle
            {
                Vertical = true, Print = true, Color = c, Jitter = jitter, Wobble = wobble, Threshold = threshold,
                Softness = softness, Sx = sx, Sy = sy, Track = track, Kana = kana, Grain = grain, Wear = wear
            };
        }
    }

    /// <summary>Rasterizes any string from a dynamic font and gives it a bled-ink or worn-print finish.</summary>
    public static class InkText
    {
        public class Result
        {
            public Texture2D Texture;
            /// <summary>Placement relative to the anchor, y down.</summary>
            public Rect Rect;
            public float Length;
        }

        class Glyph
        {
            public float[] A;
            public int W, H;
            public float Left, Top, Advance; // in em from the em-box centre, y down
        }

        struct Placed
        {
            public Glyph G;
            public float X, Y, Scale, Rot, Sx, Sy;
        }

        const int Atlas = 80;
        const int CacheLimit = 48;
        static readonly Dictionary<(Font, char), Glyph> glyphs = new Dictionary<(Font, char), Glyph>();
        static readonly Dictionary<string, Result> cache = new Dictionary<string, Result>();
        static readonly List<string> order = new List<string>();

        static float Step(char c, InkStyle s, float advance)
        {
            var punct = Glyphs.IsPunct(c);
            var kana = Glyphs.IsKana(c);
            if (Glyphs.IsNarrow(c) && !s.Vertical) return advance * s.Sx * s.Track;
            if (s.Print) return (punct ? 0.6f : kana ? s.Kana : 1f) * s.Track * (s.Vertical ? s.Sy : s.Sx);
            return (s.Vertical && c == 'ー' ? 1f : punct ? (s.Vertical ? 0.8f : 0.6f) : kana ? s.Kana : 1.02f) * s.Track;
        }

        /// <summary>Approximate length of a string in the given style.</summary>
        public static float Measure(string text, float size, InkStyle s)
        {
            var len = 0f;
            for (var i = 0; i < text.Length; i++)
            {
                var k = text.Length > 1 ? i / (float)(text.Length - 1) : 0;
                len += size * Step(text[i], s, 0.56f) * (s.Print ? 1 : 1 + s.Grow * k);
            }
            return len;
        }

        static void Load(Font font, string text)
        {
            var missing = "";
            foreach (var c in text)
                if (!glyphs.ContainsKey((font, c)) && missing.IndexOf(c) < 0) missing += c;
            if (missing.Length == 0) return;
            var middle = Glyphs.Middle(font, Atlas) * Atlas;
            font.RequestCharactersInTexture(missing, Atlas);
            var src = font.material.mainTexture;
            int tw = src.width, th = src.height;
            var rt = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(tw, th, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, tw, th), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            Object.Destroy(read);
            foreach (var c in missing)
            {
                var g = new Glyph { W = 1, H = 1, A = new float[1], Advance = 0.5f };
                glyphs[(font, c)] = g;
                if (!font.GetCharacterInfo(c, out var info, Atlas)) continue;
                g.Advance = info.advance / (float)Atlas;
                int w = info.maxX - info.minX, h = info.maxY - info.minY;
                if (w <= 0 || h <= 0) continue;
                g.W = w + 2; g.H = h + 2; g.A = new float[g.W * g.H];
                g.Left = (info.minX - info.advance * 0.5f - 1) / Atlas;
                g.Top = (middle - info.maxY - 1) / Atlas;
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var uv = info.uvTopLeft + (info.uvTopRight - info.uvTopLeft) * ((x + 0.5f) / w) + (info.uvBottomLeft - info.uvTopLeft) * ((y + 0.5f) / h);
                    var ix = Mathf.Clamp((int)(uv.x * tw), 0, tw - 1);
                    var iy = Mathf.Clamp((int)(uv.y * th), 0, th - 1);
                    g.A[(y + 1) * g.W + x + 1] = px[iy * tw + ix].a / 255f;
                }
            }
        }

        /// <summary>Anchor: top-left for horizontal text, top-centre for vertical text.</summary>
        public static Result Render(Font font, string text, float size, InkStyle s)
        {
            var key = font.name + "|" + text + "|" + size + "|" + JsonUtility.ToJson(s);
            if (cache.TryGetValue(key, out var hit) && hit.Texture != null)
            {
                order.Remove(key); order.Add(key);
                return hit;
            }
            Load(font, text);
            var R = Mathf.Min(2f, 110f / size);
            var S = size * R;
            var seed = 7;
            foreach (var c in text) seed = (seed * 31 + c) & 0xffff;
            var rn = seed;
            float Rand() => Hash(rn++, 77);

            var placed = new List<Placed>();
            var adv = 0f;
            float minX = 0, minY = 0, maxX = 0, maxY = 0;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var g = glyphs[(font, c)];
                var k = text.Length > 1 ? i / (float)(text.Length - 1) : 0;
                var p = new Placed { G = g, Sx = s.Sx, Sy = s.Sy };
                float step;
                Glyphs.Vertical(c, out var dx, out var dy, out var turn);
                if (s.Print)
                {
                    step = S * Step(c, s, g.Advance);
                    p.Scale = 1 + (Rand() - 0.5f) * 0.1f * s.Jitter;
                    var off = (Rand() - 0.5f) * S * 0.08f * s.Jitter;
                    p.X = off + dx * S * s.Sx;
                    p.Y = adv + step / 2 + dy * S * s.Sy * 0.9f;
                    p.Rot = (Rand() - 0.5f) * 0.12f * s.Jitter;
                }
                else
                {
                    p.Scale = (1 + s.Grow * k) * (1 + (Rand() - 0.5f) * 0.14f * s.Jitter);
                    step = S * p.Scale * Step(c, s, g.Advance);
                    var off = (Rand() - 0.5f) * S * 0.08f * s.Jitter;
                    if (s.Vertical)
                    {
                        p.X = adv * s.Slope + off + dx * S;
                        p.Y = adv + step / 2 + (Glyphs.IsPunct(c) ? -0.5f : dy) * S;
                    }
                    else
                    {
                        turn = false;
                        p.X = adv + step / 2 + (Glyphs.IsPunct(c) ? S * 0.22f : 0);
                        p.Y = adv * s.Slope + Mathf.Sin(adv / (S * 3) + seed % 5) * S * 0.05f * s.Jitter + off;
                    }
                    p.Rot = (s.Vertical ? 0 : Mathf.Atan(s.Slope)) + (Rand() - 0.5f) * 0.14f * s.Jitter;
                    p.Sx *= 1 + (Rand() - 0.5f) * 0.1f * s.Jitter;
                }
                if (turn)
                {
                    p.Rot += Mathf.PI / 2;
                    (p.Sx, p.Sy) = (p.Sy, p.Sx);
                }
                minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X);
                minY = Mathf.Min(minY, p.Y); maxY = Mathf.Max(maxY, p.Y);
                placed.Add(p);
                adv += step;
            }
            var e = S * 0.95f * Mathf.Max(s.Sx, s.Sy) * (1 + Mathf.Max(0, s.Grow));
            float x0 = minX - e, y0 = minY - e;
            int w = Mathf.CeilToInt(maxX - minX + 2 * e), h = Mathf.CeilToInt(maxY - minY + 2 * e);
            var m = new float[w * h];
            var freq = 1f / (S * 0.35f);
            foreach (var p in placed)
            {
                var g = p.G;
                if (g.W <= 1) continue;
                float gx = p.X - x0, gy = p.Y - y0, sc = S * p.Scale;
                float co = Mathf.Cos(p.Rot), si = Mathf.Sin(p.Rot);
                var ext = sc * 0.85f * Mathf.Max(p.Sx, p.Sy);
                int ax = Mathf.Max(0, (int)(gx - ext)), bx = Mathf.Min(w, (int)(gx + ext));
                int ay = Mathf.Max(0, (int)(gy - ext)), by = Mathf.Min(h, (int)(gy + ext));
                for (var y = ay; y < by; y++)
                for (var x = ax; x < bx; x++)
                {
                    float ddx = x - gx, ddy = y - gy;
                    var u = (ddx * co + ddy * si) / sc;
                    var v = (-ddx * si + ddy * co) / sc;
                    u = (u + v * s.Skew) / p.Sx; v /= p.Sy;
                    if (Mathf.Abs(u) > 0.8f || Mathf.Abs(v) > 0.8f) continue;
                    if (s.Wobble > 0)
                    {
                        u += (Noise(x * freq + seed % 97, y * freq) - 0.5f) * s.Wobble * 2;
                        v += (Noise(x * freq, y * freq + seed % 89) - 0.5f) * s.Wobble * 2;
                    }
                    var fx = (u - g.Left) * Atlas - 0.5f;
                    var fy = (v - g.Top) * Atlas - 0.5f;
                    if (fx < 0 || fy < 0 || fx >= g.W - 1 || fy >= g.H - 1) continue;
                    int ix = (int)fx, iy = (int)fy, o = iy * g.W + ix;
                    float a = fx - ix, b = fy - iy;
                    var val = (g.A[o] * (1 - a) + g.A[o + 1] * a) * (1 - b) + (g.A[o + g.W] * (1 - a) + g.A[o + g.W + 1] * a) * b;
                    if (val > m[y * w + x]) m[y * w + x] = val;
                }
            }

            var b1 = Blur(m, w, h, Mathf.Max(1, Mathf.RoundToInt(S / s.Softness)));
            var b2 = s.Print ? null : Blur(m, w, h, Mathf.Max(2, Mathf.RoundToInt(S / 9)));
            var small = size < 34;
            var th = s.Threshold > 0 ? s.Threshold : small ? 0.34f : 0.3f;
            var pixels = new Color32[w * h];
            Color32 col = s.Color;
            var q = R / 2f;
            var linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var dark = s.Color.grayscale < 0.5f;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                var alpha = 0f;
                if (s.Print)
                {
                    if (b1[i] > 0.02f)
                    {
                        var n = Fbm(x / (4 * q) + seed % 101, y / (4 * q));
                        alpha = Smooth(th - 0.1f, th + 0.1f, b1[i] + (n - 0.5f) * s.Grain);
                        if (alpha > 0) alpha *= 1 - s.Wear * Smooth(0.55f, 0.75f, Fbm(x / (9 * q), y / (9 * q) + seed % 103) + (Hash(x, y) - 0.5f) * 0.3f);
                    }
                }
                else if (b2[i] > 0.004f || b1[i] > 0)
                {
                    var core = 0f;
                    if (b1[i] > 0.02f)
                    {
                        var n = Fbm(x / (6 * q) + seed % 101, y / (6 * q));
                        core = Smooth(th - 0.12f, th + 0.12f, b1[i] + (n - 0.5f) * (small ? 0.16f : 0.26f));
                        if (core > 0) core *= 0.88f + 0.3f * Fbm(x / (S * 0.9f) + 3, y / (S * 0.9f) + seed % 103);
                    }
                    alpha = Mathf.Clamp01(Mathf.Max(core, b2[i] * s.Halo));
                    // Blending in linear space washes out partial coverage of dark ink.
                    if (linear && dark) alpha = 1 - Mathf.Pow(1 - alpha, 2.2f);
                }
                pixels[(h - 1 - y) * w + x] = new Color32(col.r, col.g, col.b, (byte)(col.a * alpha));
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            var res = new Result
            {
                Texture = tex, Length = adv / R,
                Rect = new Rect(x0 / R, y0 / R + (s.Vertical ? 0 : size / 2), w / R, h / R)
            };
            cache[key] = res;
            order.Remove(key); order.Add(key);
            while (order.Count > CacheLimit)
            {
                if (cache.TryGetValue(order[0], out var old) && old.Texture != null) Object.Destroy(old.Texture);
                cache.Remove(order[0]);
                order.RemoveAt(0);
            }
            return res;
        }

        static float[] Blur(float[] src, int w, int h, int r)
        {
            var a = (float[])src.Clone();
            var b = new float[src.Length];
            var inv = 1f / (2 * r + 1);
            for (var pass = 0; pass < 2; pass++)
            {
                for (var y = 0; y < h; y++)
                {
                    var o = y * w; var sum = 0f;
                    for (var x = -r; x < w; x++)
                    {
                        if (x + r < w) sum += a[o + x + r];
                        if (x - r - 1 >= 0) sum -= a[o + x - r - 1];
                        if (x >= 0) b[o + x] = sum * inv;
                    }
                }
                for (var x = 0; x < w; x++)
                {
                    var sum = 0f;
                    for (var y = -r; y < h; y++)
                    {
                        if (y + r < h) sum += b[(y + r) * w + x];
                        if (y - r - 1 >= 0) sum -= b[(y - r - 1) * w + x];
                        if (y >= 0) a[y * w + x] = Mathf.Max(0, sum * inv);
                    }
                }
            }
            return a;
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                var h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((uint)(h ^ (h >> 16))) / 4294967296f;
            }
        }

        static float Noise(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            float a = Hash(i, j), b = Hash(i + 1, j), c = Hash(i, j + 1), d = Hash(i + 1, j + 1);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        static float Fbm(float x, float y) => Noise(x, y) * .5f + Noise(x * 2.1f + 7, y * 2.1f + 3) * .3f + Noise(x * 4.3f + 1, y * 4.3f + 9) * .2f;

        static float Smooth(float a, float b, float v)
        {
            var t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3 - 2 * t);
        }
    }
}
