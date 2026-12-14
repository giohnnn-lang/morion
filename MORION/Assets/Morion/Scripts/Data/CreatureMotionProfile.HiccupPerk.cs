using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Hiccup perk (MonsterBounce.HiccupPerk): her hiccups make creatures close by hop and tilt toward her, curious")]
        public bool HiccupPerkEnabled = true;
        [Tooltip("How near it must be to hear a hiccup (m), how fast the sound travels for the delay (m/s), and the longest delay (s).")]
        public float HiccupPerkRadius = 7f;
        public float HiccupPerkPace = 8f;
        public float HiccupPerkMaxWait = 0.6f;
        [Tooltip("How long one perk lasts (s), and the share of it the startled hop takes.")]
        public float HiccupPerkSeconds = 0.8f;
        public float HiccupPerkHopShare = 0.35f;
        [Tooltip("The hop's height (m), how much taller it stretches at the top (share), and how far it tilts toward her (deg).")]
        public float HiccupPerkHop = 0.14f;
        public float HiccupPerkStretch = 0.08f;
        public float HiccupPerkTiltDeg = 12f;
    }
}
