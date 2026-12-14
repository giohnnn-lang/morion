using UnityEngine;
using UnityEngine.UI;

namespace Morion
{
    // The mesh behind UI SpeedLines: thin wedges from just past the screen's edge in toward the middle, each fading
    // to nothing at its tip. SpeedLines sets the fields and marks it dirty; the shape of each line comes from
    // SpeedLines.SpeedLineShape so the self-test can check it.
    public class SpeedLineGraphic : MaskableGraphic
    {
        [System.NonSerialized] public int Count = 64, Seed;
        [System.NonSerialized] public float Inner = 0.8f, Spread = 0.18f, Jitter = 0.8f, Width = 14f, ThinShare = 0.35f, Strength;
        [System.NonSerialized] public Color Tint = Color.white;
        public int LinesBuilt { get; private set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            LinesBuilt = 0;
            if (Strength <= 0f || Count <= 0) return;
            var r = rectTransform.rect;
            float hw = r.width * 0.5f, hh = r.height * 0.5f;
            Vector2 mid = r.center;
            for (int i = 0; i < Count; i++)
            {
                SpeedLines.SpeedLineShape(i, Count, Seed, Inner, Spread, Jitter, ThinShare, out float ang, out float inner, out float width, out float alpha);
                Vector2 pOut = mid + SpeedLines.SpeedLinePoint(ang, 1.5f, hw, hh);
                Vector2 pIn = mid + SpeedLines.SpeedLinePoint(ang, inner, hw, hh);
                Vector2 axis = pIn - pOut;
                if (axis.sqrMagnitude < 1f) continue;
                axis.Normalize();
                Vector2 perp = new Vector2(-axis.y, axis.x) * (Mathf.Max(0.5f, Width) * width * 0.5f);
                var cb = Tint; cb.a *= alpha * Mathf.Clamp01(Strength);
                var ct = cb; ct.a = 0f;
                int v0 = vh.currentVertCount;
                vh.AddVert(pOut + perp, cb, Vector2.zero);
                vh.AddVert(pOut - perp, cb, Vector2.zero);
                vh.AddVert(pIn, ct, Vector2.zero);
                vh.AddTriangle(v0, v0 + 1, v0 + 2);
                LinesBuilt++;
            }
        }
    }
}
