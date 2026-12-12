using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class MorionToneTests
    {
        // LOOK_TONEROUND: the tone layer makes the day fog paler and nearer the pastel haze, melts the sky's
        // horizon toward it and lightens the zenith; at night the fog and sky turn darker and cooler (more blue
        // than red), ambient light drops a little and moonlight is cooler; noon grade is softer (less saturation
        // and contrast, a little brighter), midnight grade darker, cooler and more vignetted; off changes nothing.
        // Live: with the layer on, the cycle's night fog is darker and the grade's midnight exposure lower than
        // with it off, and the noon contrast is lower; everything returns when it is turned back.
        [AddonSelfTest]
        static IEnumerator ToneRoundTest(List<string> results)
        {
            var L = ScriptableObject.CreateInstance<LookProfile>();
            Color dayBase = L.FogDayColor, nightBase = L.FogNightColor;
            Color dayFog = MorionTone.Fog(dayBase, 1f, L), nightFog = MorionTone.Fog(nightBase, 0f, L);
            bool fog = Dist(dayFog, L.ToneDayFog) < Dist(dayBase, L.ToneDayFog) - 1e-3f && Lum(dayFog) >= Lum(dayBase) - 1e-3f
                && Lum(nightFog) <= Lum(nightBase) + 1e-4f && nightFog.b - nightFog.r >= nightBase.b - nightBase.r - 0.03f;
            Color hor = MorionTone.Horizon(L.SkyHorizonDay, dayFog, 1f, L);
            bool sky = Dist(hor, dayFog) < Dist(L.SkyHorizonDay, dayFog) - 1e-4f
                && Lum(MorionTone.Zenith(L.SkyZenithDay, 1f, L)) > Lum(L.SkyZenithDay)
                && Lum(MorionTone.Zenith(L.SkyZenithNight, 0f, L)) <= Lum(L.SkyZenithNight) + 1e-4f;
            bool light = Mathf.Abs(MorionTone.AmbientMul(1f, L) - 1f) < 1e-5f && MorionTone.AmbientMul(0f, L) < 1f
                && MorionTone.Moon(L.SunNoonColor, 1f, L) == L.SunNoonColor
                && MorionTone.Moon(L.SunNightColor, 0f, L).b - MorionTone.Moon(L.SunNightColor, 0f, L).r >= L.SunNightColor.b - L.SunNightColor.r - 1e-3f;
            MorionTone.Grade(1f, 0f, L, out float nT, out float nS, out float nE, out float nV, out float nC, out float nL);
            MorionTone.Grade(0f, 1f, L, out float mT, out float mS, out float mE, out float mV, out float mC, out _);
            bool grade = nS < 0f && nC < 0f && nE > 0f && nL > 0f && Mathf.Abs(nT) < 1e-5f
                && mE < 0f && mT < 0f && mV > 0f && mS < 0f && Mathf.Abs(mC) < 1e-5f;
            MorionTone.FogMul(1f, L, out float sMul, out float eMul);
            bool haze = sMul < 1f && eMul < 1f;
            L.MorionToneEnabled = false;
            MorionTone.Grade(1f, 1f, L, out float oT, out float oS, out float oE, out float oV, out float oC, out float oL);
            MorionTone.FogMul(1f, L, out float osMul, out float oeMul);
            bool off = MorionTone.Fog(dayBase, 1f, L) == dayBase && MorionTone.Horizon(L.SkyHorizonDay, dayFog, 1f, L) == L.SkyHorizonDay
                && MorionTone.Zenith(L.SkyZenithNight, 0f, L) == L.SkyZenithNight && MorionTone.AmbientMul(0f, L) == 1f
                && MorionTone.Moon(L.SunNightColor, 0f, L) == L.SunNightColor
                && oT == 0f && oS == 0f && oE == 0f && oV == 0f && oC == 0f && oL == 0f && osMul == 1f && oeMul == 1f;
            Object.Destroy(L);
            bool rule = fog && sky && light && grade && haze && off;
            string ruleText = $"rule={rule} (fog={fog} sky={sky} light={light} grade={grade} haze={haze} off={off})";

            var P = Morion.UiSkin.Look;
            var cyc = DayNightCycle.Instance;
            var d = LookDirector.Instance;
            if (P == null || !P.MorionToneEnabled || cyc == null || d == null)
            {
                results.Add($"LOOK_TONEROUND {ruleText} (live skipped: {(P != null && !P.MorionToneEnabled ? "off in profile" : "no cycle or director")}) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float t0 = Time.realtimeSinceStartup;
            while (d.Volume == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;

            float keep = cyc.Time01;
            float fogOn, fogOff, expOn, expOff, conOn, conOff, conBack, expBack;
            try
            {
                cyc.Apply(0.75f); fogOn = Lum(RenderSettings.fogColor);
                MorionTone.OffForTest = true;
                cyc.Apply(0.75f); fogOff = Lum(RenderSettings.fogColor);
                MorionTone.OffForTest = false;
                cyc.Apply(keep);

                d.PreviewTime(0.75f); yield return null; yield return null;
                expOn = d.Exposure;
                d.PreviewTime(0.25f); yield return null; yield return null;
                conOn = d.Contrast;
                MorionTone.OffForTest = true;
                yield return null; yield return null;
                conOff = d.Contrast;
                d.PreviewTime(0.75f); yield return null; yield return null;
                expOff = d.Exposure;
                MorionTone.OffForTest = false;
                yield return null; yield return null;
                expBack = d.Exposure;
                d.PreviewTime(0.25f); yield return null; yield return null;
                conBack = d.Contrast;
            }
            finally
            {
                MorionTone.OffForTest = false;
                d.PreviewTime(null);
                cyc.Apply(keep);
            }
            bool nightDarker = fogOn < fogOff - 1e-3f && expOn < expOff - 0.05f;
            bool softer = conOn < conOff - 2f;
            bool back = Mathf.Abs(expBack - expOn) < 0.02f && Mathf.Abs(conBack - conOn) < 0.5f && Mathf.Abs(conOff - d.BaseContrast) < 0.5f;
            bool liveOk = nightDarker && softer && back;
            bool ok = rule && liveOk;
            results.Add($"LOOK_TONEROUND {ruleText} nightFog on={fogOn:0.000} off={fogOff:0.000} nightExp on={expOn:0.00} off={expOff:0.00} noonContrast on={conOn:0.0} off={conOff:0.0} back={back} {(ok ? "PASS" : "FAIL")}");
        }

        static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        static float Dist(Color a, Color b) => Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));
    }
}
