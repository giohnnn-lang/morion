using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Panic to the pond (MonsterAI.PanicPond): a burning creature in a panic makes for nearby water")]
        public bool PanicPondEnabled = true;
        [Tooltip("A pond whose shore is within this many metres pulls the panic run toward it.")]
        public float PanicPondReach = 14f;
        [Tooltip("How much the run turns toward the water (0 = straight away from her as before, 1 = straight at the pond).")]
        [Range(0f, 1f)] public float PanicPondShare = 0.8f;
        [Tooltip("Zigzag while heading for the water, as a share of the normal panic zigzag (it knows where it is going).")]
        [Range(0f, 1f)] public float PanicPondZigScale = 0.4f;
    }
}
