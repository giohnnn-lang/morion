using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class RainSplashTests
    {
        // LOOK_RAINSPLASH: no splashes when dry; at full rain about RainSplashRate ground splashes a second; half
        // as many at half rain; a pond under the splash area gets dimple rings instead of ground splashes.
        [AddonSelfTest]
        static IEnumerator RainSplashTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.RainSplashEnabled) { results.Add("LOOK_RAINSPLASH off in profile PASS"); yield break; }
            if (RainSplash.Instance == null) new GameObject("RainSplash").AddComponent<RainSplash>();
            if (Wading.Instance == null) new GameObject("Wading").AddComponent<Wading>();
            yield return null;
            var rs = RainSplash.Instance;
            var wd = Wading.Instance;
            if (rs == null || wd == null) { results.Add("LOOK_RAINSPLASH missing system FAIL"); yield break; }

            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            // somewhere far from the village pond
            Vector3 c = new Vector3(120f, 0f, 120f);

            rs.ResetCountsForTest();
            for (int i = 0; i < 60; i++) rs.Step(1f / 60f, 0f, c);
            bool dry = rs.GroundSplashes == 0 && rs.PondDimples == 0;

            rs.ResetCountsForTest();
            for (int i = 0; i < 120; i++) rs.Step(1f / 60f, 1f, c);
            float perSecFull = rs.GroundSplashes / 2f;
            bool fullOk = Mathf.Abs(perSecFull - L.RainSplashRate) <= Mathf.Max(2f, L.RainSplashRate * 0.1f);

            rs.ResetCountsForTest();
            for (int i = 0; i < 120; i++) rs.Step(1f / 60f, 0.5f, c);
            float perSecHalf = rs.GroundSplashes / 2f;
            bool halfOk = Mathf.Abs(perSecHalf - L.RainSplashRate * 0.5f) <= Mathf.Max(2f, L.RainSplashRate * 0.1f);

            // a pond covering the whole splash area
            var spec = new PondSpec { Center = new Vector2(c.x, c.z), Radius = L.RainSplashRadius + 2f, Wobble = 0f, Seed = 9 };
            int dimples, skipped, onGround;
            D.Ponds.Add(spec);
            try
            {
                rs.ResetCountsForTest();
                wd.ClearForTest();
                for (int i = 0; i < 60; i++) rs.Step(1f / 60f, 1f, c);
                dimples = rs.PondDimples; skipped = rs.SkippedOnWater; onGround = rs.GroundSplashes;
            }
            finally { D.Ponds.Remove(spec); }
            wd.ClearForTest();
            rs.ResetCountsForTest();
            bool pondOk = dimples > 0 && skipped > 0 && onGround == 0;

            bool ok = dry && fullOk && halfOk && pondOk;
            results.Add($"LOOK_RAINSPLASH dry={dry} full={perSecFull:F0}/s(want {L.RainSplashRate:F0}) half={perSecHalf:F0}/s pond dimples={dimples} skipped={skipped} ground={onGround} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
