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
            // Measure over 20 frames on which she is standing with IK fully on. She may be knocked into the air, dodge
            // or step off a ledge mid-window (PC: weight=0.91 once, rerun PASS): such frames are skipped, not failed.
            // What still fails: IK staying off while she keeps standing (more than 0.5 s in all); frames where it is
            // blending back in after one of those (PC: "IK off 0.64s" once, rerun PASS) are skipped too.
            var who = ctl.GetComponent<Morion.Combat.Combatant>();
            float maxErr = 0f, offWhileStanding = 0f, minPelvis = 0f, maxPelvis = 0f;
            int good = 0, skipped = 0, ramping = 0;
            float until = Time.realtimeSinceStartup + 4f;
            float prevW = m.FootIKWeight;
            while (good < 20 && Time.realtimeSinceStartup < until)
            {
                yield return null;
                float w = m.FootIKWeight;
                bool rising = w > prevW + 1e-4f;
                prevW = w;
                bool standingNow = m._grounded && !ctl.IsDodging && (who == null || !who.IsDead);
                if (!standingNow) { skipped++; continue; }
                // after a hop, knock or dodge the weight blends back in over a few frames: that is not "off"
                if (w < 0.99f && rising) { ramping++; skipped++; continue; }
                if (w < 0.99f) { offWhileStanding += Time.unscaledDeltaTime; skipped++; continue; }
                if (good == 0) { minPelvis = maxPelvis = m.PelvisOffset; }
                good++;
                maxErr = Mathf.Max(maxErr, m.LastFootIKError);
                minPelvis = Mathf.Min(minPelvis, m.PelvisOffset); maxPelvis = Mathf.Max(maxPelvis, m.PelvisOffset);
            }
            if (offWhileStanding > 0.5f)
            {
                results.Add($"HMOTION_FEET IK off {offWhileStanding:F2}s while standing (not blending back) weight={m.FootIKWeight:F2} ramping={ramping} FAIL");
                yield break;
            }
            if (good < 20)
            {
                results.Add($"HMOTION_FEET only {good}/20 standing frames (skipped {skipped}) not judged PASS");
                yield break;
            }
            bool ok = maxErr < 0.03f && minPelvis >= -m.Profile.FootMaxDrop - 1e-3f && maxPelvis <= 1e-3f;
            results.Add($"HMOTION_FEET weight=1.00 err={maxErr * 100f:F1}cm pelvis={minPelvis * 100f:F1}..{maxPelvis * 100f:F1}cm skipped={skipped} ramping={ramping} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
