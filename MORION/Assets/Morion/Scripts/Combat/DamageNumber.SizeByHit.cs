using UnityEngine;

namespace Morion.Combat
{
    // Hit numbers sized by how hard the hit was: the heroine's hits (the Spawn path) keep a running average,
    // and each number scales by how far it sits above or below it, so a heavy blow reads bigger than a chip.
    // Labels with letters (MISS, x2 ...) are left alone. All numbers come from LookProfile.DmgScale*.
    public partial class DamageNumber
    {
        public static float HitAverage { get; private set; }
        public static float LastHitValue { get; private set; }
        public static float LastHitScale { get; private set; } = 1f;
        public static bool LastHitBig { get; private set; }
        public static int HitsScaled { get; private set; }

        internal float LifeForTest => _life;
        internal static void ResetHitAverageForTest(float avg) { HitAverage = Mathf.Max(0f, avg); }

        // Pure rule: multiplier for a hit of value v against average avg.
        public static float SizeByValue(float v, float avg, float gain, float min, float max)
        {
            if (v <= 0f || avg <= 0f) return Mathf.Clamp(1f, min, max);
            float m = 1f + gain * Mathf.Log(v / avg, 2f);
            return Mathf.Clamp(m, Mathf.Min(min, max), Mathf.Max(min, max));
        }

        // Pure rule: the next running average (the first hit seeds it).
        public static float NextAverage(float avg, float v, float rate)
        {
            if (avg <= 0f) return v;
            return Mathf.Lerp(avg, v, Mathf.Clamp01(rate));
        }

        // Leading number of a shown text ("42", "42!"); -1 when the text is not a plain number.
        public static float ParseHitValue(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1f;
            int end = 0;
            while (end < text.Length && char.IsDigit(text[end])) end++;
            if (end == 0) return -1f;
            for (int i = end; i < text.Length; i++) if (char.IsLetterOrDigit(text[i])) return -1f;
            return int.TryParse(text.Substring(0, end), out var v) ? v : -1f;
        }

        static void ScaleByHit(DamageNumber n)
        {
            var L = Look;
            if (n == null || !L.DmgSkinEnabled || !L.DmgScaleEnabled) return;
            float v = ParseHitValue(n.ShownText);
            if (v <= 0f) return;
            float avg = HitAverage;
            float mul = avg > 0f ? SizeByValue(v, avg, L.DmgScaleGain, L.DmgScaleMin, L.DmgScaleMax) : 1f;
            bool big = avg > 0f && v >= avg * Mathf.Max(1.01f, L.DmgScaleBigRatio);
            HitAverage = NextAverage(avg, v, L.DmgScaleAvgRate);
            n._size *= mul;
            if (big) n._life *= Mathf.Max(1f, L.DmgScaleBigLife);
            n.PeakScale = n._size * n._pop;
            n.transform.localScale = Vector3.one * n.PeakScale;
            LastHitValue = v; LastHitScale = mul; LastHitBig = big; HitsScaled++;
        }
    }
}
