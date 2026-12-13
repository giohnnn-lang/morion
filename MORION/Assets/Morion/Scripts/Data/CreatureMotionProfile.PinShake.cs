using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Pin shake (MonsterBounce.PinShake): shaking itself free when her arrows' pin wears off")]
        [Tooltip("When a pin (VolleyPin*) ends, it gives the quick shake of a wet animal (ShakeOff* numbers).")]
        public bool PinShakeEnabled = true;
    }
}
