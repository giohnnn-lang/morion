using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Boss shockwave (Combat/Shockwave): once enraged, its slam sends rings racing out along the ground; jump or dodge them")]
        public bool ShockEnabled = true;
        [Tooltip("Only after the boss has enraged (MonsterAI.Enrage).")]
        public bool ShockOnlyEnraged = true;
        [Tooltip("Rings per slam and the gap between them (s).")]
        public int ShockWaves = 2;
        public float ShockGap = 0.5f;
        [Tooltip("Ring speed (m/s), how far it runs (m), and the width of the band that hurts (m). It starts at the slam radius.")]
        public float ShockSpeed = 7f;
        public float ShockMaxRadius = 11f;
        public float ShockBand = 0.9f;
        [Tooltip("Damage (share of the boss's attack) and knockback for a ring that catches her on the ground.")]
        public float ShockDamageMul = 0.6f;
        public float ShockKnockback = 5f;
        [Tooltip("Look: colour, the height of the glowing wall (m) and its brightness.")]
        public Color ShockColor = new Color(1f, 0.62f, 0.36f, 1f);
        public float ShockHeight = 0.35f;
        public float ShockBright = 0.8f;
    }
}
