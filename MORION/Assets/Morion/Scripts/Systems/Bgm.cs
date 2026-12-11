using UnityEngine;

namespace Morion.Systems
{
    // Procedural BGM loop (no audio assets): C-G-Am-F pad chords + soft music-box melody, 16 s seamless loop.
    // Started once from GameLoop.Init. Master volume via AudioListener.volume (pause menu slider + PlayerPrefs).
    public static class Bgm
    {
        public static AudioSource Source { get; private set; }
        public static AudioClip Clip { get; private set; }
        public const float LoopSeconds = 16f;
        public const int Rate = 22050;

        public static float SavedVolume
        {
            get => PlayerPrefs.GetFloat("morion_volume", 0.8f);
            set { PlayerPrefs.SetFloat("morion_volume", value); PlayerPrefs.Save(); AudioListener.volume = value; }
        }

        public static AudioSource Ensure()
        {
            if (Source != null) return Source;
            AudioListener.volume = SavedVolume;
            var go = new GameObject("BgmPlayer");
            Source = go.AddComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.loop = true;
            Source.spatialBlend = 0f;
            Source.volume = Sfx.Profile.BgmCalmVolume;
            Clip = MakeLoop();
            Source.clip = Clip;
            Source.Play();
            go.AddComponent<BgmLayers>();   // combat layer fades in over the same loop (BgmLayers.cs)
            return Source;
        }

        static AudioClip MakeLoop()
        {
            int n = Mathf.RoundToInt(LoopSeconds * Rate);
            var data = new float[n];
            // chord roots C G Am F (Hz), each 4 s
            var chords = new[]
            {
                new[] { 261.63f, 329.63f, 392.00f },
                new[] { 196.00f, 246.94f, 293.66f },
                new[] { 220.00f, 261.63f, 329.63f },
                new[] { 174.61f, 220.00f, 261.63f },
            };
            var bass = new[] { 130.81f, 98.00f, 110.00f, 87.31f };
            // music-box melody notes (time, freq)
            var melody = new[]
            {
                (0.5f, 523.25f), (2.0f, 659.25f), (3.0f, 587.33f),
                (4.5f, 493.88f), (6.0f, 587.33f), (7.5f, 440.00f),
                (8.5f, 659.25f), (10.0f, 783.99f), (11.5f, 659.25f),
                (12.5f, 523.25f), (14.0f, 587.33f), (15.0f, 440.00f),
            };
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int ci = Mathf.Min(3, (int)(t / 4f));
                float lt = t - ci * 4f;
                float env = Mathf.SmoothStep(0f, 1f, lt / 0.9f) * (1f - Mathf.SmoothStep(3.1f, 4f, lt));
                float v = 0f;
                foreach (var f in chords[ci]) v += Mathf.Sin(2f * Mathf.PI * f * t) * 0.16f;
                v += Mathf.Sin(2f * Mathf.PI * bass[ci] * t) * 0.22f;
                v *= env;
                foreach (var (nt, nf) in melody)
                {
                    float dt = t - nt;
                    if (dt >= 0f && dt < 1.2f)
                        v += Mathf.Sin(2f * Mathf.PI * nf * dt) * 0.12f * Mathf.Exp(-3f * dt);
                }
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            if (peak > 0.001f)
            {
                float g = 0.6f / peak;
                for (int i = 0; i < n; i++) data[i] *= g;
            }
            var clip = AudioClip.Create("bgm_loop", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
