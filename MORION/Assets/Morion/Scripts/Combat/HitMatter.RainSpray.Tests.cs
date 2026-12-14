using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RainSprayTests
    {
        // FX_RAINSPRAY: rules (no spray below the wet mark, half at the mark and all at full wet, more on a critical
        // hit and a killing blow; the fan is spread evenly round the blow, centred on it). Live: a hit on a creature in
        // pretend rain sprays (counted, the right number), one in dry weather doesn't; droplets thrown far above the map
        // are really flying a frame later. The switch off: no spray. No hit effects: live part reported, not judged.
        [AddonSelfTest]
        static IEnumerator RainSprayTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool count = HitMatter.RainSprayCountFor(0.4f, 0.5f, 10, false, false, 1.5f, 2f) == 0
                         && HitMatter.RainSprayCountFor(0.5f, 0.5f, 10, false, false, 1.5f, 2f) == 5
                         && HitMatter.RainSprayCountFor(1f, 0.5f, 10, false, false, 1.5f, 2f) == 10
                         && HitMatter.RainSprayCountFor(1f, 0.5f, 10, true, false, 1.5f, 2f) == 15
                         && HitMatter.RainSprayCountFor(1f, 0.5f, 10, false, true, 1.5f, 2f) == 20
                         && HitMatter.RainSprayCountFor(1f, 0.5f, 10, true, true, 1.5f, 2f) == 30
                         && HitMatter.RainSprayCountFor(1f, 0.5f, 0, true, true, 1.5f, 2f) == 0;
            Vector3 a = HitMatter.RainSprayFlat(0, 3, Vector3.right, 90f), b = HitMatter.RainSprayFlat(1, 3, Vector3.right, 90f), c3 = HitMatter.RainSprayFlat(2, 3, Vector3.right, 90f);
            bool fan = Vector3.Distance(b, Vector3.right) < 1e-4f && Mathf.Abs(Vector3.Dot(a, Vector3.right) - 0.70711f) < 1e-3f
                       && Mathf.Abs(Vector3.Dot(c3, Vector3.right) - 0.70711f) < 1e-3f && a.z * c3.z < 0f && Mathf.Abs(a.y) < 1e-6f
                       && Vector3.Distance(HitMatter.RainSprayFlat(0, 1, Vector3.zero, 90f), Vector3.forward) < 1e-4f;
            bool rules = count && fan;

            string live = "no hit effects (live not judged)"; bool liveOk = true;
            if (HitFeedback.Instance != null && L.RainSprayEnabled)
            {
                var hm = HitMatter.EnsureForTest();
                bool wetHit = true, dryHit = false, flying = false, offNo = false;
                Combatant target = null;
                foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var cb = m.GetComponent<Combatant>();
                    if (cb != null && !cb.IsDead) { target = cb; break; }
                }
                bool was = L.RainSprayEnabled;
                try
                {
                    if (target != null)
                    {
                        hm.RainSprayWetForTest = 1f;
                        int s0 = hm.RainSprays;
                        hm.RainSprayOnHitForTest(target, false, false);
                        wetHit = hm.RainSprays == s0 + 1 && hm.RainSprayLastCount == HitMatter.RainSprayCountFor(1f, L.RainSprayWetFrom, L.RainSprayCount, false, false, L.RainSprayCritMul, L.RainSprayKillMul);
                        hm.RainSprayWetForTest = 0f;
                        s0 = hm.RainSprays;
                        hm.RainSprayOnHitForTest(target, true, true);
                        dryHit = hm.RainSprays == s0;
                        L.RainSprayEnabled = false;
                        hm.RainSprayWetForTest = 1f;
                        hm.RainSprayOnHitForTest(target, false, false);
                        offNo = hm.RainSprays == s0;
                        L.RainSprayEnabled = was;
                    }
                    else { dryHit = true; offNo = true; }
                    hm.RainSprayAtForTest(new Vector3(72f, 60f, 72f), Vector3.left, 12);
                }
                finally { L.RainSprayEnabled = was; hm.RainSprayWetForTest = null; }
                yield return null; yield return null;
                flying = hm.ParticlesForTest(true) > 0;
                liveOk = wetHit && dryHit && offNo && flying;
                live = $"{(target == null ? "no creature (hit not judged) " : "")}wet={wetHit} dry={dryHit} off={offNo} flying={flying}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"FX_RAINSPRAY count={count} fan={fan} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
