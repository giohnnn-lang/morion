using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Butterflies settle on flowers. A butterfly that reaches its spot inside a flower meadow sometimes
    // (ButterflyRestChance) glides, still beating its wings, onto the nearest flower head (GrassField, within
    // ButterflyRestReach; the grass tops when none is in reach), then sits a few seconds with its wings held up
    // together, opening them slowly now and then, and hops off to fly on. One the heroine startles takes off at
    // once (Fleeing), and one moved by anything else (left behind and brought back near her) stops sitting.
    // Tunables: LookProfile.ButterflyRest*.
    public partial class Butterflies
    {
        public partial class Fly
        {
            public float RestLeft, RestBlend;
            public Vector3 RestAt, RestFacing, RestLast;
            public bool Resting => RestLeft > 0f;
        }

        public int Rests { get; private set; }
        public int RestsBroken { get; private set; }
        public int RestingCount { get { int n = 0; foreach (var f in _flies) if (f.Resting) n++; return n; } }

        // Reached its spot: maybe settle on a flower near it. False = fly on to a new spot.
        bool StartRest(Fly f, LookProfile D)
        {
            if (!D.ButterflyRestEnabled || f.Scale < 0.5f) return false;
            if (!GrassField.InMeadow(f.Pos.x, f.Pos.z, D)) return false;
            if (Random.value >= D.ButterflyRestChance) return false;
            BeginRest(f, RestSpot(f.Pos, D), Random.Range(D.ButterflyRestSeconds.x, D.ButterflyRestSeconds.y));
            return true;
        }

        static Vector3 RestSpot(Vector3 near, LookProfile D)
        {
            var g = GrassField.Instance;
            if (g != null && g.NearestFlowerTop(near, D.ButterflyRestReach, out var top)) return top + Vector3.up * D.ButterflyRestPerch;
            if (WaterPonds.GroundHeight(near.x, near.z, out float gy)) return new Vector3(near.x, gy + D.ButterflyRestHeight, near.z);
            return near;
        }

        void BeginRest(Fly f, Vector3 at, float seconds)
        {
            f.RestAt = at;
            f.RestLeft = Mathf.Max(0.01f, seconds);
            Vector3 h = f.Vel; h.y = 0f;
            f.RestFacing = h.sqrMagnitude > 1e-4f ? h.normalized : Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
            f.RestLast = f.Pos;
            Rests++;
        }

        // While sitting, moves it and its wings and returns true (the flying steer is skipped this frame).
        bool RestStep(Fly f, LookProfile D, float dt)
        {
            if (!f.Resting) return false;
            if (!D.ButterflyRestEnabled || (f.Pos - f.RestLast).sqrMagnitude > 1e-4f) { f.RestLeft = 0f; RestsBroken++; return false; }
            f.Pos = Vector3.MoveTowards(f.Pos, f.RestAt, Mathf.Max(0.05f, D.ButterflyRestGlide) * dt);
            bool sat = (f.Pos - f.RestAt).sqrMagnitude < 1e-6f;
            if (sat) f.RestLeft -= dt;
            f.Vel = f.RestFacing * 0.02f;                       // keeps its heading for Draw
            f.Phase += dt * (sat ? D.ButterflyRestFlapHz : D.ButterflyFlapHz) * Mathf.PI * 2f;
            f.Flap = Mathf.Sin(f.Phase);
            f.RestLast = f.Pos;
            if (f.RestLeft <= 0f)
            {
                f.RestLeft = 0f;
                if (_player != null) PickSpot(_player.position, D, out f.Target, out f.BaseY);
                f.Vel = Vector3.up * D.ButterflyRestHop.x + f.RestFacing * D.ButterflyRestHop.y;
            }
            return true;
        }

        void EaseRest(Fly f, LookProfile D, float dt)
        {
            bool sat = f.Resting && (f.Pos - f.RestAt).sqrMagnitude < 1e-6f;
            f.RestBlend = Mathf.MoveTowards(f.RestBlend, sat ? 1f : 0f, dt / Mathf.Max(0.05f, D.ButterflyRestBlendTime));
        }

        // Wing angle Draw uses: the flying beat, eased toward the slow sitting fold while it rests.
        public float FoldOf(Fly f, LookProfile D)
        {
            float fold = (f.Flap * 0.5f + 0.5f) * D.ButterflyFlapDeg - 10f;   // wings rise from slightly below level
            if (f.RestBlend <= 0f) return fold;
            float rest = D.ButterflyRestFoldDeg - D.ButterflyRestOpenDeg * (0.5f - 0.5f * f.Flap);
            return Mathf.Lerp(fold, rest, Mathf.SmoothStep(0f, 1f, f.RestBlend));
        }

        // Tests: make this one sit at a spot (its own position by default) for the given seconds.
        public void ForceRestForTest(Fly f, float seconds, Vector3? at = null) => BeginRest(f, at ?? f.Pos, seconds);
    }
}
