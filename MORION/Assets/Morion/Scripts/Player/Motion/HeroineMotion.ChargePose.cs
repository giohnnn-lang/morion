using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_CHARGEPOSE: while she winds up a charged slash (PlayerController.ChargeSlash) she coils back into it:
    // the chest turns away from the swing and leans in, the sword shoulder draws back and up, and the head turns back
    // so her eyes stay ahead. The coil grows with the charge; once full, a fine shiver of held tension runs through
    // her shoulders. Letting go hands over to the swing. Numbers: HeroineMotionProfile.ChargePose.
    public partial class HeroineMotion
    {
        float _chPoseW;
        public float ChargePoseAmount => _chPoseW;
        public bool ChargePoseTrembling { get; private set; }
        public int ChargePoseFrames { get; private set; }

        // Rule: the pose's weight for a charge level (eased in, full at full charge).
        public static float ChargePoseWeight(float level) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(level));

        partial void StepChargePose(float dt)
        {
            var P = Profile;
            float level = _ctl != null && P.ChargePoseEnabled && _ctl.Charging ? _ctl.ChargeLevel : 0f;
            float target = ChargePoseWeight(level);
            _chPoseW = Mathf.Lerp(_chPoseW, target, 1f - Mathf.Exp(-Mathf.Max(0.5f, P.ChargePoseRate) * dt));
            if (_chPoseW < 0.002f) { _chPoseW = 0f; ChargePoseTrembling = false; return; }
            ChargePoseFrames++;
            ChargePoseTrembling = level >= 1f;
            float w = _chPoseW;
            Vector3 up = Vector3.up, right = Right;
            float tremble = ChargePoseTrembling ? P.ChargeTrembleDeg * Mathf.Sin(Time.time * Mathf.Max(0f, P.ChargeTrembleHz) * Mathf.PI * 2f) : 0f;
            // coil: turn the chest to her right (away from a forehand swing), lean in a little
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            float coil = w * P.ChargeCoilDeg;
            if (chestBone != null)
            {
                chestBone.rotation = Quaternion.AngleAxis(coil, up) * chestBone.rotation;
                chestBone.rotation = Quaternion.AngleAxis(w * P.ChargeLeanDeg, right) * chestBone.rotation;
            }
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-coil * Mathf.Clamp01(P.ChargeHeadKeep), up) * _head.rotation;
            // sword shoulder back and up, the other a touch forward; the shiver rides on both
            float sh = w * P.ChargeShoulderDeg + tremble;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(sh, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(sh * 0.35f - tremble * 0.5f, Vector3.Cross(-right, up)) * _lClav.rotation;
        }
    }
}
