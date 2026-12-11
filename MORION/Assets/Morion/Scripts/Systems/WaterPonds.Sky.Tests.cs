using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class WaterPondsSkyTests
    {
        // LOOK_WATERSKY: the water shader has the wind and cloud inputs, and the pond material carries the
        // profile's shares (so gusts roughen the ponds and cloud shade drifts over them with the land).
        [AddonSelfTest]
        static IEnumerator WaterSkyTest(List<string> results)
        {
            var w = WaterPonds.Instance;
            if (w == null) { results.Add("LOOK_WATERSKY no WaterPonds FAIL"); yield break; }
            yield return null; yield return null;
            var m = w.Material;
            if (m == null) { results.Add("LOOK_WATERSKY no water material FAIL"); yield break; }
            var L = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            bool props = m.HasProperty("_WindRipple") && m.HasProperty("_CloudWater");
            bool vals = props && Mathf.Abs(m.GetFloat("_WindRipple") - L.WaterWindRipple) < 1e-4f && Mathf.Abs(m.GetFloat("_CloudWater") - L.WaterCloudShare) < 1e-4f;
            bool ok = props && vals;
            results.Add($"LOOK_WATERSKY props={props} values={vals} wind={WindDirector.Current:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
