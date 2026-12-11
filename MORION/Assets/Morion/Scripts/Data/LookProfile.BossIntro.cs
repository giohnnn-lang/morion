using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Boss intro: the boss bar slides in and fills up, and the boss's name is shown large once")]
        public bool BossIntroEnabled = true;
        [Tooltip("Bar: fade/slide time (s), slide distance (px), and how long the HP fill takes to sweep up (s).")]
        public float BossBarFade = 0.35f;
        public float BossBarSlide = 36f;
        public float BossIntroSweep = 1.1f;
        public float BossIntroSweepDelay = 0.25f;
        [Tooltip("The large name card under the bar: how long it stays (s), where (px from the top), sizes.")]
        public float BossIntroSeconds = 2.4f;
        public float BossIntroY = -215f;
        public int BossIntroNameSize = 46;
        public int BossIntroSubSize = 18;
        [Tooltip("Shown under the name (empty for none).")]
        public string BossIntroSubtitle = "동굴 깊은 곳의 주인";
        public Color BossIntroNameColor = new Color(1f, 0.86f, 0.62f, 1f);
        public Color BossIntroSubColor = new Color(1f, 0.93f, 0.82f, 0.95f);
        public Color BossIntroShadow = new Color(0.3f, 0.1f, 0.05f, 0.85f);
        [Tooltip("The intro plays again only after this many seconds away from the boss.")]
        public float BossIntroRepeatGap = 45f;
    }
}
