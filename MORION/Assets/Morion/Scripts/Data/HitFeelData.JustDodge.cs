using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Perfect dodge (Combat/JustDodge): a bite dodged at the last moment slows the world for a breath and readies a counter")]
        public bool JustEnabled = true;
        [Tooltip("The bite counts as dodged at the last moment when it reaches her within this many seconds of her dodge starting (the whole evade window is HeroineMotionProfile.DodgeEvadeSeconds).")]
        [Range(0f, 0.5f)] public float JustWindow = 0.12f;
        [Tooltip("World speed during the slow, real seconds it holds, then real seconds it eases back to normal.")]
        [Range(0.05f, 1f)] public float JustSlowScale = 0.35f;
        public float JustSlowHold = 0.22f;
        public float JustSlowEase = 0.35f;
        [Tooltip("Word over her instead of the usual dodge word.")]
        public string JustText = "완벽 회피";
        [Tooltip("Colour of the ring, sparks and light.")]
        public Color JustColor = new Color(0.55f, 0.90f, 1.00f, 1f);
        [Tooltip("Ring at her feet (m), sparks around her, and the flash of light.")]
        public float JustRingRadius = 2.6f;
        public int JustSparks = 14;
        public float JustLight = 3.5f;
        [Tooltip("Her next hit on a monster within this many real seconds (after the slow) is a counter: damage times this, counted as critical.")]
        public float JustBonusSeconds = 2.5f;
        public float JustBonusMul = 1.5f;
        public string JustBonusText = "완벽 반격";
        [Tooltip("Extra hit stop on that counter (real s).")]
        public float JustBonusStop = 0.06f;
    }
}
