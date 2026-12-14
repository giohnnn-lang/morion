using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Hum notes (FX HumNotes): while she taps her toe standing about, little music notes float up beside her head")]
        public bool HumEnabled = true;
        [Tooltip("A note every this many toe taps (HeroineMotion foot tap), only while the tapping is well under way (weight at least this).")]
        public int HumEveryTaps = 2;
        [Range(0f, 1f)] public float HumMinWeight = 0.5f;
        [Tooltip("Every this many notes the next one is a pair of beamed notes instead of a single one (0 = always single).")]
        public int HumBeamEvery = 3;
        [Tooltip("Size: the note's height (m).")]
        public float HumSize = 0.17f;
        [Tooltip("Where it starts: height on her (share of her height, plus metres) and how far out to the side (m). Notes take turns left and right when alternating is on.")]
        [Range(0.5f, 1.2f)] public float HumHeight = 0.92f;
        public float HumHeightAdd = 0.04f;
        public float HumSideStart = 0.2f;
        public bool HumAlternate = true;
        [Tooltip("Timing (s): whole life, pop-in, fade at the end.")]
        public float HumSeconds = 1.6f;
        public float HumPopIn = 0.18f;
        public float HumFadeOut = 0.45f;
        [Tooltip("Motion: how far it rises (m), drifts outward (m), sways side to side (m) at this rate (per s), and rocks (deg).")]
        public float HumRise = 0.42f;
        public float HumDrift = 0.16f;
        public float HumSway = 0.04f;
        public float HumSwayHz = 1.3f;
        public float HumTiltDeg = 14f;
        [Tooltip("At most this many notes out at once.")]
        public int HumMax = 8;
        [Tooltip("Note fills, used in turn (soft warm pastels to match the storybook look), the outline, and the shine on the note head.")]
        public Color[] HumColours =
        {
            new Color(1f, 0.62f, 0.72f, 1f),
            new Color(0.55f, 0.78f, 1f, 1f),
            new Color(1f, 0.84f, 0.4f, 1f),
            new Color(0.6f, 0.9f, 0.62f, 1f),
        };
        public Color HumRim = new Color(0.32f, 0.22f, 0.26f, 0.95f);
        public Color HumShine = new Color(1f, 1f, 1f, 0.9f);
        [Range(0f, 0.12f)] public float HumOutline = 0.045f;
    }
}
