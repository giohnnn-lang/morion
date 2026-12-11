using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Slime jelly (off unless the species asset turns it on)")]
        public bool SlimeJelly = false;
        [Tooltip("Jelly body: a spring that chases the hop squash and overshoots, so the slime keeps wobbling after each landing.")]
        public float JellyHz = 5.5f;
        [Range(0f, 1f)] public float JellyDamping = 0.28f;
        [Tooltip("0 = plain squash, 1 = all jelly.")]
        [Range(0f, 1f)] public float JellyFollow = 0.85f;
        [Tooltip("How much the body keeps its volume (gets wider when it squashes).")]
        [Range(0f, 1f)] public float JellyVolumeKeep = 0.9f;
        [Tooltip("Extra splat on each touchdown (velocity kick, height fraction per s).")]
        public float JellyLandKick = 0.9f;
        [Tooltip("Body sways back when it speeds up (deg per m/s^2) and leans out of turns (deg per deg/s).")]
        public float JiggleAccelDeg = 2.5f;
        public float JiggleTurnDeg = 0.04f;
        public float JiggleMaxDeg = 12f;
        public float JiggleHz = 3.5f;
        [Range(0f, 1f)] public float JiggleDamping = 0.3f;
        [Tooltip("A hit squashes the jelly (height fraction per s) and wobbles it (deg/s).")]
        public float HitJellyKick = 2.6f;
        public float HitWobbleKick = 140f;
        [Tooltip("Idle fidget: every few seconds a still slime pulls itself up and plops back.")]
        public Vector2 FidgetEvery = new Vector2(3f, 7f);
        public float FidgetKick = 1.4f;
    }
}
