using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class SquintTests
    {
        // HMOTION_SQUINT: the lids are open at the swing start, narrowest (the share) by the strike, a little more
        // on the finisher, open again after; off when disabled; live: a swing makes the eyelid weight reach the
        // squint and never sit below it, and it lets go when the squint ends.
        [AddonSelfTest]
        static IEnumerator SquintTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            float mid = P.SquintRise + P.SquintHold * 0.5f, end = P.SquintRise + P.SquintHold + P.SquintRelax + 0.01f;
            float s0 = HeroineMotion.SquintAt(P, 0f, false), sMid = HeroineMotion.SquintAt(P, mid, false);
            float sFin = HeroineMotion.SquintAt(P, mid, true), sEnd = HeroineMotion.SquintAt(P, end, false), sNeg = HeroineMotion.SquintAt(P, -0.1f, false);
            float wantFin = Mathf.Clamp01(P.SquintShare * P.SquintFinisherMul), share = P.SquintShare;
            P.SquintEnabled = false;
            float sOff = HeroineMotion.SquintAt(P, mid, false);
            Object.DestroyImmediate(P);
            bool rule = s0 == 0f && Mathf.Abs(sMid - share) < 1e-5f && Mathf.Abs(sFin - wantFin) < 1e-5f && sFin > sMid
                && sEnd == 0f && sNeg == 0f && sOff == 0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Morion.Combat.Combatant>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BlinkEnabled || !m.Profile.SquintEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_SQUINT no heroine/blink or squint off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (m.BlinkShapes == 0)
            {
                results.Add($"HMOTION_SQUINT model has no eyelid shapes (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var Q = m.Profile;
            float want = Mathf.Clamp01(Q.SquintShare), secs = Q.SquintRise + Q.SquintHold + Q.SquintRelax + 0.2f;
            float peak = 0f, below = 0f, after = 1f; int frames = 0, n0 = m.Squints; bool dead = false;
            m.SquintSwingForTest(0);
            float g = Time.time, r = Time.realtimeSinceStartup;
            while (Time.time - g < secs && Time.realtimeSinceStartup - r < secs + 5f)
            {
                yield return null;
                if (Time.deltaTime <= 0f) continue;
                dead |= body != null && body.IsDead;
                peak = Mathf.Max(peak, m.SquintNow);
                below = Mathf.Max(below, m.SquintNow - m.BlinkWeight01);
                frames++;
            }
            after = m.SquintNow;
            string vals = $"peak={peak:0.000}/{want:0.000} below={below:0.0000} after={after:0.000} frames={frames} count={m.Squints - n0}";
            if (dead || frames < 5 || m.Squints - n0 > 1)
            {
                results.Add($"HMOTION_SQUINT she fell, swung again or too few frames (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // the hold is short: at a low frame rate the narrowest frame may fall just outside it
            bool live = peak <= want + 1e-5f && peak > want * 0.8f && below <= 1e-5f && after == 0f && m.Squints - n0 >= 1;
            bool ok = rule && live;
            results.Add($"HMOTION_SQUINT {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
