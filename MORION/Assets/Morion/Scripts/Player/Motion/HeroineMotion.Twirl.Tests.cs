using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class TwirlTests
    {
        // HMOTION_TWIRL: the spin angle holds through the delay, wheels to a little past the full turn and settles
        // exactly on it; the axis lies across the blade; live: a spin started on the heroine's sword turns it off
        // rest, then puts it back exactly at rest.
        [AddonSelfTest]
        static IEnumerator TwirlTest(List<string> results)
        {
            bool curve = HeroineMotion.TwirlAngle(0.1f, 0.25f, 1f, 0.03f) == 0f
                && HeroineMotion.TwirlAngle(0.6f, 0.25f, 1f, 0.03f) > 90f
                && HeroineMotion.TwirlAngle(0.95f, 0.25f, 1f, 0.03f) > 360f
                && Mathf.Approximately(HeroineMotion.TwirlAngle(1f, 0.25f, 1f, 0.03f), 360f)
                && Mathf.Abs(HeroineMotion.TwirlAngle(0.9999f, 0.25f, 1f, 0.03f) - 360f) < 1f;
            float prev = -1f; bool rising = true;
            for (int i = 0; i <= 40; i++)
            {
                float a = HeroineMotion.TwirlAngle(0.25f + 0.75f * 0.82f * i / 40f, 0.25f, 1f, 0.03f);
                if (a < prev - 1e-3f) rising = false;
                prev = a;
            }
            Vector3 ax = HeroineMotion.TwirlAxis(Vector3.up, new Vector3(1f, 0.5f, 0f));
            Vector3 ax2 = HeroineMotion.TwirlAxis(Vector3.up, Vector3.up);
            bool axis = Mathf.Abs(Vector3.Dot(ax, Vector3.up)) < 1e-4f && ax.x > 0.99f
                && Mathf.Abs(Vector3.Dot(ax2, Vector3.up)) < 1e-4f && Mathf.Abs(ax2.magnitude - 1f) < 1e-4f;
            bool rule = curve && rising && axis;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.TwirlEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_TWIRL no heroine/twirl off or time paused (live not judged) curve={curve} rising={rising} axis={axis} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var blade = m.TwirlBladeForTest;
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            if (blade == null || !blade.gameObject.activeInHierarchy || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_TWIRL no sword in hand or she is down (live not judged) curve={curve} rising={rising} axis={axis} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            Quaternion rest = m.TwirlRestForTest;
            int t0 = m.Twirls, c0 = m.TwirlCuts, g0 = m.TwirlGleams;
            bool started = m.TwirlNowForTest();
            float maxOff = 0f, maxAng = 0f;
            float r1 = Time.realtimeSinceStartup, g1 = Time.time, span = m.Profile.TwirlDelay + m.Profile.TwirlSeconds + 0.25f;
            while (Time.time - g1 < span && Time.realtimeSinceStartup - r1 < 4f)
            {
                yield return null;
                if (blade == null) break;
                maxOff = Mathf.Max(maxOff, Quaternion.Angle(blade.localRotation, rest));
                maxAng = Mathf.Max(maxAng, m.TwirlAngleNow);
            }
            int cuts = m.TwirlCuts - c0;
            bool back = blade != null && Quaternion.Angle(blade.localRotation, rest) < 0.05f && !m.Twirling;
            if (cuts > 0)
            {
                results.Add($"HMOTION_TWIRL spin was cut (rolling, attacking or off the ground: live not judged) back={back} curve={curve} rising={rising} axis={axis} {((rule && back) ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = started && m.Twirls - t0 == 1 && maxOff > 60f && maxAng > 300f && back
                        && (m.Profile.TwirlGleamSparks <= 0 || Morion.Combat.HitFeedback.Instance == null || m.TwirlGleams - g0 == 1);
            bool ok = rule && live;
            results.Add($"HMOTION_TWIRL twirls={m.Twirls - t0} maxOff={maxOff:0} maxAng={maxAng:0} back={back} gleams={m.TwirlGleams - g0} curve={curve} rising={rising} axis={axis} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
