using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Turning tail: badly hurt (FleeHpShare), an ordinary creature may break off and scurry away from her for a few
    // seconds, low and hopping, glancing back over its shoulder now and then. It gives her a moment to finish it or
    // to let it go. If it gets stuck (a wall, a rock, the edge) it is cornered: it turns on her and bites at once.
    // Never the boss or an elite; one roll per life (a respawn rolls again); no rolls in the automated runs, where a
    // test makes one flee itself. A charge or slam under way finishes first. Pose source 10.
    // Numbers: CreatureMotionProfile.Flee.
    public partial class MonsterAI
    {
        float _fleeStart = -99f, _fleeCheckT;
        Vector3 _fleeCheckPos;
        bool _fleeRolled;
        int _fleeLife = -1;

        public int Flees { get; private set; }
        public int Cornered { get; private set; }
        public int FleeEnds { get; private set; }
        public bool Fleeing => _fleeStart >= 0f && Motion != null && Time.time - _fleeStart < Mathf.Max(0.1f, Motion.FleeSeconds)
                               && (_body == null || !_body.IsDead);
        public bool FleeLookingBack => Fleeing && LookingBack(Motion, Time.time - _fleeStart);

        public static bool FleeDue(CreatureMotionProfile M, bool boss, bool elite, float hpShare, float roll)
            => M != null && M.FleeEnabled && !boss && !elite && hpShare > 0f && hpShare <= M.FleeHpShare && roll < Mathf.Clamp01(M.FleeChance);

        // It glances back for FleeLookBackSeconds out of every FleeLookBackEvery, never in the first stretch.
        public static bool LookingBack(CreatureMotionProfile M, float t)
        {
            float every = Mathf.Max(0.1f, M.FleeLookBackEvery);
            if (t < every) return false;
            return (t % every) < Mathf.Min(M.FleeLookBackSeconds, every * 0.9f);
        }

        public static Vector3 FleeDir(Vector3 from, Vector3 her, Vector3 fallback)
        {
            Vector3 away = from - her; away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) { away = fallback; away.y = 0f; }
            return away.sqrMagnitude < 1e-6f ? Vector3.forward : away.normalized;
        }

        // Low hopping scurry; rears back a little while it glances.
        public static void FleePose(CreatureMotionProfile M, float t, bool back, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            float hop = back ? 0f : Mathf.Abs(Mathf.Sin(t * Mathf.Max(0f, M.FleeHopRate) * Mathf.PI));
            float c = M.FleeCrouch * (1f - hop * 0.6f);
            offset = Vector3.up * M.FleeHopHeight * hop;
            scale = new Vector3(1f + c * 0.5f, 1f - c, 1f + c * 0.5f);
            tilt = back ? -M.FleeLookBackRear : M.FleeLean;
        }

        void BeginFlee()
        {
            _fleeStart = Time.time;
            _fleeCheckT = Time.time;
            _fleeCheckPos = transform.position;
            _attackStart = -1f;
            Flees++;
            RaiseFled();   // MonsterAI.Fled: tells listeners (SweatDrop) it just broke and ran
        }

        internal void ForceFleeForTest() { _fleeRolled = true; _fleeLife = Respawns; BeginFlee(); }

        // Called each frame after StepFallen; true while it is running away.
        bool StepFlee()
        {
            var M = Motion;
            if (M == null || _target == null || _body == null || Data == null) return false;
            if (_fleeLife != Respawns) { _fleeLife = Respawns; _fleeRolled = false; _fleeStart = -99f; }
            if (!_fleeRolled && M.FleeEnabled && _body.MaxHP > 0f && _body.HP / _body.MaxHP <= M.FleeHpShare)
            {
                _fleeRolled = true;
                bool boss = Data.XPReward >= 100 || GetComponent<BossPulse>() != null;
                if (_attackStart < 0f && ChargeNow == ChargePhase.None && SlamNow == SlamPhase.None
                    && FleeDue(M, boss, IsElite, _body.HP / _body.MaxHP, AutoCharge ? Random.value : 1f))
                    BeginFlee();
            }
            if (_fleeStart < 0f) return false;
            float t = Time.time - _fleeStart;
            if (t >= Mathf.Max(0.1f, M.FleeSeconds)) { _fleeStart = -99f; FleeEnds++; return false; }

            // cornered: it has barely moved lately, so it turns and bites
            if (Time.time - _fleeCheckT >= Mathf.Max(0.1f, M.FleeStuckSeconds))
            {
                Vector3 moved = transform.position - _fleeCheckPos; moved.y = 0f;
                if (moved.magnitude < M.FleeStuckDistance)
                {
                    _fleeStart = -99f; Cornered++; FleeEnds++;
                    _attackCd = 0f;
                    return false;
                }
                _fleeCheckT = Time.time; _fleeCheckPos = transform.position;
            }

            bool back = LookingBack(M, t);
            Vector3 away = FleeDir(transform.position, _target.position, -transform.forward);
            float speedMul = (SlowFactor < 1f && Time.time < SlowUntil) ? SlowFactor : 1f;
            float speed = Data.MoveSpeed * Mathf.Max(0f, M.FleeSpeedMul) * speedMul * (back ? Mathf.Clamp01(M.FleeLookBackSlow) : 1f);
            Face(back ? -away : away);
            FleePose(M, t, back, out var o, out var s, out var tl);
            SetPose(10, o, s, tl);
            _moveVel = Vector3.Lerp(_moveVel, away * speed, 1f - Mathf.Exp(-Mathf.Max(0.1f, M.MoveSmoothing) * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            return true;
        }
    }
}
