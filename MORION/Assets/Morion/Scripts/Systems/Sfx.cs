using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    // Procedural sound effects: all clips synthesized in code (no audio assets to license).
    // One pooled AudioSource on a hidden object; PlayOneShot with slight pitch jitter.
    public static class Sfx
    {
        static AudioSource _src;
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> Peaks = new Dictionary<string, float>();
        const int Rate = 22050;

        static AudioSource Source()
        {
            if (_src != null) return _src;
            var go = new GameObject("SfxPlayer");
            _src = go.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            return _src;
        }

        static AudioClip Make(string name, float duration, System.Func<float, float> sample)
        {
            int n = Mathf.RoundToInt(duration * Rate);
            var data = new float[n];
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = Mathf.Clamp(sample(t), -1f, 1f);
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            var clip = AudioClip.Create("sfx_" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            Clips[name] = clip;
            Peaks[name] = peak;
            return clip;
        }

        static float Env(float t, float dur) => Mathf.Exp(-3.2f * t / dur);
        static float Noise(float t) => Random.value * 2f - 1f;

        public static int EnsureClips()
        {
            if (Clips.Count > 0) return Clips.Count;
            Make("hit", 0.14f, t =>
            {
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 55f, t / 0.14f) * t) * 0.65f;
                return (thump + Noise(t) * 0.35f) * Env(t, 0.14f);
            });
            Make("crit", 0.22f, t =>
            {
                float ping = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(880f, 1500f, t / 0.22f) * t) * 0.5f
                    + Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.2f;
                return (ping + Noise(t) * 0.25f) * Env(t, 0.22f);
            });
            Make("kill", 0.28f, t =>
            {
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 40f, t / 0.28f) * t) * 0.8f;
                return (thump + Noise(t) * 0.3f) * Env(t, 0.28f);
            });
            Make("pickup", 0.24f, t =>
            {
                float f = t < 0.1f ? 660f : 990f;
                return Mathf.Sin(2f * Mathf.PI * f * t) * 0.45f * Env(t, 0.24f);
            });
            Make("levelup", 0.55f, t =>
            {
                int step = Mathf.Min(3, (int)(t / 0.12f));
                float f = new[] { 523f, 659f, 784f, 1046f }[step];
                return Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f * Env(t, 0.55f);
            });
            Make("skill", 0.32f, t =>
            {
                float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(300f, 1400f, t / 0.32f) * t) * 0.45f;
                float sparkle = Mathf.Sin(2f * Mathf.PI * 2200f * t) * 0.15f * Mathf.Sin(Mathf.PI * t / 0.32f);
                return (sweep + sparkle) * Env(t, 0.32f);
            });
            Make("death", 0.65f, t =>
            {
                float dive = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 55f, t / 0.65f) * t) * 0.6f;
                return (dive + Noise(t) * 0.15f) * Env(t, 0.65f);
            });
            return Clips.Count;
        }

        public static float Peak(string name) => Peaks.TryGetValue(name, out var p) ? p : 0f;

        static void Play(string name, float volume)
        {
            EnsureClips();
            if (!Clips.TryGetValue(name, out var clip)) return;
            var s = Source();
            s.pitch = Random.Range(0.95f, 1.05f);
            s.PlayOneShot(clip, volume);
        }

        public static void PlayHit(bool crit, bool killed)
        {
            if (killed) Play("kill", 0.9f);
            else Play(crit ? "crit" : "hit", crit ? 0.8f : 0.55f);
        }

        public static void PlayPickup() => Play("pickup", 0.7f);
        public static void PlayLevelUp() => Play("levelup", 0.85f);
        public static void PlaySkill() => Play("skill", 0.7f);
        public static void PlayDeath() => Play("death", 0.9f);
    }
}
