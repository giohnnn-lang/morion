using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Fox details (off unless the species asset turns them on)")]
        public bool FoxDetails = false;
        [Tooltip("Leans into turns like a runner: deg of roll per deg/s of turn rate at full speed, and its limit.")]
        public float FoxBankPerDegS = 0.07f;
        public float FoxBankMax = 14f;
        public float FoxBankSmoothing = 9f;
        [Tooltip("Nose dips when braking, rises when speeding up (deg per m/s^2), springy so a stop rocks once.")]
        public float FoxAccelPitchDeg = 2.2f;
        public float FoxAccelPitchMax = 10f;
        public float FoxPitchHz = 3f;
        [Range(0f, 1f)] public float FoxPitchDamping = 0.38f;
        [Tooltip("Gallop reach: body stretches along its length mid-stride (fraction).")]
        public float FoxGallopStretch = 0.06f;
        [Tooltip("Idle sniff: every few seconds the nose dips and twitches.")]
        public Vector2 FoxSniffEvery = new Vector2(2.5f, 6f);
        public float FoxSniffDuration = 1.1f;
        public float FoxSniffDipDeg = 6f;
        public float FoxSniffTwitchDeg = 1.2f;
        public float FoxSniffTwitchHz = 9f;
        [Tooltip("Idle look-around: slow body turn left/right (deg) and how often (s).")]
        public float FoxLookAroundDeg = 12f;
        public Vector2 FoxLookAroundEvery = new Vector2(3f, 7f);
        [Tooltip("A hit snaps the body back (deg/s of pitch kick).")]
        public float FoxHitKick = 110f;
    }
}
