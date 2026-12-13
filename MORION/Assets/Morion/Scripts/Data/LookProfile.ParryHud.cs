using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Parry gauge (ParryGauge): a small round slot left of the skill hotbar showing her parry's cooldown, popping on a catch")]
        public bool ParryHudEnabled = true;
        [Tooltip("Size (px), and offset from the hotbar's left edge (x = gap, y = up).")]
        public float ParryHudSize = 46f;
        public Vector2 ParryHudOffset = new Vector2(16f, 2f);
        [Tooltip("Fill while cooling down, fill when ready, the flash on a catch and how long it fades (real s), the pop scale.")]
        public Color ParryHudFill = new Color(0.55f, 0.68f, 0.82f, 1f);
        public Color ParryHudReadyFill = new Color(0.78f, 0.9f, 1f, 1f);
        public Color ParryHudFlash = new Color(0.86f, 0.95f, 1f, 0.9f);
        public float ParryHudFlashSeconds = 0.35f;
        public float ParryHudPop = 1.22f;
        [Tooltip("Key letter and caption.")]
        public string ParryHudKey = "L";
        public string ParryHudCaption = "막기";
    }
}
