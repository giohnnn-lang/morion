using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Mantle bow (MonsterBounce.MantleBow): a slime that spots her in the king's mantle bows to it once its startle is over")]
        public bool MantleBowEnabled = true;
        [Tooltip("How long the bow lasts (s), how far it dips forward (deg) and how much it squashes down with it (share).")]
        public float MantleBowSeconds = 0.7f;
        public float MantleBowDeg = 22f;
        public float MantleBowSquash = 0.08f;
    }
}
