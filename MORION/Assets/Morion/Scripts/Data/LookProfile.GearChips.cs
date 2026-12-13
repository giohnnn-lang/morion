using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Gear charm chips (UI/GearChips): small round chips over the parry slot while a worn gear's effect is at work")]
        public bool GearChipsEnabled = true;
        [Tooltip("Chip size (px), gap between chips, and where the row starts against the parry slot's centre (up is +y).")]
        public float GearChipSize = 26f;
        public float GearChipGap = 4f;
        public Vector2 GearChipOffset = new Vector2(0f, 40f);
        [Tooltip("Letter and colour of each chip: the moon blade awake at night, the fox charm's burst, the leaf circlet gathering, the spore ring resting.")]
        public string GearChipMoonGlyph = "월";
        public Color GearChipMoonColor = new Color(0.62f, 0.78f, 1f, 1f);
        public string GearChipFoxGlyph = "여";
        public Color GearChipFoxColor = new Color(1f, 0.62f, 0.28f, 1f);
        public string GearChipLeafGlyph = "잎";
        public Color GearChipLeafColor = new Color(0.55f, 0.88f, 0.42f, 1f);
        public string GearChipSporeGlyph = "포";
        public Color GearChipSporeColor = new Color(0.98f, 0.55f, 0.6f, 1f);
        [Tooltip("The guardian shield's ward after a parry (UI_WARDCHIP).")]
        public string GearChipWardGlyph = "수";
        public Color GearChipWardColor = new Color(0.45f, 0.75f, 0.98f, 1f);
        [Tooltip("The dawn light lingering on her blade after her ultimate (UI_GLOWCHIP).")]
        public string GearChipGlowGlyph = "빛";
        public Color GearChipGlowColor = new Color(1f, 0.86f, 0.5f, 1f);
        [Tooltip("The iron longsword's heat as its landed swings stack up (UI_HEATCHIP).")]
        public string GearChipHeatGlyph = "열";
        public Color GearChipHeatColor = new Color(1f, 0.48f, 0.2f, 1f);
        [Tooltip("The traveler's tunic's walking rhythm on a long calm walk (UI_ROADCHIP).")]
        public string GearChipRoadGlyph = "길";
        public Color GearChipRoadColor = new Color(0.86f, 0.74f, 0.5f, 1f);
        [Tooltip("UI_LUCKCHIP: the wooden sword's beginner's luck, filling toward its next lucky blow.")]
        public string GearChipLuckGlyph = "운";
        public Color GearChipLuckColor = new Color(0.62f, 1f, 0.5f, 1f);
        [Tooltip("A chip pops this much bigger as it appears.")]
        public float GearChipPop = 1.25f;
    }
}
