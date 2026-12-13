using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_BURNPANIC: set alight (Combat/Burning), an ordinary creature may panic: it dashes away from her in a
    // zigzag, hopping high and fast with a stretch at the top of each hop and leaning into the run, until the fire is
    // out, the panic passes (PanicSeconds) or it falls. One roll each time it is lit; never the boss or an elite; no
    // rolls in the automated runs, where the self-test starts one itself. A charge, slam or volley under way finishes
    // first. Pose source 20. Numbers: CreatureMotionProfile.Panic*.
    public partial class MonsterAI
    {
        float _bpStart = -1f;
        int _bpLightsSeen = -1;
        bool _bpForced;

        public bool Panicking => _bpStart >= 0f && (_body == null || !_body.IsDead);
        public int Panics { get; private set; }
        public int PanicEnds { get; private set; }

        // Pure rules.
        public static bool PanicDue(bool enabled, bool boss, bool elite, float roll, float chance)
            => enabled && !boss && !elite && roll < Mathf.Clamp01(chance);
        // Straight away from her, swung either side by the zigzag at time t.
        public static Vector3 PanicDir(Vector3 away, float t, float zigDeg, float zigHz)
        {
            away.y = 0f;
            if (away.sqrMagnitude < 1e-6f) away = Vector3.forward;
            float a = Mathf.Sin(t * Mathf.Max(0f, zigHz) * Mathf.PI * 2f) * zigDeg;
            return Quaternion.AngleAxis(a, Vector3.up) * away.normalized;
        }
        public static void PanicPose(CreatureMotionProfile M, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            float hop = Mathf.Abs(Mathf.Sin(t * Mathf.Max(0f, M.PanicHopRate) * Mathf.PI));
            float s = M.PanicStretch * hop;
            offset = Vector3.up * M.PanicHopHeight * hop;
            scale = new Vector3(1f - s * 0.5f, 1f + s, 1f - s * 0.5f);
            tilt = M.PanicLeanDeg;
        }

        internal void ForcePanicForTest() { _bpForced = true; BeginPanic(); }
        internal Vector3 PanicMeantForTest;   // sum of the moves the panic asked the controller for (self-test read-out)
        internal bool PanicCcOffForTest;      // a panic step found the controller switched off
        internal void EndPanicForTest() { if (_bpStart >= 0f) EndPanic(); }

        void BeginPanic()
        {
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            _attackStart = -1f;
            _bpStart = Time.time;
            Panics++;
        }

        void EndPanic()
        {
            _bpStart = -1f; _bpForced = false;
            PanicEnds++;
            ResetPose();
        }

        partial void PanicToPond(ref Vector3 dir, float t);

        // Called each frame after StepFlee; true while it runs about in a panic.
        bool StepBurnPanic()
        {
            var M = Motion;
            if (M == null || _target == null || Data == null) return false;
            var burn = GetComponent<Burning>();
            if (_bpStart < 0f)
            {
                if (burn == null || !burn.Lit || burn.Lights == _bpLightsSeen) return false;
                _bpLightsSeen = burn.Lights;
                if (FreezeBusy || _attackStart >= 0f) return false;
                if (!PanicDue(M.PanicEnabled, Heavy || GetComponent<BossPulse>() != null, IsElite, AutoCharge ? Random.value : 1f, M.PanicChance)) return false;
                BeginPanic();
            }
            float t = Time.time - _bpStart;
            bool lit = _bpForced || (burn != null && burn.Lit);
            if (!lit || t >= Mathf.Max(0.1f, M.PanicSeconds)) { EndPanic(); return false; }

            Vector3 away = FleeDir(transform.position, _target.position, transform.forward);
            Vector3 dir = PanicDir(away, t, M.PanicZigDeg, M.PanicZigHz);
            PanicToPond(ref dir, t);   // MonsterAI.PanicPond: a pond close by pulls the run toward the water
            float speedMul = (SlowFactor < 1f && Time.time < SlowUntil) ? SlowFactor : 1f;
            float speed = Data.MoveSpeed * Mathf.Max(0f, M.PanicSpeedMul) * speedMul;
            Face(dir);
            PanicPose(M, t, out var o, out var s, out var tl);
            SetPose(20, o, s, tl);
            _moveVel = Vector3.Lerp(_moveVel, dir * speed, 1f - Mathf.Exp(-Mathf.Max(0.1f, M.MoveSmoothing) * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            else PanicCcOffForTest = true;
            PanicMeantForTest += _moveVel * Time.deltaTime;   // the run it asked for, whatever the ground allowed
            return true;
        }
    }
}
