using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class DayNightCycleTests
    {
        // LOOK_DAYNIGHT: the cycle reads its palette from the look profile (noon fog/ambient/sun match the data, as
        // passed through the MorionTone layer),
        // and it writes the sky colours into a runtime copy of the skybox, never into the skybox asset itself.
        [AddonSelfTest]
        static IEnumerator DayNightTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var c = DayNightCycle.Instance;
            if (c == null) { results.Add("LOOK_DAYNIGHT no day/night cycle in this scene PASS (not judged)"); yield break; }
            yield return null;
            float keep = c.Time01;

            c.Apply(0.25f);   // noon: day factor 1, no dusk band
            bool fog = ColorNear(RenderSettings.fogColor, MorionTone.Fog(L.FogDayColor, 1f, L));   // the palette, through the tone layer
            bool amb = Mathf.Abs(RenderSettings.ambientIntensity - (L.AmbientNight + L.AmbientDayAdd) * MorionTone.AmbientMul(1f, L)) < 0.01f;
            var sunGo = GameObject.Find("Sun");
            var sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
            bool sunOk = sun == null || (Mathf.Abs(sun.intensity - (L.SunIntensityNight + L.SunIntensityDayAdd)) < 0.01f
                                         && ColorNear(sun.color, L.SunNoonColor));
            c.Apply(0.75f);   // midnight
            bool fogNight = ColorNear(RenderSettings.fogColor, MorionTone.Fog(L.FogNightColor, 0f, L));

            string skyNote = "no gradient sky";
            bool skyOk = true;
            var copy = c.SkyCopy;
            if (copy != null)
            {
                bool inUse = RenderSettings.skybox == copy;
                bool zenNight = !copy.HasProperty("_ZenithColor") || ColorNear(copy.GetColor("_ZenithColor"), MorionTone.Zenith(L.SkyZenithNight, 0f, L));
                skyOk = inUse && zenNight;
                skyNote = $"copy inUse={inUse} zenNight={zenNight}";
            }
            c.Apply(keep);

            bool ok = fog && amb && sunOk && fogNight && skyOk;
            results.Add($"LOOK_DAYNIGHT fogNoon={fog} ambient={amb} sun={sunOk} fogNight={fogNight} {skyNote} {(ok ? "PASS" : "FAIL")}");
        }

        static bool ColorNear(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;
    }
}
