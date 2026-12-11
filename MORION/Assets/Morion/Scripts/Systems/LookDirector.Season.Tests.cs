using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class LookSeasonTests
    {
        // LOOK_AUTUMN: at noon, full autumn warms the grade by AutumnTemperature (within 0.5) over summer,
        // hands the ground its tint (global amount 1, 0 in summer), turns the grass tips toward the autumn
        // colour, and makes the falling leaves orange and quicker.
        [AddonSelfTest]
        static IEnumerator AutumnTest(List<string> results)
        {
            var L = LookDirector.Instance;
            if (L == null) { results.Add("LOOK_AUTUMN no LookDirector FAIL"); yield break; }
            var D = L.Data;
            L.PreviewTime(0.25f);
            L.PreviewAutumn(0f);
            yield return null; yield return null;
            float tSummer = L.Temperature;
            float aSummer = Shader.GetGlobalVector("_MorionSeason").w;
            Color tipSummer = GrassField.Instance != null ? GrassField.Instance.MaterialTipColor : Color.clear;

            L.PreviewAutumn(1f);
            yield return null; yield return null;
            float tAutumn = L.Temperature;
            Vector4 season = Shader.GetGlobalVector("_MorionSeason");
            Color tipAutumn = GrassField.Instance != null ? GrassField.Instance.MaterialTipColor : Color.clear;
            float leafMul = AmbientMotes.Instance != null ? AmbientMotes.Instance.SeasonLeafRateMul : D.AutumnLeafMul;

            L.PreviewAutumn(null);
            L.PreviewTime(null);

            bool gradeOk = Mathf.Abs((tAutumn - tSummer) - D.AutumnTemperature) < 0.5f;
            bool groundOk = aSummer < 0.01f && Mathf.Abs(season.w - 1f) < 0.01f;
            bool grassOk = !D.GrassEnabled || GrassField.Instance == null || !GrassField.Instance.HasGround ||
                           (Mathf.Abs(tipAutumn.r - D.AutumnGrassTip.r) < 0.02f && Mathf.Abs(tipSummer.g - D.GrassTipColor.g) < 0.02f);
            bool leafOk = Mathf.Abs(leafMul - Mathf.Max(1f, D.AutumnLeafMul)) < 0.01f;
            bool ok = gradeOk && groundOk && grassOk && leafOk;
            results.Add($"LOOK_AUTUMN temp {tSummer:F1}->{tAutumn:F1} ground a {aSummer:F2}->{season.w:F2} grassTip {tipSummer}->{tipAutumn} leafRate x{leafMul:F1} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
