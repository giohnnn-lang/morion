using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // Resting at a wander spot, a monster that sees a butterfly fluttering close by turns to follow it for a few
    // seconds: it faces the butterfly, perks up a little and tilts back to look up at it, then goes back to looking
    // around and leaves butterflies alone for a while. Numbers: CreatureMotionProfile.WatchFly.
    public partial class MonsterAI
    {
        Butterflies.Fly _watchFly;
        float _watchFlySince = -99f, _watchFlyCoolUntil = -99f;
        int _watchFlyFrame = -9;
        internal Vector3? WatchFlyAtForTest;   // self-test: watch this point instead of a butterfly

        public int WatchFlies { get; private set; }

        // Self-test: stop watching now and leave butterflies alone for the cooldown.
        internal void StopWatchFlyForTest()
        {
            WatchFlyAtForTest = null; _watchFly = null; _watchFlyFrame = -9;
            _watchFlyCoolUntil = Time.time + (Motion != null ? Motion.WatchFlyCooldown : 6f);
        }
        public bool WatchingFly => _watchFlyFrame >= Time.frameCount - 1;

        // May it pick this butterfly now? Not while provoked or cooling down, and only one that is shown and close.
        public static bool FlyWatchable(bool enabled, bool provoked, float now, float coolUntil, float scale, float dist, float range)
            => enabled && !provoked && now >= coolUntil && scale > 0.01f && dist <= range;

        public static bool WatchFlyDone(float now, float since, float maxSeconds) => now - since >= maxSeconds;

        // Pose while watching: elevDeg = how high the butterfly is (deg above level), k = 0..1 ease in.
        public static void WatchFlyPose(CreatureMotionProfile M, float elevDeg, float k, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k); k = k * k * (3f - 2f * k);
            float up = Mathf.Clamp(elevDeg * M.WatchFlyLookUpShare, 0f, Mathf.Max(0f, M.WatchFlyLookUpMaxDeg));
            tilt = -up * k;
            float p = M.WatchFlyPerk * k;
            scale = new Vector3(1f - p * 0.5f, 1f + p, 1f - p * 0.5f);
        }

        // Called while it rests at its wander spot, before looking around: true while it watches a butterfly.
        bool StepWatchFly()
        {
            var M = Motion;
            if (M == null || !M.WatchFlyEnabled) { _watchFly = null; return false; }
            float now = Time.time;
            bool was = _watchFlyFrame >= Time.frameCount - 1;
            Vector3 eye = transform.position + Vector3.up * M.WatchFlyEyeHeight;
            Vector3 at;
            if (WatchFlyAtForTest.HasValue)
            {
                at = WatchFlyAtForTest.Value;
                _watchFly = null;
            }
            else
            {
                var bf = Butterflies.Instance;
                if (bf == null) { _watchFly = null; return false; }
                if (was && WatchFlyDone(now, _watchFlySince, M.WatchFlyMaxSeconds)) { _watchFlyCoolUntil = now + M.WatchFlyCooldown; _watchFly = null; return false; }
                Butterflies.Fly pick = null; float best = float.MaxValue;
                foreach (var f in bf.Flies)
                {
                    if (f == null) continue;
                    float d = Vector3.Distance(eye, f.Pos);
                    if (!FlyWatchable(true, Provoked, now, was ? -99f : _watchFlyCoolUntil, f.Scale, d, M.WatchFlyRange)) continue;
                    float score = d * (was && f == _watchFly ? 0.5f : 1f);   // stay on the one it has
                    if (score < best) { best = score; pick = f; }
                }
                if (pick == null)
                {
                    if (was) _watchFlyCoolUntil = now + M.WatchFlyCooldown;
                    _watchFly = null;
                    return false;
                }
                _watchFly = pick;
                at = pick.Pos;
            }
            if (!was) { _watchFlySince = now; WatchFlies++; }
            _watchFlyFrame = Time.frameCount;
            Vector3 to = at - eye;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            float elev = Mathf.Atan2(to.y, Mathf.Max(0.05f, flat.magnitude)) * Mathf.Rad2Deg;
            Face(flat);
            _lookAroundT = -1f;
            WatchFlyPose(M, elev, (now - _watchFlySince) / Mathf.Max(0.01f, M.WatchFlyEaseSeconds), out var scale, out float tilt);
            SetPose(6, Vector3.zero, scale, tilt);
            return true;
        }
    }
}
