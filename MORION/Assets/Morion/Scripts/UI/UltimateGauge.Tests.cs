using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // LOOK_ULTHUD: the ultimate's gauge beside the hotbar. Pure rules (fill eases up and drains at once; breathing
    // only while full) and, when the hotbar exists, live: half gauge shows half a ring, a full gauge pops and glows.
    public static class UltimateGaugeTests
    {
        [AddonSelfTest]
        static IEnumerator UltHudTest(List<string> results)
        {
            // pure rules
            float up = UltimateGauge.FillFollow(0.2f, 0.8f, 0.05f, 6f);
            bool easesUp = up > 0.2f && up < 0.8f;
            bool reaches = true;
            float f = 0f;
            for (int i = 0; i < 200; i++) f = UltimateGauge.FillFollow(f, 1f, 0.02f, 6f);
            reaches = f >= 0.999f;
            bool drains = Mathf.Approximately(UltimateGauge.FillFollow(0.9f, 0f, 0.016f, 6f), 0f);
            bool calm = Mathf.Approximately(UltimateGauge.Breath(0.37f, false, 0.06f, 1.4f), 1f);
            bool breathes = true;
            float lo = 9f, hi = 0f;
            for (int i = 0; i < 100; i++)
            {
                float b = UltimateGauge.Breath(i * 0.01f, true, 0.06f, 1.4f);
                lo = Mathf.Min(lo, b); hi = Mathf.Max(hi, b);
            }
            breathes = lo >= 0.999f && hi <= 1.0601f && hi - lo > 0.05f;
            bool rules = easesUp && reaches && drains && calm && breathes;

            string live = "(not judged: no hotbar)";
            bool liveOk = true;
            var g = UltimateGauge.Instance;
            var u = UltimateStrike.Instance;
            float t0 = Time.realtimeSinceStartup;
            while ((g == null || !g.Attached) && Time.realtimeSinceStartup - t0 < 3f)
            {
                yield return null;
                g = UltimateGauge.Instance; u = UltimateStrike.Instance;
            }
            if (g != null && g.Attached && u != null && u.Now == UltimateStrike.Phase.Ready && !MenuState.AnyOpen)
            {
                float keep = u.Gauge;
                u.SetGaugeForTest(0.5f);
                float w = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - w < 1.5f && Mathf.Abs(g.FillShown - 0.5f) > 0.01f) yield return null;
                bool half = Mathf.Abs(g.FillShown - 0.5f) <= 0.02f;
                bool noGlow = g.GlowShown < 0.01f;
                int pops = g.Pops;
                u.SetGaugeForTest(1f);
                w = Time.realtimeSinceStartup;
                float peak = 0f;
                while (Time.realtimeSinceStartup - w < 1.5f) { peak = Mathf.Max(peak, g.ScaleShown); yield return null; }
                bool popped = g.Pops > pops && peak > 1.08f;
                bool glows = g.GlowShown > 0.05f;
                u.SetGaugeForTest(keep);
                bool interfered = u.Now != UltimateStrike.Phase.Ready;
                live = $"half={half}({g.FillShown:0.00}) noGlowHalf={noGlow} popped={popped}(peak {peak:0.00}) glows={glows}";
                if (interfered) live += " (not judged: cast during test)";
                else liveOk = half && noGlow && popped && glows;
            }
            bool ok = rules && liveOk;
            results.Add($"LOOK_ULTHUD easesUp={easesUp} reaches={reaches} drains={drains} calm={calm} breathes={breathes}({lo:0.000}-{hi:0.000}) {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
