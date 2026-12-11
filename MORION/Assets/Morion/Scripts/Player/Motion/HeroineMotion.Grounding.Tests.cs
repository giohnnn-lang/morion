using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class GroundingTests
    {
        // HMOTION_GROUNDSTEADY: a one-frame drop of the controller's grounded flag while she neither rises nor falls
        // keeps her on the ground; a longer drop, a jump or a fall does not; live: over a second she is never
        // "off the ground" for a single frame on her own (prints how many flicker frames were held).
        [AddonSelfTest]
        static IEnumerator GroundSteadyTest(List<string> results)
        {
            bool rule = HeroineMotion.SteadyGrounded(true, 0f, 5f, 0.1f, 1f)
                && HeroineMotion.SteadyGrounded(false, 0.02f, 0.1f, 0.1f, 1f)
                && !HeroineMotion.SteadyGrounded(false, 0.3f, 0.1f, 0.1f, 1f)
                && !HeroineMotion.SteadyGrounded(false, 0.02f, 4f, 0.1f, 1f)
                && !HeroineMotion.SteadyGrounded(false, 0.02f, -3f, 0.1f, 1f)
                && !HeroineMotion.SteadyGrounded(false, 0.02f, 0f, 0f, 1f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_GROUNDSTEADY no heroine or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // A lone "off" frame between "on" frames is the twitch this removes.
            int frames = 0, rawOff = 0, lone = 0, held0 = m.GroundFlickers;
            bool prev2 = true, prev1 = true;
            float r0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - r0 < 1f)
            {
                yield return null;
                frames++;
                if (!m.GroundedRaw) rawOff++;
                bool now = m.Grounded;
                if (prev2 && !prev1 && now) lone++;
                prev2 = prev1; prev1 = now;
            }
            int held = m.GroundFlickers - held0;
            bool ok = rule && lone <= 1;   // one stair-step snap (a real vertical jump in a frame) may still show
            results.Add($"HMOTION_GROUNDSTEADY frames={frames} rawOff={rawOff} held={held} loneOff={lone} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
