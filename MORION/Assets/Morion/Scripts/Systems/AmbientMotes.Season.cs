using UnityEngine;

namespace Morion.Systems
{
    // Autumn leaves: falling leaf colours follow the season blend (LookDirector.AutumnWeight).
    public partial class AmbientMotes
    {
        public float SeasonLeafRateMul
        {
            get
            {
                var L = LookDirector.Instance;
                return L == null ? 1f : Mathf.Lerp(1f, Mathf.Max(1f, L.Data.AutumnLeafMul), L.AutumnWeight);
            }
        }

        partial void SeasonLeafColors(ref Color a, ref Color b)
        {
            var L = LookDirector.Instance;
            if (L == null) return;
            float w = L.AutumnWeight;
            if (w <= 0f) return;
            a = LookDirector.SeasonLerp(a, L.Data.AutumnLeafA, w);
            b = LookDirector.SeasonLerp(b, L.Data.AutumnLeafB, w);
        }
    }
}
