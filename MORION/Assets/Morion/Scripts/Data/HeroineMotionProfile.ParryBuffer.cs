using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Parry buffer (PlayerController.ParryBuffer): a press just before the parry is ready again still counts")]
        public bool ParryBufferEnabled = true;
        [Tooltip("How close to the end of the cooldown a press is kept (s).")]
        public float ParryBufferSeconds = 0.15f;
    }
}
