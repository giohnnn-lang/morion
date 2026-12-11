using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Pounce landing (MonsterAI.PounceLand): what the attack's landing throws up")]
        [Tooltip("When the pounce comes down: a puff of the ground's dust (Touchdown colours and hard-ground share), a small ripple on grass, droplets and a ring in pond water.")]
        public bool PounceLandEnabled = true;
        public int PounceLandPuffs = 4;
        [Tooltip("Grass tip bend (m) of the landing ripple.")]
        public float PounceLandGrassBend = 0.2f;
        [Tooltip("Droplets and splash size when it lands in pond water.")]
        public int PounceLandWaterDroplets = 7;
        public float PounceLandWaterScale = 0.75f;
    }
}
