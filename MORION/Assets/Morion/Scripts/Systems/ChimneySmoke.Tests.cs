using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class ChimneySmokeTests
    {
        // LOOK_SMOKE: every village house gets one chimney emitter; each sits in the upper part of its house
        // (above the middle of the house's bounds, inside them sideways) where the chimney is; the puffs are
        // alive after a moment and drawn with the Morion/Smoke material; in rain the chimneys smoke less.
        [AddonSelfTest]
        static IEnumerator SmokeTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.SmokeEnabled) { results.Add("LOOK_SMOKE off in profile PASS"); yield break; }
            var cs = ChimneySmoke.Instance;
            if (cs == null) { results.Add("LOOK_SMOKE no ChimneySmoke FAIL"); yield break; }
            if (!cs.HasMaterial) { results.Add("LOOK_SMOKE no Morion/Smoke material FAIL"); yield break; }

            int houses = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith(L.SmokeHostPrefix) || !t.gameObject.activeInHierarchy) continue;
                if (t.parent != null && t.parent.name.StartsWith(L.SmokeHostPrefix)) continue;
                if (t.GetComponentInChildren<MeshFilter>(true) == null) continue;
                houses++;
            }
            if (houses == 0) { results.Add("LOOK_SMOKE no houses in this scene (skipped) PASS"); yield break; }
            if (cs.Emitters == 0) cs.Rebuild();
            bool countOk = cs.Emitters == houses;

            int onTop = 0; string worst = "";
            for (int i = 0; i < cs.Emitters; i++)
            {
                var host = cs.HostOf(i);
                if (host == null) continue;
                var rs = host.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                for (int k = 1; k < rs.Length; k++) if (!(rs[k] is ParticleSystemRenderer)) b.Encapsulate(rs[k].bounds);
                var p = cs.EmitterPosition(i);
                float up01 = (p.y - b.min.y) / Mathf.Max(0.001f, b.size.y);
                var grown = b; grown.Expand(new Vector3(0.5f, 0f, 0.5f));
                bool inside = p.x >= grown.min.x && p.x <= grown.max.x && p.z >= grown.min.z && p.z <= grown.max.z;
                if (up01 > 0.6f && up01 < 1.25f && inside) onTop++;
                else if (worst == "") worst = $" {host.name} up={up01:F2} inside={inside}";
            }
            bool placed = onTop == cs.Emitters;

            float wait = 0f;
            while (wait < 1.0f) { wait += Time.unscaledDeltaTime; yield return null; }
            int alive = 0;
            for (int i = 0; i < cs.Emitters; i++) alive += cs.AliveParticles(i) > 0 ? 1 : 0;
            bool puffing = alive == cs.Emitters;

            bool thinner = true; float dryRate = cs.RateOf(0), wetRate = dryRate;
            var ws = WeatherSystem.Instance;
            if (ws != null && L.SmokeRainScale < 0.999f)
            {
                var keep = ws.State;
                ws.ForceState(WeatherSystem.WeatherState.Clear);
                float c = 0f;
                while (c < 0.2f) { c += Time.unscaledDeltaTime; yield return null; }
                dryRate = cs.RateOf(0);
                ws.ForceState(WeatherSystem.WeatherState.Rain);
                float w = 0f;
                while (w < 0.2f) { w += Time.unscaledDeltaTime; yield return null; }
                wetRate = cs.RateOf(0);
                thinner = ws.Wet < 0.01f || wetRate < dryRate - 0.001f;
                ws.ForceState(keep);
            }

            bool ok = countOk && placed && puffing && thinner;
            results.Add($"LOOK_SMOKE houses={houses} emitters={cs.Emitters} onTop={onTop}{worst} alive={alive} rate dry={dryRate:F2} rain={wetRate:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
