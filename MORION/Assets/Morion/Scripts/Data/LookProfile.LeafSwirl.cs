using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Leaf swirls (LeafSwirls): a strong gust now and then lifts a little whirl of leaves off the ground near her")]
        public bool LeafSwirlsEnabled = true;
        [Tooltip("A gust this strong (0..1, WindDirector.Gust01) starts one with this chance, at most one at a time, then none for this long (s). Not in rain or at night (night weight at or above the limit).")]
        [Range(0f, 1f)] public float SwirlGust = 0.72f;
        [Range(0f, 1f)] public float SwirlChance = 0.6f;
        public float SwirlCooldown = 12f;
        [Range(0f, 1f)] public float SwirlNightLimit = 0.7f;
        [Tooltip("Where: this far from her (min, max m), on open ground at most this far above or below her feet (m).")]
        public Vector2 SwirlRange = new Vector2(4f, 9f);
        public float SwirlStep = 1.5f;
        [Tooltip("The whirl: leaves (min, max), leaf length (m), how long it lasts (s), seconds to spin up and to die down, turning speed (deg/s), radius (min, max m), how high the leaves climb (m), and how fast it wanders with the wind (m/s at normal wind).")]
        public Vector2 SwirlLeaves = new Vector2(8f, 12f);
        public float SwirlLeafSize = 0.07f;
        public float SwirlSeconds = 3.5f;
        public float SwirlRise = 0.5f;
        public float SwirlFade = 0.8f;
        public float SwirlSpinDeg = 320f;
        public Vector2 SwirlRadius = new Vector2(0.2f, 0.6f);
        public float SwirlHeight = 1.2f;
        public float SwirlDrift = 0.8f;
        [Tooltip("When it dies down the leaves fly out (share of their turning speed), fall at this speed (m/s), lie on the ground this long (s) and shrink away over (s).")]
        public float SwirlThrow = 0.5f;
        public float SwirlLeafFall = 0.6f;
        public float SwirlRest = 3f;
        public float SwirlLeafFadeSeconds = 1f;
        public float SwirlSmoothness = 0.2f;
    }
}
