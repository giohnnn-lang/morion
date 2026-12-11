using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        // Defaults equal the numbers that were written in QuarterViewCamera, except the FOV punch's ease-out (new).
        [Header("Camera follow (QuarterViewCamera)")]
        [Tooltip("Look ahead of where she runs: metres of lead per m/s, the most lead, and how long it takes to settle (s).")]
        public float CamLeadPerSpeed = 0.22f;
        public float CamLeadMax = 1.2f;
        public float CamLeadSmoothTime = 0.35f;
        [Tooltip("How long the camera's focus takes to catch up with her (s).")]
        public float CamFocusSmoothTime = 0.12f;
        [Tooltip("Height above her feet the camera looks at (m).")]
        public float CamLookHeight = 1f;
        [Tooltip("A jump of more than this in one frame (m) is a warp (respawn, door): cut instead of sweeping.")]
        public float CamWarpDistance = 12f;

        [Header("Camera speed widening and punch")]
        [Tooltip("The view widens from this speed (m/s) over the next CamSpeedFovRange m/s, up to CamSpeedFovMax degrees.")]
        public float CamSpeedFovFrom = 2.5f;
        public float CamSpeedFovRange = 3f;
        public float CamSpeedFovMax = 5f;
        public float CamSpeedFovRate = 6f;
        [Tooltip("Strong hits narrow the view for a moment (HitFeedback). Eased: the punch fades fast at first and " +
                 "settles softly (rate 1/s); off: the old straight fade at CamFovKickDecay degrees per second.")]
        public bool CamFovKickEase = true;
        public float CamFovKickEaseRate = 9f;
        public float CamFovKickDecay = 14f;

        [Header("Camera controls")]
        public float CamOrbitDegPerMouse = 3f;
        public float CamPitchPerMouse = 2f;
        public float CamPitchMin = 25f;
        public float CamPitchMax = 60f;
        public float CamKeyYawSpeed = 90f;
        public float CamZoomStep = 2f;
        public float CamZoomMin = 5f;
        public float CamZoomMax = 15f;
    }
}
