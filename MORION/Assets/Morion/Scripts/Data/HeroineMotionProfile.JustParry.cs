using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Just parry (PlayerController.JustParry): a bite caught right as she raises her blade")]
        public bool JustParryEnabled = true;
        [Tooltip("How soon after the raise a catch counts as a just parry (s, inside ParryWindow).")]
        public float JustParrySeconds = 0.09f;
        [Tooltip("The word it shows in place of ParryText (the chain count still follows).")]
        public string JustParryText = "완벽!";
        [Tooltip("Look on top of the parry's own: gold sparks, a longer freeze (real s), a gold ground ring (m).")]
        public Color JustParryColor = new Color(1f, 0.84f, 0.38f, 1f);
        public int JustParrySparks = 14;
        public float JustParryStop = 0.05f;
        public float JustParryRing = 1.6f;
        [Tooltip("Extra share of the ultimate gauge on top of ParryGain.")]
        public float JustParryUltBonus = 0.03f;
    }
}
