using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Ice patch (IcePatch): the ice nova cast on wet ground or in a pond freezes a patch that slows creatures on it")]
        public bool IcePatchEnabled = true;
        [Tooltip("Rain wetness (0..1) from which the ground is wet enough to freeze; and whether standing in pond water freezes the water too.")]
        [Range(0f, 1f)] public float IcePatchMinWet = 0.4f;
        public bool IcePatchInWater = true;
        [Tooltip("Patch radius as a share of the nova's radius, and how long it lasts (game s), with its fade in and fade out.")]
        public float IcePatchRadiusShare = 0.85f;
        public float IcePatchSeconds = 6f;
        public float IcePatchFadeIn = 0.25f;
        public float IcePatchFadeOut = 1.4f;
        [Tooltip("Frost colour (additive, drawn bright at the rim and along the cracks, dim in the middle) and brightness.")]
        public Color IcePatchColor = new Color(0.62f, 0.85f, 1f, 1f);
        public float IcePatchGlow = 0.55f;
        [Tooltip("Cracks running out from the middle; edge raggedness (share of the radius).")]
        public int IcePatchCracks = 6;
        [Range(0f, 0.4f)] public float IcePatchRagged = 0.14f;
        [Tooltip("Creatures on the ice move at this share of their speed; the slow lasts this long after they step off; seconds between checks.")]
        [Range(0.1f, 1f)] public float IcePatchSlow = 0.6f;
        public float IcePatchSlowHold = 0.6f;
        public float IcePatchTick = 0.25f;
    }
}
