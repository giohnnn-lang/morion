using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Wet feet: when she steps out of a pond her next prints come out dark and wet, and the effect wears off over
    // the next WetFeetSeconds as her feet dry, so a short trail of wet prints leads away from the water. Going back
    // in wets them again. Rain wetness (Footprints.Add) adds on top. Numbers: LookProfile.WetFeet.
    public partial class Footprints
    {
        float _wetFeetLeft;

        public float WetFeetShareNow => WetFeetShare(Look, _wetFeetLeft);

        // 1 just out of the water, 0 when dry.
        public static float WetFeetShare(LookProfile L, float left)
            => L != null && L.WetFeetPrintsEnabled ? Mathf.Clamp01(left / Mathf.Max(0.05f, L.WetFeetSeconds)) : 0f;

        partial void StepWetFeet(float dt)
        {
            var L = Look;
            var w = Wading.Instance;
            if (w != null && w.HeroInWater) _wetFeetLeft = Mathf.Max(0f, L.WetFeetSeconds);
            else _wetFeetLeft = Mathf.Max(0f, _wetFeetLeft - dt);
        }

        partial void WetFeet(ref Print p)
        {
            var L = Look;
            float s = WetFeetShare(L, _wetFeetLeft);
            if (s <= 0f) return;
            p.Alpha = Mathf.Clamp01(p.Alpha + L.WetFeetAlpha * s);
            p.Stay += L.WetFeetStay * s;
        }

        internal void SetWetFeetForTest(float left) => _wetFeetLeft = left;
    }
}
