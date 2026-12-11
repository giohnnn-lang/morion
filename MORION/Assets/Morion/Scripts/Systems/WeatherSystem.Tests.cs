using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class WeatherFadeTests
    {
        // LOOK_RAIN: a timer-style change to rain starts falling at once and builds up over RainFadeIn (emission
        // and volume follow), full rain greys the grade by the profile's Rain* amounts, a change back to clear dies
        // away over RainFadeOut and then stops emitting and the sound; the rain loop has no silent seam.
        [AddonSelfTest]
        static IEnumerator RainFadeTest(List<string> results)
        {
            var L = UiSkin.Look;
            var w = WeatherSystem.Ensure();
            yield return null;
            var before = w.State;
            w.ForceState(WeatherSystem.WeatherState.Clear);

            w.ChangeTo(WeatherSystem.WeatherState.Rain);
            bool startsNow = w.RainParticles.isPlaying && w.RainParticles.emission.rateOverTime.constant > 0f && w.RainAudio.isPlaying;
            float half = Mathf.Max(0.05f, L.RainFadeIn) * 0.5f;
            for (float t = 0f; t < half - 1e-4f; t += 1f / 60f) w.Step(1f / 60f);
            float wetHalf = w.Wet, rateHalf = w.RainParticles.emission.rateOverTime.constant, volHalf = w.RainAudio.volume;
            bool building = wetHalf > 0.35f && wetHalf < 0.65f && rateHalf < L.RainRate * 0.75f && volHalf < L.RainVolume * 0.75f;
            for (float t = 0f; t < L.RainFadeIn; t += 1f / 60f) w.Step(1f / 60f);
            bool full = Mathf.Approximately(w.Wet, 1f) && Mathf.Abs(w.RainParticles.emission.rateOverTime.constant - L.RainRate) < 0.5f && Mathf.Abs(w.RainAudio.volume - L.RainVolume) < 1e-3f;

            LookDirector.WeatherGrade(L, 1f, out float dT, out float dS, out float dE, out float dB);
            LookDirector.WeatherGrade(L, 0f, out float zT, out float zS, out float zE, out float zB);
            bool grade = Mathf.Approximately(dT, L.RainTemperature) && Mathf.Approximately(dS, L.RainSaturation) && Mathf.Approximately(dE, L.RainExposure) && Mathf.Approximately(dB, L.RainBloom)
                         && zT == 0f && zS == 0f && zE == 0f && zB == 0f;
            var d = LookDirector.Instance;
            bool follows = d == null || Mathf.Approximately(d.WetWeight, 1f);

            w.ChangeTo(WeatherSystem.WeatherState.Clear);
            bool stillFalling = w.RainParticles.isEmitting;
            for (float t = 0f; t < L.RainFadeOut * 0.5f; t += 1f / 60f) w.Step(1f / 60f);
            bool fading = w.Wet > 0.3f && w.Wet < 0.7f && w.RainParticles.isEmitting;
            for (float t = 0f; t < L.RainFadeOut; t += 1f / 60f) w.Step(1f / 60f);
            bool stopped = w.Wet == 0f && !w.RainParticles.isEmitting && !w.RainAudio.isPlaying;

            // the loop: no stretch of near-silence anywhere (the old loop dipped to zero every 2 s)
            var clip = w.RainAudio.clip;
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            int win = Mathf.Max(1, clip.frequency / 20);
            float minRms = float.MaxValue, maxRms = 0f;
            for (int s = 0; s + win <= data.Length; s += win)
            {
                float acc = 0f;
                for (int i = s; i < s + win; i++) acc += data[i] * data[i];
                float rms = Mathf.Sqrt(acc / win);
                minRms = Mathf.Min(minRms, rms); maxRms = Mathf.Max(maxRms, rms);
            }
            bool seamless = clip.length > 4f && maxRms > 0f && minRms > maxRms * 0.3f;

            w.ForceState(before);
            bool ok = startsNow && building && full && grade && follows && stillFalling && fading && stopped && seamless;
            results.Add($"LOOK_RAIN starts={startsNow} half={wetHalf:F2}(rate {rateHalf:F0}/{L.RainRate:F0}) full={full} grade={grade}({dE:F2}/{dS:F0}) follows={follows} fadeOut={fading} stopped={stopped} loop rms {minRms:F3}..{maxRms:F3} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
