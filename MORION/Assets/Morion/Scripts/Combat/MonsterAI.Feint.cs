using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_FEINT: a fox in reach, its bite ready, may (FeintChance, once per FeintCooldown) feint: it winds up
    // exactly like a bite (same pose, and its telegraph, rim and tremble read it as a wind-up), twitches forward
    // without biting, hops back FeintBackDist rearing up, and bites for real FeintFollowSeconds later. A dodge thrown
    // at the feint is spent when the real bite comes. Hit meanwhile, or another life, ends it. Pose source 17. Never
    // in the automated runs. Numbers: CreatureMotionProfile.Feint.
    public partial class MonsterAI
    {
        float _feStart = -1f, _feCd;
        int _feLife = -1;
        public bool Feinting => _feStart >= 0f && (_body == null || !_body.IsDead);
        public int Feints { get; private set; }
        public int FeintsDone { get; private set; }
        bool FeintWindingUp => Feinting && Time.time - _feStart < Windup;
        float FeintWindupProgress => FeintWindingUp ? Mathf.Clamp01((Time.time - _feStart) / Windup) : 0f;

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool FeintSpeciesOf(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.FeintSpecies)) return false;
            foreach (var s in M.FeintSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool FeintRoll(CreatureMotionProfile M, bool species, bool boss, float cooldownLeft, float roll)
            => M != null && M.FeintEnabled && species && !boss && cooldownLeft <= 0f && roll < Mathf.Clamp01(M.FeintChance);

        public static float FeintSeconds(CreatureMotionProfile M)
            => Mathf.Max(0.01f, M.AttackWindup) + Mathf.Max(0.01f, M.FeintJabSeconds) + Mathf.Max(0.01f, M.FeintBackSeconds);

        // Speed back (m/s) at k = 0..1 through the hop back: a bell, so the distance covered is FeintBackDist.
        public static float FeintBackSpeed(CreatureMotionProfile M, float k)
        {
            if (k < 0f || k > 1f) return 0f;
            float secs = Mathf.Max(0.01f, M.FeintBackSeconds);
            return Mathf.Max(0f, M.FeintBackDist) / secs * 0.5f * Mathf.PI * Mathf.Sin(k * Mathf.PI);
        }

        public static void FeintPose(CreatureMotionProfile M, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null || t < 0f) return;
            float wind = Mathf.Max(0.01f, M.AttackWindup), jab = Mathf.Max(0.01f, M.FeintJabSeconds), back = Mathf.Max(0.01f, M.FeintBackSeconds);
            if (t < wind) { AttackPose(M, t, out offset, out scale, out tilt); return; }
            AttackPose(M, wind * 0.9999f, out var co, out var cs, out var ct);   // where the wind-up left it: crouched
            Vector3 jo = new Vector3(0f, 0f, Mathf.Max(0f, M.FeintJabDist));
            Vector3 js = new Vector3(0.94f, 1.04f, 1.1f);
            float jt = Mathf.Max(0f, M.FeintJabDeg);
            if (t < wind + jab)
            {
                float r = EaseOut(Mathf.Clamp01((t - wind) / jab));
                offset = Vector3.Lerp(co, jo, r); scale = Vector3.Lerp(cs, js, r); tilt = Mathf.Lerp(ct, jt, r);
                return;
            }
            if (t < wind + jab + back)
            {
                float k = Mathf.Clamp01((t - wind - jab) / back), e = EaseOut(k), arc = Mathf.Sin(k * Mathf.PI);
                offset = Vector3.Lerp(jo, Vector3.zero, e) + Vector3.up * arc * Mathf.Max(0f, M.FeintBackHop);
                scale = Vector3.Lerp(js, Vector3.one, e);
                tilt = Mathf.Lerp(jt, 0f, e) - arc * Mathf.Max(0f, M.FeintBackDeg);
            }
        }

        // ---- running ------------------------------------------------------------------------------------------
        public bool ForceFeintForTest()
        {
            if (_target == null || _body == null || _body.IsDead) return false;
            BeginFeint();
            return true;
        }

        void BeginFeint()
        {
            Feints++;
            _attackStart = -1f; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero;
            _feLife = Respawns; _feStart = Time.time;
        }

        void EndFeint(bool done)
        {
            _feStart = -1f;
            _feCd = Motion.FeintCooldown;
            if (done) { FeintsDone++; _attackCd = Mathf.Max(0f, Motion.FeintFollowSeconds); }
            ResetPose();
        }

        // Called each frame before the chase; true while it is feinting.
        bool StepFeint()
        {
            var M = Motion;
            if (M == null || Data == null || _target == null) return false;
            if (!Feinting)
            {
                _feCd -= Time.deltaTime;
                if (!AutoCharge || _attackCd > 0f || _attackStart >= 0f || ChargeNow != ChargePhase.None || SlamNow != SlamPhase.None) return false;
                Vector3 d0 = _target.position - transform.position; d0.y = 0f;
                if (d0.magnitude > Data.AttackRange) return false;
                bool boss = GetComponent<BossPulse>() != null || Data.XPReward >= 100;
                bool rolled = FeintRoll(M, FeintSpeciesOf(M, Data.Id), boss, _feCd, Random.value);
                if (!rolled) { _feCd = Mathf.Max(_feCd, M.AttackCooldown); return false; }   // one roll per ready bite
                BeginFeint();
            }
            float t = Time.time - _feStart;
            if (_feLife != Respawns || _staggerUntil > _feStart) { EndFeint(false); return false; }
            float wind = Windup, jab = Mathf.Max(0.01f, M.FeintJabSeconds), back = Mathf.Max(0.01f, M.FeintBackSeconds);
            if (t >= wind + jab + back) { EndFeint(true); return false; }

            Vector3 to = _target.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 1e-4f) Face(to);
            FeintPose(M, t, out var o, out var s, out var tl);
            SetPose(17, o, s, tl);
            if (t >= wind + jab && _cc != null && _cc.enabled && to.sqrMagnitude > 1e-4f)
            {
                float k = (t - wind - jab) / back;
                _cc.Move(-to.normalized * FeintBackSpeed(M, k) * Time.deltaTime);
            }
            return true;
        }
    }
}
