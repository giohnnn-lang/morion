using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ConnectTests
    {
        // HMOTION_CONNECT: a hurt monster counts only inside the window after a swing, close by, once per swing;
        // critical, kill and finisher make the kick bigger; live: a throw-away monster body in front of her, hurt
        // just after a swing, tips her chest back near the profile peak (counted once even if hurt twice) and it
        // settles back.
        [AddonSelfTest]
        static IEnumerator ConnectTest(List<string> results)
        {
            var P = Morion.Data.HeroineMotionProfile.LoadOrDefault();
            bool rule = HeroineMotion.ConnectDue(true, false, 0.2f, 0.45f, 1.5f, 3.2f)
                && !HeroineMotion.ConnectDue(true, true, 0.2f, 0.45f, 1.5f, 3.2f)
                && !HeroineMotion.ConnectDue(true, false, 0.6f, 0.45f, 1.5f, 3.2f)
                && !HeroineMotion.ConnectDue(true, false, -0.1f, 0.45f, 1.5f, 3.2f)
                && !HeroineMotion.ConnectDue(true, false, 0.2f, 0.45f, 4f, 3.2f)
                && !HeroineMotion.ConnectDue(false, false, 0.2f, 0.45f, 1.5f, 3.2f)
                && HeroineMotion.ConnectPeak(P, true, true, true) > HeroineMotion.ConnectPeak(P, false, false, false);

            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            var hb = hm != null ? hm.GetComponent<Combatant>() : null;
            if (hm == null || !hm.BonesFound || !hm.Profile.ConnectEnabled || (hb != null && hb.IsDead) || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_CONNECT rule={rule} no heroine, off, dead or time stopped (live not judged) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var HP = hm.Profile;
            var go = new GameObject("ConnectSelfTestMonster");
            Vector3 fwd = hm.transform.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            go.transform.position = hm.transform.position + fwd * 1.2f;
            var c = go.AddComponent<Combatant>();
            c.Init(10f, 0f);
            float peak = 0f, end = 0f, want = HeroineMotion.ConnectPeak(HP, false, false, false);
            int got = 0, f0 = hm.FramesApplied;
            try
            {
                int n0 = hm.Connects;
                hm.ConnectSwingForTest(0);
                hm.ConnectHitForTest(c, false, false);
                hm.ConnectHitForTest(c, false, false);   // a second hit in the same swing adds nothing
                got = hm.Connects - n0;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < 1.2f && Time.realtimeSinceStartup - r0 < 5f)
                {
                    yield return null;
                    peak = Mathf.Max(peak, hm.ConnectValue);
                }
                end = Mathf.Abs(hm.ConnectValue);
            }
            finally { if (go != null) Object.Destroy(go); }
            bool ran = hm.FramesApplied - f0 >= 10;
            bool live = got == 1 && (!ran || (peak > want * 0.7f && peak < want * 1.3f && end < want * 0.1f));
            bool ok = rule && live;
            results.Add($"HMOTION_CONNECT rule={rule} counted={got} peak={peak:0.00}/{want:0.00} end={end:0.000}{(ran ? "" : " (motion idle, peak not judged)")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
