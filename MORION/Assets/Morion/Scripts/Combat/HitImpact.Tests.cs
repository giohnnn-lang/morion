using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class HitImpactTests
    {
        // LOOK_IMPACT: a normal hit shows one small star and sprays sparks inside the cone around the blow; a
        // killing blow shows a bigger star with more points and more sparks; stars are gone after their life and
        // the pool is reused rather than grown. Runs on a spot away from the play area; no real hit is dealt.
        [AddonSelfTest]
        static IEnumerator ImpactTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.ImpactEnabled) { results.Add("LOOK_IMPACT off in profile PASS"); yield break; }
            if (HitImpact.Instance == null) new GameObject("HitImpact").AddComponent<HitImpact>();
            var hi = HitImpact.Instance;
            if (hi == null) { results.Add("LOOK_IMPACT no impact system FAIL"); yield break; }
            hi.ClearForTest();
            var at = new Vector3(0f, -40f, 0f);
            var dir = Vector3.right;

            hi.Hit(at, dir, 0, Color.white);
            bool oneStar = hi.ActiveStars == 1 && Mathf.Approximately(hi.LastStarSize, L.ImpactStarSize);
            int normalPts = hi.LastStarPoints;
            bool hasSparks = HitFeedback.Instance != null && HitFeedback.Instance.Sparks != null;
            int normalSpray = hi.LastSprayCount;
            float cosCone = Mathf.Cos(Mathf.Clamp(L.ImpactSprayCone, 1f, 89f) * Mathf.Deg2Rad) - 0.02f;
            float minDot = hi.LastSprayMinDot;
            bool inCone = !hasSparks || minDot >= cosCone;

            hi.Hit(at + Vector3.forward, dir, 2, Color.white);
            int killPts = hi.LastStarPoints;
            bool bigger = hi.LastStarSize > L.ImpactStarSize && killPts >= normalPts;
            bool more = !hasSparks || hi.LastSprayCount > normalSpray;
            bool two = hi.ActiveStars == 2;
            int pool = hi.PoolSize;

            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.ImpactStarLife + 0.3f) yield return null;
            bool gone = hi.ActiveStars == 0;
            hi.Hit(at, dir, 0, Color.white);
            bool reused = hi.PoolSize == pool;
            hi.ClearForTest();

            bool ok = oneStar && bigger && two && gone && reused && inCone && more && (!hasSparks || normalSpray == L.ImpactSprayNormal);
            results.Add($"LOOK_IMPACT star={oneStar} pts={normalPts}->{killPts} bigger={bigger} two={two} spray={normalSpray}(minDot {minDot:0.00}>={cosCone:0.00}) more={more} gone={gone} reused={reused} sparks={hasSparks} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
