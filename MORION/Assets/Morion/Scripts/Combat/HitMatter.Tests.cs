using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class HitMatterTests
    {
        // HIT_MATTER: rules (each kind finds its own style and unknown kinds none, the switch turns all off; the
        // killing blow sheds twice as much; bits leave upward, and along the blow as much as set). Live, far above
        // the map: a slime hit sheds heavy jelly bits, a fox hit light fur bits, a killing blow twice as many, and
        // the bits are really flying a frame later.
        [AddonSelfTest]
        static IEnumerator HitMatterTest(List<string> results)
        {
            var L = UiSkin.Look;
            var slime = HitMatter.Find(L, "slime");
            var fox = HitMatter.Find(L, "fox");
            bool styles = slime != null && slime.Heavy && fox != null && !fox.Heavy && HitMatter.Find(L, "no_such_kind") == null && HitMatter.Find(L, null) == null;
            bool kill = slime != null && HitMatter.CountFor(slime, true) == 2 * HitMatter.CountFor(slime, false) && HitMatter.CountFor(null, true) == 0;
            Vector3 d1 = HitMatter.LaunchDir(Random.onUnitSphere, Vector3.right, 1f), d0 = HitMatter.LaunchDir(new Vector3(0.3f, -0.9f, 0.1f), Vector3.right, 0f);
            bool dir = d1.x > 0.8f && d1.y > 0f && d0.y > 0f && Mathf.Abs(d1.magnitude - 1f) < 1e-3f;
            bool was = L.HitMatterEnabled;
            L.HitMatterEnabled = false;
            bool off = HitMatter.Find(L, "slime") == null;
            L.HitMatterEnabled = was;
            bool rules = styles && kill && dir && off;
            if (!rules || HitFeedback.Instance == null)
            {
                results.Add($"HIT_MATTER styles={styles} kill={kill} dir={dir} off={off} {(HitFeedback.Instance == null ? "no sparks (live not judged) " : "")}{(rules ? "PASS" : "FAIL")}");
                yield break;
            }

            var hm = HitMatter.EnsureForTest();
            var at = new Vector3(70f, 60f, 70f);
            int e0 = hm.Emitted;
            hm.EmitForTest("slime", at, Vector3.right, false);
            bool jelly = hm.Emitted - e0 == slime.Count && hm.LastHeavy && hm.LastId == "slime";
            hm.EmitForTest("fox", at, Vector3.right, false);
            bool fur = !hm.LastHeavy && hm.LastId == "fox" && hm.LastCount == fox.Count;
            hm.EmitForTest("slime", at, Vector3.left, true);
            bool twice = hm.LastCount == 2 * slime.Count;
            yield return null; yield return null;
            int heavyN = hm.ParticlesForTest(true), lightN = hm.ParticlesForTest(false);
            bool flying = heavyN > 0 && lightN > 0;
            bool ok = rules && jelly && fur && twice && flying;
            results.Add($"HIT_MATTER styles={styles} kill={kill} dir={dir} off={off} jelly={jelly} fur={fur} twice={twice} flying={flying}({heavyN}/{lightN}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
