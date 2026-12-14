using UnityEngine;
using UnityEngine.UI;

namespace Morion
{
    // The band behind UI SkillCall's text: a leaning strip with ragged ends like one stroke of a wide brush, drawn
    // from its left edge to `Wipe` of its width (so it can wipe in). Its outline comes from SkillCall.SkillCallBand.
    public class SkillCallBand : MaskableGraphic
    {
        [System.NonSerialized] public float Wipe = 1f, Slant = 18f, Ragged = 7f;
        [System.NonSerialized] public int Seed;
        [System.NonSerialized] public Color Fill = Color.black;
        public int PointsBuilt { get; private set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            PointsBuilt = 0;
            var r = rectTransform.rect;
            if (Wipe <= 0f || r.width < 1f || r.height < 1f) return;
            var pts = SkillCall.SkillCallBand(r.width, r.height, Slant, Ragged, Wipe, Seed);
            if (pts == null || pts.Length < 3) return;
            Vector2 o = new Vector2(r.xMin, r.yMin);
            var mid = Vector2.zero;
            foreach (var p in pts) mid += p;
            mid /= pts.Length;
            vh.AddVert(o + mid, Fill, Vector2.zero);
            foreach (var p in pts) vh.AddVert(o + p, Fill, Vector2.zero);
            for (int i = 0; i < pts.Length; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % pts.Length);
            PointsBuilt = pts.Length;
        }
    }
}
