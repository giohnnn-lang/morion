using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // COMBAT_RAINQUENCH: rain cools her heated iron longsword (PlayerController.IronTemper) sooner: in the heaviest
    // rain it holds its heat for only RainQuenchHoldShare of the usual time, so in a storm she has to keep landing
    // blows to keep it hot. While it is hot in the rain the drops hiss off it in small puffs of steam
    // (EquipLook.RainQuench). Numbers: HeroineMotionProfile.RainQuench*.
    public partial class PlayerController
    {
        internal static float? QuenchWetForTest;   // self-tests: pretend the rain is this wet (0..1)

        public static float QuenchWetNow => QuenchWetForTest ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);

        // Rule: how strongly rain `wet` quenches (0 below `from`, rising to 1 at the heaviest rain).
        public static float QuenchShare(float wet, float from)
        {
            float f = Mathf.Clamp01(from);
            if (wet <= f) return 0f;
            return f >= 1f ? 0f : Mathf.Clamp01((wet - f) / (1f - f));
        }

        // Rule: how long (s) the blade holds its heat at quench share q.
        public static float QuenchHold(float hold, float q, float heavyShare)
            => Mathf.Max(0f, hold) * Mathf.Lerp(1f, Mathf.Clamp(heavyShare, 0.1f, 1f), Mathf.Clamp01(q));

        public float QuenchNow => MP.RainQuenchEnabled ? QuenchShare(QuenchWetNow, MP.RainQuenchFrom) : 0f;

        float TemperHoldNow() => QuenchHold(MP.IronTemperHold, QuenchNow, MP.RainQuenchHoldShare);

        internal float TemperHoldNowForTest => TemperHoldNow();
    }
}
