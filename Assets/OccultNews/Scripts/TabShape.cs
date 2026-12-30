using UnityEngine;
using UnityEngine.UI;

namespace OccultNews
{
    /// <summary>A paper tab with its two lower corners cut off.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TabShape : MaskableGraphic
    {
        public float Cut = 10;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            vh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMin + Cut), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax - Cut, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin + Cut, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin, r.yMin + Cut), color, Vector2.zero);
            for (var i = 1; i < 5; i++) vh.AddTriangle(0, i, i + 1);
        }
    }
}
