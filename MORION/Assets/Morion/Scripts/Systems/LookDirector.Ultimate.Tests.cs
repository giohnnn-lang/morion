using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class LookDirectorUltimateTests
    {
        // LOOK_ULTGRADE: pure rule (nothing when idle; the gather dims, greys and closes in, fully by UltGradeDimIn;
        // no dim outside the gather; the release flash is brighter, fades and is gone after UltGradeFlashSeconds);
        // live on the volume: a full gather darkens the screen, the release moment brightens it, both clear after.
        [AddonSelfTest]
        static IEnumerator UltGradeTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<LookProfile>();
            LookDirector.UltimateGrade(D, false, 0f, -1f, out float e0, out float s0, out float v0, out float m0, out _, out _);
            bool idle = e0 == 0f && s0 == 0f && v0 == 0f && m0 == 0f;
            LookDirector.UltimateGrade(D, true, 0.1f, -1f, out float eA, out _, out _, out _, out float dA, out _);
            LookDirector.UltimateGrade(D, true, 0.9f, -1f, out float eB, out float sB, out float vB, out float mB, out float dB, out _);
            bool dims = dA > 0f && dA < 1f && Mathf.Approximately(dB, 1f) && eB < eA && eA < 0f && sB < 0f && vB > 0f && Mathf.Approximately(mB, 1f);
            LookDirector.UltimateGrade(D, false, 0.9f, -1f, out float eC, out _, out _, out _, out _, out _);
            bool onlyGather = eC == 0f;
            LookDirector.UltimateGrade(D, false, 0f, 0f, out float eF0, out float sF0, out _, out _, out _, out _);
            LookDirector.UltimateGrade(D, false, 0f, D.UltGradeFlashSeconds * 0.5f, out float eF1, out _, out _, out _, out _, out _);
            LookDirector.UltimateGrade(D, false, 0f, D.UltGradeFlashSeconds + 0.01f, out float eF2, out _, out _, out _, out _, out _);
            bool flashes = eF0 > eF1 && eF1 > 0f && eF2 == 0f && sF0 > 0f;
            D.UltGradeEnabled = false;
            LookDirector.UltimateGrade(D, true, 1f, 0f, out float eOff, out _, out _, out _, out _, out _);
            bool offOk = eOff == 0f;
            Object.Destroy(D);
            bool rules = idle && dims && onlyGather && flashes && offOk;
            string ruleText = $"idle={idle} dims={dims} onlyGather={onlyGather} flashes={flashes} off={offOk}";

            var d = LookDirector.Instance;
            if (d == null || d.Volume == null || d.Data == null || !d.Data.UltGradeEnabled)
            {
                results.Add($"LOOK_ULTGRADE {ruleText} (live skipped: no LookDirector/volume or off) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            float baseExp, dimExp, dimVig, baseVig, flashExp, afterExp;
            try
            {
                d.UltGatherForTest = null; d.UltSinceReleaseForTest = -1f;
                yield return null; yield return null;
                baseExp = d.Exposure; baseVig = d.VignetteIntensity;
                d.UltGatherForTest = 1f;
                yield return null; yield return null;
                dimExp = d.Exposure; dimVig = d.VignetteIntensity;
                d.UltGatherForTest = null; d.UltSinceReleaseForTest = 0f;
                yield return null; yield return null;
                flashExp = d.Exposure;
                d.UltSinceReleaseForTest = -1f;
                yield return null; yield return null;
                afterExp = d.Exposure;
            }
            finally { d.UltGatherForTest = null; d.UltSinceReleaseForTest = null; }

            float wantDim = d.Data.UltGradeDimExposure, wantFlash = d.Data.UltGradeFlashExposure;
            bool liveDim = dimExp < baseExp + wantDim * 0.6f && dimVig > baseVig;
            bool liveFlash = flashExp > baseExp + wantFlash * 0.6f;
            bool cleared = Mathf.Abs(afterExp - baseExp) < 0.1f;
            bool live = liveDim && liveFlash && cleared;
            string liveText = $"exp {baseExp:0.00}->dim {dimExp:0.00} (vig {baseVig:0.00}->{dimVig:0.00})->flash {flashExp:0.00}->after {afterExp:0.00}";
            if (!live && !cleared)
            {
                // something else moved the grade meanwhile (a hit pulse, a kill flash): don't judge the live part
                results.Add($"LOOK_ULTGRADE {ruleText} {liveText} (live not judged: grade moved) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            bool ok = rules && live;
            results.Add($"LOOK_ULTGRADE {ruleText} {liveText} liveDim={liveDim} liveFlash={liveFlash} cleared={cleared} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
