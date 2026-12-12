using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Ultimate - Dawn Bloom (Player/UltimateStrike): a gauge filled by fighting; when full, V gathers light around her in slow motion, then a ring of light petals blooms outward and strikes every foe it reaches")]
        public bool UltEnabled = true;
        public KeyCode UltKey = KeyCode.V;
        [Tooltip("Gauge gain (0..1 of a full gauge) for each hit she lands, extra for a critical hit, extra for a kill, and for each hit she takes.")]
        public float UltGainHit = 0.06f;
        public float UltGainCrit = 0.03f;
        public float UltGainKill = 0.1f;
        public float UltGainHurt = 0.05f;
        [Tooltip("Gathering: lasts this long (real seconds); time slows to this scale (eased in over the first part); the view pushes in by this many FOV degrees; she cannot be hit meanwhile (and this long after).")]
        public float UltWindup = 0.5f;
        public float UltSlowScale = 0.25f;
        public float UltSlowEase = 0.25f;
        public float UltFovPunch = 9f;
        public float UltGuardAfter = 0.25f;
        [Tooltip("The bloom: reaches this far (m) at this speed (m/s); each foe it reaches takes her attack x this (a crit as usual) and is thrown back this hard.")]
        public float UltRadius = 7f;
        public float UltWaveSpeed = 20f;
        public float UltDamageMul = 6f;
        public float UltKnock = 14f;
        [Tooltip("Release feel: hit stop (real s), camera shake (m) over (s), a downward camera kick (m), sparks at the centre and on each foe, and the light's flash intensity.")]
        public float UltHitStop = 0.12f;
        public float UltShake = 0.4f;
        public float UltShakeSeconds = 0.45f;
        public float UltKick = 0.25f;
        public int UltBurst = 60;
        public int UltBurstPerFoe = 14;
        public float UltLight = 9f;
        [Tooltip("Look: petals of light (count, length and width m), how far they tip up (deg) and turn as they fly (deg); the gathering ring starts this wide (x the radius); the light's colours (HDR glow).")]
        public int UltPetals = 10;
        public float UltPetalLength = 1.3f;
        public float UltPetalWidth = 0.45f;
        public float UltPetalTilt = 12f;
        public float UltPetalSpin = 25f;
        public float UltGatherRing = 0.45f;
        public float UltAfterSeconds = 0.5f;
        public Color UltColor = new Color(1f, 0.82f, 0.55f);
        public Color UltCoreColor = new Color(1f, 0.97f, 0.88f);
        public float UltGlow = 2.6f;
    }
}
