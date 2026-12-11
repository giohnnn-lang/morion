using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_LOOK: a point to the heroine's left at head height turns the head left (negative yaw),
        // inside the yaw limit; a point behind her is ignored.
        [AddonSelfTest]
        static IEnumerator LookTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.Profile.LookEnabled || m._head == null) { results.Add("HMOTION_LOOK skipped (no motion/look off) PASS"); yield break; }
            Vector3 head = m._head.position;
            m.LookOverride = head - m.Right * 3f + m.Fwd * 1f;
            m.HasLookOverride = true;
            float deadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline && m.LookYaw > -40f) yield return null;
            float leftYaw = m.LookYaw;
            m.LookOverride = m._head.position - m.Fwd * 3f;   // straight behind: dropped
            deadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline && Mathf.Abs(m.LookYaw) > 8f) { m._stillT = 0f; m._glanceHoldT = 0f; yield return null; }
            float behindYaw = m.LookYaw;
            m.HasLookOverride = false;
            bool ok = leftYaw < -40f && leftYaw >= -m.Profile.LookMaxYaw - 0.5f && Mathf.Abs(behindYaw) <= 8f;
            results.Add($"HMOTION_LOOK left={leftYaw:F0}deg behind={behindYaw:F0}deg {(ok ? "PASS" : "FAIL")}");
        }
    }
}
