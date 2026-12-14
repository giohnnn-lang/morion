using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // FX_RAINSPRAY: in real rain the creatures are soaked, so a blow flings water off them: a fan of droplets thrown
    // out along the blow and a little up, arcing down. Wetter rain, a critical hit and a killing blow throw more.
    // Uses HitMatter's heavy bits (gravity, unscaled time). Presentation only. Numbers: LookProfile.RainSpray*.
    public partial class HitMatter
    {
        [System.NonSerialized] internal float? RainSprayWetForTest;
        public int RainSprays { get; private set; }
        public int RainSprayLastCount { get; private set; }

        // Rules. How many droplets: none below `wetFrom`, then from half to all of `count` as the rain gets wetter,
        // more on a critical hit and more again on a killing blow.
        public static int RainSprayCountFor(float wet, float wetFrom, int count, bool crit, bool killed, float critMul, float killMul)
        {
            if (count <= 0 || wet < wetFrom) return 0;
            float k = wetFrom >= 1f ? 1f : Mathf.Clamp01((wet - wetFrom) / (1f - wetFrom));
            float n = count * Mathf.Lerp(0.5f, 1f, k);
            if (crit) n *= Mathf.Max(1f, critMul);
            if (killed) n *= Mathf.Max(1f, killMul);
            return Mathf.Max(1, Mathf.RoundToInt(n));
        }
        // The flat direction of droplet i of n: spread evenly over `spreadDeg` centred on the blow (any way if none).
        public static Vector3 RainSprayFlat(int i, int n, Vector3 blow, float spreadDeg)
        {
            blow.y = 0f;
            if (blow.sqrMagnitude < 1e-6f) blow = Vector3.forward;
            float t = n <= 1 ? 0.5f : (float)i / (n - 1);
            float a = (t - 0.5f) * Mathf.Max(0f, spreadDeg);
            return Quaternion.AngleAxis(a, Vector3.up) * blow.normalized;
        }

        void RainSprayOnHit(Combatant c, bool crit, bool killed)
        {
            var L = Look;
            if (L == null || !L.RainSprayEnabled || c == null) return;
            float wet = RainSprayWetForTest ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
            int n = RainSprayCountFor(wet, L.RainSprayWetFrom, L.RainSprayCount, crit, killed, L.RainSprayCritMul, L.RainSprayKillMul);
            if (n > 0) RainSprayEmit(HitFeedback.HitPoint(c), c.LastHitDirection, n);
        }

        void RainSprayEmit(Vector3 at, Vector3 blow, int n)
        {
            var L = Look;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system (and its material) exists first
                var ps = Sys(true);
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                float up = Mathf.Clamp01(L.RainSprayUp);
                for (int i = 0; i < n; i++)
                {
                    Vector3 flat = RainSprayFlat(i, n, blow, L.RainSpraySpreadDeg);
                    Vector3 dir = (flat * (1f - up) + Vector3.up * up + Random.insideUnitSphere * 0.15f).normalized;
                    ep.position = at + flat * 0.15f + Random.insideUnitSphere * 0.06f;
                    ep.velocity = dir * Mathf.Max(0f, L.RainSpraySpeed) * Random.Range(0.7f, 1.2f);
                    ep.startLifetime = Mathf.Max(0.05f, L.RainSprayLife) * Random.Range(0.8f, 1.2f);
                    ep.startSize = Mathf.Max(0.005f, L.RainSpraySize) * Random.Range(0.7f, 1.3f);
                    ep.startColor = L.RainSprayColor;
                    ps.Emit(ep, 1);
                }
                RainSprays++; RainSprayLastCount = n;
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
        }

        internal void RainSprayOnHitForTest(Combatant c, bool crit, bool killed) => RainSprayOnHit(c, crit, killed);
        internal void RainSprayAtForTest(Vector3 at, Vector3 blow, int n) => RainSprayEmit(at, blow, n);
    }
}
