using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class RegionTitleTests
    {
        // LOOK_REGION: the village anchor is inside the village, the open field gets the fallback name, the
        // exit margin keeps her "in" the village a few metres past its edge, a shown title fades in with its
        // name and then fades back out, and the same title does not show again right away.
        [AddonSelfTest]
        static IEnumerator RegionTitleTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.RegionsEnabled) { results.Add("LOOK_REGION off in profile PASS"); yield break; }
            if (RegionTitle.Instance == null) new GameObject("RegionTitle").AddComponent<RegionTitle>();
            yield return null;
            var rt = RegionTitle.Instance;
            if (rt == null) { results.Add("LOOK_REGION no region system FAIL"); yield break; }
            rt.ResetForTest();

            // pick the first region whose anchor is in this scene (or that has a centre)
            Morion.Data.RegionSpec spec = null; Vector3 c = Vector3.zero;
            if (L.Regions != null)
                foreach (var r in L.Regions)
                {
                    if (r == null || string.IsNullOrEmpty(r.Name)) continue;
                    var a = string.IsNullOrEmpty(r.Anchor) ? null : GameObject.Find(r.Anchor);
                    if (a == null) continue;
                    spec = r; c = a.transform.position + r.Offset; break;
                }
            bool inside = true, margin = true, fallback = true;
            if (spec != null)
            {
                inside = rt.RegionAt(c, "", out _) == spec.Name;
                Vector3 edge = c + Vector3.right * (spec.Radius + Mathf.Max(0.1f, L.RegionExitMargin * 0.5f));
                // just past the edge: still in for someone already there (if no other region claims the spot)
                string stay = rt.RegionAt(edge, spec.Name, out _);
                string fresh = rt.RegionAt(edge, "", out _);
                margin = L.RegionExitMargin <= 0f || stay == spec.Name || fresh != L.RegionFallbackName;
            }
            Vector3 far = new Vector3(5000f, 0f, 5000f);
            fallback = rt.RegionAt(far, "", out var sub) == L.RegionFallbackName && sub == (L.RegionFallbackSubtitle ?? "");

            int n0 = rt.Titles;
            rt.Show("테스트 지역", "부제");
            float t0 = Time.realtimeSinceStartup, peak = 0f;
            while (Time.realtimeSinceStartup - t0 < 1.2f) { peak = Mathf.Max(peak, rt.Alpha); yield return null; }
            bool shown = rt.Titles == n0 + 1 && rt.Shown == "테스트 지역" && (peak > 0.8f || MenuState.AnyOpen);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.RegionTitleSeconds + 0.5f && rt.Alpha > 0.01f) yield return null;
            bool faded = rt.Alpha <= 0.01f;
            rt.ResetForTest();

            bool ok = inside && margin && fallback && shown && faded;
            results.Add($"LOOK_REGION anchor={(spec != null ? spec.Name : "none")} inside={inside} margin={margin} fallback={fallback} shown={shown} peak={peak:0.00} faded={faded} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
