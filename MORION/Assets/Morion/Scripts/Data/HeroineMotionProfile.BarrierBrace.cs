using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Barrier brace (HeroineMotion.BarrierBrace): a blow her barrier takes whole still rocks her a little")]
        public bool BarrierBraceEnabled = true;
        [Tooltip("Share (0..1) of the hurt reaction's tip, hip shove and head turn (HitReact*) she gives to a blow the barrier takes.")]
        public float BarrierBraceShare = 0.4f;
    }
}
