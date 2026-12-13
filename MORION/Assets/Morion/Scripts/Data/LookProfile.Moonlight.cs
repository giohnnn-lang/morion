using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Moonlight (Combat/WeaponSlash.Moonlight): moon blades shine brighter at night and shed silver motes")]
        public bool MoonlightEnabled = true;
        [Tooltip("ItemData.Id of the weapons the moon wakes.")]
        public string[] MoonlightWeapons = { "moonlit_blade" };
        [Tooltip("At full night the arc is this share brighter, and lingers this share longer (scaled by how dark it is).")]
        public float MoonlightBright = 0.4f;
        public float MoonlightLife = 0.3f;
        [Tooltip("Silver motes shed along the blade from this much night upward (0..1), one puff every MoonlightMoteEvery s at full night.")]
        [Range(0f, 1f)] public float MoonlightMoteFrom = 0.25f;
        public float MoonlightMoteEvery = 0.35f;
        public int MoonlightMotes = 3;
        public Color MoonlightColor = new Color(0.8f, 0.9f, 1f, 1f);
    }
}
