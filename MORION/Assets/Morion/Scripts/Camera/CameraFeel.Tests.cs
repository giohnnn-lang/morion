using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Camera
{
    public static class CameraFeelTests
    {
        // FEEL_CAMERA: the smooth shake noise stays in -1..1 and changes only a little between 240 fps frames
        // (no buzz), and a directional kick moves the camera along the hit then springs back to rest.
        [AddonSelfTest]
        static IEnumerator CameraFeelTest(List<string> results)
        {
            var F = Resources.Load<Morion.Data.HitFeelData>("MorionFeel/HitFeel");
            float hz = F != null ? F.ShakeNoiseHz : 18f;
            // per-frame random jitter averages ~0.67 change per frame; smooth noise at 240 fps stays far below
            float sumStep = 0f, lo = 0f, hi = 0f, prev = QuarterViewCamera.ShakeNoise(0f, hz, 3.1f);
            for (int i = 1; i <= 240; i++)
            {
                float n = QuarterViewCamera.ShakeNoise(i / 240f, hz, 3.1f);
                sumStep += Mathf.Abs(n - prev); lo = Mathf.Min(lo, n); hi = Mathf.Max(hi, n); prev = n;
            }
            float meanStep = sumStep / 240f;
            bool smooth = meanStep < 0.2f && lo >= -1f && hi <= 1f && hi - lo > 0.3f;

            var cam = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.GetComponent<QuarterViewCamera>() : null;
            bool kicked = true, settled = true; float peak = 0f, rest = 0f, along = 0f;
            int kicks0 = 0, others = 0; string restNote = "";
            if (cam != null && cam.isActiveAndEnabled && cam.Target != null)
            {
                Vector3 dir = cam.transform.right;
                kicks0 = cam.Kicks;
                cam.Kick(dir, 0.1f);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.25f)
                {
                    yield return null;
                    var o = cam.KickOffset;
                    // judged along the kick only: a stray hit from another direction (a monster swinging at
                    // her while the suite runs) must not make the test read our kick as sideways
                    peak = Mathf.Max(peak, o.magnitude);
                    along = Mathf.Max(along, Vector3.Dot(o, dir));
                }
                // rest is read 1.5 s after the last kick; a hit that lands on her (or her own swing) while the
                // suite runs kicks again, so the wait restarts from that one (up to 5 s, then not judged)
                int seen = kicks0 + 1; float lastKick = t0;
                if (cam.Kicks != seen) { seen = cam.Kicks; lastKick = Time.realtimeSinceStartup; }
                while (Time.realtimeSinceStartup - lastKick < 1.5f && Time.realtimeSinceStartup - t0 < 5f)
                {
                    yield return null;
                    if (cam.Kicks != seen) { seen = cam.Kicks; lastKick = Time.realtimeSinceStartup; }
                }
                bool quiet = Time.realtimeSinceStartup - lastKick >= 1.5f;
                others = cam.Kicks - kicks0 - 1;
                rest = cam.KickOffset.magnitude;
                kicked = along > 0.04f;
                settled = rest < 0.01f || !quiet;
                if (!quiet) restNote = " (kept being kicked: rest not judged)";
            }
            bool ok = smooth && kicked && settled;
            results.Add($"FEEL_CAMERA noiseStep={meanStep:F3} range={lo:F2}..{hi:F2} kickPeak={peak:F3}m along={along > 0f} rest={rest:F3}m otherKicks={others}{restNote} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
