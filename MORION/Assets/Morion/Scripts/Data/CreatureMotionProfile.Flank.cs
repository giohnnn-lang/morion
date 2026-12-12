using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Flanking (MonsterAI.Flank): a fox closing in may not come straight at her but trot round her in a quick arc, the shorter way, to bite from behind; it runs low and eager, leaning forward. Ends behind her (then it bites), after FlankSeconds, or when it is hit. Not in the automated runs")]
        public bool FlankEnabled = true;
        [Tooltip("Species that do it (comma separated ids), chance each time she comes into range, range from her it starts in (m), seconds between tries.")]
        public string FlankSpecies = "fox";
        public float FlankChance = 0.35f;
        public float FlankMinRange = 2.2f;
        public float FlankMaxRange = 6f;
        public float FlankCooldown = 6f;
        [Tooltip("Circle radius round her (m), speed (x its move speed), how sharply it pulls back to the circle, how far round her back counts as behind (deg), longest it circles (s).")]
        public float FlankRadius = 2.4f;
        public float FlankSpeedMul = 1.35f;
        public float FlankPull = 1.2f;
        public float FlankBehindDeg = 50f;
        public float FlankSeconds = 2.5f;
        [Tooltip("Forward lean while it circles (deg) and the trot bob (share of height, bobs per second).")]
        public float FlankLeanDeg = 12f;
        public float FlankBob = 0.05f;
        public float FlankBobRate = 7f;
    }
}
