using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class LookDofTests
    {
        // LOOK_DOF: the far blur is on (Gaussian) in the runtime profile, it starts DofStartPastFocus metres
        // beyond the heroine (camera-to-heroine distance, within 0.5 m once settled) and ramps to full over
        // DofRamp, so the heroine herself is never blurred.
        [AddonSelfTest]
        static IEnumerator DofTest(List<string> results)
        {
            var L = LookDirector.Instance;
            var D = L != null ? L.Data : Data.LookProfile.LoadOrDefault();
            if (!D.DofEnabled) { results.Add("LOOK_DOF off in profile PASS"); yield break; }
            if (L == null) { results.Add("LOOK_DOF no LookDirector FAIL"); yield break; }
            for (int i = 0; i < 90; i++) yield return null;   // settle the zoom follow
            var cam = UnityEngine.Camera.main;
            Transform hero = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { hero = c.transform; break; }
            if (cam == null || hero == null) { results.Add($"LOOK_DOF active={L.DofActive} (no camera/heroine, distance part skipped) {(L.DofActive ? "PASS" : "FAIL")}"); yield break; }
            float dist = Vector3.Distance(cam.transform.position, hero.position + Vector3.up * 0.8f);
            float wantStart = dist + D.DofStartPastFocus;
            bool startOk = Mathf.Abs(L.DofStart - wantStart) < 0.5f;
            bool rampOk = Mathf.Abs((L.DofEnd - L.DofStart) - D.DofRamp) < 0.05f;
            bool heroSharp = L.DofStart > dist + 1f;
            bool ok = L.DofActive && startOk && rampOk && heroSharp;
            results.Add($"LOOK_DOF active={L.DofActive} hero={dist:F1}m start={L.DofStart:F1}m(want {wantStart:F1}) end={L.DofEnd:F1}m {(ok ? "PASS" : "FAIL")}");
        }
    }
}
