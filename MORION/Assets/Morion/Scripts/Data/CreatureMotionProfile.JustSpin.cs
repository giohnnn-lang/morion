using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Just parry spin (MonsterAI.JustSpin): a just parry spins it round on the spot")]
        public bool JustSpinEnabled = true;
        [Tooltip("How far it turns (deg) and over how long (s); fast at first, easing to a stop. Afterwards it turns back to her as usual.")]
        public float JustSpinDeg = 300f;
        public float JustSpinSeconds = 0.45f;
    }
}
