using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class PotionSipTests
    {
        // HMOTION_POTIONSIP: the swig and the nod are 0 at both ends, the swig is held full in the middle, the nod only
        // comes at the end; live: a potion drunk by someone else starts nothing, one drunk by her tips her head back
        // close to the full swig and then forward into the nod, and it is over by its length.
        [AddonSelfTest]
        static IEnumerator PotionSipTest(List<string> results)
        {
            bool rule = HeroineMotion.PotionSipSwig(0f) == 0f && HeroineMotion.PotionSipSwig(1f) == 0f && HeroineMotion.PotionSipSwig(0.35f) == 1f
                && HeroineMotion.PotionSipNod(0f) == 0f && HeroineMotion.PotionSipNod(1f) == 0f && HeroineMotion.PotionSipNod(0.3f) == 0f
                && HeroineMotion.PotionSipNod(0.85f) > 0.9f && HeroineMotion.PotionSipSwig(0.85f) == 0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.PotionSipEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_POTIONSIP no heroine/sip off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float back = 0f, fwd = 0f; bool other = false, started = false, over = false;
            try
            {
                yield return null;   // let her hook the potion event
                m.PotionSipClearForTest();
                int n0 = m.PotionSips;
                m.PotionSipForTest(null);
                other = m.PotionSips == n0 && !m.PotionSipping;
                m.PotionSipForTest(ctl);
                started = m.PotionSips == n0 + 1 && m.PotionSipping;
                float len = Mathf.Max(0.1f, P.PotionSipSeconds), g = Time.time, r = Time.realtimeSinceStartup;
                while (m.PotionSipping && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    back = Mathf.Max(back, m.PotionSipHeadNow); fwd = Mathf.Min(fwd, m.PotionSipHeadNow);
                }
                over = !m.PotionSipping && Time.time - g <= len + 0.2f;
            }
            finally { if (m != null) m.PotionSipClearForTest(); }
            bool swig = back > P.PotionSipHeadDeg * 0.8f && back <= P.PotionSipHeadDeg + 1e-3f;
            bool nod = P.PotionSipNodDeg <= 0f || (fwd < -P.PotionSipNodDeg * 0.5f && fwd >= -P.PotionSipNodDeg - 1e-3f);
            bool ok = rule && other && started && swig && nod && over;
            results.Add($"HMOTION_POTIONSIP other={other} started={started} back={back:0.0} nod={fwd:0.0} over={over} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
