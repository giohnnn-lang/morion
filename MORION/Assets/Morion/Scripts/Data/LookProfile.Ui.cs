using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("UI skin: warm, rounded storybook panels instead of dark square boxes")]
        public bool UiSkinEnabled = true;
        [Tooltip("Panel fill (top of its soft vertical shading) and its rounded rim.")]
        public Color UiPanel = new Color(0.43f, 0.29f, 0.26f, 0.95f);
        public Color UiPanelRim = new Color(0.98f, 0.85f, 0.63f, 0.95f);
        [Tooltip("How much darker the bottom of a panel is (0 = flat).")]
        [Range(0f, 0.4f)] public float UiPanelShade = 0.16f;
        [Tooltip("Icon slot fill, and how far rarity/state frame colours are softened toward warm cream (0 = as given).")]
        public Color UiSlotFill = new Color(0.58f, 0.42f, 0.36f, 0.92f);
        [Range(0f, 0.6f)] public float UiFrameSoften = 0.22f;
        public Color UiButton = new Color(0.58f, 0.40f, 0.34f, 0.96f);
        [Tooltip("Soft warm shadow under text (replaces the hard black outline).")]
        public Color UiTextShadow = new Color(0.22f, 0.11f, 0.08f, 0.6f);
        [Tooltip("Corner radius of panels and slots (pixels of the generated sprite; the slice keeps it crisp).")]
        public float UiPanelRadius = 22f;
        public float UiSlotRadius = 14f;
        [Tooltip("Panels pop in when opened: start scale and time (s).")]
        public float UiPopScale = 0.93f;
        public float UiPopTime = 0.16f;
        [Tooltip("Selected slot: grown scale and spring speed.")]
        public float UiSelectScale = 1.1f;
        public float UiSelectSpring = 18f;
        [Tooltip("List rows (shop): the selected row slides this far right (px); a refused action shakes the row this far " +
                 "for UiDenyShakeTime s; a done action flashes the row toward UiDoneFlash for UiDoneFlashTime s.")]
        public float UiRowSlide = 10f;
        public float UiDenyShake = 7f;
        public float UiDenyShakeTime = 0.3f;
        public Color UiDoneFlash = new Color(1f, 0.95f, 0.75f, 0.95f);
        public float UiDoneFlashTime = 0.35f;
    }
}
