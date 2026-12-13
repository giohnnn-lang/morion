using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class LevelUpPoseTests
    {
        // HMOTION_LEVELUP: rules (the gather comes first and is over before the open-up is full; the open-up rises,
        // holds and settles; the exhale comes after the hold; all zero outside the pose); live on her: a level-up heard
        // starts the pose after its delay, it opens up fully and is over by its length. Moving, dodging, a hit or
        // leaving the ground cutting it is not judged.
        [AddonSelfTest]
        static IEnumerator LevelUpPoseTest(List<string> results)
        {
            bool gather = HeroineMotion.LevelUpGather(0f) == 0f && Mathf.Approximately(HeroineMotion.LevelUpGather(0.12f), 1f) && HeroineMotion.LevelUpGather(0.3f) == 0f;
            bool rise = HeroineMotion.LevelUpRise(0.1f) == 0f && HeroineMotion.LevelUpRise(0.5f) == 1f && HeroineMotion.LevelUpRise(0.25f) > 0f
                        && HeroineMotion.LevelUpRise(0.25f) < 1f && HeroineMotion.LevelUpRise(0.95f) == 0f && HeroineMotion.LevelUpRise(0.12f) == 0f;
            bool exhale = HeroineMotion.LevelUpExhale(0.5f) == 0f && HeroineMotion.LevelUpExhale(0.88f) > 0.9f && HeroineMotion.LevelUpExhale(1f) == 0f;
            bool rules = gather && rise && exhale;

            string live = "no heroine (not judged)"; bool liveOk = true;
            var hm = Object.FindFirstObjectByType<HeroineMotion>();
            if (hm != null && hm.isActiveAndEnabled && hm.BonesFound && hm.Profile != null && hm.Profile.Enabled && hm.Profile.LevelUpPoseEnabled && Time.timeScale >= 0.05f)
            {
                var P = hm.Profile;
                try
                {
                    hm.LevelUpClearForTest();
                    int p0 = hm.LevelUpPoses, c0 = hm.LevelUpCuts;
                    hm.LevelUpHeardForTest();
                    yield return null;
                    bool pending = hm.LevelUpPending || hm.LevelUpPoses > p0;
                    float peak = 0f; bool began = false;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup, total = P.LevelUpPoseDelay + P.LevelUpPoseSeconds;
                    while (Time.time - g0 < total + 0.4f && Time.realtimeSinceStartup - r0 < total + 5f)
                    {
                        yield return null;
                        if (hm.LevelUpPoses > p0) began = true;
                        peak = Mathf.Max(peak, hm.LevelUpAmount);
                    }
                    bool cut = hm.LevelUpCuts > c0;
                    bool over = !hm.LevelUpPending && hm.LevelUpAmount == 0f;
                    liveOk = cut || (pending && began && peak > 0.95f && over);
                    live = (cut ? "cut by moving/hit (not judged) " : "") + $"pending={pending} began={began} peak={peak:F2} over={over}";
                }
                finally { hm.LevelUpClearForTest(); }
            }
            bool ok = rules && liveOk;
            results.Add($"HMOTION_LEVELUP gather={gather} rise={rise} exhale={exhale} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
