using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Parry chain (PlayerController.ParryChain): parries one after another build a chain")]
        public bool ParryChainEnabled = true;
        [Tooltip("Longest pause between two parries that still keeps the chain (s).")]
        public float ParryChainGap = 2.2f;
        [Tooltip("How much bigger the sparks and ring get per link, and the most they grow (x).")]
        public float ParryChainGrow = 0.25f;
        public float ParryChainMax = 2f;
        [Tooltip("The link the word starts counting from, and its pattern ({0} = ParryText, {1} = link).")]
        public int ParryChainFrom = 2;
        public string ParryChainFormat = "{0} x{1}";
    }
}
