using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class PondFishTests
    {
        // LOOK_PONDFISH: the pond is picked only within PondFishRange; a leap starts and ends inside the shore and
        // away from the heroine, rises to its leap height, takes its time and leaves a ring where it leaves and where
        // it falls back; one comes when due with the pond in range and none with no pond in range.
        [AddonSelfTest]
        static IEnumerator PondFishTest(List<string> results)
        {
            var pf = PondFish.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (pf == null) { results.Add("LOOK_PONDFISH missing system FAIL"); yield break; }
            if (!D.PondFishEnabled || !D.WaterEnabled || D.Ponds == null || D.Ponds.Count == 0 || D.Ponds[0] == null)
            { results.Add("LOOK_PONDFISH off in profile or no pond PASS"); yield break; }
            var s = D.Ponds[0];
            var centre = new Vector3(s.Center.x, 0f, s.Center.y);
            var far = centre + Vector3.right * (D.PondFishRange + s.Radius * 2f + 30f);
            bool rule = PondFish.NearestPond(centre, D) == 0 && PondFish.NearestPond(far, D) == -1;

            float r0 = Time.realtimeSinceStartup;
            while ((pf.Player == null || pf.Leaping) && Time.realtimeSinceStartup - r0 < 3f) yield return null;
            if (pf.Player == null || pf.Leaping) { results.Add($"LOOK_PONDFISH no heroine or busy (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }

            var w = Wading.Instance;
            int rings0 = w != null ? w.RingsMade : 0, landed0 = pf.Landed;
            if (!pf.LeapForTest(0)) { results.Add($"LOOK_PONDFISH no room for a leap away from her (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
            Vector3 hp = pf.Player.position;
            float inset = Mathf.Max(0f, D.PondFishInset) - 0.01f, keep = Mathf.Max(0f, D.PondFishKeepAway) - 0.01f;
            bool InShore(Vector3 p)
            {
                float dx = p.x - s.Center.x, dz = p.z - s.Center.y;
                return Mathf.Sqrt(dx * dx + dz * dz) <= WaterPonds.ShoreRadius(s, Mathf.Atan2(dz, dx)) - inset;
            }
            bool placed = InShore(pf.Start) && InShore(pf.End)
                && new Vector2(pf.Start.x - hp.x, pf.Start.z - hp.z).magnitude >= keep && new Vector2(pf.End.x - hp.x, pf.End.z - hp.z).magnitude >= keep;
            float want = pf.LeapHeight, dur = pf.Duration, g0 = Time.time;
            r0 = Time.realtimeSinceStartup;
            while (pf.Leaping && Time.time - g0 < dur + 1f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
            float took = Time.time - g0, peak = pf.Peak;
            bool landed = !pf.Leaping && pf.Landed == landed0 + 1;
            bool arc = Mathf.Abs(peak - want) <= 0.03f && Mathf.Abs(took - dur) <= 0.12f;
            bool rings = w == null || w.RingsMade >= rings0 + 2;

            // scheduled: due now with the pond in range -> a leap; with no pond in range -> none
            string sched = "not judged"; bool schedOk = true;
            float heroToCentre = new Vector2(hp.x - s.Center.x, hp.z - s.Center.y).magnitude;
            try
            {
                if (heroToCentre > s.Radius + D.PondFishKeepAway + 0.5f)
                {
                    pf.FocusForTest = centre;
                    int l0 = pf.Leaps;
                    pf.DueNowForTest();
                    r0 = Time.realtimeSinceStartup;
                    while (pf.Leaps == l0 && Time.realtimeSinceStartup - r0 < 1.5f) yield return null;
                    bool came = pf.Leaps > l0;
                    r0 = Time.realtimeSinceStartup;
                    while (pf.Leaping && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    pf.FocusForTest = far;
                    int l1 = pf.Leaps;
                    pf.DueNowForTest();
                    r0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - r0 < 1f) yield return null;
                    bool none = pf.Leaps == l1;
                    schedOk = came && none;
                    sched = $"came={came} farNone={none}";
                }
            }
            finally { pf.FocusForTest = null; }

            bool ok = rule && placed && landed && arc && rings && schedOk;
            results.Add($"LOOK_PONDFISH rule={rule} placed={placed} peak={peak:0.000}/{want:0.000}m took={took:0.00}/{dur:0.00}s landed={landed} rings+{(w != null ? w.RingsMade - rings0 : -1)} sched {sched} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
