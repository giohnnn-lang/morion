using UnityEngine;
using Morion.Core;
using Morion.Combat;

namespace Morion.Player
{
    // Feet on the ground. Each foot keeps the clip's own lift above the sole plane, but that plane is moved
    // to the real ground under that foot (raycast). The pelvis drops so the lower foot can reach, the legs
    // are solved with two-bone IK (knees keep the clip's bend plane) and planted feet tilt to the slope.
    // Side effect: removes the hover from the CharacterController skin width on flat ground.
    public partial class HeroineMotion
    {
        float _ikWeight, _pelvisOffset, _lDelta, _rDelta;
        Vector3 _lTarget, _rTarget, _lNormal = Vector3.up, _rNormal = Vector3.up;
        Quaternion _lFootRot, _rFootRot;
        bool _lHit, _rHit;
        readonly RaycastHit[] _footHits = new RaycastHit[8];

        public float FootIKWeight => _ikWeight;
        public float PelvisOffset => _pelvisOffset;
        public float SoleContact => _soleContact;
        float _soleContact;
        public float LastFootIKError { get; private set; }

        partial void StepGroundPelvis(float dt)
        {
            var P = Profile;
            bool legs = _lThigh != null && _lCalf != null && _lFoot != null && _rThigh != null && _rCalf != null && _rFoot != null;
            float want = P.FootIKEnabled && legs && _grounded ? 1f : 0f;
            if (_ctl != null && _ctl.IsDodging) want = Mathf.Min(want, P.FootIKDodgeWeight);
            _ikWeight = Mathf.MoveTowards(_ikWeight, want, dt * P.FootIKBlendRate);
            if (!legs || _ikWeight <= 1e-3f) { _pelvisOffset = 0f; _lDelta = _rDelta = 0f; return; }

            float plane = _root.position.y;
            _lHit = FootGround(_lFoot.position, plane, dt, ref _lDelta, ref _lNormal);
            _rHit = FootGround(_rFoot.position, plane, dt, ref _rDelta, ref _rNormal);

            // Pelvis only goes down (raising feet is done by bending the knee): take the lower foot's drop.
            float drop = Mathf.Min(0f, Mathf.Min(_lDelta, _rDelta)) * P.PelvisDropShare;
            _pelvisOffset = Mathf.Lerp(_pelvisOffset, drop, 1f - Mathf.Exp(-dt * P.PelvisSmoothing));

            // Sole contact: lower the whole body until the lower foot's sole meets the ground under it. Unlike the
            // pelvis drop above, the feet are NOT held back by the IK targets, so this removes the clip's hover.
            float contactWant = 0f;
            if (P.SoleContactEnabled && (_lHit || _rHit))
            {
                float gl = _lHit ? _lFoot.position.y - P.AnkleHeight - (plane + _lDelta - P.FootSoleOffset) : float.MaxValue;
                float gr = _rHit ? _rFoot.position.y - P.AnkleHeight - (plane + _rDelta - P.FootSoleOffset) : float.MaxValue;
                contactWant = -Mathf.Clamp(Mathf.Min(gl, gr), 0f, P.SoleContactMaxSink);
            }
            _soleContact = Mathf.Lerp(_soleContact, contactWant, 1f - Mathf.Exp(-dt * P.SoleContactSmoothing));
            _hip.position += Vector3.up * ((_pelvisOffset + _soleContact) * _ikWeight);

            // Targets are taken after the pelvis moved (feet moved with it), re-based onto the ground.
            float pw = _pelvisOffset * _ikWeight;
            _lTarget = _lFoot.position + Vector3.up * (_lDelta * _ikWeight - pw);
            _rTarget = _rFoot.position + Vector3.up * (_rDelta * _ikWeight - pw);
            _lFootRot = _lFoot.rotation;
            _rFootRot = _rFoot.rotation;
        }

        partial void StepLegIK(float dt)
        {
            if (_ikWeight <= 1e-3f || _lFoot == null || _rFoot == null) { LastFootIKError = 0f; return; }
            var P = Profile;
            Vector3 hint = Fwd;
            SettleForReach();   // HeroineMotion.Reach.cs: sink the pelvis if a straight leg falls short
            MotionMath.SolveTwoBone(_lThigh, _lCalf, _lFoot, _lTarget, hint, 1f);
            MotionMath.SolveTwoBone(_rThigh, _rCalf, _rFoot, _rTarget, hint, 1f);
            float plane = _root.position.y;   // lift is measured against the un-dropped sole plane
            _lFoot.rotation = FootTilt(_lFootRot, _lTarget.y - (plane + _lDelta * _ikWeight), _lNormal, _lHit) * _lFootRot;
            _rFoot.rotation = FootTilt(_rFootRot, _rTarget.y - (plane + _rDelta * _ikWeight), _rNormal, _rHit) * _rFootRot;
            LastFootIKError = Mathf.Max((_lFoot.position - _lTarget).magnitude, (_rFoot.position - _rTarget).magnitude);
        }

        // Height change (m) that puts this foot's sole plane on the ground under it; smoothed.
        bool FootGround(Vector3 foot, float plane, float dt, ref float delta, ref Vector3 normal)
        {
            var P = Profile;
            float target = 0f;
            Vector3 n = Vector3.up;
            Vector3 origin = new Vector3(foot.x, plane + P.FootRayUp, foot.z);
            bool hit = GroundBelow(origin, P.FootRayUp + P.FootMaxDrop, out float groundY, out n);
            if (hit) target = Mathf.Clamp(groundY + P.FootSoleOffset - plane, -P.FootMaxDrop, P.FootMaxRaise);
            delta = Mathf.Abs(delta - target) > 0.8f ? target : Mathf.Lerp(delta, target, 1f - Mathf.Exp(-dt * P.FootTargetSmoothing));
            normal = Vector3.Slerp(normal, n, 1f - Mathf.Exp(-dt * P.FootTargetSmoothing));
            return hit;
        }

        bool GroundBelow(Vector3 origin, float dist, out float y, out Vector3 normal)
        {
            y = 0f; normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, _footHits, dist, Profile.FootGroundMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = _footHits[i].collider;
                if (c == null || c is CharacterController || c.transform.IsChildOf(_root)) continue;
                if (c.GetComponentInParent<Combatant>() != null) continue;   // never stand on a monster
                if (_footHits[i].distance < best) { best = _footHits[i].distance; y = _footHits[i].point.y; normal = _footHits[i].normal; }
            }
            return best < float.MaxValue;
        }

        Quaternion FootTilt(Quaternion animRot, float liftAbovePlane, Vector3 normal, bool hit)
        {
            var P = Profile;
            if (!hit) return Quaternion.identity;
            float plant = 1f - MotionMath.SmoothStep01(P.FootPlantHeight * 0.5f, P.FootPlantHeight * 1.5f, liftAbovePlane);
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, normal);
            tilt.ToAngleAxis(out float ang, out Vector3 axis);
            if (ang > 180f) ang -= 360f;
            ang = Mathf.Clamp(ang, -P.FootMaxTilt, P.FootMaxTilt) * plant * _ikWeight;
            return Mathf.Abs(ang) < 1e-3f || axis.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.AngleAxis(ang, axis);
        }
    }
}
