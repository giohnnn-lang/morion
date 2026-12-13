using UnityEngine;
using Morion.Core;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    // Head, neck and eyes turn toward the nearest monster (or a drop lying near her, or a nearby quest giver /
    // shopkeeper). A monster attacking her is picked first and snapped to (HeroineMotion.LookThreat).
    // With nothing to look at: the head leads into turns while moving and glances around when idle.
    // The turn is shared over upper spine -> neck -> head; the eyes lead the head and settle back.
    // The head also cancels part of the whole-body lean so the gaze stays level.
    public partial class HeroineMotion
    {
        [System.NonSerialized] public bool HasLookOverride;   // self-tests / cutscenes
        [System.NonSerialized] public Vector3 LookOverride;

        Transform _lookTarget;
        Vector3 _lookLocalOffset;
        float _lookScanT, _lookW, _lookYaw, _lookPitch, _eyeYaw, _eyePitch;
        float _stillT, _glanceT, _glanceHoldT, _glanceYaw, _glancePitch;
        MonsterAI[] _monsters = new MonsterAI[0];

        public float LookYaw => _lookYaw;
        public float LookPitch => _lookPitch;
        public float LookWeight => _lookW;
        public Transform LookTarget => _lookTarget;

        partial void AwakeLook()
        {
            _glanceT = Random.Range(Profile.IdleGlanceEvery.x, Profile.IdleGlanceEvery.y);
        }

        partial void StepLook(float dt)
        {
            var P = Profile;
            if (!P.LookEnabled || _head == null) return;
            Vector3 eye = _head.position;

            _lookScanT -= dt;
            if (_lookScanT <= 0f) { _lookScanT = P.LookScanInterval; ScanLookTarget(eye); }

            bool has = false;
            float yaw = 0f, pitch = 0f;
            Vector3 point = Vector3.zero;
            if (HasLookOverride) { point = LookOverride; has = true; }
            else if (_lookTarget != null && _lookTarget.gameObject.activeInHierarchy) { point = _lookTarget.TransformPoint(_lookLocalOffset); has = true; }
            if (has && !Aim(eye, point, out yaw, out pitch)) has = false;

            if (!has)
            {
                if (_speed > 0.25f) { _stillT = 0f; yaw = Mathf.Clamp(_yawRate * P.LookTurnLead, -P.LookMaxYaw * 0.5f, P.LookMaxYaw * 0.5f); }
                else IdleGlance(dt, out yaw, out pitch);
            }
            else _stillT = 0f;

            float want = 1f;
            if (_ctl != null && _ctl.IsDodging) want = 0f;
            else if (StateIs("Slash", "Attack2", "Cast", "Slash_fast", "Attack2_fast", "Cast_fast")) want = P.LookAttackWeight;
            else if (StateIs("Hurt", "Dead", "Victory")) want = 0.2f;
            _lookW = Mathf.MoveTowards(_lookW, want, dt * P.LookWeightRate);

            yaw = Mathf.Clamp(yaw, -P.LookMaxYaw, P.LookMaxYaw);
            pitch = Mathf.Clamp(pitch, -P.LookMaxPitchUp, P.LookMaxPitchDown);
            float smooth = P.LookSmoothing;
            ThreatSmoothing(ref smooth);   // HeroineMotion.LookThreat
            float k = 1f - Mathf.Exp(-dt * smooth), ke = 1f - Mathf.Exp(-dt * P.LookEyeSmoothing);
            _lookYaw = Mathf.Lerp(_lookYaw, yaw, k);
            _lookPitch = Mathf.Lerp(_lookPitch, pitch, k);
            _eyeYaw = Mathf.Lerp(_eyeYaw, yaw, ke);
            _eyePitch = Mathf.Lerp(_eyePitch, pitch, ke);

            Vector3 up = Vector3.up, right = Right;
            float w = _lookW;
            Turn(_spine2 != null ? _spine2 : _spine1, P.LookSpineShare * w, up, right);
            Turn(_neck, (_neck != null ? P.LookNeckShare : 0f) * w, up, right);
            Turn(_head, (P.LookHeadShare + (_neck == null ? P.LookNeckShare : 0f)) * w, up, right);

            // Level the gaze against the body lean (Visual tilt), never during a dodge roll.
            if (_visual != null && P.HeadStabilize > 0f && !(_ctl != null && _ctl.IsDodging))
            {
                Quaternion level = Quaternion.FromToRotation(_visual.up, Vector3.up);
                _head.rotation = Quaternion.Slerp(Quaternion.identity, level, P.HeadStabilize * w) * _head.rotation;
            }

            // Eyes lead: whatever the head has not caught up with yet.
            float ey = Mathf.Clamp(_eyeYaw - _lookYaw, -P.LookEyeMaxYaw, P.LookEyeMaxYaw) * w;
            float ep = Mathf.Clamp(_eyePitch - _lookPitch, -P.LookEyeMaxPitch, P.LookEyeMaxPitch) * w;
            Quaternion eq = MotionMath.YawPitch(up, right, ey, ep);
            if (_lEye != null) _lEye.rotation = eq * _lEye.rotation;
            if (_rEye != null) _rEye.rotation = eq * _rEye.rotation;
        }

        void Turn(Transform bone, float share, Vector3 up, Vector3 right)
        {
            if (bone == null || share <= 0f) return;
            bone.rotation = MotionMath.YawPitch(up, right, _lookYaw * share, _lookPitch * share) * bone.rotation;
        }

        // Yaw/pitch (deg) of the point relative to the body's forward; false if it is too far behind.
        bool Aim(Vector3 eye, Vector3 point, out float yaw, out float pitch)
        {
            Vector3 d = point - eye;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            yaw = pitch = 0f;
            if (flat.sqrMagnitude < 1e-4f) return false;
            yaw = Vector3.SignedAngle(Fwd, flat, Vector3.up);
            if (Mathf.Abs(yaw) > Profile.LookMaxTargetAngle) return false;
            pitch = Mathf.Atan2(-d.y, flat.magnitude) * Mathf.Rad2Deg;   // positive = look down
            return true;
        }

        void ScanLookTarget(Vector3 eye)
        {
            bool hold = false;
            if (!LookIgnoreMonstersForTest) HoldKillTarget(ref hold);   // HeroineMotion.LookKill: stay on a monster that just fell
            if (hold) return;
            var P = Profile;
            _monsters = Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None);
            Transform best = null; Vector3 bestOff = Vector3.zero; float bestScore = float.MaxValue;
            foreach (var m in _monsters)
            {
                if (m == null || m.Vanished || !m.isActiveAndEnabled || LookIgnoreMonstersForTest) continue;
                var c = m.GetComponent<Combatant>();
                if (c != null && c.IsDead) continue;
                Vector3 p = MonsterEyePoint(m.transform);
                float dist = Vector3.Distance(eye, p);
                if (dist > P.LookMonsterRange || !Aim(eye, p, out float y, out _)) continue;
                float score = dist * (1f + Mathf.Abs(y) / 90f);   // prefer what is in front
                ThreatScore(m, ref score);   // HeroineMotion.LookThreat: one attacking her draws the eye first
                if (score < bestScore) { bestScore = score; best = m.transform; bestOff = m.transform.InverseTransformPoint(p); }
            }
            if (best == null) TrySky(eye, ref best, ref bestOff, ref bestScore);   // HeroineMotion.ThunderStartle: a clap draws her eyes up
            if (best == null) TryLoot(eye, ref best, ref bestOff, ref bestScore);
            if (best == null) TryBirds(eye, ref best, ref bestOff, ref bestScore);   // HeroineMotion.LookBirds
            if (best == null) TrySplash(eye, ref best, ref bestOff, ref bestScore);   // HeroineMotion.LookSplash
            if (best == null) TryFly(eye, ref best, ref bestOff, ref bestScore);   // HeroineMotion.LookFly
            if (best == null)
            {
                foreach (var npc in Object.FindObjectsByType<QuestGiver>(FindObjectsSortMode.None)) TryNpc(npc.transform, eye, ref best, ref bestOff, ref bestScore);
                foreach (var npc in Object.FindObjectsByType<Shopkeeper>(FindObjectsSortMode.None)) TryNpc(npc.transform, eye, ref best, ref bestOff, ref bestScore);
            }
            _lookTarget = best;
            _lookLocalOffset = bestOff;
        }

        void TryNpc(Transform t, Vector3 eye, ref Transform best, ref Vector3 off, ref float bestScore)
        {
            Vector3 p = t.position + Vector3.up * Profile.LookNpcEyeHeight;
            float dist = Vector3.Distance(eye, p);
            if (dist > Profile.LookNpcRange || !Aim(eye, p, out float y, out _)) return;
            float score = dist * (1f + Mathf.Abs(y) / 90f);
            if (score < bestScore) { bestScore = score; best = t; off = t.InverseTransformPoint(p); }
        }

        static Vector3 MonsterEyePoint(Transform m)
        {
            var r = m.GetComponentInChildren<Renderer>();
            if (r == null) return m.position + Vector3.up * 0.4f;
            Bounds b = r.bounds;
            return new Vector3(b.center.x, b.center.y + b.extents.y * 0.35f, b.center.z);
        }

        void IdleGlance(float dt, out float yaw, out float pitch)
        {
            var P = Profile;
            yaw = pitch = 0f;
            _stillT += dt;
            if (_stillT < P.IdleGlanceDelay) return;
            if (_glanceHoldT > 0f)
            {
                _glanceHoldT -= dt;
                yaw = _glanceYaw; pitch = _glancePitch;
                return;
            }
            _glanceT -= dt;
            if (_glanceT > 0f) return;
            _glanceT = Random.Range(P.IdleGlanceEvery.x, P.IdleGlanceEvery.y);
            _glanceHoldT = P.IdleGlanceHold * Random.Range(0.7f, 1.4f);
            _glanceYaw = Random.Range(-P.IdleGlanceYaw, P.IdleGlanceYaw);
            _glancePitch = Random.Range(-P.IdleGlancePitch * 0.5f, P.IdleGlancePitch);
        }
    }
}
