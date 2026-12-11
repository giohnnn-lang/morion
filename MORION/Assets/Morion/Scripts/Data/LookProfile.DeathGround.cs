using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Monster defeat by ground: where it lands decides what it throws up (Combat/MonsterAI.DeathGround)")]
        [Tooltip("The dust ring takes the ground's colour (soil = DeathDustColor), a landing on grass sends a ripple through it, and a landing in pond water splashes instead of raising dust.")]
        public bool DeathGroundEnabled = true;
        public Color DeathStoneDustColor = new Color(0.80f, 0.80f, 0.82f, 0.8f);
        public Color DeathWoodDustColor = new Color(0.74f, 0.62f, 0.48f, 0.8f);
        [Tooltip("Grass tip bend (m) of the ripple from a defeated monster landing on grass.")]
        public float DeathGrassBend = 0.3f;
        [Tooltip("Droplets and splash size when it lands in pond water.")]
        public int DeathWaterDroplets = 14;
        public float DeathWaterScale = 1.4f;
    }
}
