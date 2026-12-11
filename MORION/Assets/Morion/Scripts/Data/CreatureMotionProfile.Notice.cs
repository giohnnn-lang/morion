using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Notice (MonsterAI.Notice): spotting her, it stops, turns and gives a little startled hop before the chase")]
        public bool NoticeEnabled = true;
        [Tooltip("Length of the startle (s); it stands still and turns to her meanwhile.")]
        public float NoticeSeconds = 0.45f;
        [Tooltip("Hop height (m); squash before the hop and stretch at its top (share of height); rear-back tilt (deg).")]
        public float NoticeHop = 0.18f;
        public float NoticeSquash = 0.15f;
        public float NoticeStretch = 0.12f;
        public float NoticeTiltDeg = 8f;
        [Tooltip("No second startle within this many seconds, and it only forgets her once she is this many times its sight away.")]
        public float NoticeCooldown = 4f;
        public float NoticeForgetMul = 1.2f;
    }
}
