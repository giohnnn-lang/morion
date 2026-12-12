using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Enrage (MonsterAI.Enrage): the boss, brought down to half health, stops and roars (rears up, then shudders), with a shockwave and a shake; from then on it is enraged for the rest of that life: faster, biting and slamming more often, red steam rising off it")]
        public bool EnrageEnabled = true;
        [Tooltip("Health share at or below which it enrages (once per life).")]
        public float EnrageHpShare = 0.5f;
        [Tooltip("The roar: its time (s), how high it rears (stretch share) and back (degrees), then how hard it shudders (squash share, shakes per second).")]
        public float EnrageRoarSeconds = 1.1f;
        public float EnrageRear = 0.22f;
        public float EnrageRearTilt = 14f;
        public float EnrageShudder = 0.12f;
        public float EnrageShudderRate = 18f;
        [Tooltip("Enraged: move speed (x), time between bites (x), time between slams (x).")]
        public float EnrageSpeedMul = 1.3f;
        public float EnrageAttackCdMul = 0.7f;
        public float EnrageSlamCdMul = 0.6f;
        [Tooltip("Look: colour, steam puffs every this many seconds, shockwave ring radius (m), camera shake, word shown over it (empty for none).")]
        public Color EnrageColor = new Color(1f, 0.35f, 0.2f);
        public float EnrageSteamEvery = 0.25f;
        public float EnrageRing = 6f;
        public float EnrageShake = 0.35f;
        public string EnrageText = "분노!";
    }
}
