using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_CHILL: how frozen a creature looks while the ice nova's slow lasts (1 until the last ChillFadeOut seconds,
    // then down to 0). MonsterBounce.Chill turns it into a shiver, a hunch and frost glints; MonsterRim turns its rim
    // icy. Its movement is already slowed by the nova (SlowFactor / SlowUntil).
    public partial class MonsterAI
    {
        internal static HitFeelData Feel
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_feelFallback == null) _feelFallback = ScriptableObject.CreateInstance<HitFeelData>();
                return _feelFallback;
            }
        }
        static HitFeelData _feelFallback;

        public static float ChillShareAt(float slowFactor, float remaining, float fadeOut)
        {
            if (slowFactor >= 1f || remaining <= 0f) return 0f;
            return fadeOut <= 0f ? 1f : Mathf.Clamp01(remaining / fadeOut);
        }

        public static Color ChillRim(Color rim, Color icy, float strength, float share)
        {
            if (share <= 0f) return rim;
            var c = Color.Lerp(rim, icy, share);
            c.a = Mathf.Lerp(rim.a, strength, share);
            return c;
        }

        public float ChillShare
        {
            get
            {
                var D = Feel;
                if (!D.ChillEnabled || (_body != null && _body.IsDead)) return 0f;
                return ChillShareAt(SlowFactor, SlowUntil - Time.time, D.ChillFadeOut);
            }
        }
    }
}
