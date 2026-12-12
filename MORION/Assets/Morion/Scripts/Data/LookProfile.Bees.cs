using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Flower bees (FlowerBees): by day a few bees bumble from wildflower to wildflower near her, hovering over each head with a little buzz, and dodge away when she comes close")]
        public bool BeesEnabled = true;
        [Tooltip("Bees at once at full day, how far from her they visit flowers (m) and the size (x the base of about 3 cm long).")]
        public int BeeMax = 6;
        public float BeeRange = 12f;
        public float BeeSize = 2.2f;
        [Tooltip("At a flower: hover this high over the flower head (m), buzzing about by up to this much (m) at this rate (Hz); stay this long (min, max s).")]
        public float BeeHover = 0.1f;
        public float BeeBuzz = 0.03f;
        public float BeeBuzzHz = 2.6f;
        public Vector2 BeeDwell = new Vector2(1.2f, 3.5f);
        [Tooltip("Between flowers: the next flower is at most this far (m); flies at this speed (m/s), bowing up by this much (m) mid-way and weaving side to side by up to this much (m), this many times a second.")]
        public float BeeHopReach = 3f;
        public float BeeSpeed = 1.4f;
        public float BeeLift = 0.25f;
        public float BeeZig = 0.12f;
        public float BeeZigHz = 2.2f;
        [Tooltip("Coming and going: a new bee flies in from this far to the side (m) and this high (m); leaving (dusk or rain) it rises and flies off the same way.")]
        public float BeeArriveFar = 3f;
        public float BeeArriveHigh = 1.4f;
        [Tooltip("Dodging her: closer than this (m) or, when she runs faster than (m/s), this much farther (x), it darts away and up at (m/s) for (s), then finds another flower.")]
        public float BeeFleeRadius = 1.2f;
        public float BeeRunSpeed = 3.5f;
        public float BeeRunMul = 1.7f;
        public float BeeFleeSpeed = 2.4f;
        public float BeeFleeSeconds = 1.2f;
        public float BeeFleeRise = 0.6f;
        [Tooltip("Wings beat this fast (Hz) through this angle (deg); the body tips nose-down this much (deg) when flying.")]
        public float BeeWingHz = 32f;
        public float BeeWingDeg = 55f;
        public float BeeFlyPitch = 14f;
        [Tooltip("Colours: body, dark stripes and head, wings.")]
        public Color BeeBody = new Color(0.98f, 0.76f, 0.2f);
        public Color BeeStripe = new Color(0.17f, 0.12f, 0.08f);
        public Color BeeWing = new Color(0.92f, 0.95f, 1f);
    }
}
