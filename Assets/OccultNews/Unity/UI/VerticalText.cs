using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace OccultNews
{
    /// <summary>
    /// Draws columns of text top to bottom, right to left, from the top-right corner of its rect.
    /// Glyphs come from an ordinary Text and are moved into place, so font atlas changes stay safe.
    /// </summary>
    public class VerticalText : Text
    {
        const char Reference = '国';
        struct Cell { public char C; public Vector2 At; }

        readonly List<Cell> cells = new List<Cell>();
        readonly UIVertex[] quad = new UIVertex[4];
        float size;

        public void Set(Font f, List<string> cols, float em, float step, float gap, Color c)
        {
            font = f;
            fontSize = Mathf.Max(8, Mathf.RoundToInt(em));
            size = em;
            color = c;
            raycastTarget = false;
            supportRichText = false;
            alignment = TextAnchor.UpperLeft;
            horizontalOverflow = HorizontalWrapMode.Overflow;
            verticalOverflow = VerticalWrapMode.Overflow;
            cells.Clear();
            // The first glyph only marks where the middle of the em box is.
            var sb = new StringBuilder().Append(Reference);
            for (var i = 0; i < cols.Count; i++)
            for (var j = 0; j < cols[i].Length; j++)
            {
                var ch = cols[i][j];
                if (char.IsWhiteSpace(ch)) continue;
                sb.Append(ch);
                cells.Add(new Cell { C = ch, At = new Vector2(-em / 2 - i * gap, -step * j - em * 0.6f) });
            }
            text = sb.ToString();
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (font == null || cells.Count == 0) return;
            m_DisableFontTextureRebuiltCallback = true;
            var gen = cachedTextGenerator;
            gen.PopulateWithErrors(text, GetGenerationSettings(rectTransform.rect.size), gameObject);
            var verts = gen.verts;
            var chars = gen.characters;
            var quads = verts.Count / 4;
            if (quads > 0 && chars.Count > cells.Count)
            {
                var k = size / fontSize / pixelsPerUnit;
                var midY = (verts[0].position.y + verts[2].position.y) / 2;
                var r = rectTransform.rect;
                var corner = new Vector2(r.xMax, r.yMax);
                var n = 1;
                for (var i = 0; i < cells.Count && n < quads; i++)
                {
                    var info = chars[i + 1];
                    var o = n * 4;
                    var qx = (verts[o].position.x + verts[o + 2].position.x) / 2;
                    if (quads < cells.Count + 1 && (info.charWidth <= 0 || qx > info.cursorPos.x + info.charWidth)) continue;
                    n++;
                    var midX = info.cursorPos.x + info.charWidth / 2;
                    Glyphs.Vertical(cells[i].C, out var dx, out var dy, out var turn);
                    var center = corner + cells[i].At + new Vector2(dx, -dy) * size;
                    for (var v = 0; v < 4; v++)
                    {
                        quad[v] = verts[o + v];
                        var p = new Vector2(quad[v].position.x - midX, quad[v].position.y - midY) * k;
                        if (turn) p = new Vector2(p.y, -p.x);
                        quad[v].position = center + p;
                    }
                    vh.AddUIVertexQuad(quad);
                }
            }
            m_DisableFontTextureRebuiltCallback = false;
        }
    }
}
