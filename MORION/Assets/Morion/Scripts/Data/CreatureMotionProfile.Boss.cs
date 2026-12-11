using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Boss (BossPulse; off unless the boss asset turns it on)")]
        public bool BossDetails = false;
        [Tooltip("Move the mesh under a runtime 'MotionPivot' at its base so pose, tilt and squash happen from the ground (and the CharacterController is no longer scaled). Children are re-parented at runtime only; the scene is not changed.")]
        public bool BossUsePivot = true;
        [Tooltip("Breathing: speed (rad/s), height swell and side shrink (fractions).")]
        public float BossBreathRate = 2.4f;
        public float BossBreathY = 0.07f;
        public float BossBreathXZ = 0.045f;
        [Tooltip("Inhale share of a breath (heavy: slow exhale).")]
        [Range(0.2f, 0.8f)] public float BossInhaleShare = 0.38f;
        [Tooltip("Slow second rhythm on top (fraction, x breath rate), so it never looks like a metronome.")]
        public float BossBreathSecondary = 0.015f;
        public float BossBreathSecondaryRate = 0.37f;
        [Tooltip("How much of MonsterAI's attack pose the boss shows: offset (x, it is big), tilt and squash.")]
        public float BossPoseOffsetScale = 2.4f;
        public float BossPoseTiltScale = 0.6f;
        public float BossPoseSquashScale = 1f;
        [Tooltip("Jelly spring for squash (hit and slam), and a wobble spring for tilt.")]
        public float BossJellyHz = 2.8f;
        [Range(0f, 1f)] public float BossJellyDamping = 0.3f;
        public float BossWobbleHz = 2f;
        [Range(0f, 1f)] public float BossWobbleDamping = 0.3f;
        public float BossHitJellyKick = 0.8f;
        public float BossHitWobbleKick = 50f;
        [Tooltip("Landing of the pounce: jelly splat (kick) and a dust ring (puffs, radius m).")]
        public float BossSlamJellyKick = 1.4f;
        public int BossSlamPuffs = 18;
        public float BossSlamDustRadius = 1.4f;
        [Tooltip("Leans into speed changes while moving (deg per m/s^2, max).")]
        public float BossAccelLeanDeg = 1.5f;
        public float BossLeanMax = 6f;
    }
}
