using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Sky dial (UI SkyDial): a small half-round window under the minimap where the sun and moon travel")]
        public bool SkyDialEnabled = true;
        [Tooltip("Width of the half-round window (px; its height is half of it), gap under the minimap (px), and where it sits (px from the top-right corner) when no minimap is found.")]
        public float SkyDialWidth = 116f;
        public float SkyDialGap = 8f;
        public Vector2 SkyDialFallback = new Vector2(-102f, -200f);
        [Tooltip("How far out the sun and moon travel (share of the window's radius), and their sizes (px).")]
        [Range(0.3f, 1f)] public float SkyDialOrbit = 0.7f;
        public float SkyDialSunSize = 26f;
        public float SkyDialMoonSize = 21f;
        [Tooltip("Slow spin of the sun's rays (deg/s) and the gentle glow pulse on the sun and moon (share, Hz).")]
        public float SkyDialRaySpin = 12f;
        [Range(0f, 0.3f)] public float SkyDialPulse = 0.06f;
        public float SkyDialPulseHz = 0.6f;
        [Tooltip("Stars: where they sit in the window (x -1..1 across, y 0..1 up), their size (px), twinkle speed (Hz) and below how much daylight (0..1) they start to show.")]
        public Vector2[] SkyDialStars = { new Vector2(-0.55f, 0.55f), new Vector2(-0.2f, 0.82f), new Vector2(0.18f, 0.62f), new Vector2(0.5f, 0.8f), new Vector2(0.66f, 0.38f), new Vector2(-0.72f, 0.24f) };
        public float SkyDialStarSize = 4f;
        public float SkyDialTwinkleHz = 1.1f;
        [Range(0.05f, 1f)] public float SkyDialStarsBelow = 0.45f;
        [Tooltip("Rain: from how wet (0..1) the little cloud shows, how many drops fall from it, how fast (px/s) and how long each streak is (px).")]
        [Range(0f, 1f)] public float SkyDialRainFrom = 0.12f;
        public int SkyDialDrops = 3;
        public float SkyDialDropSpeed = 34f;
        public float SkyDialDropLength = 7f;
        [Tooltip("The words under the window for each part of the day, and where each part starts (0 = sunrise, 0.25 = noon, 0.5 = sunset, 0.75 = midnight). Same count in both.")]
        public string[] SkyDialPhaseNames = { "새벽", "아침", "낮", "저녁", "밤" };
        public float[] SkyDialPhaseStarts = { 0.93f, 0.03f, 0.12f, 0.4f, 0.55f };
        public int SkyDialLabelSize = 16;
        [Tooltip("When the part of the day changes the word pops: how big (x) and for how long (s).")]
        public float SkyDialPopScale = 1.3f;
        public float SkyDialPopSeconds = 0.45f;
        [Tooltip("Sky colours at the top and low down for day, dusk and night (they blend with the sun the same way as the real sky).")]
        public Color SkyDialDayTop = new Color(0.42f, 0.68f, 0.95f, 1f);
        public Color SkyDialDayLow = new Color(0.78f, 0.9f, 1f, 1f);
        public Color SkyDialDuskTop = new Color(0.55f, 0.45f, 0.78f, 1f);
        public Color SkyDialDuskLow = new Color(1f, 0.66f, 0.45f, 1f);
        public Color SkyDialNightTop = new Color(0.08f, 0.1f, 0.26f, 1f);
        public Color SkyDialNightLow = new Color(0.2f, 0.22f, 0.42f, 1f);
        [Tooltip("How much the rain greys the window's sky (0..1 at full rain).")]
        [Range(0f, 1f)] public float SkyDialRainGrey = 0.45f;
        public Color SkyDialRainSky = new Color(0.55f, 0.58f, 0.64f, 1f);
        [Tooltip("Colours: rim, ground strip under the window, sun, moon, stars, rain cloud, raindrops, the word and its shadow.")]
        public Color SkyDialRim = new Color(1f, 0.93f, 0.78f, 0.95f);
        public Color SkyDialGround = new Color(0.14f, 0.12f, 0.2f, 0.9f);
        public Color SkyDialSun = new Color(1f, 0.86f, 0.4f, 1f);
        public Color SkyDialMoon = new Color(0.96f, 0.95f, 0.84f, 1f);
        public Color SkyDialStar = new Color(1f, 0.98f, 0.86f, 1f);
        public Color SkyDialCloud = new Color(0.9f, 0.92f, 0.96f, 0.95f);
        public Color SkyDialDrop = new Color(0.7f, 0.85f, 1f, 0.9f);
        public Color SkyDialText = new Color(1f, 0.96f, 0.88f, 1f);
        public Color SkyDialShadow = new Color(0f, 0f, 0f, 0.55f);
    }
}
