using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class GrassWaveTests
    {
        // LOOK_GRASSWAVE: the ring starts at GrassWaveStartRadius, spreads at GrassWaveSpeed, fades to nothing by
        // GrassWaveLife and is over after it; a Wave() sends a growing radius and a shrinking bend to the shader
        // globals, which drop back to no bend once the ring has passed.
        [AddonSelfTest]
        static IEnumerator WaveTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool r0 = GrassField.WaveRing(0f, 0.5f, 6f, 0.4f, out float ra, out float fa) && Mathf.Abs(ra - 0.4f) < 1e-4f && Mathf.Abs(fa - 1f) < 1e-4f;
            bool rMid = GrassField.WaveRing(0.25f, 0.5f, 6f, 0.4f, out float rb, out float fb) && Mathf.Abs(rb - 1.9f) < 1e-4f && Mathf.Abs(fb - 0.25f) < 1e-4f;
            bool rEnd = !GrassField.WaveRing(0.5f, 0.5f, 6f, 0.4f, out _, out _) && !GrassField.WaveRing(-0.1f, 0.5f, 6f, 0.4f, out _, out _);
            bool math = r0 && rMid && rEnd;
            if (!L.GrassEnabled || !L.GrassWaveEnabled)
            {
                results.Add($"LOOK_GRASSWAVE off in profile math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }
            var g = GrassField.Instance;
            if (g == null || !g.HasGround)
            {
                results.Add($"LOOK_GRASSWAVE no grass in scene (skipped) math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }

            int before = GrassField.Waves;
            GrassField.Wave(g.Focus, L.GrassWaveBend);
            yield return null; yield return null;
            float rad1 = GrassField.WaveRadius, bend1 = GrassField.WaveBendNow;
            float glob1 = Shader.GetGlobalVector("_MorionGrassWaveK").x;
            float t0 = Time.realtimeSinceStartup;
            while (GrassField.WaveRadius < rad1 + 0.05f && GrassField.WaveBendNow > 0f && Time.realtimeSinceStartup - t0 < 1.5f) yield return null;
            float rad2 = GrassField.WaveRadius, bend2 = GrassField.WaveBendNow;
            t0 = Time.realtimeSinceStartup;
            while (GrassField.WaveBendNow > 0f && Time.realtimeSinceStartup - t0 < L.GrassWaveLife + 3f) yield return null;
            yield return null;
            float bendEnd = GrassField.WaveBendNow, globEnd = Shader.GetGlobalVector("_MorionGrassWaveK").x;
            if (GrassField.Waves != before + 1 || Time.timeScale < 0.05f)
            {
                results.Add($"LOOK_GRASSWAVE another ring started or time paused (waves +{GrassField.Waves - before}, timeScale {Time.timeScale:F2}), not judged math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }

            bool started = bend1 > 0f && Mathf.Abs(glob1 - bend1) < 1e-4f;
            bool grows = rad2 > rad1 + 0.01f && bend2 < bend1;
            bool ends = bendEnd == 0f && globEnd == 0f;
            bool ok = math && started && grows && ends;
            results.Add($"LOOK_GRASSWAVE math={math} r={rad1:F2}->{rad2:F2} bend={bend1:F2}->{bend2:F2}->{bendEnd:F2} glob={glob1:F2}/{globEnd:F2} {(ok ? "PASS" : "FAIL")}");
        }

        // LOOK_GRASSWAVELAND: a landing below GrassWaveLandMin sends no ring, a full one sends GrassWaveLandBend;
        // a weaker ring started while a stronger one is passing is ignored, a stronger one replaces it; Stomp()
        // (landing, boss slam) makes a ring only over grass.
        [AddonSelfTest]
        static IEnumerator LandTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool soft = GrassField.LandWaveBend(L, Mathf.Max(0f, L.GrassWaveLandMin - 0.05f)) == 0f;
            float full = GrassField.LandWaveBend(L, 1f);
            bool hard = !L.GrassWaveEnabled ? full == 0f : Mathf.Abs(full - Mathf.Max(0f, L.GrassWaveLandBend)) < 1e-4f;
            var g = GrassField.Instance;
            if (!L.GrassEnabled || !L.GrassWaveEnabled || g == null || !g.HasGround)
            {
                bool ok0 = soft && hard;
                results.Add($"LOOK_GRASSWAVELAND no ring to drive (skipped) soft={soft} hard={hard} {(ok0 ? "PASS" : "FAIL")}");
                yield break;
            }
            float w0 = Time.realtimeSinceStartup;
            while (GrassField.WaveBendNow > 0f && Time.realtimeSinceStartup - w0 < L.GrassWaveLife + 3f) yield return null;   // let any ring in flight pass
            float strong = Mathf.Max(0.2f, L.GrassWaveBend);
            int before = GrassField.Waves;
            bool first = GrassField.Wave(g.Focus, strong);
            yield return null; yield return null;
            bool weakIgnored = !GrassField.Wave(g.Focus, strong * 0.1f);
            bool strongerTaken = GrassField.Wave(g.Focus, strong * 3f);
            int added = GrassField.Waves - before;
            float t0 = Time.realtimeSinceStartup;
            while (GrassField.WaveBendNow > 0f && Time.realtimeSinceStartup - t0 < L.GrassWaveLife + 3f) yield return null;

            // Stomp (landing, boss slam): no ring off the grass, a ring on it
            int b2 = GrassField.Waves;
            bool farNo = !GrassField.Stomp(g.Focus + new Vector3(L.GrassRadius + 30f, 0f, 0f), 0.5f, null) && GrassField.Waves == b2;
            string stomp = "no grass near her (not judged)"; bool stompOk = true;
            if (GrassField.FindGrassNear(g.Focus, L.GrassRadius - 1f, null, out var spot, out _))
            {
                stompOk = GrassField.Stomp(spot, Mathf.Max(0.05f, L.GrassWaveBossBend), null) && GrassField.Waves == b2 + 1;
                stomp = $"stomp={stompOk}";
                float t1 = Time.realtimeSinceStartup;
                while (GrassField.WaveBendNow > 0f && Time.realtimeSinceStartup - t1 < L.GrassWaveLife + 3f) yield return null;
            }
            bool ok = soft && hard && first && weakIgnored && strongerTaken && added == 2 && farNo && stompOk;
            results.Add($"LOOK_GRASSWAVELAND soft={soft} full={full:F2} first={first} weakIgnored={weakIgnored} strongerTaken={strongerTaken} added={added} farNo={farNo} {stomp} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
