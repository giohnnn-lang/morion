using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // FX_ICEMIST: a frozen patch breathes cold. Pale wisps of mist rise off the ice at random spots across it, creep
    // outward low along the ground and thin away, as cold air spills off real ice. The mist follows how clearly the
    // patch shows: it builds as the ice forms, is steady while it holds and thins out as it melts. Light bits, so it
    // drifts and wanders. Game time. Numbers: HitFeelData.IceMist*.
    public partial class IcePatch
    {
        float _mistCarry;
        public int IceMistWisps { get; private set; }

        // ---- pure rules ----
        // Wisps per second for a patch of this radius showing this clearly: the set rate for a 2.5 m patch, scaled
        // with its size (a little patch breathes less) and its strength; never negative.
        public static float IceMistRate(float rate, float radius, float shown)
            => Mathf.Max(0f, rate) * Mathf.Clamp(radius / 2.5f, 0.3f, 2f) * Mathf.Clamp01(shown);

        // How many whole wisps to let go this frame, carrying the leftover share to the next.
        public static int IceMistTake(ref float carry, float perSecond, float dt)
        {
            carry += Mathf.Max(0f, perSecond) * Mathf.Max(0f, dt);
            int n = Mathf.FloorToInt(carry);
            carry -= n;
            return Mathf.Clamp(n, 0, 12);
        }

        // Where on the disc a wisp rises: spread evenly by area (square root), out to `reach` of the radius.
        public static Vector3 IceMistSpot(float radius, float reach, float u01, float a01)
        {
            float r = Mathf.Sqrt(Mathf.Clamp01(u01)) * Mathf.Clamp01(reach) * Mathf.Max(0f, radius);
            float a = Mathf.Clamp01(a01) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }

        partial void StepIceMist(float dt)
        {
            var D = _d;
            if (D == null || !D.IceMistEnabled) { _mistCarry = 0f; return; }
            int n = IceMistTake(ref _mistCarry, IceMistRate(D.IceMistRate, Radius, Shown), dt);
            if (n <= 0) return;
            var hm = HitMatter.Instance;
            if (hm == null) return;
            Color c = Color.Lerp(D.IceMistColor, _color, 0.2f);
            c.a = D.IceMistColor.a;
            Vector3 mid = transform.position;
            for (int i = 0; i < n; i++)
            {
                Vector3 spot = IceMistSpot(Radius, D.IceMistReach, Random.value, Random.value);
                Vector3 outward = spot.sqrMagnitude > 1e-4f ? spot.normalized : Random.insideUnitSphere;
                if (hm.IceMistEmit(mid + spot + Vector3.up * 0.06f, outward, D.IceMistSpeed, D.IceMistRise, D.IceMistLife, D.IceMistSize, c))
                    IceMistWisps++;
            }
        }
    }
}
