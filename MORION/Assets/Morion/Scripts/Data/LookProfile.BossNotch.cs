using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Boss notch (BossBarUI.Notch): a mark on the boss bar where the boss will enrage; it pulses as the HP nears it and bursts when crossed")]
        public bool BossNotchEnabled = true;
        [Tooltip("The mark's colour before it is reached, the flash colour when it is crossed, and the dim colour it keeps after.")]
        public Color BossNotchColor = new Color(1f, 0.86f, 0.42f, 0.95f);
        public Color BossNotchCrossColor = new Color(1f, 0.55f, 0.2f, 1f);
        public Color BossNotchCrossedColor = new Color(0.55f, 0.32f, 0.22f, 0.7f);
        [Tooltip("The line's width (px), how far it reaches above and below the bar (px), and the size of the little diamond on top (px).")]
        public float BossNotchWidth = 3f;
        public float BossNotchOver = 3f;
        public float BossNotchGem = 9f;
        [Tooltip("Within this share of HP above the mark it starts to pulse (0..1), harder the closer it gets, at this rate (Hz) and up to this scale.")]
        [Range(0f, 1f)] public float BossNotchNear = 0.12f;
        public float BossNotchPulseHz = 3f;
        public float BossNotchPulseScale = 1.35f;
        [Tooltip("When crossed it bursts to this scale and settles back over this time (s).")]
        public float BossNotchPopScale = 2.2f;
        public float BossNotchPopSeconds = 0.45f;
    }
}
