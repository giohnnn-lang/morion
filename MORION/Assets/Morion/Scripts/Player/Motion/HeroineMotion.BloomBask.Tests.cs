using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class BloomBaskTests
    {
        // HMOTION_BLOOMBASK: hook: a blessed patch under her says she is on it, a spot far off is not, and once the
        // patch is cleared nowhere is. Live: pretending she stands on it eases her face up close to its full angle;
        // pretending she stepped off eases it back to nothing. No heroine / paused / bask off: live reported, not judged.
        [AddonSelfTest]
        static IEnumerator BloomBaskTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var sc = ctl != null ? ctl.GetComponent<SkillCaster>() : null;
            var L = Morion.UiSkin.Look;
            string hook = "hook=(not judged: no caster or bloom off)"; bool hookOk = true;
            if (sc != null && L != null && L.HealBloomEnabled && L.HealBloomSeconds > 0f)
            {
                bool here = false, far = false, gone = false;
                try
                {
                    var at = sc.transform.position;
                    sc.HealBloomForTest(at, 10f);
                    here = sc.OnBloomAt(at + Vector3.right * 0.2f);
                    far = !sc.OnBloomAt(at + Vector3.right * (Mathf.Max(0.2f, L.HealBloomRadius) + 3f));
                    sc.HealBloomClearForTest();
                    gone = !sc.OnBloomAt(at);
                }
                finally
                {
                    if (sc != null) sc.HealBloomClearForTest();
                    foreach (var b in Object.FindObjectsByType<Morion.Combat.MonsterBounce>(FindObjectsInactive.Exclude)) b.BloomLullClearForTest();
                }
                hookOk = here && far && gone;
                hook = $"here={here} far={far} gone={gone}";
            }

            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BloomBaskEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_BLOOMBASK {hook} (live skipped: no heroine/bask off or time paused) {(hookOk ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            bool full = false, back = false; float head = 0f;
            float ease = Mathf.Max(0.05f, P.BloomBaskEase);
            try
            {
                m.BloomBaskClearForTest();
                m.BaskOnForTest = true;
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (Time.time - g < ease + 0.6f && Time.realtimeSinceStartup - r < ease + 6f)
                {
                    yield return null;
                    head = Mathf.Max(head, m.BloomBaskHeadNow);
                    if (m.BloomBaskAmpNow > 0.99f) { full = true; break; }
                }
                m.BaskOnForTest = false;
                g = Time.time; r = Time.realtimeSinceStartup;
                while (m.BloomBaskAmpNow > 0f && Time.time - g < ease + 0.6f && Time.realtimeSinceStartup - r < ease + 6f) yield return null;
                back = m.BloomBaskAmpNow <= 0f && Mathf.Abs(m.BloomBaskHeadNow) < 1e-4f;
            }
            finally { if (m != null) { m.BaskOnForTest = null; m.BloomBaskClearForTest(); } }
            bool up = P.BloomBaskHeadDeg <= 0f || (head > P.BloomBaskHeadDeg * 0.9f && head <= P.BloomBaskHeadDeg + 1e-3f);
            bool ok = hookOk && full && up && back;
            results.Add($"HMOTION_BLOOMBASK {hook} full={full} up={up}({head:0.0}) back={back} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
