using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // FX_BUTTERFLYPERCH: the heroine standing still long enough (Player.HeroineMotion.ButterflyPerch) asks for a
    // butterfly to land on her: the nearest calm one in reach glides in to the spot she gives (her shoulder or the top
    // of her head), settles with its wings held up and opening slowly, as it does on a flower, and rides along with her
    // small movements. She lets it go when she moves on (it hops off and flies away from her); anything that startles
    // it (a creature springing at it) ends it too. While it sits on her it does not flee from her. Only one at a time.
    // Tunables: LookProfile.ButterflyPerch*.
    public partial class Butterflies
    {
        public partial class Fly
        {
            public bool Perched;
        }

        Fly _perch;

        public int Perches { get; private set; }
        public int PerchesEnded { get; private set; }
        public Fly PerchedFly => _perch != null && _perch.Perched && _perch.RestLeft > 0f ? _perch : null;
        // Sitting on her (not still gliding in).
        public bool PerchSat => PerchedFly != null && (_perch.Pos - _perch.RestAt).sqrMagnitude < 1e-4f;

        // Rule: how good a butterfly is to land on her (lower is better; MaxValue = can't): shown, calm and in reach.
        public static float PerchScore(float dist, float reach, float scale, bool busy)
            => busy || scale < 0.5f || dist > Mathf.Max(0f, reach) ? float.MaxValue : dist;

        // She asks for one to land at `point`. False when none can, or one already sits on her.
        public bool PerchBegin(Vector3 point)
        {
            var D = Data;
            if (D == null || !D.ButterflyPerchEnabled || PerchedFly != null) return false;
            Fly pick = null; float best = float.MaxValue;
            foreach (var f in _flies)
            {
                float s = PerchScore(Vector3.Distance(f.Pos, point), D.ButterflyPerchReach, f.Scale, f.Fleeing || f.Darting);
                if (s < best) { best = s; pick = f; }
            }
            if (pick == null) return false;
            if (_perch != null) _perch.Perched = false;
            _perch = pick;
            pick.Perched = true;
            pick.RestAt = point;
            pick.RestLeft = 1e6f;          // counts as resting (the slow wing fold) until she lets it go
            pick.RestLast = pick.Pos;
            Vector3 h = point - pick.Pos; h.y = 0f;
            pick.RestFacing = h.sqrMagnitude > 1e-4f ? h.normalized : Vector3.forward;
            Perches++;
            return true;
        }

        // Her spot moved (she breathes, sways): once it sits, it rides along exactly.
        public void PerchMove(Vector3 point)
        {
            var f = PerchedFly;
            if (f == null) return;
            if ((f.Pos - f.RestAt).sqrMagnitude < 1e-4f) { f.Pos = point; f.RestLast = point; }
            f.RestAt = point;
        }

        // She moves on: it hops off and flies `away` (flat direction) from her.
        public void PerchEnd(Vector3 away)
        {
            var D = Data;
            var f = PerchedFly;
            PerchDrop(_perch);
            if (f == null || D == null) return;
            away.y = 0f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : f.RestFacing;
            f.Target = f.Pos + away * Mathf.Max(0.5f, D.ButterflyPerchLeave) + Vector3.up * D.ButterflyPerchLift;
            if (WaterPonds.GroundHeight(f.Target.x, f.Target.z, out float gy)) f.BaseY = gy;
            f.Vel = Vector3.up * D.ButterflyPerchHop.x + away * D.ButterflyPerchHop.y;
            PerchesEnded++;
        }

        void PerchDrop(Fly f)
        {
            if (f == null) return;
            f.Perched = false;
            f.RestLeft = 0f;
            if (_perch == f) _perch = null;
        }

        // While it is on its way to her or sitting on her: moves it and its wings, true (the flying steer is skipped).
        bool PerchStep(Fly f, LookProfile D, float dt)
        {
            if (!f.Perched) return false;
            if (f != _perch || f.RestLeft <= 0f || !D.ButterflyPerchEnabled) { PerchDrop(f); f.Perched = false; return false; }
            Vector3 to = f.RestAt - f.Pos;
            f.Pos = Vector3.MoveTowards(f.Pos, f.RestAt, Mathf.Max(0.05f, D.ButterflyPerchGlide) * dt);
            bool sat = (f.Pos - f.RestAt).sqrMagnitude < 1e-4f;
            if (sat) f.Pos = f.RestAt;
            Vector3 flat = to; flat.y = 0f;
            f.Vel = sat || flat.sqrMagnitude < 1e-4f ? f.RestFacing * 0.02f : flat.normalized * Mathf.Max(0.05f, D.ButterflyPerchGlide);
            f.Phase += dt * (sat ? D.ButterflyRestFlapHz : D.ButterflyFlapHz) * Mathf.PI * 2f;
            f.Flap = Mathf.Sin(f.Phase);
            f.RestLast = f.Pos;
            return true;
        }

        public void PerchClearForTest() { PerchDrop(_perch); }
    }
}
