using UnityEngine;
using Morion.Combat;
using Morion.Core;
using Morion.Data;

namespace Morion.Combat
{
    // Procedural jelly squash/bounce for the slime-king boss (mesh has no rig).
    // With the boss motion profile (Resources/MorionMotion/Creature_slime_king, BossDetails on) the mesh is
    // moved under a runtime "MotionPivot" at its base, so: breathing is heavy (quick inhale, slow exhale,
    // a slow second rhythm), MonsterAI's windup/pounce pose finally shows (crouch back, lunge, land), the
    // landing splats the jelly and throws a dust ring, hits wobble it, and the CharacterController is no
    // longer scaled by the pulse. Without the profile it behaves exactly as before (root scale pulse).
    public partial class BossPulse : MonoBehaviour
    {
        public CreatureMotionProfile Profile;

        private Combatant _body;
        private Vector3 _baseScale = Vector3.one;
        private HitPunch _punch;
        private MonsterAI _ai;
        private Transform _pivot;
        private Vector3 _pivotLocal;
        private float _breathPhase, _prevTilt, _prevYaw;
        private Spring _jelly, _wobblePitch, _wobbleRoll, _lean;
        private Vector3 _lastPos, _vel, _prevVel;
        private bool _hasDebugPose;
        private Vector3 _dbgOffset, _dbgScale = Vector3.one;
        private float _dbgTilt;

        public Transform Pivot => _pivot;
        public int Slams { get; private set; }
        public float JellyValue => _jelly.Value;
        public bool HasPunch => _punch != null;

        static readonly Color DustColor = new Color(0.62f, 0.78f, 0.55f);

        bool Detailed => Profile != null && Profile.BossDetails;

        void Start()
        {
            _body = GetComponent<Combatant>();
            _baseScale = transform.localScale;
            _punch = GetComponent<HitPunch>();
            _ai = GetComponent<MonsterAI>();
            if (Profile == null)
            {
                var p = Resources.Load<CreatureMotionProfile>("MorionMotion/Creature_slime_king");
                if (p != null) Profile = p;
            }
            _breathPhase = Random.value * Mathf.PI * 2f;
            _lastPos = transform.position;
            if (Detailed && Profile.BossUsePivot) BuildPivot();
            if (_body != null) _body.OnDamaged += (self, dmg, crit) =>
            {
                if (dmg <= 0f || self.IsDead || !Detailed) return;
                float k = crit ? 1.5f : 1f;
                _jelly.Kick(-Profile.BossHitJellyKick * k);
                float wob = Profile.BossHitWobbleKick * k;
                AdjustHitWobble(ref wob);
                _wobbleRoll.Kick(wob * (Random.value < 0.5f ? -1f : 1f));
                _wobblePitch.Kick(-wob * 0.5f);
                OnHitRecoil(crit);
            };
        }

        // Runtime-only: an empty at the mesh's base becomes the parent of the mesh children.
        void BuildPivot()
        {
            var anim = GetComponent<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null) return;   // animated by paths: leave the hierarchy alone
            bool any = false;
            Bounds b = default;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return;
            Vector3 baseWorld = new Vector3(b.center.x, b.min.y, b.center.z);
            var go = new GameObject("MotionPivot");
            _pivot = go.transform;
            _pivot.SetParent(transform, false);
            _pivot.position = baseWorld;
            _pivot.localRotation = Quaternion.identity;
            _pivot.localScale = Vector3.one;
            _pivotLocal = _pivot.localPosition;
            var kids = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in transform) if (c != _pivot) kids.Add(c);
            foreach (var c in kids) c.SetParent(_pivot, true);
        }

        // Self-tests: show a pose without waiting for MonsterAI to attack.
        public void DebugPose(bool on, Vector3 offset = default, Vector3 scale = default, float tilt = 0f)
        {
            _hasDebugPose = on; _dbgOffset = offset; _dbgScale = scale == Vector3.zero ? Vector3.one : scale; _dbgTilt = tilt;
        }

        void Update()
        {
            if (_body != null && _body.IsDead) { RestPivot(); enabled = false; return; }
            float dt = Time.deltaTime;
            if (_punch == null) _punch = GetComponent<HitPunch>();   // HitFeedback adds it on the first hit, after Start
            if (!Detailed || _pivot == null) { LegacyPulse(); return; }
            if (dt <= 0f) return;
            var P = Profile;

            // Kinematics (planar, smoothed) for the speed-change lean.
            Vector3 v = (transform.position - _lastPos) / dt; v.y = 0f;
            _lastPos = transform.position;
            if (v.magnitude > 30f) v = Vector3.zero;
            _vel = Vector3.Lerp(_vel, v, 1f - Mathf.Exp(-dt * 10f));
            Vector3 fwd = HeadingDir(), right = Vector3.Cross(Vector3.up, fwd);
            float accel = Vector3.Dot((_vel - _prevVel) / dt, fwd);
            _prevVel = _vel;

            // Heavy breathing.
            _breathPhase += dt * P.BossBreathRate;
            float ph = Mathf.Repeat(_breathPhase / (Mathf.PI * 2f), 1f);
            float b = (ph < P.BossInhaleShare ? MotionMath.SmoothStep01(0f, P.BossInhaleShare, ph) : 1f - MotionMath.SmoothStep01(P.BossInhaleShare, 1f, ph)) * 2f - 1f;
            b += Mathf.Sin(_breathPhase * P.BossBreathSecondaryRate) * (P.BossBreathSecondary / Mathf.Max(1e-4f, P.BossBreathY));

            // MonsterAI attack pose (windup crouch, pounce, recover), scaled for the big body.
            Vector3 poseOff = _hasDebugPose ? _dbgOffset : (_ai != null ? _ai.PoseOffset : Vector3.zero);
            Vector3 poseScale = _hasDebugPose ? _dbgScale : (_ai != null ? _ai.PoseScale : Vector3.one);
            float poseTilt = _hasDebugPose ? _dbgTilt : (_ai != null ? _ai.PoseTilt : 0f);
            if (_prevTilt > 5f && poseTilt <= 0.01f) Slam();
            _prevTilt = poseTilt;

            float jelly = _jelly.Step(0f, P.BossJellyHz, P.BossJellyDamping, dt);
            float wp = _wobblePitch.Step(0f, P.BossWobbleHz, P.BossWobbleDamping, dt);
            float wr = _wobbleRoll.Step(0f, P.BossWobbleHz, P.BossWobbleDamping, dt);
            float lean = _lean.Step(Mathf.Clamp(accel * P.BossAccelLeanDeg, -P.BossLeanMax, P.BossLeanMax), 1.6f, 0.45f, dt);

            float sy = (1f + b * P.BossBreathY + jelly) * (1f + (poseScale.y - 1f) * P.BossPoseSquashScale);
            float sxz = (1f - b * P.BossBreathXZ - jelly * 0.6f) * (1f + (poseScale.x - 1f) * P.BossPoseSquashScale);
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            sy *= punch.y; sxz *= punch.x;

            // World-space pose about the base: offset along heading, tilt about the heading's right axis.
            Vector3 worldOff = (right * poseOff.x + Vector3.up * poseOff.y + fwd * poseOff.z) * P.BossPoseOffsetScale;
            Quaternion d = Quaternion.AngleAxis(poseTilt * P.BossPoseTiltScale + wp + lean, right) * Quaternion.AngleAxis(-wr, fwd);
            StepRecoil(dt, ref d, ref worldOff);
            if (_punch != null) worldOff += _punch.ShudderWorld;   // HitPunch.Shudder: shakes along the blow in the hit stop
            Quaternion r = transform.rotation;
            _pivot.localRotation = Quaternion.Inverse(r) * d * r;
            _pivot.localPosition = _pivotLocal + transform.InverseTransformVector(worldOff);
            Vector3 up = Quaternion.Inverse(_pivot.rotation) * Vector3.up;
            var w = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            _pivot.localScale = new Vector3(Mathf.Lerp(sxz, sy, w.x), Mathf.Lerp(sxz, sy, w.y), Mathf.Lerp(sxz, sy, w.z));
        }

        // Optional layers (BossPulse.Recoil.cs).
        partial void AdjustHitWobble(ref float wobbleKick);
        partial void OnHitRecoil(bool crit);
        partial void StepRecoil(float dt, ref Quaternion worldDelta, ref Vector3 worldOffset);

        void Slam()
        {
            Slams++;
            _jelly.Kick(-Profile.BossSlamJellyKick);
            Morion.Systems.GrassField.Stomp(_pivot != null ? _pivot.position : transform.position, Morion.UiSkin.Look.GrassWaveBossBend, transform);
            var hf = HitFeedback.Instance;
            if (hf == null) return;
            Vector3 c = _pivot != null ? _pivot.position : transform.position;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                hf.Burst(c + new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * Profile.BossSlamDustRadius, Mathf.Max(1, Profile.BossSlamPuffs / 6), DustColor);
            }
        }

        Vector3 HeadingDir()
        {
            Quaternion r = transform.rotation;
            if (_ai != null) r = r * Quaternion.Inverse(_ai.ModelRotation);
            Vector3 f = r * Vector3.forward; f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
        }

        void RestPivot()
        {
            if (_pivot == null) return;
            _pivot.localPosition = _pivotLocal; _pivot.localRotation = Quaternion.identity; _pivot.localScale = Vector3.one;
        }

        // Pre-profile behaviour, unchanged.
        void LegacyPulse()
        {
            float t = Time.time * 2.4f;
            float sy = 1f + Mathf.Sin(t) * 0.07f;
            float sxz = 1f - Mathf.Sin(t) * 0.045f;
            var punch = _punch != null ? _punch.Factor : Vector3.one;
            // the imported mesh is tipped upright, so find which of its axes is "up" before squashing
            Vector3 up = transform.InverseTransformDirection(Vector3.up).normalized;
            var weight = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            var pulse = new Vector3(Mathf.Lerp(sxz, sy, weight.x), Mathf.Lerp(sxz, sy, weight.y), Mathf.Lerp(sxz, sy, weight.z));
            var hit = new Vector3(Mathf.Lerp(punch.x, punch.y, weight.x), Mathf.Lerp(punch.x, punch.y, weight.y), Mathf.Lerp(punch.x, punch.y, weight.z));
            transform.localScale = Vector3.Scale(_baseScale, Vector3.Scale(pulse, hit));
        }
    }
}
