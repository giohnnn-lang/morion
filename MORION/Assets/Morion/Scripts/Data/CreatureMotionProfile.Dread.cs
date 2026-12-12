using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Dread (MonsterAI.Dread): while her ultimate gathers, creatures within its reach stop, turn to face her and cower, trembling, until the bloom breaks. Never the boss")]
        public bool DreadEnabled = true;
        [Tooltip("Reach, as a share of the ultimate's radius (HitFeelData.UltRadius).")]
        public float DreadRadiusShare = 1.15f;
        [Tooltip("How soon it is fully cowed, as a share of the gather.")]
        public float DreadOnsetShare = 0.25f;
        [Tooltip("Cower: crouch (share of height), widen (share), sink (m) and lean back (deg).")]
        public float DreadCrouch = 0.18f;
        public float DreadWiden = 0.08f;
        public float DreadSink = 0.04f;
        public float DreadLeanDeg = 14f;
        [Tooltip("Trembling: rate (Hz, in real time, so it shows through the slow motion) and side shake (m).")]
        public float DreadShiverHz = 15f;
        public float DreadShiverAmp = 0.03f;
        [Tooltip("How quickly it turns to face her (per real second).")]
        public float DreadTurnRate = 7f;
    }
}
