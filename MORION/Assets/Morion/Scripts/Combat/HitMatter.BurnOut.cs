using UnityEngine;

namespace Morion.Combat
{
    // FX_BURNOUT (embers): the fire's last embers ride the light bits, so they wander as they climb and wink out.
    public partial class HitMatter
    {
        public int BurnOutEmberBits { get; private set; }

        internal bool BurnOutEmberEmit(Vector3 at, int n, float rise, float life, float size, Color c)
        {
            if (n <= 0) return false;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system (and its material) exists first
                var ps = Sys(false);
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = Random.insideUnitCircle;
                    ep.position = at + new Vector3(d.x, 0f, d.y) * 0.15f;
                    ep.velocity = new Vector3(d.x, 0f, d.y) * 0.35f + Vector3.up * Mathf.Max(0f, rise) * Random.Range(0.6f, 1.3f);
                    ep.startLifetime = Mathf.Max(0.1f, life) * Random.Range(0.7f, 1.3f);
                    ep.startSize = Mathf.Max(0.005f, size) * Random.Range(0.6f, 1.4f);
                    ep.startColor = c;
                    ps.Emit(ep, 1);
                }
                BurnOutEmberBits += n;
                return true;
            }
            catch (System.Exception e) { Debug.LogException(e); return false; }
        }
    }
}
