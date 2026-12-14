using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // HMOTION_GIGGLE: when a creature in front of her does something playful (spins after its tail, or nuzzles a
    // friend: MonsterBounce.AnyPlayStarted) she finds it funny: a beat later her shoulders bounce with a giggle, her
    // chest tips back a touch and her head tilts toward it, then she settles. Not while on guard, down or dodging,
    // not for one behind her or far off, and not again for a while. Bones only. Numbers: HeroineMotionProfile.Giggle*.
    public partial class HeroineMotion
    {
        float _ggT = -1f, _ggLast = -100f, _ggSide = 1f;
        bool _ggHooked;

        public int Giggles { get; private set; }
        public bool Giggling => _ggT >= 0f;
        public float GiggleBounceNow { get; private set; }   // shoulders up (deg)
        public float GiggleTiltNow { get; private set; }     // head tilt (deg, signed toward the creature)

        // ---- pure rules ----
        // Whether a playful creature `dist` m away at `yaw` deg off her facing is worth a giggle at time `now`.
        public static bool GiggleDue(bool enabled, float dist, float range, float yaw, float maxAngle, float guardW, float maxGuard,
            float now, float last, float cooldown)
            => enabled && dist <= Mathf.Max(0f, range) && Mathf.Abs(yaw) <= maxAngle && guardW <= maxGuard
               && now - last >= Mathf.Max(0f, cooldown);
        // How much of the giggle t s in (after the delay `delay`, lasting `dur`): up quickly, settling at the end.
        public static float GiggleEnvelope(float t, float delay, float dur)
        {
            float u = (t - Mathf.Max(0f, delay)) / Mathf.Max(0.05f, dur);
            if (u <= 0f || u >= 1f) return 0f;
            float a = Mathf.Clamp01(u / 0.12f), b = Mathf.Clamp01((1f - u) / 0.35f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
        }
        // The bounce share t s in at `hz` bounces per s.
        public static float GiggleBounce(float t, float hz) => Mathf.Abs(Mathf.Sin(Mathf.Max(0f, t) * Mathf.Max(0.1f, hz) * Mathf.PI));

        void OnPlayStarted(MonsterBounce who)
        {
            if (this == null) { MonsterBounce.AnyPlayStarted -= OnPlayStarted; return; }
            if (who != null) TryGiggle(who.transform.position);
        }

        bool TryGiggle(Vector3 at)
        {
            var P = Profile;
            if (P == null || _root == null || _ggT >= 0f || (_body != null && _body.IsDead) || (_ctl != null && _ctl.IsDodging)) return false;
            Vector3 d = at - _root.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return false;
            float yaw = Vector3.SignedAngle(Fwd, d, Vector3.up);
            if (!GiggleDue(P.GiggleEnabled, d.magnitude, P.GiggleRange, yaw, P.GiggleMaxAngle, _guardW, P.GiggleMaxGuard, Time.time, _ggLast, P.GiggleCooldown)) return false;
            _ggSide = yaw >= 0f ? 1f : -1f;
            _ggT = 0f; _ggLast = Time.time;
            Giggles++;
            return true;
        }

        partial void StepGiggle(float dt)
        {
            if (!_ggHooked) { MonsterBounce.AnyPlayStarted -= OnPlayStarted; MonsterBounce.AnyPlayStarted += OnPlayStarted; _ggHooked = true; }
            GiggleBounceNow = 0f; GiggleTiltNow = 0f;
            if (_ggT < 0f) return;
            var P = Profile;
            if ((_body != null && _body.IsDead) || (_ctl != null && _ctl.IsDodging) || _guardW > P.GiggleMaxGuard) { _ggT = -1f; return; }
            _ggT += dt;
            float delay = Mathf.Max(0f, P.GiggleDelay), dur = Mathf.Max(0.05f, P.GiggleSeconds);
            if (_ggT >= delay + dur) { _ggT = -1f; return; }
            float e = GiggleEnvelope(_ggT, delay, dur);
            if (e <= 0f) return;
            float b = GiggleBounce(_ggT - delay, P.GiggleHz) * e;
            GiggleBounceNow = P.GiggleShoulderDeg * b;
            GiggleTiltNow = _ggSide * P.GiggleHeadTiltDeg * e;
            Vector3 up = Vector3.up, right = Right, fwd = Fwd;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(-P.GiggleChestDeg * (0.5f * e + 0.5f * b), right) * chest.rotation;   // tips back
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-GiggleTiltNow, fwd) * _head.rotation;   // ear toward it
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(GiggleBounceNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(GiggleBounceNow, Vector3.Cross(right, up)) * _rClav.rotation;
        }

        internal bool GiggleAtForTest(Vector3 at) => TryGiggle(at);
        internal Vector3 GiggleFrontForTest(float dist) => _root != null ? _root.position + Fwd * dist : transform.position;
        internal Vector3 GiggleBehindForTest(float dist) => _root != null ? _root.position - Fwd * dist : transform.position;
        internal void GiggleClearForTest() { _ggT = -1f; _ggLast = -100f; GiggleBounceNow = 0f; GiggleTiltNow = 0f; }
    }
}
