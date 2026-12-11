using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Rain hunch (HeroineMotion.RainHunch): in the rain she hunches a little, shoulders up and head down")]
        public bool RainHunchEnabled = true;
        [Tooltip("Shoulders raised, head bowed and chest bent forward at full rain (deg).")]
        public float RainHunchShoulderDeg = 6f;
        public float RainHunchHeadDeg = 5f;
        public float RainHunchChestDeg = 2f;
        [Tooltip("How fast the hunch follows the rain (weight per second).")]
        public float RainHunchRate = 1.5f;
    }
}
