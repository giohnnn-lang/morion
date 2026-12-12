using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // With no monster or drop to watch, a flock of ground birds (Systems.GroundBirds) bursting up near her draws
    // her eyes a beat later: she follows the middle of the flock as it rises and flies off, then lets it go. A
    // hidden probe (a child of hers) carries the point so the normal gaze code can track it.
    // Numbers: HeroineMotionProfile.LookBirds.
    public partial class HeroineMotion
    {
        Transform _birdsProbe;
        GroundBirds.Flock _birdsSeen;

        public int BirdLooks { get; private set; }
        public bool WatchingBirds => _birdsProbe != null && _lookTarget != null && _lookTarget == _birdsProbe;
        public Vector3 BirdsProbePos => _birdsProbe != null ? _birdsProbe.position : Vector3.zero;

        // Is a flock that burst up this long ago (s) worth a look? After the reaction delay, for LookBirdsSeconds,
        // and close enough.
        public static bool BirdsLookable(bool enabled, float age, float delay, float seconds, float dist, float range)
            => enabled && age >= delay && age <= delay + seconds && dist <= range;

        void TryBirds(Vector3 eye, ref Transform best, ref Vector3 off, ref float bestScore)
        {
            var P = Profile;
            var gb = GroundBirds.Instance;
            if (!P.LookBirdsEnabled || gb == null || gb.LastScattered == null) return;
            Vector3 c = GroundBirds.FlockCenter(gb.LastScattered, out bool any);
            if (!any) return;
            Vector3 p = c + Vector3.up * P.LookBirdsLift;
            float dist = Vector3.Distance(eye, p);
            if (!BirdsLookable(true, Time.time - gb.LastScatterTime, P.LookBirdsDelay, P.LookBirdsSeconds, dist, P.LookBirdsRange)) return;
            if (!Aim(eye, p, out float y, out _)) return;
            if (_birdsProbe == null)
            {
                var go = new GameObject("HeroineLookBirdsProbe") { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
                _birdsProbe = go.transform;
                _birdsProbe.SetParent(transform, false);   // goes away with her
            }
            _birdsProbe.position = p;
            if (_birdsSeen != gb.LastScattered) { _birdsSeen = gb.LastScattered; BirdLooks++; }
            best = _birdsProbe; off = Vector3.zero; bestScore = dist * (1f + Mathf.Abs(y) / 90f);
        }

        // Each frame before the gaze: keep the probe on the flock while she watches it.
        partial void StepLookBirds(float dt)
        {
            if (!WatchingBirds) return;
            var gb = GroundBirds.Instance;
            Vector3 c = GroundBirds.FlockCenter(gb != null ? gb.LastScattered : null, out bool any);
            if (!any) { _lookTarget = null; return; }
            _birdsProbe.position = c + Vector3.up * Profile.LookBirdsLift;
        }
    }
}
