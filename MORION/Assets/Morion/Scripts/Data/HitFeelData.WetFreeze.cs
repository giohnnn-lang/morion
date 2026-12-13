using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Wet freeze (SkillCaster.WetFreeze): a rain- or pond-wet creature freezes on the first ice nova")]
        public bool WetFreezeEnabled = true;
        [Tooltip("Rain at least this wet (0..1) soaks every creature out in it.")]
        [Range(0f, 1f)] public float WetFreezeMinWet = 0.5f;
        [Tooltip("A creature standing in pond water is soaked whatever the weather.")]
        public bool WetFreezeInWater = true;
        [Tooltip("The boss freezes this way too (it still thaws sooner, by FreezeBossShare).")]
        public bool WetFreezeBoss = false;
        [Tooltip("The water on it flashes to ice: this many icy sparkles and a ring this wide (m), in this colour.")]
        public int WetFreezeSparkles = 16;
        public float WetFreezeRing = 1.4f;
        public Color WetFreezeColor = new Color(0.78f, 0.95f, 1f, 1f);
        [Tooltip("Word that pops over it (empty = none).")]
        public string WetFreezeText = "꽁꽁";
    }
}
