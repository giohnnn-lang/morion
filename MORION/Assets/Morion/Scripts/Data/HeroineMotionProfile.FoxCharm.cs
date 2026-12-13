using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Fox charm (PlayerController.FoxCharm): with a fox charm worn, a dodge ends in a short burst of speed trailing fox-fire")]
        public bool FoxCharmEnabled = true;
        [Tooltip("ItemData.Id of the accessories that carry the fox's quickness.")]
        public string[] FoxCharmItems = { "fox_charm" };
        [Tooltip("How long the burst lasts after the dodge ends (s), and her speed at its start (x run speed, easing back to 1).")]
        public float FoxCharmSeconds = 0.9f;
        public float FoxCharmSpeedMul = 1.2f;
        [Tooltip("Fox-fire wisps left at her feet while the burst lasts: one puff every FoxCharmWispEvery s.")]
        public float FoxCharmWispEvery = 0.07f;
        public int FoxCharmWisps = 2;
        public Color FoxCharmColor = new Color(1f, 0.6f, 0.25f, 1f);
    }
}
