using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class WetFeetTests
    {
        // LOOK_WETFEET: the wetness is full just out of the water, half way at half the time and gone when dry (and
        // nothing when off); a print made with wet feet is WetFeetAlpha stronger than one made with dry feet, at
        // half wetness half that; out of the water the wetness counts down.
        [AddonSelfTest]
        static IEnumerator WetFeetTest(List<string> results)
        {
            var T = ScriptableObject.CreateInstance<LookProfile>();
            T.WetFeetSeconds = 10f;
            bool rule = Footprints.WetFeetShare(T, 10f) == 1f && Mathf.Abs(Footprints.WetFeetShare(T, 5f) - 0.5f) < 1e-4f
                && Footprints.WetFeetShare(T, 0f) == 0f && Footprints.WetFeetShare(T, 30f) == 1f;
            T.WetFeetPrintsEnabled = false;
            rule &= Footprints.WetFeetShare(T, 10f) == 0f;
            Object.DestroyImmediate(T);

            var L = Morion.UiSkin.Look;
            var fp = Footprints.Instance;
            if (!L.WetFeetPrintsEnabled || !L.PrintsEnabled || fp == null)
            {
                results.Add($"LOOK_WETFEET off or no prints (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // prints laid far under the map, where no ground is found and the given height is used
            Vector3 at = new Vector3(-2f, -560f, -9f);
            fp.SetWetFeetForTest(0f);
            fp.Add(true, at, Vector3.forward, at.y);
            float dry = fp.AlphaOf(fp.Count - 1);
            fp.SetWetFeetForTest(L.WetFeetSeconds);
            fp.Add(false, at + Vector3.forward * 0.4f, Vector3.forward, at.y);
            float wet = fp.AlphaOf(fp.Count - 1);
            fp.SetWetFeetForTest(L.WetFeetSeconds * 0.5f);
            fp.Add(true, at + Vector3.forward * 0.8f, Vector3.forward, at.y);
            float half = fp.AlphaOf(fp.Count - 1);
            bool stronger = Mathf.Abs(wet - Mathf.Min(1f, dry + L.WetFeetAlpha)) < 0.01f
                && Mathf.Abs(half - Mathf.Min(1f, dry + L.WetFeetAlpha * 0.5f)) < 0.01f;

            // out of the water it counts down (in the water it is held full instead)
            var w = Wading.Instance;
            bool inWater = w != null && w.HeroInWater;
            fp.SetWetFeetForTest(L.WetFeetSeconds);
            float s0 = fp.WetFeetShareNow, t0 = Time.time, r0 = Time.realtimeSinceStartup;
            while (Time.time - t0 < 0.3f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
            float s1 = fp.WetFeetShareNow;
            inWater |= w != null && w.HeroInWater;
            bool dries = inWater || Time.timeScale < 0.05f || (s1 < s0 && s1 > 0f);
            fp.SetWetFeetForTest(0f);

            bool all = rule && stronger && dries;
            results.Add($"LOOK_WETFEET rule={rule} a dry={dry:0.00} wet={wet:0.00} half={half:0.00} share {s0:0.00}->{s1:0.00}{(inWater ? " (in water, not judged)" : "")} {(all ? "PASS" : "FAIL")}");
        }
    }
}
