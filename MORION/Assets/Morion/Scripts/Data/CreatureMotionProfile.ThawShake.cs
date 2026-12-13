using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Thaw shake (MonsterBounce.ThawShake): as the ice melts off a frozen creature it shakes itself free")]
        public bool ThawShakeEnabled = true;
        [Tooltip("The shake: length (s), twist rate (Hz), peak twist (deg) and the squish that goes with it (share).")]
        public float ThawShakeSeconds = 0.75f;
        public float ThawShakeHz = 10f;
        public float ThawShakeYawDeg = 18f;
        public float ThawShakeSquish = 0.08f;
        [Tooltip("The boss shakes smaller: share of the twist and squish.")]
        public float ThawShakeBossShare = 0.5f;
        [Tooltip("It stands where it is while it shakes, then takes up the chase again.")]
        public bool ThawShakeHold = true;
        [Tooltip("Ice chips flung off during the shake, in two bursts (at ThawChipAt1 and ThawChipAt2 of the shake).")]
        public int ThawChips = 14;
        public float ThawChipAt1 = 0.3f;
        public float ThawChipAt2 = 0.6f;
        public Color ThawChipColor = new Color(0.78f, 0.92f, 1f);
    }
}
