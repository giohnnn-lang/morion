using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // A ring of wind through the grass from a big swing. Wave() marks where and how hard; every frame the ring's
    // radius and strength go to the shader as _MorionGrassWave (xyz centre, w = ring radius) and
    // _MorionGrassWaveK (x = bend at the tip in m, y = band width in m; 0 = no ring). The ring spreads at
    // GrassWaveSpeed and fades out over GrassWaveLife. It runs on scaled time, so a hit-stop holds it too.
    public partial class GrassField
    {
        static readonly int WaveId = Shader.PropertyToID("_MorionGrassWave");
        static readonly int WaveKId = Shader.PropertyToID("_MorionGrassWaveK");
        static Vector3 _waveAt;
        static float _waveAge = -1f, _waveBend;

        public static int Waves { get; private set; }
        public static float WaveRadius { get; private set; }
        public static float WaveBendNow { get; private set; }

        // Start a ring at `at`; `bend` is the tip bend in m (the profile's GrassWaveBend or GrassWaveSkillBend).
        // A weaker ring does not cut off a stronger one still passing. Returns whether it started.
        public static bool Wave(Vector3 at, float bend)
        {
            if (bend <= 0f) return false;
            if (_waveAge >= 0f && WaveBendNow > bend) return false;
            _waveAt = at; _waveAge = 0f; _waveBend = bend;
            Waves++;
            return true;
        }

        // A ring from something landing at `at` (the heroine's jump, the boss's slam), only where there is grass
        // under it; the ring starts on the ground point. `self` = the lander, whose colliders are looked through.
        public static bool Stomp(Vector3 at, float bend, Transform self)
        {
            if (bend <= 0f || !OverGrass(at, self, out var ground)) return false;
            return Wave(ground, bend);
        }

        // Tip bend of the ring from a landing of strength 0..1 (0 below GrassWaveLandMin).
        public static float LandWaveBend(LookProfile D, float land)
        {
            if (D == null || !D.GrassWaveEnabled || land < D.GrassWaveLandMin) return 0f;
            return Mathf.Max(0f, D.GrassWaveLandBend) * Mathf.Clamp01(land);
        }

        // Ring radius and strength (0..1) at `age` seconds; false once it is over.
        public static bool WaveRing(float age, float life, float speed, float start, out float radius, out float fade)
        {
            radius = 0f; fade = 0f;
            if (age < 0f || life <= 0f || age >= life) return false;
            float t = age / life;
            radius = Mathf.Max(0f, start) + Mathf.Max(0f, speed) * age;
            fade = (1f - t) * (1f - t);
            return true;
        }

        partial void PushWave(LookProfile D)
        {
            WaveRadius = 0f; WaveBendNow = 0f;
            if (_waveAge >= 0f)
            {
                if (D.GrassWaveEnabled && WaveRing(_waveAge, D.GrassWaveLife, D.GrassWaveSpeed, D.GrassWaveStartRadius, out float r, out float fade))
                {
                    WaveRadius = r;
                    WaveBendNow = _waveBend * fade;
                    _waveAge += Time.deltaTime;
                }
                else _waveAge = -1f;
            }
            Shader.SetGlobalVector(WaveId, new Vector4(_waveAt.x, _waveAt.y, _waveAt.z, WaveRadius));
            Shader.SetGlobalVector(WaveKId, new Vector4(WaveBendNow, Mathf.Max(0.05f, D.GrassWaveWidth), 0f, 0f));
        }
    }
}
