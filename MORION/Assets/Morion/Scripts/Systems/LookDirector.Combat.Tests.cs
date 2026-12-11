using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public partial class LookDirector
    {
        // LOOK_COMBAT: a hurt pulse reddens and deepens the vignette and spikes chromatic aberration, and
        // both fade within 1 s (real time); a pretend 10% HP drains colour and adds a red vignette, which goes
        // away again at full HP.
        [AddonSelfTest]
        static IEnumerator CombatLookTest(List<string> results)
        {
            var d = Instance;
            if (d == null) { results.Add("LOOK_COMBAT no LookDirector FAIL"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (d.Volume == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            if (d.Volume == null) { results.Add("LOOK_COMBAT no volume bound FAIL"); yield break; }

            d.LowHpFractionOverride = 1f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null;   // let any earlier pulse fade
            float vig0 = d.VignetteIntensity, chroma0 = d.ChromaticIntensity, sat0 = d.Saturation;

            d.PulseHurt(false);
            yield return null; yield return null;
            float vigHit = d.VignetteIntensity, chromaHit = d.ChromaticIntensity;
            Color colHit = d.VignetteColor;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1f) yield return null;
            float vigAfter = d.VignetteIntensity, chromaAfter = d.ChromaticIntensity;

            d.LowHpFractionOverride = 0.1f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1f) yield return null;
            float satLow = d.Saturation, vigLow = d.VignetteIntensity, low = d.LowHpAmount;
            d.LowHpFractionOverride = 1f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null;
            float lowGone = d.LowHpAmount;
            d.LowHpFractionOverride = null;

            var D = d.Data;
            bool hurt = !D.HurtPulseEnabled || (vigHit > vig0 + D.HurtVignette * 0.5f && chromaHit > chroma0 + D.HurtChromatic * 0.5f && colHit.r > colHit.g + 0.2f);
            bool fade = Mathf.Abs(vigAfter - vig0) < 0.02f && Mathf.Abs(chromaAfter - chroma0) < 0.02f;
            bool lowOk = !D.LowHpEnabled || (low > 0.5f && satLow < sat0 - 8f && vigLow > vig0 + 0.03f && lowGone < 0.05f);
            bool ok = hurt && fade && lowOk;
            results.Add($"LOOK_COMBAT vig {vig0:F2}->{vigHit:F2}->{vigAfter:F2} chroma {chroma0:F2}->{chromaHit:F2}->{chromaAfter:F2} lowHp low={low:F2} sat {sat0:F0}->{satLow:F0} vig={vigLow:F2} gone={lowGone:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
