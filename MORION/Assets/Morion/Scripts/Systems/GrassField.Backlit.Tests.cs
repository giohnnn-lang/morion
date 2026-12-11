using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class GrassBacklitTests
    {
        // LOOK_GRASSBACKLIT: the grass material carries the sun-through-blade settings from the profile, and the
        // glow (CPU mirror of the shader) is strongest at the tip when the camera looks straight toward the sun,
        // nothing at the root, nothing with the sun behind the camera, and grows as the view turns toward the sun.
        [AddonSelfTest]
        static IEnumerator GrassBacklitTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.GrassEnabled) { results.Add("LOOK_GRASSBACKLIT grass off in profile PASS"); yield break; }
            var g = GrassField.Instance;
            if (g == null) { results.Add("LOOK_GRASSBACKLIT no grass (skipped) PASS"); yield break; }
            yield return null;
            yield return null;
            var m = g.MaterialBacklit;
            bool matOk = L.GrassBacklitEnabled
                ? Mathf.Abs(m.x - L.GrassBacklitStrength) < 0.001f && Mathf.Abs(m.y - Mathf.Max(0.5f, L.GrassBacklitPower)) < 0.001f
                : m.x == 0f;

            float s = 0.45f, p = 3f;
            Vector3 sun = new Vector3(0.3f, 0.35f, 0.88f).normalized;
            float into = GrassField.BacklitGlow(-sun, sun, 1f, s, p);              // camera on the far side, looking at the sun
            float root = GrassField.BacklitGlow(-sun, sun, 0f, s, p);
            float behind = GrassField.BacklitGlow(sun, sun, 1f, s, p);              // sun behind the camera
            float side = GrassField.BacklitGlow(Vector3.Cross(sun, Vector3.up).normalized, sun, 1f, s, p);
            Vector3 halfWay = Vector3.Slerp(-sun, Vector3.Cross(sun, Vector3.up).normalized, 0.5f);
            float half = GrassField.BacklitGlow(halfWay, sun, 1f, s, p);
            float shaded = GrassField.BacklitGlow(-sun, sun, 1f, s, p, 0.25f);
            bool shape = Mathf.Abs(into - s) < 0.001f && root == 0f && behind == 0f && side < 0.001f
                         && half > side && half < into && Mathf.Abs(shaded - s * 0.25f) < 0.001f;

            // what the live view gets right now (printed only: depends on time of day and camera)
            float live = -1f;
            var cam = UnityEngine.Camera.main;
            var lt = RenderSettings.sun;
            if (cam != null && lt != null)
                live = GrassField.BacklitGlow(-cam.transform.forward, -lt.transform.forward, 1f, L.GrassBacklitStrength, L.GrassBacklitPower);

            bool ok = matOk && shape;
            results.Add($"LOOK_GRASSBACKLIT mat={matOk} ({m.x:F2},{m.y:F1}) into={into:F2} half={half:F3} side={side:F3} behind={behind:F2} root={root:F2} liveTip={live:F3} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
