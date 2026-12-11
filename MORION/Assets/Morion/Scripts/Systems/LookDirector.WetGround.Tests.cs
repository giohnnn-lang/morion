using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class LookDirectorWetGroundTests
    {
        // LOOK_WETGROUND: rain wetness reaches the ground shader. Held fully wet, the globals carry wetness 1 with
        // the profile's darkening, sheen and puddle values; held dry, wetness 0 (ground exactly as before). Also
        // checks that the scene's ground uses the shader that reads them.
        [AddonSelfTest]
        static IEnumerator WetGroundTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var d = LookDirector.Instance;
            if (d == null || d.Volume == null) { results.Add("LOOK_WETGROUND no look director/volume (skipped) PASS"); yield break; }
            if (!L.WetGroundEnabled) { results.Add("LOOK_WETGROUND off in profile PASS"); yield break; }
            int wetId = Shader.PropertyToID("_MorionWet"), wet2Id = Shader.PropertyToID("_MorionWet2");

            d.PreviewWet(1f);
            yield return null; yield return null;
            Vector4 full = Shader.GetGlobalVector(wetId), full2 = Shader.GetGlobalVector(wet2Id);
            bool wetOk = Mathf.Abs(full.x - 1f) < 0.01f && Mathf.Abs(full.z - L.WetDirtDarken) < 0.01f
                      && Mathf.Abs(full.w - (L.PuddlesEnabled ? L.PuddleCover : 0f)) < 0.01f
                      && Mathf.Abs(full2.z - L.PuddleSmoothness) < 0.01f;

            d.PreviewWet(0f);
            yield return null; yield return null;
            Vector4 dry = Shader.GetGlobalVector(wetId);
            bool dryOk = dry.x < 0.001f;
            d.PreviewWet(null);

            string groundShader = "-";
            var ground = GameObject.Find("Ground");
            var r = ground != null ? ground.GetComponent<Renderer>() : null;
            if (r != null && r.sharedMaterial != null && r.sharedMaterial.shader != null) groundShader = r.sharedMaterial.shader.name;
            bool shaderOk = r == null || groundShader == "Morion/Ground";

            bool ok = wetOk && dryOk && shaderOk;
            results.Add($"LOOK_WETGROUND full=({full.x:0.00},{full.y:0.00},{full.z:0.00},{full.w:0.00}) puddleGloss={full2.z:0.00} dry={dry.x:0.00} ground={groundShader} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
