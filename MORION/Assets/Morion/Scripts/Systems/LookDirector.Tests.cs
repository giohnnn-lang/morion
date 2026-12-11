using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Morion.Systems
{
    public partial class LookDirector
    {
        // LOOK_GRADE: the director is running on a runtime copy of the global volume profile (the asset's
        // bloom is unchanged), tone mapping is on, and the grade is warmer at sunset than at noon, cooler at
        // midnight than at noon, and glows more (bloom) at midnight than at noon.
        [AddonSelfTest]
        static IEnumerator GradeTest(List<string> results)
        {
            var d = Instance;
            if (d == null) { results.Add("LOOK_GRADE no LookDirector FAIL"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (d.Volume == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            if (d.Volume == null) { results.Add("LOOK_GRADE no volume bound FAIL"); yield break; }
            var shared = d.Volume.sharedProfile;
            float assetBloom = -1f;
            if (shared != null && shared.TryGet(out Bloom sb)) assetBloom = sb.intensity.value;
            bool separate = d.RuntimeProfile != null && d.RuntimeProfile != shared;

            float noonT, noonB, duskT, nightT, nightB;
            d.PreviewTime(0.25f); yield return null; yield return null;
            noonT = d.Temperature; noonB = d.BloomIntensity;
            d.PreviewTime(0.5f); yield return null; yield return null;
            duskT = d.Temperature;
            d.PreviewTime(0.75f); yield return null; yield return null;
            nightT = d.Temperature; nightB = d.BloomIntensity;
            d.PreviewTime(null);

            float assetBloomAfter = -1f;
            if (shared != null && shared.TryGet(out Bloom sb2)) assetBloomAfter = sb2.intensity.value;
            bool assetKept = Mathf.Abs(assetBloomAfter - assetBloom) < 1e-5f;
            bool tm = !d.Data.AddTonemapping || d.HasTonemapping;
            bool grade = !d.Data.TimeGradeEnabled || (duskT > noonT + 2f && nightT < noonT - 2f && nightB > noonB + 0.05f);
            bool ok = separate && assetKept && tm && grade;
            results.Add($"LOOK_GRADE runtimeCopy={separate} assetKept={assetKept} tonemap={d.HasTonemapping} temp noon={noonT:F1} dusk={duskT:F1} night={nightT:F1} bloom noon={noonB:F2} night={nightB:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
