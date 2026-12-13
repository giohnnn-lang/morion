using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge launch (PlayerController.ChargeLaunch): her charged slash pops the creatures it hits into the air (never the boss)")]
        public bool ChargeLaunchEnabled = true;
    }
}
