using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // FX_BUTTERFLYDART: a butterfly a creature springs at (Combat.MonsterBounce.FlyPounce) darts away from it: it flies
    // off fast and up, away from the creature, for a moment, as if it had been nearly caught, then goes back to its
    // usual wandering. Uses the same quick flight as one the heroine startles. Tunables: LookProfile.ButterflyDart*.
    public partial class Butterflies
    {
        public partial class Fly
        {
            public float DartLeft;
            public Vector3 DartAway;
            public bool Darting => DartLeft > 0f;
        }

        public int Darts { get; private set; }

        // Rule: the flat direction away from `from` (any flat direction if it is right on top of it).
        public static Vector3 DartAwayFrom(Vector3 from, Vector3 pos, Vector3 fallback)
        {
            Vector3 d = pos - from; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) return d.normalized;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 1e-6f ? fallback.normalized : Vector3.forward;
        }

        // A creature at `from` sprang at it.
        public void Dart(Fly f, Vector3 from)
        {
            var D = Data;
            if (f == null || D == null || !D.ButterflyDartEnabled) return;
            f.DartAway = DartAwayFrom(from, f.Pos, new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f));
            f.DartLeft = Mathf.Max(0.05f, D.ButterflyDartSeconds);
            f.RestLeft = 0f;
            Darts++;
        }

        // Counts the dart down; true while it is still darting.
        bool DartStep(Fly f, LookProfile D, float dt)
        {
            if (f.DartLeft <= 0f) return false;
            if (!D.ButterflyDartEnabled) { f.DartLeft = 0f; return false; }
            f.DartLeft -= dt;
            return f.DartLeft > 0f;
        }
    }
}
