using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Weather: rain comes and goes gradually and greys the day a little (Systems/WeatherSystem)")]
        [Tooltip("Seconds before the first change, then between changes (random in range); chance that a change brings rain.")]
        public Vector2 WeatherFirstChange = new Vector2(35f, 75f);
        public Vector2 WeatherChangeEvery = new Vector2(40f, 90f);
        [Range(0f, 1f)] public float WeatherRainChance = 0.4f;
        [Tooltip("Seconds for rain to build up and to die away (a forced change for tests/captures is instant).")]
        public float RainFadeIn = 4f;
        public float RainFadeOut = 6f;
        [Tooltip("Streaks per second at full rain, the square area they fall over around her (m), and the drop height (m).")]
        public float RainRate = 240f;
        public float RainArea = 16f;
        public float RainHeight = 13f;
        public Color RainColor = new Color(0.65f, 0.78f, 1f, 0.45f);
        [Tooltip("Rain sound level at full rain.")]
        public float RainVolume = 0.13f;
        [Tooltip("Grade at full rain, added to the time-of-day grade: a little darker, greyer and cooler.")]
        public float RainExposure = -0.18f;
        public float RainSaturation = -14f;
        public float RainTemperature = -6f;
        public float RainBloom = -0.1f;
    }
}
