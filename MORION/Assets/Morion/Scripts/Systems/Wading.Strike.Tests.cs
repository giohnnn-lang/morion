using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class WadeStrikeTests
    {
        // LOOK_WADESTRIKE: normal / finisher / skill swings into water use their own droplet counts and sizes;
        // a point on dry land splashes nothing; a swing at a pond's centre throws its droplets and leaves a ring.
        [AddonSelfTest]
        static IEnumerator WadeStrikeTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            Wading.StrikeSize(L, 0, out int d0, out float s0);
            Wading.StrikeSize(L, 2, out int d2, out float s2);
            Wading.StrikeSize(L, -1, out int dk, out float sk);
            bool sizes = d0 == L.WadeStrikeDroplets && d2 == L.WadeStrikeFinisherDroplets && dk == L.WadeStrikeSkillDroplets
                && s0 == L.WadeStrikeScale && s2 == L.WadeStrikeFinisherScale && sk == L.WadeStrikeSkillScale;
            var w = Wading.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
            Morion.Data.PondSpec pond = null;
            if (D.Ponds != null) foreach (var p in D.Ponds) if (p != null) { pond = p; break; }
            if (!L.WadeStrikeEnabled || !L.WadeEnabled || w == null || pond == null)
            {
                results.Add($"LOOK_WADESTRIKE no water to splash (skipped) sizes={sizes} {(sizes ? "PASS" : "FAIL")}");
                yield break;
            }
            yield return null;
            Vector3 centre = new Vector3(pond.Center.x, 0f, pond.Center.y);
            float gy = WaterPonds.GroundHeight(centre.x, centre.z, out float h) ? h : 0f;
            centre.y = gy;
            Vector3 dry = centre + new Vector3(pond.Radius * 2f + 6f, 0f, 0f);
            int n0 = w.StrikeSplashes, r0 = w.RingsMade;
            bool dryNo = Wading.StrikeSplash(dry, 2, gy) == 0 && w.StrikeSplashes == n0;
            int thrown = Wading.StrikeSplash(centre, 2, gy);
            bool wet = thrown == d2 && w.StrikeSplashes == n0 + 1 && w.RingsMade == r0 + 1 && w.LastDroplets == (HitFeedbackReady() ? d2 : 0);
            bool ok = sizes && dryNo && wet;
            results.Add($"LOOK_WADESTRIKE sizes={sizes} dryNo={dryNo} thrown={thrown} drops={w.LastDroplets} rings+={w.RingsMade - r0} {(ok ? "PASS" : "FAIL")}");
        }

        static bool HitFeedbackReady() => Morion.Combat.HitFeedback.Instance != null && Morion.Combat.HitFeedback.Instance.Sparks != null;
    }
}
