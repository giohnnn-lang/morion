using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Hit chain: a counter at the right of the screen while she keeps landing hits")]
        public bool ComboEnabled = true;
        [Tooltip("The chain ends when no hit lands for this long (s), or when she is hit herself.")]
        public float ComboWindow = 2.4f;
        [Tooltip("The counter shows from this many hits.")]
        public int ComboShowFrom = 2;
        [Tooltip("Where it sits: offset from the right-middle of the screen (px at 1080p).")]
        public Vector2 ComboPosition = new Vector2(-170f, 90f);
        public int ComboNumberSize = 54;
        public int ComboLabelSize = 20;
        [Tooltip("Each hit pops the number to this scale; a spring brings it back.")]
        public float ComboPop = 1.35f;
        public float ComboSpring = 260f;
        public float ComboDamping = 16f;
        [Tooltip("Colour tiers: below Tier1 / from Tier1 / from Tier2 hits.")]
        public int ComboTier1 = 5;
        public int ComboTier2 = 10;
        public Color ComboColor = new Color(1f, 0.95f, 0.85f, 1f);
        public Color ComboColor1 = new Color(1f, 0.83f, 0.38f, 1f);
        public Color ComboColor2 = new Color(1f, 0.55f, 0.42f, 1f);
        public Color ComboShadow = new Color(0.32f, 0.16f, 0.08f, 0.8f);
        [Tooltip("A short cheer under the number at these counts (same order as ComboCheers).")]
        public int[] ComboMilestones = { 5, 10, 20, 30 };
        public string[] ComboCheers = { "좋아요!", "멋져요!", "최고예요!", "전설이에요!" };
        public float ComboCheerSeconds = 1.1f;
        public bool ComboMilestoneSfx = true;
        [Tooltip("A thin bar under the label shows the time left before the chain ends.")]
        public float ComboBarWidth = 120f;
        public Color ComboBarColor = new Color(1f, 0.9f, 0.7f, 0.85f);
    }
}
