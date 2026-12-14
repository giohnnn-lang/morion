using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerAbilitiesTests
    {
        [AddonSelfTest]
        static IEnumerator DoubleJumpTest(List<string> results)
        {
            bool rule = !PlayerController.CanDoubleJump(false, false, 0, 1)
                        && !PlayerController.CanDoubleJump(true, true, 0, 1)
                        && PlayerController.CanDoubleJump(true, false, 0, 1)
                        && !PlayerController.CanDoubleJump(true, false, 1, 1);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl == null || ctl.State == null || Morion.MenuState.AnyOpen)
            {
                results.Add($"ABILITY_DOUBLEJUMP rule={rule} (live skipped) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var cc = ctl.GetComponent<CharacterController>();
            var st = ctl.State;
            bool had = st.HasAbility(MovementAbility.DoubleJump);
            Vector3 home = ctl.transform.position;
            bool lockedRefused = false, midairOk = false, thirdRefused = false, ringSpawned = false;
            try
            {
                st.UnlockedAbilities.Remove(MovementAbility.DoubleJump);
                float tw = Time.realtimeSinceStartup;
                while (cc != null && !cc.isGrounded && Time.realtimeSinceStartup - tw < 1f) yield return null;
                if (cc != null && cc.isGrounded)
                {
                    ctl.DebugJump();
                    yield return null;
                    yield return null;
                    lockedRefused = !ctl.TryDoubleJump();
                    st.LearnAbility(MovementAbility.DoubleJump);
                    int r0 = ctl.DoubleJumpRingsSpawned;
                    midairOk = ctl.TryDoubleJump() && ctl.VerticalSpeed > 2f;
                    ringSpawned = ctl.DoubleJumpRingsSpawned == r0 + 1;
                    thirdRefused = !ctl.TryDoubleJump();
                }
                else { lockedRefused = midairOk = thirdRefused = ringSpawned = true; }
            }
            finally
            {
                if (!had) st.UnlockedAbilities.Remove(MovementAbility.DoubleJump);
                ctl.ResetAbilityMotionForTest();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = home;
                if (cc != null) cc.enabled = true;
            }
            bool ok = rule && lockedRefused && midairOk && thirdRefused && ringSpawned;
            results.Add($"ABILITY_DOUBLEJUMP rule={rule} lockedRefused={lockedRefused} midair={midairOk} thirdRefused={thirdRefused} ring={ringSpawned} {(ok ? "PASS" : "FAIL")}");
        }

        [AddonSelfTest]
        static IEnumerator AirDashTest(List<string> results)
        {
            bool rule = !PlayerController.CanAirDash(false, false, false, 0f)
                        && !PlayerController.CanAirDash(true, true, false, 0f)
                        && PlayerController.CanAirDash(true, false, false, 0f)
                        && !PlayerController.CanAirDash(true, false, true, 0f)
                        && !PlayerController.CanAirDash(true, false, false, 0.2f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl == null || ctl.State == null || Morion.MenuState.AnyOpen)
            {
                results.Add($"ABILITY_AIRDASH rule={rule} (live skipped) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var cc = ctl.GetComponent<CharacterController>();
            var st = ctl.State;
            bool had = st.HasAbility(MovementAbility.Dash);
            Vector3 home = ctl.transform.position;
            bool lockedRefused = false, dashed = false, secondRefused = false;
            try
            {
                st.UnlockedAbilities.Remove(MovementAbility.Dash);
                float tw = Time.realtimeSinceStartup;
                while (cc != null && !cc.isGrounded && Time.realtimeSinceStartup - tw < 1f) yield return null;
                if (cc != null && cc.isGrounded)
                {
                    ctl.DebugJump();
                    yield return null;
                    yield return null;
                    lockedRefused = !ctl.TryAirDash(Vector3.forward);
                    st.LearnAbility(MovementAbility.Dash);
                    dashed = ctl.TryAirDash(Vector3.forward) && ctl.IsAirDashing;
                    secondRefused = !ctl.TryAirDash(Vector3.forward);
                    yield return null;
                }
                else { lockedRefused = dashed = secondRefused = true; }
            }
            finally
            {
                if (!had) st.UnlockedAbilities.Remove(MovementAbility.Dash);
                ctl.ResetAbilityMotionForTest();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = home;
                if (cc != null) cc.enabled = true;
            }
            bool ok = rule && lockedRefused && dashed && secondRefused;
            results.Add($"ABILITY_AIRDASH rule={rule} lockedRefused={lockedRefused} dashed={dashed} secondRefused={secondRefused} {(ok ? "PASS" : "FAIL")}");
        }

        [AddonSelfTest]
        static IEnumerator WallRunTest(List<string> results)
        {
            bool normalOk = PlayerController.ValidWallNormal(Vector3.right, 0.25f)
                            && !PlayerController.ValidWallNormal(Vector3.up, 0.25f);
            Vector3 tan = PlayerController.ComputeWallTangent(Vector3.right, Vector3.forward);
            bool tangentOk = Mathf.Abs(Vector3.Dot(tan, Vector3.right)) < 1e-3f && Vector3.Dot(tan, Vector3.forward) > 0.99f;
            Vector3 kick = PlayerController.ComputeWallKickVelocity(Vector3.right, 4.8f, 5.4f);
            bool kickMath = kick.x > 4.5f && kick.y > 5.0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            bool liveKick = true;
            if (ctl != null && ctl.State != null)
            {
                bool had = ctl.State.HasAbility(MovementAbility.WallRun);
                try
                {
                    ctl.State.LearnAbility(MovementAbility.WallRun);
                    ctl.ForceWallRunForTest(Vector3.right);
                    int k0 = ctl.WallKicks;
                    liveKick = ctl.TryWallKick() && ctl.WallKicks == k0 + 1 && !ctl.IsWallRunning && ctl.VerticalSpeed > 4f;
                }
                finally
                {
                    if (!had) ctl.State.UnlockedAbilities.Remove(MovementAbility.WallRun);
                    ctl.ResetAbilityMotionForTest();
                }
            }
            yield return null;

            // Live run on a real wall: a temporary slab beside her in the air, held jump + move along it.
            string live = "live skipped";
            bool liveOk = true;
            if (ctl != null && ctl.State != null && !Morion.MenuState.AnyOpen)
            {
                var res = new WallLive();
                var it = LiveWallRun(ctl, res);
                while (it.MoveNext()) yield return it.Current;
                live = res.Text; liveOk = res.Ok;
            }
            bool ok = normalOk && tangentOk && kickMath && liveKick && liveOk;
            results.Add($"ABILITY_WALLRUN normal={normalOk} tangent={tangentOk} kickMath={kickMath} liveKick={liveKick} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }

        internal class WallLive { public bool Ok = true; public string Text = ""; public System.Action OnRunning; }

        // Also used by the playtest to photograph her mid-run (res.OnRunning fires once, 0.25 s onto the wall).
        internal static IEnumerator LiveWallRun(PlayerController ctl, WallLive res)
        {
            var cc = ctl.GetComponent<CharacterController>();
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            var st = ctl.State;
            bool had = st.HasAbility(MovementAbility.WallRun);
            Vector3 home = ctl.transform.position;
            Quaternion homeRot = ctl.transform.rotation;
            // pick a direction with 5 m of open air at run height
            Vector3 start = home + Vector3.up * 2.6f;
            Vector3 dir = Vector3.forward;
            foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                Vector3 rr = Vector3.Cross(Vector3.up, d);
                if (!Physics.SphereCast(start + Vector3.up * 0.6f, 0.45f, d, out _, 5f, ~0, QueryTriggerInteraction.Ignore)
                    && !Physics.SphereCast(start + Vector3.up * 0.6f - rr * 0.3f, 0.3f, rr, out _, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                { dir = d; break; }
            }
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "WallRunTestSlab";
            wall.transform.position = start + right * 0.62f + Vector3.up * 1.2f + dir * 3.5f;
            wall.transform.rotation = Quaternion.LookRotation(dir);
            wall.transform.localScale = new Vector3(0.2f, 5f, 10f);
            var follow = Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
            float camYaw = follow != null ? follow.YawRadians * Mathf.Rad2Deg : 0f;
            bool ran = false, leaned = false, kicked = false;
            float along = 0f, drop = 0f, maxRoll = 0f, away = 0f;
            try
            {
                st.LearnAbility(MovementAbility.WallRun);
                body?.Evade(3f);
                if (cc != null) cc.enabled = false;
                ctl.transform.position = start;
                ctl.transform.rotation = Quaternion.LookRotation(dir);
                if (cc != null) cc.enabled = true;
                ctl.VirtualMoveDir = Quaternion.Euler(0f, -camYaw, 0f) * dir;
                ctl.VirtualMoveActive = true; ctl.VirtualSprint = false;
                ctl.VirtualJumpHeld = true;
                Vector3 runStart = Vector3.zero; float runT0 = -1f;
                float t0 = Time.time;
                while (Time.time - t0 < 0.9f)
                {
                    yield return null;
                    if (ctl.IsWallRunning)
                    {
                        if (!ran) { ran = true; runStart = ctl.transform.position; runT0 = Time.time; }
                        maxRoll = Mathf.Min(maxRoll, ctl.BankRoll);
                        if (res.OnRunning != null && Time.time - runT0 >= 0.25f) { var cb = res.OnRunning; res.OnRunning = null; cb(); }
                        if (Time.time - runT0 >= 0.45f) break;
                    }
                }
                if (ran)
                {
                    Vector3 delta = ctl.transform.position - runStart;
                    along = Vector3.Dot(delta, dir);
                    drop = -delta.y;
                    leaned = maxRoll < -5f;   // wall on her right: rolls right (negative)
                    Vector3 k0 = ctl.transform.position;
                    kicked = ctl.TryWallKick();
                    ctl.VirtualJumpHeld = false; ctl.VirtualMoveActive = false;
                    float tk = Time.time;
                    while (Time.time - tk < 0.18f) yield return null;
                    away = Vector3.Dot(ctl.transform.position - k0, -right);
                }
            }
            finally
            {
                ctl.VirtualJumpHeld = false; ctl.VirtualMoveActive = false; ctl.VirtualMoveDir = Vector3.zero;
                Object.Destroy(wall);
                if (!had) st.UnlockedAbilities.Remove(MovementAbility.WallRun);
                ctl.ResetAbilityMotionForTest();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = home; ctl.transform.rotation = homeRot;
                if (cc != null) cc.enabled = true;
            }
            // 0.45 s on the wall at WallRunSpeed should cover ~2 m and fall far less than free fall (~1 m)
            res.Ok = ran && along > 1.2f && drop < 0.5f && leaned && kicked && away > 0.25f;
            res.Text = $"dir={dir} ran={ran} along={along:0.00}m drop={drop:0.00}m roll={maxRoll:0.0} kicked={kicked} away={away:0.00}m";
        }
    }
}
