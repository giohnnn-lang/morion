using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // FX_ICEMIST self-test: rules (the rate follows the patch's size and strength and is 0 for a patch not showing;
    // the carry lets whole wisps go and keeps the rest, so a steady rate adds up right over many frames; spots fall
    // inside the reach, spread across the disc). Live: a patch set far off in the world breathes mist while it shows
    // (wisps let go and light bits emitted), about at its rate, and the mist stops once the patch is gone.
    // Mist off / no light bits / time paused: the live part is reported, not judged.
    public static class IceMistTests
    {
        [AddonSelfTest]
        static IEnumerator IceMistTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(IcePatch.IceMistRate(9f, 2.5f, 1f) - 9f) < eps
                        && Mathf.Abs(IcePatch.IceMistRate(9f, 2.5f, 0.5f) - 4.5f) < eps
                        && IcePatch.IceMistRate(9f, 2.5f, 0f) < eps
                        && Mathf.Abs(IcePatch.IceMistRate(9f, 10f, 1f) - 18f) < eps
                        && Mathf.Abs(IcePatch.IceMistRate(9f, 0.1f, 1f) - 2.7f) < eps
                        && IcePatch.IceMistRate(-3f, 2.5f, 1f) < eps;
            float carry = 0f; int total = 0;
            for (int i = 0; i < 100; i++) total += IcePatch.IceMistTake(ref carry, 9f, 0.0167f);
            rule &= Mathf.Abs(total + carry - 9f * 1.67f) < 0.01f && carry >= 0f && carry < 1f;
            float c2 = 0.4f;
            rule &= IcePatch.IceMistTake(ref c2, 0f, 0.1f) == 0 && Mathf.Abs(c2 - 0.4f) < eps;
            float far = 0f; bool inside = true;
            for (int i = 0; i <= 10; i++)
                for (int j = 0; j < 4; j++)
                {
                    var s = IcePatch.IceMistSpot(2f, 0.9f, i / 10f, j / 4f);
                    inside &= Mathf.Abs(s.y) < eps && s.magnitude <= 1.8f + eps;
                    far = Mathf.Max(far, s.magnitude);
                }
            rule &= inside && far > 1.7f && IcePatch.IceMistSpot(2f, 0.9f, 0f, 0.3f).magnitude < eps;

            var L = MonsterAI.Feel;
            var hm = HitMatter.Instance;
            if (L == null || !L.IcePatchEnabled || !L.IceMistEnabled || L.IceMistRate <= 0.5f || hm == null || Time.timeScale < 0.05f)
            {
                results.Add($"FX_ICEMIST rule={rule} live=(not judged: mist or patch off, no light bits or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            IcePatch p = null;
            bool made = false, breathes = false, matched = false, stops = false;
            int wisps = 0, bits = 0; float span = 0f, want = 0f;
            try
            {
                p = IcePatch.Spawn(new Vector3(-372f, 64f, 372f), 2.5f, Color.cyan);
                made = p != null;
                if (made)
                {
                    p.AgeForTest(Mathf.Max(0.3f, L.IcePatchFadeIn + 0.05f));   // fully formed
                    int w0 = p.IceMistWisps, b0 = hm.IceMistBits;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    float hold = Mathf.Min(1f, Mathf.Max(0.3f, p.Life - p.Age - L.IcePatchFadeOut - 0.1f));
                    while (p != null && Time.time - g < hold && Time.realtimeSinceStartup - r < 5f) yield return null;
                    span = Time.time - g;
                    if (p != null)
                    {
                        wisps = p.IceMistWisps - w0; bits = hm.IceMistBits - b0;
                        want = IcePatch.IceMistRate(L.IceMistRate, p.Radius, 1f) * span;
                        breathes = wisps > 0 && bits >= wisps;
                        matched = wisps >= Mathf.FloorToInt(want * 0.5f) - 1 && wisps <= Mathf.CeilToInt(want * 1.3f) + 2;
                        p.AgeForTest(p.Life);   // the next update removes it
                        int b1 = hm.IceMistBits;
                        float g2 = Time.time, r2 = Time.realtimeSinceStartup;
                        while (p != null && Time.time - g2 < 0.3f && Time.realtimeSinceStartup - r2 < 2f) yield return null;
                        float g3 = Time.time, r3 = Time.realtimeSinceStartup;
                        int b2 = hm.IceMistBits;
                        while (Time.time - g3 < 0.2f && Time.realtimeSinceStartup - r3 < 2f) yield return null;
                        // another live patch (her own cast) may still breathe: then only her test patch's going is judged
                        stops = p == null && (IcePatch.LiveCount > 0 || (hm.IceMistBits == b2 && b2 - b1 <= 12));
                    }
                }
            }
            finally { if (p != null) Object.Destroy(p.gameObject); }
            bool ok = rule && made && breathes && matched && stops;
            results.Add($"FX_ICEMIST rule={rule} made={made} breathes={breathes}({wisps} wisps/{bits} bits) matched={matched}(want {want:0.0} in {span:0.00}s) stops={stops} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
