using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The boss's second wind: brought down to EnrageHpShare health it stops whatever it was about to do and roars:
    // it rears up and back, then shudders, while a shockwave ring runs out across the ground, the camera shakes and
    // a word flashes over it. From then on, for the rest of that life, it is enraged: it moves faster, bites and
    // slams more often, and red steam rises off it. Only the boss; once per life (a respawn starts calm). A charge or
    // slam under way finishes first. Pose source 12. Numbers: CreatureMotionProfile.Enrage.
    public partial class MonsterAI
    {
        int _enrageLife = -1;
        float _roarStart = -99f, _steamT;

        public bool Enraged { get; private set; }
        public int Enrages { get; private set; }
        public bool Roaring => _roarStart >= 0f && Motion != null && Time.time - _roarStart < Mathf.Max(0.1f, Motion.EnrageRoarSeconds)
                               && (_body == null || !_body.IsDead);
        public float EnrageSpeed => Enraged && Motion != null ? Mathf.Max(0.1f, Motion.EnrageSpeedMul) : 1f;
        public float EnrageAttackCd => Enraged && Motion != null ? Mathf.Max(0.1f, Motion.EnrageAttackCdMul) : 1f;
        public float EnrageSlamCd => Enraged && Motion != null ? Mathf.Max(0.1f, Motion.EnrageSlamCdMul) : 1f;

        public static bool EnrageDue(CreatureMotionProfile M, bool boss, bool already, float hpShare)
            => M != null && M.EnrageEnabled && boss && !already && hpShare > 0f && hpShare <= M.EnrageHpShare;

        // Roar pose at k = 0..1: rear up and back (to 0.4), shudder (to 1), rest at both ends.
        public static void RoarPose(CreatureMotionProfile M, float k, float time, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k);
            float rear = k < 0.4f ? Mathf.Sin(k / 0.4f * Mathf.PI * 0.5f) : Mathf.Clamp01(1f - (k - 0.4f) / 0.6f);
            float shud = k >= 0.4f ? Mathf.Sin(time * M.EnrageShudderRate * Mathf.PI * 2f) * M.EnrageShudder * (1f - (k - 0.4f) / 0.6f) : 0f;
            float y = M.EnrageRear * rear + shud;
            offset = Vector3.zero;
            scale = new Vector3(1f - y * 0.5f, 1f + y, 1f - y * 0.5f);
            tilt = -M.EnrageRearTilt * rear;
        }

        void BeginEnrage()
        {
            var M = Motion;
            Enraged = true; Enrages++;
            _roarStart = Time.time;
            _attackStart = -1f; _moveVel = Vector3.zero;
            var hf = HitFeedback.Instance;
            if (hf != null) { hf.ShakeCamera(M.EnrageShake); hf.Burst(transform.position + Vector3.up * 1.5f, 24, M.EnrageColor); }
            CombatFx.Ring(transform.position, M.EnrageColor, M.EnrageRing * 0.5f);
            CombatFx.Ring(transform.position, M.EnrageColor, M.EnrageRing);
            if (!string.IsNullOrEmpty(M.EnrageText))
                DamageNumber.Show(transform.position + Vector3.up * 2.6f, M.EnrageText, DamageNumber.NumberKind.Crit);
            Object.FindAnyObjectByType<Morion.GameLoop>()?.Log($"{ShownName} {M.EnrageText}");
            try { RageCheerAround(transform.position, this); }   // MMOTION_RAGECHEER: the small ones round it get fired up
            catch (System.Exception e) { Debug.LogException(e); }
            RaiseRoared(transform.position, Mathf.Max(0.1f, M.EnrageRoarSeconds), false);   // HMOTION_ROARBRACE: she braces against the roar
        }

        internal void ForceEnrageForTest() { _enrageLife = Respawns; BeginEnrage(); }
        internal void CalmForTest() { Enraged = false; _roarStart = -99f; }

        // Called each frame after StepSidestep; true while it roars.
        bool StepEnrage()
        {
            var M = Motion;
            if (M == null || _body == null || Data == null) return false;
            if (_enrageLife != Respawns) { _enrageLife = Respawns; Enraged = false; _roarStart = -99f; }
            if (_attackStart < 0f && ChargeNow == ChargePhase.None && SlamNow == SlamPhase.None && _body.MaxHP > 0f
                && EnrageDue(M, Data.XPReward >= 100 || GetComponent<BossPulse>() != null, Enraged, _body.HP / _body.MaxHP))
                BeginEnrage();
            if (Enraged && M.EnrageSteamEvery > 0f)
            {
                _steamT -= Time.deltaTime;
                if (_steamT <= 0f)
                {
                    _steamT = M.EnrageSteamEvery;
                    var hf = HitFeedback.Instance;
                    if (hf != null) hf.Burst(transform.position + Vector3.up * (1.2f + Random.value * 0.6f), 2, M.EnrageColor);
                }
            }
            if (!Roaring) { if (_roarStart >= 0f) _roarStart = -99f; return false; }
            float k = (Time.time - _roarStart) / Mathf.Max(0.1f, M.EnrageRoarSeconds);
            RoarPose(M, k, Time.time, out var o, out var s, out var t);
            SetPose(12, o, s, t);
            if (_target != null) { Vector3 to = _target.position - transform.position; to.y = 0f; Face(to); }
            _moveVel = Vector3.Lerp(_moveVel, Vector3.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            return true;
        }
    }
}
