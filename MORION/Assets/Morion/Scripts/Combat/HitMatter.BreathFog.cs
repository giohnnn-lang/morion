using UnityEngine;

namespace Morion.Combat
{
    // HMOTION_BREATHFOG (mist): her breath's mist rides the light bits, so it drifts and wanders as it fades.
    public partial class HitMatter
    {
        public int BreathFogBits { get; private set; }

        internal bool BreathFogEmit(Vector3 at, Vector3 dir, int n, float speed, float rise, float life, float size, Color c)
        {
            if (n <= 0) return false;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system (and its material) exists first
                var ps = Sys(false);
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                dir.y = 0f;
                if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
                dir.Normalize();
                for (int i = 0; i < n; i++)
                {
                    Vector3 v = (dir + Random.insideUnitSphere * 0.35f) * Mathf.Max(0f, speed) * Random.Range(0.6f, 1.1f) + Vector3.up * Mathf.Max(0f, rise);
                    ep.position = at + Random.insideUnitSphere * 0.02f;
                    ep.velocity = v;
                    ep.startLifetime = Mathf.Max(0.1f, life) * Random.Range(0.8f, 1.2f);
                    ep.startSize = Mathf.Max(0.005f, size) * Random.Range(0.7f, 1.4f);
                    ep.startColor = c;
                    ps.Emit(ep, 1);
                }
                BreathFogBits += n;
                return true;
            }
            catch (System.Exception e) { Debug.LogException(e); return false; }
        }
    }
}
