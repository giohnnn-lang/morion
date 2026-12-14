using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Respawn wake (HeroineMotion.RespawnWake): back on her feet after falling, she comes to slowly")]
        public bool RespawnWakeEnabled = true;
        [Tooltip("How long she stays fully slumped (s), then how long she takes to straighten up (s).")]
        public float RespawnWakeHold = 0.35f;
        public float RespawnWakeRise = 1.1f;
        [Tooltip("At the start: how far her chest folds forward (deg), her chin drops (deg) and her shoulders sag (deg).")]
        public float RespawnWakeSlumpDeg = 14f;
        public float RespawnWakeHeadDeg = 16f;
        public float RespawnWakeShoulderDeg = 6f;
        [Tooltip("The groggy head shake: when it starts (s after getting up), how long it lasts (s), how far (deg) and how fast (Hz).")]
        public float RespawnWakeShakeAt = 0.8f;
        public float RespawnWakeShakeSeconds = 0.55f;
        public float RespawnWakeShakeDeg = 11f;
        public float RespawnWakeShakeHz = 3.2f;
        [Tooltip("Once she moves faster than this (m/s) the wake plays this many times faster, so she is never slumped while running.")]
        public float RespawnWakeMoveSpeed = 0.6f;
        public float RespawnWakeMoveHaste = 3f;
    }
}
