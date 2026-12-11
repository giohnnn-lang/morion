using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Soft contact (blob) shadows under characters")]
        [Tooltip("A soft round shadow on the ground under the heroine and every monster, so they read as standing on it even where the sun's shadow is thin or off to the side.")]
        public bool BlobShadowsEnabled = true;
        [Tooltip("Shadow colour (soft lavender, not black) and strength (alpha).")]
        public Color BlobColor = new Color(0.22f, 0.20f, 0.32f, 0.4f);
        [Range(0.05f, 1f)] public float BlobSoftness = 0.6f;
        [Tooltip("Diameter = the character's footprint (controller radius or mesh width) x this.")]
        public float BlobSizeMul = 2.4f;
        public float BlobMinDiameter = 0.5f;
        public float BlobMaxDiameter = 5f;
        [Tooltip("Above the ground the shadow fades out over this height (m) and grows a little.")]
        public float BlobFadeHeight = 2.5f;
        public float BlobGrowPerMeter = 0.15f;
        [Tooltip("Seconds for a dead monster's shadow to fade.")]
        public float BlobDeathFade = 0.6f;
    }
}
