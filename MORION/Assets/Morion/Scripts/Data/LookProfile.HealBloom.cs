using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Heal bloom (SkillCaster.HealBloom): a heal leaves a patch of blessed ground that keeps mending her while she stands on it")]
        public bool HealBloomEnabled = true;
        [Tooltip("How long the patch lasts (s) and its radius (m).")]
        public float HealBloomSeconds = 4f;
        public float HealBloomRadius = 1.8f;
        [Tooltip("Share of the heal it gives again over its whole life while she stands on it, in ticks this far apart (s).")]
        [Range(0f, 1f)] public float HealBloomShare = 0.3f;
        public float HealBloomTick = 0.5f;
        [Tooltip("Pulses of light from its rim (every s), little blooms rising inside it (every s, how many), and their colour.")]
        public float HealBloomPulseEvery = 1f;
        public float HealBloomPuffEvery = 0.15f;
        public int HealBloomPuff = 2;
        public Color HealBloomColor = new Color(0.62f, 1f, 0.6f, 1f);
    }
}
