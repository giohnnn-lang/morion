using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class ScorchMarkTests
    {
        // LOOK_SCORCH: a mark is full strength while it stays, eases out over ScorchFade and is gone after; a fire
        // mark is ScorchFireSize across in the soot colour, a slam mark ScorchSlamSize in the dust colour; a burst
        // with no ground below leaves none; no more than ScorchMax at once; marks keep out of her print count and
        // draw in the shared mesh. The test marks are laid far under the map and cleared afterwards.
        [AddonSelfTest]
        static IEnumerator ScorchMarkTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            float st = Mathf.Max(0f, L.ScorchStay), fd = Mathf.Max(0.05f, L.ScorchFade);
            bool rule = Mathf.Abs(Footprints.ScorchStrength(0f, st, 0.5f, L) - 0.5f) < 1e-4f
                     && Mathf.Abs(Footprints.ScorchStrength(st, st, 0.5f, L) - 0.5f) < 1e-4f
                     && Mathf.Abs(Footprints.ScorchStrength(st + fd * 0.5f, st, 0.5f, L) - 0.125f) < 1e-3f
                     && Footprints.ScorchStrength(st + fd + 1f, st, 0.5f, L) == 0f;

            var fp = Footprints.Instance;
            if (!L.ScorchEnabled || !L.PrintsEnabled || fp == null)
            { results.Add($"LOOK_SCORCH off or no prints (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
            if (!fp.HasMaterial) { results.Add("LOOK_SCORCH no Morion/Print material FAIL"); yield break; }

            bool laid = false, sized = false, tinted = false, none = false, capped = false, drawn = false, apart = false;
            try
            {
                fp.ClearScorchesForTest();
                Vector3 at = new Vector3(-6f, -560f, 2f);
                int soles = fp.Count;
                bool a1 = fp.AddScorch(at, false, at.y);
                float wFire = fp.ScorchWidthOf(fp.ScorchCount - 1);
                Color cFire = fp.ScorchColorOf(fp.ScorchCount - 1);
                float aFire = fp.ScorchAlphaOf(fp.ScorchCount - 1);
                bool a2 = fp.AddScorch(at + Vector3.right * 3f, true, at.y);
                float wSlam = fp.ScorchWidthOf(fp.ScorchCount - 1);
                Color cSlam = fp.ScorchColorOf(fp.ScorchCount - 1);
                laid = a1 && a2 && fp.ScorchesMade == 2 && fp.ScorchCount == 2;
                apart = fp.Count == soles;
                sized = Mathf.Abs(wFire - L.ScorchFireSize) < 0.01f && Mathf.Abs(wSlam - L.ScorchSlamSize) < 0.01f;
                tinted = cFire == L.ScorchFireColor && cSlam == L.ScorchSlamColor && Mathf.Abs(aFire - Mathf.Clamp01(L.ScorchFireColor.a)) < 0.01f;

                int r0 = fp.ScorchesRefused, m0 = fp.ScorchesMade;
                Footprints.LeaveScorch(new Vector3(-6f, -900f, 2f), false);   // nothing below: no mark
                none = fp.ScorchesMade == m0 && fp.ScorchesRefused == r0 + 1;

                yield return null;   // let the shared mesh draw them
                drawn = fp.ScorchesDrawn >= 2;

                int max = Mathf.Max(1, L.ScorchMax);
                for (int i = 0; i < max + 2; i++) fp.AddScorch(at + Vector3.forward * (i * 0.5f), false, at.y);
                capped = fp.ScorchCount == max;
            }
            finally { fp.ClearScorchesForTest(); }
            bool ok = rule && laid && sized && tinted && none && capped && drawn && apart;
            results.Add($"LOOK_SCORCH rule={rule} laid={laid} sized={sized} tinted={tinted} noGround={none} capped={capped} drawn={drawn} apart={apart} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
