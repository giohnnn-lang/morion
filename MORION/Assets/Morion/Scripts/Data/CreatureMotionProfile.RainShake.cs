using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Rain shake (MonsterBounce.RainShake): a furry creature that stood in the rain shakes itself dry once it stops")]
        public bool RainShakeEnabled = true;
        [Tooltip("Species (MonsterData.Id, comma separated) with fur that gets soaked.")]
        public string RainShakeSpecies = "fox";
        [Tooltip("Rain wetness (0..1) that soaks it, seconds of such rain before it bothers to shake, and the wetness under which the rain counts as stopped.")]
        [Range(0f, 1f)] public float RainShakeWetFrom = 0.6f;
        public float RainShakeMinSeconds = 6f;
        [Range(0f, 1f)] public float RainShakeDryBelow = 0.15f;
        [Tooltip("Seconds after the rain stops before it shakes (random in range, so a pack does not shake in step).")]
        public Vector2 RainShakeDelay = new Vector2(0.3f, 2.2f);
        [Tooltip("Droplets flung off when it shakes, and their colour.")]
        public int RainShakeDrops = 10;
        public Color RainShakeDropColor = new Color(0.72f, 0.86f, 1f, 0.9f);
    }
}
