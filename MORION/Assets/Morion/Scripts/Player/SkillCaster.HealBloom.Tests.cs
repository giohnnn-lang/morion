using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // SKILL_HEALBLOOM self-test: rules (on the patch within its radius; each tick gives share x heal / ticks, nothing for
    // a patch with no life). Live on her caster: a patch at her feet ticks while she stands on it and (test flag on)
    // mends her by the per-tick share each tick, and its blooms rise; a patch far away never ticks; with the flag off
    // it ticks but mends nothing; the patch ends after its life. No caster, no heroine or the feature off: reported,
    // not judged.
    public static class HealBloomTests
    {
        [AddonSelfTest]
        static IEnumerator SkillHealBloomTest(List<string> results)
        {
            bool rule = SkillCaster.OnBloom(1f, 1.8f) && !SkillCaster.OnBloom(2f, 1.8f)
                        && Mathf.Abs(SkillCaster.BloomPerTick(100f, 0.3f, 4f, 0.5f) - 3.75f) < 1e-4f
                        && SkillCaster.BloomPerTick(100f, 0.3f, 0f, 0.5f) == 0f && SkillCaster.BloomPerTick(-5f, 0.3f, 4f, 0.5f) == 0f;

            string live = "(not judged: no heroine or caster)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var sc = ctl != null ? ctl.GetComponent<SkillCaster>() : null;
            var L = UiSkin.Look;
            if (sc != null && (L == null || !L.HealBloomEnabled)) live = "(not judged: heal bloom off)";
            else if (sc != null && Time.timeScale < 0.05f) live = "(not judged: time paused)";
            else if (sc != null)
            {
                bool ticked = false, mended = false, puffs = false, farNone = false, flagOff = false, ended = false;
                float tick = Mathf.Max(0.05f, L.HealBloomTick);
                try
                {
                    BloomRun(sc, ctl.transform.position, true, out int t1, out float g1, out int p1);
                    for (float w = 0f; w < tick * 2.6f + 0.2f; w += Time.deltaTime > 0f ? Time.deltaTime : 0.02f) yield return null;
                    t1 = sc.BloomTicks - t1; g1 = sc.BloomGiven - g1; p1 = sc.BloomPuffs - p1;
                    float per = SkillCaster.BloomPerTick(100f, L.HealBloomShare, L.HealBloomSeconds, L.HealBloomTick);
                    ticked = t1 >= 2;
                    mended = Mathf.Abs(g1 - per * t1) < 0.01f && g1 > 0f;
                    puffs = p1 > 0 || Morion.Combat.HitFeedback.Instance == null;

                    BloomRun(sc, ctl.transform.position + Vector3.right * (L.HealBloomRadius + 40f), true, out int t2, out _, out _);
                    for (float w = 0f; w < tick * 2.6f; w += Time.deltaTime > 0f ? Time.deltaTime : 0.02f) yield return null;
                    farNone = sc.BloomTicks == t2;

                    BloomRun(sc, ctl.transform.position, false, out int t3, out float g3, out _);
                    for (float w = 0f; w < tick * 2.6f; w += Time.deltaTime > 0f ? Time.deltaTime : 0.02f) yield return null;
                    flagOff = sc.BloomTicks > t3 && Mathf.Abs(sc.BloomGiven - g3) < 1e-4f;

                    float g0 = Time.time;
                    while (sc.BloomLeft > 0f && Time.time - g0 < L.HealBloomSeconds + 0.5f) yield return null;
                    ended = sc.BloomLeft <= 0f;
                }
                finally
                {
                    SkillCaster.BloomLiveForTest = false;
                    if (sc != null) sc.HealBloomClearForTest();
                }
                liveOk = ticked && mended && puffs && farNone && flagOff && ended;
                live = $"ticked={ticked} mended={mended} puffs={puffs} farNone={farNone} flagOff={flagOff} ended={ended}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"SKILL_HEALBLOOM rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static void BloomRun(SkillCaster sc, Vector3 at, bool live, out int ticks, out float given, out int puffs)
        {
            SkillCaster.BloomLiveForTest = live;
            sc.HealBloomForTest(at, 100f);
            ticks = sc.BloomTicks; given = sc.BloomGiven; puffs = sc.BloomPuffs;
        }
    }
}
