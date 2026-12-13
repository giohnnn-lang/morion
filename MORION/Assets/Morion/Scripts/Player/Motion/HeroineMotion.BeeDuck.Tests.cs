using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class BeeDuckTests
    {
        // HMOTION_BEEDUCK: rules (due only for a close, head-height bee when she is up, off guard and cooled down; the
        // side test; the envelope is 0 at both ends, full over 0.15..0.35). Hook: a startled bee right by her (through
        // FlowerBees.Startled) starts a duck; one far off or a self-test bee does not. Live, bee on her right: the head
        // tilts left (+), turns left (-), pulls back and a shoulder rises, close to the full amounts, over by its
        // length; then a bee on her left mirrors the tilt and turn. No heroine, duck off or time paused: the live
        // parts are reported, not judged.
        [AddonSelfTest]
        static IEnumerator BeeDuckTest(List<string> results)
        {
            bool rule = HeroineMotion.BeeDuckDue(true, false, 1f, 1.6f, 1f, 2.2f, 0f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(false, false, 1f, 1.6f, 1f, 2.2f, 0f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(true, true, 1f, 1.6f, 1f, 2.2f, 0f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(true, false, 2f, 1.6f, 1f, 2.2f, 0f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(true, false, 1f, 1.6f, 3f, 2.2f, 0f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(true, false, 1f, 1.6f, -1f, 2.2f, 0f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(true, false, 1f, 1.6f, 1f, 2.2f, 0.9f, 0.5f, 5f, 4f)
                        && !HeroineMotion.BeeDuckDue(true, false, 1f, 1.6f, 1f, 2.2f, 0f, 0.5f, 1f, 4f)
                        && HeroineMotion.BeeDuckSideOf(new Vector3(1f, 0.5f, 0.2f), Vector3.right) == 1f
                        && HeroineMotion.BeeDuckSideOf(new Vector3(-1f, 0f, 0f), Vector3.right) == -1f
                        && HeroineMotion.BeeDuckEnvelope(0f) == 0f && HeroineMotion.BeeDuckEnvelope(1f) == 0f
                        && Mathf.Abs(HeroineMotion.BeeDuckEnvelope(0.25f) - 1f) < 1e-4f
                        && HeroineMotion.BeeDuckEnvelope(0.07f) > 0f && HeroineMotion.BeeDuckEnvelope(0.07f) < 1f
                        && HeroineMotion.BeeDuckEnvelope(0.7f) > 0f && HeroineMotion.BeeDuckEnvelope(0.7f) < 1f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BeeDuckEnabled || Time.timeScale < 0.05f
                || m.GuardWeight > m.Profile.BeeDuckMaxGuard)
            {
                results.Add($"HMOTION_BEEDUCK no heroine/duck off/on guard or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float len = Mathf.Max(0.1f, P.BeeDuckSeconds);
            bool hooked = false, farNo = false, testNo = false, overR = false, overL = false;
            float tiltR = 0f, turnR = 0f, back = 0f, sh = 0f, tiltL = 0f, turnL = 0f;
            try
            {
                yield return null;   // the motion hooks itself on its first step
                Vector3 right = m.BeeDuckRightForTest;
                Vector3 fwd = Vector3.Cross(right, Vector3.up);
                Vector3 head = m.BeeDuckFeetForTest + Vector3.up * 1.1f;

                m.BeeDuckClearForTest();
                int d0 = m.BeeDucks;
                FlowerBees.StartledForTest(head + fwd * (P.BeeDuckRadius + 2f));
                farNo = m.BeeDucks == d0 && !m.BeeDucking;
                FlowerBees.StartledForTest(head + right * 0.6f);
                hooked = m.BeeDucks == d0 + 1 && m.BeeDucking && m.BeeDuckSide == 1f;
                m.BeeDuckClearForTest();
                d0 = m.BeeDucks;
                FlowerBees.StartledForTest(head + right * 0.6f, true);   // a self-test bee is ignored
                testNo = m.BeeDucks == d0 && !m.BeeDucking;

                m.BeeDuckClearForTest();
                m.BeeDuckForTest(head + right * 0.6f);
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m.BeeDucking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    tiltR = Mathf.Max(tiltR, m.BeeDuckTiltNow); turnR = Mathf.Min(turnR, m.BeeDuckTurnNow);
                    back = Mathf.Max(back, m.BeeDuckBackNow); sh = Mathf.Max(sh, m.BeeDuckShoulderNow);
                }
                overR = !m.BeeDucking && Time.time - g <= len + 0.2f;

                m.BeeDuckClearForTest();
                m.BeeDuckForTest(head - right * 0.6f);
                g = Time.time; r = Time.realtimeSinceStartup;
                while (m.BeeDucking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    tiltL = Mathf.Min(tiltL, m.BeeDuckTiltNow); turnL = Mathf.Max(turnL, m.BeeDuckTurnNow);
                }
                overL = !m.BeeDucking && Time.time - g <= len + 0.2f;
            }
            finally { if (m != null) m.BeeDuckClearForTest(); }
            bool Near(float v, float full) => full <= 0.5f || (v > full * 0.85f && v <= full + 1e-3f);
            bool right_ = Near(tiltR, P.BeeDuckTiltDeg) && Near(-turnR, P.BeeDuckTurnDeg) && Near(back, P.BeeDuckBackDeg) && Near(sh, P.BeeDuckShoulderDeg);
            bool left_ = Near(-tiltL, P.BeeDuckTiltDeg) && Near(turnL, P.BeeDuckTurnDeg);
            bool ok = rule && hooked && farNo && testNo && right_ && overR && left_ && overL;
            results.Add($"HMOTION_BEEDUCK rule={rule} hooked={hooked} far={farNo} testBee={testNo} right={right_}({tiltR:0.0}/{turnR:0.0}/{back:0.0}/{sh:0.0}) over={overR} left={left_}({tiltL:0.0}/{turnL:0.0}) overLeft={overL} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
