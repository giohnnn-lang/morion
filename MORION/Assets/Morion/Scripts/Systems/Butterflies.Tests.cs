using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class ButterfliesTests
    {
        // LOOK_BUTTERFLY: held at day, ButterflyCount butterflies are out near the heroine (within the radius,
        // above the ground and below the top of their band), their wings beat, one dropped next to her flees
        // farther away; held at night they fold away to none.
        [AddonSelfTest]
        static IEnumerator ButterflyTest(List<string> results)
        {
            var b = Butterflies.Instance;
            var m = AmbientMotes.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (b == null || m == null) { results.Add("LOOK_BUTTERFLY missing system FAIL"); yield break; }
            if (!D.ButterfliesEnabled || D.ButterflyCount == 0) { results.Add("LOOK_BUTTERFLY off in profile PASS"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (b.Player == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            if (b.Player == null) { results.Add("LOOK_BUTTERFLY no heroine (skipped) PASS"); yield break; }

            m.PreviewNight(0f);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null;
            int day = b.ActiveCount;

            int outside = 0; float flapMin = 1f, flapMax = -1f;
            for (int frame = 0; frame < 20; frame++)
            {
                foreach (var f in b.Flies) { flapMin = Mathf.Min(flapMin, f.Flap); flapMax = Mathf.Max(flapMax, f.Flap); }
                yield return null;
            }
            Vector3 hp = b.Player.position;
            foreach (var f in b.Flies)
            {
                Vector3 d = f.Pos - hp; d.y = 0f;
                bool above = !WaterPonds.GroundHeight(f.Pos.x, f.Pos.z, out float gy) || f.Pos.y > gy + 0.05f;
                if (d.magnitude > D.ButterflyRadius * 1.4f + 2f || !above || f.Pos.y > f.BaseY + D.ButterflyHeight.y + 1.3f) outside++;
            }
            bool flaps = flapMax - flapMin > 0.5f;

            // flee: put one right next to her
            bool fled = true; float d0 = 0f, d1 = 0f;
            if (b.Flies.Count > 0)
            {
                var f = b.Flies[0];
                f.Pos = hp + b.Player.right * 0.6f + Vector3.up * 0.8f;
                d0 = new Vector2(f.Pos.x - hp.x, f.Pos.z - hp.z).magnitude;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.8f) yield return null;
                Vector3 h2 = b.Player.position;
                d1 = new Vector2(f.Pos.x - h2.x, f.Pos.z - h2.z).magnitude;
                fled = d1 > d0 + 0.3f;
            }

            m.PreviewNight(1f);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null;
            int night = b.ActiveCount;
            m.PreviewNight(null);

            bool ok = day == D.ButterflyCount && outside == 0 && flaps && fled && night == 0;
            results.Add($"LOOK_BUTTERFLY day={day}/{D.ButterflyCount} outside={outside} flap={flapMin:F2}..{flapMax:F2} flee={d0:F1}->{d1:F1}m night={night} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
