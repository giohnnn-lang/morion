using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Slipping her blade: a nimble creature (SidestepSpecies) in front of her and within reach may hop aside the
    // moment she starts a swing. While it is in the air it is evading, so the swing misses it (her swing checks
    // TryEvade, which shows a puff, and a word over it). It lands crouched and comes straight back in with a quick
    // bite. It hops to whichever side is open (a wall or rock on one side sends it the other way). Never the boss;
    // no rolls in the automated runs (a test makes one hop itself). Pose source 11.
    // Numbers: CreatureMotionProfile.Sidestep.
    public partial class MonsterAI
    {
        // her swings, counted once for every creature (PlayerController.Swung)
        static Morion.Player.PlayerController _swingHooked;
        static int _swingId;
        static float _swingTime = -99f;
        static void SwingSeen(int swing) { _swingId++; _swingTime = Time.time; }
        static void HookSwings(Morion.Player.PlayerController ctl)
        {
            if (_swingHooked == ctl) return;
            if (_swingHooked != null) _swingHooked.Swung -= SwingSeen;
            _swingHooked = ctl;
            if (ctl != null) ctl.Swung += SwingSeen;
        }

        Morion.Player.PlayerController _herCtl;
        int _swingSeen = -1;
        float _sideStart = -99f, _sideCd;
        Vector3 _sideFrom, _sideTo;

        public int Sidesteps { get; private set; }
        public bool Sidestepping => _sideStart >= 0f && Motion != null && Time.time - _sideStart < Mathf.Max(0.05f, Motion.SidestepSeconds)
                                    && (_body == null || !_body.IsDead);

        public static bool SidestepSpecies(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.SidestepSpecies)) return false;
            foreach (var s in M.SidestepSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool WantSidestep(CreatureMotionProfile M, bool species, bool boss, float dist, float facing, float cooldownLeft, bool busy, float roll)
            => M != null && M.SidestepEnabled && species && !boss && !busy && cooldownLeft <= 0f
               && dist <= M.SidestepRange && facing >= M.SidestepFacing && roll < Mathf.Clamp01(M.SidestepChance);

        // Sideways from her line to it: +1 = to her right of it, -1 = to her left.
        public static Vector3 SideDir(Vector3 from, Vector3 her, float side)
        {
            Vector3 to = from - her; to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) to = Vector3.forward;
            return Vector3.Cross(Vector3.up, to.normalized) * Mathf.Sign(side == 0f ? 1f : side);
        }

        // Hop at k = 0..1: where along the way (eased out) and the pose (arc, squash at both ends, lean into it).
        public static float HopAlong(float k) { k = Mathf.Clamp01(k); return 1f - (1f - k) * (1f - k); }
        public static void HopPose(CreatureMotionProfile M, float k, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k);
            float arc = Mathf.Sin(k * Mathf.PI);
            float squash = M.SidestepSquash * (k < 0.15f ? 1f - k / 0.15f : k > 0.85f ? (k - 0.85f) / 0.15f : 0f);
            offset = Vector3.up * M.SidestepHeight * arc;
            scale = new Vector3(1f + squash * 0.5f, 1f - squash + arc * 0.08f, 1f + squash * 0.5f);
            tilt = M.SidestepLean * arc;
        }

        partial void ShotDodgeDue();   // MonsterAI.ShotDodge

        void BeginSidestep(Vector3 side)
        {
            var M = Motion;
            _sideStart = Time.time;
            _sideCd = Mathf.Max(0f, M.SidestepCooldown);
            _sideFrom = transform.position;
            _sideTo = transform.position + side * Mathf.Max(0f, M.SidestepDistance);
            _attackStart = -1f;
            _moveVel = Vector3.zero;
            if (_body != null) _body.Evade(Mathf.Max(0.05f, M.SidestepSeconds) + 0.05f);
            Sidesteps++;
            if (!string.IsNullOrEmpty(M.SidestepText))
                DamageNumber.Show(transform.position + Vector3.up * 1.5f, M.SidestepText, DamageNumber.NumberKind.Guard);
        }

        // Pick the open side: the preferred one unless something stands in the way there.
        Vector3 OpenSide(float prefer)
        {
            Vector3 a = SideDir(transform.position, _target.position, prefer);
            float d = Mathf.Max(0.1f, Motion.SidestepDistance);
            Vector3 o = transform.position + Vector3.up * 0.4f;
            if (Physics.Raycast(o, a, out var hit, d + 0.3f, ~0, QueryTriggerInteraction.Ignore) && hit.transform != transform && !hit.transform.IsChildOf(transform))
                return -a;
            return a;
        }

        internal void ForceSidestepForTest(float prefer) { if (_target != null) BeginSidestep(OpenSide(prefer)); }

        // Called each frame after StepFlee; true while it is in the air.
        bool StepSidestep()
        {
            var M = Motion;
            if (M == null || _target == null || Data == null) return false;
            if (_sideCd > 0f) _sideCd -= Time.deltaTime;
            ShotDodgeDue();   // MonsterAI.ShotDodge: a hop out of a shot's path, once its reaction time is up
            if (_herCtl == null || _herCtl.transform != _target) _herCtl = _target.GetComponent<Morion.Player.PlayerController>();
            if (_herCtl != null) HookSwings(_herCtl);
            if (_swingSeen < 0) _swingSeen = _swingId;
            if (_swingSeen != _swingId)
            {
                _swingSeen = _swingId;
                if (AutoCharge && !Sidestepping && Time.time - _swingTime < 0.12f)   // only a swing just started
                {
                    Vector3 toMe = transform.position - _target.position; toMe.y = 0f;
                    float dist = toMe.magnitude;
                    float facing = dist > 1e-3f ? Vector3.Dot(_target.forward, toMe / dist) : 1f;
                    bool boss = Data.XPReward >= 100 || GetComponent<BossPulse>() != null;
                    bool busy = _attackStart >= 0f || ChargeNow != ChargePhase.None || SlamNow != SlamPhase.None || Fleeing;
                    if (WantSidestep(M, SidestepSpecies(M, Data.Id), boss, dist, facing, _sideCd, busy, Random.value))
                        BeginSidestep(OpenSide(Random.value < 0.5f ? -1f : 1f));
                }
            }
            if (_sideStart < 0f) return false;
            float k = (Time.time - _sideStart) / Mathf.Max(0.05f, M.SidestepSeconds);
            if (k >= 1f)
            {
                _sideStart = -99f;
                _attackCd = Mathf.Min(_attackCd, Mathf.Max(0f, M.SidestepCounterAfter));   // straight back in
                return false;
            }
            Vector3 want = Vector3.Lerp(_sideFrom, _sideTo, HopAlong(k));
            Vector3 step = want - transform.position; step.y = 0f;
            if (_cc != null && _cc.enabled) _cc.Move(step); else transform.position += step;
            Vector3 look = _target.position - transform.position; look.y = 0f;
            Face(look);
            HopPose(M, k, out var o, out var s, out var t);
            SetPose(11, o, s, t);
            return true;
        }
    }
}
