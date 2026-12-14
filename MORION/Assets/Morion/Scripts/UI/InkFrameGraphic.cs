using UnityEngine;
using UnityEngine.UI;

namespace Morion
{
    // The mesh behind UI InkFrame: a paper wash over the whole screen, ink spikes bursting out from the hit point (thick
    // at their root, sharp at their tip) and a bright disc at the hit. InkFrame sets the fields and marks it dirty; each
    // spike's shape comes from InkFrame.InkSpike so the self-test can check it.
    public class InkFrameGraphic : MaskableGraphic
    {
        [System.NonSerialized] public Vector2 Center;   // px from the rect's middle
        [System.NonSerialized] public int Spikes = 22, Seed = 1;
        [System.NonSerialized] public float Start = 90f, Length = 520f, Width = 34f, Core = 70f, Strength;
        [System.NonSerialized] public Color Wash = Color.white, Ink = Color.black, CoreColor = Color.white;
        public int SpikesBuilt { get; private set; }
        public bool WashBuilt { get; private set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            SpikesBuilt = 0; WashBuilt = false;
            if (Strength <= 0f) return;
            var r = rectTransform.rect;
            float k = Mathf.Clamp01(Strength);
            // the paper wash
            var w = Wash; w.a *= k;
            if (w.a > 0f)
            {
                int v0 = vh.currentVertCount;
                vh.AddVert(new Vector2(r.xMin, r.yMin), w, Vector2.zero);
                vh.AddVert(new Vector2(r.xMin, r.yMax), w, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax, r.yMax), w, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax, r.yMin), w, Vector2.zero);
                vh.AddTriangle(v0, v0 + 1, v0 + 2); vh.AddTriangle(v0, v0 + 2, v0 + 3);
                WashBuilt = true;
            }
            Vector2 c = r.center + Center;
            // the ink burst
            var ink = Ink; ink.a *= k;
            var inkTip = ink; inkTip.a *= 0.6f;
            for (int i = 0; i < Spikes; i++)
            {
                InkFrame.InkSpike(i, Spikes, Seed, Start, Length, Width, out float ang, out float r0, out float r1, out float half);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 perp = new Vector2(-dir.y, dir.x) * half;
                int v0 = vh.currentVertCount;
                vh.AddVert(c + dir * r0 + perp, ink, Vector2.zero);
                vh.AddVert(c + dir * r0 - perp, ink, Vector2.zero);
                vh.AddVert(c + dir * r1, inkTip, Vector2.zero);
                vh.AddTriangle(v0, v0 + 1, v0 + 2);
                vh.AddTriangle(v0, v0 + 2, v0 + 1);
                SpikesBuilt++;
            }
            // the bright disc at the hit
            if (Core > 0f)
            {
                var cc = CoreColor; cc.a *= k;
                var ce = cc; ce.a = 0f;
                const int seg = 24;
                int mid = vh.currentVertCount;
                vh.AddVert(c, cc, Vector2.zero);
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Core, ce, Vector2.zero);
                }
                for (int s = 0; s < seg; s++) { vh.AddTriangle(mid, mid + 1 + s, mid + 2 + s); vh.AddTriangle(mid, mid + 2 + s, mid + 1 + s); }
            }
        }
    }
}
