using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // With no monster or drop to watch, a fish leaping in the pond near her (Systems.PondFish) draws her eyes a
    // beat after the splash: she follows the fish along its arc and keeps looking where it fell back in for a
    // moment, then her eyes go back to whatever else there is. A hidden probe (a child of hers) carries the point
    // so the normal gaze code can track it. Numbers: HeroineMotionProfile.LookSplash.
    public partial class HeroineMotion
    {
        // Self-test: monsters do not draw her eyes while set (so a look test can be judged near them).
        internal bool LookIgnoreMonstersForTest;

        Transform _splashProbe;
        int _splashSeen = -1;

        public int SplashLooks { get; private set; }
        public bool WatchingSplash => _splashProbe != null && _lookTarget != null && _lookTarget == _splashProbe;
        public Vector3 SplashProbePos => _splashProbe != null ? _splashProbe.position : Vector3.zero;

        // Is a splash this old (s) worth a look? After the reaction delay, for LookSplashSeconds, and close enough.
        public static bool SplashLookable(bool enabled, float age, float delay, float seconds, float dist, float range)
            => enabled && age >= delay && age <= delay + seconds && dist <= range;

        // Where to look: the fish while it is in the air, else where the last splash was.
        static Vector3 SplashPoint(PondFish pf, float lift) => (pf.Leaping ? pf.Pos : pf.LastSplashAt) + Vector3.up * lift;

        void TrySplash(Vector3 eye, ref Transform best, ref Vector3 off, ref float bestScore)
        {
            var P = Profile;
            var pf = PondFish.Instance;
            if (!P.LookSplashEnabled || pf == null) return;
            Vector3 p = SplashPoint(pf, P.LookSplashLift);
            float dist = Vector3.Distance(eye, p);
            if (!SplashLookable(true, Time.time - pf.LastSplashTime, P.LookSplashDelay, P.LookSplashSeconds, dist, P.LookSplashRange)) return;
            if (!Aim(eye, p, out float y, out _)) return;
            if (_splashProbe == null)
            {
                var go = new GameObject("HeroineLookSplashProbe") { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
                _splashProbe = go.transform;
                _splashProbe.SetParent(transform, false);   // goes away with her
            }
            _splashProbe.position = p;
            if (_splashSeen != pf.Splashes) { _splashSeen = pf.Splashes; SplashLooks++; }
            best = _splashProbe; off = Vector3.zero; bestScore = dist * (1f + Mathf.Abs(y) / 90f);
        }

        // Each frame before the gaze: keep the probe on the fish (or its splash) while she watches it.
        partial void StepLookSplash(float dt)
        {
            if (!WatchingSplash) return;
            var pf = PondFish.Instance;
            if (pf == null) { _lookTarget = null; return; }
            _splashProbe.position = SplashPoint(pf, Profile.LookSplashLift);
        }
    }
}
