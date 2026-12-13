using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_VOLLEYPIN: the multi-shot's arrows each knock a creature, but three of them in quick order pin it: it
    // rears back facing where they came from, pushed back a touch, squashed and trembling, unable to move or bite for
    // a moment, with a pale ring at its feet; the tremble and lean ease out as it shakes free. Not heavies or a boss.
    // It changes a fight, so the pin runs in play (MonsterAI.AutoRuns) or when a test asks; arrows are counted
    // either way. Numbers: CreatureMotionProfile.VolleyPin*.
    public partial class MonsterAI
    {
        int _vpCount; float _vpFirst = -99f, _vpStart = -1f; Vector3 _vpDir;
        bool _vpCountered;
        // COMBAT_PINCOUNTER: the first blow on a pinned creature is a counter (Combatant.Counter), like on a dizzy one.
        public bool PinExposed => Pinned && !_vpCountered && Motion != null && Motion.VolleyPinCounter;
        void PinCountered() { _vpCountered = true; PinCounters++; }
        public int PinCounters { get; private set; }
        public int VolleyPins { get; private set; }
        public bool Pinned => _vpStart >= 0f && (_body == null || !_body.IsDead);
        public int VolleyCount => _vpCount;
        public float PinLeft01 => Pinned && Motion != null ? Mathf.Clamp01(1f - (Time.time - _vpStart) / Mathf.Max(0.05f, Motion.VolleyPinSeconds)) : 0f;

        internal static bool VolleyPinLiveForTest;
        static bool VolleyPinLive => AutoRuns || VolleyPinLiveForTest;

        // Rule: pinned once enough arrows landed in the window.
        public static bool PinDue(bool enabled, int hits, int need, bool sturdy) => enabled && !sturdy && hits >= Mathf.Max(1, need);

        // Pose at k = 0..1 of the pin, at time `now`.
        public static void PinPose(CreatureMotionProfile M, float k, float now, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            float w = 1f - Mathf.Clamp01(k); w *= w;
            float shake = Mathf.Sin(now * Mathf.PI * 2f * Mathf.Max(0f, M.VolleyPinShakeHz)) * M.VolleyPinShake * w;
            offset = new Vector3(shake, 0f, -M.VolleyPinPush * w);
            float sq = M.VolleyPinSquash * w;
            scale = new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f);
            tilt = -M.VolleyPinTilt * w;
        }

        // An arrow of the multi-shot struck it, flying along `dir`. True when this arrow pins it.
        internal bool VolleyHit(Vector3 dir)
        {
            var M = Motion;
            if (M == null || !M.VolleyPinEnabled || _body == null || _body.IsDead) return false;
            float now = Time.time;
            if (now - _vpFirst > Mathf.Max(0.05f, M.VolleyPinWindow)) { _vpCount = 0; _vpFirst = now; }
            _vpCount++;
            bool sturdy = Heavy || GetComponent<BossPulse>() != null;
            if (!PinDue(true, _vpCount, M.VolleyPinHits, sturdy) || Pinned || !VolleyPinLive) return false;
            if (FrozenNow || Launching || KnockedDown) return false;
            _vpCount = 0;
            StartPin(dir);
            return true;
        }

        void StartPin(Vector3 dir)
        {
            var M = Motion;
            dir.y = 0f;
            _vpDir = dir.sqrMagnitude > 1e-4f ? dir.normalized : -transform.forward;
            _vpStart = Time.time; _vpCountered = false;
            _attackStart = -1f;
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            VolleyPins++;
            try { if (M.VolleyPinRing > 0f) CombatFx.Ring(transform.position, M.VolleyPinColor, M.VolleyPinRing); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // Called each frame after StepDazzle; true while it is pinned.
        bool StepPinned()
        {
            if (_vpStart < 0f) return false;
            var M = Motion;
            float len = Mathf.Max(0.05f, M.VolleyPinSeconds);
            float t = Time.time - _vpStart;
            if (!M.VolleyPinEnabled || t >= len || Heavy) { _vpStart = -1f; ResetPose(); return false; }
            Face(-_vpDir);   // facing where the arrows came from
            PinPose(M, t / len, Time.time, out var o, out var s, out var tl);
            SetPose(26, o, s, tl);
            _moveVel = Vector3.zero;
            return true;
        }

        internal void VolleyClearForTest() { _vpStart = -1f; _vpCount = 0; _vpFirst = -99f; }
    }
}
