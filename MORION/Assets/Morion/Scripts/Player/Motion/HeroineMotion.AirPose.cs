using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // In the air her upper body follows the jump: chin up and chest a little back while she rises, then head down
    // toward the landing spot and chest forward as she falls. Waits a moment after leaving the ground, so small
    // bumps do not trigger it, and fades out on landing. Numbers: HeroineMotionProfile.AirPose.
    public partial class HeroineMotion
    {
        float _airW, _airPoseT;   // _airT is the shared raw air time (HeroineMotion.cs)
        [System.NonSerialized] public bool? AirborneOverride;   // self-tests: pretend she is (or is not) in the air
        [System.NonSerialized] public float? AirVyOverride;     // self-tests: pretend this vertical speed

        public float AirWeightNow => _airW;
        public float AirHeadNow { get; private set; }    // deg applied to the head this frame (+ = down)
        public float AirChestNow { get; private set; }   // deg applied to the chest this frame (+ = forward)

        // Head and chest pitch (+ = forward/down) for a vertical speed, at full weight.
        public static void AirPitch(HeroineMotionProfile P, float vy, out float head, out float chest)
        {
            float v = Mathf.Clamp(vy / Mathf.Max(0.1f, P.AirPoseRefSpeed), -1f, 1f);
            if (v >= 0f) { head = -P.AirRiseHeadDeg * v; chest = -P.AirRiseChestDeg * v; }
            else { head = P.AirFallHeadDeg * -v; chest = P.AirFallChestDeg * -v; }
        }

        // One step of the pose weight: in after the delay in the air, out on the ground.
        public static float AirWeightStep(float w, bool enabled, float airTime, float delay, float rate, float dt)
            => Mathf.MoveTowards(w, enabled && airTime > delay ? 1f : 0f, dt * Mathf.Max(0.1f, rate));

        partial void StepAirPose(float dt)
        {
            var P = Profile;
            bool air = AirborneOverride ?? (_cc != null && !_cc.isGrounded);
            _airPoseT = air ? _airPoseT + dt : 0f;
            _airW = AirWeightStep(_airW, P.AirPoseEnabled, _airPoseT, P.AirPoseDelay, P.AirPoseRate, dt);
            AirHeadNow = AirChestNow = 0f;
            if (_airW <= 1e-3f) return;
            AirPitch(P, AirVyOverride ?? (_ctl != null ? _ctl.VerticalSpeed : 0f), out float head, out float chest);
            float w = Mathf.SmoothStep(0f, 1f, _airW);
            AirHeadNow = head * w; AirChestNow = chest * w;
            Vector3 right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(AirChestNow, right) * chestBone.rotation;
            // the head turns with the chest already: take that out so the head pitch is its own
            if (_head != null) _head.rotation = Quaternion.AngleAxis(AirHeadNow - AirChestNow, right) * _head.rotation;
        }
    }
}
