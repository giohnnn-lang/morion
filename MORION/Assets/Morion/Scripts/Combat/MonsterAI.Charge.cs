using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A second monster attack beside the pounce bite. From mid range (while chasing her) a creature may stop,
    // crouch back and paw the ground, kicking up dust, while a lane on the ground shows the line it will run;
    // it aims at where she stands when the wind-up ends, so she can step aside. Then it rushes along that line:
    // contact hurts and knocks her back (a dodge makes it miss). It skids to a stop, and if it missed it stands
    // dizzy for a moment, wobbling: a window to hit back. A hit that staggers it cancels the charge. One creature
    // charges at a time; the boss does not unless its profile says so. Off during automated runs (self-test,
    // shots, playtest, bench) except when a test starts one. Numbers: CreatureMotionProfile.Charge.
    public partial class MonsterAI
    {
        public enum ChargePhase { None, Wind, Run, Skid, Dizzy }

        public ChargePhase ChargeNow { get; private set; } = ChargePhase.None;
        public int Charges { get; private set; }
        public int ChargeHits { get; private set; }
        public int ChargeMisses { get; private set; }
        public float ChargeWindProgress => ChargeNow == ChargePhase.Wind ? Mathf.Clamp01(_chT / Mathf.Max(0.01f, Motion.ChargeWindup)) : 0f;
        public Vector3 ChargeLaneDir => _chDir;
        public bool Charging => ChargeNow != ChargePhase.None;
        // Dizzy after a charge that missed, and not yet countered: the next hit is a counter (Combatant.Counter).
        public bool DizzyExposed => (ChargeNow == ChargePhase.Dizzy && _chMissed && !_chCountered || SlamExposed || ParryExposed || PinExposed) && (_body == null || !_body.IsDead);   // MonsterAI.Riposte: reeling from a parry; MonsterAI.VolleyPin: pinned by her arrows
        bool _chCountered;
        internal void CounterTaken() { if (ParryExposed) { RiposteTaken(); return; } if (PinExposed) { PinCountered(); return; } if (SlamExposed) _slCountered = true; else _chCountered = true; }

        float _chT, _chPhaseStart = -1f, _chCd, _chTravel, _chDust, _chDizzyFor;
        int _chLife;
        bool _chHit, _chMissed;
        Collider _chPassed;   // her collider, ignored while it runs on past her after a dodge
        Vector3 _chDir = Vector3.forward, _chLast;
        ChargeLane _chLane;

        static readonly List<MonsterAI> Chargers = new();
        static bool? _autoCharge;
        // Off during the automated runs, like the weather's auto changes; a test starts a charge itself.
        internal static bool AutoRuns => AutoCharge;   // other systems' random or time-bending touches follow the same switch
        static bool AutoCharge
        {
            get
            {
                if (_autoCharge.HasValue) return _autoCharge.Value;
                bool auto = true;
                foreach (var a in System.Environment.GetCommandLineArgs())
                    if (a == "-morionSelfTest" || a == "-morionShots" || a == "-morionPlaytest" || a == "-morionBench") auto = false;
                _autoCharge = auto;
                return auto;
            }
        }

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool WantCharge(CreatureMotionProfile M, float dist, bool engaged, float cooldownLeft, int active, bool boss)
            => M != null && M.ChargeEnabled && (!boss || M.ChargeOnBoss) && engaged && cooldownLeft <= 0f
               && active < Mathf.Max(0, M.ChargeMaxAtOnce) && dist >= M.ChargeMinRange && dist <= M.ChargeMaxRange;

        // Body pose for a phase at k = 0..1 through it (t = seconds into it, for the rocking).
        public static void ChargePose(CreatureMotionProfile M, ChargePhase p, float k, float t, float dizzyMul,
            out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            k = Mathf.Clamp01(k);
            switch (p)
            {
                case ChargePhase.Wind:
                {
                    float c = 1f - (1f - k) * (1f - k);
                    float rock = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Max(0f, M.ChargeScrapeHz)) * M.ChargeScrapeDeg * c;
                    offset = new Vector3(0f, 0f, -M.ChargeCrouchBack * c);
                    scale = new Vector3(1f + 0.5f * M.ChargeCrouchFlatten * c, 1f - M.ChargeCrouchFlatten * c, 1f + 0.5f * M.ChargeCrouchFlatten * c);
                    tilt = -4f * c + rock;
                    break;
                }
                case ChargePhase.Run:
                {
                    float r = Mathf.Clamp01(t / 0.08f);   // eases out of the crouch into the lean
                    float bob = Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 6f)) * 0.05f * r;
                    offset = new Vector3(0f, bob, 0f);
                    float s = M.ChargeStretch * r;
                    scale = new Vector3(1f - 0.4f * s, 1f - 0.3f * s, 1f + s);
                    tilt = M.ChargeLeanDeg * r;
                    break;
                }
                case ChargePhase.Skid:
                {
                    float lean = Mathf.Lerp(M.ChargeLeanDeg, 0f, Mathf.Clamp01(k * 3f));
                    float back = -M.ChargeLeanDeg * 0.6f * Mathf.Sin(k * Mathf.PI);
                    tilt = lean * (1f - k) + back;
                    float sq = 0.08f * Mathf.Sin(k * Mathf.PI);
                    scale = new Vector3(1f + sq, 1f - sq, 1f + sq);
                    break;
                }
                case ChargePhase.Dizzy:
                {
                    float fade = Mathf.Sin(k * Mathf.PI * 0.5f + Mathf.PI * 0.5f);   // 1 -> 0 over the phase
                    float ease = Mathf.Clamp01(k * 8f);                              // no pop at the start
                    tilt = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Max(0f, M.ChargeDizzyHz)) * M.ChargeDizzyDeg * dizzyMul * fade * ease;
                    break;
                }
            }
        }

        static int ActiveChargers()
        {
            int n = 0;
            for (int i = Chargers.Count - 1; i >= 0; i--)
            {
                var c = Chargers[i];
                if (c == null || c._body == null || c._body.IsDead || c.ChargeNow == ChargePhase.None || c.ChargeNow == ChargePhase.Dizzy)
                { Chargers.RemoveAt(i); continue; }
                n++;
            }
            return n;
        }

        // Self-test: start a charge at its target now (it can hurt, or miss if she is evading).
        public bool ForceChargeForTest()
        {
            if (_target == null || _body == null || _body.IsDead) return false;
            BeginCharge();
            return true;
        }

        void BeginCharge()
        {
            Charges++;
            _attackStart = -1f; _whiff = 0f; _gloat = 0f;
            _moveVel = Vector3.zero;
            _chHit = false; _chMissed = false; _chCountered = false; _chTravel = 0f; _chDust = 0f;
            _chLife = Respawns;
            Vector3 d = _target != null ? _target.position - transform.position : transform.forward;
            d.y = 0f;
            _chDir = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
            SetChargePhase(ChargePhase.Wind);
            if (!Chargers.Contains(this)) Chargers.Add(this);
            if (_chLane == null) _chLane = ChargeLane.For(this);
        }

        void SetChargePhase(ChargePhase p)
        {
            ChargeNow = p; _chT = 0f; _chPhaseStart = Time.time; _chLast = transform.position;
            if (p == ChargePhase.Dizzy) RestorePassed();
        }

        void RestorePassed()
        {
            if (_chPassed != null && _cc != null) Physics.IgnoreCollision(_cc, _chPassed, false);
            _chPassed = null;
        }

        void EndCharge(bool cooldown)
        {
            RestorePassed();
            ChargeNow = ChargePhase.None;
            if (cooldown) _chCd = Motion.ChargeCooldown;
            _attackCd = Mathf.Max(_attackCd, 0.4f);
            _moveVel = Vector3.zero;
            ResetPose();
        }

        // Hook from Update (right after the bite attack): runs a charge under way. Handled: Update stops here.
        partial void ContinueSlam(ref bool handled);            // MonsterAI.Slam (the boss's move)
        partial void MaybeSlam(float dist, ref bool handled);

        partial void ContinueCharge(ref bool handled)
        {
            ContinueSlam(ref handled);
            if (handled) return;
            if (ChargeNow == ChargePhase.None) { _chCd -= Time.deltaTime; return; }
            handled = true;
            var M = Motion;
            if (_staggerUntil > _chPhaseStart || _chLife != Respawns || _target == null) { EndCharge(true); return; }
            float dt = Time.deltaTime;
            _chT += dt;
            switch (ChargeNow)
            {
                case ChargePhase.Wind:
                {
                    Vector3 d = _target.position - transform.position; d.y = 0f;
                    if (d.sqrMagnitude > 1e-4f) _chDir = d.normalized;   // aims at where she stands until it goes
                    Face(_chDir);
                    float k = _chT / Mathf.Max(0.01f, M.ChargeWindup);
                    ChargePose(M, ChargePhase.Wind, k, _chT, 1f, out var o, out var s, out var tl);
                    SetPose(8, o, s, tl);
                    Dust(M, 2);
                    if (k >= 1f) SetChargePhase(ChargePhase.Run);
                    break;
                }
                case ChargePhase.Run:
                {
                    transform.rotation = Quaternion.LookRotation(_chDir) * ModelRotation;
                    ChargePose(M, ChargePhase.Run, 0f, _chT, 1f, out var o, out var s, out var tl);
                    SetPose(8, o, s, tl);
                    if (!_chHit && !_chMissed) TryChargeHit(M);
                    Vector3 before = transform.position;
                    Vector3 step = _chDir * Mathf.Max(0f, M.ChargeSpeed) * dt;
                    if (_cc != null && _cc.enabled) MoveWithGravity(step, dt); else transform.position += step;
                    if (!_chHit && !_chMissed) TryChargeHit(M);   // catch direct impact on the frame the capsule stops against her
                    Vector3 moved = transform.position - before; moved.y = 0f;
                    _chTravel += moved.magnitude;
                    bool bumped = _chT > 0.1f && moved.magnitude < step.magnitude * 0.25f;
                    float maxT = M.ChargeDistance / Mathf.Max(0.5f, M.ChargeSpeed) + 0.4f;
                    if (_chHit || bumped || _chTravel >= M.ChargeDistance || _chT > maxT)
                    {
                        if (!_chHit && !_chMissed) { _chMissed = true; ChargeMisses++; }   // a dodge already counted its miss
                        SetChargePhase(ChargePhase.Skid);
                    }
                    break;
                }
                case ChargePhase.Skid:
                {
                    float k = _chT / Mathf.Max(0.01f, M.ChargeSkidSeconds);
                    float speed = Mathf.Max(0f, M.ChargeSpeed) * Mathf.Clamp01(1f - k) * (_chHit ? 0.3f : 0.6f);
                    Vector3 step = _chDir * speed * dt;
                    if (_cc != null && _cc.enabled) MoveWithGravity(step, dt); else transform.position += step;
                    ChargePose(M, ChargePhase.Skid, k, _chT, 1f, out var o, out var s, out var tl);
                    SetPose(8, o, s, tl);
                    Dust(M, 3);
                    if (k >= 1f)
                    {
                        _chDizzyFor = _chHit ? M.ChargeRecoverSeconds : M.ChargeDizzySeconds;
                        SetChargePhase(ChargePhase.Dizzy);
                        if (_chMissed) DizzyStars.Show(this);
                    }
                    break;
                }
                case ChargePhase.Dizzy:
                {
                    float k = _chT / Mathf.Max(0.01f, _chDizzyFor);
                    ChargePose(M, ChargePhase.Dizzy, k, _chT, _chHit ? 0.3f : 1f, out var o, out var s, out var tl);
                    SetPose(8, o, s, tl);
                    if (k >= 1f) EndCharge(true);
                    break;
                }
            }
        }

        void TryChargeHit(CreatureMotionProfile M)
        {
            Vector3 gap = _target.position - transform.position; gap.y = 0f;
            if (gap.magnitude > Mathf.Max(0.1f, M.ChargeHitRadius) + 0.35f) return;
            if (Vector3.Dot(gap, _chDir) < -0.2f) return;   // already past her
            var victim = _target.GetComponent<Combatant>();
            if (victim == null || victim.IsDead) return;
            if (victim.TryEvade())   // runs on past her: through her, not stopped dead against her
            {
                _chMissed = true; ChargeMisses++;
                var her = _target.GetComponent<Collider>();
                if (_cc != null && her != null && her != (Collider)_cc) { Physics.IgnoreCollision(_cc, her, true); _chPassed = her; }
                return;
            }
            Vector3 dir = HitDirection(transform.position, _target.position) + _chDir;
            victim.TakeDamage((Data != null ? Data.Attack : 5f) * AttackMul * Mathf.Max(0f, M.ChargeDamageMul), dir, M.ChargeKnockback);
            _chHit = true; ChargeHits++;
        }

        void Dust(CreatureMotionProfile M, int n)
        {
            _chDust -= Time.deltaTime;
            if (_chDust > 0f) return;
            _chDust = Mathf.Max(0.02f, M.ChargeDustEvery);
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(transform.position + Vector3.up * 0.1f - _chDir * 0.3f, n, new Color(0.78f, 0.7f, 0.56f));
        }

        // Hook from Update (just before chasing): may start a charge.
        partial void MaybeCharge(float dist, ref bool handled)
        {
            MaybeSlam(dist, ref handled);
            if (handled) return;
            if (!AutoCharge || ChargeNow != ChargePhase.None || _target == null) return;
            var M = Motion;
            bool engaged = dist <= ChaseRange(Data.SightRange, Provoked, M.ProvokeRangeMul);
            bool boss = GetComponent<BossPulse>() != null;
            if (!WantCharge(M, dist, engaged, _chCd, ActiveChargers(), boss)) return;
            if (Random.value > Mathf.Clamp01(M.ChargeChance * Time.deltaTime)) return;
            BeginCharge();
            handled = true;
        }
    }
}
