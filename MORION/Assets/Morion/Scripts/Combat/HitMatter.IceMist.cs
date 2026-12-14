using UnityEngine;

namespace Morion.Combat
{
    // FX_ICEMIST (wisps): the ice patch's cold mist rides the light bits, so it drifts and wanders as it thins.
    public partial class HitMatter
    {
        public int IceMistBits { get; private set; }

        internal bool IceMistEmit(Vector3 at, Vector3 outward, float speed, float rise, float life, float size, Color c)
        {
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system (and its material) exists first
                var ps = Sys(false);
                outward.y = 0f;
                if (outward.sqrMagnitude < 1e-6f) outward = Vector3.forward;
                outward.Normalize();
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                ep.position = at;
                ep.velocity = (outward + Random.insideUnitSphere * 0.3f) * Mathf.Max(0f, speed) * Random.Range(0.6f, 1.2f) + Vector3.up * Mathf.Max(0f, rise) * Random.Range(0.5f, 1.3f);
                ep.startLifetime = Mathf.Max(0.1f, life) * Random.Range(0.75f, 1.25f);
                ep.startSize = Mathf.Max(0.01f, size) * Random.Range(0.7f, 1.3f);
                ep.startColor = c;
                ps.Emit(ep, 1);
                IceMistBits++;
                return true;
            }
            catch (System.Exception e) { Debug.LogException(e); return false; }
        }
    }
}
