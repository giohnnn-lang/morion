using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class CloudFoliageTests
    {
        // LOOK_CLOUDTREES: trees and bushes take CloudFoliageShare of the drifting cloud shade once the ground's
        // noise texture is shared, and none before (an unset texture must never darken them); the foliage
        // shader (Morion/WindLit) is the one the tree/bush materials use.
        [AddonSelfTest]
        static IEnumerator FoliageTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var cs = CloudShadows.Instance;
            if (cs == null) { results.Add("LOOK_CLOUDTREES no CloudShadows FAIL"); yield break; }
            yield return null;
            bool rule = CloudShadows.FoliageShare(L, false) == 0f
                        && Mathf.Abs(CloudShadows.FoliageShare(L, true) - (L.CloudShadeEnabled ? Mathf.Clamp01(L.CloudFoliageShare) : 0f)) < 1e-5f;
            bool live = Mathf.Abs(cs.LastFoliageShare - CloudShadows.FoliageShare(L, cs.HasTexture)) < 1e-5f;
            int windLit = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var m = r.sharedMaterial;
                if (m != null && m.shader != null && m.shader.name == "Morion/WindLit") windLit++;
            }
            bool ok = rule && live;
            results.Add($"LOOK_CLOUDTREES rule={rule} tex={cs.HasTexture} share={cs.LastFoliageShare:F2} windLitRenderers={windLit} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
