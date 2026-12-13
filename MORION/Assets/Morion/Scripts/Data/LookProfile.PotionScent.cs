using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Potion scent (RestoreFx.PotionScent): a ring of soft wisps in the potion's colour drifts out from her")]
        public bool PotionScentEnabled = true;
        [Tooltip("How many wisps, how far from her they start (m) and at what heights (m).")]
        public int PotionScentWisps = 14;
        public float PotionScentStart = 0.35f;
        public float PotionScentHeightMin = 0.5f;
        public float PotionScentHeightMax = 1.1f;
        [Tooltip("How fast they drift out (m/s; matches how fast creatures catch the smell), rise (m/s) and curl sideways (m/s).")]
        public float PotionScentSpeed = 4f;
        public float PotionScentRise = 0.35f;
        public float PotionScentCurl = 0.6f;
        [Tooltip("How long each wisp lasts (s) and how big it is (m).")]
        public float PotionScentLife = 1.3f;
        public float PotionScentSize = 0.14f;
        [Tooltip("Wisp colours for the red and the blue potion (alpha = how strong).")]
        public Color PotionScentRed = new Color(1f, 0.6f, 0.68f, 0.55f);
        public Color PotionScentBlue = new Color(0.6f, 0.8f, 1f, 0.55f);
    }
}
