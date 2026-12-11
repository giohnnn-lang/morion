using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Shake off water (MonsterBounce.ShakeOff): stepping out of a pond after a while, it shakes itself dry")]
        public bool ShakeOffEnabled = true;
        [Tooltip("It shakes only after this long in the water (s).")]
        public float ShakeOffMinSeconds = 0.8f;
        [Tooltip("The shake: length (s), twist rate (Hz), peak twist (deg) and the squish that goes with it (share).")]
        public float ShakeOffSeconds = 0.5f;
        public float ShakeOffHz = 9f;
        public float ShakeOffYawDeg = 12f;
        public float ShakeOffSquish = 0.06f;
    }
}
