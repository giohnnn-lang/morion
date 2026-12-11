using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class BgmLowHpTests
    {
        // SFX_BGMLOWHP: the night and low-HP muffles combine by taking the lower cutoff; with the low-HP screen
        // held near empty the music's low-pass closes towards BgmLowHpCutoffHz, and opens again once HP is back.
        [AddonSelfTest]
        static IEnumerator LowHpMusicTest(List<string> results)
        {
            var P = Sfx.Profile;
            float day = P.BgmDayCutoffHz, nightHz = P.BgmNightCutoffHz, low = P.BgmLowHpCutoffHz;
            bool math = Mathf.Abs(BgmLayers.MuffleCutoff(0f, 0f, day, nightHz, low) - Mathf.Max(20f, day)) < 1f
                && Mathf.Abs(BgmLayers.MuffleCutoff(0f, 1f, day, nightHz, low) - Mathf.Clamp(low, 20f, Mathf.Max(20f, day))) < 1f
                && Mathf.Abs(BgmLayers.MuffleCutoff(1f, 0f, day, nightHz, low) - Mathf.Clamp(nightHz, 20f, Mathf.Max(20f, day))) < 1f
                && BgmLayers.MuffleCutoff(1f, 1f, day, nightHz, low) <= Mathf.Min(BgmLayers.NightCutoff(1f, day, nightHz), BgmLayers.NightCutoff(1f, day, low)) + 1f;
            var layers = BgmLayers.Instance; var d = LookDirector.Instance;
            if (!P.BgmLowHpEnabled || layers == null || !layers.isActiveAndEnabled || d == null || d.Volume == null || !Morion.UiSkin.Look.LowHpEnabled)
            {
                results.Add($"SFX_BGMLOWHP no music or low-HP screen to drive (skipped) math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }

            d.LowHpFractionOverride = 0f;
            float t0 = Time.realtimeSinceStartup;
            while (layers.LowHp < 0.95f && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            yield return null;
            float lowAmt = layers.LowHp, closed = layers.CutoffHz;
            float want = BgmLayers.NightCutoff(lowAmt, day, low);

            d.LowHpFractionOverride = null;
            t0 = Time.realtimeSinceStartup;
            while (layers.LowHp > 0.01f && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            yield return null;
            float opened = layers.CutoffHz;

            bool shut = lowAmt >= 0.95f && closed <= want + 1f;
            bool back = layers.LowHp <= 0.01f && opened > closed + 50f;   // at full night it opens only to the night cutoff
            bool ok = math && shut && back;
            results.Add($"SFX_BGMLOWHP math={math} low={lowAmt:F2} cutoff {closed:0}Hz (<= {want:0}) -> {opened:0}Hz night={layers.Night:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
