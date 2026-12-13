using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The boss's big move. While it chases her within range it may squat down, shivering, while a circle on the
    // ground marks where she stands now (the landing spot, fixed at the moment it leaps; the inside fills as the
    // squat and the jump run out). It leaps high and comes down there: a camera shake, hit stop, two dust rings
    // and a dust burst; inside the radius she is hurt and thrown back unless she dodges. Then it sits splatted,
    // wobbling back up for a moment: a window to hit it. A staggering hit during the squat cancels it. Only
    // creatures with BossPulse; off during automated runs like the charge. Numbers: CreatureMotionProfile.Slam.
    public partial class MonsterAI
    {
        public enum SlamPhase { None, Crouch, Air, Stuck }

        public SlamPhase SlamNow { get; private set; } = SlamPhase.None;
        public int Slams { get; private set; }
        public int SlamHits { get; private set; }
        public int SlamMisses { get; private set; }
        public Vector3 SlamLanding => _slLand;
        public float SlamMarkProgress => SlamNow == SlamPhase.Crouch ? 0.6f * Mathf.Clamp01(_slT / Mathf.Max(0.01f, Motion.SlamCrouch))
                                       : SlamNow == SlamPhase.Air ? 0.6f + 0.4f * Mathf.Clamp01(_slT / Mathf.Max(0.01f, Motion.SlamAir)) : 0f;

        // Sitting splatted after landing: the first hit on it is a counter (Combatant.Counter), like a dizzy charger.
        public bool SlamExposed => SlamNow == SlamPhase.Stuck && !_slCountered && (_body == null || !_body.IsDead);
        bool _slCountered;

        float _slT, _slStart = -1f, _slCd;
        int _slLife;
        Vector3 _slFrom, _slLand;
        SlamMark _slMark;

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool WantSlam(CreatureMotionProfile M, bool boss, float dist, bool engaged, float cooldownLeft)
            => M != null && M.SlamEnabled && boss && engaged && cooldownLeft <= 0f && dist >= M.SlamMinRange && dist <= M.SlamMaxRange;

        // Where it lands (flat): her spot, but no farther than SlamMaxJump from where it leaps.
        public static Vector3 SlamTarget(Vector3 from, Vector3 her, float maxJump)
        {
            Vector3 d = her - from; d.y = 0f;
            float m = d.magnitude, max = Mathf.Max(0f, maxJump);
            if (m > max && m > 1e-4f) d *= max / m;
            return from + d;   // its own height; LandSpot puts it on the ground there
        }

        // Body pose at k = 0..1 through a phase (t = seconds into it).
        public static void SlamPose(CreatureMotionProfile M, SlamPhase p, float k, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            k = Mathf.Clamp01(k);
            switch (p)
            {
                case SlamPhase.Crouch:
                {
                    float c = 1f - (1f - k) * (1f - k);
                    float sq = M.SlamSquash * c;
                    float shiver = Mathf.Sin(t * 2f * Mathf.PI * 11f) * 0.02f * c;
                    scale = new Vector3(1f + 0.8f * sq + shiver, 1f - sq, 1f + 0.8f * sq + shiver);
                    tilt = -4f * c;
                    break;
                }
                case SlamPhase.Air:
                {
                    offset = new Vector3(0f, 4f * Mathf.Max(0f, M.SlamHeight) * k * (1f - k), 0f);
                    float rise = 1f - k, fall = k;
                    float stretch = 0.25f * Mathf.Max(rise, fall) * Mathf.Abs(2f * k - 1f) + 0.05f;
                    float launch = Mathf.Clamp01(k / 0.12f);   // out of the squat with no pop
                    float sx = Mathf.Lerp(1f + 0.8f * M.SlamSquash, 1f - stretch * 0.5f, launch);
                    float sy = Mathf.Lerp(1f - M.SlamSquash, 1f + stretch, launch);
                    scale = new Vector3(sx, sy, sx);
                    tilt = Mathf.Lerp(-4f, 8f * (k - 0.5f), launch);
                    break;
                }
                case SlamPhase.Stuck:
                {
                    float back = 1f - (1f - k) * (1f - k);
                    float splat = 0.4f * (1f - back);
                    float wob = Mathf.Sin(t * 2f * Mathf.PI * 3f) * 0.06f * (1f - back);
                    scale = new Vector3(1f + splat * 0.9f + wob, 1f - splat - wob, 1f + splat * 0.9f + wob);
                    break;
                }
            }
        }

        // Self-test: start a slam at its target now.
        public bool ForceSlamForTest()
        {
            if (_target == null || _body == null || _body.IsDead) return false;
            BeginSlam();
            return true;
        }

        void BeginSlam()
        {
            Slams++;
            _attackStart = -1f; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero;
            _slLife = Respawns;
            _slFrom = transform.position;
            _slLand = LandSpot();
            SlamNow = SlamPhase.Crouch; _slT = 0f; _slStart = Time.time;
            if (_slMark == null) _slMark = SlamMark.For(this);
        }

        // Her spot within reach, at the same height above the ground there as it stands now (monsters keep their
        // height while walking, so this keeps it on slopes and steps).
        Vector3 LandSpot()
        {
            Vector3 at = SlamTarget(transform.position, _target.position, Motion.SlamMaxJump);
            float here = GroundUnder(transform.position, float.NaN), there = GroundUnder(at, float.NaN);
            if (!float.IsNaN(here) && !float.IsNaN(there)) at.y = transform.position.y + (there - here);
            return at;
        }

        static float GroundUnder(Vector3 p, float fallback)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
            {
                if (h.collider is CharacterController || h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return float.IsNegativeInfinity(best) ? fallback : best;
        }

        partial void SlamDropOnDeath()
        {
            if (SlamNow == SlamPhase.None) return;
            if (SlamNow == SlamPhase.Air) transform.position = _slLand;
            if (_cc != null && !_cc.enabled) _cc.enabled = true;
            SlamNow = SlamPhase.None;
        }

        void EndSlam()
        {
            if (_cc != null && !_cc.enabled) _cc.enabled = true;
            SlamNow = SlamPhase.None;
            _slCd = Motion.SlamCooldown * EnrageSlamCd;   // MonsterAI.Enrage: slams come sooner once enraged
            _attackCd = Mathf.Max(_attackCd, 0.5f);
            _moveVel = Vector3.zero;
            ResetPose();
        }

        partial void ContinueSlam(ref bool handled)
        {
            if (SlamNow == SlamPhase.None) { _slCd -= Time.deltaTime; return; }
            handled = true;
            var M = Motion;
            if (_slLife != Respawns || (_target == null && SlamNow == SlamPhase.Crouch)) { EndSlam(); return; }
            if (SlamNow == SlamPhase.Crouch && _staggerUntil > _slStart) { EndSlam(); return; }
            _slT += Time.deltaTime;
            switch (SlamNow)
            {
                case SlamPhase.Crouch:
                {
                    _slLand = LandSpot();   // follows her until it leaps
                    Vector3 d = _slLand - transform.position; d.y = 0f;
                    if (d.sqrMagnitude > 1e-4f) Face(d.normalized);
                    float k = _slT / Mathf.Max(0.01f, M.SlamCrouch);
                    SlamPose(M, SlamPhase.Crouch, k, _slT, out var o, out var s, out var tl);
                    SetPose(9, o, s, tl);
                    if (k >= 1f)
                    {
                        SlamNow = SlamPhase.Air; _slT = 0f; _slFrom = transform.position;
                        if (_cc != null) _cc.enabled = false;   // in the air: nothing to bump into
                    }
                    break;
                }
                case SlamPhase.Air:
                {
                    float k = Mathf.Clamp01(_slT / Mathf.Max(0.01f, M.SlamAir));
                    float e = k * k * (3f - 2f * k);
                    SlamPose(M, SlamPhase.Air, k, _slT, out var o, out var s, out var tl);
                    transform.position = Vector3.Lerp(_slFrom, _slLand, e) + Vector3.up * o.y;   // the body itself flies: any boss look follows
                    SetPose(9, Vector3.zero, s, tl);
                    if (k >= 1f) { Land(M); SlamNow = SlamPhase.Stuck; _slT = 0f; }
                    break;
                }
                case SlamPhase.Stuck:
                {
                    float k = _slT / Mathf.Max(0.01f, M.SlamStuck);
                    SlamPose(M, SlamPhase.Stuck, k, _slT, out var o, out var s, out var tl);
                    SetPose(9, o, s, tl);
                    if (k >= 1f) EndSlam();
                    break;
                }
            }
        }

        void Land(CreatureMotionProfile M)
        {
            transform.position = _slLand;
            if (_cc != null) _cc.enabled = true;
            _slCountered = false;
            Vector3 at = transform.position;
            var pulse = GetComponent<BossPulse>();
            if (pulse != null) pulse.SlamLanded();
            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                if (M.SlamHitStop > 0f) hf.HitStop(M.SlamHitStop);
                if (M.SlamShake > 0f) hf.ShakeCamera(M.SlamShake);
                if (M.SlamDust > 0) hf.Burst(at + Vector3.up * 0.3f, M.SlamDust, new Color(0.78f, 0.7f, 0.56f));
            }
            CombatFx.Ring(at, M.SlamColor, M.SlamRadius);
            CombatFx.Ring(at, M.SlamColor * 0.7f, M.SlamRadius * Mathf.Max(1f, M.SlamOuterRing));
            CombatFx.ImpactLight(at + Vector3.up * 0.5f, M.SlamColor, 6f);
            Morion.Systems.Footprints.LeaveScorch(at, true);   // a dusty dent stays where it landed (Footprints.Scorch)
            GroundCrack.Spawn(at, M.SlamRadius * Mathf.Max(0f, Morion.UiSkin.Look.CrackSlamShare), Morion.UiSkin.Look.CrackSlamSeam);   // GroundCrack
            SendShockwaves(M, at);   // MonsterAI.Shockwave: enraged, the slam also sends rings out along the ground
            if (_target == null) { SlamMisses++; return; }
            Vector3 gap = _target.position - at; gap.y = 0f;
            var victim = _target.GetComponent<Combatant>();
            if (gap.magnitude <= M.SlamRadius && victim != null && !victim.IsDead)
            {
                if (victim.TryEvade()) SlamMisses++;
                else
                {
                    victim.TakeDamage((Data != null ? Data.Attack : 8f) * AttackMul * Mathf.Max(0f, M.SlamDamageMul), HitDirection(at, _target.position), M.SlamKnockback);
                    SlamHits++;
                }
            }
            else SlamMisses++;
        }

        partial void MaybeSlam(float dist, ref bool handled)
        {
            if (!AutoCharge || SlamNow != SlamPhase.None || ChargeNow != ChargePhase.None || _target == null) return;
            if (GetComponent<BossPulse>() == null) return;
            var M = Motion;
            bool engaged = dist <= ChaseRange(Data.SightRange, Provoked, M.ProvokeRangeMul);
            if (!WantSlam(M, true, dist, engaged, _slCd)) return;
            if (Random.value > Mathf.Clamp01(M.SlamChance * Time.deltaTime)) return;
            BeginSlam();
            handled = true;
        }
    }
}
