using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_COPYHOP self-test: rules (only near her and on the chance; the hop crouches first, is highest halfway
    // through the air part and squashes on landing). Live on a free creature: her jump pretended far off is ignored;
    // one pretended 2 m away makes it, after its short wait, hop near the set height and land by itself. No creature /
    // time paused: reported, not judged.
    public static class CopyHopTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterCopyHopTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = MonsterBounce.CopyHopJoins(5f, 8f, 0.2f, 0.75f) && !MonsterBounce.CopyHopJoins(9f, 8f, 0.2f, 0.75f)
                        && !MonsterBounce.CopyHopJoins(5f, 8f, 0.8f, 0.75f)
                        && Mathf.Abs(MonsterBounce.CopyHopLift(0.1f, 0.2f)) < eps && Mathf.Abs(MonsterBounce.CopyHopLift(0.6f, 0.2f) - 1f) < eps
                        && Mathf.Abs(MonsterBounce.CopyHopLift(1f, 0.2f)) < eps
                        && Mathf.Abs(MonsterBounce.CopyHopSquash(0.1f, 0.2f) - 1f) < eps
                        && MonsterBounce.CopyHopSquash(0.6f, 0.2f) < -0.5f
                        && MonsterBounce.CopyHopSquash(0.95f, 0.2f) > 0f;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.CopyHopEnabled) continue;
                    if (b.Profile.CopyHopRadius < 3f || b.Profile.CopyHopSeconds < 0.3f) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_COPYHOP rule={rule} live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = mb.Profile;
            bool farNo = false, joined = false, over = false;
            float peak = 0f;
            try
            {
                mb.CopyHopClearForTest();
                mb.CopyHopFreeForTest = true;
                int n0 = mb.CopyHops;
                MonsterBounce.CopyHopRaiseForTest(mb.transform.position + Vector3.right * (P.CopyHopRadius + 5f));
                float r = Time.realtimeSinceStartup, g = Time.time;
                while (mb != null && Time.time - g < 0.5f && Time.realtimeSinceStartup - r < 5f) yield return null;
                if (mb == null) { results.Add($"MMOTION_COPYHOP rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                farNo = mb.CopyHops == n0 && !mb.CopyHopping && !mb.CopyHopWaiting;

                MonsterBounce.CopyHopRaiseForTest(mb.transform.position + Vector3.right * 2f);
                float dur = Mathf.Max(0.15f, P.CopyHopSeconds), wait = Mathf.Max(0f, P.CopyHopDelay) + Mathf.Max(0f, P.CopyHopLag);
                r = Time.realtimeSinceStartup; g = Time.time;
                while (mb != null && Time.time - g < wait + dur + 0.6f && Time.realtimeSinceStartup - r < wait + dur + 6f)
                {
                    yield return null;
                    if (mb == null) break;
                    if (mb.CopyHopping) joined = true;
                    peak = Mathf.Max(peak, mb.CopyHopLiftNow);
                    if (joined && !mb.CopyHopping) break;
                }
                if (mb == null) { results.Add($"MMOTION_COPYHOP rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                joined = joined && mb.CopyHops == n0 + 1;
                yield return null;
                if (mb != null) over = !mb.CopyHopping && Mathf.Abs(mb.CopyHopLiftNow) < eps;
            }
            finally { if (mb != null) mb.CopyHopClearForTest(); }
            bool ok = rule && farNo && joined && over && (P.CopyHopHeight <= 0.01f || peak > P.CopyHopHeight * 0.9f);
            results.Add($"MMOTION_COPYHOP rule={rule} farNo={farNo} joined={joined} peak={peak:F3} over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
