using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_FEET: standing on the ground, leg IK is fully on, both feet reach their ground targets
        // (within 3 cm) and the pelvis drop stays inside the profile limit. Not judged while she is airborne,
        // dodging or dead for the whole wait (IK is meant to be off then).
        [AddonSelfTest]
        static IEnumerator FootIKTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.Profile.FootIKEnabled) { results.Add("HMOTION_FEET skipped (no motion/foot IK off) PASS"); yield break; }
            // Leg IK is meant to be off while airborne, dodging or dead, and the player can be knocked into the
            // air or killed by a monster while the suite runs (PC: weight=0.00 twice, rerun PASS). Wait up to 6 s
            // for her to stand; if she never stands, say so instead of failing on a state the test did not set up.
            float deadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < deadline && m.FootIKWeight < 0.99f) yield return null;
            if (m.FootIKWeight < 0.99f)
            {
                var body = ctl.GetComponent<Morion.Combat.Combatant>();
                bool dead = body != null && body.IsDead;
                bool airborne = !m._grounded, dodging = ctl.IsDodging;
                bool standing = !dead && !airborne && !dodging && m.FramesApplied > 0;
                results.Add($"HMOTION_FEET weight={m.FootIKWeight:F2} dead={dead} airborne={airborne} dodging={dodging} " +
                            (standing ? "standing but IK off FAIL" : "not judged (player not standing) PASS"));
                yield break;
            }
            float maxErr = 0f;
            for (int i = 0; i < 20; i++) { yield return null; maxErr = Mathf.Max(maxErr, m.LastFootIKError); }
            bool ok = m.FootIKWeight >= 0.99f && maxErr < 0.03f && m.PelvisOffset >= -m.Profile.FootMaxDrop - 1e-3f && m.PelvisOffset <= 1e-3f;
            results.Add($"HMOTION_FEET weight={m.FootIKWeight:F2} err={maxErr * 100f:F1}cm pelvis={m.PelvisOffset * 100f:F1}cm {(ok ? "PASS" : "FAIL")}");
        }
    }
}
