using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Dawn dread (MonsterBounce.DawnDread): while her ultimate gathers its light, the creatures inside its reach cower and shiver")]
        public bool DawnDreadEnabled = true;
        [Tooltip("How far it cowers down at the end of the gather (share of height) and leans away from her (deg).")]
        public float DawnDreadCrouch = 0.16f;
        public float DawnDreadLeanDeg = 10f;
        [Tooltip("The shiver: how far (deg) and how fast (Hz, real time, so it still shivers in the slow motion).")]
        public float DawnDreadShiverDeg = 4f;
        public float DawnDreadShiverHz = 13f;
        [Tooltip("How fast the cower follows the gather (weight per real second); it lets go 3x faster when the light bursts.")]
        public float DawnDreadRate = 3f;
    }
}
