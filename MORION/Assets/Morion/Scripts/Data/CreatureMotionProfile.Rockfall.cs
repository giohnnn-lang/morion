using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Boss rockfall (Combat/FallingRock): enraged, the boss brings rocks down on her; each spot glows first, step out or dodge")]
        public bool RockEnabled = true;
        [Tooltip("Only after the boss has enraged (MonsterAI.Enrage).")]
        public bool RockOnlyEnraged = true;
        [Tooltip("Seconds between volleys, and before the first one once it may start.")]
        public float RockEvery = 7f;
        public float RockFirstDelay = 2.5f;
        [Tooltip("She must be this close to the boss (m) for a volley.")]
        public float RockRange = 14f;
        [Tooltip("Rocks per volley: the first on her spot, the rest around her between RockMinGap and RockSpread (m).")]
        public int RockCount = 4;
        public float RockSpread = 4.5f;
        public float RockMinGap = 1.8f;
        [Tooltip("Seconds between one rock's warning and the next one's.")]
        public float RockStagger = 0.18f;
        [Tooltip("Warning glow on the ground (s) before the rock starts to fall, the fall itself (s) and the drop height (m).")]
        public float RockWarn = 1.1f;
        public float RockFallTime = 0.35f;
        public float RockHeight = 11f;
        [Tooltip("Radius (m) it hurts in, damage (share of the boss's attack) and knockback.")]
        public float RockRadius = 1.3f;
        public float RockDamageMul = 0.8f;
        public float RockKnockback = 4f;
        [Tooltip("Rock size (m) and stone colour; how long it lies before sinking away (s).")]
        public float RockSize = 0.75f;
        public Color RockStoneColor = new Color(0.5f, 0.45f, 0.4f, 1f);
        public float RockLinger = 0.7f;
        [Tooltip("Warning glow colour and brightness; landing shake and dust.")]
        public Color RockWarnColor = new Color(1f, 0.38f, 0.22f, 1f);
        public float RockWarnBright = 0.7f;
        public float RockShake = 0.22f;
        public int RockDust = 10;
    }
}
