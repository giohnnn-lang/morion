using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // WEAPON_MOONLIGHT (rules + arc): a moon blade wakes up after dark. How dark it is follows the same sun math as
    // the night grade (LookDirector.Bands): 0 by day and at the dusk band, 1 at midnight. With a moon blade in her
    // hand the sweep arc grows brighter and lingers longer by that share; the blade sheds silver motes
    // (Player/EquipLook.Moonlight) and bites harder (Player/PlayerController.Moonlight). Numbers: LookProfile.Moonlight.
    public static partial class WeaponSlash
    {
        internal static float? NightForTest;   // self-tests: pretend it is this dark
        public static int MoonlitSwings { get; private set; }
        public static float LastMoonShare { get; private set; }

        // Rule: how dark it is at day time t01 (0 sunrise, 0.25 noon, 0.5 sunset, 0.75 midnight), 0..1.
        public static float NightShare(float t01)
        {
            LookDirector.Bands(t01, out float day, out float dusk);
            return Mathf.Clamp01((1f - day) * (1f - dusk));
        }

        public static float NightNow
            => NightForTest ?? (DayNightCycle.Instance != null ? NightShare(DayNightCycle.Instance.Time01) : 0f);

        public static bool IsMoonBlade(LookProfile L, string id)
        {
            if (L == null || L.MoonlightWeapons == null || string.IsNullOrEmpty(id)) return false;
            foreach (var m in L.MoonlightWeapons) if (m == id) return true;
            return false;
        }

        // Rule: how strongly the moon wakes weapon `w` at darkness `night` (0 = not at all).
        public static float MoonShare(LookProfile L, ItemInstance w, float night)
        {
            if (L == null || !L.MoonlightEnabled || w == null || w.Data == null || !IsMoonBlade(L, w.Data.Id)) return 0f;
            return Mathf.Clamp01(night);
        }

        public static void Moonlight(LookProfile L, ItemInstance w, float night, ref float bright, ref float life)
        {
            float s = MoonShare(L, w, night);
            LastMoonShare = s;
            if (s <= 0f) return;
            bright *= 1f + Mathf.Max(0f, L.MoonlightBright) * s;
            life *= 1f + Mathf.Max(0f, L.MoonlightLife) * s;
            MoonlitSwings++;
        }
    }
}
