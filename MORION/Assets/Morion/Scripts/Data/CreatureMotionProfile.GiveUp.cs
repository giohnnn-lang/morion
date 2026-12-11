using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Give up (MonsterAI.GiveUp): losing her, it peers after her, huffs and settles before wandering off")]
        public bool GiveUpEnabled = true;
        [Tooltip("Length of the give-up (s); it stands still meanwhile.")]
        public float GiveUpSeconds = 1.0f;
        [Tooltip("Peering after her: stretch up (share of height) and rear-back tilt (deg).")]
        public float GiveUpPeer = 0.1f;
        public float GiveUpPeerTilt = 7f;
        [Tooltip("The huff: squash (share of height) and droop forward (deg), then a little jiggle as it settles.")]
        public float GiveUpHuff = 0.14f;
        public float GiveUpHuffTilt = 6f;
    }
}
