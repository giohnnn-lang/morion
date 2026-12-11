using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class HeartbeatTests
    {
        // SFX_HEARTBEAT: the beat-phase crossing rule (with wrap-around); at 10% HP a lub-dub sounds about once per
        // low-HP beat, in step with the vignette; at full HP none sounds. The clip is a short low double thump.
        [AddonSelfTest]
        static IEnumerator HeartbeatTest(List<string> results)
        {
            bool math = LookDirector.PhaseCrossed(0.05f, 0.07f, 0.06f) && !LookDirector.PhaseCrossed(0.07f, 0.2f, 0.06f)
                && LookDirector.PhaseCrossed(0.95f, 0.07f, 0.06f) && !LookDirector.PhaseCrossed(0.95f, 0.03f, 0.06f)
                && LookDirector.PhaseCrossed(0.95f, 0.02f, 0.97f);
            Sfx.EnsureClips();
            float len = Sfx.Length("heart");
            bool clip = len > 0.3f && len < 0.6f && Sfx.Peak("heart") > 0.05f;
            var S = Sfx.Profile; var d = LookDirector.Instance;
            var L = Morion.UiSkin.Look;
            if (!S.HeartbeatEnabled || d == null || d.Volume == null || !L.LowHpEnabled || L.LowHpBeatHz <= 0f)
            {
                bool ok0 = math && clip;
                results.Add($"SFX_HEARTBEAT no low-HP screen to drive (skipped) math={math} clip={len:F2}s {(ok0 ? "PASS" : "FAIL")}");
                yield break;
            }

            float cycle = 1f / L.LowHpBeatHz;
            d.LowHpFractionOverride = 1f;
            float t0 = Time.realtimeSinceStartup;
            while (d.LowHpAmount > 0.01f && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            int calm0 = d.HeartBeats;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < cycle * 1.5f) yield return null;
            int calm = d.HeartBeats - calm0;

            d.LowHpFractionOverride = 0.1f * L.LowHpThreshold / 0.3f;
            t0 = Time.realtimeSinceStartup;
            while (d.LowHpAmount <= S.HeartbeatMinLow + 0.05f && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            int b0 = d.HeartBeats;
            t0 = Time.realtimeSinceStartup;
            float span = cycle * 3f;
            while (Time.realtimeSinceStartup - t0 < span) yield return null;
            int beats = d.HeartBeats - b0;
            d.LowHpFractionOverride = null;

            bool steady = beats >= 2 && beats <= 4;
            bool ok = math && clip && calm == 0 && steady;
            results.Add($"SFX_HEARTBEAT math={math} clip={len:F2}s calm={calm} beats={beats} in {span:F1}s (cycle {cycle:F2}s) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
