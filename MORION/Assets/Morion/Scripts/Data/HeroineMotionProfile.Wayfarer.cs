using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Wayfarer (PlayerController.Wayfarer): in her traveler's tunic, a long calm walk finds its rhythm and she covers ground faster")]
        public bool WayfarerEnabled = true;
        [Tooltip("ItemData.Id of the body gear made for the road.")]
        public string[] WayfarerItems = { "traveler_tunic" };
        [Tooltip("Seconds of moving with no swing and no blow taken before the rhythm starts, then seconds for it to build to full.")]
        public float WayfarerQuiet = 3f;
        public float WayfarerBuild = 4f;
        [Tooltip("Extra speed at full rhythm (0.12 = 12% faster).")]
        public float WayfarerBonus = 0.12f;
        [Tooltip("While she stands still the calm drains this many times faster than it built (a swing or a blow taken ends it at once).")]
        public float WayfarerFade = 2f;
        [Tooltip("Dust kicked up at her heels once the rhythm passes WayfarerDustFrom: one puff every WayfarerDustEvery s.")]
        public float WayfarerDustFrom = 0.4f;
        public float WayfarerDustEvery = 0.28f;
        public int WayfarerDust = 2;
        public Color WayfarerDustColor = new Color(0.86f, 0.78f, 0.62f, 0.8f);
    }
}
