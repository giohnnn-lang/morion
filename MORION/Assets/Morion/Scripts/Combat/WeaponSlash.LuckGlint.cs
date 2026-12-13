using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // WEAPON_LUCKGLINT (rules + arc): the wooden sword's lucky swing (Player/PlayerController.NoviceLuck) sweeps gold:
    // its arc moves toward warm gold, a little brighter and a little longer-lived, so the player sees which swing is
    // the lucky one as it is made, before "행운!" pops. Read from her PlayerController.LuckReadyNow (false off the
    // wooden sword). Numbers: LookProfile.LuckGlint*.
    public static partial class WeaponSlash
    {
        internal static bool? LuckReadyForTest;   // self-tests: pretend the next swing is (or is not) the lucky one
        public static int GlintedSwings { get; private set; }
        public static bool LastLuckGlint { get; private set; }

        // Is the swing `owner` is making now the wooden sword's lucky one?
        public static bool LuckReadyOf(Transform owner)
        {
            if (LuckReadyForTest.HasValue) return LuckReadyForTest.Value;
            if (owner == null || !owner.TryGetComponent<Morion.Player.PlayerController>(out var pc)) return false;
            return pc.LuckReadyNow;
        }

        // Rule: shift the arc toward gold when `ready` (not ready changes nothing).
        public static void LuckGlint(LookProfile L, bool ready, ref Color color, ref float bright, ref float life)
        {
            LastLuckGlint = ready && L != null && L.LuckGlintEnabled;
            if (!LastLuckGlint) return;
            float a = color.a;
            color = Color.Lerp(color, L.LuckGlintColor, Mathf.Clamp01(L.LuckGlintTint));
            color.a = a;
            bright *= 1f + Mathf.Max(0f, L.LuckGlintBright);
            life *= 1f + Mathf.Max(0f, L.LuckGlintLife);
            GlintedSwings++;
        }
    }
}
