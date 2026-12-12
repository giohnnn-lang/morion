using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Boss slam: the boss's big move. It squats, leaps high onto where she stood and lands with a shockwave (MonsterAI.Slam)")]
        [Tooltip("Only creatures with BossPulse use it. Range (m) she must be within while it chases her; chance per second; seconds before the next.")]
        public bool SlamEnabled = true;
        public float SlamMinRange = 2.5f;
        public float SlamMaxRange = 10f;
        public float SlamChance = 0.5f;
        public float SlamCooldown = 9f;
        [Tooltip("Squat before the leap (s) and how far it squashes (0..1); air time (s), height (m) and the farthest it will jump (m).")]
        public float SlamCrouch = 0.6f;
        public float SlamSquash = 0.3f;
        public float SlamAir = 0.75f;
        public float SlamHeight = 4.5f;
        public float SlamMaxJump = 9f;
        [Tooltip("Landing: hurt radius (m), damage (x its bite), knockback; hit stop (real s), camera shake, dust puffs, outer ring (x the radius).")]
        public float SlamRadius = 3.2f;
        public float SlamDamageMul = 1.8f;
        public float SlamKnockback = 12f;
        public float SlamHitStop = 0.1f;
        public float SlamShake = 0.45f;
        public int SlamDust = 36;
        public float SlamOuterRing = 1.8f;
        public Color SlamColor = new Color(0.62f, 0.85f, 0.55f, 1f);
        [Tooltip("After landing it sits splatted (s) and wobbles back up: a window to hit it.")]
        public float SlamStuck = 1.2f;
    }
}
