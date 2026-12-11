using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // A drop that lands in pond water splashes with a ring (and a soft wade sound), then sends out a slow ring
    // now and then while it floats, and its shadow is fainter on the water. Numbers: LookProfile.LootWater.
    public partial class LootFx
    {
        bool _wet;
        float _ringT;

        public bool Wet => _wet;
        public static int WaterLandings { get; private set; }
        public int FloatRings { get; private set; }

        partial void Landed()
        {
            _wet = L.LootWaterEnabled && Wading.Instance != null && Wading.InWater(_land);
            _ringT = 0f;
            if (!_wet) return;
            WaterLandings++;
            Wading.Instance.Splash(_land, Mathf.Max(0, L.LootWaterDroplets), Mathf.Max(0.1f, L.LootWaterScale));
            Sfx.PlayWade(0.55f, Random.Range(1.05f, 1.2f));
        }

        partial void StepFloat(float dt)
        {
            if (!_wet || Wading.Instance == null) return;
            _ringT += dt;
            float every = Mathf.Max(0.3f, L.LootWaterRingEvery);
            if (_ringT < every) return;
            _ringT -= every;
            Wading.Instance.AddRing(new Vector3(_land.x, Wading.SurfaceY(_land, _land.y), _land.z), Mathf.Max(0.1f, L.LootWaterRingScale));
            FloatRings++;
        }

        float WaterShadow() => _wet ? Mathf.Clamp01(L.LootWaterShadowShare) : 1f;
    }
}
