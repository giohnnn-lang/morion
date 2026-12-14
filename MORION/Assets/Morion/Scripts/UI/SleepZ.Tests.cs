using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class SleepZTests
    {
        // UI_SLEEPZ: rules (due only at or over the threshold; the path rises steadily and sways both ways; the
        // letter grows; it fades in and out and is 0 at both ends). Live: a creature treated as asleep sends up
        // letters every so often (visible when it is on screen), and once it wakes they fade out within the set
        // time and no more come. No creature / time paused / menu open: the live part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator SleepZTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;
            bool due = MonsterBounceDue();
            float lastY = -1f; bool rising = true; float sHi = -99f, sLo = 99f;
            for (int i = 0; i <= 20; i++)
            {
                var p = SleepZ.SleepZPath(i / 20f, 80f, 14f, 1f, 0.1f);
                rising &= p.y >= lastY - eps; lastY = p.y;
                sHi = Mathf.Max(sHi, p.x); sLo = Mathf.Min(sLo, p.x);
            }
            bool path = rising && Mathf.Abs(lastY - 80f) < eps && Mathf.Abs(SleepZ.SleepZPath(0f, 80f, 14f, 1f, 0.1f).y) < eps && sHi > 3f && sLo < -3f;
            bool size = Mathf.Abs(SleepZ.SleepZScale(0f, 0.5f, 1.15f) - 0.5f) < eps && Mathf.Abs(SleepZ.SleepZScale(1f, 0.5f, 1.15f) - 1.15f) < eps
                && SleepZ.SleepZScale(0.5f, 0.5f, 1.15f) > 0.5f && SleepZ.SleepZScale(0.5f, 0.5f, 1.15f) < 1.15f;
            bool alpha = SleepZ.SleepZAlpha(0f, 0.15f, 0.35f) < eps && SleepZ.SleepZAlpha(1f, 0.15f, 0.35f) < eps
                && Mathf.Abs(SleepZ.SleepZAlpha(0.4f, 0.15f, 0.35f) - 1f) < eps && SleepZ.SleepZAlpha(0.9f, 0.15f, 0.35f) < 0.5f;
            bool rule = due && path && size && alpha;

            if (!L.SleepZEnabled) { results.Add($"UI_SLEEPZ off in profile rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
            if (SleepZ.Instance == null) new GameObject("SleepZ").AddComponent<SleepZ>();
            yield return null;
            var z = SleepZ.Instance;
            MonsterBounce mb = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None)) if (b != null && b.isActiveAndEnabled) { mb = b; break; }
            if (z == null || mb == null || Time.timeScale < 0.05f)
            {
                results.Add($"UI_SLEEPZ rule={rule} live=(not judged: no creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool sent = true, seen = true, faded = true; float peak = 0f; string note = "";
            try
            {
                z.ResetForTest();
                z.RescanForTest();
                yield return null;
                int s0 = z.Spawned;
                z.ForceForTest = mb;
                float wait = L.SleepZFirst + L.SleepZEvery * 1.15f * 2f + 0.5f;
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (Time.time - g < wait && Time.realtimeSinceStartup - r < wait + 5f && mb != null)
                {
                    peak = Mathf.Max(peak, z.PeakAlphaNow);
                    yield return null;
                }
                if (mb == null) note = " live=(creature gone mid-test, not judged)";
                else
                {
                    sent = z.Spawned >= s0 + 2;
                    var cam = UnityEngine.Camera.main;
                    Vector3 vp = cam != null ? cam.WorldToViewportPoint(mb.transform.position) : new Vector3(-1f, -1f, -1f);
                    bool onScreen = vp.z > 0.1f && vp.x > 0.02f && vp.x < 0.98f && vp.y > 0.02f && vp.y < 0.98f;
                    if (MenuState.AnyOpen || !onScreen) note = " visible=(not judged: off screen or menu open)";
                    else seen = peak > 0.5f;
                    // it wakes
                    z.ForceForTest = null;
                    bool natural = SleepZ.SleepZDue(mb.DrowsyWeight, L.SleepZThreshold);
                    if (natural) note += " wake=(not judged: it is really asleep)";
                    else
                    {
                        float g2 = Time.realtimeSinceStartup;
                        while (z.Showing > 0 && Time.realtimeSinceStartup - g2 < L.SleepZWakeFade + 0.5f) yield return null;
                        int s1 = z.Spawned;
                        yield return null; yield return null;
                        faded = z.Showing == 0 && z.Spawned == s1;
                    }
                }
            }
            finally { if (z != null) z.ResetForTest(); }
            bool ok = rule && sent && seen && faded;
            results.Add($"UI_SLEEPZ rule={rule}(d{due} p{path} s{size} a{alpha}) sent={sent} seen={seen}({peak:0.00}) faded={faded}{note} {(ok ? "PASS" : "FAIL")}");
        }

        static bool MonsterBounceDue()
            => SleepZ.SleepZDue(0.7f, 0.7f) && SleepZ.SleepZDue(0.9f, 0.7f) && !SleepZ.SleepZDue(0.69f, 0.7f) && !SleepZ.SleepZDue(0f, 0f);
    }
}
