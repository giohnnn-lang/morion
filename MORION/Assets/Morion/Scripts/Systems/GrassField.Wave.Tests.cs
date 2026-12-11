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
    }
}
