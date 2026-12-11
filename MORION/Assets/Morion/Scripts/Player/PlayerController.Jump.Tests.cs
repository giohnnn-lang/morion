using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerJumpTests
    {
        // Drive a JumpGate frame by frame: `groundFrames` on the ground, then airborne (falling) and the press
        // comes `pressAfterAir` s after leaving the ground. Returns whether that press jumped before `airMax` s.
        static bool CoyoteSim(float fps, float pressAfterAir, float coyote, float buffer)
        {
            var g = new JumpGate(); g.Reset(); float dt = 1f / fps;
            for (int i = 0; i < 10; i++) { g.Tick(dt, true, -1f); g.TryConsume(coyote, -1f); g.Age(dt); }
            float t = 0f; bool pressed = false;
            while (t < 0.5f)
            {
                t += dt;
                g.Tick(dt, false, -2f);
                if (!pressed && t >= pressAfterAir - 1e-5f) { g.Press(buffer); pressed = true; }
                if (g.TryConsume(coyote, -2f)) return true;
                g.Age(dt);
            }
            return false;
        }

        // Falling, the press comes `pressBeforeLanding` s before the landing frame. Returns whether she jumps on landing.
        static bool BufferSim(float fps, float pressBeforeLanding, float coyote, float buffer)
        {
            var g = new JumpGate(); g.Reset(); float dt = 1f / fps;
            g.Tick(dt, false, -2f); g.SinceGround = 1f;   // well past coyote time
            int landFrame = Mathf.CeilToInt(0.5f * fps), pressFrame = landFrame - Mathf.RoundToInt(pressBeforeLanding * fps);
            for (int f = 0; f <= landFrame; f++)
            {
                bool grounded = f == landFrame;
                g.Tick(dt, grounded, grounded ? -1f : -2f);
                if (f == pressFrame) g.Press(buffer);
                bool jumped = g.TryConsume(coyote, grounded ? -1f : -2f);
                if (jumped) return grounded;   // jumping in mid-air would be wrong
                g.Age(dt);
            }
            return false;
        }

        // HMOTION_JUMP: coyote time lets a press a little after walking off an edge still jump (not a late one);
        // a press a little before landing is remembered and jumps on touch-down (not an early one); neither
        // allows a second jump in the air; the same at 30, 60 and 144 fps. Falling uses the heavier gravity.
        // Live (when she is standing still on the ground): the playtest jump reaches about JumpSpeed^2/2g,
        // a second jump in mid-air is refused, she springs tall on take-off (squash spring < -0.03), and lands again. Her place is put back after.
        [AddonSelfTest]
        static IEnumerator JumpTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            float c = 0.1f, b = 0.12f;
            bool ok = true; var why = new List<string>();
            foreach (float fps in new[] { 30f, 60f, 144f })
            {
                if (!CoyoteSim(fps, 0.05f, c, b)) { ok = false; why.Add($"coyote@{fps}"); }
                if (CoyoteSim(fps, 0.2f, c, b)) { ok = false; why.Add($"late@{fps}"); }
                if (!BufferSim(fps, 0.07f, c, b)) { ok = false; why.Add($"buffer@{fps}"); }
                if (BufferSim(fps, 0.25f, c, b)) { ok = false; why.Add($"early@{fps}"); }
            }
            // old rule with both windows at 0: only an on-ground press jumps
            if (CoyoteSim(60f, 0.02f, 0f, 0f)) { ok = false; why.Add("coyote0"); }
            { // no double jump: after a jump, a press while rising does nothing
                var g = new JumpGate(); g.Reset();
                g.Tick(1f / 60f, true, -1f); g.Press(b);
                bool first = g.TryConsume(c, -1f);
                g.Tick(1f / 60f, false, 4f); g.Press(b);
                bool second = g.TryConsume(c, 4f);
                if (!first || second) { ok = false; why.Add($"double first={first} second={second}"); }
            }
            if (PlayerController.FallGravityScale(-3f, false, 1.2f) != 1.2f || PlayerController.FallGravityScale(3f, false, 1.2f) != 1f
                || PlayerController.FallGravityScale(-3f, true, 1.2f) != 1f) { ok = false; why.Add("fallScale"); }

            string live = "no heroine (skipped)";
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && !Morion.MenuState.AnyOpen)
            {
                var cc = ctl.GetComponent<CharacterController>();
                var me = ctl.GetComponent<Morion.Combat.Combatant>();
                Vector3 home = ctl.transform.position;
                float tw = Time.realtimeSinceStartup;
                while (cc != null && !cc.isGrounded && Time.realtimeSinceStartup - tw < 1f) yield return null;
                if (cc == null || !cc.isGrounded || (me != null && me.IsDead) || ctl.IsDodging) live = "not standing (not judged)";
                else
                {
                    int jumps0 = ctl.Jumps;
                    float y0 = ctl.transform.position.y, top = y0;
                    bool went = ctl.DebugJump();
                    bool again = false, knocked = false, landed = false;
                    float tallest = 0f;
                    float t0 = Time.realtimeSinceStartup;
                    yield return null;
                    while (Time.realtimeSinceStartup - t0 < 2.5f)
                    {
                        top = Mathf.Max(top, ctl.transform.position.y);
                        if (Time.realtimeSinceStartup - t0 < 0.3f) tallest = Mathf.Min(tallest, ctl.SquashAmount);
                        if (me != null && me.KnockVelocity.sqrMagnitude > 0.25f) knocked = true;
                        if (!again && ctl.VerticalSpeed > 1f) again = ctl.DebugJump();   // mid-air, still rising
                        if (Time.realtimeSinceStartup - t0 > 0.2f && cc.isGrounded) { landed = true; break; }
                        yield return null;
                    }
                    // the landing camera dip: right after touch-down the camera kick offset dips below its rest
                    var cam = Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
                    float dipLow = 0f;
                    if (landed && cam != null)
                    {
                        float td = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - td < 0.25f) { dipLow = Mathf.Min(dipLow, cam.KickOffset.y); yield return null; }
                    }
                    bool dipExpected = landed && cam != null && P.LandCamDip > 0.01f && ctl.LastLandStrength >= P.LandCamDipMinStrength;
                    float grav = -Physics.gravity.y;
                    float want = P.JumpSpeed * P.JumpSpeed / (2f * Mathf.Max(0.1f, grav));
                    float rise = top - y0;
                    if (knocked) live = $"knocked during jump (not judged) rise={rise:0.00}";
                    else
                    {
                        bool stretched = P.JumpTakeoffStretch < 0.5f || tallest < -0.03f;
                        bool dipped = !dipExpected || dipLow < -0.005f;
                        bool liveOk = went && ctl.Jumps == jumps0 + 1 && !again && landed && rise > want * 0.75f && rise < want * 1.2f && stretched && dipped;
                        if (!liveOk) { ok = false; why.Add("live"); }
                        live = $"went={went} again={again} landed={landed} rise={rise:0.00} want={want:0.00} takeoffStretch={tallest:0.00} land={ctl.LastLandStrength:0.00} camDip={dipLow:0.000}";
                    }
                    if (cc != null) cc.enabled = false;
                    ctl.transform.position = home;
                    if (cc != null) cc.enabled = true;
                }
            }
            results.Add($"HMOTION_JUMP coyote/buffer 30-144fps {(why.Count == 0 ? "ok" : string.Join(",", why))} live {live} " +
                        $"profile speed={P.JumpSpeed:0.0} coyote={P.JumpCoyoteSeconds:0.00} buffer={P.JumpBufferSeconds:0.00} cut={P.JumpReleaseCut:0.00} fall={P.JumpFallGravityScale:0.00} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
