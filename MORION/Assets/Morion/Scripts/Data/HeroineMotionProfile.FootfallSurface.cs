using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Footfall by ground (HeroineMotion.Footfall + Systems/StepSurfaces)")]
        [Tooltip("Dust colour of a step on stone and on wood (soil uses FootfallDustColor).")]
        public Color FootfallStoneDustColor = new Color(0.74f, 0.74f, 0.76f, 1f);
        public Color FootfallWoodDustColor = new Color(0.66f, 0.56f, 0.44f, 1f);
        [Tooltip("Hard ground raises less dust: puffs per step are multiplied by this and rounded " +
                 "(.4: a walking step on stone raises none, a running step one). 1 = same as soil.")]
        [Range(0f, 1f)] public float FootfallHardPuffShare = 0.4f;
        [Tooltip("Leave footprints on stone and wood too. Off = prints only on soft ground.")]
        public bool FootprintsOnHardGround = false;
    }
}
