using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Just parry flourish (HeroineMotion.JustTwirl)")]
        [Tooltip("After a just parry (PlayerController.JustParry) she spins her sword once in hand, the same spin as after a fight (Twirl*). Cut short as usual if she swings, rolls or is hit.")]
        public bool JustTwirlEnabled = true;
    }
}
