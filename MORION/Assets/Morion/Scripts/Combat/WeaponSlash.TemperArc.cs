using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // WEAPON_TEMPERARC (rules + arc): the iron longsword heats up as her swings land (Player/PlayerController.IronTemper).
    // The hotter it is, the more its sweep arc moves from cold steel toward ember orange, a little brighter and a
    // little longer-lived, so the player sees the heat build in the swing itself and not only in the sparks.
    // Heat is read from her PlayerController.TemperShare (0 off the iron blade). Numbers: LookProfile.TemperArc*.
    public static partial class WeaponSlash
    {
        internal static float? HeatForTest;   // self-tests: pretend the blade is this hot (0..1)
        public static int HeatedSwings { get; private set; }
        public static float LastHeat { get; private set; }

        // Heat of the blade in `owner`'s hand now, 0..1.
        public static float HeatOf(Transform owner)
        {
            if (HeatForTest.HasValue) return Mathf.Clamp01(HeatForTest.Value);
            if (owner == null || !owner.TryGetComponent<Morion.Player.PlayerController>(out var pc)) return 0f;
            return pc.TemperShare;
        }

        // Rule: shift the arc toward ember by heat `heat` (0 changes nothing).
        public static void TemperArc(LookProfile L, float heat, ref Color color, ref float bright, ref float life)
        {
            float h = L != null && L.TemperArcEnabled ? Mathf.Clamp01(heat) : 0f;
            LastHeat = h;
            if (h <= 0f) return;
            float a = color.a;
            color = Color.Lerp(color, L.TemperArcColor, Mathf.Clamp01(L.TemperArcTint) * h);
            color.a = a;
            bright *= 1f + Mathf.Max(0f, L.TemperArcBright) * h;
            life *= 1f + Mathf.Max(0f, L.TemperArcLife) * h;
            HeatedSwings++;
        }
    }
}
