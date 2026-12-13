using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_CHARGEWARY: when she holds a fully charged slash (PlayerController.ChargeSlash, ChargeReady), a creature
    // close to her stops pressing in: it braces low and leans back, facing her, bobbing on its feet, and gives ground
    // until it stands just out of the slash's reach. It holds its nerve only so long: past WaryMaxSeconds it breaks
    // and rushes in anyway (and stays bold until she lets that charge go), so holding the charge never freezes a
    // fight. Not the boss. Changes how creatures fight, so it runs in play (MonsterAI.AutoRuns) or when a test asks.
    // Pose source 24. Numbers: CreatureMotionProfile.ChargeWary*.
    public partial class MonsterAI
    {
        internal static bool WaryLiveForTest;
        static bool WaryLive => AutoRuns || WaryLiveForTest;

        bool _wary, _waryBroken;
        float _waryT;
        Morion.Player.PlayerController _waryHer;
        public bool Wary => _wary && (_body == null || !_body.IsDead);
        public int Waries { get; private set; }
        public int WaryBreaks { get; private set; }
        internal bool? WaryReadyForTest;   // self-test: behave as if her charge were (not) full

        // Pure rules: whether it turns wary, and when its nerve breaks.
        public static bool WaryDue(bool ready, float dist, float radius) => ready && radius > 0f && dist <= radius;
        public static bool WaryNerveBroken(float held, float max) => max > 0f && held >= max;
        // How far it still wants to back off (0 once it stands at `keep` or beyond).
        public float WaryAwaySpeed { get; private set; }   // m/s away from her on the last bracing step (read-out)

        public static float WaryBackShare(float dist, float keep) => keep <= 0f ? 0f : Mathf.Clamp01((keep - dist) / Mathf.Max(0.25f, keep * 0.3f));

        bool HerChargeReady()
        {
            if (WaryReadyForTest.HasValue) return WaryReadyForTest.Value;
            if (_target != null && (_waryHer == null || _waryHer.transform != _target)) _waryHer = _target.GetComponent<Morion.Player.PlayerController>();
            return _waryHer != null && _waryHer.ChargeReady;
        }

        // Called in Update before it would start a puff, a lob, a flank or a feint; true while it braces (Update stops there).
        bool StepChargeWary()
        {
            var M = Motion;
            bool ready = HerChargeReady();
            if (!ready) _waryBroken = false;
            Vector3 to = _target.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            bool due = WaryLive && M != null && M.WaryEnabled && !Heavy && !_waryBroken && _attackStart < 0f
                       && WaryDue(ready, dist, M.WaryRadius);
            if (!due)
            {
                if (_wary) { _wary = false; ResetPose(); }
                return false;
            }
            if (!_wary)
            {
                _wary = true; _waryT = 0f; Waries++;
                // bracing comes before any trick it had started
                if (Feinting) EndFeint(false);
                if (Flanking) EndFlank(false);
                if (SporeNow != SporePhase.None) EndSporePuff();
            }
            _waryT += Time.deltaTime;
            if (WaryNerveBroken(_waryT, M.WaryMaxSeconds))
            {
                // nerve gone: it comes at her now, and no more bracing until she lets this charge go
                _wary = false; _waryBroken = true; WaryBreaks++;
                _attackCd = Mathf.Min(_attackCd, 0f);
                ResetPose();
                return false;
            }
            Face(to);
            float back = WaryBackShare(dist, M.WaryKeepDistance);
            Vector3 move = dist > 0.01f ? -to / dist * Data.MoveSpeed * Mathf.Max(0f, M.WaryBackSpeedShare) * back : Vector3.zero;
            _moveVel = Vector3.Lerp(_moveVel, move, 1f - Mathf.Exp(-Mathf.Max(0.1f, Motion.MoveSmoothing) * Time.deltaTime));
            if (_cc != null) _cc.Move(_moveVel * Time.deltaTime);
            WaryAwaySpeed = dist > 0.01f ? Vector3.Dot(_moveVel, -to / dist) : 0f;   // read-out: how fast it is backing off
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_waryT / Mathf.Max(0.01f, M.WaryOnsetSeconds)));
            float bob = Mathf.Abs(Mathf.Sin(Time.time * Mathf.Max(0f, M.WaryBobHz) * Mathf.PI)) * M.WaryBobHeight * k;
            float c = Mathf.Clamp(M.WaryCrouch, 0f, 0.4f) * k;
            SetPose(24, new Vector3(0f, bob - M.WarySink * k, 0f), new Vector3(1f + c * 0.5f, 1f - c, 1f + c * 0.5f), -M.WaryLeanDeg * k);
            return true;
        }

        internal void WaryClearForTest() { WaryReadyForTest = null; _wary = false; _waryBroken = false; _waryT = 0f; }
    }
}
