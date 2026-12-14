using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Sleep z's (UI SleepZ): a creature dozing at night lets little z's float up over its head")]
        public bool SleepZEnabled = true;
        [Tooltip("How drowsy (0..1, MonsterBounce drowsy weight) it must be, the wait before the first letter once it is (s), and the usual gap between letters (s, varies ±15%).")]
        [Range(0f, 1f)] public float SleepZThreshold = 0.7f;
        public float SleepZFirst = 0.6f;
        public float SleepZEvery = 1.2f;
        [Tooltip("How long a letter floats (s), its fade in / out as shares of that, and how fast the letters in the air fade once it wakes (s).")]
        public float SleepZLife = 2.4f;
        [Range(0.01f, 1f)] public float SleepZInShare = 0.15f;
        [Range(0.01f, 1f)] public float SleepZOutShare = 0.35f;
        public float SleepZWakeFade = 0.2f;
        [Tooltip("Its path: how far it rises (px), how far it sways side to side (px) and how often (swings per life), how far right of the head it starts (px), and its rocking tilt (deg).")]
        public float SleepZRise = 80f;
        public float SleepZSway = 14f;
        public float SleepZSwayHz = 1f;
        public float SleepZSideOffset = 16f;
        public float SleepZTiltDeg = 10f;
        [Tooltip("Its size: from and to (share of the font size) over its life; font size (px) and the small letter's share of it.")]
        public float SleepZScaleFrom = 0.5f;
        public float SleepZScaleTo = 1.15f;
        public int SleepZFontSize = 28;
        [Range(0.3f, 1f)] public float SleepZSmallShare = 0.75f;
        [Tooltip("The two letters that take turns, how high over the head they start (m), and only for creatures this close to the camera (m).")]
        public string SleepZSmallGlyph = "z";
        public string SleepZBigGlyph = "Z";
        public float SleepZHeadroom = 0.15f;
        public float SleepZMaxDistance = 30f;
        public Color SleepZColor = new Color(0.86f, 0.92f, 1f, 0.95f);
        public Color SleepZOutline = new Color(0.12f, 0.16f, 0.32f, 0.8f);
    }
}
