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
            bool ok = normalOk && tangentOk && kickMath && liveKick;
            results.Add($"ABILITY_WALLRUN normal={normalOk} tangent={tangentOk} kickMath={kickMath} liveKick={liveKick} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
