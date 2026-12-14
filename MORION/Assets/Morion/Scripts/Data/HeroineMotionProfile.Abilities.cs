using UnityEngine;

namespace Morion.Data
{
    // R1 movement ability tunables (Double Jump, Surge Dash, Wall Run) — no magic numbers in gameplay code.
    public partial class HeroineMotionProfile
    {
        [Header("R1 Movement Abilities")]
        public float DoubleJumpSpeed = 5.4f;
        public int DoubleJumpAirLimit = 1;
        public float DoubleJumpRingRadius = 0.95f;
        public float DoubleJumpRingSeconds = 0.32f;
        public Color DoubleJumpRingColor = new Color(0.42f, 0.92f, 0.96f, 0.85f);

        public float AirDashSpeed = 10.5f;
        public float AirDashSeconds = 0.22f;
        public float AirDashCooldown = 0.72f;
        public float AirDashEvadeSeconds = 0.22f;

        public float WallRunSpeed = 5.2f;
        public float WallRunMaxSeconds = 1.4f;
        public float WallRunGravityScale = 0.15f;
        public float WallRunProbeDist = 0.72f;
        public float WallRunKickUp = 5.4f;
        public float WallRunKickOut = 4.8f;
        public float WallRunTiltDeg = 18f;
        public float WallRunMinNormalY = 0.25f;
    }
}
