using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Mushroom details (off unless the species asset turns them on)")]
        public bool ShroomDetails = false;
        [Tooltip("Top-heavy cap: a slow, loose spring for the extra lean (Hz, damping).")]
        public float CapHz = 2.6f;
        [Range(0f, 1f)] public float CapDamping = 0.22f;
        [Tooltip("Cap lags back when it speeds up, swings forward when it stops (deg per m/s^2).")]
        public float CapAccelDeg = 3f;
        [Tooltip("Cap leans out of turns (deg per deg/s).")]
        public float CapTurnDeg = 0.05f;
        public float CapMaxDeg = 14f;
        [Tooltip("When the waddle stops, the cap keeps rocking side to side (deg/s kick).")]
        public float CapStopKick = 60f;
        [Tooltip("Idle: slow plant-like sway (deg, Hz).")]
        public float ShroomIdleSwayDeg = 1.5f;
        public float ShroomIdleSwayHz = 0.22f;
        [Tooltip("Idle: a quick little shiver now and then.")]
        public Vector2 ShroomShiverEvery = new Vector2(5f, 10f);
        public float ShroomShiverDuration = 0.45f;
        public float ShroomShiverDeg = 1.8f;
        public float ShroomShiverHz = 13f;
        [Tooltip("A hit sets the cap wobbling (deg/s kick).")]
        public float ShroomHitKick = 160f;
    }
}
