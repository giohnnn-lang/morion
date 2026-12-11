using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Rain splashes: drops bounce on the ground around her and dimple the ponds (Systems/RainSplash)")]
        public bool RainSplashEnabled = true;
        [Tooltip("Ground splashes per second at full rain, within this radius of her (m).")]
        public float RainSplashRate = 45f;
        public float RainSplashRadius = 8f;
        [Tooltip("Droplets per splash (min, max), their bounce speed, life (s) and size.")]
        public Vector2Int RainSplashDroplets = new Vector2Int(2, 3);
        public float RainSplashBounce = 0.9f;
        public float RainSplashLife = 0.2f;
        public float RainSplashSize = 0.035f;
        public Color RainSplashColor = new Color(0.78f, 0.88f, 1f, 0.7f);
        [Tooltip("Pond dimples per square metre per second at full rain (ponds within RainPondRange m), and their ring size (1 = a footstep ring).")]
        public float RainPondRingRate = 0.55f;
        public float RainPondRange = 26f;
        public float RainPondRingScale = 0.45f;
    }
}
