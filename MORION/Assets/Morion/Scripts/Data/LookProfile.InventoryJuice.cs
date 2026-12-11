using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Inventory feel: sounds on moving and acting, the worn slot pops and glows on equip, a refusal shakes")]
        public bool InvJuice = true;
        [Tooltip("Equip: the worn slot springs from this scale, with this spring and damping, and glows in this colour for this long (s).")]
        public float InvEquipPop = 1.32f;
        public float InvEquipSpring = 240f;
        public float InvEquipDamping = 14f;
        public Color InvEquipFlash = new Color(1f, 0.9f, 0.55f, 0.85f);
        public float InvEquipFlashTime = 0.5f;
        [Tooltip("Sparkles around the heroine when she puts something on (0 = none) and their colour.")]
        public int InvEquipSparkles = 14;
        public Color InvEquipSparkleColor = new Color(1f, 0.88f, 0.5f);
        [Tooltip("Refusal (can't equip / sell / enhance): the selected cell shakes this many px for this long (s).")]
        public float InvDenyShake = 7f;
        public float InvDenyTime = 0.28f;
        [Tooltip("Enhance success: the selected cell gets this extra kick in its spring.")]
        public float InvEnhanceKick = 6f;
    }
}
