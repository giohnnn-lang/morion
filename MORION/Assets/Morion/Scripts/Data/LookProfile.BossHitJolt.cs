using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Boss hit jolt (BossBarUI.HitJolt): the boss bar jolts when the boss is hurt, harder for bigger blows, and the chunk lost flashes white")]
        public bool BossHitJoltEnabled = true;
        [Tooltip("A drop of at least this share of the boss's HP jolts (0..1); a drop of FullShare or more jolts at full strength, smaller ones from MinStrength up.")]
        [Range(0f, 1f)] public float BossHitJoltMinShare = 0.003f;
        [Range(0.001f, 1f)] public float BossHitJoltFullShare = 0.08f;
        [Range(0f, 1f)] public float BossHitJoltMinStrength = 0.25f;
        [Tooltip("How far the bar shakes at full strength (px), how fast (Hz) and how long (s).")]
        public float BossHitJoltShake = 7f;
        public float BossHitJoltHz = 22f;
        public float BossHitJoltSeconds = 0.35f;
        [Tooltip("The flash over the chunk of HP just lost and how long it takes to fade (s).")]
        public Color BossHitJoltChunkColor = new Color(1f, 0.98f, 0.92f, 0.9f);
        public float BossHitJoltChunkSeconds = 0.25f;
    }
}
