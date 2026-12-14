using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Dawn sprouts (FX DawnSprouts): little flowers spring up behind the ultimate's wave of light petals, then wilt away")]
        public bool SproutsEnabled = true;
        [Tooltip("How many flowers per square metre the wave leaves, never closer to her than this (m), and at most this many at once.")]
        public float SproutDensity = 0.3f;
        public float SproutMinRadius = 1.2f;
        public int SproutMax = 110;
        [Tooltip("Flower height (m) with a random spread (share), and the head's width over its height.")]
        public float SproutHeight = 0.26f;
        [Range(0f, 0.6f)] public float SproutSizeSpread = 0.35f;
        [Range(0.3f, 1.5f)] public float SproutHeadShare = 0.75f;
        [Tooltip("Timing (s): a random wait after the wave passes (up to), growing (with a small overshoot), standing (with a random spread share), wilting away.")]
        public float SproutDelayMax = 0.18f;
        public float SproutGrow = 0.35f;
        public float SproutLife = 6f;
        [Range(0f, 0.6f)] public float SproutLifeSpread = 0.3f;
        public float SproutWilt = 1.4f;
        [Tooltip("How far each sways (deg) and how fast (per s), and how far the head droops as it wilts (deg).")]
        public float SproutSwayDeg = 6f;
        public float SproutSwayHz = 0.7f;
        public float SproutDroopDeg = 70f;
        [Tooltip("Petal colours, used at random (soft dawn tones); the flower's middle; the stem.")]
        public Color[] SproutPetals =
        {
            new Color(1f, 0.78f, 0.62f, 1f),
            new Color(1f, 0.9f, 0.55f, 1f),
            new Color(1f, 0.66f, 0.74f, 1f),
            new Color(0.98f, 0.96f, 0.9f, 1f),
        };
        public Color SproutMiddle = new Color(1f, 0.72f, 0.2f, 1f);
        public Color SproutStem = new Color(0.36f, 0.62f, 0.3f, 1f);
    }
}
