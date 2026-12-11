using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Dodge (Space): a quick dash that eases out into the run instead of stopping dead")]
        [Tooltip("How long the dash lasts (s).")]
        public float DodgeSeconds = 0.3f;
        [Tooltip("Speed as a multiple of move speed at the start and at the end of the dash (eased out between).")]
        public float DodgeSpeedStart = 2.8f;
        public float DodgeSpeedEnd = 1.0f;
        [Tooltip("Wait after a dash before the next one can start (s), so holding/spamming Space doesn't chain jerky dashes.")]
        public float DodgeCooldown = 0.3f;
        [Tooltip("Forward dive of the body (degrees) and the little hop (m) at the middle of the dash.")]
        public float DodgePitchDeg = 16f;
        public float DodgeHop = 0.1f;
        [Tooltip("Space with no direction held dashes the way she faces (otherwise nothing happens).")]
        public bool DodgeWithoutInput = true;

        [Header("Dash strike skill: she dashes to the target instead of appearing next to it")]
        [Tooltip("Dash speed (m/s); the dash takes distance / speed, clamped to the min..max seconds.")]
        public float DashStrikeSpeed = 24f;
        public Vector2 DashStrikeSeconds = new Vector2(0.07f, 0.2f);
    }
}
