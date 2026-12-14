using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // WEAPON_RAINFLICK (droplets): the water her swing flings off the wet blade (WeaponSlash.RainFlick) rides the
    // heavy bits so it arcs and falls. Presentation only. Numbers: LookProfile.RainFlick*.
    public partial class HitMatter
    {
        public int RainFlickDrops { get; private set; }

        // Emit one droplet per position with its velocity; false if nothing went out.
        internal bool RainFlickEmit(Vector3[] pos, Vector3[] vel, LookProfile L)
        {
            if (L == null || pos == null || vel == null) return false;
            int n = Mathf.Min(pos.Length, vel.Length);
            if (n <= 0) return false;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system (and its material) exists first
                var ps = Sys(true);
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                for (int i = 0; i < n; i++)
                {
                    ep.position = pos[i];
                    ep.velocity = vel[i];
                    ep.startLifetime = Mathf.Max(0.05f, L.RainFlickLife) * Random.Range(0.8f, 1.2f);
                    ep.startSize = Mathf.Max(0.005f, L.RainFlickSize) * Random.Range(0.7f, 1.3f);
                    ep.startColor = L.RainFlickColor;
                    ps.Emit(ep, 1);
                }
                RainFlickDrops += n;
                return true;
            }
            catch (System.Exception e) { Debug.LogException(e); return false; }   // a look must never stop the swing
        }
    }
}
