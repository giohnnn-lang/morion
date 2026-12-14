using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class GreetBowTests
    {
        // HMOTION_GREETBOW: rules (the bow waits, goes down, holds and rises, 0 before and after; the length adds up;
        // her pace allows all of it standing, part of it walking, none running). Hook: a greeting meant for a spot far
        // from her, or from a villager too far off, gets no bow; one meant for her does (when she is free to bow and
        // not running). Live: the bow reaches about the set depth scaled by her pace, never more, and is over by its
        // length. No heroine / bow off / time paused / she is down, busy or running: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator GreetBowTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = HeroineMotion.GreetBowCurve(0.1f, 0.3f, 0.35f, 0.3f, 0.5f) < eps
                        && HeroineMotion.GreetBowCurve(-1f, 0.3f, 0.35f, 0.3f, 0.5f) < eps
                        && Mathf.Abs(HeroineMotion.GreetBowCurve(0.3f + 0.35f + 0.15f, 0.3f, 0.35f, 0.3f, 0.5f) - 1f) < eps
                        && HeroineMotion.GreetBowCurve(0.3f + 0.175f, 0.3f, 0.35f, 0.3f, 0.5f) > 0.2f
                        && HeroineMotion.GreetBowCurve(0.3f + 0.175f, 0.3f, 0.35f, 0.3f, 0.5f) < 0.8f
                        && HeroineMotion.GreetBowCurve(1.46f, 0.3f, 0.35f, 0.3f, 0.5f) < eps
                        && Mathf.Abs(HeroineMotion.GreetBowLength(0.3f, 0.35f, 0.3f, 0.5f) - 1.45f) < eps
                        && Mathf.Abs(HeroineMotion.GreetBowPace(0.2f, 0.6f, 4f) - 1f) < eps
                        && HeroineMotion.GreetBowPace(2.3f, 0.6f, 4f) > 0.2f && HeroineMotion.GreetBowPace(2.3f, 0.6f, 4f) < 0.8f
                        && HeroineMotion.GreetBowPace(5f, 0.6f, 4f) < eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.GreetBowEnabled
                || Time.timeScale < 0.05f || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_GREETBOW no heroine/bow off/she is down or time paused (hook and live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            Vector3 me = m.transform.position;
            bool farNo = true, villagerFarNo = true, mine = true, depth = true, over = true;
            float peak = 0f, scale = 1f; string note = "";
            try
            {
                m.GreetBowClearForTest();
                int b0 = m.GreetBows;
                m.GreetBowHookForTest(me + Vector3.right * 3f, me + Vector3.right * (P.GreetBowMatch + 40f));
                farNo = m.GreetBows == b0 && !m.Bowing;
                m.GreetBowHookForTest(me + Vector3.right * (P.GreetBowReach + 30f), me);
                villagerFarNo = m.GreetBows == b0 && !m.Bowing;

                scale = HeroineMotion.GreetBowPace(m.PlanarSpeed, P.GreetBowStillSpeed, P.GreetBowNoneSpeed);
                if (!m.GreetBowFreeForTest || scale <= 0.2f) note = " live=(not judged: she is busy or moving)";
                else
                {
                    m.GreetBowHookForTest(me + Vector3.right * 3f, me);
                    mine = m.GreetBows == b0 + 1 && m.Bowing;
                    float len = HeroineMotion.GreetBowLength(P.GreetBowDelay, P.GreetBowDown, P.GreetBowHold, P.GreetBowUp);
                    float g = Time.time, r = Time.realtimeSinceStartup; bool cut = false; float minPace = scale;
                    while (m != null && m.Bowing && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (m == null) break;
                        peak = Mathf.Max(peak, m.GreetBowSpineNow);
                        minPace = Mathf.Min(minPace, HeroineMotion.GreetBowPace(m.PlanarSpeed, P.GreetBowStillSpeed, P.GreetBowNoneSpeed));
                        if (!m.GreetBowFreeForTest) cut = true;
                    }
                    if (m == null || cut) note = " live=(not judged: she got busy mid-bow)";
                    else
                    {
                        // her pace may only make it smaller after it starts
                        depth = P.GreetBowSpineDeg <= 0.5f || (peak <= P.GreetBowSpineDeg * scale + eps && peak >= P.GreetBowSpineDeg * minPace * 0.9f - eps);
                        over = !m.Bowing && Time.time - g <= len + 0.2f;
                    }
                }
            }
            finally { if (m != null) m.GreetBowClearForTest(); }

            bool ok = rule && farNo && villagerFarNo && mine && depth && over;
            results.Add($"HMOTION_GREETBOW rule={rule} farNo={farNo} villagerFarNo={villagerFarNo} mine={mine} depth={depth}({peak:0.0}/{P.GreetBowSpineDeg * scale:0.0}) over={over}{note} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
