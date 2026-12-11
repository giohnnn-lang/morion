using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // With no monster or drop to watch, her head and eyes follow a butterfly fluttering near her for a couple of
    // seconds, then she looks away for a while. A hidden probe follows the chosen butterfly so the normal gaze code
    // can track it. Numbers: HeroineMotionProfile.LookFly.
    public partial class HeroineMotion
    {
        Transform _flyProbe;
        Butterflies.Fly _flyWatched;
        float _flySince = -99f, _flyCoolUntil = -99f;

        public int FlyLooks { get; private set; }
        public bool WatchingFly => _flyWatched != null && _lookTarget != null && _lookTarget == _flyProbe;
        public Vector3 FlyProbePos => _flyProbe != null ? _flyProbe.position : Vector3.zero;

        // May she pick a butterfly now? Not while cooling down, and only one that is shown and close enough.
        public static bool FlyLookable(bool enabled, float now, float coolUntil, float scale, float dist, float range)
            => enabled && now >= coolUntil && scale > 0.01f && dist <= range;

        // Has she followed the current one long enough? Then she looks away for the cooldown.
        public static bool FlyLookDone(float now, float since, float maxSeconds) => now - since >= maxSeconds;

        void TryFly(Vector3 eye, ref Transform best, ref Vector3 off, ref float bestScore)
        {
            var P = Profile;
            var bf = Butterflies.Instance;
            bool was = WatchingFly;
            if (!P.LookFlyEnabled || bf == null) { _flyWatched = null; return; }
            float now = Time.time;
            if (was && FlyLookDone(now, _flySince, P.LookFlyMaxSeconds)) { _flyCoolUntil = now + P.LookFlyCooldown; _flyWatched = null; return; }
            Butterflies.Fly pick = null; float pickScore = float.MaxValue;
            foreach (var f in bf.Flies)
            {
                if (f == null) continue;
                float dist = Vector3.Distance(eye, f.Pos);
                if (!FlyLookable(true, now, was ? -99f : _flyCoolUntil, f.Scale, dist, P.LookFlyRange) || !Aim(eye, f.Pos, out float y, out _)) continue;
                float score = dist * (1f + Mathf.Abs(y) / 90f) * (f == _flyWatched ? 0.5f : 1f);   // stay on the one she has
                if (score < pickScore) { pickScore = score; pick = f; }
            }
            if (pick == null) { _flyWatched = null; return; }
            if (!was || pick != _flyWatched) { _flySince = now; FlyLooks++; }
            WatchFly(pick);
            best = _flyProbe; off = Vector3.zero; bestScore = pickScore;
        }

        void WatchFly(Butterflies.Fly f)
        {
            if (_flyProbe == null)
            {
                var go = new GameObject("HeroineLookFlyProbe") { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
                _flyProbe = go.transform;
            }
            _flyWatched = f;
            _flyProbe.position = f.Pos;
        }

        // Each frame before the gaze: keep the probe on the butterfly; drop it if the butterfly is gone or hidden.
        partial void StepLookFly(float dt)
        {
            if (_flyProbe == null || _flyWatched == null) return;
            var bf = Butterflies.Instance;
            bool alive = bf != null && _flyWatched.Scale > 0.01f;
            if (alive) { alive = false; foreach (var f in bf.Flies) if (f == _flyWatched) { alive = true; break; } }
            if (!alive) { _flyWatched = null; if (_lookTarget == _flyProbe) _lookTarget = null; return; }
            _flyProbe.position = _flyWatched.Pos;
        }

        // Self-test: start following the nearest shown butterfly now, wherever it is.
        public bool WatchFlyForTest()
        {
            var bf = Butterflies.Instance;
            if (bf == null) return false;
            Butterflies.Fly pick = null; float d = float.MaxValue;
            foreach (var f in bf.Flies)
                if (f != null && f.Scale > 0.01f && Vector3.Distance(_root.position, f.Pos) < d) { d = Vector3.Distance(_root.position, f.Pos); pick = f; }
            if (pick == null) return false;
            WatchFly(pick);
            return true;
        }
        public Vector3 WatchedFlyPos => _flyWatched != null ? _flyWatched.Pos : Vector3.zero;
        public Butterflies.Fly WatchedFly => _flyWatched;

        void OnDestroy() { if (_flyProbe != null) Destroy(_flyProbe.gameObject); }
    }
}
