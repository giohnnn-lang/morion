using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Flee (MonsterAI.Flee): badly hurt, an ordinary creature may turn tail and scurry away from her for a few seconds, glancing back over its shoulder; if it is cornered it turns and bites at once. Never the boss or an elite; one roll per life; no rolls in the automated runs")]
        public bool FleeEnabled = true;
        [Tooltip("Health share at or below which it rolls once to flee, and the chance that it does.")]
        public float FleeHpShare = 0.3f;
        public float FleeChance = 0.45f;
        [Tooltip("How long it runs (s) and how fast (x its move speed).")]
        public float FleeSeconds = 2.8f;
        public float FleeSpeedMul = 1.2f;
        [Tooltip("Every this many seconds it glances back at her for a moment (s), slowing down (x speed) while it looks.")]
        public float FleeLookBackEvery = 0.9f;
        public float FleeLookBackSeconds = 0.22f;
        public float FleeLookBackSlow = 0.35f;
        [Tooltip("Scurry pose: hops per second, hop height (m), how low it crouches (share), forward lean and the rear-back while it glances (degrees).")]
        public float FleeHopRate = 4.5f;
        public float FleeHopHeight = 0.12f;
        public float FleeCrouch = 0.12f;
        public float FleeLean = 12f;
        public float FleeLookBackRear = 10f;
        [Tooltip("Cornered: if it moves less than this (m) over this time (s) while fleeing, it turns and bites.")]
        public float FleeStuckDistance = 0.35f;
        public float FleeStuckSeconds = 0.5f;
    }
}
