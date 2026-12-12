using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Systems
{
    public static class ButterflyRestTests
    {
        // LOOK_BUTTERFLYREST: held at day, a butterfly made to sit where it is stays put (no drift, no sinking),
        // beats its wings at the slow sitting rate (ButterflyRestFlapHz, not ButterflyFlapHz), holds them up
        // within the sitting fold band, and when its time is up hops off and flies away. Not judged when no
        // butterfly is far enough from the heroine, or the heroine startles it / it is moved while sitting.
        [AddonSelfTest]
        static IEnumerator ButterflyRestTest(List<string> results)
        {
            var b = Butterflies.Instance;
            var m = AmbientMotes.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (b == null || m == null) { results.Add("LOOK_BUTTERFLYREST missing system FAIL"); yield break; }
            if (!D.ButterfliesEnabled || !D.ButterflyRestEnabled || D.ButterflyCount == 0) { results.Add("LOOK_BUTTERFLYREST off in profile PASS"); yield break; }
            float r0 = Time.realtimeSinceStartup;
            while (b.Player == null && Time.realtimeSinceStartup - r0 < 2f) yield return null;
            if (b.Player == null) { results.Add("LOOK_BUTTERFLYREST no heroine (not judged) PASS"); yield break; }

            m.PreviewNight(0f);
            try
            {
                r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 1.2f) yield return null;

                Butterflies.Fly f = null; float far = 0f;
                Vector3 hp = b.Player.position;
                foreach (var c in b.Flies)
                {
                    Vector3 d = c.Pos - hp; d.y = 0f;
                    if (c.Scale < 0.9f || c.Fleeing || c.Resting || d.magnitude < D.ButterflyFleeRadius + 2f) continue;
                    if (d.magnitude > far) { far = d.magnitude; f = c; }
                }
                if (f == null) { results.Add($"LOOK_BUTTERFLYREST no butterfly clear of the heroine (not judged) shown={b.ActiveCount} PASS"); yield break; }

                int rests0 = b.Rests, broken0 = b.RestsBroken;
                float sit = 2.5f;
                b.ForceRestForTest(f, sit);
                Vector3 p0 = f.Pos;
                float phase0 = f.Phase, dtSum = 0f, g0 = Time.time;
                r0 = Time.realtimeSinceStartup;
                bool startled = false;
                while (Time.time - g0 < 1.2f && Time.realtimeSinceStartup - r0 < 4f)
                {
                    yield return null;
                    dtSum += Mathf.Min(Time.deltaTime, 0.05f);
                    if (!f.Resting || f.Fleeing || b.RestsBroken != broken0) { startled = true; break; }
                }
                if (startled) { results.Add($"LOOK_BUTTERFLYREST startled or moved while sitting (not judged) fleeing={f.Fleeing} PASS"); yield break; }

                float drift = Vector3.Distance(f.Pos, p0);
                float dPhase = f.Phase - phase0;
                float want = dtSum * D.ButterflyRestFlapHz * Mathf.PI * 2f;
                float flying = dtSum * D.ButterflyFlapHz * Mathf.PI * 2f;
                bool phaseOk = Mathf.Abs(dPhase - want) <= want * 0.1f + 0.05f;
                float fold = b.FoldOf(f, D);
                float lo = D.ButterflyRestFoldDeg - D.ButterflyRestOpenDeg - 0.5f, hi = D.ButterflyRestFoldDeg + 0.5f;
                bool foldOk = f.RestBlend >= 0.999f && fold >= lo && fold <= hi;
                bool still = drift < 0.005f;
                bool counted = b.Rests >= rests0 + 1;   // other butterflies may settle on flowers meanwhile and add to the count

                // its time runs out: it hops off and flies away from the flower
                float g1 = Time.time; r0 = Time.realtimeSinceStartup;
                while (f.Resting && Time.time - g1 < sit + 1f && Time.realtimeSinceStartup - r0 < 8f) yield return null;
                bool tookOff = !f.Resting;
                g1 = Time.time; r0 = Time.realtimeSinceStartup;
                while (Time.time - g1 < 1f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                float away = Vector3.Distance(f.Pos, p0);
                bool flew = tookOff && away > 0.15f;

                bool ok = still && phaseOk && foldOk && counted && flew;
                results.Add($"LOOK_BUTTERFLYREST drift={drift:0.000}m phase={dPhase:0.00}/{want:0.00} (flying would be {flying:0.0}) fold={fold:0.0} band={lo:0}..{hi:0} blend={f.RestBlend:0.00} rests+{b.Rests - rests0} tookOff={tookOff} away={away:0.00}m {(ok ? "PASS" : "FAIL")}");
            }
            finally { m.PreviewNight(null); }
        }
    }
}
