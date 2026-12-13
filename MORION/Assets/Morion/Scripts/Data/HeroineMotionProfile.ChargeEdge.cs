using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge edge (EquipLook.ChargeEdge): a fully charged blade sheds sparks along its whole length while held")]
        public bool ChargeEdgeEnabled = true;
        [Tooltip("Seconds between sheds, sparks per shed, and how far towards white the colour goes (0 = ChargeColor).")]
        public float ChargeEdgeEvery = 0.06f;
        public int ChargeEdgeSparks = 2;
        [Range(0f, 1f)] public float ChargeEdgeWhiten = 0.25f;
    }
}
