using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Riposte strike (MonsterAI.RiposteStrike): the look of her counter after a parry")]
        public bool RiposteStrikeEnabled = true;
        [Tooltip("Colour of the sweep, sparks and ring.")]
        public Color RiposteStrikeColor = new Color(1f, 0.86f, 0.42f, 1f);
        [Tooltip("A crescent of light through the creature, starting this far behind it on her side (m).")]
        public bool RiposteStrikeWave = true;
        public float RiposteStrikeWaveBack = 0.6f;
        [Tooltip("Sparks at its chest (count, height m), camera jolt along her blade (m), ground ring (m).")]
        public int RiposteStrikeSparks = 26;
        public float RiposteStrikeSparkHeight = 0.7f;
        public float RiposteStrikeKick = 0.12f;
        public float RiposteStrikeRing = 1.3f;
    }
}
