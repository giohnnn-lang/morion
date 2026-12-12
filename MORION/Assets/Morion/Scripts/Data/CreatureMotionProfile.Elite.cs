using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Elite (MonsterAI.Elite): now and then one of a kind spawns as an elite: bigger, tougher, hits harder, worth more, with a golden aura")]
        [Tooltip("Chance each time it spawns or respawns (never the boss, never in the automated runs).")]
        public bool EliteEnabled = true;
        public float EliteChance = 0.12f;
        [Tooltip("Body size, health and attack multipliers, extra defence, and the XP and gold multiplier when it falls.")]
        public float EliteScale = 1.3f;
        public float EliteHpMul = 2.5f;
        public float EliteAttackMul = 1.35f;
        public float EliteDefenseAdd = 1f;
        public float EliteRewardMul = 3f;
        [Tooltip("Aura: ground ring radius (x its size), spin (deg/s), pulse (Hz), colour and brightness; a golden mote rises every this many seconds.")]
        public float EliteRingRadius = 0.85f;
        public float EliteRingSpin = 70f;
        public float EliteRingPulseHz = 1.2f;
        public Color EliteColor = new Color(1f, 0.78f, 0.32f, 1f);
        public float EliteBrightness = 1.3f;
        public float EliteMoteEvery = 0.3f;
        [Tooltip("Shown in the kill log before its name.")]
        public string ElitePrefix = "정예";
    }
}
