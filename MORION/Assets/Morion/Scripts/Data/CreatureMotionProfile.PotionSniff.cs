using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Potion sniff (MonsterBounce.PotionSniff): the smell of her potion reaches creatures close by: noses up, a few sniffs, a curious tilt")]
        public bool PotionSniffEnabled = true;
        [Tooltip("Creatures within this distance (m) of her when she drinks a potion catch the smell.")]
        public float PotionSniffRadius = 6f;
        [Tooltip("How fast the smell drifts out (m/s), and the longest a creature waits for it (s).")]
        public float PotionSniffScentSpeed = 4f;
        public float PotionSniffMaxWait = 1.2f;
        [Tooltip("How long the sniffing lasts once the smell arrives (s).")]
        public float PotionSniffSeconds = 1.4f;
        [Tooltip("How far it lifts its nose (deg), and how far each sniff dips it back (deg).")]
        public float PotionSniffLiftDeg = 14f;
        public float PotionSniffDipDeg = 5f;
        [Tooltip("How many sniffs, and how much each one swells its body (share).")]
        public float PotionSniffSniffs = 4f;
        public float PotionSniffSwell = 0.04f;
        [Tooltip("How far it tilts its head toward the side the smell came from (deg).")]
        public float PotionSniffTiltDeg = 8f;
    }
}
