using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Counter: a creature dizzy after a missed charge takes a harder hit (Combatant.Counter) and shows stars (DizzyStars)")]
        [Tooltip("The first hit on it while dizzy: damage multiplier, counts as critical, extra hit stop (real s), text shown.")]
        public bool CounterEnabled = true;
        public float CounterMul = 1.6f;
        public float CounterHitStop = 0.08f;
        public string CounterText = "반격!";
        [Tooltip("Stars circling above its head while dizzy: count, size (m), circle radius (m), spin (deg/s), colour (HDR via brightness).")]
        public int DizzyStarCount = 3;
        public float DizzyStarSize = 0.16f;
        public float DizzyStarRadius = 0.35f;
        public float DizzyStarSpin = 300f;
        public Color DizzyStarColor = new Color(1f, 0.88f, 0.45f, 1f);
        public float DizzyStarBrightness = 1.8f;
    }
}
