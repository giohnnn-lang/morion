using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_ULTKNOCKDOWN: a creature the ultimate's bloom hits and leaves alive is knocked flat. It turns to face
    // the blast and falls over backwards, lands with a thump and a puff of dust, lies there dazed with its legs kicking
    // (dizzy stars circling it), then scrambles up with a little hop and carries on. Not the boss, not while charging,
    // slamming, lobbing, frozen or already in the air. Pose source 21. Numbers: CreatureMotionProfile.Knock*.
    public partial class MonsterAI
    {
        float _kdStart = -1f, _kdReadyAt = -99f;
        bool _kdLanded;
        Vector3 _kdFace;

        public bool KnockedDown => _kdStart >= 0f && (_body == null || !_body.IsDead);
        public bool KnockLying => KnockedDown && Motion != null && Time.time - _kdStart >= Mathf.Max(0.01f, Motion.KnockFallSeconds)
                                  && Time.time - _kdStart < Mathf.Max(0.01f, Motion.KnockFallSeconds) + Mathf.Max(0f, Motion.KnockLieSeconds);
        public int Knockdowns { get; private set; }
        public int KnockdownsDone { get; private set; }
        public int LastKnockDust { get; private set; }

        // ---- pure rules -------------------------------------------------------------------------------------------
        public static float KnockSeconds(CreatureMotionProfile M)
            => Mathf.Max(0.01f, M.KnockFallSeconds) + Mathf.Max(0f, M.KnockLieSeconds) + Mathf.Max(0.01f, M.KnockRiseSeconds);

        public static void KnockPose(CreatureMotionProfile M, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null || t < 0f) return;
            float fall = Mathf.Max(0.01f, M.KnockFallSeconds), lie = Mathf.Max(0f, M.KnockLieSeconds), rise = Mathf.Max(0.01f, M.KnockRiseSeconds);
            float deg = Mathf.Clamp(M.KnockFallDeg, 0f, 120f), drop = Mathf.Max(0f, M.KnockDrop);
            if (t < fall)
            {
                float k = t / fall, e = k * k;   // gathers speed as it goes over
                tilt = -deg * e; offset = new Vector3(0f, -drop * e, 0f);
                return;
            }
            if (t < fall + lie)
            {
                float u = lie > 0f ? (t - fall) / lie : 1f;
                float thump = Mathf.Clamp01(1f - u * 4f), sq = Mathf.Clamp(M.KnockLandSquash, 0f, 0.6f) * thump * thump;
                float kick = Mathf.Sin((t - fall) * M.KnockKickHz * Mathf.PI * 2f) * M.KnockKickDeg * (1f - u);
                tilt = -deg + kick; offset = new Vector3(0f, -drop, 0f);
                scale = new Vector3(1f + sq * 0.6f, 1f - sq, 1f + sq * 0.6f);
                return;
            }
            if (t < fall + lie + rise)
            {
                float r = (t - fall - lie) / rise, e = EaseOut(r), arc = Mathf.Sin(r * Mathf.PI);
                tilt = Mathf.Lerp(-deg, 0f, e);
                offset = new Vector3(0f, -drop * (1f - e) + arc * Mathf.Max(0f, M.KnockRiseHop), 0f);
                scale = new Vector3(1f - arc * 0.04f, 1f + arc * 0.08f, 1f - arc * 0.04f);
            }
        }

        // ---- running ----------------------------------------------------------------------------------------------
        // The ultimate's bloom reached it and it lived (UltimateStrike). True when it went down.
        public bool TryKnockdown(Vector3 from)
        {
            var M = Motion;
            if (M == null || !M.KnockdownEnabled || _body == null || _body.IsDead || Vanished) return false;
            if (Heavy || FreezeBusy || FrozenNow || Launching || KnockedDown || Time.time < _kdReadyAt) return false;
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            _attackStart = -1f; _moveVel = Vector3.zero;
            _kdFace = from - transform.position; _kdFace.y = 0f;
            _kdStart = Time.time; _kdLanded = false;
            Knockdowns++;
            return true;
        }

        // Called early each frame; true while it is down (Update stops there).
        bool StepKnockdown()
        {
            if (_kdStart < 0f) return false;
            var M = Motion;
            float t = Time.time - _kdStart;
            _moveVel = Vector3.zero;
            if (t >= KnockSeconds(M)) { EndKnockdown(); return false; }
            if (_kdFace.sqrMagnitude > 1e-4f) Face(_kdFace);   // its back to the blast, so it falls away from it
            if (!_kdLanded && t >= Mathf.Max(0.01f, M.KnockFallSeconds))
            {
                _kdLanded = true;
                LastKnockDust = Mathf.Max(0, M.KnockDust);
                var hf = HitFeedback.Instance;
                if (hf != null && LastKnockDust > 0) hf.Burst(transform.position + Vector3.up * 0.1f, LastKnockDust, new Color(0.78f, 0.7f, 0.56f));
                if (M.KnockStars) DizzyStars.Show(this);
            }
            KnockPose(M, t, out var o, out var s, out var tl);
            SetPose(21, o, s, tl);
            return true;
        }

        void EndKnockdown()
        {
            _kdStart = -1f;
            _kdReadyAt = Time.time + Mathf.Max(0f, Motion != null ? Motion.KnockCooldown : 0f);
            _staggerUntil = -1f;   // lying there was its reaction to the blow
            KnockdownsDone++;
            ResetPose();
        }

        internal void ClearKnockdownForTest() { _kdStart = -1f; _kdReadyAt = -99f; }
    }
}
