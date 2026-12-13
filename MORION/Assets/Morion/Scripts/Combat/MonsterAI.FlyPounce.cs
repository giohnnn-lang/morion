using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_FLYPOUNCE (what it is watching): where the butterfly it is following now is (MonsterAI.WatchFly), for
    // MonsterBounce.FlyPounce.
    public partial class MonsterAI
    {
        internal Morion.Systems.Butterflies.Fly WatchedFly => WatchingFly && !WatchFlyAtForTest.HasValue ? _watchFly : null;

        internal bool WatchedFlySpot(out Vector3 at)
        {
            at = default;
            if (!WatchingFly) return false;
            if (WatchFlyAtForTest.HasValue) { at = WatchFlyAtForTest.Value; return true; }
            if (_watchFly == null) return false;
            at = _watchFly.Pos;
            return true;
        }
    }
}
