using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Luck glint (Combat/WeaponSlash.LuckGlint): the wooden sword's lucky swing sweeps gold")]
        public bool LuckGlintEnabled = true;
        [Tooltip("The lucky swing's arc colour moves this share of the way to LuckGlintColor.")]
        [Range(0f, 1f)] public float LuckGlintTint = 0.7f;
        [Tooltip("The lucky arc is this share brighter, and lingers this share longer.")]
        public float LuckGlintBright = 0.4f;
        public float LuckGlintLife = 0.15f;
        public Color LuckGlintColor = new Color(1f, 0.86f, 0.35f, 1f);
    }
}
