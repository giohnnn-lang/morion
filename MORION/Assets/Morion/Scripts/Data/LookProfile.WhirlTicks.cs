using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Whirlwind follow-up spins (SkillCaster.WhirlTicks)")]
        [Tooltip("After the whirlwind's main hit, she keeps spinning for a few more quick hits around her: each a share of the skill's damage that tugs the creatures inward, with a faint ring and sparks. Off in the automated runs (tests turn it on).")]
        public bool WhirlTicksEnabled = true;
        [Tooltip("How many follow-up spins, the gap between them (s), each spin's share of the skill's damage, and its radius as a share of the skill's.")]
        public int WhirlTicks = 2;
        public float WhirlTickGap = 0.16f;
        [Range(0f, 1f)] public float WhirlTickShare = 0.2f;
        [Range(0.2f, 1.5f)] public float WhirlTickRadiusMul = 0.9f;
        [Tooltip("How hard each spin tugs a creature toward her (knockback toward her, m/s); creatures already closer than the near distance (m) are not tugged.")]
        public float WhirlPull = 1.8f;
        public float WhirlPullNear = 1.2f;
        [Tooltip("Look of each spin: sparks per creature caught, ring brightness (x the skill colour).")]
        public int WhirlTickSparks = 4;
        public float WhirlTickRingBright = 0.55f;
    }
}
