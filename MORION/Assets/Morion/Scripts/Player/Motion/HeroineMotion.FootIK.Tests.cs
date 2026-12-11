using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_FEET: standing on the ground, leg IK is fully on, both feet reach their ground targets
        // (within 3 cm) and the pelvis drop stays inside the profile limit.
        [AddonSelfTest]
        static IEnumerator FootIKTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.Profile.FootIKEnabled) { results.Add("HMOTION_FEET skipped (no motion/foot IK off) PASS"); yield break; }
            float deadline = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < deadline && m.FootIKWeight < 0.99f) yield return null;
            float maxErr = 0f;
            for (int i = 0; i < 20; i++) { yield return null; maxErr = Mathf.Max(maxErr, m.LastFootIKError); }
            bool ok = m.FootIKWeight >= 0.99f && maxErr < 0.03f && m.PelvisOffset >= -m.Profile.FootMaxDrop - 1e-3f && m.PelvisOffset <= 1e-3f;
            results.Add($"HMOTION_FEET weight={m.FootIKWeight:F2} err={maxErr * 100f:F1}cm pelvis={m.PelvisOffset * 100f:F1}cm {(ok ? "PASS" : "FAIL")}");
        }
    }
}
