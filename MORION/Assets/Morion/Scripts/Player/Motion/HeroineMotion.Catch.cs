using UnityEngine;
using Morion.Core;
using Morion.Combat;

namespace Morion.Player
{
    // A drop flying into her (LootFx reaching her) gives a small happy lift: chest and chin tip back on a
    // spring and settle. Numbers: HeroineMotionProfile.Catch.
    public partial class HeroineMotion
    {
        Spring _catch;
        int _arrivalsSeen = -1;

        public int Catches { get; private set; }
        public float CatchDeg => _catch.Value;

        // True when a drop arrived since `seen` and the last one came to `me`.
        public static bool CaughtOne(int arrivals, int seen, Transform last, Transform me)
            => seen >= 0 && arrivals != seen && last != null && last == me;

        partial void StepCatch(float dt)
        {
            var P = Profile;
            int now = LootFx.Arrivals;
            if (P.CatchEnabled && CaughtOne(now, _arrivalsSeen, LootFx.LastArrivedAt, transform))
            {
                _catch.Kick(P.CatchKick);
                Catches++;
            }
            _arrivalsSeen = now;
            float c = _catch.Step(0f, P.CatchHz, P.CatchDamping, dt);
            if (Mathf.Abs(c) < 1e-3f) return;
            Vector3 right = Right;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(-c * P.CatchSpineShare, right) * chest.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-c * P.CatchHeadShare, right) * _head.rotation;
        }
    }
}
