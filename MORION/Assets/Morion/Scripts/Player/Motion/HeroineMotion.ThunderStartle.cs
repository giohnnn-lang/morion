using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // A near thunderclap (LookDirector.Thunder's rumble) makes her give a little start (the Startle pose, with its
    // guard and cooldown), and with no monster to watch she then glances up at the sky to one side for a moment.
    // A hidden probe carries the sky point so the normal gaze code can track it. Numbers:
    // HeroineMotionProfile.ThunderStartle.
    public partial class HeroineMotion
    {
        Transform _skyProbe;
        bool _thunderPending;
        float _thunderNear, _thunderAt = -99f, _skyYaw;

        public int ThunderStartles { get; private set; }
        public int SkyLooks { get; private set; }
        public bool WatchingSky => _skyProbe != null && _lookTarget != null && _lookTarget == _skyProbe;
        public Vector3 SkyProbePos => _skyProbe != null ? _skyProbe.position : Vector3.zero;

        // Is the sky worth a look this long (s) after a clap? After the delay, for ThunderLookSeconds.
        public static bool SkyLookable(bool enabled, float near, float minNear, float age, float delay, float seconds)
            => enabled && near >= minNear && age >= delay && age <= delay + seconds;

        partial void EnableThunderStartle() { LookDirector.Rumbled -= OnRumble; LookDirector.Rumbled += OnRumble; }
        partial void DisableThunderStartle() { LookDirector.Rumbled -= OnRumble; }

        void OnRumble(float nearness)
        {
            _thunderPending = true;
            _thunderNear = Mathf.Clamp01(nearness);
            _thunderAt = Time.time;
            _skyYaw = (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.4f, 1f);
        }

        // Before the startle: a new clap near enough starts it (same rules as a monster noticing her, minus range).
        partial void StepThunderStartle(float dt)
        {
            if (!_thunderPending) return;
            _thunderPending = false;
            var P = Profile;
            if (!P.ThunderStartleEnabled || _thunderNear < P.ThunderStartleMinNear || _startleT >= 0f) return;
            if (!StartleDue(P.StartleEnabled, 0f, 1f, _guardW, P.StartleMaxGuard, Time.time - _lastStartle, P.StartleCooldown)) return;
            _startleT = 0f; _lastStartle = Time.time; Startles++;
            ThunderStartles++;
        }

        void TrySky(Vector3 eye, ref Transform best, ref Vector3 off, ref float bestScore)
        {
            var P = Profile;
            if (!SkyLookable(P.ThunderStartleEnabled, _thunderNear, P.ThunderLookMinNear, Time.time - _thunderAt, P.ThunderLookDelay, P.ThunderLookSeconds)) return;
            Vector3 dir = Quaternion.AngleAxis(_skyYaw * P.ThunderLookYaw, Vector3.up) * Fwd;
            Vector3 p = eye + dir * Mathf.Max(1f, P.ThunderLookDistance) + Vector3.up * P.ThunderLookLift;
            if (!Aim(eye, p, out _, out _)) return;
            if (_skyProbe == null)
            {
                var go = new GameObject("HeroineLookSkyProbe") { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
                _skyProbe = go.transform;
                _skyProbe.SetParent(transform, false);   // goes away with her
            }
            bool fresh = !WatchingSky;
            _skyProbe.position = p;
            if (fresh) SkyLooks++;
            best = _skyProbe; off = Vector3.zero; bestScore = 0f;
        }

        internal void ThunderNoteForTest(float nearness) => OnRumble(nearness);
        internal void StartleCooldownClearForTest() { _lastStartle = -99f; _startleT = -1f; }
        internal void SkyClearForTest() { _thunderAt = -99f; _thunderPending = false; if (WatchingSky) _lookTarget = null; }
    }
}
