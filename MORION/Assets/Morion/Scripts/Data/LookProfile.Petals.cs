using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Petal puffs (PetalPuffs): petals knocked loose from the wildflowers flutter down with the wind and settle")]
        public bool PetalPuffsEnabled = true;
        [Tooltip("Petal length (m), how many can be in the air or on the ground at once, and how glossy they are.")]
        public float PetalSize = 0.045f;
        public int PetalMax = 90;
        public float PetalSmoothness = 0.35f;
        [Tooltip("Running through flowers: her speed that knocks petals loose (m/s), reach around her feet (m), chance per clump, petals per clump (min, max), upward pop (m/s), share of her velocity they take, and seconds before the same clump sheds again.")]
        public float PetalKickSpeed = 1.6f;
        public float PetalKickRadius = 0.45f;
        [Range(0f, 1f)] public float PetalKickChance = 0.7f;
        public Vector2 PetalKickCount = new Vector2(2f, 4f);
        public float PetalKickUp = 1.1f;
        public float PetalKickCarry = 0.35f;
        public float PetalClumpCooldown = 3.5f;
        [Tooltip("A hit landing in flowers: reach around the one hit (m), clumps that shed at most, petals per clump (min, max) and extra on a kill, push along the hit (m/s) and upward pop (m/s).")]
        public float PetalHitRadius = 1f;
        public int PetalHitClumps = 3;
        public Vector2 PetalHitCount = new Vector2(3f, 5f);
        public int PetalKillExtra = 3;
        public float PetalHitPush = 1.4f;
        public float PetalHitUp = 1.6f;
        [Tooltip("Random sideways spread at release (m/s).")]
        public float PetalSpread = 0.5f;
        [Tooltip("Flight: pull down (m/s2) toward a slow falling speed (m/s), how fast they take up the wind (1/s), wind speed at normal wind (m/s) and its direction (x, z).")]
        public float PetalGravity = 2f;
        public float PetalFallSpeed = 0.42f;
        public float PetalDrag = 2.2f;
        public float PetalWindSpeed = 0.35f;
        public Vector2 PetalWindDir = new Vector2(1f, 0.55f);
        [Tooltip("Side-to-side flutter while falling (m/s, Hz) and tumble (deg/s).")]
        public float PetalFlutterAmp = 0.3f;
        public float PetalFlutterHz = 1.5f;
        public float PetalSpinDeg = 280f;
        [Tooltip("On the ground: seconds to lie flat, seconds it stays, seconds it shrinks away; on a pond it drifts with the wind (share) and leaves a ring (scale).")]
        public float PetalSettleSeconds = 0.35f;
        public float PetalRestSeconds = 5f;
        public float PetalFadeSeconds = 1.5f;
        public float PetalFloatDrift = 0.15f;
        public float PetalRingScale = 0.15f;
    }
}
