using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HeroineBarrierBraceTests
    {
        // HMOTION_BARRIERBRACE: on the real heroine, a braced blow from her front rocks her chest back by a share of the
        // full hurt tip: clearly moving, and well under what the hurt reaction would give the same blow.
        [AddonSelfTest]
        static IEnumerator HeroineBarrierBraceTest(List<string> results)
        {
            string live; bool ok = true;
            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            var P = hm != null ? hm.Profile : null;
            if (hm == null || !hm.BonesFound || P == null) live = "(not judged: no heroine)";
            else if (!P.Enabled || !P.BarrierBraceEnabled || !P.HitReactEnabled || P.BarrierBraceShare <= 0.05f || P.HitReactTipDeg <= 0.5f) live = "(not judged: off in profile)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "(not judged: paused)";
            else
            {
                // let any earlier rock settle first
                float r0 = Time.realtimeSinceStartup;
                while (hm.HitReactTilt.magnitude > 0.2f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
                int b0 = hm.BarrierBraces;
                Vector3 push = -hm.transform.forward;   // a blow from her front pushes her back
                hm.BraceFrom(push);
                float peak = 0f, g0 = Time.time; r0 = Time.realtimeSinceStartup;
                float span = 0.6f / Mathf.Max(0.5f, P.HitReactHz) + 0.1f;
                while (Time.time - g0 < span && Time.realtimeSinceStartup - r0 < span + 3f)
                {
                    peak = Mathf.Max(peak, hm.HitReactTilt.magnitude);
                    yield return null;
                }
                float want = P.HitReactTipDeg * Mathf.Clamp01(P.BarrierBraceShare);
                bool counted = hm.BarrierBraces == b0 + 1;
                bool rocked = peak > want * 0.4f && peak < Mathf.Max(want * 1.6f, P.HitReactTipDeg * 0.9f);
                ok = counted && rocked;
                live = $"counted={counted} rocked={rocked}({peak:0.0}/{want:0.0}deg)";
            }
            results.Add($"HMOTION_BARRIERBRACE {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
