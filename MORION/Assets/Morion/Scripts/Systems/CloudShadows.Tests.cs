using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class CloudShadowsTests
    {
        // LOOK_CLOUDS: the cloud globals follow the profile (size, edges, on); the drift advances by the wind
        // over time; rain moves the edge up (more land under cloud); the tint is the shade colour deep in a
        // cloud and the sun colour in the open; on a scene with the painted ground the grass gets the ground's
        // own noise texture and takes CloudGrassShare of the shade.
        [AddonSelfTest]
        static IEnumerator CloudsTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var cs = CloudShadows.Instance;
            if (cs == null) { results.Add("LOOK_CLOUDS no CloudShadows FAIL"); yield break; }
            var dry = CloudShadows.CloudGlobal(L, 0f);
            var rain = CloudShadows.CloudGlobal(L, 1f);
            bool globals = Mathf.Abs(dry.x - 1f / Mathf.Max(1f, L.CloudScale)) < 1e-5f && Mathf.Abs(dry.y - L.CloudEdge.x) < 1e-5f
                           && (dry.w > 0.5f) == L.CloudShadeEnabled;
            bool rainCover = L.CloudRainCover <= 0f || rain.y > dry.y + 0.01f;
            Color deep = CloudShadows.Tint(L, dry, 0f), open = CloudShadows.Tint(L, dry, 1f);
            bool tint = !L.CloudShadeEnabled || (Approx(deep, L.CloudShadeColor) && Approx(open, L.CloudSunColor));

            Vector2 o0 = cs.Offset;
            float t = 0f;
            while (t < 0.5f) { t += Time.deltaTime; yield return null; }
            Vector2 moved = cs.Offset - o0;
            bool drifts = L.CloudWind.sqrMagnitude < 1e-6f || Vector2.Dot(moved, L.CloudWind) > 0f || Time.timeScale < 0.01f;

            var g = GrassField.Instance;
            bool grassOk = true; string grassNote = "no ground";
            if (g != null && g.HasGround && L.GrassEnabled)
            {
                float want = L.CloudShadeEnabled && cs.HasTexture ? L.CloudGrassShare : 0f;
                grassOk = cs.HasTexture && Mathf.Abs(g.MaterialCloudShare - want) < 1e-3f;
                grassNote = $"tex={cs.HasTexture} share={g.MaterialCloudShare:F2} {cs.LastScan}";
            }
            bool ok = globals && rainCover && tint && drifts && grassOk;
            results.Add($"LOOK_CLOUDS globals={globals} rainEdge={dry.y:F2}->{rain.y:F2} tint={tint} drift=({moved.x:F2},{moved.y:F2}) grass {grassNote} {(ok ? "PASS" : "FAIL")}");
        }

        static bool Approx(Color a, Color b) => Mathf.Abs(a.r - b.r) < 1e-3f && Mathf.Abs(a.g - b.g) < 1e-3f && Mathf.Abs(a.b - b.b) < 1e-3f;
    }
}
