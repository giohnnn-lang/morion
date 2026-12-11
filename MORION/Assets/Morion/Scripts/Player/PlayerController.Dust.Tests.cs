using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class KickGroundTests
    {
        // HMOTION_KICKGROUND: the water splash grows with the kick (min .. max at KickWaterFullPuffs); a kick at her
        // feet reads the same ground her steps do: water, or the step surface with its dust colour and the hard-ground
        // puff share; the old dust counter still counts every puff asked for.
        [AddonSelfTest]
        static IEnumerator KickGroundTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null && ctl.GetComponent<HeroineMotion>() != null ? ctl.GetComponent<HeroineMotion>().Profile : Morion.Data.HeroineMotionProfile.LoadOrDefault();
            bool scale = Mathf.Abs(PlayerController.KickWaterScale(P, 0) - P.KickWaterScaleMin) < 1e-4f
                && Mathf.Abs(PlayerController.KickWaterScale(P, P.KickWaterFullPuffs * 3) - P.KickWaterScaleMax) < 1e-4f;
            if (ctl == null) { results.Add($"HMOTION_KICKGROUND no heroine (skipped) scale={scale} {(scale ? "PASS" : "FAIL")}"); yield break; }
            yield return null;

            int before = ctl.DustPuffs;
            ctl.EmitDust(4);
            bool counted = ctl.DustPuffs == before + 4;
            Vector3 feet = ctl.transform.position;
            bool ok; string got;
            if (!P.KickBySurface) { ok = ctl.LastKickGround == "Soil"; got = "off"; }
            else if (Wading.InWater(feet) && Wading.Instance != null) { ok = ctl.LastKickGround == "water"; got = "water"; }
            else
            {
                var s = StepSurfaces.At(feet, ctl.transform);
                ok = ctl.LastKickGround == s.ToString() && ctl.LastKickColor == HeroineMotion.DustColorFor(s, P)
                    && ctl.LastKickPuffs == HeroineMotion.PuffsFor(4, s, P.FootfallHardPuffShare);
                got = $"{s} puffs={ctl.LastKickPuffs}";
            }
            bool all = scale && counted && ok;
            results.Add($"HMOTION_KICKGROUND scale={scale} counted={counted} ground={ctl.LastKickGround} want={got} {(all ? "PASS" : "FAIL")}");
        }
    }
}
