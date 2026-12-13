using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Equip glint (EquipLook.Glint): a new weapon in hand gets a shine that runs from hilt to tip")]
        [Tooltip("A beat after she takes a new weapon in hand, a bright point runs up the blade from the hilt to the tip, shedding sparkles, and flashes as a star at the tip.")]
        public bool EquipGlintEnabled = true;
        [Tooltip("Seconds after the new weapon before the shine starts, and seconds it takes to run up the blade.")]
        public float EquipGlintDelay = 0.15f;
        public float EquipGlintSeconds = 0.4f;
        [Tooltip("Sparkles shed along the way (bursts), sparks per burst, and sparks in the star at the tip.")]
        public int EquipGlintSteps = 7;
        public int EquipGlintStepSparks = 2;
        public int EquipGlintTipSparks = 9;
        [Tooltip("Share of white mixed into the weapon's rarity colour, and the flash of light at the tip.")]
        [Range(0f, 1f)] public float EquipGlintWhite = 0.55f;
        public float EquipGlintLight = 1.4f;
    }
}
