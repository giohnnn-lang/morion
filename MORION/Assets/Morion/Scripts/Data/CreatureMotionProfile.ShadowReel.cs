using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Shadow reel (MonsterAI.ShadowReel): the shadow strike's X cut sends a light creature reeling round")]
        public bool ShadowReelEnabled = true;
        [Tooltip("How far round it spins (deg), easing out like the just-parry spin (JustSpin*).")]
        public float ShadowReelDeg = 220f;
        [Tooltip("How long the spin takes (s).")]
        public float ShadowReelSeconds = 0.5f;
        [Tooltip("It stays reeling (staggered, no bite) at least this long (s).")]
        public float ShadowReelHold = 0.7f;
    }
}
