using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class ThunderTests
    {
        // WEATHER_THUNDER: strikes come only in heavy rain on the weather's own timer (never with it off or dry);
        // the flash is a sharp first flash and a weaker second flicker, nothing before the strike or after its
        // length; a near strike flashes harder and rumbles sooner and louder than a far one; the rumble clip rises,
        // peaks early and dies away; live, a strike brightens the grade, its rumble plays after the delay, the
        // flash ends, and a forced shower in an automated run brings no strike by itself.
        [AddonSelfTest]
        static IEnumerator ThunderTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool due = LookDirector.ThunderDue(L, 1f, true) == L.ThunderEnabled
                       && !LookDirector.ThunderDue(L, 1f, false)
                       && !LookDirector.ThunderDue(L, Mathf.Max(0f, L.ThunderMinWet - 0.05f), true)
                       && !LookDirector.ThunderDue(L, 0f, true);

            float sec = Mathf.Max(0.1f, L.ThunderFlashSeconds);
            float peak1 = 0f, peak2 = 0f, dip = 1f;
            for (int i = 1; i <= 200; i++)
            {
                float t = sec * i / 200f, f = LookDirector.ThunderFlash(L, t);
                if (t < sec * 0.3f) peak1 = Mathf.Max(peak1, f);
                else if (t > sec * 0.35f) peak2 = Mathf.Max(peak2, f);
                if (t > sec * 0.2f && t < sec * 0.36f) dip = Mathf.Min(dip, f);
            }
            bool shape = LookDirector.ThunderFlash(L, -0.01f) == 0f && LookDirector.ThunderFlash(L, sec + 0.01f) == 0f
                         && peak1 > 0.9f && (L.ThunderSecondFlash <= 0f || (peak2 > 0.2f && peak2 < peak1 && dip < peak2));

            LookDirector.ThunderStrike(L, 1f, out float nf, out float nd, out float nv);
            LookDirector.ThunderStrike(L, 0f, out float ff, out float fd, out float fv);
            bool distance = nf >= ff && nd <= fd && nv >= fv && Mathf.Approximately(nf, 1f) && Mathf.Approximately(nd, Mathf.Max(0f, L.ThunderRumbleDelay.x));

            var clip = LookDirector.MakeThunderClip(L.ThunderRumbleSeconds);
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            int q = data.Length / 10;
            float Rms(int from, int len) { float a = 0f; for (int i = from; i < from + len; i++) a += data[i] * data[i]; return Mathf.Sqrt(a / Mathf.Max(1, len)); }
            float head = Rms(0, clip.frequency / 50), early = Rms(q, q), tail = Rms(data.Length - q, q);
            float maxAbs = 0f; foreach (var v in data) maxAbs = Mathf.Max(maxAbs, Mathf.Abs(v));
            bool sound = Mathf.Abs(clip.length - Mathf.Clamp(L.ThunderRumbleSeconds, 1f, 6f)) < 0.05f && maxAbs <= 1f && early > 0f && head < early && tail < early * 0.6f;

            string live = "(not judged)";
            bool liveOk = true;
            var d = LookDirector.Instance;
            var w = WeatherSystem.Ensure();
            yield return null;
            if (d != null && d.Volume != null && L.ThunderEnabled && w != null)
            {
                var before = w.State;
                bool auto = w.AutoChange;
                try
                {
                    w.AutoChange = false;
                    w.ForceState(WeatherSystem.WeatherState.Rain);
                    d.ClearThunderForTest();
                    int s0 = d.ThunderStrikes;
                    float t0 = Time.unscaledTime;
                    while (Time.unscaledTime - t0 < 0.4f) yield return null;
                    bool quietAuto = d.ThunderStrikes == s0;

                    int r0 = d.ThunderRumbles;
                    d.StrikeForTest(1f);
                    float maxFlash = 0f, heard = -1f;
                    t0 = Time.unscaledTime;
                    while (Time.unscaledTime - t0 < nd + 1f)
                    {
                        yield return null;
                        maxFlash = Mathf.Max(maxFlash, d.LastThunderFlash);
                        if (heard < 0f && d.ThunderRumbles > r0) heard = Time.unscaledTime - t0;
                    }
                    bool ended = d.LastThunderFlash == 0f && !d.ThunderRumblePending;
                    liveOk = quietAuto && maxFlash > 0.5f && heard >= nd - 0.1f && heard <= nd + 0.5f && ended;
                    live = $"quietAuto={quietAuto} flash={maxFlash:F2} rumble@{heard:F2}s(~{nd:F2}) ended={ended}";
                }
                finally
                {
                    d.ClearThunderForTest();
                    w.ForceState(before);
                    w.AutoChange = auto;
                }
            }

            bool ok = due && shape && distance && sound && liveOk;
            results.Add($"WEATHER_THUNDER due={due} flash {peak1:F2}/{peak2:F2} dip={dip:F2} near/far flash {nf:F2}/{ff:F2} delay {nd:F2}/{fd:F2} vol {nv:F2}/{fv:F2} rumble rms {head:F3}<{early:F3}>{tail:F3} live {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
