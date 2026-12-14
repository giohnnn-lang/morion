using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_COPYSTRETCH self-test: rules (only near her and on the chance; the wait grows with the creature's lag).
    // Live on a free creature: her stretch pretended far off is ignored; one pretended 2 m away makes it, after its
    // short wait, grow tall near the full stretch (the same curve as hers) and settle back by itself. No creature /
    // time paused: reported, not judged.
    public static class CopyStretchTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterCopyStretchTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = MonsterBounce.CopyStretchJoins(5f, 8f, 0.2f, 0.75f) && !MonsterBounce.CopyStretchJoins(9f, 8f, 0.2f, 0.75f)
                        && !MonsterBounce.CopyStretchJoins(5f, 8f, 0.8f, 0.75f)
                        && Mathf.Abs(MonsterBounce.CopyStretchWait(0.4f, 0.9f, 0f) - 0.4f) < eps
                        && Mathf.Abs(MonsterBounce.CopyStretchWait(0.4f, 0.9f, 1f) - 1.3f) < eps
                        && Mathf.Abs(HeroineMotion.StretchCurve(0.5f) - 1f) < eps;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.CopyStretchEnabled) continue;
                    if (b.Profile.CopyStretchRadius < 3f || b.Profile.CopyStretchSeconds < 0.5f) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_COPYSTRETCH rule={rule} live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = mb.Profile;
            bool farNo = false, joined = false, over = false;
            float peak = 0f;
            try
            {
                mb.CopyStretchClearForTest();
                mb.CopyStretchFreeForTest = true;
                int n0 = mb.CopyStretches;
                MonsterBounce.CopyStretchRaiseForTest(mb.transform.position + Vector3.right * (P.CopyStretchRadius + 5f));
                float r = Time.realtimeSinceStartup, g = Time.time;
                while (mb != null && Time.time - g < 0.5f && Time.realtimeSinceStartup - r < 5f) yield return null;
                if (mb == null) { results.Add($"MMOTION_COPYSTRETCH rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                farNo = mb.CopyStretches == n0 && !mb.CopyStretching && !mb.CopyStretchWaiting;

                MonsterBounce.CopyStretchRaiseForTest(mb.transform.position + Vector3.right * 2f);
                float dur = Mathf.Max(0.3f, P.CopyStretchSeconds), wait = MonsterBounce.CopyStretchWait(P.CopyStretchDelay, P.CopyStretchLag, 1f);
                r = Time.realtimeSinceStartup; g = Time.time;
                while (mb != null && Time.time - g < wait + dur + 0.6f && Time.realtimeSinceStartup - r < wait + dur + 6f)
                {
                    yield return null;
                    if (mb == null) break;
                    if (mb.CopyStretching) joined = true;
                    peak = Mathf.Max(peak, mb.CopyStretchNow);
                    if (joined && !mb.CopyStretching) break;
                }
                if (mb == null) { results.Add($"MMOTION_COPYSTRETCH rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                joined = joined && mb.CopyStretches == n0 + 1;
                yield return null;
                if (mb != null) over = !mb.CopyStretching && Mathf.Abs(mb.CopyStretchNow) < eps;
            }
            finally { if (mb != null) mb.CopyStretchClearForTest(); }
            bool ok = rule && farNo && joined && over && peak > 0.95f;
            results.Add($"MMOTION_COPYSTRETCH rule={rule} farNo={farNo} joined={joined} peak={peak:F2} over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
