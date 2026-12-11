using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Monster defeat: the final blow knocks the monster away, it spins, squashes into a puff, and a few motes drift up (Combat/MonsterAI)")]
        [Tooltip("How far the final blow knocks a monster along the hit (m); stops short of walls. The boss is never moved.")]
        public float DeathLaunch = 0.9f;
        [Tooltip("Pop up: time (s), hop height (m) and spin (deg). Then squash down: time (s) and extra spin (deg).")]
        public float DeathPopSeconds = 0.22f;
        public float DeathHop = 0.45f;
        public float DeathSpin = 220f;
        public float DeathSquashSeconds = 0.38f;
        public float DeathSquashSpin = 300f;
        [Tooltip("Sideways tilt during the pop (deg) and how flat the body gets at the end (height fraction).")]
        public float DeathTilt = 18f;
        [Range(0.01f, 1f)] public float DeathFlatten = 0.05f;
        [Tooltip("Puff of the monster's colour when it vanishes.")]
        public int DeathPuffs = 26;
        [Tooltip("Dust ring kicked out along the ground where it lands.")]
        public int DeathDust = 10;
        public float DeathDustSpeed = 2.2f;
        public Color DeathDustColor = new Color(0.86f, 0.80f, 0.68f, 0.8f);
        [Tooltip("Soft motes that drift up from the spot (count, rise speed, life, size), tinted toward white from the monster's colour.")]
        public int DeathMotes = 8;
        public float DeathMoteRise = 1.5f;
        public float DeathMoteLife = 1.1f;
        public float DeathMoteSize = 0.11f;
        [Range(0f, 1f)] public float DeathMoteWhiten = 0.55f;
        [Tooltip("Coming back after RespawnSeconds: grow-in time (s), overshoot and puff count.")]
        public float RespawnPopSeconds = 0.35f;
        public float RespawnOvershoot = 0.15f;
        public int RespawnPuffs = 12;
    }
}
