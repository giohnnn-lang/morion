using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Final kill (HitFeedback.FinalKill): felling the last monster close by lands with a longer, bigger beat")]
        public bool FinalKillEnabled = true;
        [Tooltip("The kill counts as the last one when no other live monster is within this many metres.")]
        public float FinalKillRadius = 12f;
        [Tooltip("Hit stop and camera shake multipliers on the last kill, and the camera zoom punch (deg).")]
        public float FinalKillStopMul = 1.8f;
        public float FinalKillShakeMul = 1.3f;
        public float FinalKillPunchDeg = 5f;
    }
}
