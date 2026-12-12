using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Look at the attacker (HeroineMotion.LookThreat): a monster attacking her draws her eyes first")]
        public bool LookThreatEnabled = true;
        [Tooltip("An attacking monster's look score is multiplied by this (lower wins), so it beats a nearer idle one.")]
        [Range(0.05f, 1f)] public float LookThreatScoreMul = 0.35f;
        [Tooltip("While she watches an attacking monster, her head turns this many times quicker.")]
        public float LookThreatSnapMul = 1.8f;
    }
}
