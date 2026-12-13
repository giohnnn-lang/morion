using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Flanking. When a fox (FlankSpecies) comes within FlankMinRange..FlankMaxRange of her it may, once per approach,
    // not run straight in but trot round her in a quick arc, the shorter way, holding about FlankRadius from her, to
    // come at her from behind. Once it is behind her (within FlankBehindDeg of her back) its bite is ready at once
    // and the usual chase takes over; it also gives up after FlankSeconds or when it is hit. Runs low and eager with
    // a trot bob (pose source 16). Never in the automated runs. Numbers: CreatureMotionProfile.Flank.
    public partial class MonsterAI
    {
        float _flStart = -1f, _flCd, _flSide = 1f;
        bool _flRolled;
        int _flLife = -1;
        public bool Flanking => _flStart >= 0f && (_body == null || !_body.IsDead);
        public int Flanks { get; private set; }
        public int FlanksBehind { get; private set; }

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool FlankSpeciesOf(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.FlankSpecies)) return false;
            foreach (var s in M.FlankSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool FlankRoll(CreatureMotionProfile M, bool species, bool boss, float dist, float cooldownLeft, float roll)
            => M != null && M.FlankEnabled && species && !boss && cooldownLeft <= 0f
               && dist >= M.FlankMinRange && dist <= M.FlankMaxRange && roll < Mathf.Clamp01(M.FlankChance);

        // How far round from her back it stands (deg, 0 = right behind her, 180 = right in front).
        public static float AngleFromBehind(Vector3 her, Vector3 herForward, Vector3 at)
        {
            Vector3 back = -herForward; back.y = 0f;
            Vector3 to = at - her; to.y = 0f;
            if (back.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f) return 0f;
            return Vector3.Angle(back, to);
        }

        // Which way round to go: +1 anticlockwise (seen from above), -1 clockwise; the shorter way to her back.
        public static float FlankSide(Vector3 her, Vector3 herForward, Vector3 at)
        {
            Vector3 back = -herForward; back.y = 0f;
            Vector3 to = at - her; to.y = 0f;
            float cross = back.x * to.z - back.z * to.x;   // >0: `to` lies anticlockwise of her back
            return cross > 0f ? -1f : 1f;                  // so go clockwise to come round to it, and the other way
        }

        // The direction to run: round her (the tangent, `side` way) plus a pull back toward the circle's radius.
        public static Vector3 FlankDir(Vector3 her, Vector3 at, float radius, float side, float pull)
        {
            Vector3 to = at - her; to.y = 0f;
            float r = to.magnitude;
            if (r < 1e-4f) return Vector3.forward;
            Vector3 radial = to / r;
            Vector3 tangent = new Vector3(-radial.z, 0f, radial.x) * Mathf.Sign(side);   // anticlockwise for side > 0
            float err = (r - Mathf.Max(0.1f, radius)) / Mathf.Max(0.1f, radius);        // >0: too far out
            Vector3 d = tangent - radial * Mathf.Clamp(err * Mathf.Max(0f, pull) * 2f, -1.5f, 1.5f);
            return d.normalized;
        }

        public static void FlankPose(CreatureMotionProfile M, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null) return;
            float ramp = Mathf.Clamp01(t / 0.15f);
            float bob = Mathf.Abs(Mathf.Sin(t * Mathf.PI * Mathf.Max(0.1f, M.FlankBobRate))) * Mathf.Max(0f, M.FlankBob) * ramp;
            offset = Vector3.up * bob;
            scale = new Vector3(1f + bob * 0.5f, 1f - bob * 0.8f, 1f + bob);
            tilt = Mathf.Max(0f, M.FlankLeanDeg) * ramp;
        }

        // ---- running ------------------------------------------------------------------------------------------
        public bool ForceFlankForTest()
        {
            if (_target == null || _body == null || _body.IsDead) return false;
            BeginFlank();
            return true;
        }
        internal void StopFlankForTest() { if (Flanking) EndFlank(false); }

        void BeginFlank()
        {
            Flanks++;
            _attackStart = -1f; _whiff = 0f; _gloat = 0f;
            _flLife = Respawns; _flStart = Time.time;
            _flSide = FlankSide(_target.position, _target.forward, transform.position);
        }

        void EndFlank(bool behind)
        {
            _flStart = -1f;
            _flCd = Motion.FlankCooldown;
            if (behind) { FlanksBehind++; _attackCd = 0f; }
            ResetPose();
        }

        // Called each frame before the chase; true while it is circling her.
        bool StepFlank()
        {
            var M = Motion;
            if (M == null || Data == null || _target == null) return false;
            if (!Flanking)
            {
                _flCd -= Time.deltaTime;
                Vector3 d0 = _target.position - transform.position; d0.y = 0f;
                float dist = d0.magnitude;
                if (dist > M.FlankMaxRange) { _flRolled = false; return false; }
                if (_flRolled || !AutoCharge || dist < M.FlankMinRange) return false;
                if (_attackStart >= 0f || ChargeNow != ChargePhase.None || SlamNow != SlamPhase.None) return false;
                _flRolled = true;
                bool boss = GetComponent<BossPulse>() != null || Data.XPReward >= 100;
                if (!FlankRoll(M, FlankSpeciesOf(M, Data.Id), boss, dist, _flCd, Random.value)) return false;
                BeginFlank();
            }
            float t = Time.time - _flStart;
            if (_flLife != Respawns || _staggerUntil > _flStart || t >= Mathf.Max(0.1f, M.FlankSeconds)) { EndFlank(false); return false; }
            if (AngleFromBehind(_target.position, _target.forward, transform.position) <= M.FlankBehindDeg) { EndFlank(true); return false; }

            Vector3 dir = FlankDir(_target.position, transform.position, M.FlankRadius, _flSide, M.FlankPull);
            float speedMul = ((SlowFactor < 1f && Time.time < SlowUntil) ? SlowFactor : 1f) * EnrageSpeed * AffixSpeed;
            float speed = Data.MoveSpeed * Mathf.Max(0f, M.FlankSpeedMul) * speedMul;
            Face(dir);
            FlankPose(M, t, out var o, out var s, out var tl);
            SetPose(16, o, s, tl);
            _moveVel = Vector3.Lerp(_moveVel, dir * speed, 1f - Mathf.Exp(-Mathf.Max(0.1f, M.MoveSmoothing) * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            return true;
        }
    }
}
