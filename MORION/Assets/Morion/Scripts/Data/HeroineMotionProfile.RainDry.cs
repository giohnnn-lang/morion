using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Rain dry (HeroineMotion.RainDry): soaked by a proper shower, she shakes herself dry a moment after the rain stops")]
        public bool RainDryEnabled = true;
        [Tooltip("Rain wetness (0..1) that soaks her, seconds of such rain before she bothers, and the wetness under which the rain counts as stopped.")]
        [Range(0f, 1f)] public float RainDryWetFrom = 0.6f;
        public float RainDryMinSeconds = 8f;
        [Range(0f, 1f)] public float RainDryDryBelow = 0.15f;
        [Tooltip("Seconds after the rain stops before she shakes (random in range). If she is fighting she waits until she is off guard, at most this long (s).")]
        public Vector2 RainDryDelay = new Vector2(0.6f, 1.8f);
        public float RainDryWaitMax = 12f;
        [Range(0f, 1f)] public float RainDryMaxGuard = 0.3f;
        [Tooltip("The shake: how long (s), how fast it twists back and forth (per s), how far the chest twists at first (deg; it dies away), the hips' share the other way, and the head's shake (deg).")]
        public float RainDrySeconds = 1.1f;
        public float RainDryHz = 4.5f;
        public float RainDryTwistDeg = 16f;
        [Range(0f, 1f)] public float RainDryHipShare = 0.35f;
        public float RainDryHeadDeg = 12f;
        [Tooltip("Shoulders shrugged up at the start (deg).")]
        public float RainDryShrugDeg = 8f;
        [Tooltip("Droplets flung off at each turn of the shake, and their colour.")]
        public int RainDryDrops = 4;
        public Color RainDryDropColor = new Color(0.72f, 0.86f, 1f, 0.9f);
    }
}
