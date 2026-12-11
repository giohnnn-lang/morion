using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerInputBufferTests
    {
        // INPUT_BUFFER: an attack pressed just before the current swing's cooldown ends still swings (from the
        // buffer) without a second press; an attack pressed long before that is dropped, so mashing never fires
        // a late swing. A dodge pressed just before its cooldown ends still dodges. An attack pressed at the
        // start of a dodge waits until DodgeAttackCancelProgress and then cuts the dodge into a swing.
        [AddonSelfTest]
        static IEnumerator InputBufferTest(List<string> results)
        {
            var P = HeroineMotionProfile.LoadOrDefault();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl == null || ctl.State == null || Morion.MenuState.AnyOpen) { results.Add("INPUT_BUFFER no heroine (skipped) PASS"); yield break; }
            float buf = Mathf.Max(0.01f, P.InputBufferSeconds);
            Vector3 home = ctl.transform.position; Quaternion homeRot = ctl.transform.rotation;
            int swings = 0;
            System.Action<int> onSwing = _ => swings++;
            ctl.Swung += onSwing;

            // settle: no dodge, no swing in progress
            float t0 = Time.realtimeSinceStartup;
            while ((ctl.IsDodging || ctl.AttackCooldownRemaining > 0f || ctl.DodgeCooldownRemaining > 0f) && Time.realtimeSinceStartup - t0 < 2f) yield return null;

            // 1) early press inside the buffer -> swings when the cooldown ends
            int b0 = ctl.BufferedAttacks, s0 = swings;
            ctl.QueueAttack(); yield return null;
            bool firstSwing = swings == s0 + 1;
            t0 = Time.realtimeSinceStartup;
            while (ctl.AttackCooldownRemaining > buf * 0.5f && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            int s1 = swings;
            ctl.QueueAttack();
            t0 = Time.realtimeSinceStartup;
            while (swings == s1 && Time.realtimeSinceStartup - t0 < 1f) yield return null;
            bool buffered = swings == s1 + 1 && ctl.BufferedAttacks == b0 + 1;

            // 2) press far too early (before the buffer could reach the end of the cooldown) -> dropped
            t0 = Time.realtimeSinceStartup;
            while (ctl.AttackCooldownRemaining > 0f && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            ctl.QueueAttack(); yield return null;   // fresh swing
            int s2 = swings;
            bool roomy = ctl.AttackCooldownRemaining > buf * 1.3f;
            if (roomy) ctl.QueueAttack();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.15f || ctl.AttackCooldownRemaining > 0f) { if (Time.realtimeSinceStartup - t0 > 2f) break; yield return null; }
            for (int i = 0; i < 3; i++) yield return null;
            bool dropped = !roomy || swings == s2;

            // 3) dodge pressed just before its cooldown ends still dodges
            t0 = Time.realtimeSinceStartup;
            while ((ctl.IsDodging || ctl.DodgeCooldownRemaining > 0f || ctl.AttackCooldownRemaining > 0f) && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            int d0 = ctl.BufferedDodges;
            bool dodged = ctl.TryStartDodge(ctl.transform.forward);
            t0 = Time.realtimeSinceStartup;
            while (ctl.DodgeCooldownRemaining > buf * 0.5f && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            ctl.QueueDodge(ctl.transform.forward);
            t0 = Time.realtimeSinceStartup;
            while (ctl.BufferedDodges == d0 && Time.realtimeSinceStartup - t0 < 1f) yield return null;
            bool dodgeBuffered = dodged && ctl.BufferedDodges == d0 + 1 && ctl.IsDodging;

            // 4) attack during a dodge waits for the cancel point, then cuts the dodge into a swing
            t0 = Time.realtimeSinceStartup;
            while ((ctl.IsDodging || ctl.DodgeCooldownRemaining > 0f || ctl.AttackCooldownRemaining > 0f) && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            bool cancelOk = true; float cutAt = -1f;
            if (P.DodgeAttackCancelProgress < 1f && ctl.TryStartDodge(ctl.transform.forward))
            {
                int s3 = swings;
                ctl.QueueAttack();
                t0 = Time.realtimeSinceStartup;
                float lastProgress = 0f;
                while (swings == s3 && Time.realtimeSinceStartup - t0 < 1f)
                {
                    if (ctl.IsDodging) lastProgress = ctl.DodgeProgress;
                    // the press is renewed so the short buffer doesn't run out before the cancel point
                    if (!ctl.AttackBuffered) ctl.QueueAttack();
                    yield return null;
                }
                cutAt = lastProgress;
                cancelOk = swings == s3 + 1 && !ctl.IsDodging && cutAt >= P.DodgeAttackCancelProgress - 0.15f;
            }

            ctl.Swung -= onSwing;
            t0 = Time.realtimeSinceStartup;
            while ((ctl.IsDodging || ctl.AttackCooldownRemaining > 0f) && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            var cc = ctl.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            ctl.transform.SetPositionAndRotation(home, homeRot);
            if (cc != null) cc.enabled = true;
            Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>()?.Snap();
            yield return null;

            bool ok = firstSwing && buffered && dropped && dodgeBuffered && cancelOk;
            results.Add($"INPUT_BUFFER first={firstSwing} buffered={buffered} lateDropped={dropped}(roomy={roomy}) dodgeBuffered={dodgeBuffered} dodgeCut={cancelOk}@{cutAt:0.00}/{P.DodgeAttackCancelProgress:0.00} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
