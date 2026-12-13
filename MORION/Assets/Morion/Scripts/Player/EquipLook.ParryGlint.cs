using UnityEngine;

namespace Morion.Player
{
    // GEAR_PARRYGLINT: raising the blade for a parry (PlayerController.Parry) sends the equip shine up the held
    // weapon from hilt to tip in the parry's cold steel colour, so the open window shows on the sword itself.
    // Uses the equip glint's run (EquipLook.Glint); with no blade in hand nothing shows.
    public partial class EquipLook
    {
        public int ParryGlints { get; private set; }

        // Start the shine now; false with no blade to run along.
        internal bool ParryGlint(Color c)
        {
            if (Blade() == null) return false;
            BeginGlint(c, 0f);
            ParryGlints++;
            return true;
        }
    }
}
