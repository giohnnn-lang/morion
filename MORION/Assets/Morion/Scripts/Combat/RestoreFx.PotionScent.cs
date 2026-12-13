using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // FX_POTIONSCENT: the smell of the potion she drinks, made visible: a ring of soft wisps in the potion's colour
    // drifts out from her at waist height, curling a little and rising as it spreads, and fades out about where the
    // creatures stop catching it (MonsterBounce.PotionSniff). Drawn with HitFeedback's spark particles; no gameplay.
    // Numbers: LookProfile.PotionScent*.
    public partial class RestoreFx
    {
        public int Scents { get; private set; }
        public int LastScentWisps { get; private set; }
        public Color LastScentColor { get; private set; }

        // Rule: the outward direction of wisp i of n, turned by `turnDeg` (even spacing round her).
        public static Vector3 PotionScentDir(int i, int n, float turnDeg)
        {
            float a = (i / (float)Mathf.Max(1, n)) * Mathf.PI * 2f + turnDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        public void Scent(Transform who, bool red)
        {
            var L = Look;
            LastScentWisps = 0;
            if (!L.PotionScentEnabled || who == null) return;
            Scents++;
            var c = red ? L.PotionScentRed : L.PotionScentBlue;
            LastScentColor = c;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            Vector3 feet = who.position;
            int n = Mathf.Max(0, L.PotionScentWisps);
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                var d = PotionScentDir(i, n, turn + Random.Range(-6f, 6f));
                var tangent = new Vector3(-d.z, 0f, d.x) * (i % 2 == 0 ? 1f : -1f);   // neighbours curl opposite ways
                ep.position = feet + d * L.PotionScentStart + Vector3.up * Random.Range(L.PotionScentHeightMin, L.PotionScentHeightMax);
                ep.velocity = d * L.PotionScentSpeed * Random.Range(0.85f, 1.1f) + Vector3.up * L.PotionScentRise
                              + tangent * L.PotionScentCurl * Random.Range(0.5f, 1f);
                ep.startLifetime = L.PotionScentLife * Random.Range(0.85f, 1.1f);
                ep.startSize = L.PotionScentSize * Random.Range(0.8f, 1.25f);
                var wc = Color.Lerp(c, Color.white, Random.Range(0f, 0.25f)); wc.a = c.a;
                ep.startColor = wc;
                ps.Emit(ep, 1);
                LastScentWisps++;
            }
        }
    }
}
