using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class VictoryTests
    {
        // HMOTION_VICTORY: rules (the boss gives the full stance, an elite its share, anything else, a far fall or a
        // switched-off profile none; the proud curve rises, holds and settles; two nods fall inside the hold). Live on
        // her: a boss falling close by makes her react after the delay, the stance reaches full and settles by its
        // end; a far fall does nothing. Moving off or a hit cutting it is not judged.
        [AddonSelfTest]
        static IEnumerator VictoryTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            float far = P.VictoryRange + 5f;
            bool weight = HeroineMotion.VictoryWeight(P, true, false, 1f) == 1f
                          && Mathf.Abs(HeroineMotion.VictoryWeight(P, false, true, 1f) - P.VictoryEliteShare) < 1e-5f
                          && HeroineMotion.VictoryWeight(P, false, false, 1f) == 0f
                          && HeroineMotion.VictoryWeight(P, true, false, far) == 0f;
            P.VictoryEnabled = false;
            weight &= HeroineMotion.VictoryWeight(P, true, false, 1f) == 0f;
            P.VictoryEnabled = true;
            bool curve = HeroineMotion.VictoryCurve(0f) == 0f && HeroineMotion.VictoryCurve(1f) == 0f
                         && HeroineMotion.VictoryCurve(0.1f) > 0f && HeroineMotion.VictoryCurve(0.1f) < 1f
                         && HeroineMotion.VictoryCurve(0.5f) == 1f && HeroineMotion.VictoryCurve(0.9f) < 1f;
            float nodPeak = 0f; bool nodOutside = true;
            for (int i = 0; i <= 100; i++)
            {
                float u = i / 100f, n = HeroineMotion.VictoryNod(u);
                if (u <= 0.35f || u >= 0.65f) nodOutside &= n == 0f; else nodPeak = Mathf.Max(nodPeak, n);
            }
            bool nod = nodOutside && nodPeak > 0.5f;
            bool rules = weight && curve && nod;
            string ruleText = $"weight={weight} curve={curve} nod={nod}";
            Object.Destroy(P);

            string live = "no heroine (not judged)"; bool liveOk = true;
            var hm = Object.FindFirstObjectByType<HeroineMotion>();
            if (hm != null && hm.isActiveAndEnabled && hm.BonesFound && hm.Profile != null && hm.Profile.Enabled && hm.Profile.VictoryEnabled && Time.timeScale >= 0.05f)
            {
                var HP = hm.Profile;
                try
                {
                    hm.VictoryClearForTest();
                    hm.VictoryNoteForTest(false, false, hm.transform.position + Vector3.right * 2f);
                    bool plainIgnored = !hm.VictoryPending;
                    hm.VictoryNoteForTest(true, false, hm.transform.position + Vector3.right * (HP.VictoryRange + 10f));
                    bool farIgnored = !hm.VictoryPending;
                    int v0 = hm.Victories, c0 = hm.VictoryCuts;
                    hm.VictoryNoteForTest(true, false, hm.transform.position + Vector3.right * 2f);
                    bool pending = hm.VictoryPending;
                    float peak = 0f; bool began = false, settled = false;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    float total = HP.VictoryDelay + HP.VictorySeconds;
                    while (Time.time - g0 < total + 0.5f && Time.realtimeSinceStartup - r0 < total + 4f)
                    {
                        if (hm.Victories > v0) began = true;
                        peak = Mathf.Max(peak, hm.VictoryAmount);
                        if (began && !hm.VictoryPending && hm.VictoryAmount == 0f && Time.time - g0 > total + 0.05f) { settled = true; break; }
                        yield return null;
                    }
                    bool cut = hm.VictoryCuts > c0;
                    liveOk = cut || (plainIgnored && farIgnored && pending && began && peak > 0.9f && settled);
                    live = cut ? "cut short (not judged)" : $"ignored={plainIgnored && farIgnored} pending={pending} began={began} peak={peak:0.00} settled={settled}";
                }
                finally { hm.VictoryClearForTest(); }
            }
            bool ok = rules && liveOk;
            results.Add($"HMOTION_VICTORY {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
