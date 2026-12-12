using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Pond frogs (PondFrogs): small frogs sit on the lily pads, croak, hop pad to pad and dive when she comes close")]
        public bool PondFrogsEnabled = true;
        [Tooltip("Frogs per pond (never more than half its pads) and their size (body length, m).")]
        public int FrogsPerPond = 2;
        public float FrogSize = 0.1f;
        public Color FrogColor = new Color(0.40f, 0.60f, 0.24f);
        public Color FrogThroatColor = new Color(0.90f, 0.90f, 0.66f);
        public Color FrogEyeColor = new Color(0.10f, 0.08f, 0.05f);
        [Tooltip("Seconds between croaks (min, max; quicker at night), how long a croak lasts and how big the throat puffs (x its size).")]
        public Vector2 FrogCroakEvery = new Vector2(4f, 9f);
        public float FrogCroakSeconds = 0.9f;
        public float FrogCroakPuff = 1.3f;
        [Tooltip("She comes this close (m) and it dives: leap length (m), height (m) and time (s); it stays under (min, max s).")]
        public float FrogStartle = 2.2f;
        public float FrogDiveLeap = 0.9f;
        public float FrogDiveHeight = 0.22f;
        public float FrogDiveSeconds = 0.45f;
        public Vector2 FrogHide = new Vector2(6f, 11f);
        [Tooltip("Calm, now and then it hops to a free pad within reach (m): seconds between hops (min, max), height (m) and time (s).")]
        public Vector2 FrogHopEvery = new Vector2(12f, 25f);
        public float FrogHopReach = 1.4f;
        public float FrogHopHeight = 0.15f;
        public float FrogHopSeconds = 0.4f;
    }
}
