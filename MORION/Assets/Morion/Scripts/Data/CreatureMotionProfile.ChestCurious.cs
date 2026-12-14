using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Chest curious (MonsterBounce.ChestCurious): a treasure chest pops open nearby: calm creatures stretch up on tiptoe to see, with a few excited little hops")]
        public bool ChestCuriousEnabled = true;
        [Tooltip("How near the chest must be (m), and how fast the news travels (m per s: nearer creatures react first).")]
        public float ChestCuriousRadius = 9f;
        public float ChestCuriousRippleSpeed = 14f;
        [Tooltip("How long the look lasts (s).")]
        public float ChestCuriousSeconds = 1.6f;
        [Tooltip("Up on tiptoe: lifted (m) and stretched taller (share); leaned toward the chest (deg); face turned to it (deg at most).")]
        public float ChestCuriousLift = 0.06f;
        public float ChestCuriousStretch = 0.12f;
        public float ChestCuriousLeanDeg = 10f;
        public float ChestCuriousTurnDeg = 40f;
        [Tooltip("Excited hops in the first part of the look: how high (m), how many per s, and over what share of the look.")]
        public float ChestCuriousHop = 0.07f;
        public float ChestCuriousHopHz = 3.2f;
        [Range(0f, 1f)] public float ChestCuriousHopShare = 0.5f;
    }
}
