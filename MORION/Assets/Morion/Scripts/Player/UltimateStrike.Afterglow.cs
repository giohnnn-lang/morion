using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // ULT_AFTERGLOW: when the Dawn Bloom fades, its light stays on her blade for UltAfterglowSeconds. Meanwhile the
    // blade sheds golden motes (EquipLook.Afterglow) and each swing bites with a spray of golden sparks and lands
    // harder (PlayerController.Afterglow), the bonus easing off as the light fades. The extra damage is gameplay,
    // so it is off in automated runs unless a test turns it on; the light always shows. Numbers: HitFeelData.UltAfterglow*.
    public partial class UltimateStrike
    {
        float _glowUntil = -99f, _glowLen = 1f;
        public int Afterglows { get; private set; }
        public float AfterglowLeft => Mathf.Max(0f, _glowUntil - Time.time);
        public float AfterglowShare => _glowLen > 0f ? Mathf.Clamp01(AfterglowLeft / _glowLen) : 0f;   // 1 as it starts, 0 when gone

        // Rule: the damage multiplier with `share` of the afterglow left.
        public static float AfterglowMul(float share, float damage) => 1f + Mathf.Max(0f, damage) * Mathf.Clamp01(share);

        partial void AfterglowBegin(HitFeelData D)
        {
            if (D == null || !D.UltAfterglowEnabled || D.UltAfterglowSeconds <= 0f) return;
            StartAfterglow(D.UltAfterglowSeconds);
        }

        void StartAfterglow(float seconds)
        {
            _glowLen = Mathf.Max(0.01f, seconds);
            _glowUntil = Time.time + _glowLen;
            Afterglows++;
        }

        internal static HitFeelData Feel => F;
        internal void AfterglowForTest(float seconds) => StartAfterglow(seconds);
        internal void AfterglowEndForTest() { _glowUntil = -99f; }
        internal void AfterglowBeginForTest() => AfterglowBegin(F);
    }
}
